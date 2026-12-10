using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Core.Detection;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Registration;
using GroupLab.Core.Rendering;

namespace GroupLab.App;

/// <summary>
/// One step of the guided demo, NOTES-FROM-PLANNING.md entry 439 section 4.1: the screen it is on, the control it points at (named as
/// <see cref="ControlNames"/> names it), what it says, and what Next does for the person who would rather not do it themselves.
/// </summary>
internal sealed record DemoStep(Destination Screen, string Control, string Title, string Says, Func<MainWindow, Task>? Do = null);

public sealed partial class MainWindow
{
    /// <summary>
    /// Entry 439 section 2: the tour, in order, as data. Each step names a control the person can find on the screen it shows; a test walks
    /// every step headless and fails when one names a control that is not there, so a renamed button breaks a test rather than the tour.
    /// </summary>
    internal static IReadOnlyList<DemoStep> DemoSteps { get; } =
    [
        new(Destination.Analyse, "Picture", "A sample sheet",
            "This is a GroupLab sheet with 25 shots, made by GroupLab for this tour, so it is nobody's target. It has opened in a tab of its own."),
        new(Destination.Analyse, "StatusLine", "GroupLab reads it by itself",
            "The codes in the corners say which sheet it is and how big. GroupLab found every hole and gave each one to its bull. This line says what it did."),
        new(Destination.Analyse, "Next unsure hole", "The review queue",
            "Anything GroupLab is unsure of waits for you, never guessed at quietly. Next unsure hole shows the next one to settle.",
            w => { w.NextUnsureHole(); return Task.CompletedTask; }),
        new(Destination.Analyse, "CalibreBox", "Name the caliber",
            "Tell GroupLab the caliber if you know it. It then knows how big a hole should be, and measures from each bullet's center.",
            w => { w.Session.SetCalibre(Calibre.Of(0.308)); w.CalibreAnswered(); return Task.CompletedTask; }),
        new(Destination.Analyse, "Accept and analyze", "Accept and analyze",
            "When the marks look right, Accept and analyze saves the sheet as a session and shows the analysis.",
            w => { if (!w.Analysing) { w.Analyse(); } return Task.CompletedTask; }),
        new(Destination.Analyse, "Plot", "The group, and its figures",
            "Every shot is drawn on one bull from its own aim point, with the group's center and circles. The figures beside it stay in view.",
            w => { w.SetEveryWhy(true); return Task.CompletedTask; }),
        new(Destination.Analyse, "Show work", "Each figure, with its range",
            "Every figure comes with the range it could really be, and its why is one click away. The statistics guide on grouplab.org explains them from the beginning.",
            w => { w.SetEveryWhy(null); return Task.CompletedTask; }),
        new(Destination.Analyse, "Plot", "Click a hole",
            "Click a hole on the plot, or its row in the shot table, to edit it: move it, call it a flyer, or leave it out of the figures, with your reason.",
            w => { w.PickShots([]); return Task.CompletedTask; }),
        new(Destination.Analyse, "ZeroCorrection", "The zero correction",
            "How far the group's center is from your aim, in your scope's clicks. When the shots cannot tell a click from luck, it says to leave it, and why."),
        new(Destination.Sessions, "Session records", "Sessions and the report",
            "Every accepted sheet is kept here by its load, date and time. The analysis's Report button makes one dated page to print or share.",
            w => { w.ShowLibrary(); w.ChooseLibrarySheet(w.TargetsPanel.Sheets.First(s => s.File == DemoSheetFile).Definition.Name); return Task.CompletedTask; }),
        // "Open to print" is the print button on every platform; on Windows "Print..." sits beside it. Neither is ever pressed by the tour.
        new(Destination.Library, "Open to print", "Print a sheet",
            "Targets holds every sheet. Open to print opens one; check your printer once, then print at actual size. The tour stops here: printing is always your own press."),
        new(Destination.Ballistics, "BallisticViewHit", "Ballistics",
            "The dope table, and the chance of a hit on a plate or a ring at your distance, worked out from your own group and rifle."),
        new(Destination.Settings, "Report a problem…", "Where to get help",
            "The user guide and glossary are on grouplab.org, and Report a problem sends the developer what went wrong. You can take this tour again from Settings."),
    ];

    private const string DemoSheetFile = DemoSample.SheetFile;

    private readonly Canvas demoLayer = new() { IsVisible = false };
    private readonly Border demoSpot = new() { IsHitTestVisible = false, Classes = { AppStyles.DemoHalo } };
    // Entry 526: the badge grows with its number at the larger text sizes, as the phone's does, so the number is never cut.
    private readonly Border demoBadge = new() { IsHitTestVisible = false, MinWidth = 22, MinHeight = 22, Padding = new Thickness(5, 0), Classes = { AppStyles.DemoBadge } };
    private readonly TextBlock demoBadgeText = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.DemoBadgeText } };
    private readonly Border demoCard = new() { Width = 360, Classes = { AppStyles.ProblemCard } };
    // Entry 465 item 6A: the card's pointer, a small diamond in the card's own colours half behind its edge, toward the outlined part.
    private readonly Border demoPointer = new()
    {
        Width = 14,
        Height = 14,
        Padding = default,
        CornerRadius = new CornerRadius(2),
        IsHitTestVisible = false,
        IsVisible = false,
        RenderTransform = new RotateTransform(45),
        RenderTransformOrigin = RelativePoint.Center,
        Classes = { AppStyles.ProblemCard },
    };
    private readonly TextBlock demoTitle = new() { TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Title } };
    private readonly TextBlock demoSays = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock demoCount = new() { Classes = { AppStyles.Faint } };
    private readonly Button demoBack = new() { Content = DemoWords.Back };
    private readonly Button demoNext = new() { Content = DemoWords.Next, Classes = { AppStyles.Primary } };
    private readonly Button demoEnd = new() { Content = DemoWords.End, Classes = { AppStyles.Secondary } };
    private readonly CheckBox demoKeep = new() { Content = DemoWords.Keep };
    private readonly Border demoOffer = new() { Width = 440, IsVisible = false, Classes = { AppStyles.ProblemCard } };
    private Button? demoCarryOn;
    private int demoAt;
    private string? demoPath;
    private HashSet<long> demoSessionsBefore = [];

    internal bool DemoRunning => demoLayer.IsVisible && demoCard.IsVisible;

    /// <summary>Whether the first run's offer of the demo is showing.</summary>
    internal bool DemoOfferShown => demoLayer.IsVisible && demoOffer.IsVisible;

    internal int DemoAt => demoAt;

    /// <summary>The control the step showing points at, or none when it is not on the screen: what the headless walk checks.</summary>
    internal Control? DemoSpotlit { get; private set; }

    internal CheckBox DemoKeep => demoKeep;

    private Canvas BuildDemoLayer()
    {
        demoSpot.Child = new Border { Classes = { AppStyles.DemoSpot } };
        demoBadge.Child = demoBadgeText;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Tokens.Space8, Children = { demoBack, demoNext } };
        var foot = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(demoEnd, Dock.Right);
        foot.Children.Add(buttons);
        foot.Children.Add(demoEnd);
        demoCard.Child = new StackPanel { Spacing = Tokens.Space12, Children = { demoCount, demoTitle, demoSays, demoKeep, foot } };
        demoBack.Click += async (_, _) => await DemoBack().ConfigureAwait(true);
        demoNext.Click += async (_, _) => await DemoNext().ConfigureAwait(true);
        demoEnd.Click += (_, _) => EndDemo(keep: false);
        demoLayer.Children.Add(demoSpot);
        demoLayer.Children.Add(demoBadge);
        demoLayer.Children.Add(demoPointer);
        demoLayer.Children.Add(demoCard);
        var take = new Button { Content = DemoWords.Offer, Classes = { AppStyles.Primary } };
        var notNow = new Button { Content = DemoWords.NotNow, Classes = { AppStyles.Secondary } };
        take.Click += async (_, _) =>
        {
            CloseDemoOffer();
            await StartDemo().ConfigureAwait(true);
        };
        notNow.Click += (_, _) => CloseDemoOffer();
        demoOffer.Child = new StackPanel
        {
            Spacing = Tokens.Space12,
            Children =
            {
                new TextBlock { Text = "A guided demo", Classes = { AppStyles.Title } },
                new TextBlock { Text = DemoWords.OfferSays, TextWrapping = TextWrapping.Wrap },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = Tokens.Space8, Children = { take, notNow } },
            },
        };
        demoLayer.Children.Add(demoOffer);
        // The spotlight follows its control as the window lays out, scrolls or resizes; the rest of the window stays usable.
        LayoutUpdated += (_, _) => PlaceDemo();
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape && DemoOfferShown)
            {
                CloseDemoOffer();
                e.Handled = true;
            }
            else if (DemoRunning && e.Key == Key.Escape)
            {
                EndDemo(keep: false);
                e.Handled = true;
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        return demoLayer;
    }

    /// <summary>
    /// Entry 439 sections 1 and 2: opens the sample in a tab of its own and shows the first step, or the step a tour was left at, doing the
    /// steps before it for the person so the screen is where that step expects.
    /// </summary>
    internal async Task StartDemo(int at = 0)
    {
        if (DemoRunning || sessions is null)
        {
            return;
        }

        settingsStore.SaveDemoOffered();
        demoSessionsBefore = [.. sessions.List().Select(s => s.Id)];
        demoPath = WriteDemoSheet();
        if (TabHoldsATarget && AddTarget(choose: false) is null)
        {
            return;
        }

        targets.Current.Demo = true;
        if (!await OpenImageSafely(demoPath).ConfigureAwait(true) || !await QuietWithin().ConfigureAwait(true))
        {
            EndDemo(keep: false);
            return;
        }

        // The demo reads its sheet even where opening a picture does not (the headless tests turn that off), since step 2 is about it.
        if (session.State.Shots.Count == 0)
        {
            await Detect(automatic: true).ConfigureAwait(true);
        }

        UpdateCurrentTab();
        demoKeep.IsChecked = false;
        demoOffer.IsVisible = false;
        demoCard.IsVisible = true;
        demoLayer.IsVisible = true;
        demoAt = 0;
        for (int i = 0; i < Math.Clamp(at, 0, DemoSteps.Count - 1); i++)
        {
            await DoDemoStep(i).ConfigureAwait(true);
        }

        ShowDemoStep(Math.Clamp(at, 0, DemoSteps.Count - 1));
    }

    /// <summary>Next: the step's own action, for whoever has not done it, then the next step; on the last, the end.</summary>
    internal async Task DemoNext()
    {
        if (!DemoRunning)
        {
            return;
        }

        if (demoAt == DemoSteps.Count - 1)
        {
            EndDemo(keep: demoKeep.IsChecked == true, finished: true);
            return;
        }

        await DoDemoStep(demoAt).ConfigureAwait(true);
        ShowDemoStep(demoAt + 1);
    }

    internal Task DemoBack()
    {
        if (DemoRunning && demoAt > 0)
        {
            ShowDemoStep(demoAt - 1);
        }

        return Task.CompletedTask;
    }

    private async Task DoDemoStep(int index)
    {
        if (DemoSteps[index].Do is { } act)
        {
            Go(DemoSteps[index].Screen);
            await act(this).ConfigureAwait(true);
        }
    }

    private void ShowDemoStep(int index)
    {
        demoAt = index;
        var step = DemoSteps[index];
        settingsStore.SaveDemoStep(index);
        if (destination != step.Screen)
        {
            Go(step.Screen);
        }

        // Entry 468 section 1: Report a problem is on Settings' Help and problems page.
        if (step.Screen == Destination.Settings)
        {
            ShowSettingsPage(SettingsCategory.Help);
        }

        demoCount.Text = DemoWords.Of(index + 1, DemoSteps.Count);
        demoTitle.Text = step.Title;
        demoSays.Text = step.Says;
        demoBadgeText.Text = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        bool last = index == DemoSteps.Count - 1;
        demoKeep.IsVisible = last;
        demoNext.Content = last ? DemoWords.Finish : DemoWords.Next;
        demoBack.IsEnabled = index > 0;
        // A screen reader hears the step as the card's name when Next, which takes the focus, is announced.
        Avalonia.Automation.AutomationProperties.SetName(demoCard, $"{DemoWords.Of(index + 1, DemoSteps.Count)}: {step.Title}. {step.Says}");
        Avalonia.Automation.AutomationProperties.SetHelpText(demoNext, $"{step.Title}. {step.Says}");
        DiagnosticLog.Info("demo.step", ("step", index + 1));
        DemoSpotlit = FindDemoControl(step.Control);
        DemoSpotlit?.BringIntoView();
        PlaceDemo();
        demoNext.Focus();
    }

    /// <summary>The named control on show in the window, never one of the demo's own.</summary>
    private Control? FindDemoControl(string name) =>
        this.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.IsEffectivelyVisible && c.Opacity > 0 && !demoLayer.IsVisualAncestorOf(c)
            && ControlNames.Of(c) == name);

    /// <summary>
    /// Entry 437 section 3's marking, around the real control: an amber outline with a halo, and the step's number in a badge on its top left
    /// corner. Entry 465 item 6A: the card sits beside the outline on whichever side has room, never over it, with a pointer toward it, and
    /// at the bottom of the window where no side has room (<see cref="DemoCardPlacement"/>).
    /// </summary>
    private void PlaceDemo()
    {
        if (DemoOfferShown)
        {
            demoOffer.Measure(Size.Infinity);
            Avalonia.Controls.Canvas.SetLeft(demoOffer, Math.Max(Tokens.Space12, (demoLayer.Bounds.Width - demoOffer.DesiredSize.Width) / 2));
            Avalonia.Controls.Canvas.SetTop(demoOffer, Math.Max(Tokens.Space12, (demoLayer.Bounds.Height - demoOffer.DesiredSize.Height) / 3));
            return;
        }

        if (!DemoRunning)
        {
            return;
        }

        double width = demoLayer.Bounds.Width, height = demoLayer.Bounds.Height;
        // A control laid out only after its screen was shown is found on the next pass.
        DemoSpotlit ??= FindDemoControl(DemoSteps[demoAt].Control);
        demoCard.Measure(Size.Infinity);
        var card = demoCard.DesiredSize;
        var target = DemoSpotlit is { } c && c.IsEffectivelyVisible && c.Bounds.Width > 1 && c.TranslatePoint(default, demoLayer) is { } at
            ? new Rect(at, c.Bounds.Size) : (Rect?)null;
        demoSpot.IsVisible = demoBadge.IsVisible = target is not null;
        Rect? outlined = null;
        // Entry 526: a control in a panel that scrolls, not yet in that panel's view (laid out only after the step's screen was shown, as
        // Open to print under the sheet a step has just chosen), is brought into view, once for each step and window size.
        if (DemoSpotlit is { } inView && target is { } seen && demoBroughtFor != (demoAt, new Size(width, height))
            && !(InScrollerView(inView) ?? new Rect(0, 0, width, height)).Contains(seen.Deflate(1)))
        {
            demoBroughtFor = (demoAt, new Size(width, height));
            inView.BringIntoView();
        }

        if (target is { } r)
        {
            // Kept inside the window, so an edge is never drawn past it.
            var ring = r.Inflate(4).Intersect(new Rect(0, 0, width, height));
            outlined = ring;
            Avalonia.Controls.Canvas.SetLeft(demoSpot, ring.X);
            Avalonia.Controls.Canvas.SetTop(demoSpot, ring.Y);
            demoSpot.Width = ring.Width;
            demoSpot.Height = ring.Height;
        }

        var place = DemoCardPlacement.Place(new Size(width, height), outlined, card, Tokens.Space12);
        if (place.Side == DemoCardSide.Bottom && outlined is not null && demoCard.Width > NarrowCard + 0.5)
        {
            // Entry 526: in a cramped window a narrower card fits beside a part the full one could only sit at the bottom over.
            demoCard.Width = NarrowCard;
            demoCard.Measure(Size.Infinity);
            var narrow = DemoCardPlacement.Place(new Size(width, height), outlined, demoCard.DesiredSize, Tokens.Space12);
            if (narrow.Side != DemoCardSide.Bottom)
            {
                place = narrow;
            }
            else
            {
                demoCard.Width = WideCard;
            }
        }
        else if (place.Side != DemoCardSide.Bottom && demoCard.Width < WideCard && outlined is { } wanted
            && DemoCardPlacement.Place(new Size(width, height), wanted, new Size(WideCard, card.Height), Tokens.Space12).Side != DemoCardSide.Bottom)
        {
            // The window grew again: the full width, on the next pass.
            demoCard.Width = WideCard;
        }

        DemoCardSideShown = place.Side;
        Avalonia.Controls.Canvas.SetLeft(demoCard, place.At.X);
        Avalonia.Controls.Canvas.SetTop(demoCard, place.At.Y);
        // The step's number on a corner of the outline the card leaves clear, and not shown where it leaves none, as on the phone.
        if (outlined is { } around)
        {
            double bw = Math.Max(22, demoBadge.Bounds.Width), bh = Math.Max(22, demoBadge.Bounds.Height);
            var over = new Rect(place.At, demoCard.DesiredSize);
            var corners = new[] { around.TopLeft, around.TopRight, around.BottomLeft, around.BottomRight }
                .Select(c => new Rect(Math.Clamp(c.X - bw / 2, 0, Math.Max(0, width - bw)), Math.Clamp(c.Y - bh / 2, 0, Math.Max(0, height - bh)), bw, bh));
            var clear = corners.FirstOrDefault(c => !c.Intersects(over));
            demoBadge.Opacity = clear != default ? 1 : 0;
            Avalonia.Controls.Canvas.SetLeft(demoBadge, (clear != default ? clear : corners.First()).X);
            Avalonia.Controls.Canvas.SetTop(demoBadge, (clear != default ? clear : corners.First()).Y);
        }

        demoPointer.IsVisible = place.Pointer is not null;
        if (place.Pointer is { } tip)
        {
            Avalonia.Controls.Canvas.SetLeft(demoPointer, tip.X - demoPointer.Width / 2);
            Avalonia.Controls.Canvas.SetTop(demoPointer, tip.Y - demoPointer.Height / 2);
        }
    }

    // The card's width, and the narrower one a cramped window uses where that puts it beside its part (entry 526); the narrower grows
    // with the text size chosen, so its buttons always fit, and at the largest it is never narrower at all.
    private const double WideCard = 360;

    private static double NarrowCard => Math.Min(WideCard, Math.Round(300 * TextSize.Of(Tokens.LabelSize) / Tokens.LabelSize));

    // The step and window size the step's control was last brought into view for (entry 526).
    private (int Step, Size Size) demoBroughtFor = (-1, default);

    /// <summary>The view, in the demo's layer, of the panel that scrolls <paramref name="control"/>, or null where nothing scrolls it.</summary>
    private Rect? InScrollerView(Control control) =>
        Avalonia.VisualTree.VisualExtensions.GetVisualAncestors(control).OfType<ScrollViewer>().FirstOrDefault() is { } scroller
        && scroller.TranslatePoint(default, demoLayer) is { } at ? new Rect(at, scroller.Viewport) : null;

    /// <summary>Which side of the outlined part the card is on as the step shows, for the headless walk.</summary>
    internal DemoCardSide DemoCardSideShown { get; private set; } = DemoCardSide.Bottom;

    /// <summary>The card and its pointer, for the headless walk that holds the card off the part it describes.</summary>
    internal Control DemoCard => demoCard;

    internal Control DemoPointer => demoPointer;

    /// <summary>Entry 526: the layer, the outline, the badge and its number, and the card's "N of M", for the tour audit.</summary>
    internal Control DemoLayer => demoLayer;

    internal Control DemoOutline => demoSpot;

    internal Control DemoBadge => demoBadge;

    internal TextBlock DemoBadgeNumber => demoBadgeText;

    internal string DemoCountShown => demoCount.Text ?? "";

    /// <summary>
    /// Entry 439 section 3.2: nothing the demo made is kept unless the person chose to keep it: its tab closes with nothing asked, the
    /// sessions it saved are removed, and so is its picture.
    /// </summary>
    internal void EndDemo(bool keep, bool finished = false)
    {
        if (!DemoRunning)
        {
            return;
        }

        demoLayer.IsVisible = false;
        demoCard.IsVisible = false;
        DemoSpotlit = null;
        settingsStore.SaveDemoStep(finished ? 0 : demoAt);
        ShowCarryOn();
        DiagnosticLog.Info("demo.end", ("step", demoAt + 1), ("kept", keep));
        if (keep)
        {
            foreach (var tab in targets.All.Where(t => t.Demo))
            {
                tab.Demo = false;
            }

            UpdateCurrentTab();
            Go(Destination.Sessions);
            toaster.Say(DemoWords.Kept);
            return;
        }

        foreach (var tab in targets.All.Where(t => t.Demo).ToList())
        {
            if (ReferenceEquals(tab, targets.Current))
            {
                MarkingIsSaved();
                saveSoon?.Stop();
                LeavePicture(closing: false);
                ForgetSetMembers(tab);
                targets.Close(tab);
                ShowTarget(targets.Current);
            }
            else
            {
                tab.Unsaved = false;
                tab.Parked = null;
                targets.Close(tab);
            }
        }

        if (sessions is not null)
        {
            foreach (var s in sessions.List().Where(s => !demoSessionsBefore.Contains(s.Id)).ToList())
            {
                if (sessions.Get(s.Id) is { } record && string.Equals(record.ImagePath, demoPath, StringComparison.OrdinalIgnoreCase))
                {
                    sessions.Delete(s.Id);
                }
            }
        }

        try
        {
            if (demoPath is not null && File.Exists(demoPath))
            {
                File.Delete(demoPath);
            }
        }
        catch (IOException)
        {
            // A picture still held open is removed the next time the demo starts, which writes over it.
        }

        ShowTabs();
        Go(Destination.Analyse);
        toaster.Say(DemoWords.Ended);
    }

    /// <summary>
    /// Entry 439 section 1.1: offered after the first run's questions, once, whatever the answer; Settings and the menu offer it any time.
    /// </summary>
    internal void OfferDemoIfDue()
    {
        if (sessions is null || settingsStore.LoadDemoOffered())
        {
            return;
        }

        settingsStore.SaveDemoOffered();
        demoCard.IsVisible = demoSpot.IsVisible = demoBadge.IsVisible = demoPointer.IsVisible = false;
        demoOffer.IsVisible = true;
        demoLayer.IsVisible = true;
        PlaceDemo();
    }

    private void CloseDemoOffer()
    {
        demoOffer.IsVisible = false;
        if (!demoCard.IsVisible)
        {
            demoLayer.IsVisible = false;
        }
    }

    /// <summary>Entry 439 section 1.2: Settings offers the demo from the start, and from the step a tour was left at when there is one.</summary>
    private Control DemoSettingsRow()
    {
        var start = new Button { Content = DemoWords.SettingsRow };
        start.Click += async (_, _) => await StartDemo().ConfigureAwait(true);
        demoCarryOn = new Button { Classes = { AppStyles.Secondary } };
        demoCarryOn.Click += async (_, _) => await StartDemo(settingsStore.LoadDemoStep()).ConfigureAwait(true);
        ShowCarryOn();
        return new StackPanel
        {
            Spacing = Tokens.Space8,
            Children =
            {
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = Tokens.Space8, Children = { start, demoCarryOn } },
                Line(DemoWords.SettingsSays),
            },
        };
    }

    private void ShowCarryOn()
    {
        if (demoCarryOn is null)
        {
            return;
        }

        int at = settingsStore.LoadDemoStep();
        demoCarryOn.IsVisible = at > 0;
        demoCarryOn.Content = DemoWords.CarryOn(at + 1, DemoSteps.Count);
    }

    /// <summary>Entry 501: the demo's sample sheet, for <see cref="SelfCheck"/>.</summary>
    internal string WriteSampleForSelfCheck() => WriteDemoSheet();

    /// <summary>Where this window's settings file is, for <see cref="SelfCheck"/>: its folder holds everything GroupLab keeps.</summary>
    internal string SettingsPath => settingsStore.Path;

    /// <summary>Entry 439: the sample, made by GroupLab from <see cref="DemoSample"/>, the same sheet the phones make (entry 446).</summary>
    private string WriteDemoSheet()
    {
        var image = DemoSample.Make(targetsPanel.Sheets.First(s => s.File == DemoSheetFile).Definition);
        string folder = Path.Combine(Path.GetDirectoryName(settingsStore.Path) ?? Path.GetTempPath(), "demo");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, DemoSample.FileName);
        using var mat = OpenCvSharp.Mat.FromPixelData(image.Height, image.Width, OpenCvSharp.MatType.CV_8UC1, image.Pixels);
        OpenCvSharp.Cv2.ImWrite(path, mat);
        return path;
    }
}
