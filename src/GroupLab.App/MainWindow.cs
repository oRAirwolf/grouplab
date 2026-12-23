using ShotRows = GroupLab.Core.Marking.ShotList;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Ballistics;
using GroupLab.Core.Trace;
using GroupLab.Core.Updates;
using GroupLab.Core.Gltd.Json;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Publication;
using GroupLab.Core.Records;
using GroupLab.Core.Registration;
using GroupLab.Core.Statistics;
using GroupLab.Core.Sync;
using GroupLab.Core.StoreTargets;
using GroupLab.Core.Reporting;

namespace GroupLab.App;

/// <summary>
/// The marking screen, docs/PHASE1-BRIEF.md section 6 and NOTES-FROM-PLANNING.md entry 21 section 3, built in code. Left to right:
/// the image with its marks, and a panel with the review queue, the selected shot and the scale. Along the top, the header's actions and
/// the tool strip, each tool an icon named with its key (NOTES-FROM-PLANNING.md entry 109); keyboard shortcuts duplicate them for speed
/// (DESIGN.md section 13) and are never the only way to do something.
/// <list type="number">
/// <item>Open an image and show it.</item>
/// <item>For a GroupLab sheet, register it and detect its holes; missing markers are drawn, and a failure is a prominent message.</item>
/// <item>The bulls and the holes are drawn over the image.</item>
/// <item>Correct by hand: move a shot, tap a shot then a bull to reassign it, mark a detection as not a shot, exclude a shot with
/// a reason, delete, and undo any of it.</item>
/// <item>The statistics: mean radius with its interval as the headline, sigma beneath, extreme spread subordinate, every figure with
/// and without exclusions.</item>
/// <item>Export the marking and its report as JSON.</item>
/// </list>
/// </summary>
public sealed partial class MainWindow : Window
{
    private static readonly FontFamily Mono = Tokens.Mono;

    /// <summary>
    /// The marking showing. Each target open in a tab keeps its own session, its marks and their undo history, and switching tabs puts the
    /// tab's session here (planning, 2026-10-07, MainWindow.Tabs.cs).
    /// </summary>
    private MarkingSession session = new();
    private readonly MarkingCanvas canvas = new() { Name = "Picture" };

    /// <summary>Entry 499 section 2: the marking toolbar's Snap to holes switch.</summary>
    private readonly CheckBox snapToggle = new() { Content = DefaultsWords.SnapToHoles, VerticalAlignment = VerticalAlignment.Center, Name = "SnapToHoles" };

    /// <summary>The Settings page's copy of the switch, kept showing the toolbar's while the page is open.</summary>
    private CheckBox? snapSetting;

    /// <summary>Entry 499 section 2: the switch, from the toolbar or Settings, saved at once and shown the same in both places.</summary>
    internal void SetSnapToHoles(bool on)
    {
        if (canvas.SnapToHoles == on && snapToggle.IsChecked == on && (snapSetting is null || snapSetting.IsChecked == on))
        {
            return;
        }

        canvas.SnapToHoles = on;
        snapToggle.IsChecked = on;
        if (snapSetting is not null)
        {
            snapSetting.IsChecked = on;
        }

        settingsStore.SaveSnapToHoles(on);
        DiagnosticLog.Info("settings.change", ("setting", "snapToHoles"), ("on", on));
    }

    /// <summary>Whether a new impact snaps to the hole near it, for the headless tests.</summary>
    internal bool SnapsToHoles => canvas.SnapToHoles;

    /// <summary>
    /// The analysis showing its work, DESIGN.md section 19 [r3] and NOTES-FROM-PLANNING.md entry 97 section 3: every stage's record on a
    /// timeline under the image, filed as each stage lands, scrubbed with the slider or the stage buttons, with the chosen stage's parameters,
    /// decisions and rejections beside it, and a rejection clicked to find it on the image.
    /// <para>
    /// The design's two constraints hold. <b>The trace is never the only place an error appears</b>: a failed analysis still says so in the
    /// panel and the status line, and its failed stage is the detail behind that. <b>The theatre does not slow the pipeline</b>: the records
    /// are the ones every stage files anyway, nothing extra is computed for them, and a batch run has nobody listening.
    /// </para>
    /// </summary>
    private readonly List<StageRecord> stages = [];

    private readonly Slider stageSlider = new() { Minimum = 0, Maximum = 0, IsSnapToTickEnabled = true, TickFrequency = 1, MinWidth = 240 };

    private readonly WrapPanel stageButtons = new();

    private readonly TextBlock stageSummary = new() { TextWrapping = TextWrapping.Wrap, FontSize = Tokens.SecondarySize };

    private readonly StackPanel stageDetail = new() { Spacing = Tokens.Space4 };

    private bool showingStage;

    private readonly Dictionary<MarkingTool, ToggleButton> toolButtons = [];
    // Entry 439: these four carry names the guided demo points at, and the user guide's pictures record their places by.
    private readonly TextBlock status = new() { Name = "StatusLine", Margin = new Thickness(Tokens.Space16, Tokens.Space4), TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, Classes = { AppStyles.Secondary } };
    // NOTES-FROM-PLANNING.md entry 76 section 4: a detection the window starts on its own shows that it is running and can be stopped.
    private readonly ProgressBar detectionProgress = new() { IsIndeterminate = true, Width = 120, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
    private readonly Button cancelDetection = new() { Content = "Cancel detection", Margin = new Thickness(Tokens.Space8, 2), IsVisible = false };
    private CancellationTokenSource? detection;

    // The marking exactly as the last detection left it, so setting a calibre can tell untouched marks, which it may detect again, from
    // corrections it must not throw away (NOTES-FROM-PLANNING.md entry 78 section 4).
    private MarkingState? detectedState;

    // DESIGN.md section 13 and NOTES-FROM-PLANNING.md entry 83 section 4: the assignment editor's review queue, what needs a decision and how
    // to give it, at the top of the panel, driven from the keyboard.
    private readonly StackPanel review = new() { Name = "ReviewQueue", Spacing = Tokens.Space8 };
    private string? currentReview;

    /// <summary>Entry 374 section 4: the person clicked an answered item in the queue, so its card shows, with Ask again.</summary>
    private bool lookingBack;
    private string bullTyped = "";

    private readonly TextBlock problem = new() { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Alert } };
    private readonly StackPanel statistics = new() { Spacing = 4 };

    /// <summary>The breadcrumb header's text: what is open and what is on it, NOTES-FROM-PLANNING.md entry 93 section 2.</summary>
    private readonly TextBlock breadcrumb = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

    /// <summary>The header's review count, "2 of 26 need review", as the concept puts it beside the actions: amber while anything is open.</summary>
    private readonly TextBlock reviewCount = new() { Classes = { AppStyles.PillText } };

    /// <summary>
    /// Entry 143, question 42: "make the button honest". Detecting again used to throw away every mark a person had moved or
    /// reassigned, and now it keeps them, so the button says how many it is keeping before anybody presses it. Somebody who has spent
    /// ten minutes settling a sheet is entitled to know that.
    /// </summary>
    private Button? detectButton;

    private readonly Border reviewPill = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Tokens.Space8, 0), Classes = { AppStyles.Pill } };

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 103 section 1: one destination in two states, as the two concept screens behind the rail's first icon show
    /// it. The editor marks and reviews; the analysis state shows the composite plot, the figures and the judgements. Accept and analyse goes
    /// forward, and the breadcrumb's sheet crumb comes back with every edit intact.
    /// </summary>
    private bool analysing;

    private readonly DockPanel editorBody = new();

    private readonly DockPanel analysisBody = new() { IsVisible = false };

    private readonly StackPanel editorActions = new() { Orientation = Orientation.Horizontal };

    private readonly StackPanel analysisActions = new() { Orientation = Orientation.Horizontal, IsVisible = false };

    // Entry 420 section 2: offered on the analysis screen when the pictures dropped together are sheets of one set.

    private readonly Button acceptButton = new() { Content = "Accept and analyze", Margin = new Thickness(2), Classes = { AppStyles.Primary } };

    private readonly Button discardButton = new() { Content = "Discard edits", Margin = new Thickness(2) };

    /// <summary>Discard edits asks first: this row stands in for the button until the person confirms or keeps the edits.</summary>
    private readonly StackPanel discardConfirm = new() { Orientation = Orientation.Horizontal, IsVisible = false, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>The analysis state's pill: the registration and its residual, where the editor has the review count.</summary>
    private readonly TextBlock registrationText = new() { Classes = { AppStyles.PillText } };

    private readonly Border registrationPill = new() { Name = "ScalePill", HorizontalAlignment = HorizontalAlignment.Left, Classes = { AppStyles.Pill } };

    /// <summary>Entry 465 4B: the line under the scale's pill saying how the scale was found.</summary>
    private readonly TextBlock scaleHow = new() { Name = "ScaleHow", TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } };

    /// <summary>The analysis state's breadcrumb: the sheet crumb is a button back to the editor, one click from a figure to the marks behind it.</summary>
    private readonly StackPanel analysisCrumbs = new() { Orientation = Orientation.Horizontal, IsVisible = false, VerticalAlignment = VerticalAlignment.Center };

    private readonly Button sheetCrumb = new() { Margin = new Thickness(Tokens.Space4, 0), VerticalAlignment = VerticalAlignment.Center };

    /// <summary>
    /// Entry 103 section 1's rule the concept does not show: a person may accept with items still open, and then every figure inherits the
    /// decisions not made, so the analysis says how many, in amber, above the figures.
    /// </summary>
    private readonly TextBlock unsettled = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Warn } };

    /// <summary>
    /// Entry 109 section 3: the decisions left unmade as a compact banner, amber and at the top, "15 decisions left unmade. Review them", the
    /// second half a link back to the editor, and the sentence that explains it behind its "why".
    /// </summary>
    private readonly StackPanel unsettledBanner = new() { Spacing = 0, IsVisible = false };

    private readonly WrapPanel bannerLine = new() { Orientation = Orientation.Horizontal, ItemSpacing = Tokens.Space4 };

    /// <summary>
    /// The settings screen, NOTES-FROM-PLANNING.md entry 109 section 2: units, theme, the log and crash records, reached by the gear at the foot of
    /// the rail. They are not part of the task, so they no longer sit in the marking panel between the review queue and the scale.
    /// </summary>
    private readonly Control settingsBody;

    /// <summary>The rail's destination showing, NOTES-FROM-PLANNING.md entry 112: the analysis screen, the session records, the library or the settings.</summary>
    private Destination destination = Destination.Analyse;

    private bool showingSettings => destination == Destination.Settings;

    /// <summary>
    /// The sessions and the records, NOTES-FROM-PLANNING.md entry 112 section 1 and DESIGN.md section 15: one SQLite database beside the
    /// settings. Null only when it could not be opened, which the panel says; the window still works without it.
    /// </summary>
    private readonly SessionStore? sessions;

    /// <summary>The session this marking was saved as, so a second Accept and analyse updates it rather than adding another.</summary>
    private long? currentSession;

    /// <summary>The Session records screen, the rail's destination, entry 112 section 1.</summary>
    private readonly Control sessionsBody;

    private readonly Control equipmentBody;

    private readonly StackPanel sessionRows = new() { Spacing = 0 };

    /// <summary>GitHub issue 5: the column Session records is sorted by, newest first until a heading is clicked and again at the next start.</summary>
    private SessionOrder sessionOrder = SessionOrder.Newest;

    /// <summary>Entry 141 section 5.2.4: is this load getting better or worse? Shown only when the filters name one load.</summary>
    private readonly StackPanel sessionTrendPanel = new() { Spacing = Tokens.Space8 };

    /// <summary>Beside Pool the chosen: since Alan's yes of 2026-11-24 it takes any sheets, the sheets of a set counted by their codes.</summary>
    internal const string PoolChosenHint = "Tick two or more sheets to read them as one group, each shot about its own bull; the sheets of a set count by their codes.";

    /// <summary>Entry 243 section 3.1: the chosen sheets of one set, pooled into one group.</summary>
    private readonly StackPanel sessionPoolPanel = new() { Spacing = Tokens.Space4 };

    private readonly SessionsOverTime sessionTrend = new();

    private readonly ComboBox sessionRifle = new() { MinWidth = 180 };

    private readonly ComboBox sessionLoad = new() { MinWidth = 180 };

    private bool fillingSessions;

    private Button railSessions = null!;
    private Button railLibrary = null!;
    private Button railCompare = null!;

    private Button railEquipment = null!;
    private readonly Control libraryBody;
    private GroupLab.Core.Rendering.OwnSheets ownSheets = null!;

    private readonly TextBlock settingsCrumb = new() { Text = "\u203a  Settings", VerticalAlignment = VerticalAlignment.Center, IsVisible = false };

    private readonly StackPanel settingsCrashes = new() { Spacing = Tokens.Space8 };

    /// <summary>What the canvas says before any image is open: what to do first, since opening is in the header's menu.</summary>
    private readonly StackPanel emptyCanvas = new() { Spacing = Tokens.Space12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>The rail's first and last buttons, one lit for the screen showing.</summary>
    private Button railHere = null!;

    private Button railSettings = null!;

    /// <summary>The composite plot's toggle for the calibre outlines, entry 109 section 3: on by default, shown only when a calibre is set.</summary>
    private readonly CheckBox outlinesBox = new() { Content = "Caliber outlines", IsChecked = true };

    private readonly Border outlinesToggle = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Classes = { AppStyles.ViewCluster } };

    /// <summary>
    /// Entry 204 section 1.4: CEP 50, CEP 90, CEP 95 and the extreme spread, each on its own toggle beside the plot, big enough for a finger
    /// and reached with Tab, remembered between sessions.
    /// </summary>
    private readonly CheckBox cep50Box = new() { Content = "CEP 50", MinHeight = 44 };

    private readonly CheckBox cep90Box = new() { Content = "CEP 90", MinHeight = 44 };

    private readonly CheckBox cep95Box = new() { Content = "CEP 95", MinHeight = 44 };

    /// <summary>Entry 227 section 3: CEP 99 beside the others, and a percent of one's own under Advanced.</summary>
    private readonly CheckBox cep99Box = new() { Content = "CEP 99", MinHeight = 44 };

    /// <summary>Entry 228 section 1.4: saving the bulls placed by hand as a template, and placing a saved one, shown with the bulls tool.</summary>
    private readonly StackPanel templatePanel = new() { Spacing = Tokens.Space8 };

    private readonly TextBox sheetLabelBox = new() { PlaceholderText = "such as Rifle A, or the letter in its serial box", MinWidth = 200 };

    /// <summary>The target's name beside the session's own, entry 511 section 1.</summary>
    private readonly TextBlock sheetTargetName = new() { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(Tokens.Space8, 0, 0, 0), Classes = { AppStyles.Secondary } };

    /// <summary>What was said, if anything, about this sheet's design having been analyzed before (entry 229 section 1), for the tests.</summary>
    internal string? CopyOfADesignSeenBefore { get; private set; }

    /// <summary>
    /// Entry 229 section 1: three sheets printed from one PDF carry one printed code, which names the design and not the sheet. When the
    /// sessions already hold one from this design, the person is told in plain words, and this sheet is kept as its own session as always.
    /// </summary>
    private string? CopyOfADesign(string? definitionId, int? setSheet)
    {
        if (definitionId is null || sessions is null)
        {
            return null;
        }

        int earlier;
        try
        {
            // Entry 423: the sheets of a set share one design, so sheet 2 is not a copy of sheet 1; only the same sheet of the set counts.
            earlier = setSheet is { } k
                ? sessions.MarkingsUsing(definitionId).Count(m => MarkingFile.Read(m).State.SetSheet == k)
                : sessions.CountUsing(definitionId);
        }
        catch (Exception e) when (e is Microsoft.Data.Sqlite.SqliteException or MarkingFileException)
        {
            return null;
        }

        if (earlier == 0)
        {
            return null;
        }

        string said = $"This looks like another copy of a sheet you have analyzed before: {earlier} saved session{(earlier == 1 ? " was" : "s were")} printed from the same design. It is kept as its own session; give it a label in Load, such as the letter in its serial box, to tell them apart.";
        toaster.Say(said);
        DiagnosticLog.Info("detect.copy", ("earlier", earlier));
        return said;
    }

    private readonly TextBox cepPercentBox = new() { Width = 90, PlaceholderText = "e.g. 97.5" };

    private readonly TextBlock cepPercentSaid = new() { TextWrapping = TextWrapping.Wrap };

    private readonly CheckBox spreadBox = new() { Content = "Extreme spread", MinHeight = 44 };

    /// <summary>GitHub issue 4: hides the shots left out of the count on the plot; shown where there are any, with how many.</summary>
    private readonly CheckBox hideLeftOutBox = new() { MinHeight = 44, IsVisible = false };

    /// <summary>Entry 323 section 2: the velocity band's switch, in the key beside CEP and Extreme spread, shown only where there is a band.</summary>
    private readonly CheckBox velocityBandBox = new() { Content = "Velocity band", MinHeight = 44, IsVisible = false };

    /// <summary>Entry 210 section 2.1: the plot's framing, the group or the whole target, remembered.</summary>
    private readonly RadioButton groupView = new() { Content = "Group", GroupName = "plotFraming", MinHeight = 44 };

    private readonly RadioButton wholeView = new() { Content = "Whole target", GroupName = "plotFraming", MinHeight = 44 };

    /// <summary>Every "why" open or closed at once, for the renders of entry 109 section 4; null in use, when each keeps its own remembered state.</summary>
    private bool? whyOverride;

    /// <summary>Each "why" as it was last left, read from the settings once and kept, since the panel is rebuilt on every change.</summary>
    private readonly Dictionary<string, bool> whyOpen = [];

    /// <summary>The two judgement cards, entry 103 section 2: whether the group is round, and whether its worst shot is a flyer.</summary>
    private readonly StackPanel judgements = new() { Spacing = Tokens.Space8 };

    /// <summary>
    /// The detector's size flags and the reference figures, below the cards. Each flag is also a review item, which the amber line above the
    /// figures counts, so here they are the detail rather than the first thing read.
    /// </summary>
    private readonly StackPanel flags = new() { Spacing = 4 };

    /// <summary>The last detection's registration residual in inches, for the analysis pill; null for a marking scaled by hand or reopened.</summary>
    private double? registrationResidual;

    private readonly CompositePlot plot = new() { Name = "Plot" };

    /// <summary>The shots the plot has picked: one clicked, or the two an extreme spread line joins.</summary>
    private HashSet<int> plotSelection = [];

    /// <summary>The definition of the sheet last detected on this image, whose bull the composite plot draws. Null for a marking done by hand.</summary>
    private GroupLab.Core.Gltd.Model.TargetDefinition? plotDefinition;

    /// <summary>The analysis state's shot table: each scoring shot's offset from its own bull, a row that selects it.</summary>
    private readonly StackPanel offsetTable = new() { Spacing = 0 };

    private readonly StackPanel loadLines = new() { Spacing = Tokens.Space4 };

    private readonly Expander timelineExpander = new() { HorizontalAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(0) };

    /// <summary>
    /// The work bar, the stage timeline, NOTES-FROM-PLANNING.md entry 105 section 6: shown and hidden by Show work in either state's header,
    /// and remembered. Hidden, a failed stage is still a prominent error (DESIGN.md section 19) and Show work says so.
    /// </summary>
    private readonly Border workBar = new() { Classes = { AppStyles.StatusBar } };

    private readonly ToggleButton showWorkEditor = new() { Margin = new Thickness(2) };

    private readonly ToggleButton showWorkAnalysis = new() { Margin = new Thickness(2) };

    private bool workShown;

    /// <summary>Whether sighters are analysed, entry 105 section 8: off unless chosen, remembered.</summary>
    private bool analyseSighters;

    private readonly CheckBox analyseSightersBox = new() { Content = "Analyze sighters" };

    /// <summary>The sighters' own group, when they are analysed: their zero readout and what their count allows.</summary>
    private readonly StackPanel sighterPanel = new() { Spacing = Tokens.Space4 };

    /// <summary>Entry 105 section 1: the side columns' limits, so neither can be dragged shut, and the centre keeps room for the sheet or plot.</summary>
    private const double SideMinimum = 260, SideMaximum = 760, CentreMinimum = 320;

    /// <summary>
    /// The zero correction, NOTES-FROM-PLANNING.md entry 92 section 1. It sits above the group statistics and not among them because it
    /// answers a different question at a different moment: what to dial now, read standing at a bench with a turret cap in one hand, where
    /// the statistics say how well the rifle shoots, read afterwards sitting down. It also has a different truth condition, being a claim
    /// about what the rifle will do next rather than a description of the shots on the sheet.
    /// </summary>
    private readonly StackPanel zeroPanel = new() { Name = "ZeroCorrection", Spacing = Tokens.Space4 };

    // DESIGN.md section 19 and NOTES-FROM-PLANNING.md entry 73 section 7: the figures that change decisions stay in view with their
    // intervals, and the reference figures sit one click away in a panel that remembers whether it was opened.
    /// <summary>The zero offset pictures by block, entry 131 section 6.2, so a headless test can read what each one is showing.</summary>
    /// <summary>
    /// Entry 169 section 1: everything on the analysis panel but the six things a shooter reads, in one collapsed section that remembers it
    /// was opened. Sigma, the strips, the order fired, the judgement cards, the flags, the full tables, the sighters and the carry.
    /// </summary>
    private bool openingEveryFigure;

    private readonly Expander advancedPanel = new() { Header = "Advanced", HorizontalAlignment = HorizontalAlignment.Stretch };

    private readonly StackPanel advancedFigures = new() { Spacing = Tokens.Space12 };

    private readonly StackPanel carryPanel = new() { Spacing = Tokens.Space4 };

    /// <summary>Entry 169 section 5: what the scale badge used to say on hover, behind Show work.</summary>
    private readonly TextBlock registrationWork = new() { TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } };

    private const string AdvancedItem = "analysis-advanced";

    private Border? figureBorder;

    private Window? figuresWindow;

    /// <summary>
    /// Entry 169 section 4.2: moves the figure column into a window of its own, leaving a line in its place that brings it back. Closing the
    /// window brings it back too, so the figures are never in neither place.
    /// </summary>
    internal void PopOutFigures()
    {
        if (figuresWindow is not null)
        {
            figuresWindow.Activate();
            return;
        }

        if (figureBorder?.Child is not { } content)
        {
            return;
        }

        var column = figureBorder;
        var window = new Window { Title = "GroupLab figures", Width = 480, Height = 820 };
        KeyboardFocus.Attach(window);
        var here = new StackPanel { Margin = Tokens.SectionPadding, Spacing = Tokens.Space8 };
        here.Children.Add(new TextBlock { Text = "The figures are in their own window.", TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } });
        here.Children.Add(Link("Bring them back", window.Close));
        column.Child = here;
        window.Content = content;
        window.Closed += (_, _) =>
        {
            window.Content = null;
            column.Child = content;
            figuresWindow = null;
        };
        figuresWindow = window;
        window.Show(this);
    }

    /// <summary>Whether the figures are in their own window, for the headless tests.</summary>
    internal bool FiguresPoppedOut => figuresWindow is not null;

    /// <summary>Closes the figures' own window, for the headless tests.</summary>
    internal void CloseFiguresWindow() => figuresWindow?.Close();

    /// <summary>What Settings says about an update that installed and did not reopen, empty where the last one came back on its own.</summary>
    private readonly TextBlock settingsRelaunch = new() { TextWrapping = TextWrapping.Wrap, IsVisible = false, Classes = { AppStyles.Alert } };

    /// <summary>The two spreads drawn on one scale, entry 141 section 5.2.2.</summary>
    private readonly SpreadStrips spread = new();

    /// <summary>Distance from the centre against the order fired, entry 141 section 5.2.3. Empty unless the order is known.</summary>
    private readonly ShotOrderChart shotOrder = new();

    private readonly StackPanel moreFigures = new() { Spacing = 4 };
    private readonly Expander moreFiguresPanel = new() { Header = "More figures", HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel selection = new() { Spacing = Tokens.Space8 };
    private readonly StackPanel shotList = new() { Spacing = Tokens.Space4 };

    /// <summary>Entry 141 section 5.3.3: the shots ticked in the list, to be assigned to one bull together.</summary>
    private readonly HashSet<int> tickedShots = [];

    /// <summary>The bar's button, kept so its count can follow the ticks without rebuilding the tick box being clicked.</summary>
    private Button? assignTicked;
    private readonly StackPanel crashBanner = new() { Spacing = Tokens.Space8, IsVisible = false };
    private readonly StackPanel scaleInputs = new() { Spacing = Tokens.Space8 };
    // Entry 111 section 3: the reasons in words, "Called flyer", not the enum's names; the list is in the enum's order, so its index is the reason.

    /// <summary>The reason chosen in the list.</summary>
    private GrayImage? grey;
    private GrayImage? valueImage;
    private ImageMetadata? metadata;

    /// <summary>The metadata of the image detection last ran on, which the advice of entry 115 section 4 reads.</summary>
    private ImageMetadata? detectionMetadata;

    /// <summary>The image waiting for a person to say which sheet it is (entry 115 section 4).</summary>
    private (GrayImage Grey, GrayImage Value, ImageMetadata Metadata)? pendingDetection;

    private IReadOnlyList<GroupLab.Core.Gltd.Model.TargetDefinition> pendingSheets = [];

    private readonly ComboBox sheetChoice = new() { HorizontalAlignment = HorizontalAlignment.Stretch };

    private readonly StackPanel sheetChooser = new() { Spacing = Tokens.Space4, IsVisible = false };

    /// <summary>What the print scale says, when a sheet did not print at its own size (entry 115 section 4).</summary>
    /// <summary>Entry 273's one-time hint card, word for word from the concept.</summary>
    private readonly TextBlock unitHint = new() { Text = UnitSwitch.Hint + ". " + UnitSwitch.HintMore, TextWrapping = TextWrapping.Wrap, IsVisible = false, Classes = { AppStyles.Secondary } };

    private readonly TextBlock printScale = new() { TextWrapping = TextWrapping.Wrap, IsVisible = false, Classes = { AppStyles.FormWarning } };

    // The sheet's printed artwork in image pixels, from the last detection on this image, so the snap and the size check can tell printed
    // ink from a hole (NOTES-FROM-PLANNING.md entry 40 section 1). Null on any image not detected as a GroupLab sheet.
    private GrayImage? artwork;

    // A sheet size the person who shot it stated, from a provenance record beside the image (NOTES-FROM-PLANNING.md entry 37 section 5).
    private StatedSheetSize? statedSize;
    // NOTES-FROM-PLANNING.md entry 163 section 3: the list offers cartridge names with their diameter, the common first, and names the
    // family a person could pick by mistake. It used to offer bare diameters filtered by "contains", which is how typing 6.5 offered .257:
    // "6.53 mm" contains "6.5". The list is rebuilt from the cartridge table as somebody types, so the order is the table's, not the box's.
    private readonly AutoCompleteBox calibreBox = new() { FilterMode = AutoCompleteFilterMode.None, MinWidth = 180, PlaceholderText = "e.g. 6.5 Creedmoor, 308 or .264", Name = "CalibreBox" };
    private readonly TextBlock calibreNote = new() { TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } };

    /// <summary>
    /// The calibres the confirmation step offers: the one the holes look most like, and beside it any this sheet's holes cannot be told
    /// apart from. A person picks one instead of typing it, and typing it is still there for everything else.
    /// </summary>
    private readonly WrapPanel calibreOffers = new() { ItemSpacing = Tokens.Space8, LineSpacing = 4, IsVisible = false };

    /// <summary>Suggestion 83 (Alan's yes, 2026-12-12): the calibers set most recently, under the caliber box; a click sets one.</summary>
    private readonly WrapPanel recentCalibres = new() { ItemSpacing = Tokens.Space8, LineSpacing = 4, IsVisible = false, Name = "RecentCalibres" };

    /// <summary>Suggestion 83: the shot distances set most recently, under the distance box, in the unit beside it; a click sets one.</summary>
    private readonly WrapPanel recentDistances = new() { ItemSpacing = Tokens.Space8, LineSpacing = 4, IsVisible = false, Name = "RecentDistances" };

    /// <summary>
    /// Whether the person has answered the calibre question on this marking, NOTES-FROM-PLANNING.md entry 131 section 6.3. Setting a calibre
    /// answers it, and so does clearing it, because "no calibre" is a deliberate answer for somebody marking a photograph of something that
    /// is not a GroupLab sheet. What it stops is Accept on a sheet where nobody has been asked at all.
    /// </summary>
    private bool calibreConfirmed;

    /// <summary>True while a chosen suggestion is being put into the caliber box, so the text it writes is not taken for new typing.</summary>
    private bool choosingCalibre;

    /// <summary>The text the caliber box's suggestions were made for, so they are made again only when the text really changes.</summary>
    private string? calibreSuggestedFor = "";

    /// <summary>
    /// Records that the calibre question has been answered, NOTES-FROM-PLANNING.md entry 131 section 6.3, without naming a calibre. It is
    /// what the Clear button does, and what a test whose subject is not the calibre uses so the gate does not stand in its way.
    /// </summary>
    internal void CalibreAnswered() => calibreConfirmed = true;
    private readonly AppSettingsStore settingsStore;

    /// <summary>
    /// Entry 131 section 9: one component for every confirmation, so a person learns one place to look. Never a dialog: a dialog stops what
    /// somebody is doing to tell them what they just did.
    /// </summary>
    private readonly Toaster toaster = new();

    /// <summary>The confirmations showing, for the headless tests.</summary>
    internal Toaster Confirmations => toaster;
    private readonly ComboBox linearUnit = new() { ItemsSource = Enum.GetValues<LinearUnit>().Select(u => UnitSettings.Symbol(u)).ToList(), MinWidth = 70 };
    private readonly ComboBox angularUnit = new() { ItemsSource = UnitSettings.AngularChoices.Select(u => UnitSettings.Symbol(u)).ToList(), MinWidth = 90 };
    private readonly ComboBox distanceUnit = new() { ItemsSource = Enum.GetValues<DistanceUnit>().Select(u => UnitSettings.Symbol(u)).ToList(), MinWidth = 70 };
    private readonly TextBox shotDistance = new() { Width = 90, Name = "ShotDistance" };

    /// <summary>
    /// The rifle, barrel and load the sheet was shot with, from the person's record book (NOTES-FROM-PLANNING.md entry 97 section 2). The book
    /// is one small file beside the settings; the marking keeps its own copy of the rifle so its clicks stay right if the book changes.
    /// </summary>
    private readonly ComboBox rifleChoice = new() { MinWidth = 200 };


    private readonly ComboBox loadChoice = new() { MinWidth = 200 };

    private RecordBook book = RecordBook.Empty;

    private bool showingEquipment;

    /// <summary>How many rounds the person fired at the group, NOTES-FROM-PLANNING.md entry 95 section 2: the one fact the detector never has.</summary>
    private readonly TextBox roundsFired = new() { Width = 90 };

    // Entry 163 section 4: what marks a setup field as still needed, and the "not known" answers that clear the mark.
    private readonly TextBlock calibreNeeded = NeededWord(), distanceNeeded = NeededWord(), roundsNeeded = NeededWord();
    private readonly Border calibreFrame = new(), distanceFrame = new(), roundsFrame = new();
    private bool distanceNotKnown, roundsNotKnown;

    // Entry 162 section 3.2: what the sheet was shot on. Optional, plain choices, and never guessed.
    private readonly ComboBox paperChoice = new() { ItemsSource = TargetMaterial.Papers, PlaceholderText = "not said", MinWidth = 160, Name = "PaperChoice" };
    private readonly ComboBox backingChoice = new() { ItemsSource = TargetMaterial.Backings, PlaceholderText = "not said", MinWidth = 160, Name = "BackingChoice" };

    /// <summary>
    /// What the last sheet was shot with, NOTES-FROM-PLANNING.md entry 140 section 1.3: the equipment and the conditions, and nothing about
    /// where any shot landed. It is offered on the next sheet and never applied on its own.
    /// </summary>
    private sealed record Setup(Rifle? Rifle, string? Barrel, string? Load, Calibre? Calibre, double? DistanceInches)
    {
        /// <summary>What the button says it would copy, so a person can see what they are accepting before they press it.</summary>
        public string Describe(UnitSettings units)
        {
            ArgumentNullException.ThrowIfNull(units);
            var parts = new List<string>();
            if (Rifle is { } rifle)
            {
                parts.Add(rifle.Name);
            }

            if (!string.IsNullOrWhiteSpace(Barrel))
            {
                parts.Add(Barrel!);
            }

            if (!string.IsNullOrWhiteSpace(Load))
            {
                parts.Add(Load!);
            }

            if (Calibre is { } calibre)
            {
                parts.Add(calibre.Name);
            }

            if (DistanceInches is { } inches)
            {
                parts.Add(units.DistanceText(inches));
            }

            return parts.Count == 0 ? "" : string.Join(", ", parts);
        }

        public bool Anything => Rifle is not null || !string.IsNullOrWhiteSpace(Barrel) || !string.IsNullOrWhiteSpace(Load) || Calibre is not null || DistanceInches is not null;
    }

    private Setup? lastSetup;

    private readonly StackPanel sameSetup = new() { Spacing = Tokens.Space4, IsVisible = false };
    // NOTES-FROM-PLANNING.md entry 131 section 3.3: the shot distance's unit is a dropdown beside the number, yards or metres. It was a label
    // showing whatever the Settings said, so somebody who works in metres but shoots at a hundred yard range had to change a global setting to
    // type one number, or convert it in their head. It chooses how the number in the box is read and written; the distance itself is kept in
    // inches whichever is chosen, so nothing stored moves with it.
    private readonly ComboBox shotDistanceUnit = new() { Name = "ShotDistanceUnit", ItemsSource = Enum.GetValues<DistanceUnit>().Select(UnitSettings.Symbol).ToList(), MinWidth = 70, VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox themeChoice = new() { ItemsSource = new[] { "Follow system", "Dark", "Light", "High contrast" }, MinWidth = 140 };
    private bool showingTheme;
    private UnitSettings units;

    /// <summary>Entry 189 section 3: the size on the paper before its angle, for one-distance shooters. Off unless chosen in Settings.</summary>
    private bool sizeOnPaperFirst;

    /// <summary>Entry 314 section 1: what the caliber box offers, calibers, cartridges or both. Both unless chosen in Settings.</summary>
    private CaliberList caliberList = CaliberList.Both;
    private bool showingUnits;

    public MainWindow()
        : this(AppSettingsStore.Default)
    {
    }

    /// <summary>The window with its settings kept in <paramref name="settings"/>, which the headless tests point at a file of their own.</summary>
    internal MainWindow(AppSettingsStore settings)
    {
        TrimmedTips.Install();
        settingsStore = settings;
        NameTheFields();
        // Entry 442: the focus kept when a panel is rebuilt under it, and the arrows between buttons; the shot table answers its own.
        KeyboardFocus.Attach(this);
        KeyboardFocus.SetOwnsArrows(offsetTable, true);
        offsetTable.AddHandler(KeyDownEvent, OnShotKey);

        // Entry 273: a tap on any number with a unit switches that kind of unit, here as on the phone.
        UnitTap.Current = () => units ?? UnitSettings.Imperial;
        UnitTap.Apply = TapUnits;
        // Entry 280 section 1: a tap switches the number tapped and is remembered for its figure, not the setting for every number.
        UnitTap.Remembered = key => settingsStore.LoadFigureUnit(key);
        UnitTap.Tapped = (key, symbol, kind) =>
        {
            if (key is not null)
            {
                settingsStore.SaveFigureUnit(key, symbol);
            }

            settingsStore.SaveUnitTapped();
            unitHint.IsVisible = false;
            status.Text = (key is null ? "This number" : key[..key.LastIndexOf('|')]) + " now in " + symbol + (key is null ? "" : " · remembered");
            DiagnosticLog.Info("units.tap", ("kind", kind.ToString()), ("to", symbol), ("remembered", key is not null));
        };

        // Before anything is built. The settings page reads these to fill the train and the interval and to say what the last check found,
        // and entry 125 section 3 found it showing the defaults and an empty line because they were loaded after it was built. This is the
        // same shape of fault as entry 125 section 1: a thing read before the thing it depends on was ready.
        updates = settings.LoadUpdatePreferences(OwnTrain);
        units = settings.LoadUnits();
        sizeOnPaperFirst = settings.LoadSizeOnPaperFirst();
        caliberList = settings.LoadCaliberList();
        calibreBox.ItemsSource = CaliberChoices.Suggest("", caliberList);
        // Entry 468 section 2.2: the paper chosen in Settings, else the region's, for every sheet GroupLab prints.
        AppSettingsStore.PaperSource = () => settingsStore.LoadPaperLetter();
        // Entry 468 section 2.6: the text size and Reduce motion chosen in Settings, General.
        TextSize.Choose(settings.LoadTextSize());
        Landing.MotionChosen = () => settingsStore.LoadReduceMotion();
        moreFiguresPanel.Content = moreFigures;
        moreFiguresPanel.IsExpanded = settings.LoadMoreFigures();
        moreFiguresPanel.PropertyChanged += (_, e) =>
        {
            if (e.Property == Expander.IsExpandedProperty && !openingEveryFigure)
            {
                settingsStore.SaveMoreFigures(moreFiguresPanel.IsExpanded);
            }
        };
        ApplyTheme(settings.LoadTheme());
        Title = "GroupLab";
        // Entry 105 section 5: the window's own icon, the mark alone, from the same file the executable carries.
        Icon = new WindowIcon(AssetLoader.Open(new Uri(IconUri)));
        Width = 1400;
        Height = 900;
        canvas.Session = session;
        session.Changed += OnSessionChanged;
        Deactivated += (_, _) => ShowShortcuts(false);
        canvas.SelectionChanged += (_, _) => Refresh();
        canvas.LengthTapped += (_, _) => AskLength();
        canvas.RectangleTapped += (_, _) => AskRectangle();
        canvas.Notice += (_, note) => ShowNotice(note);
        canvas.Clicked += (_, did) => OnPictureClick(did);
        Opened += (_, _) =>
        {
            CrashReporter.DisplayScale = RenderScaling;
            DiagnosticLog.Info("app.window", ("scale", RenderScaling), ("width", Width), ("height", Height));

            // Entry 165: the one first run question, and whatever was waiting to be sent, only while the receiver is open.
            ShowFirstRunIfDue();
            // Entry 357 section 1: a picture open when GroupLab last stopped without closing is kept to send, before the retry sends it.
            SendPictureLeftOpen();
            _ = RetryPendingAsync();

            // Entry 194: the error reports waiting, where the person chose to send them by themselves.
            _ = SendWaitingErrorsAsync();

            // Entry 208: the survey's weekly report, where the person said yes and the receiver is open.
            _ = SendSurveyIfDueAsync();
        };
        CrashReporter.Recorded += OnCrashRecorded;
        CrashReporter.Recorded += ErrorRecorded;
        Closed += (_, _) =>
        {
            LeavePicture(closing: true);
            LeaveOtherPicturesOnClose();
            CrashReporter.Recorded -= OnCrashRecorded;
            CrashReporter.Recorded -= ErrorRecorded;
            errorSendSoon?.Stop();
        };

        // Entry 109 section 2: the strip holds the tools as icons alone, each named with its key in a tooltip and the active one lit, then Undo
        // and Redo at its end, as the concept draws it, and on the right the keys the review answers to. The view controls float over the canvas,
        // opening, exporting and reporting are the header's menu, and printing is the rail's.
        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (tool, icon, name, key) in new[]
        {
            (MarkingTool.Pan, Icons.Pan, "Pan, and click a mark to select it", "C or P"),
            (MarkingTool.Length, Icons.Length, "Scale: length", "L"),
            (MarkingTool.Rectangle, Icons.Rectangle, "Scale: rectangle", "R"),
            (MarkingTool.Aim, Icons.Aim, "Point of aim", "A"),
            (MarkingTool.Impact, Icons.Impact, "Impact", "I"),
            (MarkingTool.Select, Icons.Select, "Select", "V"),
            (MarkingTool.Bulls, Icons.Bulls, "Place bulls, on a target GroupLab did not print", "B"),
            (MarkingTool.Lasso, Icons.Lasso, "Lasso shots onto a bull", "O"),
        })
        {
            var button = new ToggleButton { Content = Icons.Draw(icon), Classes = { AppStyles.IconButton } };
            ToolTip.SetTip(button, $"{name} ({key})");
            Avalonia.Automation.AutomationProperties.SetName(button, name);
            button.Click += (_, _) => SetTool(tool);
            WithShortcut(button, key);
            toolButtons[tool] = button;
            tools.Children.Add(button);
        }

        // Entry 499 section 2: Snap to holes, beside the marking tools where a person placing holes sees it, remembered between sessions.
        snapToggle.IsChecked = canvas.SnapToHoles = settingsStore.LoadSnapToHoles();
        ToolTip.SetTip(snapToggle, DefaultsWords.SnapSays);
        snapToggle.IsCheckedChanged += (_, _) => SetSnapToHoles(snapToggle.IsChecked == true);
        tools.Children.Add(new Border { Width = 1, Margin = new Thickness(Tokens.Space8, Tokens.Space4), Classes = { AppStyles.Divider } });
        tools.Children.Add(snapToggle);
        tools.Children.Add(new Border { Width = 1, Margin = new Thickness(Tokens.Space8, Tokens.Space4), Classes = { AppStyles.Divider } });
        // Entry 166 section 2: the tester was not sure what undo would undo. Each button is disabled when there is nothing to take back or
        // put back, and its tooltip names the step, read from the two markings either side of it.
        undoButton = IconButton(Icons.Undo, $"Undo ({CommandKey.Label("Z")})", () => session.Undo());
        redoButton = IconButton(Icons.Redo, $"Redo ({CommandKey.RedoLabel})", () => session.Redo());
        WithShortcut(undoButton, CommandKey.Label("Z"));
        WithShortcut(redoButton, CommandKey.RedoLabel);
        tools.Children.Add(undoButton);
        tools.Children.Add(redoButton);
        ShowUndoSteps();
        var hints = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        // Entry 163 section 2: pan and select sit on neighbouring keys under the left hand, and the strip shows both.
        foreach (var (key, what) in new[] { ("C", "pan"), ("V", "select"), ("Space", "next item"), ("Enter", "first choice"), ("N", "not a hole"), (CommandKey.Label("Z"), "undo") })
        {
            hints.Children.Add(Keycap(key));
            hints.Children.Add(new TextBlock { Text = what, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Tokens.Space4, 0, Tokens.Space8, 0), Classes = { AppStyles.Secondary } });
        }

        var toolbar = new DockPanel { Margin = new Thickness(Tokens.Space8, Tokens.Space4) };
        DockPanel.SetDock(hints, Dock.Right);
        toolbar.Children.Add(hints);
        toolbar.Children.Add(tools);

        // Entry 109 section 2: the panel is the task. The review queue, the selected shot and the scale lead, as the concept has them, then what
        // the group was shot with and the shots; the units, the theme and the log are settings, on their own screen.
        var panel = new StackPanel { Margin = Tokens.SectionPadding, Spacing = Tokens.Space12 };
        var setup = new StackPanel { Spacing = Tokens.Space8, Name = "SetupBlock" };
        panel.Children.Add(crashBanner);
        BuildLeavingAsk();
        panel.Children.Add(leavingAsk);
        panel.Children.Add(BuildScaleAsk());
        panel.Children.Add(setup);
        panel.Children.Add(Heading("Review"));
        panel.Children.Add(review);
        AddHandler(KeyDownEvent, OnReviewKey, Avalonia.Interactivity.RoutingStrategies.Tunnel);

        // Entry 342 item 3: whether the control with the focus was reached from the keyboard, so Space and Enter press it.
        AddHandler(GotFocusEvent, (_, e) => focusFromKeyboard = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional);

        // Entry 137: an image dropped on the window or pasted opens exactly as Open does.
        ListenForDropsAndPastes();
        BuildBullLines(panel);
        panel.Children.Add(Ruled("Selected shot"));
        panel.Children.Add(selection);
        panel.Children.Add(Ruled("Scale"));
        panel.Children.Add(scaleInputs);
        panel.Children.Add(templatePanel);
        // Entry 97 section 2: which rifle, barrel and load, from a record book kept deliberately small.
        // Entry 112 section 1: the records live in the database now; the old file is read in on the first open and kept as a backup.
        try
        {
            ownSheets = new GroupLab.Core.Rendering.OwnSheets(settings.SheetsFolder);
            // Entry 507 section 2: the first window finds them opened already, beside Avalonia's own start-up; a failure is thrown here alike.
            if (StartupWork.TakeRecords(settings) is { } ready)
            {
                (sessions, book) = (ready.Store, ready.Book);
            }
            else
            {
                sessions = SessionStore.Open(settings.DatabasePath, RecordsPath);
                book = sessions.LoadBook();
            }
        }
        catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            sessions = null;
            problem.Text = "The session database could not be opened (" + ex.Message + "), so sessions and records are not kept this time.";
            // Entry 462 section 3: a failure that stops the work is the centred warning too (entry 356); the line keeps its record.
            Avalonia.Threading.Dispatcher.UIThread.Post(() => ShowProblem("Sessions are not being kept", problem.Text));
            DiagnosticLog.Exception(LogLevel.Warn, "store.open", ex);
        }

        // NOTES-FROM-PLANNING.md entry 163 section 4. The first real user: "Required values like caliber and shot distance and rounds fired
        // should be near the top and marked in red until they are filled in. They are buried further down and it is not obvious that they need
        // to be filled in first." They were below the review queue, the selected shot and the whole scale explanation. They are the first
        // thing in the panel now, each says what it unlocks, each can be answered "not known", and an empty one that matters is outlined and
        // says "needed", in words as well as colour.
        setup.Children.Add(Ruled("Setup"));
        setup.Children.Add(Needed("Caliber", calibreNeeded,
            "Names the bullet for the record and for ballistics, and sets the smallest hole GroupLab accepts.", calibreFrame, new StackPanel
            {
                Children =
                {
                    Row(calibreBox, Button("Set", SetCalibreFromBox), Button("Not known", () =>
                    {
                        calibreBox.Text = "";
                        // Entry 131 section 6.3: not knowing is an answer too, and the gate is there to stop Accept on a sheet where nobody
                        // was ever asked, not to force a number.
                        calibreConfirmed = true;
                        session.SetCalibre(null);
                        ShowNeeded();
                    })),
                    recentCalibres,
                    calibreNote,
                    calibreOffers,
                },
            }));
        // Entry 189 section 6, Unholy: typing "6.5" and clicking "6.5 Creedmoor" left "6.5" in the box, and Set had to be pressed twice.
        // Highlighting or choosing a suggestion writes its text into the box, and the suggestions were made afresh on every change of
        // text, which threw the choice away before the box took it. They are made again only for text a person typed.
        // Entry 312 section 5: the box selects all of its text when it takes the focus, and a clear button inside it empties it.
        OfferRecent();
        CaliberBoxes.SelectAllOnFocus(calibreBox);
        CaliberBoxes.Named(calibreBox, "Caliber");
        CaliberBoxes.Clear(calibreBox, 24);
        calibreBox.TextChanged += (_, _) =>
        {
            // A suggestion highlighted or chosen writes its own text into the box; that is not new typing, so the list stays as it is.
            if (!choosingCalibre && calibreBox.Text != calibreSuggestedFor && !(calibreBox.ItemsSource is IEnumerable<string> shown && shown.Contains(calibreBox.Text)))
            {
                calibreSuggestedFor = calibreBox.Text;
                calibreBox.ItemsSource = CaliberChoices.Suggest(calibreBox.Text, caliberList);
            }
        };

        // And a suggestion chosen by a click, or by Enter or Tab on a highlighted one, goes into the box and is set in the same action; Set
        // stays for a caliber typed that is not in the list. The box's own commit is not used: it reports the choice with the typed text
        // and an empty selection, so the gestures are read from its list instead.
        calibreBox.TemplateApplied += (_, e) =>
        {
            calibreList = e.NameScope.Find<Avalonia.Controls.Primitives.SelectingItemsControl>("PART_SelectingItemsControl");
            calibreList?.AddHandler(PointerReleasedEvent, (_, _) => ChooseCalibreSuggestion(calibreList.SelectedItem as string), Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
        };
        calibreBox.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Tab && calibreBox.IsDropDownOpen && calibreList?.SelectedItem is string highlighted)
            {
                ChooseCalibreSuggestion(highlighted);
                e.Handled = e.Key == Key.Enter;
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        shotDistanceUnit.SelectionChanged += (_, _) => ShotDistanceUnitChosen();
        shotDistance.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                CommitShotDistanceIfChanged();
                e.Handled = true;
            }
        };
        shotDistance.LostFocus += (_, _) => CommitShotDistanceIfChanged();
        setup.Children.Add(Needed("Shot distance", distanceNeeded, "Gives every size as an angle, which compares groups shot at different distances.", distanceFrame,
            new StackPanel
            {
                Children =
                {
                    Row(shotDistance, shotDistanceUnit, Button("Set", SetShotDistanceFromBox), Button("Not known", () =>
                    {
                        shotDistance.Text = "";
                        distanceNotKnown = true;
                        session.SetShotDistance(null);
                        ShowNeeded();
                    })),
                    recentDistances,
                },
            }));
        setup.Children.Add(Needed("Rounds fired at the group, sighters not counted", roundsNeeded,
            "Settles whether a mark is missing or one too many.", roundsFrame,
            Row(roundsFired, Button("Set", SetRoundsFiredFromBox), Button("Not known", () =>
            {
                roundsFired.Text = "";
                roundsNotKnown = true;
                session.SetExpectedShots(null);
                ShowNeeded();
            }))));
        setup.Children.Add(FieldLabel("Rifle, barrel and load"));
        // Entry 407 section 5.3: one list, rifle and barrel together, the barrel on now first and the rifle's other barrels under it.
        setup.Children.Add(Row(rifleChoice, Button("Add this sheet's shots", AddSheetToBarrel)));
        setup.Children.Add(Row(loadChoice));
        foreach (var combo in new[] { rifleChoice, loadChoice })
        {
            combo.SelectionChanged += (_, _) => EquipmentChosen();
        }

        // Entry 131 section 7.7: records have a screen of their own, and this is the way to it.
        setup.Children.Add(Button("Add or edit equipment", () => Go(Destination.Equipment)));

        // Entry 140 section 1.3: what the last sheet was shot with, offered rather than applied, with what it would copy written beside it.
        setup.Children.Add(sameSetup);

        // Entry 407 section 6 (concept 6A, Alan's pick): paper and backing kept, at the bottom of the setup in a fold closed at first, saying
        // they are recorded only, and carried to the next sheet unless "Remember these" is turned off.
        setup.Children.Add(MaterialFold());
        paperChoice.SelectionChanged += (_, _) => ChooseMaterial();
        backingChoice.SelectionChanged += (_, _) => ChooseMaterial();

        panel.Children.Add(Ruled("Group"));
        // Entry 105 section 8: sighters are found and matched and then set aside, unless a person asks for them to be analysed.
        analyseSighters = settings.LoadAnalyseSighters();
        analyseSightersBox.IsChecked = analyseSighters;
        analyseSightersBox.IsCheckedChanged += (_, _) =>
        {
            analyseSighters = analyseSightersBox.IsChecked == true;
            settingsStore.SaveAnalyseSighters(analyseSighters);
            Refresh();
        };
        panel.Children.Add(analyseSightersBox);
        BuildShotsPerBull(panel);
        BuildBullLoads(panel);
        sheetChooser.Children.Add(FieldLabel("Which sheet is this?"));
        sheetChooser.Children.Add(sheetChoice);
        sheetChooser.Children.Add(Row(Button("Detect with this sheet", async () => await DetectAsTheChosenSheet()), Button("Mark it by hand", MarkByHand)));
        panel.Children.Add(sheetChooser);
        panel.Children.Add(printScale);
        panel.Children.Add(printerPanel);
        panel.Children.Add(problem);
        shotsHeading = Ruled("Shots");
        panel.Children.Add(shotsHeading);
        panel.Children.Add(shotList);

        // Entry 42 section 4: the bar across the top, a right column 372 wide, and a status line, each separated by one pixel of line.
        // Entry 93 section 2 adds the concept's chrome: the breadcrumb header above the tool strip, and the icon rail down the left.
        // Entry 109 section 2: the editor's header is the review pill, Detect, Show work, Discard edits, Accept and analyse and one menu, on
        // one line. Opening an image or a marking, exporting and reporting a problem are in the menu, because they are not the task's next step.
        var crumbs = new DockPanel();
        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        reviewPill.Child = reviewCount;
        editorActions.Children.Add(reviewPill);
        detectButton = Button("Detect on a GroupLab sheet", async () => await Detect(automatic: false));
        editorActions.Children.Add(detectButton);
        editorActions.Children.Add(showWorkEditor);
        discardButton.Click += (_, _) => AskDiscard();
        editorActions.Children.Add(discardButton);
        discardConfirm.Children.Add(new TextBlock { Text = "Discard every edit since detection?", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Tokens.Space4, 0), Classes = { AppStyles.Warn } });
        discardConfirm.Children.Add(Button("Discard", ConfirmDiscard));
        discardConfirm.Children.Add(Button("Keep them", () =>
        {
            discardConfirm.IsVisible = false;
            Refresh();
        }));
        editorActions.Children.Add(discardConfirm);
        acceptButton.Click += (_, _) => Analyse();
        editorActions.Children.Add(acceptButton);
        editorActions.Children.Add(Overflow());
        registrationPill.Child = registrationText;
        analysisActions.Children.Add(showWorkAnalysis);
        foreach (var toggle in new[] { showWorkEditor, showWorkAnalysis })
        {
            toggle.Click += (_, _) => SetShowWork(!workShown);
        }
        // Entry 423 section 2: in a set's tab, one sheet opened alone to check and fix, and the way back to the pool.
        analysisActions.Children.Add(BuildSetSheetsButton());
        // Entry 169 section 4.2: the figures in a window of their own, for a second monitor.
        var ownWindow = Button("Own window", PopOutFigures);
        ToolTip.SetTip(ownWindow, "Open the figures in a window of their own, for a second monitor");
        analysisActions.Children.Add(ownWindow);
        // Entry 280 section 2, board Report: the one-page report beside the full one.
        analysisActions.Children.Add(ReportButton());
        analysisActions.Children.Add(Button("Export", async () => await ExportDialog()));
        analysisActions.Children.Add(Overflow());
        actions.Children.Add(editorActions);
        actions.Children.Add(analysisActions);
        DockPanel.SetDock(actions, Dock.Right);
        crumbs.Children.Add(actions);
        sheetCrumb.Click += (_, _) => BackToEditor();
        // Entry 169 section 6: a plain way back, top left, where the breadcrumb was the only one.
        var back = Button("\u2039 Back", BackToEditor);
        ToolTip.SetTip(back, "Back to marking, with every edit as you left it");
        analysisCrumbs.Children.Add(back);
        analysisCrumbs.Children.Add(new TextBlock { Text = "\u203a", VerticalAlignment = VerticalAlignment.Center });
        analysisCrumbs.Children.Add(sheetCrumb);
        analysisCrumbs.Children.Add(new TextBlock { Text = "\u203a  analysis", VerticalAlignment = VerticalAlignment.Center });
        var crumbTexts = new Panel();
        crumbTexts.Children.Add(breadcrumb);
        crumbTexts.Children.Add(analysisCrumbs);
        crumbTexts.Children.Add(settingsCrumb);

        // Entry 105 section 4: the lockup, mark and wordmark, at about 26 pixels, where the concept has "GL" and a plain title; the crumbs
        // continue after it.
        var lockup = new BrandMark { Lockup = true, Height = 26, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Tokens.Space12, 0) };
        DockPanel.SetDock(lockup, Dock.Left);
        crumbs.Children.Add(lockup);
        crumbs.Children.Add(crumbTexts);
        var header = new Border { Child = crumbs, Classes = { AppStyles.Breadcrumb } };
        var bar = new Border { Child = toolbar, Classes = { AppStyles.Bar } };
        var side = new Border { Child = SidePanel(panel), Classes = { AppStyles.Side } };
        cancelDetection.Click += (_, _) => CancelDetection();
        var statusLine = new DockPanel();
        var running = new StackPanel { Orientation = Orientation.Horizontal, Children = { detectionProgress, cancelDetection } };
        DockPanel.SetDock(running, Dock.Right);
        statusLine.Children.Add(running);
        // Entry 279 section 3 and entry 281 section 2: whether the target is saved, where, and whether it is safe to close.
        var savedLine = BuildSavedLine();
        DockPanel.SetDock(savedLine, Dock.Right);
        statusLine.Children.Add(savedLine);
        statusLine.Children.Add(status);
        status.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBlock.TextProperty)
            {
                ToolTip.SetTip(status, string.IsNullOrEmpty(status.Text) ? null : status.Text);
            }
        };
        var statusBar = new Border { Child = statusLine, Classes = { AppStyles.StatusBar } };
        // One row while closed, so the image keeps its height: the slider and the stage it is on. The stages and their work open beneath it.
        var timelineBody = new StackPanel { Spacing = 0, Margin = new Thickness(Tokens.Space12, 0) };
        var opened = new StackPanel { Spacing = Tokens.Space4 };
        opened.Children.Add(registrationWork);
        opened.Children.Add(stageButtons);
        opened.Children.Add(new ScrollViewer { Content = stageDetail, MaxHeight = 220 });
        var scrub = new DockPanel();
        var label = new TextBlock { Text = "How it was analyzed", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Tokens.Space12, 0), Classes = { AppStyles.Section } };
        DockPanel.SetDock(label, Dock.Left);
        DockPanel.SetDock(stageSlider, Dock.Left);
        scrub.Children.Add(label);
        scrub.Children.Add(stageSlider);
        stageSummary.VerticalAlignment = VerticalAlignment.Center;
        stageSummary.Margin = new Thickness(Tokens.Space12, 0, 0, 0);
        stageSummary.TextWrapping = TextWrapping.NoWrap;
        stageSummary.TextTrimming = TextTrimming.CharacterEllipsis;
        scrub.Children.Add(stageSummary);
        timelineExpander.Header = scrub;
        timelineExpander.Content = opened;
        timelineBody.Children.Add(timelineExpander);
        workBar.Child = timelineBody;
        stageSlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == Slider.ValueProperty && !showingStage)
            {
                ShowStage((int)Math.Round(stageSlider.Value));
            }
        };

        // Entry 109 section 2: the view controls float over the canvas's bottom right corner, the usual place, since they act on the view and
        // not the document. Before an image is open the canvas says what to do first.
        var view = new StackPanel { Orientation = Orientation.Horizontal };
        view.Children.Add(IconButton(Icons.ZoomIn, "Zoom in", () => canvas.ZoomBy(1.25)));
        view.Children.Add(IconButton(Icons.ZoomOut, "Zoom out", () => canvas.ZoomBy(0.8)));
        view.Children.Add(IconButton(Icons.Fit, "Fit the image to the view", canvas.FitToView));
        view.Children.Add(WithShortcut(IconButton(Icons.RotateLeft, "Rotate left ([)", () => session.Rotate(-1)), "["));
        view.Children.Add(WithShortcut(IconButton(Icons.RotateRight, "Rotate right (])", () => session.Rotate(1)), "]"));
        var openFirst = Button("Open image\u2026", async () => await OpenImageDialog());
        openFirst.Classes.Add(AppStyles.Primary);
        openFirst.HorizontalAlignment = HorizontalAlignment.Center;
        emptyCanvas.Children.Add(new TextBlock { Text = "Open a photograph or scan of a target", HorizontalAlignment = HorizontalAlignment.Center, Classes = { AppStyles.Title } });
        emptyCanvas.Children.Add(new TextBlock { Text = "A GroupLab sheet is read and its holes found on its own; any other target is marked by hand.", HorizontalAlignment = HorizontalAlignment.Center, Classes = { AppStyles.Label } });
        emptyCanvas.Children.Add(openFirst);
        // Entry 137 section 5: the two ways in that have no button are said here, where somebody with an empty window is looking.
        emptyCanvas.Children.Add(new TextBlock { Text = $"Or drop an image here, or paste one with {CommandKey.Label("V")}.", HorizontalAlignment = HorizontalAlignment.Center, Classes = { AppStyles.Secondary } });
        // Entry 465 3B: "Which target is this?" is a bar docked along the bottom of the picture area, so the picture above it, with its view
        // controls, never runs under it.
        var canvasArea = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
        canvasArea.Children.Add(canvas);
        canvasArea.Children.Add(emptyCanvas);
        canvasArea.Children.Add(dropTarget);
        canvasArea.Children.Add(new Border { Child = view, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Classes = { AppStyles.ViewCluster } });
        Grid.SetRow(whichTargetBar, 1);
        canvasArea.Children.Add(whichTargetBar);

        // The editor state: the tool strip above the sheet and the review column, with a splitter between them (entry 105 section 1).
        DockPanel.SetDock(bar, Dock.Top);
        editorBody.Children.Add(bar);
        editorBody.Children.Add(Columns("editor", null, canvasArea, side));

        // The analysis state, as analysis-dark.png lays it out: the shots and what they were fired with on the left, the composite plot in the
        // centre, and the figure stack with the judgement cards on the right.
        var figures = new StackPanel { Margin = Tokens.SectionPadding, Spacing = Tokens.Space12 };
        // Entry 92 put the zero correction above the group statistics, a different question read at a different moment, and entry 104
        // section 3 found the split had moved it below the cards and the flags, off the bottom of the column.
        // Entry 105 section 2: the headings carry the column's hierarchy, so each has a rule above it.
        bannerLine.Children.Add(unsettled);
        bannerLine.Children.Add(Link("Review them", BackToEditor));
        // Entry 465 4B: the scale's pill leaves the header, so the path there keeps its room, and leads the side panel with the line that
        // says how the scale was found.
        figures.Children.Add(new StackPanel { Name = "ScaleSaid", Spacing = Tokens.Space4, Children = { registrationPill, scaleHow } });
        figures.Children.Add(unsettledBanner);
        figures.Children.Add(Ruled("Zero correction"));
        figures.Children.Add(zeroPanel);
        figures.Children.Add(Ruled("Group"));
        figures.Children.Add(statistics);
        // Entry 273: the one-time hint under the group's figures, until a number has been tapped once.
        unitHint.IsVisible = !settingsStore.LoadUnitTapped();
        figures.Children.Add(unitHint);
        // Entry 323 section 1: velocity's share of the vertical, a block of its own directly after the Group block.
        figures.Children.Add(velocityPanel);
        var advanced = new StackPanel { Spacing = Tokens.Space12, Margin = new Thickness(0, Tokens.Space8, 0, 0) };
        advanced.Children.Add(advancedFigures);
        advanced.Children.Add(Ruled("A circle for any percent"));
        advanced.Children.Add(new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { new TextBlock { Text = "CEP", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Tokens.Space8, 0) }, cepPercentBox,
                new TextBlock { Text = "percent, drawn in long dashes and remembered", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Tokens.Space8, 0, 0, 0) } },
        });
        advanced.Children.Add(cepPercentSaid);
        advanced.Children.Add(judgements);
        advanced.Children.Add(flags);
        advanced.Children.Add(sighterPanel);
        advanced.Children.Add(carryPanel);
        advancedPanel.Content = advanced;
        advancedPanel.IsExpanded = WhyOpen(AdvancedItem);
        advancedPanel.Expanded += (_, _) => RememberOpen(AdvancedItem, true);
        advancedPanel.Collapsed += (_, _) => RememberOpen(AdvancedItem, false);
        figures.Children.Add(advancedPanel);

        // Entry 165 section 1 item 5: the question to send the target sits at the foot of the figures, never over them.
        figures.Children.Add(sendPanel);
        figures.Children.Add(sentLine);
        var figureColumn = new Border { Child = new ScrollViewer { Content = figures }, Classes = { AppStyles.Side } };
        figureBorder = figureColumn;
        var shotsColumn = new StackPanel { Margin = Tokens.SectionPadding, Spacing = Tokens.Space8 };

        // Entry 229 section 1: a name of this sheet's own, since every copy printed from one PDF carries the same printed code. Entry 511
        // section 1 (suggestion 56): it leads the column as "Name this session", beside the target's name, where it was "This sheet's own
        // label" under the load and the person who asked for a way to name sessions did not find it.
        void TakeName()
        {
            if ((sheetLabelBox.Text ?? "").Trim() != (session.State.SheetLabel ?? ""))
            {
                session.SetSheetLabel(sheetLabelBox.Text);
            }
        }

        sheetLabelBox.LostFocus += (_, _) => TakeName();
        sheetLabelBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                TakeName();
            }
        };
        shotsColumn.Children.Add(Heading("Name this session"));
        shotsColumn.Children.Add(new WrapPanel { Orientation = Orientation.Horizontal, Children = { sheetLabelBox, sheetTargetName } });
        shotsColumn.Children.Add(Heading("Load"));
        shotsColumn.Children.Add(loadLines);
        shotsColumn.Children.Add(Ruled("Shots, from their own bull"));
        shotsColumn.Children.Add(offsetTable);
        var leftColumn = new Border { Child = new ScrollViewer { Content = shotsColumn }, Classes = { AppStyles.Side } };
        BuildFigureExtras(shotsColumn, figures);
        // Entry 280 section 2: Shots A, Share A, the aim points and Zero from this group, the phone's row 10 in the desktop's layout.
        BuildGroupTools(shotsColumn, figures);
        outlinesBox.MinHeight = 44;
        outlinesToggle.Child = new WrapPanel { Orientation = Orientation.Horizontal, Children = { groupView, wholeView, outlinesBox, cep50Box, cep90Box, cep95Box, cep99Box, spreadBox, velocityBandBox, hideLeftOutBox } };
        bool wholeChosen = settingsStore.LoadPlotWholeTarget();
        plot.WholeTarget = wholeChosen;
        (groupView.IsChecked, wholeView.IsChecked) = (!wholeChosen, wholeChosen);
        wholeView.IsCheckedChanged += (_, _) =>
        {
            plot.WholeTarget = wholeView.IsChecked == true;
            settingsStore.SavePlotWholeTarget(plot.WholeTarget);
        };
        outlinesBox.IsCheckedChanged += (_, _) =>
        {
            plot.ShowOutlines = outlinesBox.IsChecked == true;
            plot.InvalidateVisual();
        };
        var shown = settingsStore.LoadPlotMarks();
        plot.Shown = shown;
        (cep50Box.IsChecked, cep90Box.IsChecked, cep95Box.IsChecked, cep99Box.IsChecked, spreadBox.IsChecked, velocityBandBox.IsChecked, hideLeftOutBox.IsChecked) = (shown.Cep50, shown.Cep90, shown.Cep95, shown.Cep99, shown.Spread, shown.VelocityBand, shown.HideLeftOut);
        cepPercentBox.Text = shown.CustomPercent?.ToString("0.#", CultureInfo.CurrentCulture) ?? "";
        foreach (var box in new[] { cep50Box, cep90Box, cep95Box, cep99Box, spreadBox, velocityBandBox, hideLeftOutBox })
        {
            box.IsCheckedChanged += (_, _) =>
            {
                plot.Shown = plot.Shown with { Cep50 = cep50Box.IsChecked == true, Cep90 = cep90Box.IsChecked == true, Cep95 = cep95Box.IsChecked == true, Cep99 = cep99Box.IsChecked == true, Spread = spreadBox.IsChecked == true, VelocityBand = velocityBandBox.IsChecked == true, HideLeftOut = hideLeftOutBox.IsChecked == true };
                settingsStore.SavePlotMarks(plot.Shown);
                if (box == cep99Box)
                {
                    Refresh();
                }

                plot.InvalidateVisual();
            };
        }

        cepPercentBox.TextChanged += (_, _) => SetCepPercent(cepPercentBox.Text);
        // Question 78, Alan's A: the toggles in a strip of their own under the plot, so they never cover the last lines of its key, which at
        // 1400x900 they did when they wrapped onto a second row over it.
        var plotArea = new DockPanel { LastChildFill = true };
        outlinesToggle.HorizontalAlignment = HorizontalAlignment.Stretch;
        outlinesToggle.VerticalAlignment = VerticalAlignment.Stretch;
        DockPanel.SetDock(outlinesToggle, Dock.Bottom);
        plotArea.Children.Add(outlinesToggle);
        plotArea.Children.Add(plot);
        analysisBody.Children.Add(Columns("analysis", leftColumn, plotArea, figureColumn));
        plot.ShotsClicked += (_, ids) => PickShots(ids);

        settingsBody = BuildSettings(settings);
        // Entry 468 section 2.1: today's copy of the records, at the first open of the day.
        StartCopies();
        sessionsBody = BuildSessions();
        equipmentBody = BuildEquipment();
        libraryBody = BuildLibrary();
        ballisticsBody = BuildBallistics();
        compareBody = BuildCompare();
        var body = new Panel();
        body.Children.Add(editorBody);
        body.Children.Add(analysisBody);
        body.Children.Add(settingsBody);
        body.Children.Add(sessionsBody);
        body.Children.Add(equipmentBody);
        body.Children.Add(libraryBody);
        body.Children.Add(ballisticsBody);
        body.Children.Add(compareBody);
        // The work bar sits above the status line in both states, shown by Show work (entry 105 section 6).
        var dock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        // Entry 123 section 2: the update bar sits under the header, above the work, so it is seen without covering anything.
        var updateLine = BuildUpdateBar();
        DockPanel.SetDock(updateLine, Dock.Top);
        // Entry 356 section 6: a dismissed problem leaves its amber bar here, under the header, with the way back to it.
        var problemLine = BuildProblemBar();
        DockPanel.SetDock(problemLine, Dock.Top);
        DockPanel.SetDock(statusBar, Dock.Bottom);
        DockPanel.SetDock(workBar, Dock.Bottom);
        // Planning, 2026-10-07: the targets open at once, as tabs across the top, above the header of the one showing.
        var tabStrip = BuildTargetTabs();
        DockPanel.SetDock(tabStrip, Dock.Top);
        dock.Children.Add(tabStrip);
        dock.Children.Add(header);
        dock.Children.Add(updateLine);
        dock.Children.Add(problemLine);
        dock.Children.Add(statusBar);
        dock.Children.Add(workBar);
        dock.Children.Add(body);
        SetShowWork(settings.LoadShowWork(), remember: false);

        var whole = new DockPanel();
        var rail = Rail();
        DockPanel.SetDock(rail, Dock.Left);
        whole.Children.Add(rail);
        whole.Children.Add(dock);

        // Entry 131 section 9: the toasts sit over everything, at the bottom right, and never take a click that is not on one of them.
        var layered = new Panel();
        layered.Children.Add(whole);
        // Entry 356: a dialog that needs the person sits over the work, under the toasts and the first run's questions.
        layered.Children.Add(BuildProblemLayer());
        layered.Children.Add(toaster.Layer);
        // Entry 439: the guided demo's spotlight and card sit over the work, under the first run's questions, which can start it.
        layered.Children.Add(BuildDemoLayer());
        layered.Children.Add(BuildFirstRun());
        Content = layered;
        SetTool(MarkingTool.Pan);
        ShowUnits();
        Refresh();
        ShowPendingCrashes();

        // Entry 123 section 2.4: if the last thing this machine did was update, the new version says so, once, and goes back to the screen
        // the person was on. It is read and cleared here, before anything can look for another update.
        bool justUpdated = SayIfUpdated();

        // SayIfUpdated is what notices a relaunch that did not happen, and the crash panel above it was built before that ran, so it is
        // filled again now that the answer is known.
        ShowPendingCrashes();

        // Entry 119 sections 4.1 and 4.2: it looks as often as the person asked, on every launch unless they said otherwise, and a check
        // that finds nothing says nothing. It is not awaited, so a slow or unreachable train never holds the window closed.
        //
        // Not on the launch straight after an update, which the real test of entry 123 section 2.7 caught on this machine: the check found
        // nothing newer, said so silently, and in doing that hid the "updated from A to B" line put there a moment earlier. The one launch
        // where the message matters was the one launch that threw it away. Checking again having just installed the newest build is
        // pointless in any case.
        // Entry 347: the store-bought fingerprint library on every copy, the Store's included, since it changes data and not code.
        if (CheckOnLaunchByDefault && !ThisBuild.IsDevelopment)
        {
            _ = RefreshTargetLibraryAsync();
        }

        if (!justUpdated && !AppInfo.FromStore && CheckOnLaunchByDefault && UpdatePolicy.ShouldCheck(updates, DateTimeOffset.UtcNow, launching: true))
        {
            _ = CheckForUpdatesAsync(byHand: false);
        }
    }

    /// <summary>The icon the window and the executable carry, entry 105 section 5.</summary>
    internal const string IconUri = "avares://GroupLab.App/Assets/icons/grouplab.ico";

    /// <summary>The crash banner's text when it is showing, and empty otherwise, for the headless tests.</summary>
    internal string CrashBannerText => crashBanner.IsVisible ? string.Join(" ", crashBanner.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text)) : "";

    /// <summary>The crash banner, for the headless tests.</summary>
    internal StackPanel CrashBanner => crashBanner;

    /// <summary>
    /// What the banner says, entry 192 section 3.2: an error GroupLab survived is not a close. Unholy was told it "closed unexpectedly 5
    /// times" by a run that never closed. Only a record of a real close is called closing.
    /// </summary>
    internal static string CrashBannerWords(IReadOnlyList<string> pending)
    {
        int survived = pending.Count(c => CrashReporter.KindOfRecord(c) == CrashReporter.Survived), closed = pending.Count - survived;
        string Times(int n) => n == 1 ? "once" : string.Create(CultureInfo.InvariantCulture, $"{n} times");
        return (closed, survived) switch
        {
            (0, _) => $"GroupLab hit an error {Times(survived)} and kept running, and recorded what went wrong.",
            (1, 0) => "GroupLab closed unexpectedly last time, and recorded what went wrong.",
            (_, 0) => $"GroupLab closed unexpectedly {Times(closed)}, and recorded what went wrong.",
            _ => $"GroupLab closed unexpectedly {Times(closed)} and hit an error it kept running through {Times(survived)}, and recorded what went wrong.",
        };
    }

    /// <summary>
    /// The next-launch offer, NOTES-FROM-PLANNING.md entry 41 section 5: a crashing application often cannot draw, so the reliable moment to
    /// say that something went wrong is the next time GroupLab opens. Every crash record not yet dealt with is offered here until the user
    /// deals with it.
    /// </summary>
    private void ShowPendingCrashes()
    {
        crashBanner.Children.Clear();
        settingsCrashes.Children.Clear();

        settingsRelaunch.Text = RelaunchMissedSays ?? "";
        settingsRelaunch.IsVisible = RelaunchMissedSays is not null;
        var pending = CrashReporter.PendingCrashes(DiagnosticLog.Current.Directory);
        crashBanner.IsVisible = pending.Count > 0;
        if (pending.Count == 0)
        {
            settingsCrashes.Children.Add(Line("No crash records are waiting."));
            return;
        }

        settingsCrashes.Children.Add(Line(pending.Count == 1
            ? "One crash record has not been dealt with. The marking panel offers it too."
            : string.Create(CultureInfo.InvariantCulture, $"{pending.Count} crash records have not been dealt with. The marking panel offers them too.")));
        settingsCrashes.Children.Add(Row(Button("Make a report\u2026", () => OpenReport(pending[^1])), Button("Show the record", () => CrashReporter.Reveal(pending[^1]))));

        DiagnosticLog.Info("crash.offered", ("pending", pending.Count));
        crashBanner.Children.Add(new TextBlock
        {
            Text = CrashBannerWords(pending),
            TextWrapping = TextWrapping.Wrap,
            FontWeight = FontWeight.SemiBold,
            Classes = { AppStyles.Alert },
        });
        var dismiss = Button("Dismiss", () =>
        {
            foreach (string crash in pending)
            {
                CrashReporter.MarkHandled(crash);
            }

            ShowPendingCrashes();
        });
        var choice = settingsStore.LoadErrorChoice();
        if (ErrorsOpen && choice == ErrorReportChoice.Always)
        {
            // Entry 457 section 2: sent by itself, so the banner says so rather than offering to make a report.
            crashBanner.Children.Add(Line(pending.All(ErrorReports.IsSent)
                ? "The error report has gone to GroupLab's maker, as you chose."
                : "The error report goes to GroupLab's maker within a minute, as you chose."));
            crashBanner.Children.Add(Row(Button("Show the record", () => CrashReporter.Reveal(pending[^1])), dismiss));
            return;
        }

        // Entry 194 section 2.1 and entry 457 section 2: asking each time, the default, is this button first and primary: one report of each
        // error, with nothing typed in it; making a report to write about it comes after.
        if (ErrorsOpen && choice is ErrorReportChoice.Ask or ErrorReportChoice.Unset)
        {
            crashBanner.Children.Add(Row(Primary("Send the error report", async () =>
            {
                await SendWaitingErrorsAsync(asked: true);
                ShowPendingCrashes();
            })));
        }

        crashBanner.Children.Add(Row(
            Button("Make a report…", () => OpenReport(pending[^1])),
            Button("Show the record", () => CrashReporter.Reveal(pending[^1])),
            dismiss));
    }

    /// <summary>
    /// Opens the report dialog, NOTES-FROM-PLANNING.md entry 41 section 6: about a crash from the banner, with the log of the run that crashed and
    /// the one before, or about whatever the user wants to report from the toolbar, with this run's log and the one before.
    /// </summary>
    private void OpenReport(string? crash)
    {
        var (runLog, previousLog) = ReportPackage.LogsFor(DiagnosticLog.Current, crash);
        DiagnosticLog.Info("report.open", ("crash", crash is not null));
        var report = new ReportWindow(crash, runLog, previousLog, ErrorsOpen);
        report.Closed += (_, _) => ShowPendingCrashes();
        report.Show(this);
    }

    /// <summary>The in-the-moment notice of entry 41 section 5, best effort: the window may not be able to draw, and the record is already written.</summary>
    private void OnCrashRecorded(object? sender, string crash) => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        problem.Text = "Something went wrong, and GroupLab recorded what. The window carried on, but check your last change. The next time GroupLab opens it offers the record.");

    /// <summary>
    /// What GroupLab reads the calibre as, for this sheet: from the chosen load where it records a diameter, from the rifle's own list
    /// otherwise, and from nothing at all where the marks came from a photograph (question 38).
    /// </summary>
    internal CalibreGuess TheCalibreGuess(MarkingState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var rifle = state.Rifle is { Name: { } named } ? book.FindRifle(named) ?? state.Rifle : state.Rifle;
        var load = state.Load is { } loadName ? book.FindLoad(loadName) : null;
        return CalibreConfirmation.Guess(state, rifle?.Firearm ?? FirearmType.Rifle, load?.BulletDiameterInches, metadata?.IsCamera == true);
    }

    /// <summary>
    /// The calibre line and the buttons under it, NOTES-FROM-PLANNING.md entry 131 section 6.3 and Alan's 2026-09-22 requirement: the guess
    /// snaps to something somebody shoots, and where the holes cannot tell two of them apart both are offered rather than one asserted.
    /// </summary>
    private void ShowCalibreGuess(MarkingState state)
    {
        calibreOffers.Children.Clear();
        if (state.Calibre is { } calibre)
        {
            calibreNote.Text = $"Read as a {units.Length(calibre.DiameterInches)} bullet diameter. Type the diameter itself if that is not right.";
            calibreOffers.IsVisible = false;
            return;
        }

        var guess = TheCalibreGuess(state);
        // Entry 161 section 4: the guess names no calibre now, so what decides whether there is anything to say is whether a hole was
        // measured, not whether a diameter was guessed.
        calibreNote.Text = guess.DiameterInches is not null || guess.MedianHoleInches is not null
            ? guess.Why
            : "No caliber: extreme spread is center to center only, and a tap snaps within its default reach.";

        // A photograph offers the whole list rather than a preselection, so the buttons would be a wall of them: it asks instead.
        var offered = guess.Rough && guess.Nearest is null ? [] : guess.Offered;
        foreach (var choice in offered)
        {
            var button = Button(choice.Name, () =>
            {
                session.SetCalibre(choice);
                settingsStore.RememberCalibre(choice.Name);
                OfferRecent();
                calibreBox.Text = choice.DiameterInches.ToString("0.###", CultureInfo.InvariantCulture);
                CalibreAnswered();
                Refresh();
            });
            if (ReferenceEquals(choice, guess.Nearest))
            {
                button.Classes.Add(AppStyles.Primary);
            }

            calibreOffers.Children.Add(button);
        }

        calibreOffers.IsVisible = calibreOffers.Children.Count > 0;
    }

    /// <summary>The calibres the confirmation step is offering, for the headless tests.</summary>
    internal IReadOnlyList<string> CalibreOffers =>
        [.. calibreOffers.Children.OfType<Button>().Select(b => b.Content as string ?? "")];

    /// <summary>
    /// The shots in the order they were fired, where a chronograph string has been mapped to them, with the trend test under it. Entry 141
    /// section 5.2.3 asks for nothing at all when the order is not known, rather than an order invented from the sheet. Entry 407 section 3.2:
    /// without a chronograph, the places a person gave every counted shot in the Shots list are the order.
    /// </summary>
    private void ShowShotOrder(MarkingState state, IReadOnlyList<MarkedShot> counted)
    {
        var order = currentSession is { } id && sessions is not null
            ? sessions.ShotVelocities(id).OrderBy(v => v.StringId).ThenBy(v => v.Ordinal).Select(v => v.ShotId).ToList()
            : [];
        if (order.Count == 0 && counted.Count > 0 && counted.All(s => s.Fired is not null))
        {
            order = [.. counted.OrderBy(s => s.Fired).Select(s => s.Id)];
        }
        var byId = counted.ToDictionary(s => s.Id);
        var offsets = GroupAnalysis.CompositeOffsets(state, counted);
        var radius = counted.Select((s, i) => (s.Id, R: Math.Sqrt((offsets[i].X * offsets[i].X) + (offsets[i].Y * offsets[i].Y))))
            .ToDictionary(p => p.Id, p => p.R);

        var fired = order.Where(byId.ContainsKey).Select(shotId => radius[shotId]).ToList();
        shotOrder.Radii = fired;
        shotOrder.Trend = fired.Count > 0 ? ShotOrderTrend.Of(fired) : null;
        shotOrder.Length = inches => units.Length(inches);
        shotOrder.IsVisible = fired.Count >= 2;
        shotOrder.InvalidateMeasure();
        shotOrder.InvalidateVisual();
        if (fired.Count < 2)
        {
            return;
        }

        advancedFigures.Children.Add(Ruled("In the order fired"));
        advancedFigures.Children.Add(shotOrder);
        advancedFigures.Children.Add(Note(shotOrder.Description));
    }

    /// <summary>The block "Velocity and the vertical", entry 323 section 1, in its ruled border after the Group block.</summary>
    private readonly Border velocityPanel = new() { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, Tokens.Space4, 0, 0), IsVisible = false, Classes = { AppStyles.Ruled } };

    private const string VelocityWhyItem = "analysis-velocity-why";

    /// <summary>The block as last built, for the headless tests.</summary>
    internal VelocityBlock? Velocity { get; private set; }

    /// <summary>
    /// Entry 323 sections 1, 2 and 4: the block from the session's newest chronograph string and the pairing accepted for it, the load's BC and
    /// the distance shot, sized by the Group block's rule; and the band on the plot with its switch, which is shown only where there is a band.
    /// </summary>
    private void ShowVelocity(MarkingState state)
    {
        var (readings, pairs) = sessions is not null && currentSession is { } id ? VelocityBlocks.Readings(sessions, id) : (null, []);
        double? distance = state.ShotDistanceInches;
        // Entry 416: the session's own conditions first, field by field, then Ballistics' for its rifle and load, then the standard day.
        var ballistics = ConditionsForVelocity(state);
        var used = VelocityBlocks.Resolve(state.Conditions, ballistics);
        Velocity = VelocityBlocks.Build(state, book.FindLoad(state.Load), readings, pairs, units, inches => Sized(inches, distance).Value,
            beneath: inches => Sized(inches, distance).Beneath, conditions: used);
        velocityPanel.IsVisible = Velocity is not null;
        if (Velocity is { } block)
        {
            var view = VelocityBlockView.Build(block, VelocityAction, units.Speed, WhyOpen(VelocityWhyItem), open => RememberOpen(VelocityWhyItem, open),
                block.State == VelocityBlockState.NoReadings ? ReadingsHere() : null);
            Conditions = null;
            if (block.State != VelocityBlockState.NoReadings)
            {
                // Section 2.3: velocity alone with these against a standard day, from the same group and readings.
                var standardDay = used is null ? block : VelocityBlocks.Build(state, book.FindLoad(state.Load), readings, pairs, units, inches => Sized(inches, distance).Value,
                    beneath: inches => Sized(inches, distance).Beneath);
                view = new StackPanel { Children = { view, BuildConditionsPart(state, ballistics, used, VelocityBlocks.Comparison(block, standardDay, inches => Sized(inches, distance).Value)) } };
            }

            velocityPanel.Child = view;
        }
        else
        {
            velocityPanel.Child = null;
        }
        plot.VelocityBand = Velocity?.Band;
        velocityBandBox.IsVisible = plot.VelocityBand is not null;
    }

    /// <summary>
    /// Entry 329: the conditions the velocity block flies the load in. Sessions carry none of their own yet, so they are the Ballistics
    /// screen's air and shot angle, and only where that screen has this session's rifle and load chosen; otherwise none, and the block
    /// takes the standard day and says so.
    /// </summary>
    private VelocityConditions? ConditionsForVelocity(MarkingState state)
    {
        static bool Same(string? a, string? b) => a is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        if (!Same(ChosenRifle?.Name, state.Rifle?.Name) || !Same(ChosenLoad?.Name, state.Load))
        {
            return null;
        }

        return new VelocityConditions(Air(), Signed(hitAngle) ?? 0, $"Ballistics, for {ChosenRifle!.Name} and {ChosenLoad!.Name}");
    }

    /// <summary>The button of states 3 and 4: the chronograph entry, the shot distance, or the session's load where its BC goes.</summary>
    internal void VelocityAction(VelocityBlockState state)
    {
        switch (state)
        {
            case VelocityBlockState.NoReadings:
                ShowChronographSection();
                break;
            case VelocityBlockState.NoDistance:
                SetAnalysing(false);
                shotDistance.Focus();
                break;
            case VelocityBlockState.NoBc:
                if (book.FindLoad(session.State.Load) is { } load)
                {
                    equipmentKind = EquipmentKind.Load;
                    equipmentEditing = load.Name;
                    Go(Destination.Equipment);
                    ShowEquipmentScreen(top: true);
                }
                else
                {
                    ShowEquipment(EquipmentKind.Load);
                }

                break;
        }
    }

    /// <summary>Scrolls the figure column to the block, for the screenshot walk's picture of it.</summary>
    internal void BringVelocityIntoView() => velocityPanel.BringIntoView();

    /// <summary>The velocity band's switch, for the headless tests.</summary>
    internal CheckBox VelocityBandToggle => velocityBandBox;

    /// <summary>What the shot order chart says, for the headless tests.</summary>
    internal string ShotOrderSays => shotOrder.Description;

    /// <summary>The unit setting in use, for the headless tests.</summary>
    internal UnitSettings Units => units;

    /// <summary>
    /// The units the open marking aims in, entry 294 section 1: its rifle's scope unit where it names one, and Settings' otherwise. Every
    /// angle on the analysis page, the zero, the report and Zero from this group is in it; lengths and distances are Settings' own.
    /// </summary>
    internal UnitSettings Aim => units.Aiming(session.State.Rifle);

    /// <summary>Entry 294 section 1: somebody with rifles of each is asked which rifle a session with none was shot with.</summary>
    private bool AskWhichRifle => session.State.Rifle is null && settingsStore.LoadScopeAnswer() == ScopeAnswer.Both;

    /// <summary>The scale inputs, for the headless tests.</summary>
    internal StackPanel ScaleInputs => scaleInputs;

    /// <summary>Chooses the units every figure is shown in, and remembers the choice. Nothing stored changes (entry 25 section 1).</summary>
    internal void SetUnits(UnitSettings chosen)
    {
        units = chosen;
        if (!settingsStore.SaveUnits(chosen))
        {
            Failed("The unit choice was not saved", "The unit choice could not be saved to " + settingsStore.Path + ", so it lasts until GroupLab closes.");
        }

        ShowUnits();
        // Entry 131 section 8: the ballistics page names its units on every label, and they are written rather than built once, so a change
        // made anywhere reaches them.
        RelabelBallistics();
        Refresh();
    }

    private void ShowUnits()
    {
        showingUnits = true;
        linearUnit.SelectedIndex = (int)units.Linear;
        angularUnit.SelectedIndex = Math.Max(0, UnitSettings.AngularChoices.ToList().IndexOf(units.Angular));
        distanceUnit.SelectedIndex = (int)units.Distance;
        if (shotDistanceUnit.SelectedIndex < 0)
        {
            shotDistanceUnit.SelectedIndex = (int)units.Distance;
        }
        showingUnits = false;
    }

    /// <summary>Chooses the theme, dark, light or following the system, and remembers the choice (NOTES-FROM-PLANNING.md entry 42 section 2).</summary>
    internal void SetTheme(ThemeChoice theme)
    {
        ApplyTheme(theme);
        if (!settingsStore.SaveTheme(theme))
        {
            Failed("The theme choice was not saved", "The theme choice could not be saved to " + settingsStore.Path + ", so it lasts until GroupLab closes.");
        }
    }

    private void ApplyTheme(ThemeChoice theme)
    {
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = theme switch
            {
                ThemeChoice.Dark => ThemeVariant.Dark,
                ThemeChoice.Light => ThemeVariant.Light,
                ThemeChoice.HighContrast => Tokens.HighContrastVariant,
                _ => ThemeVariant.Default,
            };
        }

        showingTheme = true;
        themeChoice.SelectedIndex = (int)theme;
        showingTheme = false;
    }

    private void UnitsChosen()
    {
        if (showingUnits || linearUnit.SelectedIndex < 0 || angularUnit.SelectedIndex < 0 || distanceUnit.SelectedIndex < 0)
        {
            return;
        }

        // Entry 273: through UseUnits, so what is typed on the Ballistics page is rewritten in the new units rather than changing meaning.
        UseUnits(new UnitSettings((LinearUnit)linearUnit.SelectedIndex, UnitSettings.AngularChoices[angularUnit.SelectedIndex], (DistanceUnit)distanceUnit.SelectedIndex));
    }

    /// <summary>
    /// Entry 273, tap a number to switch units: the whole application moves to the new units, what is typed on the Ballistics page is
    /// rewritten in them, the screen showing is filled again, and the status line says what changed and that it is remembered.
    /// </summary>
    internal void TapUnits(UnitSettings next, UnitKind kind)
    {
        UseUnits(next);
        if (destination is Destination.Compare or Destination.Ballistics)
        {
            Go(destination);
        }

        settingsStore.SaveUnitTapped();
        unitHint.IsVisible = false;
        status.Text = UnitSwitch.Said(next, kind) + " · remembered";
        DiagnosticLog.Info("units.tap", ("kind", kind.ToString()), ("linear", next.Linear.ToString()), ("angular", next.Angular.ToString()), ("distance", next.Distance.ToString()));
    }

    /// <summary>
    /// Entry 170 section 1.3: a number typed into the distance box and left there without pressing Set used to show on screen while the marking
    /// kept the old distance, which is exactly how a setup copied from the last target at 100 yd could go on being used at 100 yd. Enter and
    /// leaving the box now take it too; an unchanged box takes nothing, so leaving it cannot raise a complaint about an empty field.
    /// </summary>
    private void CommitShotDistanceIfChanged()
    {
        string shown = session.State.ShotDistanceInches is { } inches ? UnitSettings.DistanceFromInches(inches, ChosenDistanceUnit()).ToString("0.###", CultureInfo.InvariantCulture) : "";
        if ((shotDistance.Text ?? "").Trim() != shown && !string.IsNullOrWhiteSpace(shotDistance.Text))
        {
            SetShotDistanceFromBox();
        }
    }

    internal void SetShotDistanceFromBox()
    {
        var unit = ChosenDistanceUnit();
        if (double.TryParse(shotDistance.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && d > 0)
        {
            session.SetShotDistance(UnitSettings.DistanceToInches(d, unit));
            settingsStore.RememberDistance(UnitSettings.DistanceToInches(d, unit));
            OfferRecent();
        }
        else
        {
            problem.Text = "Enter the shot distance as a number of " + UnitSettings.Symbol(unit) + ".";
        }
    }

    /// <summary>
    /// The unit the shot distance box is being typed in, NOTES-FROM-PLANNING.md entry 131 section 3.3: the choice beside the number, falling
    /// back to the Settings unit before anything has been chosen.
    /// </summary>
    private DistanceUnit ChosenDistanceUnit() => shotDistanceUnit.SelectedIndex >= 0 ? (DistanceUnit)shotDistanceUnit.SelectedIndex : units.Distance;

    /// <summary>
    /// Changing the unit beside the box rewrites the number in the new unit rather than reading the old number as the new one. A person who
    /// typed 100 yards and then chose metres means the same distance said differently, not a hundred metres, and the marking is not touched.
    /// </summary>
    private void ShotDistanceUnitChosen()
    {
        if (!showingUnits && session.State.ShotDistanceInches is { } inches)
        {
            shotDistance.Text = UnitSettings.DistanceFromInches(inches, ChosenDistanceUnit()).ToString("0.###", CultureInfo.InvariantCulture);
        }

        OfferRecent();
    }

    /// <summary>
    /// Suggestion 83 (Alan's yes, 2026-12-12): the recent calibers and shot distances offered again under their boxes, as kept now, the
    /// phone's included, since both keep them in the same settings. A click sets one, as Set would; nothing is filled in by itself.
    /// </summary>
    private void OfferRecent()
    {
        recentCalibres.Children.Clear();
        foreach (string used in settingsStore.LoadRecentCalibres())
        {
            recentCalibres.Children.Add(Button(used, () =>
            {
                bool was = choosingCalibre;
                choosingCalibre = true;
                try
                {
                    calibreBox.IsDropDownOpen = false;
                    calibreBox.Text = used;
                }
                finally
                {
                    choosingCalibre = was;
                }

                SetCalibreFromBox();
            }));
        }

        recentCalibres.IsVisible = recentCalibres.Children.Count > 0;
        recentDistances.Children.Clear();
        var unit = ChosenDistanceUnit();
        foreach (double inches in settingsStore.LoadRecentDistances())
        {
            string number = UnitSettings.DistanceFromInches(inches, unit).ToString("0.###", CultureInfo.InvariantCulture);
            recentDistances.Children.Add(Button($"{number} {UnitSettings.Symbol(unit)}", () =>
            {
                shotDistance.Text = number;
                SetShotDistanceFromBox();
            }));
        }

        recentDistances.IsVisible = recentDistances.Children.Count > 0;
    }

    /// <summary>The recent calibers and distances offered, as their buttons read, for the headless tests.</summary>
    internal (IReadOnlyList<string> Calibres, IReadOnlyList<string> Distances) RecentOffered =>
        ([.. recentCalibres.Children.OfType<Button>().Select(b => b.Content as string ?? "")], [.. recentDistances.Children.OfType<Button>().Select(b => b.Content as string ?? "")]);

    /// <summary>The centre's offset from the aim in the screen's units, with its angle when the shot distance is known.</summary>
    private string CentreLine(PointD centre)
    {
        double? distance = session.State.ShotDistanceInches;
        string across = centre.X >= 0 ? "right" : "left", down = centre.Y >= 0 ? "low" : "high";
        string text = $"Center from aim: {units.Length(Math.Abs(centre.X))} {across}, {units.Length(Math.Abs(centre.Y))} {down}";
        return Aim.AngleText(Math.Abs(centre.X), distance) is { } x ? $"{text} ({x} {across}, {Aim.AngleText(Math.Abs(centre.Y), distance)} {down})" : text;
    }

    /// <summary>The centre from aim as a figure row: its angle first when there is a distance, and the offsets on the paper beneath.</summary>
    private Control CentreRow(PointD centre)
    {
        var (value, detail) = CentreTexts(centre);
        return Kept("Center from aim", value, [], beneath: detail);
    }

    /// <summary>
    /// A group's size as a figure shows it, NOTES-FROM-PLANNING.md entry 189 section 3, Unholy: "if the target is not at 100 yards it should
    /// be giving data corrected for 100 yards that most people are familiar with." Where the distance is known the angle leads, in the
    /// chosen angular unit, because an angle is what makes groups shot at different distances comparable, and the size on the paper is
    /// beneath it, saying at what distance. Without a distance there is no angle and the size on the paper is the figure, never a guess.
    /// A one-distance shooter can put the size on the paper first in Settings.
    /// </summary>
    private (string Value, string? Beneath) Sized(double inches, double? distance) =>
        Sized(units.Length(inches), Aim.AngleText(inches, distance), distance);

    /// <summary>Width by height the same way: both angles, or both sizes on the paper.</summary>
    private (string Value, string? Beneath) SizedPair(double width, double height, double? distance) =>
        Sized($"{units.Number(width)} \u00d7 {units.Length(height)}",
            Aim.Angle(width, distance) is { } across ? $"{across.ToString("0.00", CultureInfo.InvariantCulture)} \u00d7 {Aim.AngleText(height, distance)}" : null, distance);

    private (string Value, string? Beneath) Sized(string onPaper, string? angle, double? distance)
    {
        if (angle is null || distance is not { } d)
        {
            return (onPaper, null);
        }

        string paper = $"{onPaper} on the paper at {units.DistanceText(d)}";
        return sizeOnPaperFirst ? (onPaper, angle) : (angle, paper);
    }

    /// <summary>
    /// A figure kept in view on the analysis panel, NOTES-FROM-PLANNING.md entry 169 sections 1 and 4: its value at the panel's figure size,
    /// and its angle, interval and the figure without exclusions in a tooltip rather than on lines of their own. The report still prints
    /// those lines in full.
    /// </summary>
    private static Control Kept(string name, string value, IEnumerable<string?> details, bool headline = false, string? beneath = null)
    {
        var row = Readout(name, value, headline ? Tokens.LeadValueSize : Tokens.ValueSize, FontWeight.Medium, labelAtTop: true, headline: headline);
        string tip = string.Join("\n", details.Where(d => !string.IsNullOrWhiteSpace(d)));
        if (tip.Length > 0)
        {
            ToolTip.SetTip(row, tip);
            Avalonia.Automation.AutomationProperties.SetHelpText(row, tip);
        }

        // Entry 189 section 3: the figure's other form, smaller, beneath it: the size on the paper under an angle, or the angle under a size.
        return beneath is null
            ? row
            : new StackPanel { Children = { row, UnitTap.Attach(new TextBlock { Text = beneath, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Right, Classes = { AppStyles.Secondary } }, name) } };
    }

    /// <summary>The smaller line beneath each figure kept in view, for the headless tests.</summary>
    internal IReadOnlyList<string> KeptBeneath => [.. statistics.GetLogicalDescendants().OfType<StackPanel>()
        .Where(s => s.Children.Count == 2 && s.Children[0] is DockPanel && s.Children[1] is TextBlock)
        .Select(s => ((TextBlock)s.Children[1]).Text ?? "")];

    /// <summary>The "figure" readouts kept in view and their tooltips, for the headless tests.</summary>
    internal IReadOnlyList<(string Name, string Value, string? Tip)> KeptFigures => [.. statistics.GetLogicalDescendants().OfType<DockPanel>()
        .Where(d => d.Children.Count == 2 && d.Children[0] is TextBlock && d.Children[1] is TextBlock)
        .Select(d => (((TextBlock)d.Children[0]).Text ?? "", ((TextBlock)d.Children[1]).Text ?? "", ToolTip.GetTip(d) as string))];

    /// <summary>The Advanced section, for the headless tests.</summary>
    internal Expander AdvancedPanel => advancedPanel;

    private void RememberOpen(string item, bool open)
    {
        whyOpen[item] = open;
        settingsStore.SaveWhyOpen(item, open);
    }

    /// <summary>The canvas, for the headless tests.</summary>
    internal MarkingCanvas Canvas => canvas;

    /// <summary>The status line, for the headless tests.</summary>
    internal string StatusText => status.Text ?? "";

    /// <summary>The list of shots, for the headless tests.</summary>
    internal StackPanel ShotList => shotList;

    /// <summary>For the screenshot walk: the open row of the Shots list scrolled into view.</summary>
    internal void BringShotsIntoView()
    {
        shotList.Children.OfType<Border>().FirstOrDefault()?.BringIntoView();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        shotList.Children.OfType<Grid>().FirstOrDefault()?.BringIntoView();
    }

    /// <summary>The disclosure holding the reference figures, for the headless tests.</summary>
    internal Expander MoreFigures => moreFiguresPanel;

    /// <summary>
    /// A shot's name as the image and the list show it, NOTES-FROM-PLANNING.md entry 75: its bull's number, lettered when the bull holds more
    /// than one, or the word unassigned. On a plain group with no bulls there is no printed number, and the shot is named by where it is.
    /// </summary>
    internal string ShotLabelFor(int id) => ShotLabel(id);

    /// <summary>A shot as a sentence names it, "the shot on bull 7" (entry 376 section A6), for the headless tests.</summary>
    internal string ShotInSentenceFor(int id) => ShotNameLower(id);

    /// <summary>Entry 376 section A6: a shot's name in words, "Bull 7" or "Bull 7, shot 2", or "Shot at ..." on a plain group.</summary>
    private string ShotName(int id) => ShotLabels.For(session.State).FirstOrDefault(l => l.ShotId == id)?.Name is { } name ? ShotLabels.Start(name) : "Shot " + ShotLabel(id);

    private string ShotNameLower(int id) => ShotLabels.For(session.State).FirstOrDefault(l => l.ShotId == id)?.Name is { } name ? ShotLabels.InSentence(name) : "shot " + ShotLabel(id);

    private string ShotLabel(int id)
    {
        var state = session.State;
        return ShotLabels.For(state).FirstOrDefault(l => l.ShotId == id) is { Text: { } text } ? text : state.Find(id) is { } shot ? WhereOnTarget(state, shot.Image) : "";
    }

    /// <summary>Where a shot is, on the target in the display unit when there is a scale and in image pixels otherwise.</summary>
    private string WhereOnTarget(MarkingState state, PointD image) => state.Scale is { } scale && scale.ToTarget(image) is var at
        ? $"at {units.Number(at.X)}, {units.Length(at.Y)}"
        : string.Create(CultureInfo.InvariantCulture, $"at {image.X:0}, {image.Y:0} px");

    /// <summary>The session, for the headless tests.</summary>
    internal MarkingSession Session => session;

    /// <summary>
    /// Opens an image. It is decoded once through OpenCV without applying EXIF orientation, the same decode the pipeline measures, and
    /// shown from those same pixels, so a mark on the screen is a mark on the pixels the statistics and the detector use. The view then
    /// turns as the image's orientation tag asks (NOTES-FROM-PLANNING.md entry 24 section 4), which moves no pixel and no position;
    /// Rotate left and Rotate right turn it further on any image, tagged or not (entry 26).
    /// </summary>
    public void OpenImage(string path) => OpenImageLoaded(path, ImageLoader.LoadForEditor(path));

    /// <summary>
    /// Entry 501: in the Mac App Store copy's sandbox, a picture opened from anywhere the person chose is reachable only while that choice
    /// holds, and a session reopens its picture by path later. So it is copied into GroupLab's own <c>originals</c> folder, named by its
    /// SHA-256 so one picture is kept once, and that copy is the path from here on. Elsewhere the picture stays where it is.
    /// </summary>
    internal string KeptHere(string path)
    {
        if (!AppInfo.Sandboxed)
        {
            return path;
        }

        try
        {
            string folder = Path.Combine(Path.GetDirectoryName(settingsStore.Path) ?? Path.GetTempPath(), "originals");
            string full = Path.GetFullPath(path);
            if (full.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                return path;
            }

            string sha;
            using (var stream = File.OpenRead(full))
            {
                sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)).ToLowerInvariant();
            }

            Directory.CreateDirectory(folder);
            string kept = Path.Combine(folder, sha + Path.GetExtension(full).ToLowerInvariant());
            if (!File.Exists(kept))
            {
                File.Copy(full, kept + ".part", overwrite: true);
                File.Move(kept + ".part", kept, overwrite: true);
            }

            return kept;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "file.keep", e);
            return path;
        }
    }

    /// <summary>The image <see cref="ImageLoader.LoadForEditor"/> decoded, shown; question 43 decodes it off this thread first.</summary>
    private void OpenImageLoaded(string path, (GrayImage Grey, GrayImage MaxChannel, OpenCvSharp.Mat Colour, ImageMetadata Metadata) loaded)
    {
        // Entry 130 section 6 item 1: one read and one decode. This used to read the file three times and decode it three times, which on
        // a 600 dpi letter scan is three passes over 34 megapixels where the command line makes one.
        var (image, max, colour, meta) = loaded;
        using var colourImage = colour;
        path = KeptHere(path);

        // Entry 357 section 1: the picture open until now is left, and under "Send everything I open" it goes in the state it was left in.
        LeavePicture(closing: false);
        NotAPool();

        // A new image is a new session. Found by entry 243: opening a second sheet by Open, drop or paste kept the first one's session, and
        // analyzing the second saved it over the first. Reopening a saved session sets it again after this.
        currentSession = null;
        // Entry 356: a new picture leaves no problem of the last one open, and reading harder is offered afresh.
        ForgetSheetProblem();
        readHarderRan = false;
        OpenCvSharp.Cv2.ImEncode(".png", colourImage, out byte[] png);
        using var stream = new MemoryStream(png);
        grey = image;
        valueImage = max;
        metadata = meta;
        artwork = null;
        statedSize = StatedSheetSize.Beside(path);
        // NOTES-FROM-PLANNING.md entry 140: a new image is a new target, and nothing from the last one is used silently.
        //
        // The calibre used to carry over, on the reasoning of entry 78 section 4 that detection on opening could use it. What that actually
        // did was measure one sheet's holes against another sheet's bullet: Alan opened a 6.5 mm sheet after a smaller one and every one of
        // its fifteen holes was flagged "possibly two holes" at 2.0 to 2.36 holes' area, with sixteen review items on a sheet that had
        // nothing wrong with it. A review queue that cries wolf teaches people to ignore it, which costs more than the convenience was worth.
        //
        // So it is offered instead. LastSetup holds what the previous sheet was shot with, and the button says what it would copy.
        lastSetup = session.State.Bulls.Count > 0 || session.State.Shots.Count > 0
            ? new Setup(session.State.Rifle, session.State.Barrel, session.State.Load, session.State.Calibre, session.State.ShotDistanceInches)
            : lastSetup;
        session.Open(path, meta.Orientation);
        // Error report 77: tapping bulls, or a bull chosen, was the last sheet's and ends with it.
        StopTappingBulls();

        // The boxes that hold one sheet's own facts are emptied with it, or they would still read the last sheet's numbers over a state that
        // no longer has them.
        roundsFired.Text = "";
        calibreBox.Text = "";
        shotDistance.Text = "";
        distanceNotKnown = false;
        roundsNotKnown = false;
        // Entry 407 section 6: the last sheet's paper and backing carry to this one, unless the person turned that off.
        var material = settingsStore.LoadMaterial();
        bindingTarget = true;
        paperChoice.SelectedItem = material.Remember ? material.Paper : null;
        backingChoice.SelectedItem = material.Remember ? material.Backing : null;
        bindingTarget = false;
        if (material.Remember && (material.Paper ?? material.Backing) is not null)
        {
            session.Load(session.State with { Paper = material.Paper, Backing = material.Backing });
        }

        ApplyNewTargetDefaults();

        detectedState = null;
        plotDefinition = null;
        printerPanel.IsVisible = false;
        registrationResidual = null;
        savedMarking = null;
        // A new sheet is a new question: entry 131 section 6.3's gate asks again, because the calibre is a property of this group and not of
        // the session, and a person who answered for the last sheet has said nothing about this one.
        calibreConfirmed = false;
        SetAnalysing(false);
        // Entry 41 section 2: the file's name, a salted hash of its path, and the whitelisted image facts, never its metadata block.
        DiagnosticLog.Info("image.open", [.. DiagnosticLog.File(path), .. ImageFacts.Of(meta)]);
        PictureOpened(path);
        canvas.SetImage(new Bitmap(stream), max);
        int turns = session.State.ViewQuarterTurns;
        string orientation = ViewRotation.ExifMirrors(meta.Orientation)
            ? " Its orientation tag asks for a mirror image, which is not applied; rotate it if it needs turning."
            : turns != 0 ? string.Create(CultureInfo.InvariantCulture, $" Turned {90 * turns} degrees as its orientation tag asks.") : "";
        status.Text = string.Create(CultureInfo.InvariantCulture, $"{Path.GetFileName(path)}, {image.Width} by {image.Height} px{(meta.IsCamera ? $", {meta.CameraModel}" : "")}.{orientation} Set a scale, mark the point of aim, then tap each impact.");
        if (statedSize is { } stated)
        {
            status.Text += $" Its provenance record gives the sheet as {stated.Text}, which the rectangle tool offers as the reference.";
        }

        Refresh();
        if (DetectOnOpen)
        {
            DetectionTask = Detect(automatic: true);
        }
    }

    /// <summary>Whether opening an image runs detection on it, NOTES-FROM-PLANNING.md entry 76 section 4. The headless tests turn it off by default.</summary>
    internal static bool DetectOnOpenByDefault { get; set; } = true;

    internal bool DetectOnOpen { get; set; } = DetectOnOpenByDefault;

    /// <summary>The detection started last, for the headless tests to wait on.</summary>
    internal Task? DetectionTask { get; private set; }

    /// <summary>
    /// What the status says the moment Cancel is pressed, NOTES-FROM-PLANNING.md entry 77 section 5: cancelling takes effect between stages, so
    /// the text names the longest a stage runs, lest a Cancel that has worked look ignored. The longest measured is hole detection on Alan's
    /// 35 megapixel scan at 600 DPI, 5.6 s on the development machine.
    /// </summary>
    internal const string CancellingText = "Canceling. The step in progress finishes first, which can take up to about 6 seconds on a 600 DPI scan.";

    /// <summary>Stops the detection in progress at its next stage; what it had not yet applied is dropped.</summary>
    internal void CancelDetection()
    {
        if (detection is null)
        {
            return;
        }

        detection.Cancel();
        cancelDetection.IsEnabled = false;
        status.Text = CancellingText;
    }

    /// <summary>
    /// Reopens a saved marking: its image, its marks, and the view turned the way it was left (NOTES-FROM-PLANNING.md entry 26 point 4).
    /// A file whose frame convention is unknown is refused with the reason, and a version 1 file is migrated with a note.
    /// </summary>
    public void OpenMarking(string path)
    {
        MarkingState state;
        IReadOnlyList<string> notes;
        try
        {
            (state, notes) = MarkingFile.Read(File.ReadAllText(path));
        }
        catch (MarkingFileException ex)
        {
            problem.Text = ex.Message;
            ShowProblem("The marking did not open", ex.Message);
            DiagnosticLog.Exception(LogLevel.Warn, "file.open", ex, [.. DiagnosticLog.File(path), ("kind", "marking")]);
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A marking moved or deleted since it was chosen: say so rather than let the read tear the window down.
            problem.Text = "The marking could not be read: " + ex.Message;
            ShowProblem("The marking did not open", problem.Text);
            DiagnosticLog.Exception(LogLevel.Warn, "file.open", ex, [.. DiagnosticLog.File(path), ("kind", "marking")]);
            return;
        }

        // Entry 383: the photo beside the marking file first, by its name, then the full path an older file holds; failing both, the person
        // is told plainly and asked for the photo, never left with nothing happening.
        if (MarkingFile.FindImage(path, state.ImagePath, File.Exists) is not { } image)
        {
            DiagnosticLog.Warn("file.open", [.. DiagnosticLog.File(path), ("kind", "marking"), ("reason", "its image is missing")]);
            _ = AskForMarkingImage(path, state, notes);
            return;
        }

        OpenMarkingWith(path, state, notes, image);
    }

    /// <summary>Entry 383: what the person is told when a marking's photo is not beside it, and the title of the picker that asks for it.</summary>
    internal static string PhotoNotFound(string? name) =>
        $"The photo {MarkingFile.ImageName(name) ?? "this marking was made on"} was not found next to the marking file. Choose the photo to reopen the marking.";

    /// <summary>Entry 383: the photo chosen by hand; the tests replace it, as the picker cannot be driven headless.</summary>
    internal Func<string, Task<string?>>? PickMarkingImage { get; set; }

    private async Task<string?> PickMarkingImageFromDisk(string title)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = [FilePickerFileTypes.ImageAll, FilePickerFileTypes.All],
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    private async Task AskForMarkingImage(string path, MarkingState state, IReadOnlyList<string> notes)
    {
        string said = PhotoNotFound(state.ImagePath);
        problem.Text = said;
        status.Text = said;
        if (await (PickMarkingImage ?? PickMarkingImageFromDisk)(said) is { } chosen && File.Exists(chosen))
        {
            problem.Text = "";
            OpenMarkingWith(path, state, notes, chosen);
            return;
        }

        Failed("The photo was not found", said.Replace(" Choose the photo to reopen the marking.", " Put the photo beside the marking file, or choose it when asked, to reopen the marking.", StringComparison.Ordinal));
    }

    private void OpenMarkingWith(string path, MarkingState state, IReadOnlyList<string> notes, string image)
    {
        DiagnosticLog.Info("file.open", [.. DiagnosticLog.File(path), ("kind", "marking"), ("shots", state.Shots.Count)]);
        state = state with { ImagePath = image };
        OpenImage(image);
        if (metadata?.Orientation != state.ExifOrientation)
        {
            notes = [.. notes, "The image's orientation tag is not the one recorded in the marking. The marks are in stored pixels, so they stand, but check it is the same image."];
        }

        session.Load(state);
        MarkingIsSaved();
        status.Text = "Reopened " + Path.GetFileName(path) + "." + (notes.Count > 0 ? " " + string.Join(" ", notes) : "");
    }

    internal void SetCalibreFromBox()
    {
        // Entry 107 section 1: a diameter in inches, or in millimetres marked mm, and nothing else; anything else is refused with what to type.
        var calibre = Calibre.Parse(calibreBox.Text, out string? why);
        if (why is not null)
        {
            calibreNote.Text = why;
            return;
        }

        if (calibre is not null)
        {
            // Entry 192, Unholy's five "crashes": Set pressed with the list open wrote the box's text from inside its own update, which closed
            // the list over a selection it no longer held and threw in Avalonia. The first press was lost and the second worked. The list is
            // closed before the text changes, and the text written here is not taken for typing, so the suggestions are not remade under it.
            bool was = choosingCalibre;
            choosingCalibre = true;
            try
            {
                calibreBox.IsDropDownOpen = false;
                calibreBox.Text = calibre.Name;
            }
            finally
            {
                choosingCalibre = was;
            }
        }

        bool untouched = detectedState is not null && ReferenceEquals(session.State, detectedState);
        bool changed = calibre?.DiameterInches != session.State.Calibre?.DiameterInches;
        calibreConfirmed = true;
        session.SetCalibre(calibre);
        if (calibre is not null)
        {
            // Suggestion 83: kept to offer again, here and on the phone.
            settingsStore.RememberCalibre(calibreBox.Text);
            OfferRecent();
        }
        if (!changed || calibre is null || detectedState is null)
        {
            return;
        }

        // Entry 78 section 4: the calibre decides whether a blob too small for two holes is split, so marks found without it are found again
        // with it, but only while nobody has corrected them.
        if (untouched)
        {
            DetectionTask = Detect(automatic: false);
            status.Text = CalibreRedetectText;
        }
        else
        {
            status.Text = CalibreAfterCorrectionsText;
        }
    }

    /// <summary>Entry 314 section 1: the caliber box offers calibers, cartridges or both from now on, and remembers it.</summary>
    internal void SetCaliberList(CaliberList list)
    {
        if (list == caliberList)
        {
            return;
        }

        caliberList = list;
        settingsStore.SaveCaliberList(list);
        calibreSuggestedFor = calibreBox.Text;
        calibreBox.ItemsSource = CaliberChoices.Suggest(calibreBox.Text, list);
        DiagnosticLog.Info("settings.caliberList", ("list", list.ToString()));
    }

    /// <summary>The suggestion list inside the caliber box, found when its template is applied.</summary>
    private Avalonia.Controls.Primitives.SelectingItemsControl? calibreList;

    /// <summary>A suggestion chosen: into the box, the list closed, and set, in one action. A trap line such as "not the same as" is not a caliber.</summary>
    internal void ChooseCalibreSuggestion(string? chosen)
    {
        if (choosingCalibre || chosen is null || chosen.StartsWith("not the same as", StringComparison.Ordinal))
        {
            return;
        }

        choosingCalibre = true;
        try
        {
            calibreBox.IsDropDownOpen = false;
            calibreBox.Text = chosen;
            SetCalibreFromBox();
        }
        finally
        {
            choosingCalibre = false;
        }
    }

    /// <summary>What the caliber box's list has highlighted, and whether it was found, for the headless tests.</summary>
    internal string CalibreHighlighted => calibreList is null ? "(no list)" : calibreList.SelectedItem as string ?? "(nothing)";

    /// <summary>The caliber box itself, for the headless tests that type into it and click its suggestions.</summary>
    internal AutoCompleteBox CalibreBox => calibreBox;

    /// <summary>Types a calibre into the box and presses Set, for the headless tests.</summary>
    internal void EnterCalibre(string text)
    {
        calibreBox.Text = text;
        SetCalibreFromBox();
    }

    internal const string CalibreRedetectText = "Detecting again with the caliber, which keeps a mark too small to be two holes in one piece.";

    internal const string CalibreAfterCorrectionsText = "The caliber is used in finding holes from the next Detect, which would replace the corrections made here.";

    private async Task OpenMarkingDialog()
    {
        DiagnosticLog.Info("dialog.open", ("dialog", "open-marking"));
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open a saved marking",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("GroupLab markings") { Patterns = ["*.json"] }],
        });
        DiagnosticLog.Info("dialog.result", ("dialog", "open-marking"), ("chosen", files.Count > 0));
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
        {
            Leaving(() => OpenMarking(path));
        }
    }

    /// <summary>
    /// A direction in target axes as the screen shows it. A single reference length's axes are the stored image's, so "right" and
    /// "low" turn with the view; a rectangle's axes are its own tapped sides and a sheet's are its page, so they do not (entry 26).
    /// </summary>
    private PointD AsDisplayed(PointD vector) =>
        session.State.Scale?.AxesFollowImage == true ? ViewRotation.VectorToDisplay(vector, session.State.ViewQuarterTurns) : vector;

    /// <summary>A probability as a person says it, "one time in forty", for the aspect line of NOTES-FROM-PLANNING.md entry 76 section 1.</summary>
    internal static string HowOften(double probability) => probability switch
    {
        < 0.001 => "less than one time in a thousand",
        < 0.5 => string.Create(CultureInfo.InvariantCulture, $"one time in {Math.Round(1 / probability):0}"),
        < 0.995 => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(probability * 100):0} times in a hundred"),
        _ => "almost always",
    };

    /// <summary>An axis angle, degrees from x toward y, as the screen shows it, in [0, 180).</summary>
    private double DisplayedAngle(double degrees)
    {
        var v = AsDisplayed(new PointD(Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180)));
        double angle = Math.Atan2(v.Y, v.X) * 180 / Math.PI;
        return ((angle % 180) + 180) % 180;
    }

    private async Task OpenImageDialog()
    {
        DiagnosticLog.Info("dialog.open", ("dialog", "open-image"));
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open a photograph or scan of a target",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Images") { Patterns = PicturePatterns }],
        });
        DiagnosticLog.Info("dialog.result", ("dialog", "open-image"), ("chosen", files.Count > 0));
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
        {
            // Entry 140 section 1.4: the sheet that is about to be thrown away asks first, where it holds edits nobody has saved.
            Leaving(() => _ = OpenImageSafely(path));
        }
    }

    /// <summary>
    /// The automatic path for a GroupLab sheet: the sheet names its definition, then registration, detection and assignment run on a
    /// background thread, and the result loads as ordinary marks the user can correct. A failure is shown as a prominent message, never only
    /// in the trace (DESIGN.md section 19).
    /// <para>
    /// NOTES-FROM-PLANNING.md entry 76 section 4: opening an image runs this on its own. When the image is not a sheet GroupLab recognises it
    /// does nothing and says so, rather than asking for a definition; the button runs it again and still asks. While it runs the status line
    /// shows it and it can be cancelled. Opening another image cancels it, and a result for an image no longer open is never applied.
    /// </para>
    /// </summary>
    private async Task Detect(bool automatic)
    {
        if (grey is null || valueImage is null || metadata is null)
        {
            Failed("There is no picture open", "Open an image first.");
            return;
        }

        detection?.Cancel();
        using var cancel = new CancellationTokenSource();
        detection = cancel;
        var token = cancel.Token;
        var (g, v, m) = (grey, valueImage, metadata);
        var trace = new TraceRecorder();
        ClearStages();
        Follow(trace, cancel);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        detectionProgress.IsVisible = cancelDetection.IsVisible = cancelDetection.IsEnabled = true;
        try
        {
            await Detect(automatic, g, v, m, trace, clock, token);
        }
        catch (OperationCanceledException)
        {
            DiagnosticLog.Info("detect.cancel", ("automatic", automatic));
            if (ReferenceEquals(g, grey))
            {
                status.Text = "Detection canceled. Choose Detect on a GroupLab sheet to run it again.";
            }
        }
        finally
        {
            CrashReporter.InFlight = null;
            if (ReferenceEquals(detection, cancel))
            {
                detection = null;
                detectionProgress.IsVisible = cancelDetection.IsVisible = false;
            }
        }
    }

    /// <summary>
    /// Entry 243 section 3.2: each stage as it finishes goes on the timeline and says, in the status line, what the analysis is doing next,
    /// while this run is still the one running.
    /// </summary>
    private void Follow(TraceRecorder trace, CancellationTokenSource run) => trace.Filed += record => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        AddStage(record);
        if (ReferenceEquals(detection, run) && GroupLab.Core.Trace.StageWords.After(record.Stage) is { } next)
        {
            status.Text = readingWords + next;
        }
    });

    private async Task Detect(bool automatic, GrayImage g, GrayImage v, ImageMetadata m, TraceRecorder trace, System.Diagnostics.Stopwatch clock, CancellationToken token)
    {
        status.Text = "Reading the sheet's codes…";

        // Entry 41 section 5: a crash during detection carries the stages that ran, which already hold the resolved parameters and decisions.
        CrashReporter.InFlight = trace;
        detectionMetadata = m;
        // Entry 354 section 2: the person's own sheets are looked for by their codes too, not only offered once the codes have failed.
        var candidates = ShippedDefinitions().Concat(ownSheets.List().Select(s => s.Definition)).ToList();
        var identity = await Task.Run(() => SheetIdentification.Identify(g, candidates, new OpenCvSharpBackend(), trace, token), token);
        CrashReporter.InFlight = null;
        token.ThrowIfCancellationRequested();
        DiagnosticLog.Info("detect.identify", ("definition", identity.DefinitionId), ("tile", identity.TileIndex), ("codes", identity.CodesRead), ("failure", identity.Failure), ("automatic", automatic));

        // Entry 35 section 6 item 3: the sheet names its own definition. Entry 115 section 4: when its codes cannot, because they did not
        // print or the picture cut them off, the screen asks which sheet it is by name, rather than stopping with the identity as the reason.
        if (identity.Definition is not { } named)
        {
            // Entry 340 section 1: a target GroupLab did not print may be a store-bought one it knows, named, its bulls placed and scaled.
            if (await RecognizeStoreTarget(g, token))
            {
                return;
            }

            // Entry 356 section 5: a picture that looks like a GroupLab sheet and would not read is a problem; anything else is a target
            // GroupLab has not been told about, which is not one.
            var look = await Task.Run(() => SheetLook.Of(g, new OpenCvSharpBackend(), identity.CodesRead), token);
            token.ThrowIfCancellationRequested();
            var outcome = SheetOpening.Decide(identity, false, () => look);
            LastOpening = outcome;
            DiagnosticLog.Info("detect.opening", ("outcome", outcome.ToString()), ("markers", look.Markers), ("codes", look.Codes.Count), ("read", look.CodesRead));
            if (!ReferenceEquals(g, grey))
            {
                return;
            }

            if (outcome == OpeningOutcome.LooksLikeGroupLab)
            {
                NoteFailedRead(identity.Failure ?? "the sheet's codes could not be read", trace);
                ShowSheetProblem(g, v, m, identity, look);
            }
            else
            {
                AskWhichTargetIsThis(g, v, m);
            }

            return;
        }

        status.Text = automatic ? $"Recognized {named.Name}. Registering and detecting…" : "Registering and detecting…";
        CrashReporter.InFlight = trace;
        var calibre = session.State.Calibre;
        var printer = settingsStore.PrinterForPhotos(named.Page.Size);
        // An interactive run keeps each stage's picture for the timeline; a batch run never asks, so it pays nothing (DESIGN.md section 19).
        var result = await Task.Run(() => AutomaticMarking.Run(g, v, m, named, new OpenCvSharpBackend(), trace, token, calibre, artefacts: true, printer: printer), token);
        CrashReporter.InFlight = null;
        token.ThrowIfCancellationRequested();
        LogDetection(result, trace, clock.ElapsedMilliseconds);
        if (ReferenceEquals(g, grey))
        {
            ApplyDetection(result);
        }
    }

    /// <summary>
    /// Entry 115 section 4: the sheet's codes could not be read, so the screen asks which sheet it is, by name, from the library and the
    /// person's own sheets. A sheet with no codes registers off its markers exactly as any other does. Marking it by hand stays beside it.
    /// </summary>
    /// <summary>What opening the picture open now decided, where its codes named no sheet, for the headless tests.</summary>
    internal OpeningOutcome? LastOpening { get; private set; }

    private void OfferTheSheet(GrayImage g, GrayImage v, ImageMetadata m, string? why, string? named = null)
    {
        pendingDetection = (g, v, m);
        var sheets = ShippedDefinitions().Concat(ownSheets.List().Select(s => s.Definition))
            .GroupBy(d => d.Name, StringComparer.Ordinal).Select(group => group.First()).OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        pendingSheets = sheets;
        sheetChoice.ItemsSource = sheets.Select(d => d.Name).ToList();
        sheetChoice.SelectedIndex = sheets.Count > 0 ? 0 : -1;
        sheetChooser.IsVisible = true;
        // Entry 354 section 2: codes that were read and named a sheet this computer does not have are not codes that could not be read, and
        // saying they could not be read sent the person looking for a fault in their photograph.
        if (why is null && named is null)
        {
            // Entry 356 section 5: the person said it is a GroupLab sheet, so this is a question and not a failure.
            status.Text = "Which GroupLab sheet is it?";
            problem.Text = "Choose it below, or take the picture again with its corner codes in view. A sheet whose codes cannot be read still registers from its markers.";
            DiagnosticLog.Info("detect.offer", ("sheets", sheets.Count), ("failure", "asked"));
            return;
        }

        status.Text = named is null ? "GroupLab could not read this sheet's codes. Which sheet is it?" : $"This sheet's codes name {named}, which GroupLab does not have. Which sheet is it?";
        problem.Text = named is null
            ? $"GroupLab looked for the square codes near the sheet's corners, which name the sheet, and could not read them ({why}). A sheet whose codes did not print cleanly, or that the picture cut off, still registers from its markers: choose which sheet it is, or mark it by hand. A flat scan at 300 dpi reads the codes most reliably."
            : $"GroupLab read the square codes near the sheet's corners. They name {named}, which is not among the sheets on this computer, and the description of the sheet they carry could not be read ({why}). If you made this sheet with the target generator, make it again with the same settings, choose Save to your own sheets, and open the picture again; or choose which sheet it is below, or mark it by hand.";
        DiagnosticLog.Info("detect.offer", ("sheets", sheets.Count), ("failure", why));
    }

    /// <summary>Detects the image waiting for a sheet, with the sheet the person chose.</summary>
    internal async Task DetectAsTheChosenSheet()
    {
        if (pendingDetection is not { } waiting || sheetChoice.SelectedIndex < 0 || pendingSheets.Count == 0)
        {
            return;
        }

        var chosen = pendingSheets[Math.Min(sheetChoice.SelectedIndex, pendingSheets.Count - 1)];
        await DetectAs(chosen, waiting);
    }

    /// <summary>Registers and detects the waiting picture as <paramref name="chosen"/>: a sheet chosen by name, or named by reading harder.</summary>
    private async Task DetectAs(GroupLab.Core.Gltd.Model.TargetDefinition chosen, (GrayImage Grey, GrayImage Value, ImageMetadata Metadata) waiting)
    {
        sheetChooser.IsVisible = false;
        ForgetSheetProblem();
        pendingDetection = null;
        problem.Text = "";
        status.Text = $"Registering and detecting as {chosen.Name}…";
        var trace = new TraceRecorder();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var calibre = session.State.Calibre;
        var printer = settingsStore.PrinterForPhotos(chosen.Page.Size);
        detectionMetadata = waiting.Metadata;

        // Entry 243 section 3.2: the same progress and Cancel as a sheet that named itself; this path had neither.
        detection?.Cancel();
        using var cancel = new CancellationTokenSource();
        detection = cancel;
        var token = cancel.Token;
        ClearStages();
        Follow(trace, cancel);
        detectionProgress.IsVisible = cancelDetection.IsVisible = cancelDetection.IsEnabled = true;
        try
        {
            var result = await Task.Run(() => AutomaticMarking.Run(waiting.Grey, waiting.Value, waiting.Metadata, chosen, new OpenCvSharpBackend(), trace, token, calibre, artefacts: true, printer: printer), token);
            token.ThrowIfCancellationRequested();
            LogDetection(result, trace, clock.ElapsedMilliseconds);
            if (ReferenceEquals(waiting.Grey, grey))
            {
                ApplyDetection(result);
            }
        }
        catch (OperationCanceledException)
        {
            DiagnosticLog.Info("detect.cancel", ("automatic", false));
            status.Text = "Detection canceled. Nothing from it was kept.";
        }
        finally
        {
            if (ReferenceEquals(detection, cancel))
            {
                detection = null;
                detectionProgress.IsVisible = cancelDetection.IsVisible = false;
            }
        }
    }

    /// <summary>Chooses the sheet by name and detects with it, as the panel's button does, for the headless tests.</summary>
    internal async Task ChooseTheSheet(string name)
    {
        sheetChoice.SelectedIndex = Math.Max(0, pendingSheets.ToList().FindIndex(d => d.Name == name));
        await DetectAsTheChosenSheet();
    }

    /// <summary>Whether the screen is asking which sheet this is, for the headless tests.</summary>
    internal bool AskingWhichSheet => sheetChooser.IsVisible;

    /// <summary>
    /// The definitions shipped beside the application, the built-in library with the frozen Phase 0 definitions below it, which a sheet's
    /// codes are matched against (NOTES-FROM-PLANNING.md entry 35 section 6 item 3).
    /// </summary>
    private static IReadOnlyList<GroupLab.Core.Gltd.Model.TargetDefinition> ShippedDefinitions() => SheetIdentification.Candidates([Path.Combine(AppContext.BaseDirectory, "targets")]);

    /// <summary>
    /// A detection run in the log, NOTES-FROM-PLANNING.md entry 41 section 3: one line with its summary and how long it took, and at DEBUG every
    /// stage record in the console form DETECTION-PIPELINE.md section 6.3 gives, which already carries the resolved parameters and decisions.
    /// </summary>
    private void LogDetection(AutomaticResult result, TraceRecorder trace, long milliseconds)
    {
        RecordAnalysis(trace);
        lastTrace = trace;
        if (result.Failure is { } failed)
        {
            NoteFailedRead(failed, trace);
        }
        DiagnosticLog.Current.Write(result.Failure is null ? LogLevel.Info : LogLevel.Warn, "detect.run", [("ms", milliseconds), ("stages", trace.Records.Count), ("summary", result.Summary), ("failure", result.Failure)]);
        foreach (var record in trace.Records)
        {
            DiagnosticLog.Current.Write(LogLevel.Debug, "detect.stage", [("stage", record.Stage), ("status", record.Status), ("ms", record.DurationMs)], TraceConsole.Format(record, 3).Split('\n', StringSplitOptions.RemoveEmptyEntries));
        }
    }

    /// <summary>
    /// Loads what the automatic path found on this image as ordinary marks the user can correct, with the sheet's printed artwork for the snap
    /// and the size check, or shows the failure prominently. The Detect button and the screenshot test both come through here.
    /// </summary>
    internal void ApplyDetection(AutomaticResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (PrinterCheck.IsCheckPage(result.Definition))
        {
            // Entry 273: the printer check page is measured by the printer check, not searched for holes.
            status.Text = CheckPageOpened;
            OpenPrinterCheck();
            return;
        }

        if (result.Failure is not null || result.Scale is null)
        {
            // Entry 115 section 4: what to do next, not what failed. Marking it by hand is the way out of every one of them.
            string advice = detectionMetadata is { } read && result.Definition is { } sheet
                ? DetectionAdvice.Failure(result.Measurement, read, sheet) ?? result.Failure ?? "no registration"
                : result.Failure ?? "no registration";
            // Entry 120 section 1: a failure that arrives without a full stop used to run into the next sentence.
            problem.Text = advice.TrimEnd() + (advice.TrimEnd().EndsWith('.') ? " " : ". ") + "You can mark this image by hand instead, against a reference length or rectangle.";
            status.Text = "The sheet could not be read. What to do next is in the panel, and each stage is in Show work.";
            // Entry 356 section 3: the failure in the middle of the window, with the ways on from it.
            if (pendingDetection is null && detectionMetadata is not null && grey is not null && valueImage is not null)
            {
                var (g, v, m) = (grey, valueImage, detectionMetadata);
                ShowProblem("GroupLab could not measure this sheet", problem.Text,
                    (OpeningWords.ChooseSheet, () => OfferTheSheet(g, v, m, result.Failure ?? "no registration")),
                    (OpeningWords.MarkByHand, MarkByHand),
                    (OpeningWords.ShowWhatWentWrong, ShowWhatWentWrong));
            }

            return;
        }

        canvas.MissingMarkers = result.MissingMarkers;
        canvas.Artwork = artwork = result.ExpectedArtwork;
        plotDefinition = result.Definition;
        registrationResidual = result.Measurement.Registration?.RmsResidual / 254;
        session.LoadDetections(result.Scale, result.Bulls, result.Detections, result.Assignment, result.Rejected ?? [], result.Summary, result.Detection, result.Capture, result.SetSheet);
        RememberDetected();
        CopyOfADesignSeenBefore = CopyOfADesign(result.Definition?.Id, result.SetSheet);

        // Entry 163 section 1: detection used to switch to the select tool, which is how a first user found a drag doing nothing useful.
        // The default tool now pans and selects both, so the tool the person chose stays chosen.
        // Entry 115 section 4: a sheet its printer shrank is named as such, with the figure, rather than analysed silently.
        // Entry 161 section 3.2: and where the holes and the calibre named disagree, that is said beside it, in the same place.
        printScale.Text = string.Join(" ", new[] { DetectionAdvice.PrintScale(result.Measurement, (result.Scale as SheetReference)?.ScaleFrom), PaperEdgeCheck.Advice(result.Paper, settingsStore.PrinterForPhotos()), DetectionAdvice.CalibreDisagrees(result, session.State.Calibre) }
            .Where(s => !string.IsNullOrEmpty(s)));
        printScale.IsVisible = printScale.Text.Length > 0;
        ShowPrinterOffer(result);
        // Entry 115 section 4: a sheet whose evidence says it may be another sheet is doubted out loud, rather than measured silently.
        problem.Text = result.Definition is { } against ? DetectionAdvice.Suspect(result.Measurement, against) ?? "" : "";
        // Entry 193 section 4: a sheet with no holes found says so, why if it knows, and how to mark them, rather than a blank result.
        if (problem.Text.Length == 0 && DetectionAdvice.NoHoles(result, session.State.Calibre) is { } none)
        {
            problem.Text = none;
        }

        // Entry 468 section 2.2: "One a bull", the rounds fired one for each of the sheet's bulls, where nothing has said otherwise.
        if (settingsStore.LoadNewTargetRounds() == RoundsStart.OneABull && session.State.ExpectedShots is null && !roundsNotKnown
            && result.Bulls.Count(b => b.Scoring) is > 0 and var oneEach)
        {
            session.Load(session.State with { ExpectedShots = oneEach });
            roundsFired.Text = oneEach.ToString(CultureInfo.InvariantCulture);
        }

        status.Text = DetectedLine(result);
    }

    /// <summary>
    /// Entry 468 section 2.2, Shooting defaults: what a new target starts with. A fixed distance where one is chosen (the last one used is
    /// offered, as before, where none is); rounds fired not known where that is chosen; the last rifle and load where that is chosen. The
    /// caliber is still asked for every target.
    /// </summary>
    private void ApplyNewTargetDefaults()
    {
        var start = session.State;
        if (settingsStore.LoadNewTargetDistance() is { } inches)
        {
            start = start with { ShotDistanceInches = inches };
            shotDistance.Text = UnitSettings.DistanceFromInches(inches, ChosenDistanceUnit()).ToString("0.###", CultureInfo.InvariantCulture);
        }

        if (settingsStore.LoadNewTargetRounds() == RoundsStart.NotKnown)
        {
            roundsNotKnown = true;
        }

        if (settingsStore.LoadNewTargetEquipment() && lastSetup is { } last && (last.Rifle is not null || last.Load is not null))
        {
            start = start with { Rifle = last.Rifle, Barrel = last.Barrel, Load = last.Load };
        }

        if (start != session.State)
        {
            session.Load(start);
        }
    }

    /// <summary>
    /// The status line after a detection, entry 109 section 2e: one line saying what happened, "Detected 25 holes on 25 bulls", and markers
    /// that were not found. How it was done is the scale's "why" and Show work.
    /// </summary>
    internal static string DetectedLine(AutomaticResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        int holes = result.Detections.Count, bulls = result.Bulls.Count(b => b.Scoring), sighters = result.Bulls.Count(b => !b.Scoring);
        if (holes == 0)
        {
            return $"Found {result.Definition?.Name ?? "the sheet"} and no holes on it. What to do is in the panel." + (result.MissingMarkers.Count > 0
                ? string.Create(CultureInfo.InvariantCulture, $" {result.MissingMarkers.Count} markers not found, crossed out.") : "");
        }

        string line = string.Create(CultureInfo.InvariantCulture, $"Detected {holes} {(holes == 1 ? "hole" : "holes")} on {bulls} {(bulls == 1 ? "bull" : "bulls")}{(sighters > 0 ? $" and {sighters} {(sighters == 1 ? "sighter" : "sighters")}" : "")}");
        return line + (result.MissingMarkers.Count > 0 ? string.Create(CultureInfo.InvariantCulture, $"; {result.MissingMarkers.Count} markers not found, crossed out") : "") + ".";
    }

    private async Task ExportDialog()
    {
        DiagnosticLog.Info("dialog.open", ("dialog", "export"));
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export the marking",
            SuggestedFileName = showingPool ? "pooled group.csv" : Path.GetFileNameWithoutExtension(session.State.ImagePath ?? "group") + ".grouplab.json",
            DefaultExtension = showingPool ? "csv" : "json",
            FileTypeChoices = ExportChoices(showingPool),
        });
        DiagnosticLog.Info("dialog.result", ("dialog", "export"), ("chosen", file is not null));
        if (file?.TryGetLocalPath() is { } csv && (showingPool || csv.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)))
        {
            await WriteCsv(csv);
        }
        else if (file?.TryGetLocalPath() is { } path)
        {
            await File.WriteAllTextAsync(path, MarkingFile.Write(session.State, units));
            status.Text = "Exported to " + path;
            DiagnosticLog.Info("file.save", [.. DiagnosticLog.File(path), ("kind", "marking"), ("shots", session.State.Shots.Count)]);
        }
    }

    /// <summary>
    /// Entry 169 section 8: the complete record as JSON, or the shots as CSV for a spreadsheet or another program. Error report 47: a pool only as
    /// CSV, since a marking file is one picture's marks and a pool's reopened over one of its pictures put every other sheet off its edge.
    /// </summary>
    internal static List<FilePickerFileType> ExportChoices(bool pool) => pool
        ? [new FilePickerFileType("Shot coordinates for a spreadsheet (CSV)") { Patterns = ["*.csv"] }]
        : [
            new FilePickerFileType("GroupLab marking, the complete record") { Patterns = ["*.json"] },
            new FilePickerFileType("Shot coordinates for a spreadsheet (CSV)") { Patterns = ["*.csv"] },
        ];

    private void SetTool(MarkingTool tool)
    {
        canvas.Tool = tool;
        FillTemplatePanel();
        foreach (var (t, button) in toolButtons)
        {
            button.IsChecked = t == tool;
        }

        status.Text = ToolStatus(tool);
        ShowScaleAsk();

        // Entry 157 section 4: the paper itself is a known rectangle, and GroupLab can find its edges when the sheet stands out from what is behind it.
        if (tool == MarkingTool.Rectangle && grey is not null && canvas.AwaitingTaps.Count == 0)
        {
            scaleInputs.Children.Clear();
            scaleInputs.Children.Add(Row(Button("Find the paper's edges", FindPaper)));
        }

        // Entry 481 part E (question 108): a flatbed scan with no scale yet offers the resolution its file states, shown with its number and
        // never applied by itself (entry 130 section 4.1); a scan stretched one way says so and offers nothing.
        if (tool is MarkingTool.Length or MarkingTool.Rectangle && canvas.AwaitingTaps.Count == 0 && session.State.Scale is null
            && grey is not null && metadata is not null && StatedResolutionScale.Offer(metadata, grey.Width) is { } offer)
        {
            if (tool == MarkingTool.Length)
            {
                scaleInputs.Children.Clear();
            }

            if (StatedResolutionScale.Stretched(metadata) is { } stretched)
            {
                scaleInputs.Children.Add(new TextBlock { Text = stretched, TextWrapping = TextWrapping.Wrap });
            }
            else
            {
                scaleInputs.Children.Add(new TextBlock { Text = offer.Says, TextWrapping = TextWrapping.Wrap });
                scaleInputs.Children.Add(Row(Button(StatedResolutionScale.Use(offer), () => UseStatedScale(offer))));
            }
        }

        // Entry 189 section 5: the scale in use can be given a new size at any time, without tapping it out again.
        if (tool is MarkingTool.Length or MarkingTool.Rectangle && canvas.AwaitingTaps.Count == 0)
        {
            if (tool == MarkingTool.Length && session.State.Scale is LengthReference length)
            {
                scaleInputs.Children.Clear();
                scaleInputs.Children.Add(Row(Button("Change the length of the scale in use", () => canvas.PlaceLength(length.A, length.B))));
            }
            else if (tool == MarkingTool.Rectangle && session.State.Scale is RectangleReference rectangle)
            {
                scaleInputs.Children.Add(Row(Button("Change the size of the scale in use", () => canvas.PlaceRectangle(rectangle.Corners))));
            }
        }
    }

    /// <summary>Entry 481 part E: the scan's own stated resolution accepted as the scale, then on to the point of aim as after a length.</summary>
    internal void UseStatedScale(StatedScale offer)
    {
        session.SetScale(offer.Reference);
        scaleInputs.Children.Clear();
        DiagnosticLog.Info("scale.stated", ("dpi", offer.DotsPerInch));
        SetTool(MarkingTool.Aim);
        status.Text = string.Create(CultureInfo.InvariantCulture, $"The scale is the scan's own {offer.DotsPerInch:0} dpi. Tap the point of aim.");
    }

    /// <summary>
    /// Finds the paper's four edges and places them as the reference rectangle, NOTES-FROM-PLANNING.md entry 157 section 4, or says why not.
    /// With the camera's focal length the photograph gives the paper's shape, and a standard size that shape matches is offered, never assumed.
    /// A photograph taken further off square than GroupLab corrects is refused with the angle named.
    /// </summary>
    internal void FindPaper()
    {
        if (grey is null)
        {
            return;
        }

        var quad = GroupLab.Core.Capture.SheetOutline.Find(grey, out string? why);
        if (quad is null)
        {
            problem.Text = $"GroupLab could not find the paper's edges: {why}. A darker background behind the sheet lets it; otherwise tap the four corners.";
            DiagnosticLog.Info("scale.paper", ("found", false));
            return;
        }

        var angle = GroupLab.Core.Capture.CameraGeometry.Measure(quad.FromUnitSquare(), grey.Width, grey.Height, metadata);
        if (GroupLab.Core.Capture.OffAxisLimit.Refusal(angle.Degrees) is { } refusal)
        {
            problem.Text = refusal;
            DiagnosticLog.Info("scale.paper", ("found", true), ("refused", true));
            return;
        }

        paperGuess = angle.Focal == GroupLab.Core.Capture.FocalSource.Camera && GroupLab.Core.Capture.CameraGeometry.NearestPaper(angle.Aspect) is { } paper
            ? (angle.Aspect >= 1 ? (paper.Name, paper.HeightInches, paper.WidthInches) : (paper.Name, paper.WidthInches, paper.HeightInches))
            : null;
        DiagnosticLog.Info("scale.paper", ("found", true), ("refused", false), ("shape", paperGuess is not null));
        canvas.PlaceRectangle(quad.Corners);
        status.Text = string.Create(CultureInfo.InvariantCulture, $"The paper's four corners are placed, {angle.Degrees:0} degrees off square. Drag any that is not on its corner, then enter the paper's size, the first corner to the second as the width.");
    }

    /// <summary>The standard size the found paper's shape matched, offered beside the rectangle's size and never assumed.</summary>
    private (string Name, double WidthInches, double HeightInches)? paperGuess;

    /// <summary>
    /// What the marking screen says with a tool in hand. It is the marking screen's whole status line, which is why leaving that screen and
    /// coming back can put it straight back rather than leaving another screen's words behind (entry 125 section 2).
    /// </summary>
    private string ToolStatus(MarkingTool tool) => tool switch
    {
        MarkingTool.Pan => "Drag to move the image, click a mark to select it. Zoom with the wheel or the buttons.",
        MarkingTool.Length => "Tap two points a known distance apart. The line is drawn as you make it; drag either end onto its mark, then enter the distance. The ends stay draggable afterwards. " + GroupLab.Core.Marking.GridScale.Taps,
        MarkingTool.Rectangle => "Tap four corners of a known rectangle, top left first and around, then enter its size. Drag any corner onto its mark. This removes perspective.",
        MarkingTool.Aim => "Tap the point of aim.",
        MarkingTool.Impact => "Press on each impact, drag it to where it belongs, and let go to set it. It snaps to the hole under it, never onto a detected sheet's printed target, and on a sheet of bulls it is assigned to its nearest bull. Turn off Snap to holes, or hold Alt as you click, to put it exactly where you click.",
        MarkingTool.Select => "Tap a shot to select it and drag to move it. With a shot selected, tap a bull to assign the shot to it. Drag an end of the scale to adjust it.",
        MarkingTool.Bulls => "Tap each bull's aim point to place it; drag one to move it, and Delete takes the chosen one away. Shots go to their nearest bull and are drawn in its color. With a scale set, a length drawn near a bull can be its own scale.",
        MarkingTool.Lasso => "Draw round the shots that belong together, then tap the bull they were fired at.",
        _ => status.Text ?? "",
    };

    /// <summary>
    /// Asks for the size of a reference length. The ends are read from the canvas when the length is used, not when it was tapped, so
    /// an end dragged onto its mark in between is the one used (NOTES-FROM-PLANNING.md entry 39 section 3).
    /// </summary>
    private void AskLength()
    {
        scaleInputs.Children.Clear();
        var length = new TextBox { Text = "1", Width = 80 };
        var unit = units.Linear;
        scaleInputs.Children.Add(new TextBlock { Text = $"Drag either end onto its mark if it is not on it, then enter the distance between the ends, {UnitSettings.Symbol(unit)}:", TextWrapping = TextWrapping.Wrap });
        scaleInputs.Children.Add(Row(length, Button("Use this length", () =>
        {
            if (canvas.AwaitingTaps is { Count: 2 } ends && double.TryParse(length.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && d > 0)
            {
                var reference = new LengthReference(ends[0], ends[1], UnitSettings.ToInches(d, unit));
                canvas.ClearAwaiting();
                session.SetScale(reference);
                SetTool(MarkingTool.Aim);
            }
        })));

        // Alan's queue of 2026-12-13 item 1: the ends on a printed grid, how many squares apart and one square's size.
        var squares = new TextBox { Width = 60, PlaceholderText = GroupLab.Core.Marking.GridScale.SquaresLabel };
        var squareSize = new TextBox { Width = 80, Text = "1" };
        Avalonia.Automation.AutomationProperties.SetName(squares, GroupLab.Core.Marking.GridScale.SquaresLabel);
        Avalonia.Automation.AutomationProperties.SetName(squareSize, GroupLab.Core.Marking.GridScale.SizeLabel(unit));
        scaleInputs.Children.Add(new TextBlock { Text = $"Or, on a printed grid: {GroupLab.Core.Marking.GridScale.SquaresLabel.ToLowerInvariant()}, then {GroupLab.Core.Marking.GridScale.SizeLabel(unit).ToLowerInvariant()}:", TextWrapping = TextWrapping.Wrap });
        scaleInputs.Children.Add(Row(squares, squareSize, Button(GroupLab.Core.Marking.GridScale.Choice, () =>
        {
            if (canvas.AwaitingTaps is { Count: 2 } ends && double.TryParse(squares.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double count)
                && double.TryParse(squareSize.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double size)
                && GroupLab.Core.Marking.GridScale.Reference(ends[0], ends[1], count, size, unit) is { } gridScale)
            {
                canvas.ClearAwaiting();
                session.SetScale(gridScale);
                DiagnosticLog.Info("scale.grid", ("squares", count));
                SetTool(MarkingTool.Aim);
            }
            else
            {
                status.Text = GroupLab.Core.Marking.GridScale.Needs;
            }
        })));

        // Entry 228 section 2.2: with bulls placed by hand, a length drawn near one can be that bull's own scale instead: a ring's width or a
        // grid square across, and a second up and down.
        if (MarkingCanvas.PlacedByHand(session.State) && canvas.AwaitingTaps is { Count: 2 } near)
        {
            var middle = new PointD((near[0].X + near[1].X) / 2, (near[0].Y + near[1].Y) / 2);
            var bull = session.State.Bulls.MinBy(b => Math.Pow(b.Image.X - middle.X, 2) + Math.Pow(b.Image.Y - middle.Y, 2))!;
            scaleInputs.Children.Add(Button($"Use it as bull {bull.Label}'s own scale", () =>
            {
                if (canvas.AwaitingTaps is { Count: 2 } ends && double.TryParse(length.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && d > 0)
                {
                    AddBullLength(bull.Index, new DrawnLength(ends[0], ends[1], UnitSettings.ToInches(d, unit)));
                    canvas.ClearAwaiting();
                }
            }));
        }
    }

    /// <summary>
    /// Entry 228 section 1.4: with the bulls tool in hand, keep the bulls as a template for this commercial target, or place a kept one once
    /// its first two bulls are tapped.
    /// </summary>
    internal void FillTemplatePanel()
    {
        templatePanel.Children.Clear();
        if (canvas.Tool != MarkingTool.Bulls)
        {
            return;
        }

        var name = new TextBox { Width = 200, PlaceholderText = "the target's name" };
        templatePanel.Children.Add(FieldLabel("Templates"));
        templatePanel.Children.Add(Row(name, Button("Save these bulls", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || BullTemplate.From(name.Text.Trim(), session.State) is not { } made)
            {
                status.Text = "A template needs a name, a scale and at least two bulls.";
                return;
            }

            settingsStore.SaveBullTemplate(made);
            DiagnosticLog.Info("marking.template.save", ("bulls", made.BullsInches.Count));
            status.Text = $"Kept as {made.Name}. On the next sheet of it, tap its first two bulls and place the rest from here.";
            FillTemplatePanel();
        })));
        var kept = settingsStore.LoadBullTemplates();
        if (kept.Count > 0)
        {
            var choice = new ComboBox { ItemsSource = kept.Select(k => $"{k.Name}, {k.BullsInches.Count} bulls").ToList(), SelectedIndex = 0, MinWidth = 200 };
            templatePanel.Children.Add(Row(choice, Button("Place the rest", () => PlaceTemplate(kept[Math.Max(0, choice.SelectedIndex)]))));
        }
    }

    /// <summary>Places a kept template's bulls from the first two, or says why it cannot.</summary>
    internal void PlaceTemplate(BullTemplate template)
    {
        int placed = session.ApplyTemplate(template);
        status.Text = placed > 0
            ? $"{placed} bulls placed from {template.Name}. Drag any that are not on their aim point."
            : "Tap the target's first two bulls, in the template's order, then place the rest.";
    }

    /// <summary>
    /// Entry 228 section 2.2: a length drawn at a bull. The first is its scale; a second, drawn more the other way, makes the pair across and
    /// up and down; a later one replaces the one it runs most like.
    /// </summary>
    internal void AddBullLength(int bull, DrawnLength drawn)
    {
        bool acrossLike = Math.Abs(drawn.B.X - drawn.A.X) >= Math.Abs(drawn.B.Y - drawn.A.Y);
        var existing = (session.State.Scale as PerBullReference)?.Scales.FirstOrDefault(s => s.Bull == bull);
        if (existing is null)
        {
            session.SetBullScale(bull, drawn, null);
        }
        else
        {
            bool firstAcross = Math.Abs(existing.Across.B.X - existing.Across.A.X) >= Math.Abs(existing.Across.B.Y - existing.Across.A.Y);
            var (across, upDown) = existing.UpDown is null
                ? (acrossLike == firstAcross ? (drawn, (DrawnLength?)null) : acrossLike ? (drawn, existing.Across) : (existing.Across, drawn))
                : acrossLike ? (drawn, existing.UpDown) : (existing.Across, drawn);
            session.SetBullScale(bull, across, upDown);
        }

        status.Text = session.State.Scale is PerBullReference pb && pb.For(bull).UpDown is null
            ? "That bull has one length. Draw a second at right angles to it, so an angled photograph is measured right both ways."
            : "That bull has its scale both ways.";
    }

    /// <summary>
    /// Asks for the size of a reference rectangle, and offers the sheet size a contributor stated when the image has one (NOTES-FROM-PLANNING.md
    /// entry 37 section 5): offered and never assumed, in the order it was written.
    /// </summary>
    internal void AskRectangle()
    {
        scaleInputs.Children.Clear();
        var width = new TextBox { Text = "1", Width = 70 };
        var height = new TextBox { Text = "1", Width = 70 };
        var unit = units.Linear;
        scaleInputs.Children.Add(new TextBlock { Text = $"Drag any corner onto its mark if it is not on it, then enter the rectangle's width (first to second corner) and height, {UnitSettings.Symbol(unit)}:", TextWrapping = TextWrapping.Wrap });
        if (paperGuess is { } guess)
        {
            scaleInputs.Children.Add(Button($"Its shape is {guess.Name}'s: use {UnitSettings.FromInches(guess.WidthInches, unit).ToString("0.##", CultureInfo.InvariantCulture)} by {UnitSettings.FromInches(guess.HeightInches, unit).ToString("0.##", CultureInfo.InvariantCulture)}", () =>
            {
                width.Text = UnitSettings.FromInches(guess.WidthInches, unit).ToString("0.###", CultureInfo.InvariantCulture);
                height.Text = UnitSettings.FromInches(guess.HeightInches, unit).ToString("0.###", CultureInfo.InvariantCulture);
            }));
            paperGuess = null;
        }

        if (statedSize is { } stated)
        {
            scaleInputs.Children.Add(Button($"Use the stated sheet size, {stated.Text}", () =>
            {
                width.Text = UnitSettings.FromInches(stated.WidthInches, unit).ToString("0.###", CultureInfo.InvariantCulture);
                height.Text = UnitSettings.FromInches(stated.HeightInches, unit).ToString("0.###", CultureInfo.InvariantCulture);
                status.Text = $"The contributor's notes give the sheet as {stated.Text}, the first number as width. Tap the sheet's own corners, and swap the two numbers if the first side you tapped is the other one.";
            }));
        }
        scaleInputs.Children.Add(Row(width, height, Button("Use this rectangle", () =>
        {
            if (canvas.AwaitingTaps is { Count: 4 } corners
                && double.TryParse(width.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double w) && w > 0
                && double.TryParse(height.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double h) && h > 0)
            {
                try
                {
                    var reference = new RectangleReference([.. corners], UnitSettings.ToInches(w, unit), UnitSettings.ToInches(h, unit));
                    canvas.ClearAwaiting();
                    session.SetScale(reference);
                    SetTool(MarkingTool.Aim);
                }
                catch (ArgumentException ex)
                {
                    problem.Text = ex.Message;
                    ShowProblem("That scale cannot be used", ex.Message);
                    DiagnosticLog.Exception(LogLevel.Warn, "scale.rectangle", ex);
                }
            }
        })));
    }

    /// <summary>
    /// The scale in one line, NOTES-FROM-PLANNING.md entry 109 section 2c: where it came from and, for a sheet, how many of its markers were
    /// found, with a mark that says whether it is good, teal when the sheet registered on every marker and amber otherwise. Entry 42 section 4's
    /// reason stands, that every figure depends on the scale, so it stays at the top of its section; how it was made moves behind its "why",
    /// and the detection's stages are in Show work.
    /// </summary>
    private Control ScaleReadout(ScaleReference? scale)
    {
        var column = new StackPanel { Spacing = 0 };
        if (scale is null)
        {
            column.Children.Add(new TextBlock { Text = "No scale yet", Classes = { AppStyles.Label } });
            column.Children.Add(Line("Choose Scale: length or Scale: rectangle, or detect on a GroupLab sheet."));
            return column;
        }

        (string text, bool good) = scale switch
        {
            SheetReference { MarkersFound: { } found, MarkersExpected: { } expected } =>
                (string.Create(CultureInfo.InvariantCulture, $"Scale from the printed markers, {found} of {expected}"), found == expected),
            SheetReference => ("Scale from the sheet's printed markers", true),
            LengthReference => ("Scale from a reference length, set by hand", false),
            RectangleReference { Printed: { } printed } => ($"Scale from the printed size of the {printed.ShortName}", false),
            _ => ("Scale from a reference rectangle, set by hand", false),
        };
        var line = new DockPanel();
        var mark = new TextBlock { Text = good ? "\u2713" : "!", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, Tokens.Space8, 0), Classes = { good ? AppStyles.Good : AppStyles.Warn } };
        DockPanel.SetDock(mark, Dock.Left);
        line.Children.Add(mark);
        line.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
        column.Children.Add(Explained(line, "scale", "From " + scale.Describe(units) + "."));

        // Entry 341 section 2: a store-bought target's scale is used, with the warning beside it and the scale check one click away.
        if (scale is RectangleReference { PrintedTarget: not null })
        {
            column.Children.Add(StoreTargetWarning());
        }

        return column;
    }

    /// <summary>Redraws everything from the marking as it stands, for the headless tests.</summary>
    internal void RefreshForTests() => Refresh();

    /// <summary>Redraws the canvas and rebuilds the panel from the session's current state.</summary>
    private void Refresh()
    {
        canvas.InvalidateVisual();
        ShowScaleAsk();
        SavingAfterChange();
        UpdateCurrentTab();
        var state = session.State;
        var report = GroupAnalysis.Analyse(state);
        if (report.AllShots?.Shots is { } shotCount)
        {
            // Entry 170 section 3: the counts one edit away, worked out on a background thread so an exclusion or an added shot is not
            // the first to ask for them.
            _ = Task.Run(() =>
            {
                GroupAnalysis.Prepare(shotCount - 1);
                GroupAnalysis.Prepare(shotCount + 1);
            });
        }

        problem.Text = report.Problem ?? "";
        ShowNeeded();
        ShowReview(state);
        ShowBullLines(state);

        if (!calibreBox.IsKeyboardFocusWithin && (calibreBox.Text ?? "") != (state.Calibre?.Name ?? ""))
        {
            calibreBox.Text = state.Calibre?.Name ?? "";
        }

        // NOTES-FROM-PLANNING.md entry 131 section 6.3: with no calibre named, show what the holes themselves suggest, so a person has
        // something to accept or correct rather than an empty box. Naming it is worth five holes on one of the range scans.
        ShowCalibreGuess(state);
        if (!shotDistance.IsKeyboardFocusWithin)
        {
            shotDistance.Text = state.ShotDistanceInches is { } inches ? UnitSettings.DistanceFromInches(inches, ChosenDistanceUnit()).ToString("0.###", CultureInfo.InvariantCulture) : "";
        }

        // Entry 465 section 1A: the bulls' outer rings, for the tags to sit outside.
        canvas.BullRings = MarkTags.OuterRingInches(plotDefinition);
        // Entry 318 section 1: a size flag stays on the picture until the person settles it or moves the shot.
        canvas.DetectorFlags = state.Shots.Where(s => ReviewQueue.StillFlagged(state, s)).ToDictionary(s => s.Id, s => s.Oversize!.Tentative);
        canvas.JoinedFlags = state.Shots.Where(s => ReviewQueue.StillFlagged(state, s) && s.Oversize is { Joined: true }).Select(s => s.Id).ToHashSet();
        var open = ReviewQueue.For(state, analyseSighters).Where(i => !i.Resolved).ToList();
        canvas.NeedsPerson = open.Where(i => i.ShotId is not null).Select(i => i.ShotId!.Value).ToHashSet();
        canvas.ReviewShot = open.FirstOrDefault(i => i.Key == currentReview)?.ShotId ?? open.FirstOrDefault()?.ShotId;

        if (canvas.AwaitingTaps.Count == 0 && (scaleInputs.Children.Count == 0 || state.Scale is not null))
        {
            scaleInputs.Children.Clear();
            scaleInputs.Children.Add(ScaleReadout(state.Scale));

            // Entry 318 section 2: on a target GroupLab did not print, once the scale is set, the holes can be proposed.
            if (FindHolesOffered)
            {
                scaleInputs.Children.Add(FindHolesRow());
            }
        }

        emptyCanvas.IsVisible = state.ImagePath is null;
        statistics.Children.Clear();
        moreFigures.Children.Clear();
        judgements.Children.Clear();
        flags.Children.Clear();
        advancedFigures.Children.Clear();
        carryPanel.Children.Clear();
        ShowBreadcrumb(state);
        ShowEquipment(state);
        ShowAimedAt(state);
        ShowSameSetup(state);
        ShowZero(state);
        // Entry 341 section 2: a store-bought target's printed size is the scale here, and that is said before the figures.
        if (StoreTargetMatch.InPlay(state))
        {
            statistics.Children.Add(Note(StoreTargetMatch.Warning));
        }

        // Entry 228 section 2: what the scale behind the figures can and cannot be trusted for, said before the figures.
        if (state.Scale is PerBullReference perBull)
        {
            foreach (string said in perBull.Checks(BullLabel))
            {
                statistics.Children.Add(Note(said));
            }

            if (perBull.RelativeUncertainty >= 0.005)
            {
                statistics.Children.Add(Note(string.Create(CultureInfo.CurrentCulture,
                    $"The scale is uncertain by about {100 * perBull.RelativeUncertainty:0.#} percent from bull to bull, and so is every size here: a 2 percent scale error is a 2 percent error in the group.")));
            }
        }

        // Alan, 2026-12-23: a long chain of shots each moved to the next bull was refused; which two bulls to look at is said instead.
        if (AssignmentReview.RefusedWords(state) is { } refusedChain)
        {
            statistics.Children.Add(Note(refusedChain));
        }

        // Entry 229 section 4: every shot given to the bull it was fired at because they all landed off by the same amount, said, with the undo.
        if (session.WholeSheetShift() is not null && state.Assignment?.Reason is { } whole && whole.StartsWith("All shots are about", StringComparison.Ordinal))
        {
            statistics.Children.Add(Note(whole));
            statistics.Children.Add(Row(Button("Give each shot to its nearest bull instead", () =>
            {
                session.SetAssignmentRule(AssignmentRule.Nearest);
                DiagnosticLog.Info("marking.wholesheet.undo");
            })));
        }

        if (PerBullReference.SingleScaleOnAPhoto(state.Scale, metadata) is { } oneScale)
        {
            statistics.Children.Add(Note(oneScale));
        }

        if (report.AllShots is { } everyShot && report.Counted is { } all)
        {
            // Entry 278 section 5c and entry 279 section 3: the figures are those of the shots that count; with any left out, each figure's
            // detail gives it again with every shot, so the judgement stays in view without deciding the numbers.
            var reduced = everyShot;
            bool excluded = report.Excluded > 0;
            // Entry 46 section 3: where a human judgement entered the measurement, as the first row's detail. Entry 109 section 3: every figure
            // is one row of one shape, the label left, the value right in mono, one detail line beneath and a hairline under it.
            // Entry 111 section 3: the count once, in the sentence that also says how the shots were placed.
            statistics.Children.Add(Rowed(Line(PlacedLine(everyShot.Shots, report.Automatic, report.Corrected, report.Manual)
                + string.Create(CultureInfo.InvariantCulture, $"{(excluded ? $"; {all.Shots} counted, {report.Excluded} left out" : "")}{(report.NotShots > 0 ? $"; {report.NotShots} marked not a shot" : "")}."))));
            statistics.Children.Add(Rowed(all.CentreFromAim is { } offsetFromAim && AsDisplayed(offsetFromAim) is var centre
                ? CentreRow(centre)
                : Line($"Center from aim: {all.CentreFromAimUnavailable}.")));
            var reducedOrNull = excluded ? reduced : null;
            double? distance = state.ShotDistanceInches;

            // Entry 189 section 3.3: without the distance there is no angle, and the panel says so once, with the way to give it.
            if (distance is null && all.ExtremeSpread is not null)
            {
                statistics.Children.Add(Rowed(new StackPanel
                {
                    Spacing = Tokens.Space4,
                    Children =
                    {
                        Line("These sizes are on the paper. An angle, which compares groups shot at different distances, needs the shot distance."),
                        Button("Set the shot distance", () =>
                        {
                            SetAnalysing(false);
                            shotDistance.Focus();
                        }),
                    },
                }));
            }

            if (all.DispersionWithheld is { } withheld)
            {
                // Entry 24 section 1, and suggestion 82: one shot is not a group, so there is only what is missing.
                statistics.Children.Add(new TextBlock { Text = withheld, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold });
            }
            else
            {
                // Entry 92 section 3: one row per figure, label left and value right, with the angular conversion beneath its linear value.
                // Mean radius keeps its lead size, entries 73 and 92; the others are the value size. Extreme spread is dimmer: present, and
                // visibly subordinate, its interval behind the More figures disclosure because it changes no decision.
                // Entry 169 section 1: the figures a shooter reads off any target, in the order he named them, each a value in view with its
                // angle, interval and the figure without exclusions in its tooltip rather than on a second line. Sigma goes to Advanced.
                // Entry 189 section 3: each size as an angle first where the distance is known, the size on the paper beneath it.
                // Suggestion 82: from two shots every figure is shown; below five a plain warning comes first and each figure's range is in
                // view beneath it, so none is read without how little it can say.
                if (GroupAnalysis.SmallGroupSentence(all.Shots) is { } small)
                {
                    statistics.Children.Add(new TextBlock { Text = small, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold });
                }

                bool few = all.Shots < GroupAnalysis.FewShots;
                string? Ranged(string? beneath, ReportedEstimate? e) => few && e is { Lower: { } lower, Upper: { } upper }
                    ? (beneath is null ? "" : beneath + ", ") + "could be " + units.Number(lower) + " to " + units.Length(upper)
                    : beneath;
                var es = Sized(all.ExtremeSpread!.Value, distance);
                statistics.Children.Add(Rowed(Kept("Extreme spread", es.Value, FigureDetails(all.ExtremeSpread, reducedOrNull, f => f.ExtremeSpread, interval: few), beneath: Ranged(es.Beneath, all.ExtremeSpread))));
                if (all is { SdX: not null, SdY: not null, Width: { } width, Height: { } height })
                {
                    var size = SizedPair(width, height, distance);
                    statistics.Children.Add(Rowed(Kept("Group width \u00d7 height", size.Value, SizeDetails(all, reducedOrNull), beneath: size.Beneath)));
                }

                var mr = Sized(all.MeanRadius!.Value, distance);
                statistics.Children.Add(Rowed(Kept("Mean radius", mr.Value, FigureDetails(all.MeanRadius, reducedOrNull, f => f.MeanRadius, interval: true), headline: true, beneath: Ranged(mr.Beneath, all.MeanRadius))));
                if (all is { Cep90: { } cep90, Cep50: { } cep50, Cep95: not null })
                {
                    var cepLines = CepDetails(all, reducedOrNull);
                    cepLines.Add(CepWhy);
                    var c50 = Sized(cep50.Value, distance);
                    var c90 = Sized(cep90.Value, distance);
                    statistics.Children.Add(Rowed(Kept("CEP 50", c50.Value, cepLines, beneath: Ranged(c50.Beneath, cep50))));
                    statistics.Children.Add(Rowed(Kept("CEP 90", c90.Value, cepLines, beneath: Ranged(c90.Beneath, cep90))));

                    // Entry 227 section 3: CEP 99 in the numbers when its toggle is on, with its range and, where the shots cannot reach so
                    // far into the tail, what that means.
                    if (plot.Shown.Cep99 && all.Cep99 is { } cep99)
                    {
                        var c99 = Sized(cep99.Value, distance);
                        statistics.Children.Add(Rowed(Kept("CEP 99", c99.Value, CepRange(cep99.Lower, cep99.Upper, all.Shots, 99), beneath: c99.Beneath)));
                    }
                }

                if (plot.Shown.CustomPercent is { } percent)
                {
                    var sightersHere = state.Bulls.Where(b => !b.Scoring).Select(b => b.Index).ToHashSet();
                    var countedHere = state.Shots.Where(sh => sh.IsShot && sh.Exclusion is null && !(sh.Bull is { } sb && sightersHere.Contains(sb))).ToList();
                    if (GroupAnalysis.Cep(GroupAnalysis.CompositeOffsets(state, countedHere), percent) is { } own)
                    {
                        var sized = Sized(own.Value, distance);
                        string label = "CEP " + percent.ToString("0.#", CultureInfo.CurrentCulture);
                        advancedFigures.Children.Add(Rowed(Kept(label, sized.Value, CepRange(own.Lower, own.Upper, countedHere.Count, percent), beneath: sized.Beneath)));
                    }
                }

                advancedFigures.Children.Add(Rowed(Figure("Sigma", all.Sigma!, reducedOrNull, f => f.Sigma, Tokens.ValueSize, FontWeight.Medium)));

                // Entry 456 section 3 and request 103: Top Gun, and these shots beside it as the average five-shot group their sigma implies.
                if (TopGun.For(session.State.Rifle, book.FindLoad(session.State.Load)) is { } topGun)
                {
                    advancedFigures.Children.Add(Note(TopGun.Says(topGun) + " " + TopGun.Note));
                    if (all.Sigma is { } sigma && TopGun.OnItsBasis(sigma.Value, sigma.Lower, sigma.Upper, session.State.ShotDistanceInches) is { } yours)
                    {
                        advancedFigures.Children.Add(Note(TopGun.Compared(topGun, yours, all.Shots)));
                    }
                }
                AddBullByBull(state);
                if (all is { SdX: not null, SdY: not null } && SizeValue(all) is not null)
                {

                    // Entry 141 section 5.2.2: the two spreads drawn, so "is my group wider than it is tall" is a picture rather than two
                    // numbers a person has to hold in their head and compare. The caption is what stops it being a trap: every group is
                    // lopsided one way or the other, and the strips say whether these shots can tell that from an ordinary round one.
                    var sighters = state.Bulls.Where(b => !b.Scoring).Select(b => b.Index).ToHashSet();
                    var counted = state.Shots.Where(sh => sh.IsShot && sh.Exclusion is null && !(sh.Bull is { } sb && sighters.Contains(sb))).ToList();
                    spread.Offsets = GroupAnalysis.CompositeOffsets(state, counted);
                    spread.AcrossSd = all.SdX;
                    spread.UpDownSd = all.SdY;
                    spread.RoundPValue = all.Circularity?.PValue;
                    spread.Length = inches => units.Length(inches);
                    spread.InvalidateVisual();
                    advancedFigures.Children.Add(Ruled("Across, and up and down"));
                    advancedFigures.Children.Add(spread);
                    advancedFigures.Children.Add(Note(spread.Description));

                    // Entry 141 section 5.2.3: only where a chronograph string says what order the shots were fired in. A sheet does not
                    // record that, and numbering the holes left to right would draw a chart that looks the same and means nothing.
                    ShowShotOrder(state, counted);
                }

                foreach (string line in MoreFigureLines(state, all))
                {
                    moreFigures.Children.Add(Line(line));
                }

                ShowJudgements(state, all);
            }

            // Entry 82 section 6: the detector's flag on a mark that covers about two holes, in the panel as well as on the canvas. It is the
            // only size opinion the screen carries, and the review queue counts every one of them (entry 87 section 1).
            // Entry 104 section 4: the flags sit behind one disclosure that counts them, so however many there are the cards stay in view.
            // Each is a review item as well, which the amber line above counts.
            var flagged = new StackPanel { Spacing = 4 };
            foreach (var shot in state.Shots.Where(s => ReviewQueue.StillFlagged(state, s)))
            {
                flagged.Children.Add(new TextBlock
                {
                    Text = shot.Oversize!.Describe(ShotName(shot.Id), state.Calibre?.DiameterInches),
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = Tokens.SecondarySize,
                    Classes = { shot.Oversize.Tentative ? AppStyles.Secondary : AppStyles.Alert },
                });
            }

            if (flagged.Children.Count > 0)
            {
                flags.Children.Add(new Expander
                {
                    // Entry 291 section 7 item 4: a shot placed on the hole inside a larger mark is flagged too, and is not possibly two holes.
                    // Entry 462 section 3: a heading that wraps, which a plain string in an expander's header does not.
                    Header = new TextBlock
                    {
                        TextWrapping = TextWrapping.Wrap,
                        Text = state.Shots.Any(s => ReviewQueue.StillFlagged(state, s) && s.Oversize is { Joined: true })
                            ? (flagged.Children.Count == 1 ? "1 mark flagged for its size" : $"{flagged.Children.Count} marks flagged for their size")
                            : flagged.Children.Count == 1 ? "1 mark flagged as possibly two holes" : $"{flagged.Children.Count} marks flagged as possibly two holes",
                    },
                    Content = flagged,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                });
            }

            if (moreFigures.Children.Count > 0)
            {
                flags.Children.Add(moreFiguresPanel);
            }
        }

        BuildShotList();
        BuildSelection();
        ShowSighters(state);
        canvas.SetAside = analyseSighters ? new HashSet<int>() : state.Shots.Where(s => GroupAnalysis.OnSighter(state, s)).Select(s => s.Id).ToHashSet();
        ShowAnalysis(state);

        // Entry 154 section 3: every label and heading on every screen that names a glossary word explains it, from the same list the
        // website reads. Done here because every screen, and every change to one, comes through here.
        TermHelp.ExplainAll(this);
    }

    /// <summary>
    /// The two judgement cards, NOTES-FROM-PLANNING.md entry 103 section 2. A card is a bold verdict and then its evidence, never the verdict
    /// alone. Two errors in the concept screenshot are not inherited: its round card named Pitman-Morgan, which is the stringing test, where
    /// the circularity test is the likelihood ratio (docs/STATISTICS.md section 7, "label them differently in the interface, because they answer
    /// different questions"); and it printed no evidence of stringing without what its shot count could have detected, which the same section
    /// forbids. The flyer card keeps its hedge, "by that measure alone".
    /// </summary>
    private void ShowJudgements(MarkingState state, GroupFigures all)
    {
        foreach (var card in JudgementCardsFor(state, all))
        {
            judgements.Children.Add(Card(card.Name, card.Verdict, [.. card.Evidence], [.. card.Why]));
        }
    }

    /// <summary>A judgement card's words: its name, the verdict, the lines that stay in view, and those behind its "why".</summary>
    private sealed record JudgementWords(string Name, string Verdict, IReadOnlyList<string> Evidence, IReadOnlyList<string> Why);

    private List<JudgementWords> JudgementCardsFor(MarkingState state, GroupFigures all)
    {
        var cards = new List<JudgementWords>();
        int n = all.Shots;
        if (all.Circularity is { } circular && all.Stringing is { } stringing)
        {
            string aspect = all.AspectRatio is { } a
                ? string.Create(CultureInfo.InvariantCulture, $"Error ellipse aspect {a:0.00}, major axis at {DisplayedAngle(all.AngleDegrees ?? 0):0} degrees; {n} circular shots give about {all.CircularMedianAspect:0.0} and exceed {a:0.00} {HowOften(all.CircularAspectExceedance ?? 1)}.")
                : $"Error ellipse: {all.AspectRatioUnavailable}.";
            bool round = circular.PValue >= 0.05;
            string verdict = round ? $"Round, as far as {n} shots can tell." : "Not round.";
            string test = string.Create(CultureInfo.InvariantCulture, $"Circularity test, {circular.Method}: p = {circular.PValue:0.000}");
            string reading = round
                ? "So there is no evidence the group is anything but circular."
                : string.Create(CultureInfo.InvariantCulture, $"A circular group of {n} is this far from round {HowOften(circular.PValue)}.");
            bool strings = stringing.PValueVertical < 0.05;
            string stringingLine = string.Create(CultureInfo.InvariantCulture, $"Vertical stringing, a separate question, by Pitman-Morgan: p = {stringing.PValueVertical:0.000} one-sided, ")
                + (strings
                    ? "so the spread up and down is larger than across beyond what chance gives."
                    : "so no evidence of vertical stringing. " + ShapeTests.StringingPowerSentence(n) + " No evidence is not evidence of none.");

            // Entry 109 section 3: the verdict and one line naming the test with its p value; the stringing line with its power statement stays
            // in view, because STATISTICS.md section 7 requires the power beside the result and not in a footnote.
            cards.Add(new("shape", verdict, [test, stringingLine], [reading, aspect]));
        }
        else if (all.ShapeTestsUnavailable is { } why)
        {
            cards.Add(new("shape", "No shape judgment.", [$"The shape tests are {why}."], []));
        }

        // Entry 104 section 2: judged against circular groups measured the way this one is, by its own mean radius about its own centre,
        // not by section 10's closed form, which assumes the true ones and at five shots could never flag anything.
        if (all.WorstShot is { } calibrated && WorstShot(state) is { } worstId)
        {
            double beyond = calibrated.PValue;
            string label = ShotName(worstId);
            string sits = string.Create(CultureInfo.InvariantCulture,
                $"It sits at {calibrated.Observed:0.00} of the group's own mean radii from its center. Circular groups of {n}, measured the same way, put their worst at {calibrated.Expected:0.00} on average, and this far out or farther {HowOften(beyond)}, from {calibrated.Resamples} simulated groups.");
            string evidence = string.Create(CultureInfo.InvariantCulture, $"Worst shot against {calibrated.Resamples} simulated circular groups: p = {beyond:0.000}");
            // The hedge stays in view with the verdict: without it "not a flyer" would say more than the test can.
            cards.Add(beyond >= 0.05
                ? new("flyer", $"{label} is not a flyer.", [evidence, "So a shot there is not a flyer by that measure alone (STATISTICS.md section 10)."], [sits])
                : new("flyer", $"{label} is further out than a group of {n} usually puts its worst.",
                    [evidence, "That makes it worth a look, not a flyer by that measure alone: whether it was called or pulled is yours to say, and excluding it shows every figure both ways (STATISTICS.md section 10)."],
                    [sits]));
        }

        return cards;
    }

    /// <summary>
    /// One judgement card: the verdict in bold, the lines that stay in view beneath it, and the rest behind its "why". Entry 109 section 1
    /// principle 4: a card is a section divided by a rule, not a box.
    /// </summary>
    private Border Card(string name, string verdict, string[] evidence, string[] why)
    {
        // NOTES-FROM-PLANNING.md entry 163 section 5. The first real user: "there is too much information by default that is being explained
        // in sentences and it should be collapsed by default." A card opens as its verdict alone, with its evidence and its reasoning behind
        // the verdict's "why", which remembers being opened. Nothing is taken away: entry 153 wants more interpretation, not less, and it is
        // one click from the verdict instead of in the way of it.
        var column = new StackPanel { Spacing = Tokens.Space4 };
        var verdictLine = new TextBlock { Text = verdict, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        column.Children.Add(evidence.Length + why.Length > 0 ? Explained(verdictLine, name, [.. evidence, .. why]) : verdictLine);

        return new Border { Child = column, Name = name + "Card", Classes = { AppStyles.JudgementCard } };
    }

    /// <summary>The group's shots as the figures count them: every shot, sighters left out, excluded ones included.</summary>
    private static List<MarkedShot> GroupShots(MarkingState state)
    {
        var sighters = state.Bulls.Where(b => !b.Scoring).Select(b => b.Index).ToHashSet();
        return [.. state.Shots.Where(s => s.IsShot && !(s.Bull is { } b && sighters.Contains(b)))];
    }

    /// <summary>The shot furthest from the group's centre, which the flyer card is about.</summary>
    private static int? WorstShot(MarkingState state)
    {
        var shots = GroupShots(state);
        var offsets = GroupAnalysis.CompositeOffsets(state, shots);
        if (offsets.Count == 0)
        {
            return null;
        }

        var centre = GroupStatistics.Centre(offsets);
        return shots[Enumerable.Range(0, offsets.Count).MaxBy(i => Math.Pow(offsets[i].X - centre.X, 2) + Math.Pow(offsets[i].Y - centre.Y, 2))].Id;
    }

    /// <summary>
    /// Everything the analysis state shows that is not a figure: the header's pill and crumb, the amber line for decisions left unmade, the
    /// composite plot, the shot table and the load.
    /// </summary>
    private void ShowAnalysis(MarkingState state)
    {
        bool here = destination == Destination.Analyse, marking = !analysing && here, analysis = analysing && here;
        editorActions.IsVisible = breadcrumb.IsVisible = editorBody.IsVisible = marking;
        analysisActions.IsVisible = analysisCrumbs.IsVisible = analysisBody.IsVisible = analysis;
        settingsBody.IsVisible = destination == Destination.Settings;
        sessionsBody.IsVisible = destination == Destination.Sessions;
        libraryBody.IsVisible = destination == Destination.Library;
        ballisticsBody.IsVisible = destination == Destination.Ballistics;
        compareBody.IsVisible = destination == Destination.Compare;
        equipmentBody.IsVisible = destination == Destination.Equipment;
        settingsCrumb.IsVisible = !here;
        settingsCrumb.Text = destination switch { Destination.Sessions => "\u203a  Session records", Destination.Library => "\u203a  Targets", Destination.Ballistics => "\u203a  Ballistics", Destination.Compare => "\u203a  Compare loads", Destination.Equipment => "\u203a  Equipment", _ => "\u203a  Settings" };
        workBar.IsVisible = workShown && here;
        railHere.Classes.Set(AppStyles.Warn, here);
        railSettings.Classes.Set(AppStyles.Warn, destination == Destination.Settings);
        railSessions.Classes.Set(AppStyles.Warn, destination == Destination.Sessions);
        railLibrary.Classes.Set(AppStyles.Warn, destination == Destination.Library);
        railBallistics.Classes.Set(AppStyles.Warn, destination == Destination.Ballistics);
        railCompare.Classes.Set(AppStyles.Warn, destination == Destination.Compare);
        railEquipment.Classes.Set(AppStyles.Warn, destination == Destination.Equipment);

        // Entry 109 section 3e: the crumb is the way back, so it names what it goes back to, the image's file as the editor's crumb does, or
        // the sheet's name for a marking with no image recorded.
        sheetCrumb.Content = state.ImagePath is { } path ? Path.GetFileName(path) : plotDefinition?.Name ?? "the sheet";
        ToolTip.SetTip(sheetCrumb, "Back to the sheet, with every edit as you left it");
        // Entry 169 section 5: the badge says the one thing a shooter needs from it, and the markers, the residual and the rest are behind Show
        // work for whoever wants them.
        // Entry 465 4B: a set's tab, or a pool of saved sheets, says it of every sheet it pools, never more than the sheets did.
        var (scalesShown, noun) = ScalesShown(state);
        registrationText.Text = ScaleSaid.Pill(scalesShown);
        scaleHow.Text = ScaleSaid.How(scalesShown, units, noun);
        bool scaleChecked = ScaleSaid.AllChecked(scalesShown);
        ToolTip.SetTip(registrationPill, null);
        registrationWork.Text = state.Scale is null ? "No scale is set."
            : "Scale: from " + state.Scale.Describe(units) + (state.Scale is SheetReference && registrationResidual is { } residual ? $"; the markers fit to within {units.Length(residual)}." : ".");
        foreach (var classes in new[] { registrationPill.Classes, registrationText.Classes })
        {
            classes.Remove(AppStyles.Good);
            classes.Remove(AppStyles.Warn);
            classes.Add(scaleChecked ? AppStyles.Good : AppStyles.Warn);
        }

        // Entry 109 section 3a: a compact amber banner at the top, with a link back to the editor; entry 103 section 1's sentence behind "why".
        int open = ReviewQueue.Open(ReviewQueue.For(state, analyseSighters));
        unsettledBanner.IsVisible = open > 0;
        unsettled.Text = open == 1 ? "1 decision left unmade." : $"{open} decisions left unmade.";
        unsettledBanner.Children.Clear();
        unsettledBanner.Children.Add(Explained(bannerLine, "unsettled", open == 1
            ? "1 decision was left unmade when this was accepted, and every figure here inherits it. The sheet crumb goes back to it."
            : $"{open} decisions were left unmade when this was accepted, and every figure here inherits them. The sheet crumb goes back to them."));

        if (!sheetLabelBox.IsFocused)
        {
            sheetLabelBox.Text = state.SheetLabel ?? "";
        }

        sheetTargetName.Text = "on " + TargetName(state);

        loadLines.Children.Clear();
        loadLines.Children.Add(Readout("Rifle", state.Rifle?.Name ?? "not chosen", Tokens.SecondarySize, labelAtTop: true));
        loadLines.Children.Add(Readout("Barrel", state.Barrel ?? "not chosen", Tokens.SecondarySize, labelAtTop: true));
        loadLines.Children.Add(Readout("Load", state.Load ?? "not chosen", Tokens.SecondarySize, labelAtTop: true));
        // Entry 104 section 4: a calibre set after detection ran without one would otherwise sit beside a status line saying there was none.
        // Entry 442 section 3: the caliber is written in both units, ".224 in (5.69 mm)", so it is not a number a tap switches; switched, it
        // read ".568.96 cm (0.57 cm)" for Quack.
        loadLines.Children.Add(Readout("Caliber", state.Calibre is null ? "not set"
            : state.Detection is { Calibre: null } ? $"{state.Calibre.Name}, set after detection" : state.Calibre.Name, Tokens.SecondarySize, labelAtTop: true, tappable: false));

        ShowSetSheetsButton();

        // The plot: scoring shots only, each from its own bull; excluded ones kept and drawn hollow, marks set to not a shot absent.
        // Entry 219 item A4: the plot fills itself from the marking, the same way on the phone.
        var plotted = plot.Show(state, plotDefinition, units, ShotLabel, BullLabel);
        ShowVelocity(state);
        outlinesBox.IsVisible = state.Calibre is not null;
        int leftOut = plotted.Count(p => p.Excluded);
        hideLeftOutBox.IsVisible = leftOut > 0;
        hideLeftOutBox.Content = PlotMarks.HideLeftOutWords(leftOut);
        plotSelection.RemoveWhere(id => plotted.All(p => p.Id != id));
        if (canvas.Selected is { } selected && !plotSelection.Contains(selected))
        {
            plotSelection = [selected];
        }

        plot.Selected = plotSelection;
        plot.InvalidateVisual();

        offsetTable.Children.Clear();
        // Entry 109 section 3c: plain rows with every other one shaded, no border round each. A shot is named by its bull, so the table shows
        // one number, and a bull column only where some shot sits on a bull other than its name. The numbers are right-aligned under their
        // headings, so with a fixed number of decimals the decimal points line up.
        var centre = plot.Centre;
        // Entry 104 section 4: a column headed with the shot's number is read as sorted by it, so it is, not in detection order.
        var ordered = plotted.OrderBy(p => int.TryParse(p.Label, NumberStyles.Integer, CultureInfo.InvariantCulture, out int k) ? k : int.MaxValue).ThenBy(p => p.Label, StringComparer.Ordinal).ToList();
        bool bullColumn = ordered.Any(p => p.Bull is { } b && b != p.Label);
        // Entry 462 section 3: 44 cut "center" off. Entry 465 item 2A: up/down takes a little more, so "up/down, in" stays on one line.
        string columns = bullColumn ? "52,44,*,1.2*,*" : "52,*,1.2*,*";
        Grid Cells(IEnumerable<string> texts, bool heading, bool dim, bool struck, bool chosen = false)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(columns) };
            int c = 0;
            foreach (string text in texts)
            {
                var cell = new TextBlock
                {
                    Text = text,
                    FontFamily = heading ? Tokens.Sans : Mono,
                    FontSize = Tokens.DetailSize,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    TextAlignment = TextAlignment.Right,
                    Margin = new Thickness(0, 0, Tokens.Space8, 0),
                    TextDecorations = struck ? TextDecorations.Strikethrough : null,
                    TextWrapping = heading ? TextWrapping.Wrap : TextWrapping.NoWrap,
                    Classes = { chosen ? AppStyles.SelectedRow : heading || dim ? AppStyles.Dim : AppStyles.Secondary },
                };
                Grid.SetColumn(cell, c++);
                grid.Children.Add(cell);
            }

            return grid;
        }

        // Entry 465 item 2A: each length heading names its unit, the one chosen in Settings that the numbers under it are written in.
        string[] Heads() => [.. OffsetHeadings(units, bullColumn)];
        var head = Cells(Heads(), heading: true, dim: true, struck: false);
        head.Margin = new Thickness(Tokens.Space4, 0, Tokens.Space4, Tokens.Space4);
        offsetTable.Children.Add(head);
        int index = 0;
        Button? chosenRow = null;
        foreach (var shot in ordered)
        {
            double r = centre is { } c ? Math.Sqrt(Math.Pow(shot.Offset.X - c.X, 2) + Math.Pow(shot.Offset.Y - c.Y, 2)) : 0;
            var shown = AsDisplayed(shot.Offset);
            var texts = new List<string> { shot.Label };
            if (bullColumn)
            {
                texts.Add(shot.Bull is { } b && b != shot.Label ? b : "");
            }

            texts.AddRange([units.Number(shown.X), units.Number(-shown.Y), units.Number(r)]);
            bool chosen = plotSelection.Contains(shot.Id);
            var row = new Button
            {
                Content = Cells(texts, heading: false, dim: shot.Excluded, struck: shot.Excluded, chosen),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Classes = { AppStyles.TableRow },
                Tag = shot.Id,
            };
            if (index++ % 2 == 1)
            {
                row.Classes.Add(AppStyles.Shaded);
            }

            // Entry 425 section 2: the selected row is marked so it cannot be missed, not only tinted.
            if (chosen)
            {
                row.Classes.Add(AppStyles.SelectedRow);
                chosenRow ??= row;
            }

            ToolTip.SetTip(row, $"{shot.Named?.Name ?? "Shot " + shot.Label}{(shot.Named is null && shot.Bull is { } bull ? ", bull " + bull : "")}{(shot.Excluded ? ", excluded" : "")}");
            int id = shot.Id;
            row.Click += (_, _) => PickShots([id]);
            offsetTable.Children.Add(row);
        }

        // Entry 424 section 3: the list's own center, the mean of the shots it counts, which is the group's center from aim and the zero's
        // offset to the last digit; a shot struck through is listed and not in it, which is why a plain average of the column can differ.
        if (centre is { } middle && ordered.Count(p => !p.Excluded) is int kept and > 1)
        {
            var shownCentre = AsDisplayed(middle);
            var texts = new List<string> { "center" };
            if (bullColumn)
            {
                texts.Add("");
            }

            texts.AddRange([units.Number(shownCentre.X), units.Number(-shownCentre.Y), ""]);
            var centreRow = Cells(texts, heading: false, dim: true, struck: false);
            centreRow.Margin = new Thickness(Tokens.Space4, Tokens.Space4, Tokens.Space4, 0);
            ToolTip.SetTip(centreRow, string.Create(CultureInfo.InvariantCulture,
                $"The center of the {kept} shots counted, the group's center from aim{(kept < ordered.Count ? "; the struck-through shots are not in it" : "")}"));
            offsetTable.Children.Add(centreRow);
        }

        // Entry 425 section 2.2: a shot chosen on the plot or the picture brings its row into view, once, when the choice changes, so a
        // panel scrolled down to read something else is not pulled back on every redraw.
        int? first = chosenRow is null ? null : plotSelection.FirstOrDefault();
        if (first != rowBroughtIntoView)
        {
            rowBroughtIntoView = first;
            if (chosenRow is { } bring)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => bring.BringIntoView(), Avalonia.Threading.DispatcherPriority.Background);
            }
        }

        ShowThumbnail(state);
        ShowAimPoints(state);
        ShowFullFigures(state);
        ShowBullLoads(state);
    }

    /// <summary>
    /// Entry 465 item 2A: the headings of "Shots, from their own bull", each length with its unit ("across, in", "up/down, mm"), following
    /// the length unit chosen, since the table's numbers are written in it.
    /// </summary>
    internal static IReadOnlyList<string> OffsetHeadings(UnitSettings units, bool bullColumn)
    {
        ArgumentNullException.ThrowIfNull(units);
        string unit = UnitSettings.Symbol(units.Linear);
        List<string> heads = ["shot"];
        if (bullColumn)
        {
            heads.Add("bull");
        }

        heads.AddRange([$"across, {unit}", $"up/down, {unit}", $"radius, {unit}"]);
        return heads;
    }

    /// <summary>One scoring bull's discs from the sheet's definition, in inches, outermost first; none for a marking the definition is not known for.</summary>
    /// <summary>The shot whose row was last brought into view, entry 425 section 2.2; null when none is selected.</summary>
    private int? rowBroughtIntoView;

    /// <summary>A click on the plot or a row of its table: one shot, or the extreme spread's two, picked on the plot and selected on the sheet.</summary>
    internal void PickShots(IReadOnlyList<int> ids)
    {
        plotSelection = [.. ids];
        canvas.Selected = ids.Count > 0 ? ids[0] : null;
        status.Text = ids.Count == 2
            ? $"{ShotName(ids[0])} and {ShotNameLower(ids[1])}: the extreme spread is the distance between them."
            : ids.Count == 1 ? $"{ShotName(ids[0])}." : status.Text;
        Refresh();
    }

    /// <summary>
    /// Entry 442 section 2, the shot table from the keyboard: Up and Down choose the shot before and after, as a click would, the picture and
    /// the panels following; Home and End the first and last; Left and Right, in a pooled set, the same bull on the sheet before and after
    /// (1.6 to 2.6), since a bull holds one shot from each sheet; Esc clears the choice. The focus stays on the chosen row.
    /// </summary>
    private void OnShotKey(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || e.Source is not Control source || Avalonia.VisualTree.VisualExtensions.FindAncestorOfType<Button>(source, includeSelf: true) is not { Tag: int id } row
            || !offsetTable.Children.Contains(row))
        {
            return;
        }

        var ids = OffsetRows.Select(r => r.Tag).OfType<int>().ToList();
        int at = ids.IndexOf(id);
        if (e.Key == Key.Escape)
        {
            PickShots([]);
            FocusShotRow(id);
            e.Handled = true;
            return;
        }

        int? to = e.Key switch
        {
            Key.Up => at > 0 ? ids[at - 1] : null,
            Key.Down => at < ids.Count - 1 ? ids[at + 1] : null,
            Key.Home => ids[0],
            Key.End => ids[^1],
            Key.Left => SameBullOnSheet(id, -1, ids),
            Key.Right => SameBullOnSheet(id, 1, ids),
            _ => null,
        };
        // Up, Down, Home and End are the table's even at its ends, so they never scroll the column away from the chosen row.
        if (e.Key is Key.Up or Key.Down or Key.Home or Key.End)
        {
            e.Handled = true;
        }

        if (to is { } next)
        {
            e.Handled = true;
            if (next != id || !plotSelection.SetEquals([id]))
            {
                PickShots([next]);
            }

            FocusShotRow(next);
        }
    }

    /// <summary>The shot on the same bull of the nearest sheet before (<paramref name="step"/> -1) or after (1) in a pooled set; null on one sheet.</summary>
    private int? SameBullOnSheet(int id, int step, IReadOnlyList<int> ids)
    {
        var state = session.State;
        if (state.Find(id)?.Bull is not int bull)
        {
            return null;
        }

        int sheet = SetPool.SheetOf(bull), on = SetPool.BullOnSheet(bull);
        return ids.Select(k => (Id: k, Bull: state.Find(k)?.Bull))
            .Where(s => s.Bull is int b && SetPool.BullOnSheet(b) == on && Math.Sign(SetPool.SheetOf(b) - sheet) == step)
            .OrderBy(s => Math.Abs(SetPool.SheetOf(s.Bull!.Value) - sheet))
            .Select(s => (int?)s.Id).FirstOrDefault();
    }

    private void FocusShotRow(int id) =>
        OffsetRows.FirstOrDefault(r => r.Tag is int k && k == id)?.Focus(NavigationMethod.Directional);

    /// <summary>
    /// Accept and analyse: the analysis state, whatever is still open, which the amber line then names.
    /// <para>
    /// NOTES-FROM-PLANNING.md entry 131 section 6.3 puts one gate in front of it: on a sheet of bulls the calibre has to be answered first.
    /// It is the one question whose answer changes what GroupLab finds rather than how it shows it, and leaving it blank cost five holes on
    /// one of the range scans and the shot at the edge of the scan on another, with nothing on the screen ever saying so.
    /// </para>
    /// </summary>
    internal void Analyse()
    {
        var needed = StillNeeded();
        if (CalibreConfirmation.WhyAcceptIsHeld(session.State, calibreConfirmed) is { } held)
        {
            // Entry 163 section 4.5: what is still needed is said in one line, rather than silently refusing.
            problem.Text = held + (needed.Count > 1 ? " Also still needed: " + string.Join(", ", needed.Skip(1)) + "." : "");
            ShowNeeded();
            calibreBox.Focus();
            return;
        }

        // Entry 468 section 2.4: "Every figure", the folded figures open at once; the one remembered is not changed by it.
        if (settingsStore.LoadEveryFigure())
        {
            openingEveryFigure = true;
            moreFiguresPanel.IsExpanded = true;
            advancedPanel.IsExpanded = true;
            fullFiguresPanel.IsExpanded = true;
            openingEveryFigure = false;
        }

        // And rather than silently proceeding: the analysis is made, and the line says what it was made without.
        if (needed.Count > 0)
        {
            status.Text = "Accepted without " + string.Join(" or ", needed) + ": answer it in Setup, or say not known.";
        }

        int open = ReviewQueue.Open(ReviewQueue.For(session.State, analyseSighters));
        DiagnosticLog.Info("analysis.accept", ("open", open));
        SetAnalysing(true);
        // Error report 46: a pool is never saved as a session, and is never offered to the project as a sheet. Entry 495: it is saved as a
        // pool record instead, naming its sheets.
        if (showingPool)
        {
            SavePoolHere();
            DiagnosticLog.Info("sessions.pool.accept");
            return;
        }

        SaveSession();
        // Entry 439: the demo's sheet is one GroupLab made up, so it is never offered to the project.
        if (!targets.Current.Demo)
        {
            OfferToSend();
        }
    }

    /// <summary>
    /// Accept and analyse saves the session, entry 112 section 1: the marking with every edit and exclusion, the figures as computed, the
    /// definition it was analysed against, a proof image of about 150 dpi, and the original's path and SHA-256, never a copy of it. A second
    /// Accept on the same marking updates the same session.
    /// </summary>
    private void SaveSession()
    {
        if (sessions is null || showingPool || session.State.Shots.Count == 0)
        {
            return;
        }

        // Entry 416 section 4: a new sheet saved on the same day as the last starts with its conditions, where Remember is on, said to be the
        // last sheet's until they are changed. The day is this computer's calendar day, so a session that runs past midnight starts blank.
        if (currentSession is null && session.State.Conditions is null && settingsStore.ConditionsForNewSheet(DateOnly.FromDateTime(DateTime.Now)) is { } carried)
        {
            session.SetConditions(carried);
        }

        var state = session.State;
        string? path = state.ImagePath is { } p && File.Exists(p) ? p : null;
        var (proof, proofType) = ProofImage(path, state.Scale);
        // A second Accept on the same session updates it and keeps the day it was first saved. Entry 420 section 3: so does the same picture
        // of the same design opened again and accepted, which made a second record of the same sheet each time; the person is told.
        string? hash = path is null ? null : Sha256(path);
        var existing = currentSession is { } saved ? sessions.Get(saved) : null;
        var record = SessionRecords.Build(state, plotDefinition, units, analyseSighters, existing, hash, proof, proofType, DateTime.UtcNow, DateTime.Now);
        string? sameSheet = null;
        // Error report 40: only where its holes are the same too, since one clean picture marked by hand can be many sheets; and the record as
        // it was is kept first, as synchronization keeps one it changes.
        if (existing is null && hash is not null && SameSheetSaved(hash, record.DefinitionId, state) is { } before)
        {
            record = SessionRecords.Build(state, plotDefinition, units, analyseSighters, before, hash, proof, proofType, DateTime.UtcNow, DateTime.Now);
            sessions.Keep(SyncEngine.SessionKind, DataExport.Identity(before), before.MarkingJson, "brought up to date by the same picture accepted again",
                DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            sameSheet = $" This picture was saved before, on {before.ShotDate ?? before.CreatedUtc[..10]}, with the same holes, so that record was brought up to date rather than made twice.";
        }

        try
        {
            currentSession = sessions.Save(record);
            // Entry 140 section 1.4: from here the sheet is in a saved session, so leaving it asks nothing until it is edited again.
            MarkingIsSaved();
            savedAtUtc = DateTime.UtcNow;
            DiagnosticLog.Info("session.save", ("session", currentSession), ("shots", record.ShotCount), ("proof", proof?.Length ?? 0), ("same", sameSheet is not null));
            if (sameSheet is not null)
            {
                status.Text += sameSheet;
            }

        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
        {
            Failed("The session could not be saved", "The session could not be saved: " + ex.Message);
            DiagnosticLog.Exception(LogLevel.Warn, "session.save", ex);
        }
    }

    /// <summary>The session saved before from this picture whose holes are this marking's (error report 40), or null.</summary>
    private SessionRecord? SameSheetSaved(string hash, string? definitionId, MarkingState state)
    {
        // A quarter of an inch where the scale is known; on a picture with no scale, 25 pixels, about a hole's width on a phone picture.
        double tolerance = state.Scale is { } scale && state.Shots.FirstOrDefault() is { } first ? 0.25 * HoleSize.PixelsPerInch(scale, first.Image) : 25;
        foreach (long id in sessions!.WithImage(hash, definitionId))
        {
            if (sessions.Get(id) is not { } before)
            {
                continue;
            }

            try
            {
                if (SessionRecords.SameHoles(state, MarkingFile.Read(before.MarkingJson).State, tolerance))
                {
                    return before;
                }
            }
            catch (MarkingFileException)
            {
                // A marking that cannot be read is no reason to write over it.
            }
        }

        return null;
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(stream));
    }

    /// <summary>
    /// The proof image of DESIGN.md section 18: the original at about 150 dpi, from the scale where there is one and otherwise at 1650 pixels on
    /// the long side, as a JPEG of a few hundred kilobytes, enough to eyeball and audit. Null when there is no image to make it from.
    /// </summary>
    private static (byte[]? Bytes, string? Type) ProofImage(string? path, ScaleReference? scale)
    {
        if (path is null)
        {
            return (null, null);
        }

        using var colour = OpenCvSharp.Cv2.ImRead(path, OpenCvSharp.ImreadModes.Color | OpenCvSharp.ImreadModes.IgnoreOrientation);
        if (colour.Empty())
        {
            return (null, null);
        }

        double ppi = scale is null ? double.NaN : HoleSize.PixelsPerInch(scale, new PointD(colour.Width / 2.0, colour.Height / 2.0));
        double factor = double.IsFinite(ppi) && ppi > 0 ? Math.Min(1, 150 / ppi) : Math.Min(1, 1650.0 / Math.Max(colour.Width, colour.Height));
        using var small = new OpenCvSharp.Mat();
        OpenCvSharp.Cv2.Resize(colour, small, new OpenCvSharp.Size(), factor, factor, OpenCvSharp.InterpolationFlags.Area);
        OpenCvSharp.Cv2.ImEncode(".jpg", small, out byte[] jpeg, new OpenCvSharp.ImageEncodingParam(OpenCvSharp.ImwriteFlags.JpegQuality, 80));
        return (jpeg, "image/jpeg");
    }

    /// <summary>
    /// Reopens a saved session to its analysis, entry 112 section 1: the marking as it was saved, against the definition saved with it. The
    /// original image is opened when it is still at its path with the same SHA-256; when it is not, nothing needs it, and the screen says so.
    /// </summary>
    internal void OpenSession(long id)
    {
        if (sessions?.Get(id) is not { } record)
        {
            return;
        }

        MarkingState state;
        try
        {
            (state, _) = MarkingFile.Read(record.MarkingJson);
        }
        catch (MarkingFileException ex)
        {
            problem.Text = "The session's marking could not be read: " + ex.Message;
            ShowProblem("The session did not open", problem.Text);
            return;
        }

        NotAPool();
        bool original = record.ImagePath is { } image && File.Exists(image) && Sha256(image) == record.ImageSha256;
        if (original)
        {
            bool detect = DetectOnOpen;
            DetectOnOpen = false;
            OpenImage(record.ImagePath!);
            DetectOnOpen = detect;
        }
        else
        {
            grey = valueImage = artwork = null;
            metadata = null;
            canvas.SetImage(null, null);
            canvas.Artwork = null;
        }

        plotDefinition = record.DefinitionJson is { } json ? GltdJsonReader.Read(System.Text.Encoding.UTF8.GetBytes(json)).Definition : null;
        registrationResidual = null;
        detectedState = null;
        // Entry 383: a marking holds its photo's file name only; the photo itself is where this computer's record says.
        session.Load(state with { ImagePath = record.ImagePath ?? state.ImagePath });
        MarkingIsSaved();
        currentSession = id;
        destination = Destination.Analyse;
        SetAnalysing(true);
        DiagnosticLog.Info("session.open", ("session", id), ("original", original));
        status.Text = original
            ? $"Reopened the session of {record.ShotDate}, {record.SheetName}."
            : $"Reopened the session of {record.ShotDate}, {record.SheetName}. The original image is not where it was, so everything shown is from the saved marking.";
    }

    /// <summary>The session this marking was saved as, for the headless tests.</summary>
    internal long? CurrentSession => currentSession;

    /// <summary>The store, for the headless tests.</summary>
    internal SessionStore? Sessions => sessions;

    /// <summary>
    /// The Session records screen, entry 112 section 1: every session newest first, its date, sheet, rifle, load, distance, shot count and mean
    /// radius with its interval, filtered by rifle and by load. A row opens its session; delete asks first. The concept draws no such screen,
    /// so it is the shot table's style, with entry 109's rows and hairlines, and nothing new.
    /// </summary>
    private Control BuildSessions()
    {
        var column = new StackPanel { Margin = new Thickness(Tokens.Space24, Tokens.Space20), Spacing = Tokens.Space12 };
        column.Children.Add(new TextBlock { Text = "Session records", Classes = { AppStyles.Title } });
        column.Children.Add(Line("Every sheet saved by Accept and analyze, newest first until you click a heading to sort by it. A row opens its analysis."));
        var filters = Row(FieldLabel("Rifle"), sessionRifle, FieldLabel("Load"), sessionLoad);
        foreach (var combo in new[] { sessionRifle, sessionLoad })
        {
            combo.SelectionChanged += (_, _) =>
            {
                if (!fillingSessions)
                {
                    FillSessions();
                }
            };
        }

        column.Children.Add(filters);
        // Entry 113 section 2: each row's box chooses it for comparing, and two or more chosen compare side by side.
        column.Children.Add(Row(Button("Compare the chosen", CompareChosen), new TextBlock { Text = "Tick two or more sessions to compare their loads.", VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Secondary } }));
        column.Children.Add(Row(Button("Pool the chosen", PoolChosen), new TextBlock { Text = PoolChosenHint, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Secondary } }));
        // Suggestion 80 (Alan's yes, 2026-12-10): the ticked rows deleted together, asking first.
        column.Children.Add(Row(Button("Delete the chosen", DeleteChosen), new TextBlock { Text = DeleteChosenHint, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Secondary } }));
        column.Children.Add(sessionPoolPanel);
        column.Children.Add(sessionDeletePanel);
        column.Children.Add(sessionTrendPanel);
        column.Children.Add(sessionRows);
        return new ScrollViewer { Content = column, IsVisible = false };
    }

    /// <summary>
    /// The Session records columns. Error report 54: the date and the mean radius were cut off on a Mac at fixed widths of 96 and 220,
    /// so those two are as wide as their widest text in the font they are drawn in, never narrower than before and never wider than a
    /// limit that keeps the sheet's name readable.
    /// </summary>
    internal static string SessionColumnsFor(IEnumerable<string> dates, IEnumerable<string> radii)
    {
        double Widest(IEnumerable<string> texts, string heading, double least, double most)
        {
            double widest = Measured(heading, Tokens.Sans);
            foreach (string text in texts)
            {
                widest = Math.Max(widest, Measured(text, Mono));
            }

            // The cell's own right margin, and two pixels so rounding never trims the last character.
            return Math.Clamp(Math.Ceiling(widest + Tokens.Space8 + 2), least, most);
        }

        static double Measured(string text, FontFamily font) => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(font), Tokens.DetailSize, null).WidthIncludingTrailingWhitespace;

        double date = Widest(dates, "date", 96, 200);
        double radius = Widest(radii, "mean radius, interval", 220, 340);
        return string.Create(CultureInfo.InvariantCulture, $"{date},*,150,150,76,56,{radius},Auto");
    }

    private const double SessionBoxWidth = 32;

    private const double SessionDeleteWidth = 76;

    /// <summary>Fills the Session records list from the store, with the filters as chosen.</summary>
    private void FillSessions()
    {
        sessionRows.Children.Clear();
        if (sessions is null)
        {
            sessionRows.Children.Add(Line("The session database could not be opened, so there are no records to show."));
            return;
        }

        fillingSessions = true;
        string? rifle = sessionRifle.SelectedIndex > 0 ? sessionRifle.SelectedItem as string : null;
        string? load = sessionLoad.SelectedIndex > 0 ? sessionLoad.SelectedItem as string : null;
        var all = sessions.List();
        sessionRifle.ItemsSource = new[] { "Every rifle" }.Concat(all.Select(s => s.Rifle).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)).ToList();
        sessionLoad.ItemsSource = new[] { "Every load" }.Concat(all.Select(s => s.Load).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)).ToList();
        sessionRifle.SelectedItem = rifle ?? "Every rifle";
        sessionLoad.SelectedItem = load ?? "Every load";
        fillingSessions = false;

        var sessionList = sessions.List(rifle, load);
        FillSessionTrend(load, sessionList);
        // Entry 495 section 2: a saved pool is one row among the sessions, sorted and filtered as one, dated by its newest sheet.
        var poolRows = PoolRows(rifle, load);
        var poolNames = poolRows.ToDictionary(p => p.Row.Id, p => SessionPools.Called(p.Row));
        var list = SessionListing.Sorted(SessionPools.Merged(sessionList, poolRows.Select(p => p.Row)), sessionOrder, sizeOnPaperFirst);

        // Entry 463 section 2: a session changed on two devices waits here to be chosen between, banner first and its row tagged.
        // Entry 498 section 3: a pooled set changed on two devices waits the same way, its row tagged by the pool's row id.
        var toChoose = SessionsToChoose();
        var poolsToChoose = PoolsToChoose();
        if (SyncChooseBanner(toChoose, poolsToChoose) is { } banner)
        {
            sessionRows.Children.Add(banner);
        }

        var twoVersions = toChoose.Where(w => w.Here is not null).ToDictionary(w => w.Here!.Id, w => w.Conflict.Id);
        foreach (var (conflict, here, _) in poolsToChoose.Where(w => w.Here is not null))
        {
            twoVersions[SessionPools.RowId(here!.Id)] = conflict.Id;
        }

        if (list.Count == 0)
        {
            sessionRows.Children.Add(Line(all.Count == 0 && poolRows.Count == 0 ? "No sessions yet. Accept and analyze on a marked sheet saves one." : "No session matches the rifle and load chosen."));
            return;
        }

        // Entry 295 section 3: a session is called what tells it from the others, and the date column gains the time where two would read the same.
        var named = SessionNames.For(list);
        // GitHub issue 2, point 4: as an angle where the distance is known, so sheets shot at different distances compare.
        string RadiusWords(SessionSummary s) => SessionListing.MeanRadius(s, units, sizeOnPaperFirst, range: true) ?? "";
        string columns = SessionColumnsFor(named.Select(n => n.When), list.Select(RadiusWords));

        Grid Cells(IEnumerable<string> texts, bool heading)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(columns) };
            int c = 0;
            foreach (string text in texts)
            {
                var cell = new TextBlock
                {
                    Text = text,
                    FontSize = Tokens.DetailSize,
                    FontFamily = heading || c is 1 or 2 or 3 ? Tokens.Sans : Mono,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, Tokens.Space8, 0),
                    HorizontalAlignment = c >= 4 ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                    Classes = { heading ? AppStyles.Dim : AppStyles.Secondary },
                };
                Control placed = cell;
                if (heading)
                {
                    // GitHub issue 5: a heading sorts by its column, and the one sorted by carries an arrow for which way.
                    var column = (SessionColumn)c;
                    bool sorted = sessionOrder.Column == column;
                    var button = new Button { Content = cell, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = cell.HorizontalAlignment, Background = Tokens.Clear, BorderThickness = new Thickness(0), Padding = new Thickness(0), Margin = new Thickness(0) };
                    cell.Text = sorted ? text + (sessionOrder.Descending ? " \u2193" : " \u2191") : text;
                    ToolTip.SetTip(button, sorted ? "Turn this order round" : "Sort by " + text);
                    Avalonia.Automation.AutomationProperties.SetName(button, "Sort by " + text + (sorted ? sessionOrder.Descending ? ", sorted now, largest or newest first" : ", sorted now, smallest or oldest first" : ""));
                    button.Click += (_, _) => SortSessions(column);
                    placed = button;
                }

                Grid.SetColumn(placed, c++);
                grid.Children.Add(placed);
            }

            return grid;
        }

        // The heading has the rows' shape, a box's width on the left and Delete's on the right, so each heading sits over its column.
        var head = Cells(["date", "sheet", "rifle", "load", "distance", "shots", "mean radius, interval"], heading: true);
        head.Margin = new Thickness(Tokens.Space4, 0, Tokens.Space4, Tokens.Space4);
        var heading = new DockPanel();
        var boxSpace = new Border { Width = SessionBoxWidth };
        var deleteSpace = new Border { Width = SessionDeleteWidth };
        DockPanel.SetDock(boxSpace, Dock.Left);
        DockPanel.SetDock(deleteSpace, Dock.Right);
        heading.Children.Add(boxSpace);
        heading.Children.Add(deleteSpace);
        heading.Children.Add(head);
        sessionRows.Children.Add(heading);
        int index = 0;
        foreach (var (s, name) in list.Zip(named))
        {
            string distance = s.DistanceInches is { } d ? string.Create(CultureInfo.InvariantCulture, $"{UnitSettings.DistanceFromInches(d, units.Distance):0} {UnitSettings.Symbol(units.Distance)}") : "";
            string radius = RadiusWords(s);
            // Entry 511 section 1: the session's own name first, the target's after it.
            var cells = Cells([name.When, SessionNames.Titled(s.SheetName, s.Label), s.Rifle ?? "", s.Load ?? "", distance, s.ShotCount.ToString(CultureInfo.InvariantCulture), radius], heading: false);
            long id = s.Id;
            var open = new Button { Content = cells, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Classes = { AppStyles.TableRow } };
            if (index++ % 2 == 1)
            {
                open.Classes.Add(AppStyles.Shaded);
            }

            long? poolId = SessionPools.PoolOf(id);
            string? onPaper = SessionListing.MeanRadius(s, units, onPaper: true, range: true) is { } size && size != radius ? $"\nMean radius {size} on the paper" : null;
            ToolTip.SetTip(open, (poolId is null ? $"Open the session {name.Name}, {name.Sheet}" : $"Open the {poolNames[id]}") + onPaper);
            open.Click += (_, _) => Leaving(() =>
            {
                if (poolId is { } p)
                {
                    OpenSavedPool(p);
                }
                else
                {
                    OpenSession(id);
                }
            });
            var delete = Button("Delete", () => { });
            delete.Width = SessionDeleteWidth;

            var row = new DockPanel();
            var choose = new CheckBox { IsChecked = sessionChosen.Contains(id), VerticalAlignment = VerticalAlignment.Center, Width = SessionBoxWidth };
            choose.IsCheckedChanged += (_, _) => ChooseSession(id, choose.IsChecked == true);
            ToolTip.SetTip(choose, "Choose for comparing");
            Avalonia.Automation.AutomationProperties.SetName(choose, $"Compare the session {name.Name}, {name.Sheet}");
            DockPanel.SetDock(choose, Dock.Left);
            DockPanel.SetDock(delete, Dock.Right);
            row.Children.Add(choose);
            row.Children.Add(delete);
            if (twoVersions.TryGetValue(id, out long waitingConflict))
            {
                // Entry 463 section 2: this session is waiting to be chosen between; the tag opens the side by side.
                var tag = Button(SyncScreens.TwoVersions, () => ShowSyncConflict(waitingConflict));
                ToolTip.SetTip(tag, id < 0 ? SyncScreens.PoolConflictTitle : SyncScreens.ConflictTitle);
                tag.Classes.Add(AppStyles.Warn);
                DockPanel.SetDock(tag, Dock.Right);
                row.Children.Add(tag);
            }

            row.Children.Add(open);
            // Error report 76: a pool's row is renamed as a session's is, its menu's Open opening the pool.
            OfferRename(row, open, id, s.Label, () => { if (poolId is { } p) { OpenSavedPool(p); } else { OpenSession(id); } });

            // Delete asks first: the button gives way to the question and its two answers. Entry 495: deleting a pool deletes only the pool, and
            // deleting a sheet a pool uses names the pools and what happens to them.
            delete.Click += (_, _) =>
            {
                row.Children.Remove(delete);
                string question = poolId is not null ? SessionPools.DeletePoolQuestion
                    : SessionPools.DeleteSheetQuestion(sessions.Get(id) is { } record
                        ? [.. sessions.PoolsUsing(record).Select(p => (p, poolNames.TryGetValue(SessionPools.RowId(p.Id), out var n) ? n : SessionPools.RowName(p.Sheets.Count)))]
                        : []) ?? "Delete this session?";
                var confirm = Row(new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap, MaxWidth = 520, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Warn } },
                    Button("Delete", () =>
                    {
                        if (poolId is { } p)
                        {
                            int sheets = sessions.GetPool(p)?.Sheets.Count ?? 0;
                            sessions.DeletePool(p);
                            DiagnosticLog.Info("sessions.pool.delete", ("pool", p));
                            // A pool open in the tab showing is not saved again when that tab closes: deleted is gone.
                            if (poolSources?.PoolId == p)
                            {
                                poolSources = null;
                            }

                            status.Text = SessionPools.DeletedWords(sheets);
                            FillSessions();
                            return;
                        }

                        sessions.Delete(id);
                        DiagnosticLog.Info("session.delete", ("session", id));
                        if (currentSession == id)
                        {
                            currentSession = null;
                        }

                        FillSessions();
                    }),
                    Button("Keep it", FillSessions));
                DockPanel.SetDock(confirm, Dock.Right);
                row.Children.Insert(0, confirm);
            };
            sessionRows.Children.Add(row);
        }
    }

    /// <summary>GitHub issue 5: sorts Session records by a column, or turns it round where it is sorted by it already.</summary>
    internal void SortSessions(SessionColumn column)
    {
        sessionOrder = sessionOrder.Clicked(column);
        FillSessions();
        // The list is filled again, so the heading clicked keeps the keyboard's place.
        sessionRows.GetLogicalDescendants().OfType<Grid>().FirstOrDefault()?.Children.ElementAtOrDefault((int)column)?.Focus();
    }

    /// <summary>The Session records headings as shown, for the headless tests.</summary>
    internal IReadOnlyList<string> SessionHeadings =>
        [.. sessionRows.GetLogicalDescendants().OfType<Grid>().First().Children.OfType<Button>().Select(b => ((TextBlock)b.Content!).Text ?? "")];

    /// <summary>
    /// The sessions of one load over time, NOTES-FROM-PLANNING.md entry 141 section 5.2.4. It appears only when the filters name a single
    /// load, because "is this load getting better or worse" is not a question that can be asked of a mixture of loads, and a chart drawn
    /// over several of them would answer a question nobody asked.
    /// </summary>
    private void FillSessionTrend(string? load, IReadOnlyList<SessionSummary> list)
    {
        sessionTrendPanel.Children.Clear();
        if (load is null)
        {
            sessionTrendPanel.Children.Add(Line("Choose one load above to see whether it is getting better or worse."));
            return;
        }

        var points = list
            .Where(s => s.MeanRadiusInches is not null)
            .Select(s => new SessionPoint(WhenShot(s), s.MeanRadiusInches!.Value, s.MeanRadiusLowerInches, s.MeanRadiusUpperInches, s.ShotCount))
            .OrderBy(p => p.When)
            .ToList();

        sessionTrend.Points = points;
        sessionTrend.Load = load;
        sessionTrend.Length = units.Length;
        sessionTrend.InvalidateVisual();

        sessionTrendPanel.Children.Add(new TextBlock { Text = "Is this load getting better or worse?", Classes = { AppStyles.Section } });
        if (points.Count > 0)
        {
            sessionTrendPanel.Children.Add(sessionTrend);
        }

        sessionTrendPanel.Children.Add(Line(sessionTrend.Description));
    }

    /// <summary>When a session was shot: its shot date where it has one, and the date it was recorded where it does not.</summary>
    private static DateTime WhenShot(SessionSummary session) =>
        DateTime.TryParse(session.ShotDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var shot) ? shot
            : DateTime.TryParse(session.CreatedUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var made) ? made
            : DateTime.MinValue;

    /// <summary>What the sessions-over-time chart says, for the headless tests.</summary>
    internal string SessionTrendDescription =>
        string.Join(" ", sessionTrendPanel.Children.OfType<TextBlock>().Select(t => t.Text));

    /// <summary>The Session records rows' texts, for the headless tests.</summary>
    internal IReadOnlyList<string> SessionRowTexts =>
        [.. sessionRows.Children.OfType<DockPanel>().Where(r => r.Children.OfType<Button>().Any(b => b.Classes.Contains(AppStyles.TableRow))).Select(r => string.Join(" | ", r.Children.OfType<Button>().Where(b => b.Classes.Contains(AppStyles.TableRow))
            .SelectMany(b => ((Grid)b.Content!).Children.OfType<TextBlock>()).Select(t => t.Text)))];

    /// <summary>Picks a rifle or load in the Session records filters, for the headless tests.</summary>
    internal void FilterSessions(string? rifle, string? load)
    {
        FillSessions();
        sessionRifle.SelectedItem = rifle ?? "Every rifle";
        sessionLoad.SelectedItem = load ?? "Every load";
        FillSessions();
    }

    /// <summary>The sheet crumb: back to the editor, every edit as it was left.</summary>
    internal void BackToEditor() => SetAnalysing(false);

    /// <summary>
    /// Show work, entry 105 section 6: shows or hides the work bar in whichever state is showing, and remembers it. The two toggles, one in
    /// each state's header, always agree.
    /// </summary>
    internal void SetShowWork(bool shown, bool remember = true)
    {
        workShown = shown;
        workBar.IsVisible = shown && destination == Destination.Analyse;
        showWorkEditor.IsChecked = showWorkAnalysis.IsChecked = shown;
        if (remember)
        {
            settingsStore.SaveShowWork(shown);
        }

        ShowWorkAttention();
    }

    /// <summary>
    /// DESIGN.md section 19: the trace is never the only place an error appears. The error itself is in the panel and the status line either
    /// way; with the bar hidden, Show work also says a stage failed or was degraded, in red or amber, so the detail behind it is not silent.
    /// </summary>
    private void ShowWorkAttention()
    {
        // A store-bought target has no codes to read: on a picture recognized as one, the codes' stage is expected to fail and is not counted.
        bool storeBought = recognizedPicture is not null && recognizedPicture == session.State.ImagePath;
        int failed = stages.Count(r => r.Status == StageStatus.Failed && !(storeBought && r.Stage == "S0.identify")), degraded = stages.Count(r => r.Status == StageStatus.Degraded);
        // Entry 356 section 2: a dismissed problem is named by Show work, the way back to what went wrong.
        failed = sheetProblem is not null ? Math.Max(1, failed) : failed;
        string label = !workShown && sheetProblem is not null ? OpeningWords.ShowWorkSays
            : workShown || failed + degraded == 0
            ? "Show work"
            : failed > 0
                ? $"Show work: {failed} stage{(failed == 1 ? "" : "s")} failed"
                : $"Show work: {degraded} stage{(degraded == 1 ? "" : "s")} degraded";
        foreach (var toggle in new[] { showWorkEditor, showWorkAnalysis })
        {
            toggle.Content = label;
            toggle.Classes.Remove(AppStyles.Alert);
            toggle.Classes.Remove(AppStyles.Warn);
            if (!workShown && failed > 0)
            {
                toggle.Classes.Add(AppStyles.Alert);
            }
            else if (!workShown && degraded > 0)
            {
                toggle.Classes.Add(AppStyles.Warn);
            }
        }
    }

    /// <summary>Whether the work bar is showing, and what Show work says, for the headless tests.</summary>
    internal (bool Shown, string Label) WorkBar => (workBar.IsVisible, showWorkEditor.Content as string ?? "");

    /// <summary>
    /// A body's columns, entry 105 section 1: an optional left column, the centre, and a right column, with a splitter beside each side
    /// column. Each side column opens at the width a person last dragged it to, or the design's width, and cannot be dragged shut.
    /// </summary>
    private Grid Columns(string name, Control? left, Control centre, Control right)
    {
        var grid = new Grid();
        ColumnDefinition Side(string which, double fallback)
        {
            double width = Math.Clamp(settingsStore.LoadColumnWidth($"{name}.{which}") ?? fallback, SideMinimum, SideMaximum);
            return new ColumnDefinition(width, GridUnitType.Pixel) { MinWidth = SideMinimum, MaxWidth = SideMaximum };
        }

        void Splitter(int column, string which, ColumnDefinition side)
        {
            var splitter = Grip();
            splitter.DragCompleted += (_, _) => settingsStore.SaveColumnWidth($"{name}.{which}", side.ActualWidth);
            Grid.SetColumn(splitter, column);
            grid.Children.Add(splitter);
        }

        int at = 0;
        if (left is not null)
        {
            var leftColumn = Side("left", 300);
            grid.ColumnDefinitions.Add(leftColumn);
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Grid.SetColumn(left, 0);
            grid.Children.Add(left);
            Splitter(1, "left", leftColumn);
            at = 2;
        }

        grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star) { MinWidth = CentreMinimum });
        Grid.SetColumn(centre, at);
        grid.Children.Add(centre);
        var rightColumn = Side("right", Tokens.RightColumnWidth);
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(rightColumn);
        Splitter(at + 1, "right", rightColumn);
        Grid.SetColumn(right, at + 2);
        grid.Children.Add(right);

        // NOTES-FROM-PLANNING.md entry 243 section 1.2, question 58's option A: at the default size and above nothing changes. Narrower,
        // the side columns give up width toward their minimums, in proportion to what each has to give, and nothing is saved; narrower
        // than the minimums allow, the right column moves under the image. A 1920 screen at 200 percent is 960 wide and a 1366 laptop 683.
        var leftSide = left is not null ? grid.ColumnDefinitions[0] : null;
        double wantLeft = leftSide?.Width.Value ?? 0, wantRight = rightColumn.Width.Value;
        var rightSplitter = grid.Children.OfType<GridSplitter>().Last();
        bool stacked = false;
        void Fit(double width)
        {
            double splitters = (left is not null ? 2 : 1) * GripWidth;
            double least = (left is not null ? SideMinimum : 0) + SideMinimum + CentreMinimum + splitters;
            if (width < least)
            {
                if (!stacked)
                {
                    stacked = true;
                    grid.RowDefinitions = new RowDefinitions("3*,2*");
                    rightColumn.MinWidth = 0;
                    rightColumn.Width = new GridLength(0);
                    rightSplitter.IsVisible = false;
                    Grid.SetColumn(right, at);
                    Grid.SetRow(right, 1);
                }

                if (leftSide is not null)
                {
                    leftSide.Width = new GridLength(SideMinimum);
                }

                return;
            }

            if (stacked)
            {
                stacked = false;
                grid.RowDefinitions = [];
                rightColumn.MinWidth = SideMinimum;
                rightSplitter.IsVisible = true;
                Grid.SetColumn(right, at + 2);
                Grid.SetRow(right, 0);
            }

            double want = wantLeft + wantRight + CentreMinimum + splitters;
            double over = Math.Max(0, want - width);
            double give = (wantLeft - (leftSide is null ? 0 : SideMinimum)) + (wantRight - SideMinimum);
            double share = give > 0 ? Math.Min(1, over / give) : 0;
            if (leftSide is not null)
            {
                leftSide.Width = new GridLength(wantLeft - ((wantLeft - SideMinimum) * share));
            }

            rightColumn.Width = new GridLength(wantRight - ((wantRight - SideMinimum) * share));
        }

        grid.SizeChanged += (_, e) =>
        {
            if (Math.Abs(e.NewSize.Width - e.PreviousSize.Width) > 0.5)
            {
                Fit(e.NewSize.Width);
            }
        };
        foreach (var splitter in grid.Children.OfType<GridSplitter>())
        {
            // A width a person drags to is what the columns come back to when the window widens again.
            splitter.DragCompleted += (_, _) =>
            {
                wantLeft = leftSide?.Width.Value ?? 0;
                wantRight = rightColumn.Width.Value;
            };
        }

        // Entry 298 section 3: Reset layout puts both side columns back to the design's widths.
        layoutResets.Add(() =>
        {
            wantLeft = leftSide is null ? 0 : 300;
            wantRight = Tokens.RightColumnWidth;
            if (leftSide is not null)
            {
                leftSide.Width = new GridLength(wantLeft);
            }

            rightColumn.Width = new GridLength(wantRight);
            if (grid.Bounds.Width > 0)
            {
                Fit(grid.Bounds.Width);
            }
        });
        return grid;
    }

    private void SetAnalysing(bool on)
    {
        analysing = on;
        discardConfirm.IsVisible = false;
        Refresh();
    }

    /// <summary>Discard edits asks first: the button gives way to a question with the two answers.</summary>
    private void AskDiscard()
    {
        discardConfirm.IsVisible = true;
        discardButton.IsVisible = false;
    }

    private void ConfirmDiscard()
    {
        discardConfirm.IsVisible = false;
        if (detectedState is { } detected)
        {
            session.Restore(detected);
            status.Text = "Edits discarded: the marking is as detection left it. Undo brings the edits back.";
        }
    }

    /// <summary>Whether the window is in the analysis state, for the headless tests.</summary>
    internal bool Analysing => analysing;

    /// <summary>What the zero block's picture is showing, entry 131 section 6.2, or null where there is none.</summary>

    /// <summary>The alert line, for tests: what the window is telling the person is wrong.</summary>
    internal string ProblemText => problem.Text ?? "";

    /// <summary>The composite plot, for the headless tests.</summary>
    internal CompositePlot Plot => plot;

    /// <summary>The rows of the Shots table, entry 425, for the tests.</summary>
    internal IReadOnlyList<Button> OffsetRows => [.. offsetTable.Children.OfType<Button>()];

    /// <summary>The headings of "Shots, from their own bull", for the tests (entry 465 item 2A).</summary>
    internal IReadOnlyList<string> OffsetHeads => [.. offsetTable.Children.OfType<Grid>().First().Children.OfType<TextBlock>().Select(t => t.Text ?? "")];

    /// <summary>The composite plot's four mark toggles, CEP 50, CEP 90, CEP 95 and the extreme spread, for the headless tests.</summary>
    internal IReadOnlyList<CheckBox> PlotToggles => [cep50Box, cep90Box, cep95Box, spreadBox];

    /// <summary>GitHub issue 4's switch, for the headless tests.</summary>
    internal CheckBox HideLeftOutBox => hideLeftOutBox;

    /// <summary>Entry 227 section 3: the CEP 99 toggle and the figure rows, for the headless tests.</summary>
    internal CheckBox Cep99Toggle => cep99Box;

    internal IReadOnlyList<string> FigureNames => [.. Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(statistics).Concat(Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(advancedFigures)).OfType<TextBlock>().Select(b => b.Text ?? "")];

    internal string CepPercentSaid => cepPercentSaid.Text ?? "";

    /// <summary>The plot's two framings, Group and Whole target, for the headless tests.</summary>
    internal (RadioButton Group, RadioButton Whole) PlotFraming => (groupView, wholeView);

    /// <summary>The amber banner naming decisions left unmade, or empty when there are none, for the headless tests.</summary>
    internal string UnsettledText => unsettledBanner.IsVisible ? unsettled.Text ?? "" : "";

    /// <summary>Every line of the banner, its "why" included, for the headless tests.</summary>
    internal IEnumerable<string> UnsettledLines => unsettledBanner.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    /// <summary>The header pill's text in whichever state is showing, for the headless tests.</summary>
    internal string PillText => analysing ? registrationText.Text ?? "" : reviewCount.Text ?? "";

    /// <summary>Each judgement card's lines, verdict first, for the headless tests.</summary>
    internal IReadOnlyList<IReadOnlyList<string>> JudgementCards => [.. judgements.Children.OfType<Border>().Select(b => (IReadOnlyList<string>)[.. b.GetLogicalDescendants().OfType<TextBlock>().Where(t => !t.GetLogicalAncestors().OfType<Button>().Any()).Select(t => t.Text ?? "")])];

    /// <summary>The analysis state's right column's section headings, in order, for the headless tests.</summary>
    internal IEnumerable<string> FigureColumnHeadings =>
        analysisBody.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains(AppStyles.Section)).Select(t => t.Text ?? "");

    /// <summary>The shots the plot has picked, for the headless tests.</summary>
    internal IReadOnlySet<int> PlotSelection => plotSelection;

    /// <summary>
    /// Every shot as a row, NOTES-FROM-PLANNING.md entry 39 section 4, in the sheet's order and named by its bull (entry 75). A row selects its
    /// shot on the image; at twenty-five shots finding one on the image is a hunt, and finding it in the list is not.
    /// <para>
    /// Entry 407 section 3 (concept 2B, Alan's pick): short rows, the shot, across, up or down and how far from its own bull, a left-out shot's
    /// numbers struck through and "left out" beside them. Clicking a row, or the shot on the sheet, opens it in place, one at a time, with its
    /// bull (the nearest first and marked), its place in the firing order, the Counted box that replaced Exclude and Restore, where it came
    /// from, and "Delete, not a hole", which replaced the row's "Not a shot" and keeps what it kept: the mark, its provenance and Undo. The tick
    /// boxes for putting several shots on a bull at once stay (entry 141 section 5.3.3).
    /// </para>
    /// </summary>
    private void BuildShotList()
    {
        shotList.Children.Clear();
        var state = session.State;
        if (state.Shots.Count == 0)
        {
            tickedShots.Clear();
            shotList.Children.Add(Line("None yet."));
            return;
        }

        tickedShots.RemoveWhere(id => state.Find(id) is null);
        assignTicked = null;
        if (tickedShots.Count >= 2 && state.Bulls.Count > 0)
        {
            shotList.Children.Add(AssignTheTicked(state));
        }

        var labels = ShotLabels.For(state).ToDictionary(l => l.ShotId);
        foreach (var listed in ShotRows.Rows(state))
        {
            var shot = state.Find(listed.ShotId)!;
            int id = shot.Id;
            var label = labels[id];

            // A named shot is its bull's label; a word, unassigned or not a shot, is followed by where the mark is, because the word alone
            // does not say which one; a plain group's shot is named by where it is.
            string name = label.Text is not { } named ? WhereOnTarget(state, shot.Image)
                : shot.NotAShot || shot.Bull is null ? $"{named}, {WhereOnTarget(state, shot.Image)}"
                : named;
            string text = name + (listed.LeftOut ? ", left out" : "");
            bool open = id == canvas.Selected;
            var select = new Button
            {
                Content = new TextBlock
                {
                    Text = text,
                    FontFamily = Mono,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    FontWeight = open ? FontWeight.Bold : FontWeight.Normal,
                },
                Tag = id,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0),
            };
            ToolTip.SetTip(select, text);
            select.Click += (_, _) =>
            {
                canvas.Selected = canvas.Selected == id ? null : id;
                Refresh();
            };

            // NOTES-FROM-PLANNING.md entry 73 section 6: the row fits the column, its text giving way first.
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            AddCell(row, Tick(id), 0);
            AddCell(row, select, 1);
            AddCell(row, Numbers(listed), 2);
            shotList.Children.Add(row);
            if (open)
            {
                shotList.Children.Add(OpenShot(state, shot));
            }
        }
    }

    /// <summary>Entry 407 section 3.1: across, up or down and how far, struck through when the shot is left out.</summary>
    private TextBlock Numbers(ShotListRow row)
    {
        string said = row.NotAHole ? "not a hole"
            : row.AcrossInches is { } a && row.UpInches is { } u && row.RadiusInches is { } r
                ? $"{units.Length(Math.Abs(a))} {(a >= 0 ? "R" : "L")}  {units.Length(Math.Abs(u))} {(u >= 0 ? "U" : "D")}  {units.Length(r)}"
                : "";
        var numbers = new TextBlock { Text = said, FontFamily = Mono, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Faint } };
        if (row.LeftOut)
        {
            numbers.TextDecorations = TextDecorations.Strikethrough;
        }

        ToolTip.SetTip(numbers, row.NotAHole ? "Marked as not a hole: kept, and counted in nothing" : "Across, up or down, and how far from its own bull");
        return numbers;
    }

    /// <summary>
    /// Entry 407 section 3.2: the open row, under it. Its bull, nearest first; its place in the firing order; Counted; where it came from; and
    /// Delete, not a hole. A mark that is not a hole offers only to be a hole again.
    /// </summary>
    private Control OpenShot(MarkingState state, MarkedShot shot)
    {
        int id = shot.Id;
        var card = new StackPanel { Spacing = Tokens.Space4, Margin = new Thickness(Tokens.Space16, Tokens.Space4, 0, Tokens.Space8) };
        if (shot.NotAShot)
        {
            card.Children.Add(Line("Marked as not a hole. The mark and where it came from are kept, and it counts in nothing."));
            card.Children.Add(Row(Button("It is a hole", () => session.SetNotAShot(id, false))));
            return new Border { Child = card, Classes = { AppStyles.ResultCard } };
        }

        if (state.Bulls.Count > 0)
        {
            card.Children.Add(Row(new TextBlock { Text = "Bull", VerticalAlignment = VerticalAlignment.Center, MinWidth = 60 }, BullPicker(state, shot)));
        }

        var fired = new ComboBox { ItemsSource = ShotRows.FiredChoices(state), SelectedIndex = shot.Fired ?? 0, MinWidth = 120 };
        Avalonia.Automation.AutomationProperties.SetName(fired, $"Place in the firing order for {ShotNameLower(id)}");
        fired.SelectionChanged += (_, _) =>
        {
            int? place = fired.SelectedIndex > 0 ? fired.SelectedIndex : null;
            if (place != session.State.Find(id)?.Fired)
            {
                session.SetFired(id, place);
            }
        };
        card.Children.Add(Row(new TextBlock { Text = "Fired", VerticalAlignment = VerticalAlignment.Center, MinWidth = 60 }, fired));

        // Entry 407 section 4.1: leaving a shot out asks no reason now; one already stored is kept and shown in the Selected shot area.
        var counted = new CheckBox { Content = "Counted", IsChecked = shot.Exclusion is null };
        Avalonia.Automation.AutomationProperties.SetName(counted, $"Counted: {ShotNameLower(id)}");
        counted.IsCheckedChanged += (_, _) =>
        {
            bool on = counted.IsChecked == true;
            if (on != (session.State.Find(id)?.Exclusion is null))
            {
                session.SetExclusion(id, on ? null : ExclusionReason.ByShooter);
            }
        };
        card.Children.Add(counted);
        card.Children.Add(new TextBlock { Text = ShotRows.From(shot), Classes = { AppStyles.Secondary } });
        card.Children.Add(Row(Button("Delete, not a hole", () =>
        {
            session.SetNotAShot(id, true);
            status.Text = $"{ShotName(id)} marked not a hole. The mark is kept; Undo puts it back.";
        })));
        return new Border { Child = card, Classes = { AppStyles.ResultCard } };
    }

    /// <summary>
    /// A shot's tick box, NOTES-FROM-PLANNING.md entry 141 section 5.3.3: "select several shots and assign them together".
    /// <para>
    /// <b>Why a tick box rather than control-clicking the marks.</b> On the marking canvas control-click and shift-click already mean
    /// something: entry 115 section 2 gave them to choosing bulls for the load field, and says "never a hole". Rather than move a gesture
    /// people have learnt, the several-shots answer lives where the one-shot answer already is, in the list, using the control Session
    /// records already uses for choosing several of something.
    /// </para>
    /// </summary>
    private Control Tick(int id)
    {
        var tick = new CheckBox { IsChecked = tickedShots.Contains(id), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Tokens.Space4, 0) };
        Avalonia.Automation.AutomationProperties.SetName(tick, $"Choose {ShotNameLower(id)}");
        ToolTip.SetTip(tick, "Choose this shot, to assign several at once");
        tick.IsCheckedChanged += (_, _) =>
        {
            bool was = tickedShots.Count >= 2;
            if (tick.IsChecked == true)
            {
                tickedShots.Add(id);
            }
            else
            {
                tickedShots.Remove(id);
            }

            // Only rebuild where the bar itself appears or goes, so ticking a fourth shot does not throw away the box being clicked. Where
            // the bar is already there its count is updated in place, because a button offering to assign two shots when four are ticked
            // would do the right thing and say the wrong one.
            if (was != tickedShots.Count >= 2)
            {
                BuildShotList();
            }
            else if (assignTicked is not null)
            {
                assignTicked.Content = AssignTickedLabel;
            }
        };

        return tick;
    }

    /// <summary>
    /// The bar above the shots list once two or more shots are ticked: one bull, chosen once, for all of them. It is one undo step, because
    /// a person who ticks eight shots and puts them on bull 3 did one thing.
    /// </summary>
    private Control AssignTheTicked(MarkingState state)
    {
        var bulls = state.Bulls.OrderBy(b => b.Index).ToList();
        var picker = new ComboBox { Width = BullPickerWidth, FontSize = Tokens.DetailSize, VerticalAlignment = VerticalAlignment.Center, SelectedIndex = 0 };
        picker.ItemsSource = new[] { NoBull }.Concat(bulls.Select(b => b.Label)).ToList();
        Avalonia.Automation.AutomationProperties.SetName(picker, "Bull for the chosen shots");

        var assign = Button(AssignTickedLabel, () =>
        {
            var ids = tickedShots.ToList();
            int? bull = picker.SelectedIndex <= 0 ? null : bulls[picker.SelectedIndex - 1].Index;
            session.AssignBulls(ids, bull);
            tickedShots.Clear();
            status.Text = $"{ids.Count} shots assigned to {(bull is { } b ? "bull " + BullLabel(b) : "no bull")}. Undo puts them all back.";
            Refresh();
        });

        var clear = Button("Clear the choice", () =>
        {
            tickedShots.Clear();
            BuildShotList();
        });

        assignTicked = assign;
        var bar = Row(picker, assign, clear);
        bar.Margin = new Thickness(0, 0, 0, Tokens.Space4);
        return bar;
    }

    /// <summary>What the bar's button says, which names the number of shots it would assign.</summary>
    private string AssignTickedLabel => $"Assign the {tickedShots.Count} chosen shots";

    /// <summary>
    /// The bull picker on a shots-list row, NOTES-FROM-PLANNING.md entry 141 section 5.3.3: the third route to "this shot belongs to that
    /// bull", beside clicking the bull on the image and typing its label.
    /// <para>
    /// <b>It exists because the other two both need the image.</b> Somebody working down the shots list, or reading the review queue, has to
    /// find the hole on the sheet before they can say anything about which bull it is on, and on a 25 bull sheet at a small window size that
    /// is a hunt. The row already names the shot; this lets the row answer for it.
    /// </para>
    /// <para>
    /// Choosing here sets the bull as chosen, exactly as clicking the bull does, so a later re-assignment leaves it alone. On a sheet with no
    /// bulls there is nothing to pick and the cell is empty.
    /// </para>
    /// </summary>
    private Control BullPicker(MarkingState state, MarkedShot shot)
    {
        if (state.Bulls.Count == 0 || shot.NotAShot)
        {
            return new Border();
        }

        // Entry 407 section 3.2: the nearest bull first, marked, then the others by distance, then no bull.
        var picker = new ComboBox { MinWidth = BullPickerWidth, FontSize = Tokens.DetailSize, VerticalAlignment = VerticalAlignment.Center };
        var options = ShotRows.Bulls(state, shot.Id);
        picker.ItemsSource = options.Select(o => o.Words).ToList();
        picker.SelectedIndex = Math.Max(0, options.ToList().FindIndex(o => o.Index == shot.Bull));
        ToolTip.SetTip(picker, $"Which bull {ShotNameLower(shot.Id)} belongs to");
        Avalonia.Automation.AutomationProperties.SetName(picker, $"Bull for {ShotNameLower(shot.Id)}");

        int was = picker.SelectedIndex;
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex == was)
            {
                return;
            }

            was = picker.SelectedIndex;
            canvas.Selected = shot.Id;
            session.AssignBull(shot.Id, options[Math.Max(0, picker.SelectedIndex)].Index);
        };

        return picker;
    }

    /// <summary>
    /// What the bull picker calls a shot that belongs to no bull. One word, because entry 73 section 6 holds every shots-list row inside the
    /// right column and the picker has to fit beside the two buttons that were already there.
    /// </summary>
    internal const string NoBull = ShotRows.NoBull;

    private const double BullPickerWidth = 120;

    /// <summary>
    /// The count line, NOTES-FROM-PLANNING.md entry 46 section 3: how many shots, and how many were detected, corrected after detection, or
    /// placed by hand, naming only the kinds present. It records where a human judgement entered the measurement: a group of nine detected
    /// shots and one of nine placed by hand deserve the same figures and a different amount of confidence, and only the application knows
    /// which it is showing.
    /// </summary>
    internal static string PlacedLine(int shots, int detected, int corrected, int byHand)
    {
        var parts = new List<string>();
        if (detected > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{detected} detected"));
        }

        if (corrected > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{corrected} corrected"));
        }

        if (byHand > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{byHand} placed by hand"));
        }

        return string.Create(CultureInfo.InvariantCulture, $"{shots} {(shots == 1 ? "shot" : "shots")}: {string.Join(", ", parts)}");
    }

    /// <summary>A shot's provenance as the shot list shows it (entry 46 section 3).</summary>
    internal static string ProvenanceWord(ShotProvenance provenance) => provenance switch
    {
        ShotProvenance.Automatic => "detected",
        ShotProvenance.Corrected => "corrected",
        _ => "by hand",
    };

    private void BuildSelection()
    {
        selection.Children.Clear();
        if (canvas.Selected is not { } id || session.State.Find(id) is not { } shot)
        {
            selection.Children.Add(new TextBlock { Text = "None. Use Select and tap a shot.", TextWrapping = TextWrapping.Wrap });
            return;
        }

        // Entry 97 section 1: the concept's selected-detection panel, label and value rows and the provenance as a chip, teal where the software
        // found it on its own.
        selection.Children.Add(Readout("Shot", ShotLabel(id)));
        // Entry 374 section 4: where the shot is from its own bull; the place on the sheet only where it has no bull.
        if (GroupAnalysis.FromItsBull(session.State, shot, units) is { } fromBull)
        {
            selection.Children.Add(Readout("From its bull", fromBull));
        }
        else if (session.State.Scale is { } scale)
        {
            var at = scale.ToTarget(shot.Image);
            selection.Children.Add(Readout("Position", units.Length(at.X) + ", " + units.Length(at.Y)));
        }

        if (shot.MeasuredDiameterInches is { } measured)
        {
            selection.Children.Add(Readout("Diameter", units.Length(measured)));
        }

        if (shot.Size is { } size)
        {
            selection.Children.Add(Readout("Size", string.Create(CultureInfo.InvariantCulture, $"{size.Holes:0.00} holes")));
        }

        if (session.State.Assignment?.For(id) is { } detail)
        {
            selection.Children.Add(Readout("Margin", units.Length(detail.MarginInches)));
        }

        var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, Tokens.Space4, 0, 0) };
        foreach (var provenance in new[] { ShotProvenance.Automatic, ShotProvenance.Corrected, ShotProvenance.Manual })
        {
            // The shot list's own words for the three provenances, so the panel and the list never name one thing two ways.
            string word = provenance switch { ShotProvenance.Automatic => "detected", ShotProvenance.Corrected => "corrected", _ => "by hand" };
            var chip = new Border { Child = new TextBlock { Text = word, FontSize = Tokens.SectionLabelSize, Classes = { provenance == shot.Provenance ? AppStyles.Good : AppStyles.Dim } }, Classes = { AppStyles.Chip } };
            if (provenance == shot.Provenance)
            {
                chip.Classes.Add(AppStyles.Good);
            }

            chips.Children.Add(chip);
        }

        selection.Children.Add(chips);

        // Entry 407 section 4.1 (concept 3A, Alan's pick): no reason is asked any more. A reason a session already carries is kept and shown here,
        // read only, and reports and exports still print it.
        if (shot.Exclusion is { } e && e != ExclusionReason.ByShooter)
        {
            selection.Children.Add(Line($"Left out as {e.InSentence()}."));
        }

        // Entry 131 section 9: every one of these says what it did and offers the way back. The session's own undo is what Undo runs, so
        // the toast can never disagree with what would happen if the person pressed Ctrl+Z instead.
        var counted = new CheckBox { Content = "Counted", IsChecked = shot.Exclusion is null };
        counted.IsCheckedChanged += (_, _) =>
        {
            bool on = counted.IsChecked == true;
            if (on == (session.State.Find(id)?.Exclusion is null))
            {
                return;
            }

            session.SetExclusion(id, on ? null : ExclusionReason.ByShooter);
            Did(on ? $"{ShotName(id)} back in the figures." : $"{ShotName(id)} left out of the figures.");
        };
        selection.Children.Add(counted);
        selection.Children.Add(Row(
            Button(shot.NotAShot ? "It is a hole" : "Delete, not a hole", () =>
            {
                bool wasShot = !shot.NotAShot;
                session.SetNotAShot(id, wasShot);
                Did(wasShot ? $"Mark {ShotLabel(id)} is not a hole; it is kept." : $"Mark {ShotLabel(id)} is a hole again.");
            }),
            Button("Unassign", () =>
            {
                session.AssignBull(id, null);
                Did($"{ShotName(id)} has no bull.");
            }),
            Button("Remove the mark", () =>
            {
                string label = ShotName(id);
                session.DeleteShot(id);
                canvas.Selected = null;
                Did($"{label} removed.");
            })));
    }

    /// <summary>
    /// Says what just happened, with Undo, entry 131 section 9. Undo runs the session's own undo, so the button and Ctrl+Z can never do
    /// different things; where the session has nothing to undo, the line is shown without the offer rather than with one that would fail.
    /// </summary>
    private void Did(string says)
    {
        toaster.Show(new Confirmation(says, session.CanUndo ? () =>
        {
            session.Undo();
            Refresh();
        }
        : null));
    }

    /// <summary>The review queue as it stands, for the headless tests.</summary>
    internal IReadOnlyList<ReviewItem> ReviewItems { get; private set; } = [];

    /// <summary>The item the editor is on, or null when nothing needs a decision.</summary>
    internal ReviewItem? CurrentReview => ReviewItems.FirstOrDefault(i => i.Key == currentReview);

    /// <summary>Every line of the review panel, for the headless tests.</summary>
    internal IEnumerable<string> ReviewText => review.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    /// <summary>The review rows drawn as being about the selected shot, for the headless tests. The card's own title is semi-bold, not bold.</summary>
    internal IReadOnlyList<string> ReviewRowsAboutTheSelectedShot =>
        [.. review.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.FontWeight == FontWeight.Bold).Select(t => t.Text ?? "")];

    /// <summary>The shots ticked in the list, for the headless tests.</summary>
    internal IReadOnlySet<int> TickedShots => tickedShots;

    /// <summary>The shots list rows drawn as selected, for the headless tests.</summary>
    internal IReadOnlyList<string> ShotRowsSelected =>
        [.. shotList.Children.OfType<Grid>()
            .SelectMany(g => g.Children.OfType<Button>().Where(b => b.Tag is int))
            .Select(b => b.Content).OfType<TextBlock>()
            .Where(t => t.FontWeight == FontWeight.Bold)
            .Select(t => t.Text ?? "")];

    /// <summary>
    /// The review panel: how many items still need a decision, the current one as a card with its choices, and the whole queue in order with
    /// each item's state. Discard edits puts back what detection found, as one step that can be undone.
    /// </summary>
    private void ShowReview(MarkingState state)
    {
        review.Children.Clear();
        ReviewItems = ReviewQueue.For(state, analyseSighters);
        int open = ReviewQueue.Open(ReviewItems);
        var current = ReviewItems.FirstOrDefault(i => i.Key == currentReview && (!i.Resolved || lookingBack)) ?? ReviewItems.FirstOrDefault(i => !i.Resolved);
        lookingBack = lookingBack && current?.Resolved == true;
        currentReview = current?.Key;

        // Entry 97 section 5's window rehearsal found this: straight after detection the first item was current and its shot was not
        // selected, so a bull typed for it went nowhere until the person clicked the shot. The item's shot is selected whenever nothing else is.
        if (canvas.Selected is null && current?.ShotId is { } shotOfItem)
        {
            canvas.Selected = shotOfItem;
        }
        int shots = CountedShots(state);
        var count = new TextBlock
        {
            Text = ReviewItems.Count == 0 ? (state.Assignment is null ? "Nothing detected to review." : "Nothing needs review.") : ReviewQueue.CountWords(ReviewItems, shots),
            FontFamily = Mono,
            VerticalAlignment = VerticalAlignment.Center,
            Classes = { open > 0 ? AppStyles.Warn : AppStyles.Secondary },
        };
        // Entry 103 section 1: Discard edits is in the header beside Accept and analyse, and asks first.
        if (detectedState is null || ReferenceEquals(state, detectedState))
        {
            discardConfirm.IsVisible = false;
        }

        discardButton.IsVisible = detectedState is not null && !ReferenceEquals(state, detectedState) && !discardConfirm.IsVisible;
        review.Children.Add(Row(count));
        if (current is not null)
        {
            // Entry 97 section 1: the card is amber because it is the thing that needs a person, and its first choice, the one Enter takes, is
            // the amber primary button, as the concept draws it. Red stays for what is wrong.
            var card = new StackPanel { Spacing = Tokens.Space8 };
            card.Children.Add(new TextBlock { Text = ReviewTitle(current.Kind), FontWeight = FontWeight.SemiBold, Classes = { AppStyles.Warn } });
            card.Children.Add(new TextBlock { Text = current.Resolved ? AnsweredWords + " " + current.Sentence : current.Sentence, TextWrapping = TextWrapping.Wrap });
            var choices = new WrapPanel();
            if (current.Resolved)
            {
                // Entry 374 section 4: an answered question can be asked again, or answered differently with one of its choices.
                choices.Children.Add(Button(AskAgain, () => ReopenReview(current)));
            }

            foreach (var choice in current.Choices)
            {
                var button = Button(choice.Label, () => Choose(current, choice));
                if (!current.Resolved && ReferenceEquals(choice, current.Choices[0]))
                {
                    button.Classes.Add(AppStyles.Primary);
                }

                choices.Children.Add(button);
            }

            card.Children.Add(choices);
            card.Children.Add(Line("Enter takes the first choice, Space moves to the next item, a bull's number then Enter reassigns the selected shot, N marks it not a shot."
                + (current.Choices.Any(c => c.Action == ReviewAction.SplitIntoTwo) ? " T takes this mark as two shots." : "")));
            review.Children.Add(new Border { Child = card, Classes = { AppStyles.ReviewCard } });
        }

        int n = 0;
        foreach (var item in ReviewItems)
        {
            n++;
            string state_ = item.Resolved ? "DONE" : item.Key == currentReview ? "NOW" : "NEXT";
            var word = new TextBlock { Text = state_, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.StatusWord, item.Resolved ? AppStyles.Good : AppStyles.Warn } };
            var row = new DockPanel();
            DockPanel.SetDock(word, Dock.Right);
            row.Children.Add(word);
            // Entry 141 section 5.3.1: one selection, shown in all three places at once. The shots list bolds its row the same way, so a
            // person clicking a hole on the image can see immediately whether anything in the queue is about that hole.
            bool aboutTheSelectedShot = item.ShotId is { } about && about == canvas.Selected;
            row.Children.Add(new TextBlock
            {
                Text = $"{n}.  {ReviewTitle(item.Kind)}{(item.ShotId is { } id ? ", " + ShotNameLower(id) : item.Bull is { } b ? ", bull " + BullLabel(b) : "")}",
                TextWrapping = TextWrapping.Wrap,
                FontWeight = aboutTheSelectedShot ? FontWeight.Bold : FontWeight.Normal,
            });
            var line = new Button
            {
                Content = row,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0),
                Opacity = item.Resolved ? 0.6 : 1,
            };
            line.Click += (_, _) => FocusReview(item);
            review.Children.Add(line);
        }
    }

    private static string ReviewTitle(ReviewKind kind) => kind switch
    {
        ReviewKind.Contested => "Contested assignment",
        ReviewKind.Oversized => "Possibly two holes",
        ReviewKind.Joined => "Hole read with what is beside it",
        ReviewKind.OneHole => "Possibly one hole",
        ReviewKind.Proposed => "Proposed hole to check",
        ReviewKind.Doubled => "Two shots on one bull",
        ReviewKind.Unassigned => "No bull",
        ReviewKind.Count => "Count differs from rounds fired",
        _ => "Refused candidate",
    };

    /// <summary>The timeline's records, for the headless tests.</summary>
    internal IReadOnlyList<StageRecord> Stages => stages;

    /// <summary>The chosen stage's detail lines, for the headless tests.</summary>
    internal IEnumerable<string> StageText => stageDetail.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    private void ClearStages()
    {
        stages.Clear();
        stageButtons.Children.Clear();
        stageDetail.Children.Clear();
        stageSummary.Text = "Stages appear here as each one lands.";
        ShowWorkAttention();
        canvas.StageRejections = [];
        canvas.Highlight = null;
        showingStage = true;
        stageSlider.Maximum = 0;
        stageSlider.Value = 0;
        showingStage = false;
    }

    /// <summary>Puts a whole analysis on the timeline at once, as a test or a reopened trace does; a live run adds each stage as it lands.</summary>
    internal void ShowTrace(IEnumerable<StageRecord> records)
    {
        ClearStages();
        foreach (var record in records)
        {
            AddStage(record);
        }
    }

    /// <summary>One stage lands: its button in the colour of its outcome, and the timeline moves to it, so a live run plays out as it happens.</summary>
    internal void AddStage(StageRecord record)
    {
        stages.Add(record);
        int index = stages.Count - 1;
        var word = new TextBlock
        {
            Text = record.Stage,
            FontFamily = Mono,
            FontSize = Tokens.SecondarySize,
            Classes = { record.Status switch { StageStatus.Ok => AppStyles.Good, StageStatus.Degraded => AppStyles.Warn, _ => AppStyles.Alert } },
        };
        var button = new Button { Content = word };
        button.Click += (_, _) => ShowStage(index);
        stageButtons.Children.Add(button);
        ShowWorkAttention();
        showingStage = true;
        stageSlider.Maximum = index;
        showingStage = false;
        ShowStage(index);
    }

    /// <summary>
    /// Scrubs to one stage: its outcome and summary on the timeline, its parameters, decisions and rejections beside it, and its rejections on
    /// the image where the registration can place them. A rejection with a position is a button that finds it.
    /// </summary>
    internal void ShowStage(int index)
    {
        if (index < 0 || index >= stages.Count)
        {
            return;
        }

        var record = stages[index];
        showingStage = true;
        stageSlider.Value = index;
        showingStage = false;
        string outcome = record.Status switch { StageStatus.Ok => "ok", StageStatus.Degraded => "degraded", _ => "FAILED" };
        stageSummary.Text = string.Create(CultureInfo.InvariantCulture, $"{index + 1} of {stages.Count}: {record.Stage}, {outcome}, {record.DurationMs} ms. {record.Summary}");
        stageDetail.Children.Clear();
        foreach (var parameter in record.Parameters)
        {
            stageDetail.Children.Add(Readout(parameter.Name, parameter.Value, Tokens.SecondarySize));
        }

        foreach (var metric in record.Metrics)
        {
            stageDetail.Children.Add(Readout(metric.Name, string.Create(CultureInfo.InvariantCulture, $"{metric.Value:0.#####} {metric.Unit}"), Tokens.SecondarySize));
        }

        foreach (var decision in record.Decisions)
        {
            stageDetail.Children.Add(Line($"Decided {decision.What}: {decision.Chosen}, because {decision.Because}{(decision.Alternatives.Count > 0 ? " (not " + string.Join(", ", decision.Alternatives) + ")" : "")}."));
        }

        foreach (string detail in record.Details)
        {
            stageDetail.Children.Add(Detail(detail));
        }

        var placed = new List<PointD>();
        foreach (var rejection in record.Rejections)
        {
            string text = $"Rejected {rejection.What}: {rejection.Why}";
            if (ImageOf(rejection) is { } at)
            {
                placed.Add(at);
                var find = new Button { Content = text + ". Find it", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
                find.Click += (_, _) => HighlightRejection(at, text);
                stageDetail.Children.Add(find);
            }
            else
            {
                stageDetail.Children.Add(Line(text + "."));
            }
        }

        if (stageDetail.Children.Count == 0)
        {
            stageDetail.Children.Add(Line("This stage recorded no parameters, decisions or rejections."));
        }

        canvas.StageRejections = placed;
        canvas.Highlight = null;
        ShowStagePicture(record);
        canvas.InvalidateVisual();
    }

    /// <summary>
    /// A stage's own picture, entry 98 section 5: the markers light up at the fiducial stage, each corner is ringed by its residual at the
    /// registration, twenty times true size so a tenth of a millimetre can be seen, and at the difference stage the photograph gives way to
    /// the residual, where the printed artwork has vanished and the holes emerge. Stages with no picture show the photograph.
    /// <para>
    /// The picture comes from the stage's own record, which carries it when it files (entry 101 section 5), so during a live run each picture
    /// appears as its stage lands rather than when the analysis finishes. A batch run's records carry none.
    /// </para>
    /// </summary>
    private void ShowStagePicture(StageRecord record)
    {
        (canvas.StageImage as IDisposable)?.Dispose();
        canvas.StageImage = null;
        canvas.StageMarkers = [];
        canvas.StageCorners = [];
        if (record.Artefact is MarkerArtefact markers)
        {
            canvas.StageMarkers = [.. markers.Markers];
        }
        else if (record.Artefact is CornerArtefact corners)
        {
            var scale = new SheetReference(corners.Mapping, "");
            canvas.StageCorners = [.. corners.Corners.Select(c => (c.Image, 20 * c.Error / 254 * HoleSize.PixelsPerInch(scale, c.Image), c.Inlier))];
        }
        else if (record.Artefact is ResidualArtefact { Residual: var residual })
        {
            // Shown as paper and ink: no difference is white, a strong one dark, so the holes emerge on a blank sheet.
            var inverted = residual.Pixels.Select(v => (byte)(255 - v)).ToArray();
            using var mat = OpenCvSharp.Mat.FromPixelData(residual.Height, residual.Width, OpenCvSharp.MatType.CV_8UC1, inverted);
            OpenCvSharp.Cv2.ImEncode(".png", mat, out byte[] png);
            using var stream = new MemoryStream(png);
            canvas.StageImage = new Avalonia.Media.Imaging.Bitmap(stream);
        }
    }

    /// <summary>The picture the timeline is showing, for the headless tests: which of the three a stage drew, if any.</summary>
    internal string StagePicture => canvas.StageImage is not null ? "residual" : canvas.StageMarkers.Count > 0 ? "markers" : canvas.StageCorners.Count > 0 ? "corners" : "none";

    /// <summary>Where a rejection sits on the image, through the sheet's own registration, or null where it has no page position or there is no registration.</summary>
    private PointD? ImageOf(Rejection rejection) =>
        rejection is { XInches: { } x, YInches: { } y } && session.State.Scale is SheetReference sheet
            ? sheet.Mapping.ToImage(new PointD(x * 254, y * 254))
            : null;

    /// <summary>Clicking a rejection finds it on the image: centred, ringed in amber, and named in the status line.</summary>
    internal void HighlightRejection(PointD image, string text)
    {
        canvas.Highlight = image;
        canvas.CentreOn(image);
        canvas.InvalidateVisual();
        status.Text = text + ".";
    }

    /// <summary>The record book's file, beside the settings file.</summary>
    private string RecordsPath => settingsStore.RecordsPath;

    /// <summary>
    /// Entry 407 section 5.3: the setup's rifle list, each rifle with its barrels, the barrel on now first, "Test rifle with its 26 in
    /// Bartlein (on now)"; a rifle with no barrel is listed alone.
    /// </summary>
    private IReadOnlyList<(Rifle Rifle, Barrel? Barrel)> RiflesWithBarrels() =>
        [.. book.Rifles.SelectMany(r => book.BarrelsOf(r.Name) is { Count: > 0 } barrels
            ? barrels.Select(b => (r, (Barrel?)b))
            : [(r, (Barrel?)null)])];

    /// <summary>The pickers, filled from the book and showing what the marking names.</summary>
    private void ShowEquipment(MarkingState state)
    {
        showingEquipment = true;
        var together = RiflesWithBarrels();
        rifleChoice.ItemsSource = new[] { "No rifle" }.Concat(together.Select(t => book.Together(t.Rifle, t.Barrel))).ToList();
        loadChoice.ItemsSource = new[] { "No load" }.Concat(book.Loads.Select(l => l.Name)).ToList();
        int at = state.Rifle is { } rifle ? together.ToList().FindIndex(t => string.Equals(t.Rifle.Name, rifle.Name, StringComparison.OrdinalIgnoreCase)
            && (state.Barrel is null || string.Equals(t.Barrel?.Name, state.Barrel, StringComparison.OrdinalIgnoreCase))) : -1;
        rifleChoice.SelectedIndex = at + 1;
        loadChoice.SelectedIndex = book.Loads.FindIndex(l => string.Equals(l.Name, state.Load, StringComparison.OrdinalIgnoreCase)) + 1;
        showingEquipment = false;
    }

    private void EquipmentChosen()
    {
        if (showingEquipment)
        {
            return;
        }

        var together = RiflesWithBarrels();
        var chosen = rifleChoice.SelectedIndex > 0 && rifleChoice.SelectedIndex <= together.Count ? together[rifleChoice.SelectedIndex - 1] : default;
        var load = loadChoice.SelectedIndex > 0 ? book.Loads[loadChoice.SelectedIndex - 1].Name : null;
        session.SetEquipment(chosen.Rifle, chosen.Barrel?.Name, load);
    }


    /// <summary>A barrel's count grows when a person says so, never on its own, so reopening a marking cannot count a sheet twice.</summary>
    private void AddSheetToBarrel()
    {
        if (session.State.Barrel is not { } barrel)
        {
            status.Text = "Choose the barrel first.";
            return;
        }

        int shots = session.State.Shots.Count(s => s.IsShot);
        book = book.Fired(barrel, shots);
        SaveBook();
        status.Text = string.Create(CultureInfo.InvariantCulture, $"Added {shots} rounds to {barrel}.");
        Refresh();
    }

    private void SaveBook()
    {
        try
        {
            if (sessions is null)
            {
                Failed("The records cannot be saved", "The session database could not be opened, so the records last until GroupLab closes.");
                return;
            }

            sessions.SaveBook(book);
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
        {
            Failed("The records could not be saved", "The records could not be saved to the database (" + ex.Message + "), so they last until GroupLab closes.");
        }
    }

    /// <summary>
    /// The offer to copy the last sheet's equipment and conditions, entry 140 section 1.3. It appears only where there is something to copy
    /// and this sheet does not already have it, and it names what it would copy, because a button that silently changes five things is the
    /// thing this entry exists to stop.
    /// </summary>
    private void ShowSameSetup(MarkingState state)
    {
        sameSetup.Children.Clear();
        bool worth = lastSetup is { Anything: true }
            && state.Rifle is null && state.Load is null && state.Calibre is null && state.ShotDistanceInches is null;
        sameSetup.IsVisible = worth;
        if (!worth)
        {
            return;
        }

        sameSetup.Children.Add(Button("Same setup as the last target", UseLastSetup));
        sameSetup.Children.Add(Line("Copies " + lastSetup!.Describe(units) + ". Nothing about where shots landed is copied."));
    }

    /// <summary>Copies the last sheet's equipment and conditions onto this one, and says what it did.</summary>
    internal void UseLastSetup()
    {
        if (lastSetup is not { Anything: true } setup)
        {
            return;
        }

        session.SetEquipment(setup.Rifle, setup.Barrel, setup.Load);
        if (setup.Calibre is not null)
        {
            session.SetCalibre(setup.Calibre);
            calibreConfirmed = true;
        }

        if (setup.DistanceInches is { } inches)
        {
            session.SetShotDistance(inches);
        }

        DiagnosticLog.Info("marking.same-setup");
        toaster.Show(new Confirmation("Copied " + setup.Describe(units) + " from the last target.", session.CanUndo ? () => session.Undo() : null));
        Refresh();
    }

    /// <summary>What the offer says, for the headless tests, or empty where it is not shown.</summary>
    internal string SameSetupSays => sameSetup.IsVisible
        ? string.Join(" ", sameSetup.Children.OfType<TextBlock>().Select(t => t.Text ?? ""))
        : "";

    /// <summary>Entry 95 section 2: the rounds fired, which the review queue checks the marks against.</summary>
    internal void SetRoundsFiredFromBox()
    {
        if (int.TryParse(roundsFired.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rounds) && rounds > 0)
        {
            session.SetExpectedShots(rounds);
            status.Text = $"Checking the marks against {rounds} rounds fired.";
        }
        else
        {
            status.Text = "Enter the number of rounds fired as a whole number.";
        }
    }

    private string BullLabel(int index) => session.State.Bulls.FirstOrDefault(b => b.Index == index)?.Label ?? index.ToString(CultureInfo.InvariantCulture);

    /// <summary>Takes the marking as it stands as what detection left, the state Discard edits returns to.</summary>
    internal void RememberDetected()
    {
        detectedState = session.State;
        Refresh();
    }

    /// <summary>Carries out a review choice and moves to the next item that still needs one.</summary>
    internal void Choose(ReviewItem item, ReviewChoice choice)
    {
        lookingBack = false;
        DiagnosticLog.Info("review.choose", ("kind", item.Kind.ToString()), ("action", choice.Action.ToString()));
        var shot = ReviewQueue.Apply(session, item, choice);
        status.Text = $"{ReviewTitle(item.Kind)}: {choice.Label}.";
        canvas.Selected = shot ?? canvas.Selected;
        NextReview();
    }

    /// <summary>Makes an item current, selects its shot and brings it to the middle of the view.</summary>
    internal void FocusReview(ReviewItem item)
    {
        currentReview = item.Key;
        lookingBack = item.Resolved;
        canvas.Selected = item.ShotId ?? canvas.Selected;
        canvas.CentreOn(item.Image);
        Refresh();
    }

    /// <summary>What an answered item's card starts with, and its button to ask it again (entry 374 section 4).</summary>
    internal const string AnsweredWords = "Answered.";

    internal const string AskAgain = "Ask again";

    /// <summary>Entry 374 section 4: the answered item asked again, as one step Undo takes back, and made the current item.</summary>
    internal void ReopenReview(ReviewItem item)
    {
        DiagnosticLog.Info("review.reopen", ("kind", item.Kind.ToString()));
        ReviewQueue.Reopen(session, item);
        lookingBack = false;
        currentReview = item.Key;
        status.Text = $"{ReviewTitle(item.Kind)}: asked again.";
        Refresh();
    }

    /// <summary>The next item that still needs a decision after the current one, wrapping round, as Space does.</summary>
    internal void NextReview()
    {
        lookingBack = false;
        var items = ReviewQueue.For(session.State, analyseSighters);
        var open = items.Where(i => !i.Resolved).ToList();
        if (open.Count == 0)
        {
            currentReview = null;
            Refresh();
            status.Text = items.Count == 0 ? status.Text : "Every review item is decided.";
            return;
        }

        int at = items.ToList().FindIndex(i => i.Key == currentReview);
        var next = items.Skip(at + 1).FirstOrDefault(i => !i.Resolved && i.Key != currentReview) ?? open[0];
        FocusReview(next);
    }

    /// <summary>
    /// The editor's keys, DESIGN.md section 13's keyboard-driven verification: Space for the next item, Enter for the current item's first
    /// choice, a bull's label typed and then Enter to reassign the selected shot, N for not a shot, Escape to clear what was typed. They are
    /// taken before a focused button sees them, so Space never presses the last button clicked.
    /// </summary>
    /// <summary>Whether the control with the focus got it from Tab or the arrow keys rather than the pointer (entry 342 item 3).</summary>
    private bool focusFromKeyboard;

    internal void OnReviewKey(object? sender, KeyEventArgs e)
    {
        // Entry 356 section 3: while a dialog is open its keys are its own, Enter its first choice and Escape to dismiss it.
        if (ProblemKey(e) || WhichTargetKey(e))
        {
            return;
        }

        // Any modifier but Shift means a shortcut, never a typed label: Control, Alt, and the Mac's Command key (entry 166).
        // Entry 154: a glossary word that has the focus takes its own Enter and Space, which open its explanation.
        if (e.Source is TextBox || (e.Source is TextBlock focused && focused.Classes.Contains(TermHelp.Class))
            || (e.KeyModifiers & ~KeyModifiers.Shift) != KeyModifiers.None)
        {
            return;
        }

        // Entry 342 item 3: a control reached with Tab takes its own Space and Enter, as a keyboard user expects. One the mouse clicked
        // last does not, which is what the rule above was for: Space never presses the last button clicked.
        if (focusFromKeyboard && e.Key is Key.Space or Key.Enter && bullTyped.Length == 0 && e.Source is Avalonia.Controls.Primitives.ToggleButton or Avalonia.Controls.Button or ComboBox or ListBox)
        {
            return;
        }

        char? typed = e.Key switch
        {
            >= Key.D0 and <= Key.D9 => (char)('0' + (e.Key - Key.D0)),
            >= Key.NumPad0 and <= Key.NumPad9 => (char)('0' + (e.Key - Key.NumPad0)),
            Key.S => 'S',
            _ => null,
        };
        if (typed is { } c)
        {
            bullTyped += c;
            status.Text = canvas.Selected is { } selected
                ? $"Bull {bullTyped}: Enter puts {ShotNameLower(selected)} on it, Escape clears."
                : $"Bull {bullTyped}: select a shot, then Enter puts it on that bull.";
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.Back when bullTyped.Length > 0:
                bullTyped = bullTyped[..^1];
                break;
            case Key.Escape when canvas.PickingBull is not null && bullTyped.Length == 0:
                canvas.Pick(null);
                break;
            case Key.Escape when bullTyped.Length > 0:
                bullTyped = "";
                status.Text = "Cleared.";
                break;
            case Key.Enter when bullTyped.Length > 0:
                AssignTyped();
                break;
            case Key.Enter when CurrentReview is { Choices.Count: > 0 } item:
                Choose(item, item.Choices[0]);
                break;
            case Key.Space:
                NextReview();
                break;
            // Entry 94 section 4: the one item that used to need the mouse. T takes an oversized mark as the two shots the detector says it is.
            case Key.T when CurrentReview is { } two && two.Choices.FirstOrDefault(c => c.Action == ReviewAction.SplitIntoTwo) is { } split:
                Choose(two, split);
                break;
            case Key.N when canvas.Selected is { } id:
                session.SetNotAShot(id, true);
                status.Text = $"{ShotName(id)} marked not a shot.";
                NextReview();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void AssignTyped()
    {
        string label = bullTyped;
        bullTyped = "";
        if (canvas.Selected is not { } id)
        {
            status.Text = "Select a shot first, then type its bull and press Enter.";
            return;
        }

        if (session.State.Bulls.FirstOrDefault(b => string.Equals(b.Label, label, StringComparison.OrdinalIgnoreCase)) is not { } bull)
        {
            status.Text = $"There is no bull {label} on this sheet.";
            return;
        }

        string was = ShotName(id);
        session.AssignBull(id, bull.Index);
        DiagnosticLog.Info("review.typed", ("bull", bull.Label));
        status.Text = $"{was} is now on bull {bull.Label}.";
        NextReview();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Source is TextBox)
        {
            return;
        }

        // Entry 166 section 2: the platform's command key, Command on a Mac, where it arrives as Meta, and Control elsewhere.
        bool control = CommandKey.Held(e.KeyModifiers);
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            ShowShortcuts(true);
            return;
        }

        if (CommandKey.IsRedo(e))
        {
            session.Redo();
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.Z when CommandKey.IsUndo(e):
                session.Undo();
                break;
            case Key.N when control:
                NewTarget();
                break;
            // Entry 163 section 2: C for pan, beside V for select, because those are the two a person alternates between. P still works,
            // so nobody who learned it is broken. S is not available: it types a sighter bull when a shot is reassigned by keyboard.
            case Key.C when !control:
            case Key.P:
                SetTool(MarkingTool.Pan);
                break;
            case Key.L:
                SetTool(MarkingTool.Length);
                break;
            case Key.R:
                SetTool(MarkingTool.Rectangle);
                break;
            case Key.A:
                SetTool(MarkingTool.Aim);
                break;
            case Key.I:
                SetTool(MarkingTool.Impact);
                break;
            case Key.V when control:
                // Entry 137 section 2. The guarded case comes before the plain one, so a bare V is still the select tool.
                _ = PasteImage();
                break;
            case Key.V:
                SetTool(MarkingTool.Select);
                break;
            case Key.B:
                SetTool(MarkingTool.Bulls);
                break;
            case Key.O:
                SetTool(MarkingTool.Lasso);
                break;
            case Key.OemOpenBrackets:
                session.Rotate(-1);
                break;
            case Key.OemCloseBrackets:
                session.Rotate(1);
                break;
            case Key.Delete when canvas.Tool == MarkingTool.Bulls && canvas.ChosenBull is { } bull:
                // Entry 228 section 1.1: the chosen bull placed by hand goes, and its shots go to the nearest bull left.
                session.DeleteBull(bull);
                canvas.ChosenBull = null;
                break;
            case Key.Delete when canvas.Selected is { } id:
                session.DeleteShot(id);
                canvas.Selected = null;
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private static Button Button(string label, Action action)
    {
        var button = new Button { Content = label, Margin = new Thickness(2) };
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>Entry 468 section 2.6: a button whose words wrap in a narrow column rather than run past it at the larger text sizes.</summary>
    private static Button WrappedButton(string label, Action action)
    {
        var button = new Button { Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(2) };
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, _) => action();
        return button;
    }

    private static Button Button(string label, Func<Task> action)
    {
        var button = new Button { Content = label, Margin = new Thickness(2) };
        button.Click += async (_, _) => await action();
        return button;
    }

    private static void AddCell(Grid grid, Control child, int column)
    {
        Grid.SetColumn(child, column);
        child.Margin = new Thickness(column == 0 ? 0 : 6, 0, 0, 0);
        grid.Children.Add(child);
    }

    /// <summary>A row of controls that wraps onto a second line rather than running past its column (entry 105 section 1).</summary>
    private static WrapPanel Row(params Control[] children)
    {
        var row = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = Tokens.Space8, LineSpacing = 4 };
        foreach (var child in children)
        {
            row.Children.Add(child);
        }

        return row;
    }

    /// <summary>A section heading with a hairline above it, entry 105 section 2, where a column's hierarchy rests on its headings.</summary>
    private static Border Ruled(string text) => new()
    {
        Child = Heading(text),
        BorderThickness = new Thickness(0, 1, 0, 0),
        Padding = new Thickness(0, Tokens.Space4, 0, 0),
        Classes = { AppStyles.Ruled },
    };

    /// <summary>A section heading, entry 109 section 1 principle 2: the heading style, in sentence case, where entry 42 set dim capitals.</summary>
    private static TextBlock Heading(string text) => new() { Text = text, Margin = new Thickness(0, Tokens.Space8, 0, 0), Classes = { AppStyles.Section } };

    /// <summary>What a person follows and how often, entry 119 sections 4.2 and 4.5. Kept in memory until the settings file carries it.</summary>
    private UpdatePreferences updates = UpdatePreferences.Default(ThisBuild.Train == UpdateTrain.Development ? UpdateTrain.Nightly : ThisBuild.Train);

    /// <summary>The train a build with no train of its own follows: nightly, which is the only one with builds on it.</summary>
    private static UpdateTrain OwnTrain => ThisBuild.Train == UpdateTrain.Development ? UpdateTrain.Nightly : ThisBuild.Train;

    private readonly TextBlock updateState = new() { TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } };

    /// <summary>
    /// The one line above the train choice, which says what this build is on and what the other trains are.
    /// <para>
    /// NOTES-FROM-PLANNING.md entry 147 section 1.5: a build that cannot replace itself must say so, rather than offering an update it
    /// cannot apply. Only the Windows installer knows where GroupLab was put; a zip, a tarball and a macOS bundle were unpacked wherever
    /// their owner chose, and GroupLab does not write over a folder it did not make. So on those it checks, says a newer build exists, and
    /// leaves the downloading to the person.
    /// </para>
    /// </summary>
    private static string UpdateTrainHelp() =>
        ThisBuild.IsDevelopment
            ? "This is a development build, so it does not update itself. A build from the nightly train does."
            : UpdateAssets.CanInstallItself
                ? "Release and Beta are " + UpdateTrains.NotAvailableYet.ToLowerInvariant() + ". Nightly is every change that passes the tests, and may be broken."
                : ManualUpdatesHere + " Release and Beta are " + UpdateTrains.NotAvailableYet.ToLowerInvariant() + ". Nightly is every change that passes the tests, and may be broken.";

    /// <summary>
    /// Said on every platform but Windows, entry 147 section 1.5. It is one sentence and it is first, because somebody reading this wants
    /// to know whether the choice below them will do anything.
    /// </summary>
    internal const string ManualUpdatesHere =
        "Updates are manual on this platform: GroupLab tells you when a newer build exists and you download it yourself. Only the Windows installer replaces itself.";

    private static string TrainLabel(UpdateTrain train) => train.IsAvailable() ? train.Words() : train.Words() + " (" + UpdateTrains.NotAvailableYet.ToLowerInvariant() + ")";

    /// <summary>What the settings page is showing about updates, for the headless tests.</summary>
    internal string UpdateStateText => updateState.Text ?? "";

    /// <summary>Whether the line about the last check is showing at all, for the headless tests (entry 125 section 3).</summary>
    internal bool ShowingUpdateState => updateState.IsVisible;

    /// <summary>What a person has chosen about updates, for the headless tests.</summary>
    internal UpdatePreferences UpdatePreferencesNow => updates;

    /// <summary>Opens a page in whatever the system uses for one. Nothing in GroupLab handles a payment or shows a page of its own.</summary>
    private void OpenInTheBrowser(string address)
    {
        try
        {
            // Entry 122: one way out of the process, which a test replaces with a recorder. This used to start the browser itself, and the
            // control walk of entry 117 opened tabs on Alan's machine every time it ran.
            TheOutsideWorld.Current.OpenAddress(address);
            DiagnosticLog.Info("outside.open", ("what", "address"));
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Failed("The page could not be opened", "That page could not be opened here: " + address);
        }
    }

    private static TextBlock Line(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } };

    /// <summary>
    /// What this build is, in one line a tester can select and paste: the version, the commit it was made from, and the configuration.
    /// NOTES-FROM-PLANNING.md entry 119 section 4. A build made outside a repository has no commit, and says so rather than inventing one.
    /// </summary>
    internal static string BuildLine() => ThisBuild.Line;

    /// <summary>The text of the statistics panel, for the headless tests.</summary>
    internal IEnumerable<string> StatisticsText => statistics.GetLogicalDescendants().Concat(advancedFigures.GetLogicalDescendants()).Concat(flags.GetLogicalDescendants()).OfType<TextBlock>().Select(t => t.Text ?? "").Concat(KeptFigures.SelectMany(k => (k.Tip ?? "").Split('\n')));

    /// <summary>The zero correction section's lines, for the headless tests (NOTES-FROM-PLANNING.md entries 91 and 92).</summary>
    internal IEnumerable<string> ZeroText => zeroPanel.GetLogicalDescendants().Concat(carryPanel.GetLogicalDescendants()).OfType<TextBlock>().Select(t => t.Text ?? "");

    /// <summary>The zero block alone, without its carry in Advanced, for the headless tests of entry 169.</summary>
    internal IEnumerable<string> ZeroBlockText => zeroPanel.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    /// <summary>The breadcrumb header's line, for the headless tests (entry 93 section 2).</summary>
    internal string BreadcrumbText => breadcrumb.Text ?? "";

    /// <summary>
    /// One figure in the monospace with tabular figures DESIGN.md section 19 asks for, and beneath it, smaller, its interval labelled
    /// with the coverage it actually has (NOTES-FROM-PLANNING.md entry 24 section 1), then the figure without exclusions when there
    /// are any. Every line wraps, so the largest type cannot clip at the panel's edge (entry 24 section 2). Extreme spread is drawn
    /// smaller and dimmer: present, and visibly subordinate.
    /// </summary>
    private Control Figure(string name, ReportedEstimate all, GroupFigures? reduced, Func<GroupFigures, ReportedEstimate?> pick, double size, FontWeight weight, bool subordinate = false, bool interval = true, bool headline = false)
    {
        // Entry 105 section 2: the value alone beside its label, and the angular conversion on the line beneath with the interval. At the lead
        // size 372 pixels do not hold a number and two units, and the unit wrapped onto a line of its own below the label.
        var column = new StackPanel { Spacing = 0 };
        column.Children.Add(Readout(name, units.Length(all.Value), size, weight, subordinate, headline: headline));
        foreach (string line in FigureDetails(all, reduced, pick, interval))
        {
            column.Children.Add(Detail(line));
        }

        return column;
    }

    /// <summary>
    /// The lines beneath a figure: its angular value and its interval, then the figure without exclusions when there are any. The report
    /// prints these same lines (NOTES-FROM-PLANNING.md entry 112 section 2), so paper can never say more than the screen.
    /// </summary>
    private List<string> FigureDetails(ReportedEstimate all, GroupFigures? reduced, Func<GroupFigures, ReportedEstimate?> pick, bool interval)
    {
        double? distance = session.State.ShotDistanceInches;
        string Interval(ReportedEstimate e) => e is { Lower: { } lower, Upper: { } upper, Coverage: { } coverage }
            ? string.Create(CultureInfo.InvariantCulture, $"{100 * coverage:0.0}% interval {units.Number(lower)} to {units.Length(upper)}")
            : $"no interval: {e.IntervalUnavailable}";

        var lines = new List<string>();
        string? angle = Aim.AngleText(all.Value, distance);
        if (interval || angle is not null)
        {
            lines.Add(string.Join("  \u00b7  ", new[] { angle, interval ? Interval(all) : null }.Where(t => t is not null)));
        }

        if (reduced is not null)
        {
            lines.Add(pick(reduced) is { } r
                ? $"with every shot: {units.Length(r.Value)}, {Interval(r)}"
                : "with every shot: " + reduced.DispersionWithheld);
        }

        return lines;
    }

    /// <summary>The lines beneath CEP 90: CEP 50 and 95, and all three without exclusions when there are any (STATISTICS.md section 10).</summary>
    private List<string> CepDetails(GroupFigures all, GroupFigures? reduced)
    {
        var lines = new List<string> { $"CEP 50 {units.Length(all.Cep50!.Value)}  \u00b7  CEP 95 {units.Length(all.Cep95!.Value)}" };
        if (reduced is not null)
        {
            lines.Add(reduced is { Cep90: { } r90, Cep50: { } r50, Cep95: { } r95 }
                ? $"with every shot: CEP 90 {units.Length(r90.Value)}, CEP 50 {units.Length(r50.Value)}, CEP 95 {units.Length(r95.Value)}"
                : "with every shot: " + (reduced.DispersionWithheld ?? "no CEP"));
        }

        return lines;
    }

    private const string CepWhy = "from sigma under the circular normal model";

    /// <summary>
    /// Entry 228 section 1.3: on a target with bulls placed by hand, each bull as its own group beside the pooled one above: its shots, where
    /// their center is from its aim point, and their extreme spread, each measured from that bull with its own scale.
    /// </summary>
    /// <para>
    /// Entry 376 section A4: on every sheet of bulls, not only one placed by hand, and each row is a button that lights its bull, its holes
    /// and the lines between them on the picture, so Bull by bull is the way to check which bull each shot was given to.
    /// </para>
    /// <para>
    /// GitHub issue 3 (Alan's yes, 2026-12-23): its sizes are in what the group's figures lead with, the scope's angle where the shot
    /// distance is known, with the size on the paper in the row's tooltip; it used to stay in inches.
    /// </para>
    private void AddBullByBull(MarkingState state)
    {
        bool byHand = MarkingCanvas.PlacedByHand(state);
        if (state.Bulls.Count < 2)
        {
            return;
        }

        advancedFigures.Children.Add(Ruled("Bull by bull"));
        advancedFigures.Children.Add(new TextBlock { Text = "Click a bull to light it, its holes and the lines between them on the picture.", TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } });
        foreach (var bull in state.Bulls.Where(b => byHand || b.Scoring))
        {
            var shots = state.Shots.Where(s => s.IsShot && s.Exclusion is null && s.Bull == bull.Index).ToList();
            var offsets = GroupAnalysis.CompositeOffsets(state, shots);
            string line;
            string? other = null;
            if (offsets.Count == 0)
            {
                line = $"Bull {bull.Label}: no shots";
            }
            else
            {
                double? distance = state.ShotDistanceInches;
                double cx = offsets.Average(o => o.X), cy = offsets.Average(o => o.Y);
                double spread = offsets.SelectMany(a => offsets.Select(b => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y))))).Max();
                string Said(Func<double, string?> size) => $"center {size(Math.Abs(cx))} {(cx >= 0 ? "right" : "left")} and {size(Math.Abs(cy))} {(cy > 0 ? "low" : "high")}"
                    + (offsets.Count > 1 ? $", extreme spread {size(spread)}" : "");
                line = $"Bull {bull.Label}: {offsets.Count} shot{(offsets.Count == 1 ? "" : "s")}, " + Said(inches => Sized(inches, distance).Value);
                if (Sized(spread, distance).Beneath is not null)
                {
                    other = sizeOnPaperFirst ? "As an angle: " + Said(inches => Aim.AngleText(inches, distance)) : "On the paper: " + Said(units.Length);
                }
            }

            var row = new Button
            {
                Content = new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Tokens.Clear,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0, 2),
            };
            if (byHand)
            {
                row.Foreground = MarkingCanvas.BullColours[state.Bulls.IndexOf(bull) % MarkingCanvas.BullColours.Length];
            }

            int lit = bull.Index;
            row.Click += (_, _) => LightBull(lit);
            Avalonia.Automation.AutomationProperties.SetName(row, line + ". Light it on the picture.");
            if (other is not null)
            {
                ToolTip.SetTip(row, other);
            }

            advancedFigures.Children.Add(row);
        }
    }

    /// <summary>Entry 376 section A4: lights a bull, its holes and their lines on the picture, as a click on any of them does.</summary>
    internal void LightBull(int bull)
    {
        canvas.Selected = null;
        canvas.LitBull = bull;
        canvas.InvalidateVisual();
        status.Text = state(bull);

        string state(int index) => session.State.Bulls.FirstOrDefault(b => b.Index == index) is { } aim
            ? $"Bull {aim.Label} lit with its holes and the lines to them."
            : "";
    }

    /// <summary>A CEP's details: its 95 percent range, how it is reckoned, and the tail note where the shots cannot reach it (entry 227).</summary>
    private List<string> CepRange(double? lower, double? upper, int shots, double percent)
    {
        var lines = new List<string>();
        if (lower is { } lo && upper is { } hi && double.IsFinite(lo) && double.IsFinite(hi))
        {
            lines.Add($"95 percent range {units.Length(lo)} to {units.Length(hi)}");
        }

        lines.Add(CepWhy);
        if (GroupAnalysis.CepTailNote(shots, percent) is { } note)
        {
            lines.Add(note);
        }

        return lines;
    }

    /// <summary>
    /// Entry 227 section 3.2: the Advanced box's percent, from 1 to 99.9, drawn and listed like the others and remembered; an empty box takes
    /// the circle away, and anything else says what it wants.
    /// </summary>
    internal void SetCepPercent(string? text)
    {
        if (cepPercentBox.Text != text)
        {
            cepPercentBox.Text = text;
            return;
        }

        double? percent = null;
        if (!string.IsNullOrWhiteSpace(text))
        {
            if (!double.TryParse(text.Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.CurrentCulture, out double p) || p < PlotMarks.LeastPercent || p > PlotMarks.MostPercent)
            {
                cepPercentSaid.Text = "Type a percent from 1 to 99.9.";
                return;
            }

            percent = Math.Round(p, 1);
        }

        cepPercentSaid.Text = percent is null ? "" : "It appears on the plot and in the figures above.";

        // The box says what it says when it is first shown too; only a new percent redraws, or the refresh would clear a failure's words.
        if (percent == plot.Shown.CustomPercent)
        {
            return;
        }

        plot.Shown = plot.Shown with { CustomPercent = percent };
        settingsStore.SavePlotMarks(plot.Shown);
        Refresh();
    }

    private string? SizeValue(GroupFigures f) => f is { Width: { } width, Height: { } height } ? $"{units.Number(width)} \u00d7 {units.Length(height)}" : null;

    /// <summary>The lines beneath width by height: the two standard deviations, and the same without exclusions when there are any.</summary>
    private List<string> SizeDetails(GroupFigures all, GroupFigures? reduced)
    {
        string Sd(GroupFigures f) => f is { SdX: { } sdX, SdY: { } sdY } ? $"sd across {units.Length(sdX)}  \u00b7  sd up and down {units.Length(sdY)}" : "";
        var lines = new List<string> { Sd(all) };
        if (reduced is not null)
        {
            lines.Add(SizeValue(reduced) is { } size
                ? $"with every shot: {size}, {Sd(reduced).Replace("  \u00b7  ", ", ", StringComparison.Ordinal)}"
                : "with every shot: " + (reduced.DispersionWithheld ?? "no width or height"));
        }

        return lines;
    }

    /// <summary>The More figures disclosure's lines, which the report prints with the reasoning on its second page.</summary>
    private List<string> MoreFigureLines(MarkingState state, GroupFigures all)
    {
        var lines = new List<string>
        {
            all.ExtremeSpread is { Lower: { } esLower, Upper: { } esUpper, Coverage: { } esCoverage }
                ? string.Create(CultureInfo.InvariantCulture, $"Extreme spread is center to center, and its {100 * esCoverage:0.0} percent interval runs {units.Number(esLower)} to {units.Length(esUpper)}.")
                : $"Extreme spread has no interval: {all.ExtremeSpread!.IntervalUnavailable}.",
            all.ExtremeSpreadEdgeToEdge is { } edgeToEdge
                ? $"Edge to edge, across the outsides of the holes: {units.Length(edgeToEdge)}{(Aim.AngleText(edgeToEdge, state.ShotDistanceInches) is { } angle ? ", " + angle : "")}, which is center to center plus one {units.Length(state.Calibre!.DiameterInches)} bullet."
                : $"Edge to edge: {all.ExtremeSpreadEdgeToEdgeUnavailable}.",
        };
        if (state.ShotDistanceInches is null)
        {
            lines.Add("Angular figures need the shot distance.");
        }

        if (all.Shots < GroupAnalysis.SmallGroupShots && all.TrueSizeRange is { } range)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"From {all.Shots} shots the true group size could be anywhere from {range.Lower:0.00} to {range.Upper:0.00} times what they measure (STATISTICS.md section 9.1)."));
        }

        return lines;
    }

    /// <summary>
    /// One readout, NOTES-FROM-PLANNING.md entry 92 section 3 and entry 93 section 2: the label on the left and the value on the right, as
    /// the concept's selected-detection panel has it. Three headline figures with two lines of interval each was nine lines of prose before
    /// a reader reached anything else.
    /// </summary>
    private static Control Readout(string label, string value, double size = Tokens.BodySize, FontWeight weight = FontWeight.Normal, bool subordinate = false, bool labelAtTop = false, bool headline = false, bool tappable = true)
    {
        // Entry 111 section 3: where a value can wrap, its label sits at the top of the row, beside the value's first line, not under its last.
        var name = new TextBlock { Text = label, VerticalAlignment = labelAtTop ? VerticalAlignment.Top : VerticalAlignment.Bottom, Margin = new Thickness(0, 0, Tokens.Space8, 0), Classes = { AppStyles.Label } };
        var figure = new TextBlock
        {
            Text = value,
            FontFamily = Mono,
            FontSize = size,
            FontWeight = weight,
            LetterSpacing = subordinate ? 0 : Tokens.FigureSpacing,
            HorizontalAlignment = HorizontalAlignment.Right,
            TextAlignment = TextAlignment.Right,
            TextWrapping = TextWrapping.Wrap,
        };
        if (subordinate)
        {
            figure.Classes.Add(AppStyles.Dim);
        }

        // Entry 131 sections 1.2 and 5: the one figure a block exists to answer is in the logo's amber, and everything else is neutral, so a
        // person's eye lands on the answer rather than on whichever number happens to be longest.
        if (headline)
        {
            figure.Classes.Add(AppStyles.HeadlineFigure);
        }

        // Entry 273: a value with a unit switches when tapped; its label still explains it. Entry 280: just this one, remembered for it.
        if (tappable)
        {
            UnitTap.Attach(figure, label);
        }

        var row = new DockPanel();
        DockPanel.SetDock(name, Dock.Left);
        row.Children.Add(name);
        // Entry 376 item B5: the value fills the row beside its name, right aligned, on a clear background, so a click anywhere in the value's
        // part of the row switches its units as a click on the number does; the name keeps its own click, which explains it.
        figure.HorizontalAlignment = HorizontalAlignment.Stretch;
        figure.Background = Tokens.Clear;
        row.Children.Add(figure);
        return row;
    }

    /// <summary>One key drawn as a key: a bordered box with the letter in mono, as the concept shows its hints.</summary>
    private static Control Keycap(string key) => new Border
    {
        Child = new TextBlock { Text = key, Classes = { AppStyles.KeycapText } },
        VerticalAlignment = VerticalAlignment.Center,
        Classes = { AppStyles.Keycap },
    };

    /// <summary>
    /// The left rail, NOTES-FROM-PLANNING.md entry 93 sections 2 and 4, and entry 109 section 2. The concept's rail implies five destinations.
    /// The marking screen is the first; the print screen is built, so the Print slot opens it; the target library, session records and reports
    /// say which phase builds them rather than opening an empty screen. The gear at the foot, the usual place, opens the settings.
    /// </summary>
    private Control Rail()
    {
        var top = new StackPanel();
        // Entry 105 section 4: the mark in the rail's top slot, where a plain symbol stood in.
        railHere = new Button { Content = new BrandMark { Height = 20, Width = 20 }, Classes = { AppStyles.RailButton } };
        railHere.Click += (_, _) =>
        {
            if (destination != Destination.Analyse)
            {
                Go(Destination.Analyse);
            }
            else
            {
                status.Text = "You are on the analysis screen.";
            }
        };
        ToolTip.SetTip(railHere, "Analyze");
        // Entry 439: each rail button is named for a screen reader as its tip names it; the guided demo finds them by the same names.
        Avalonia.Automation.AutomationProperties.SetName(railHere, "Analyze");
        top.Children.Add(railHere);
        foreach (var (icon, tip, action) in new (string, string, Action)[]
        {
            // Entry 155: the library and the print screen are one screen, Targets, so one slot.
            (Icons.Library, "Targets", () => Go(destination == Destination.Library ? Destination.Analyse : Destination.Library)),
            (Icons.Records, "Session records", () => Go(destination == Destination.Sessions ? Destination.Analyse : Destination.Sessions)),
            // Entry 112 section 4: the dope table and the solver's fields on the records have no place in the concept's rail, so a slot of their own.
            (Icons.Ballistics, "Ballistics", () => Go(destination == Destination.Ballistics ? Destination.Analyse : Destination.Ballistics)),
            // Entry 113 section 2: the chart slot is the concept's Compare loads. A report is written from its analysis, by its Report button.
            (Icons.Reports, "Compare loads", () => Go(destination == Destination.Compare ? Destination.Analyse : Destination.Compare)),
            // Entry 131 section 7: rifles, barrels and loads have a screen of their own now, instead of a cramped box on the marking screen
            // with one field that meant two different things.
            (Icons.Equipment, "Equipment", () => Go(destination == Destination.Equipment ? Destination.Analyse : Destination.Equipment)),
        })
        {
            var button = new Button { Content = Icons.Draw(icon), Classes = { AppStyles.RailButton } };
            button.Click += (_, _) => action();
            ToolTip.SetTip(button, tip);
            Avalonia.Automation.AutomationProperties.SetName(button, tip);
            top.Children.Add(button);
            if (icon == Icons.Records)
            {
                railSessions = button;
            }
            else if (icon == Icons.Library)
            {
                railLibrary = button;
            }
            else if (icon == Icons.Ballistics)
            {
                railBallistics = button;
            }
            else if (icon == Icons.Reports)
            {
                railCompare = button;
            }
            else if (icon == Icons.Equipment)
            {
                railEquipment = button;
            }
        }

        railSettings = new Button { Content = Icons.Draw(Icons.Settings), Classes = { AppStyles.RailButton } };
        railSettings.Click += (_, _) => ShowSettings(!showingSettings);
        ToolTip.SetTip(railSettings, "Settings");
        Avalonia.Automation.AutomationProperties.SetName(railSettings, "Settings");
        var rail = new DockPanel { Width = 52, Margin = new Thickness(0, 0, 0, Tokens.Space8), LastChildFill = false };
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(railSettings, Dock.Bottom);
        rail.Children.Add(top);
        rail.Children.Add(railSettings);
        return new Border { Child = rail, Classes = { AppStyles.Rail } };
    }

    /// <summary>Shows or leaves the settings screen, entry 109 section 2.</summary>
    internal void ShowSettings(bool on = true) => Go(on ? Destination.Settings : Destination.Analyse);

    /// <summary>Shows or leaves the Session records screen, entry 112 section 1.</summary>
    internal void ShowSessions(bool on = true) => Go(on ? Destination.Sessions : Destination.Analyse);

    /// <summary>Goes to one of the rail's destinations.</summary>
    internal void Go(Destination to)
    {
        destination = to;
        DiagnosticLog.Info("destination.show", ("destination", to.ToString()));
        if (to == Destination.Sessions)
        {
            FillSessions();
        }
        else if (to == Destination.Library)
        {
            FillLibrary();
        }
        else if (to == Destination.Ballistics)
        {
            FillBallistics();
        }
        else if (to == Destination.Compare)
        {
            FillCompare();
        }
        else if (to == Destination.Settings)
        {
            // Entry 241 section 1.2: the benchmark history as it is now, whichever screen the last run was started from.
            FillSurveyHistory();
        }

        // Entry 125 section 2: every screen says its own words. The settings page was showing "Drag to move the image", which belongs to the
        // marking screen and names a tool this screen does not have. Entry 120 section 10.3 fixed this for the library alone; a screen added
        // later would have inherited the same fault, so it is now done for all of them in the one place a screen is arrived at.
        status.Text = StatusFor(to);
        Refresh();
    }

    /// <summary>
    /// What the status line says on each screen. The marking screen is the exception and says nothing here, because its line belongs to the
    /// tool in hand and <see cref="SetTool"/> has already set it.
    /// </summary>
    internal string StatusFor(Destination to) => to switch
    {
        Destination.Library => LibraryStatus,
        Destination.Sessions => "Every analysis you have accepted, newest first. Open one to see it again, or compare two of them.",
        Destination.Ballistics => "Work out a trajectory from a load and a zero. Nothing here changes a marking or an analysis.",
        Destination.Compare => "Two sessions side by side, with the difference between them and what it is worth saying about.",
        Destination.Settings => "Choose a category on the left, or find a setting by name.",
        Destination.Equipment => "Your rifles, barrels and loads. Nothing here changes a marking; a sheet names which of these it was shot with.",

        // The marking screen's line belongs to the tool in hand, so coming back to it says what that tool says, not what the screen being
        // left said. A test goes to the settings page and back and holds this.
        _ => ToolStatus(canvas.Tool),
    };

    /// <summary>Which screen is showing, for the headless tests.</summary>
    internal Destination Where => destination;

    /// <summary>Goes to a screen, for the headless tests, by the same path the rail uses.</summary>
    internal void GoTo(Destination to) => Go(to);

    /// <summary>Whether the Session records screen is showing, for the headless tests.</summary>
    internal bool ShowingSessions => destination == Destination.Sessions;

    /// <summary>Whether the settings screen is showing, for the headless tests.</summary>
    internal bool ShowingSettings => showingSettings;

    /// <summary>
    /// The settings screen, entry 109 section 2: the units every figure is shown in, the theme, the log's detail and where it is, reporting a
    /// problem, and the crash records not yet dealt with. Each is remembered as it was before it moved here.
    /// </summary>
    /// <summary>
    /// The header's menu, entry 109 section 2: the document's actions, opening an image or a saved marking and exporting, and reporting a
    /// problem, behind one button beside the primary action, since none of them is the task's next step.
    /// </summary>
    private Button Overflow()
    {
        var menu = new MenuFlyout();
        foreach (var (label, action) in new (string, Func<Task>)[]
        {
            ($"New target ({CommandKey.Label("N")})", () =>
            {
                NewTarget();
                return Task.CompletedTask;
            }),
            ("Open image\u2026", OpenImageDialog),
            // Entry 137 section 5: Paste is offered here as well as on Ctrl+V, because a way in that only exists as a key is a way in that
            // only people who already knew about it can use.
            ($"Paste an image ({CommandKey.Label("V")})", PasteImage),
            ("Open marking\u2026", OpenMarkingDialog),
            ("Export\u2026", ExportDialog),
            // Entry 219 item A5: a session as one file, to and from the phone by hand.
            ("Share a session file\u2026", ShareSessionDialog),
            ("Open a session file\u2026", OpenSessionFileDialog),
            ("Import shots from a CSV\u2026", ImportCsvDialog),
            // Entry 407 section 4.2: where every session is kept, moved here from the bottom bar's Show in folder.
            (OpenSessionFolder, () =>
            {
                if (settingsStore.DatabasePath is { } path)
                {
                    CrashReporter.Reveal(path);
                }

                return Task.CompletedTask;
            }),
            ("Report a problem\u2026", () =>
            {
                OpenReport(null);
                return Task.CompletedTask;
            }),
            // Entry 439 section 1.2: the guided demo, from the start, wherever the person is.
            (DemoWords.SettingsRow, () => StartDemo()),
        })
        {
            var item = new MenuItem { Header = label };
            item.Click += async (_, _) => await action();
            menu.Items.Add(item);
        }

        // Entry 357 section 1: under "Send everything I open", a picture opened by mistake can be kept back until it is left.
        var notThis = new MenuItem { Header = SharingWords.DoNotSendThis, IsVisible = false };
        notThis.Click += (_, _) => DoNotSendThisPicture();
        menu.Items.Add(notThis);
        menu.Opening += (_, _) =>
        {
            notThis.IsVisible = SendingEverything && session.State.ImagePath is not null;
            notThis.Header = NotSendingThisPicture ? SharingWords.NotSendingThis : SharingWords.DoNotSendThis;
            notThis.IsEnabled = !NotSendingThisPicture;
        };

        var button = new Button { Content = Icons.Draw(Icons.More), Flyout = menu, Margin = new Thickness(Tokens.ControlMargin), Classes = { AppStyles.IconButton } };
        ToolTip.SetTip(button, "Open, export or report a problem");
        Avalonia.Automation.AutomationProperties.SetName(button, "More");
        return button;
    }

    /// <summary>Entry 407 section 4.2: the ··· menu's way to the folder that holds grouplab.db.</summary>
    internal const string OpenSessionFolder = "Open the session's folder";

    /// <summary>The empty start screen's lines, for the headless tests.</summary>
    internal IReadOnlyList<string> EmptyCanvasText =>
        [.. emptyCanvas.Children.OfType<TextBlock>().Select(t => t.Text ?? "")];

    /// <summary>The header menu's items, for the headless tests.</summary>
    internal IReadOnlyList<string> MenuItems => [.. editorActions.Children.OfType<Button>().Last().Flyout is MenuFlyout menu ? menu.Items.OfType<MenuItem>()
        .Where(i => i.Header as string != SharingWords.DoNotSendThis || (SendingEverything && session.State.ImagePath is not null)).Select(i => i.Header as string ?? "") : []];

    private Button? undoButton;

    /// <summary>Entry 169 section 7.2: each button's shortcut, shown under it while Alt is held.</summary>
    private readonly List<TextBlock> shortcutLabels = [];

    /// <summary>Puts a button's shortcut under its icon, hidden until Alt is held, and returns the button.</summary>
    private T WithShortcut<T>(T button, string key)
        where T : ContentControl
    {
        var label = new TextBlock { Text = key, FontSize = Tokens.DetailSize, HorizontalAlignment = HorizontalAlignment.Center, IsVisible = false, Classes = { AppStyles.Dim } };
        object? content = button.Content;
        button.Content = null;
        button.Content = new StackPanel { Spacing = 0, Children = { content is Control icon ? icon : new TextBlock { Text = content as string ?? "" }, label } };
        shortcutLabels.Add(label);
        return button;
    }

    private void ShowShortcuts(bool shown)
    {
        foreach (var label in shortcutLabels)
        {
            label.IsVisible = shown;
        }
    }

    /// <summary>The shortcut labels in view, for the headless tests.</summary>
    internal IReadOnlyList<string> ShortcutsShown => [.. shortcutLabels.Where(l => l.IsVisible).Select(l => l.Text ?? "")];

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            ShowShortcuts(false);
        }
    }

    private Button? redoButton;

    /// <summary>Undo and redo say what they would do, "Undo: move shot 6", and are disabled when there is nothing to do.</summary>
    private void ShowUndoSteps()
    {
        if (undoButton is null || redoButton is null)
        {
            return;
        }

        undoButton.IsEnabled = session.CanUndo;
        redoButton.IsEnabled = session.CanRedo;
        ToolTip.SetTip(undoButton, session.UndoWords is { } undo ? $"Undo: {undo} ({CommandKey.Label("Z")})" : $"Nothing to undo yet ({CommandKey.Label("Z")})");
        ToolTip.SetTip(redoButton, session.RedoWords is { } redo ? $"Redo: {redo} ({CommandKey.RedoLabel})" : $"Nothing to redo ({CommandKey.RedoLabel})");
    }

    /// <summary>The undo button's tooltip and whether it can be pressed, for the headless tests.</summary>
    internal (string Tip, bool Enabled) UndoButtonState => (ToolTip.GetTip(undoButton!) as string ?? "", undoButton!.IsEnabled);

    /// <summary>An icon alone as a button, entry 109 section 2, named in its tooltip.</summary>
    private static Button IconButton(string icon, string name, Action action)
    {
        var button = new Button { Content = Icons.Draw(icon), Classes = { AppStyles.IconButton } };
        ToolTip.SetTip(button, name);
        Avalonia.Automation.AutomationProperties.SetName(button, name);
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>A link: words that act, in amber, with no button drawn round them.</summary>
    private static Button Link(string text, Action action)
    {
        var button = new Button { Content = text, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Link } };
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>A field's name above it, in the label style.</summary>
    private static TextBlock FieldLabel(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Label } };

    private static TextBlock NeededWord() => new() { Text = "needed", Margin = new Thickness(Tokens.Space8, 0, 0, 0), IsVisible = false, Classes = { AppStyles.Alert } };

    /// <summary>A setup field: its label with the word "needed" beside it, what it unlocks in a line, and the field inside an outline.</summary>
    private static Control Needed(string label, TextBlock word, string unlocks, Border frame, Control field)
    {
        // Entry 474 section 2: a row that wraps, so at a larger text size in a narrow column "needed" goes under the name rather than past
        // the edge.
        var heading = new WrapPanel { Orientation = Orientation.Horizontal };
        heading.Children.Add(FieldLabel(label));
        heading.Children.Add(word);
        frame.BorderThickness = new Thickness(2);
        frame.CornerRadius = new CornerRadius(4);
        frame.Padding = new Thickness(Tokens.Space4);
        frame.Child = field;
        var column = new StackPanel { Spacing = Tokens.Space4 };
        column.Children.Add(heading);
        column.Children.Add(new TextBlock { Text = unlocks, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } });
        column.Children.Add(frame);
        return column;
    }

    /// <summary>What is still needed, in the order the setup block shows it, for the outlines and for the line Accept writes.</summary>
    internal IReadOnlyList<string> StillNeeded()
    {
        var state = session.State;
        var needed = new List<string>();
        if (CalibreConfirmation.WhyAcceptIsHeld(state, calibreConfirmed) is not null)
        {
            needed.Add("caliber");
        }

        if (state.ShotDistanceInches is null && !distanceNotKnown && state.Shots.Count > 0)
        {
            needed.Add("shot distance");
        }

        if (state.ExpectedShots is null && !roundsNotKnown && state.Shots.Count > 0)
        {
            needed.Add("rounds fired");
        }

        return needed;
    }

    /// <summary>Outlines each needed field and shows its word, or clears both.</summary>
    private void ShowNeeded()
    {
        var needed = StillNeeded();
        foreach (var (name, word, frame) in new[] { ("caliber", calibreNeeded, calibreFrame), ("shot distance", distanceNeeded, distanceFrame), ("rounds fired", roundsNeeded, roundsFrame) })
        {
            bool need = needed.Contains(name);
            word.IsVisible = need;
            frame.Classes.Set(AppStyles.Needed, need);
        }
    }

    /// <summary>
    /// An item with its "why", NOTES-FROM-PLANNING.md entry 109 section 1 principle 1 and entry 111 section 3: the sentences that explain the
    /// item, moved as they stand, one click away. The small "why" sits beside the item's last line, in space the line leaves for it, so it takes
    /// no row of its own; the explanation opens beneath the item. Each remembers whether it was opened, by the name of what it explains. It is a
    /// plain button rather than a toggle, because the theme paints a checked toggle amber, and amber means something needs a person.
    /// </summary>
    private StackPanel Explained(Control line, string item, params string[] lines)
    {
        var body = new StackPanel { Spacing = Tokens.Space4, Margin = new Thickness(0, Tokens.Space4, 0, 0), Classes = { AppStyles.WhyBody } };
        foreach (string text in lines)
        {
            body.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Secondary } });
        }

        bool open = whyOverride ?? WhyOpen(item);
        var why = new Button { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Classes = { AppStyles.Why } };
        void Show()
        {
            body.IsVisible = open;
            why.Content = open ? "why \u25be" : "why \u25b8";
            ToolTip.SetTip(why, open ? "Hide the reasoning" : "Show the reasoning behind this");
        }

        why.Click += (_, _) =>
        {
            open = !open;
            whyOpen[item] = open;
            settingsStore.SaveWhyOpen(item, open);
            Show();
        };
        Show();

        // The line leaves room at its right for the "why", which sits beside its last line.
        line.Margin = new Thickness(line.Margin.Left, line.Margin.Top, Math.Max(line.Margin.Right, WhyWidth), line.Margin.Bottom);
        var row = new Grid();
        if (line.Parent is Panel previous)
        {
            previous.Children.Remove(line);
        }

        row.Children.Add(line);
        row.Children.Add(why);
        return new StackPanel { Spacing = 0, Children = { row, body } };
    }

    /// <summary>The room an item leaves at its right for its "why".</summary>
    private const double WhyWidth = 44;

    private bool WhyOpen(string item)
    {
        if (!whyOpen.TryGetValue(item, out bool open))
        {
            whyOpen[item] = open = settingsStore.LoadWhyOpen(item);
        }

        return open;
    }

    /// <summary>Opens or closes every "why" at once, or with null gives each its remembered state back, for the renders of entry 109 section 4.</summary>
    internal void SetEveryWhy(bool? open)
    {
        whyOverride = open;
        Refresh();
    }

    /// <summary>
    /// One figure's row, entry 109 section 1 principle 3: whatever the row holds, with a hairline beneath it, so every figure in the column has
    /// the same shape and rows are divided by a rule rather than boxed.
    /// </summary>
    private static Border Rowed(Control content) => new()
    {
        Child = content,
        BorderThickness = new Thickness(0, 0, 0, 1),
        Padding = new Thickness(0, 0, 0, Tokens.Space8),
        Classes = { AppStyles.Ruled },
    };

    /// <summary>
    /// The shots a count means, entry 105 section 8    /// <summary>
    /// The shots a count means, entry 105 section 8: every shot, or with sighters not analysed only those off the sighter bulls, so a sheet of
    /// ten scoring shots and four sighters reads ten.
    /// </summary>
    private int CountedShots(MarkingState state) => SessionRecords.CountedShots(state, analyseSighters);

    /// <summary>
    /// The sighters' own section of the analysis state, entry 105 section 8, when they are analysed: their count, where their centre sits
    /// from aim, and their zero readout, which is the useful part, since sighters are fired to confirm zero. They are measured on a view of
    /// the marking that holds only them, so they are never pooled with the scoring shots.
    /// </summary>
    private void ShowSighters(MarkingState state)
    {
        sighterPanel.Children.Clear();
        bool has = GroupAnalysis.HasSighters(state);
        analyseSightersBox.IsVisible = has;
        if (!has || !analyseSighters)
        {
            return;
        }

        var view = GroupAnalysis.Sighters(state);
        sighterPanel.Children.Add(Heading("Sighters, their own group"));
        var report = GroupAnalysis.Analyse(view);
        if (report.AllShots is not { } sighters)
        {
            sighterPanel.Children.Add(Line(report.Problem ?? "No sighter shots are marked."));
            return;
        }

        sighterPanel.Children.Add(Line(sighters.CentreFromAim is { } centre ? CentreLine(AsDisplayed(centre)) : $"Center from aim: {sighters.CentreFromAimUnavailable}."));
        if (sighters.DispersionWithheld is { } withheld)
        {
            sighterPanel.Children.Add(Line(withheld));
        }

        var zero = new StackPanel { Spacing = Tokens.Space4 };
        ShowZero(view, zero, "sighter-zero");
        sighterPanel.Children.Add(zero);
    }

    /// <summary>The breadcrumb's line: the application, the document, and what is on it.</summary>
    private void ShowBreadcrumb(MarkingState state)
    {
        string document = state.ImagePath is { } path ? Path.GetFileName(path) : "no image open";
        int shots = CountedShots(state);
        var items = ReviewQueue.For(state, analyseSighters);
        int open = ReviewQueue.Open(items);
        reviewPill.IsVisible = shots > 0;
        reviewCount.Text = ReviewQueue.CountWords(items, shots);

        // Entry 143, question 42. The label is shorter than the one it replaces, so nothing in the header moves.
        if (detectButton is not null)
        {
            int keeping = session.CorrectionsThatWouldBeKept();
            detectButton.Content = keeping == 0
                ? "Detect on a GroupLab sheet"
                : FormattableString.Invariant($"Detect again, keeping {keeping}");
            ToolTip.SetTip(detectButton, keeping == 0
                ? "Find the holes again from the printed sheet."
                : FormattableString.Invariant($"Find the holes again. The {keeping} mark{(keeping == 1 ? "" : "s")} you placed or moved by hand {(keeping == 1 ? "is" : "are")} kept where you put {(keeping == 1 ? "it" : "them")}."));
        }
        foreach (var (target, classes) in new (Avalonia.StyledElement, Classes)[] { (reviewPill, reviewPill.Classes), (reviewCount, reviewCount.Classes) })
        {
            classes.Remove(AppStyles.Warn);
            classes.Remove(AppStyles.Good);
            classes.Add(open > 0 ? AppStyles.Warn : AppStyles.Good);
        }

        // Entry 105 section 4: the lockup stands before the crumbs, so they begin with the document rather than repeating the name.
        breadcrumb.Text = shots == 0
            ? $"\u203a  {document}"
            : FormattableString.Invariant($"\u203a  {document}  \u203a  {shots} shots{(open > 0 ? $", {open} to review" : "")}");
    }

    /// <summary>
    /// A note, entry 105 section 2: a sentence under a readout, in the UI sans at the secondary size and faint. DESIGN.md section 19 keeps
    /// the monospace for numeric readouts; a sentence with a number in it is still a sentence.
    /// </summary>
    private static TextBlock Note(string text) =>
        new() { Text = text, FontSize = Tokens.SecondarySize, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Faint } };

    /// <summary>One cell of the zero readouts, in the tabular mono, right-aligned so the columns line up.</summary>
    private static TextBlock ZeroCell(string text, string? figure = null) => UnitTap.Attach(new TextBlock
    {
        Text = text,
        FontFamily = Mono,
        HorizontalAlignment = HorizontalAlignment.Right,
        Margin = new Thickness(Tokens.Space8, 0, 0, 0),
        VerticalAlignment = VerticalAlignment.Center,
    }, figure);

    /// <summary>Entry 42 section 3: a second line under a readout, in mono at the secondary size and dim.</summary>
    private static TextBlock Detail(string text) =>
        new() { Text = text, FontFamily = Mono, FontSize = Tokens.SecondarySize, TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Dim } };

    /// <summary>
    /// The zero correction section, NOTES-FROM-PLANNING.md entries 91 and 92: windage and elevation as separate rows because a turret has
    /// two knobs and nobody dials a diagonal, each in a linear and an angular unit at once, the uncertainty in the same units, and either a
    /// correction or a refusal with the shot count that would settle it. Never a bare number.
    /// </summary>
    private void ShowZero(MarkingState state) => ShowZero(state, zeroPanel, "zero");

    private void ShowZero(MarkingState state, StackPanel zeroPanel, string item)
    {
        zeroPanel.Children.Clear();
        var view = ZeroFor(state);
        if (view.Refusal is { } refusal)
        {
            zeroPanel.Children.Add(Line(refusal));
            return;
        }

        // Entry 169 section 2: one compact block. The offset in the length unit and in the scope's own angle, the distance it is for, and one
        // line saying what to dial, in clicks of the rifle's scope with the click value stated. Entry 294 section 1 replaced "MOA and mil
        // side by side, both always": the angle is the scope's alone, the rifle's where the marking names one and Settings' where it does
        // not, and the other unit is a tap on the number away. The give or take, the degrees of freedom and the rounding are behind the
        // line's "why", and carrying it to another distance is in Advanced. "Where it landed" is gone: it drew what the plot draws.
        var zero = Zeroing.For(state)!;
        double? distance = state.ShotDistanceInches;
        var aim = units.Aiming(state.Rifle);
        string Angle(double inches) => aim.AngleText(Math.Abs(inches), distance) ?? "\u2013";
        var readouts = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        // Entry 294 section 1: each readout is a figure of its own, so a tap to the other unit is remembered for that row, as entry 280 has it.
        void Cell(string text, int row, int column, bool heading, string? figure = null)
        {
            var cell = heading
                ? new TextBlock { Text = text, HorizontalAlignment = column == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right, Classes = { AppStyles.Dim } }
                : column == 0 ? new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Secondary } } : ZeroCell(text, figure);
            cell.Margin = new Thickness(column == 0 ? 0 : Tokens.Space12, 0, 0, 0);
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            readouts.Children.Add(cell);
        }

        Cell("Center from aim", 0, 0, heading: true);
        Cell("On the paper", 0, 1, heading: true);
        Cell("Scope", 0, 2, heading: true);
        int line = 1;
        foreach (var (label, axis) in new[] { ("Windage", zero.Windage), ("Elevation", zero.Elevation) })
        {
            Cell($"{label}, {axis.Sits.Trim()}", line, 0, heading: false);
            Cell(units.Length(Math.Abs(axis.OffsetInches)), line, 1, heading: false, "Zero, " + label.ToLowerInvariant());
            Cell(Angle(axis.OffsetInches), line, 2, heading: false, "Zero, " + label.ToLowerInvariant());
            line++;
        }

        zeroPanel.Children.Add(readouts);
        zeroPanel.Children.Add(new TextBlock
        {
            Text = distance is { } at ? $"For a zero at {units.DistanceText(at)}." : "Set the shot distance to see the angle and the clicks.",
            TextWrapping = TextWrapping.Wrap,
            Classes = { AppStyles.Secondary },
        });

        // Entry 424: the line and its why from ZeroWords, shared with the phone and the report: an axis inside the scatter is named, "leave
        // it", with why, or under the setting given its click anyway and marked.
        var said = ZeroWords.For(zero, state, units, settingsStore.LoadInsideScatter());
        string verdictText = said.Verdict + (said.Dial && state.Rifle is null ? " " + (AskWhichRifle ? ResultWords.WhichRifle : "Choose a rifle to have it in clicks.") : "");
        var verdict = new TextBlock { Text = verdictText, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, Tokens.Space4) };
        if (said.Dial)
        {
            verdict.Classes.Add(AppStyles.Good);
        }

        zeroPanel.Children.Add(Explained(verdict, item, [.. view.Why]));
        if (view.AtZero is { } atZero)
        {
            zeroPanel.Children.Add(new TextBlock { Text = atZero, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, Tokens.Space4) });
        }

        if (item == "zero")
        {
            ShowCarry(state, carryPanel);
        }
    }

    /// <summary>
    /// The zero correction in words, which the screen lays out and the report prints unchanged: a refusal when there is nothing to correct
    /// from, or the two readouts, the uncertainty, the verdict (a correction to dial or the refusal with the shots that would settle it) and
    /// the reasoning behind its "why".
    /// </summary>
    private sealed record ZeroView(string? Refusal, IReadOnlyList<(string Label, string Linear, string Angular, string Sits)> Rows, string? Note, string Verdict, bool Dial, IReadOnlyList<string> Why)
    {
        /// <summary>Entry 170 section 1.2: the correction for the rifle's own zero distance, or why it cannot be given; null where it is the same.</summary>
        public string? AtZero { get; init; }

        /// <summary>Entry 131 section 6.2: what the picture draws, in inches, or null where there is nothing to draw.</summary>
        public PointD? Offset { get; init; }

        public PointD? Uncertainty { get; init; }

        public string? AcrossSays { get; init; }

        public string? DownSays { get; init; }
    }

    /// <summary>
    /// The correction for the rifle's own zero distance, where it differs from the distance shot, NOTES-FROM-PLANNING.md entry 170 section 1.2:
    /// carried through the solver where the records hold what it needs, and otherwise the plain statement that the correction above is for the
    /// distance shot, with what carrying it would need. Null where the rifle names no zero distance, or names the distance shot.
    /// </summary>
    private string? AtRifleZero(MarkingState state, ZeroCorrection zero)
    {
        if (state.ShotDistanceInches is not { } shotInches || state.Rifle is null)
        {
            return null;
        }

        var rifle = book.FindRifle(state.Rifle.Name) ?? state.Rifle;
        if (rifle.ZeroDistanceYards is not { } zeroYards || Math.Abs((zeroYards * 36) - shotInches) < 18)
        {
            return null;
        }

        string zeroAt = units.DistanceText(zeroYards * 36), shotAt = units.DistanceText(shotInches);
        var load = book.FindLoad(state.Load);
        var missing = SolverUse.Missing(rifle, load);
        if (missing.Count > 0)
        {
            // Section 1.2 names the three values carrying needs; a missing load is said as the two of them it would bring.
            var needs = missing.Select(m => m == "a load" ? "a load with its muzzle velocity and BC" : m).ToList();
            return $"This correction is for a zero at {shotAt}, not {rifle.Name}'s {zeroAt} zero. Carrying it there needs {Joined(needs)}.";
        }

        var (carried, _) = SolverUse.ToZeroDistance(SolverUse.Input(rifle, load, Air())!, zero, shotInches / 36, rifle);
        string Say(CarriedAxis axis) => $"{units.Length(Math.Abs(axis.OffsetInches))} {axis.Dial}" + (axis.Clicks is { } clicks ? $", {clicks.Describe()}" : "");
        var parts = new[] { carried.Windage, carried.Elevation }.Where(a => a.Distinguishable).Select(Say).ToList();
        return parts.Count > 0
            ? $"For {rifle.Name}'s {zeroAt} zero: dial {string.Join(" and ", parts)}. Carried from {shotAt} by the ballistic solver, allowing for where the bullet should be at {shotAt}."
            : $"For {rifle.Name}'s {zeroAt} zero: nothing to dial. At {shotAt} the group sits where a {zeroAt} zero puts it, within its uncertainty.";
    }

    private ZeroView ZeroFor(MarkingState state)
    {
        if (Zeroing.For(state) is not { } zero)
        {
            string refusal = state.Scale is null
                ? "Set a scale, then mark at least two shots, and the correction to dial appears here."
                : $"Needs at least {GroupAnalysis.MinimumShotsForDispersion} shots on bulls or a point of aim: an offset cannot be told from noise without the group's own spread.";
            return new ZeroView(refusal, [], null, refusal, false, []);
        }

        double? distance = state.ShotDistanceInches;
        string Both(double inches) => Aim.AngleText(Math.Abs(inches), distance) is { } angle
            ? $"{units.Length(Math.Abs(inches))} ({angle})"
            : units.Length(Math.Abs(inches));

        var rows = new List<(string, string, string, string)>();
        foreach (var (label, axis) in new[] { ("Group center, windage", zero.Windage), ("Group center, elevation", zero.Elevation) })
        {
            rows.Add((label, units.Length(Math.Abs(axis.OffsetInches)), Aim.AngleText(Math.Abs(axis.OffsetInches), distance) ?? "", axis.Sits));
        }

        string note = $"give or take {Both(zero.Windage.HalfWidthInches)} across and {Both(zero.Elevation.HalfWidthInches)} up and down, at {100 * Zeroing.Level:0} percent";
        var offset = new PointD(zero.Windage.OffsetInches, zero.Elevation.OffsetInches);
        var uncertainty = new PointD(zero.Windage.HalfWidthInches, zero.Elevation.HalfWidthInches);

        // Entry 97 section 2: in clicks where the marking names a rifle and the distance is set, with what rounding leaves, and otherwise in
        // the linear and angular figures, which every turret is marked in one of.
        string Dial(ZeroAxis axis) => axis.Clicks is { } clicks
            ? clicks.Describe() + string.Create(CultureInfo.InvariantCulture, $", {Both(axis.OffsetInches)}, leaving {Math.Abs(clicks.ResidualAngle):0.00} {UnitSettings.Symbol(clicks.Unit)}")
            : $"{Both(axis.OffsetInches)} {axis.Dial}";
        // Entry 424: the verdict and its reasons from ZeroWords, the words the analysis panel and the phone show. Entry 170 section 1.1: the
        // report says which distance the correction is for, because a shooter reads it as the correction for his usual zero otherwise.
        var said = ZeroWords.For(zero, state, units, settingsStore.LoadInsideScatter());
        // Question 91: the screen's lines joined into one sentence, the clicks with the distance and what rounding leaves; then, entry 424,
        // what to leave and why. Where nothing is dialled the report says exactly what the screen says.
        var turned = new[] { zero.Windage, zero.Elevation }.Where(a => a.Rounded is { Count: > 0 } && (a.Distinguishable || settingsStore.LoadInsideScatter() == InsideScatter.ClicksAnyway)).ToList();
        string verdict = said.Dial && state.Rifle is not null && turned.Count > 0 && distance is { } d
            ? said.Head.TrimEnd('.') + $", for a zero at {units.DistanceText(d)}, rounding to whole clicks leaving "
                + string.Join(" and ", turned.Select(a => string.Create(CultureInfo.InvariantCulture, $"{Math.Abs(a.Rounded!.ResidualAngle):0.00} {UnitSettings.Symbol(a.Rounded.Unit)}"))) + "."
                + (said.Rest.Length > 0 ? " " + said.Rest : "")
            : said.Verdict;
        var why = new List<string>();
        why.Add(distance is null
            ? "Angular figures and clicks need the shot distance. It corrects the zero at the distance shot; moving a zero between distances needs the solver."
            : state.Rifle is null
                ? (AskWhichRifle ? ResultWords.WhichRifle : "Choose a rifle to have this in clicks.") + " It corrects the zero at the distance shot; moving a zero between distances needs the ballistic solver."
                : $"In clicks of {state.Rifle.Name}'s scope, {state.Rifle.DescribeClick()}, at the distance shot. Moving a zero between distances needs the ballistic solver.");
        return new ZeroView(null, rows, note, verdict, said.Dial, [.. said.Why, .. why])
        {
            AtZero = AtRifleZero(state, zero),
            Offset = offset,
            Uncertainty = uncertainty,
            AcrossSays = zero.Windage.Distinguishable ? Dial(zero.Windage) : null,
            DownSays = zero.Elevation.Distinguishable ? Dial(zero.Elevation) : null,
        };
    }
}

/// <summary>The rail's destinations that open in the main window.</summary>
internal enum Destination
{
    Analyse,
    Sessions,
    Library,
    Ballistics,
    Compare,
    Equipment,
    Settings,
}
