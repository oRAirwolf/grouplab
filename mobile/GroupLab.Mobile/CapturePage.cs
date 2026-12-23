using System.Globalization;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 219 item A4: the first place along the bottom. The caliber and the distance, remembered from the last
/// target, then take a picture with the capture screen or choose one already on the phone; either is analyzed at the working size, the
/// result shown, and saved in Sessions. The caliber comes first because it is the one answer that changes what GroupLab finds (entry 131
/// section 6.3), as on the desktop.
/// <para>
/// Entry 309 section 1, Alan: "Lets use A as the capture page and make it the default landing page." So the tab's start is Home A: the
/// GroupLab mark and word, one line saying what GroupLab does, one row with the caliber and distance remembered from the last target and
/// Change, Take a picture, Choose a photo and Print a target, the "Getting started on your phone" card, and grouplab.org and the version at
/// the foot. It does not ask every time: only where no caliber has been set yet does Take a picture ask for it first, in a sheet over the
/// page, then go straight on. Suggestion 73 (Alan's yes, 2026-12-10): Choose a photo opens the picker first and asks once the photo is
/// chosen, with the photo shown in the sheet, so the caliber still comes before its holes are found.
/// </para>
/// </summary>
public sealed class CapturePage : UserControl
{
    /// <summary>Entry 309 section 1.3: the phone's part of the user guide, since grouplab.org has no page of its own for it.</summary>
    internal const string GettingStartedAddress = "https://grouplab.org/guides/user-guide/#13-on-the-phone";

    private readonly TextBlock setupSummary = Screens.Line("");
    private readonly Border setupFields;
    private readonly Button change = Screens.Choice("Change", () => { }).Id("capture-change");
    private readonly Border ask;
    private readonly StackPanel askFields = new() { Spacing = 8 };
    private readonly TextBlock askSaid = Screens.Line("");
    private Action? afterAsk;
    /// <summary>Suggestion 73: what Cancel drops when the question was asked about a photo already chosen, its copy in the cache.</summary>
    private Action? droppedAsk;
    /// <summary>Suggestion 73: the chosen photo, shown in the question's sheet above the caliber.</summary>
    private readonly Image askPicture = new() { MaxHeight = 160, Stretch = Avalonia.Media.Stretch.Uniform, IsVisible = false, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
    private readonly TextBlock status = Screens.Line("");
    private readonly CaliberBox calibre = new();

    private readonly TextBox distance = Screens.Numeric(new() { MinHeight = Screens.Touch, PlaceholderText = "Distance" }).Id("capture-distance");

    /// <summary>Suggestion 83: the recent distances under the distance box, moving with it.</summary>
    private readonly RecentDistances distances;

    // Entry 407 section 6 (concept 6A): the paper and the backing, recorded only, in a fold under the caliber and distance, closed at first.
    private readonly ComboBox paper = new() { ItemsSource = TargetMaterial.Papers, PlaceholderText = "not said", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, MinHeight = Screens.Touch };
    private readonly ComboBox backing = new() { ItemsSource = TargetMaterial.Backings, PlaceholderText = "not said", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, MinHeight = Screens.Touch };
    private readonly CheckBox rememberMaterial = new() { Content = TargetMaterial.Remember, MinHeight = Screens.Touch };
    private readonly Control start;

    /// <summary>The Capture page made last, for a scenario, which types the run's caliber into it (entry 376 item B3).</summary>
    internal static CapturePage? Latest { get; private set; }

    public CapturePage()
    {
        Latest = this;
        // The id is on the box itself, where a script types, not on the panel round it with its clear button.
        calibre.Box.Id("capture-caliber");
        // Entry 258: a picture shared into GroupLab from another application is read as a chosen one; entry 292 section 1.3, several at
        // once are a set, one per sheet.
        SharedPicture = photos =>
        {
            Shell.Current?.Show(Shell.Place.Capture);
            // Entry 376 item B3: a picture shared in is read only once its caliber is chosen, like any other.
            AskFirst(() => _ = Opened(photos));
        };
#if GROUPLAB_DEV
        TestPicture = file => _ = Picked(file);
        TestCamera = manual =>
        {
            Shell.Current?.Show(Shell.Place.Capture);
            Phone.Settings.SaveCaptureManual(manual);
            Camera();
        };
#endif
        // Entry 312 section 6: a later visit to Capture looks again whether the camera has been allowed since the line was shown.
        AttachedToVisualTree += (_, _) => WaitForCamera();
        DetachedFromVisualTree += (_, _) =>
        {
            cameraWait?.Stop();
            cameraWait = null;
        };
        var units = Phone.Settings.LoadUnits();
        // Entry 376 item B3, Alan: "I have used the wrong caliber many times because it was already filled in." The caliber starts empty for
        // every new target; the ones used recently are offered as one-tap choices when it is asked for, none chosen for the person.
        // Entry 468 section 2.2: a fixed distance where one is chosen in Shooting defaults, else the last one used.
        var inches = Phone.Settings.LoadNewTargetDistance() ?? Phone.Settings.LoadShotSetup().DistanceInches;
        calibre.Text = "";
        distances = new RecentDistances(distance, "capture-recent-distance");
        // Suggestion 83 and entry 353: under Change the recent rows step aside while the keyboard is up, as the bar along the bottom does, so
        // Take a picture and Done stay above it; they come back as it goes. The question's sheet scrolls, so there they stay.
        void Keyboard(bool up)
        {
            if (Asking)
            {
                return;
            }

            if (up)
            {
                calibre.HideRecent();
                distances.IsVisible = false;
            }
            else
            {
                OfferRecent();
            }
        }

        AttachedToVisualTree += (_, _) => Shell.KeyboardChanged += Keyboard;
        DetachedFromVisualTree += (_, _) => Shell.KeyboardChanged -= Keyboard;
        // Suggestion 83: a recent caliber tapped in the question answers it, as its buttons always did; under Change it only fills the box.
        calibre.Picked += _ =>
        {
            if (Asking)
            {
                Continue();
            }
        };
        distance.PlaceholderText = $"Distance in {UnitSettings.Symbol(units.Distance)}";
        distance.Text = inches is { } d ? UnitSettings.DistanceFromInches(d, units.Distance).ToString("0.#", CultureInfo.CurrentCulture) : "";
        // Entry 309 section 1: Home A. The caliber and distance as one row, remembered, with Change opening the two fields beneath it.
        var material = Phone.Settings.LoadMaterial();
        paper.SelectedItem = material.Remember ? material.Paper : null;
        backing.SelectedItem = material.Remember ? material.Backing : null;
        rememberMaterial.IsChecked = material.Remember;
        void Keep() => Phone.Settings.SaveMaterial(rememberMaterial.IsChecked == true, paper.SelectedItem as string, backing.SelectedItem as string);
        paper.SelectionChanged += (_, _) => Keep();
        backing.SelectionChanged += (_, _) => Keep();
        rememberMaterial.IsCheckedChanged += (_, _) => Keep();
        var materialInside = new StackPanel
        {
            Spacing = 6,
            IsVisible = false,
            Children = { Screens.Dim(TargetMaterial.FoldLine), Screens.Line("Paper it was printed on"), paper, Screens.Line("What was behind it"), backing, rememberMaterial },
        };
        var materialToggle = Screens.Choice(TargetMaterial.FoldTitle + " \u25B8", () => { }).Id("capture-material");
        materialToggle.Click += (_, _) =>
        {
            materialInside.IsVisible = !materialInside.IsVisible;
            materialToggle.Content = TargetMaterial.FoldTitle + (materialInside.IsVisible ? " \u25BE" : " \u25B8");
        };
        setupFields = Screens.Card(calibre, distance, distances, materialToggle, materialInside);
        setupFields.IsVisible = false;
        change.Click += (_, _) =>
        {
            if (setupFields.IsVisible && Setup() is null)
            {
                return;
            }

            setupFields.IsVisible = !setupFields.IsVisible;
            if (setupFields.IsVisible)
            {
                OfferRecent();
            }

            Summarize();
        };
        var setupRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        var said = new StackPanel { Spacing = 2, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Children = { Screens.Dim("Caliber and distance"), setupSummary } };
        Grid.SetColumn(change, 1);
        setupRow.Children.Add(said);
        setupRow.Children.Add(change);
        Summarize();

        var choose = Screens.Choice("Choose a photo", () => _ = ChooseFirst(PhotoSource.Photos)).Id("capture-choose-photo");
        var print = Screens.Choice("Print a target", () => Shell.Current?.Show(Shell.Place.Targets)).Id("capture-print-target");
        var pair = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, Children = { choose, print } };
        Grid.SetColumn(print, 1);

        // Entry 292 sections 1.2 and 258: the other ways a picture comes in, kept one tap away under the two.
        var others = new WrapPanel
        {
            Children =
            {
                Link("From another app", () => _ = ChooseFirst(PhotoSource.OtherApp)),
                Link("Paste a picture", () => AskFirst(() => _ = Paste())),
            },
        };

        // Entry 233 and entry 271 section 4: the two things a good picture still needs, which the camera's live checks do not look for.
        var tips = MoreFold.Make(Phone.Settings, "capture.tips",
        [
            // Entry 321 section 5: both ways of holding the phone, since the level turns green in either.
            Screens.Dim("Lay the sheet flat on a table and hold the phone over it, or leave it on the backer and hold the phone upright, straight on to it. The word under the camera's level says which, and the level turns green in either when you are square to the sheet."),
            Screens.Dim("Shade the whole sheet or none of it: a shadow across part of it can hide a hole. Hold it down outside the printed area, because torn tape can look like one."),
            Screens.Dim(DetectionAdvice.OncePerPrinter + (Phone.Settings.LoadChosenPrinter() is { } printer
                ? string.Create(CultureInfo.CurrentCulture, $" Photographs are corrected for {printer.Name}'s {printer.Scale * 100:0.0} percent.")
                : "")),
        ], Screens.Touch);

        // Entry 313 section 1.1: a canceled picture, kept to read again or to choose its sheet.
        keptCard = Screens.Card(
            Screens.Line("Reading the last picture was stopped. It is kept until you take another."),
            Screens.Primary("Read it again", ReadKeptAgain),
            Screens.Choice("Choose which sheet it is", () => _ = ChooseKeptSheet()),
            Screens.Choice("Forget it", Forget));
        keptCard.IsVisible = false;

        var gettingStarted = Screens.Row("Getting started on your phone", "Print, shoot, photograph, read.", () => Phone.Platform.OpenAddress(GettingStartedAddress));
        var logo = new GroupLab.App.BrandMark { Lockup = true, Height = LogoLeast, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Margin = new Avalonia.Thickness(0, 8, 0, 0) };
        start = Screens.Page(new StackPanel
        {
            Spacing = 12,
            Children =
            {
                logo,
                Screens.Line("Photograph a target and read your group. On a GroupLab sheet, the scale and every hole are found for you."),
                keptCard,
                Screens.Card(setupRow, setupFields),
                Screens.Primary("Take a picture", () => AskFirst(Camera)).Id("capture-take-picture"),
                pair,
                others,
                status,
                Screens.Card(gettingStarted, Screens.Dim("Tips for a good picture"), tips),
                Link("grouplab.org", () => Phone.Platform.OpenAddress("https://grouplab.org/"), "GroupLab's website, grouplab.org"),
                Screens.Quiet($"Free and open source · GPL-3.0 · {AppInfo.Words}"),
            },
        });

        // The question for a first caliber, in a sheet over the page (entry 309 section 1.2).
        ask = Screens.Card(
            Screens.Heading("Which caliber are you shooting?"),
            askPicture.Id("capture-ask-picture"),
            Screens.Dim("GroupLab asks for every new target, so the caliber is never left over from the last one. The distance may stay empty if you do not know it; both can be changed on the result."),
            askFields,
            askSaid,
            Screens.Primary("Continue", Continue).Id("capture-ask-continue"),
            Screens.Choice("Cancel", () => CloseAsk(false)).Id("capture-ask-cancel"));
        // Entry 328 section 1: the sheet scrolls in whatever room the keyboard leaves, so its field and Continue can always be reached.
        var askInside = ask.Child;
        ask.Child = null;
        ask.Child = new ScrollViewer { Content = askInside, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        ask.IsVisible = false;
        ask.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom;
        ask.Margin = new Avalonia.Thickness(Tokens.Space12);
        // Report 87, Alan's answer A: the page under the question dimmed, and a tap on it taken and doing nothing, so Continue and Cancel
        // are the only ways out; the card keeps its place at the bottom, above the keyboard when typing.
        ask.Classes.Add(PhoneStyles.Question);
        askBackdrop.Background = new Avalonia.Media.SolidColorBrush(Tokens.Scrim);
        askBackdrop[!IsVisibleProperty] = ask[!IsVisibleProperty];
        askBackdrop.Id("capture-ask-backdrop");
        home = new Grid { Children = { start, askBackdrop, ask } };
        Content = home;
        start.LayoutUpdated += (_, _) => FitLogo(logo, (ScrollViewer)start);
    }

    /// <summary>The logo's smallest height, the one it always had.</summary>
    private const double LogoLeast = 36;

    /// <summary>
    /// Entry 376 item B10: the logo as wide as the screen, or as large as fits without the page scrolling, whichever is smaller, and never
    /// smaller than it was. Changed only when it would move by more than a pixel, so a layout pass cannot chase itself.
    /// </summary>
    internal static double FitLogo(GroupLab.App.BrandMark logo, ScrollViewer page)
    {
        var box = logo.Art.ViewBox;
        double across = (page.Viewport.Width > 0 ? page.Viewport.Width : page.Bounds.Width) - 32;
        if (across <= 0 || box.Width <= 0 || page.Viewport.Height <= 0)
        {
            return logo.Height;
        }

        double fullWidth = across * box.Height / box.Width;
        double room = page.Viewport.Height - (page.Extent.Height - logo.Bounds.Height);
        double wanted = Math.Max(LogoLeast, Math.Min(fullWidth, room));
        if (Math.Abs(wanted - logo.Height) > 1)
        {
            logo.Height = wanted;
        }

        return logo.Height;
    }

    /// <summary>The start with the question sheet over it.</summary>
    private readonly Grid home;

    /// <summary>Report 87: the dimming between the start and the question, which takes every tap that misses the card.</summary>
    private readonly Border askBackdrop = new();

    private static Button Link(string words, Action chosen, string? spoken = null)
    {
        var link = new Button { Content = words, MinHeight = Screens.Touch, Margin = new Avalonia.Thickness(0, 0, 16, 0), Classes = { GroupLab.App.Theme.AppStyles.Link } };

        // Entry 461 section 2.1: VoiceOver's audit takes an address alone for a name nobody can say; the link says what it opens.
        if (spoken is not null)
        {
            Avalonia.Automation.AutomationProperties.SetName(link, spoken);
        }

        link.Click += (_, _) => chosen();
        return link;
    }

    /// <summary>The caliber and distance row as it reads: "6 ARC, 100 yd", with "distance not known" and "no caliber yet" where empty.</summary>
    private void Summarize()
    {
        string c = string.IsNullOrWhiteSpace(calibre.Text) ? "No caliber yet" : calibre.Text.Trim();
        string d = string.IsNullOrWhiteSpace(distance.Text) ? "distance not known" : $"{distance.Text.Trim()} {UnitSettings.Symbol(Phone.Settings.LoadUnits().Distance)}";
        setupSummary.Text = $"{c}, {d}";
        change.Content = setupFields.IsVisible ? "Done" : "Change";
    }

    /// <summary>The caliber as typed for this target, for the tests, which type it as a person would.</summary>
    internal string TypedCalibre
    {
        get => calibre.Text ?? "";
        set
        {
            calibre.Text = value;
            Summarize();
        }
    }

    /// <summary>Whether a caliber has been set for this target, on this page; never filled in from the last one (entry 376 item B3).</summary>
    private bool HasCalibre() => !string.IsNullOrWhiteSpace(calibre.Text);

    /// <summary>
    /// The recent calibers and distances offered again, as kept now: one-tap choices under each box, in the question, where a caliber's
    /// tap fills the box and goes on (entry 376 item B3), and under Change, where it only fills it (suggestion 83).
    /// </summary>
    private void OfferRecent()
    {
        calibre.OfferRecent();
        distances.Offer();
    }

    /// <summary>Entry 309 section 1.2: straight on where a caliber is set; otherwise the question first, then straight on.</summary>
    internal void AskFirst(Action then) => AskFirst(then, null, null);

    /// <summary>
    /// Suggestion 73: the same, about a photo already chosen, shown in the sheet; <paramref name="dropped"/> runs where the question is
    /// cancelled instead, to delete the photo's copy.
    /// </summary>
    private void AskFirst(Action then, string? picture, Action? dropped)
    {
        if (HasCalibre())
        {
            then();
            return;
        }

        afterAsk = then;
        droppedAsk = dropped;
        ShowAskPicture(picture);
        OfferRecent();
        Move(askFields);
        // Entry 432: the question sits on the start, so where a result is showing, as when a second picture is shared or opened into
        // GroupLab after the first was read, the start comes back first; otherwise the question was raised where nobody could see it and
        // the picture was never read. The result stays open in its tab and the bar's Result button returns to it.
        if (!home.GetLogicalAncestors().Contains(this))
        {
            ShowStart();
        }

        ask.IsVisible = true;
        DiagnosticLog.Info("capture.ask", ("calibre", false));
    }

    /// <summary>Whether the question for a first caliber is showing, for the tests.</summary>
    internal bool Asking => ask.IsVisible;

    /// <summary>
    /// Entry 525 section 1.1: the question closed as Cancel closes it, where it is open, with what it was going to do dropped and the
    /// caliber and distance back on the page: for the guided demo, which goes on with its own sample instead.
    /// </summary>
    internal void PutQuestionAway()
    {
        if (Asking)
        {
            CloseAsk(false);
        }
    }

    private void Continue()
    {
        if (!HasCalibre())
        {
            askSaid.Text = "Type the caliber, for example 6.5 Creedmoor or .308.";
            return;
        }

        if (Setup() is null)
        {
            // Why the caliber could not be read, said in the sheet, where it is being typed.
            askSaid.Text = status.Text;
            return;
        }

        askSaid.Text = "";

        CloseAsk(true);
    }

    private void CloseAsk(bool goOn)
    {
        ask.IsVisible = false;
        Move((Panel)setupFields.Child!);
        Summarize();
        var then = afterAsk;
        var dropped = droppedAsk;
        afterAsk = null;
        droppedAsk = null;
        ShowAskPicture(null);
        if (!goOn)
        {
            dropped?.Invoke();
        }

        if (goOn)
        {
            // Entry 525 section 1.3: answered to read the person's own picture, so a guided demo under way ends first, before the
            // picture is chosen, keeping nothing of its own.
            home.GetVisualAncestors().OfType<Shell>().FirstOrDefault()?.Demo.QuestionAnswered();
            then?.Invoke();
        }
    }

    /// <summary>The two fields, into the question sheet or back onto the page.</summary>
    private void Move(Panel to)
    {
        foreach (var field in new Control[] { calibre, distance, distances })
        {
            (field.Parent as Panel)?.Children.Remove(field);
            to.Children.Add(field);
        }
    }

    /// <summary>The caliber and distance as typed, remembered for the next target; null where the caliber cannot be read, with why.</summary>
    private ShotSetup? Setup()
    {
        var units = Phone.Settings.LoadUnits();
        var chosen = Calibre.Parse(calibre.Text, out string? why);
        if (why is not null)
        {
            status.Text = why;
            return null;
        }

        double? inches = double.TryParse(distance.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) && value > 0
            ? UnitSettings.DistanceToInches(value, units.Distance)
            : null;
        Phone.Settings.SaveShotSetup(calibre.Text, inches);
        var setup = new ShotSetup(chosen, inches, paper.SelectedItem as string, backing.SelectedItem as string);

        // Entry 407 section 6: without "Remember these", the paper and backing are this sheet's only.
        if (rememberMaterial.IsChecked != true)
        {
            paper.SelectedItem = null;
            backing.SelectedItem = null;
        }

        return setup;
    }

    /// <summary>The last result on this tab, which the Result button returns to (entry 281 section 1.3).</summary>
    private Control? lastResult;

    /// <summary>
    /// Entry 281 section 1.3: Capture and the result as two tabs always in view above the page, so the camera and the last result are
    /// each one press away and the result never hides the way back to the camera behind a scroll. The page under them scrolls on its own.
    /// </summary>
    private DockPanel WithBar(Control page, bool onResult)
    {
        if (page.Parent is Panel old)
        {
            old.Children.Remove(page);
        }

        // Entry 376 item B9: "Capture", and it goes back to the start of the tab, where the camera, a photo or a scan is chosen, rather
        // than straight into the camera.
        var camera = Screens.Choice("Capture", ShowStart).Id("capture-show-camera");
        var result = Screens.Choice("Result", () =>
        {
            if (lastResult is { } shown)
            {
                Content = WithBar(shown, true);
            }
        }).Id("capture-show-result");
        // Issues 90 and 91: drawn as tabs, since the one showing in the main button's color read as something to press. Entry 291 section 2.3
        // still holds: it looks selected, and is never greyed out as if it could not be pressed.
        result.IsEnabled = lastResult is not null;
        camera.Classes.Add(PhoneStyles.Tab);
        result.Classes.Add(PhoneStyles.Tab);
        (onResult ? result : camera).Classes.Add(PhoneStyles.On);
        Avalonia.Automation.AutomationProperties.SetHelpText(onResult ? result : camera, "Showing now");
        var tabs = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        Grid.SetColumn(result, 1);
        tabs.Children.Add(camera);
        tabs.Children.Add(result);
        var bar = new Border { Child = tabs, Margin = new Avalonia.Thickness(12, 4, 12, 4), Classes = { PhoneStyles.TabBar } };
        var dock = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        dock.Children.Add(bar);
        dock.Children.Add(page);
        return dock;
    }

    /// <summary>The start of the tab, with the two buttons above it once there is a result to go back to.</summary>
    internal void ShowStart()
    {
        if (lastResult is not null)
        {
            Content = WithBar(home, false);
            return;
        }

        // Error report 26: the start can still be inside the bar's panel from while a result was open, as it is when the last open target
        // is closed from the sheet, and a control shown alone must first leave the panel it was in.
        if (home.Parent is Panel old)
        {
            old.Children.Remove(home);
        }

        Content = home;
    }

    /// <summary>
    /// An open target switched to (several targets open at once, Alan 2026-10-07): shown as it was left, and now the one the Result button
    /// returns to. The caliber typed for the next target stays.
    /// </summary>
    internal void ShowOpen(ResultView view)
    {
        lastResult = view;
        Content = WithBar(Screens.Detach(view), true);
    }

    /// <summary>A target closed: the Result button no longer returns to it.</summary>
    internal void Closed(Control view)
    {
        if (ReferenceEquals(lastResult, view))
        {
            lastResult = null;
        }
    }

    /// <summary>A result shown, and kept as the one the Result button returns to.</summary>
    internal void ShowResult(Control result)
    {
        if (result is ResultView view)
        {
            Shell.Current?.OpenTarget(view, Shell.Place.Capture);
        }

        lastResult = result;
        // Entry 376 item B3: this target has its caliber; the next one is asked again.
        calibre.Text = "";
        Summarize();
        Content = WithBar(result, true);
        DiagnosticLog.Info("camera.shutter", ("step", "shown")); // entry 283: the last step, timed by the log's own clock
    }

    private void Camera()
    {
        if (Setup() is not { } setup)
        {
            return;
        }

        if (!Phone.Platform.CameraAllowed())
        {
            status.Text = CameraWords;
            WaitForCamera();
            return;
        }

        // Entry 260, Capture B: the camera fills the screen and the bar along the bottom is hidden while it does; Back, Android's back and
        // leaving for a photograph all bring them back.
        Shell.Current?.Immersive(true);
        Content = Phone.Platform.Camera((path, torch) => _ = Analyze(path, setup, torch), () => CloseCamera(), () =>
        {
            CloseCamera();
            _ = ChooseFirst(PhotoSource.Photos);
        }, lastResult is null ? null : () =>
        {
            CloseCamera();
            if (lastResult is { } shown)
            {
                Content = WithBar(shown, true);
            }
        });
    }

    /// <summary>The line asking for the camera, entry 311 item 1.</summary>
    internal const string CameraWords = "GroupLab needs the camera to take the picture. Allow it, then press Take a picture again.";

    private DispatcherTimer? cameraWait;

    /// <summary>
    /// Entry 312 section 6: the line asking for the camera stayed under the buttons after Alan had allowed it. It goes once the camera is
    /// allowed, looked at every second while Capture shows and again whenever Capture is shown, and only then.
    /// </summary>
    internal void WaitForCamera()
    {
        if (status.Text != CameraWords || Phone.Platform.CameraGranted())
        {
            if (status.Text == CameraWords)
            {
                status.Text = "";
            }

            cameraWait?.Stop();
            cameraWait = null;
            return;
        }

        if (cameraWait is null && VisualRoot is not null)
        {
            cameraWait = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => WaitForCamera());
            cameraWait.Start();
        }
    }

    /// <summary>Whether the camera is showing; closes it and returns to the start where it was.</summary>
    /// <summary>Entry 472 section 1: back on the picture's check, to the start; false where the check is not showing.</summary>
    internal bool LeaveCheck()
    {
        if (Content is not FeedbackView)
        {
            return false;
        }

        ShowStart();
        return true;
    }

    internal bool CloseCamera()
    {
        if (!Phone.Platform.IsCamera(Content))
        {
            return false;
        }

        Shell.Current?.Immersive(false);
        ShowStart();
        return true;
    }

#if GROUPLAB_DEV
    /// <summary>
    /// Entry 246, GroupLab Dev only: a picture in the application's own files, named by a test over adb, read exactly as a chosen photograph
    /// is, so a device can be measured without the system's picker, which would show the owner's own pictures.
    /// </summary>
    internal static Action<string>? TestPicture { get; private set; }

    /// <summary>Entry 260, GroupLab Dev only: opens the camera, in Manual where asked, for the device check.</summary>
    internal static Action<bool>? TestCamera { get; private set; }

    private async Task Picked(string file)
    {
        // A scenario names its caliber once for the whole run (Scenario's "caliber"); a person is asked for every target (entry 376 item B3).
        if (!HasCalibre() && Phone.Settings.LoadShotSetup().Calibre is { Length: > 0 } scripted)
        {
            calibre.Text = scripted;
        }

        if (Setup() is not { } setup || !File.Exists(file))
        {
            DiagnosticLog.Info("phone.test.picture", ("found", File.Exists(file)));
            return;
        }

        string copy = Path.Combine(Phone.Platform.CacheFolder, "chosen" + Path.GetExtension(file));
        File.Copy(file, copy, overwrite: true);
        await Analyze(copy, setup);
    }
#endif

    /// <summary>Entry 258: set by the Capture page, for pictures shared into GroupLab from another application or opened with it.</summary>
    internal static Action<IReadOnlyList<PhotoHandle>>? SharedPicture { get; private set; }

    /// <summary>
    /// Pictures that arrived from another application, fetched with a progress line (entry 292 section 1.4) and read as chosen photographs
    /// with the caliber and distance as typed.
    /// </summary>
    private async Task Opened(IReadOnlyList<PhotoHandle> photos)
    {
        if (Setup() is not { } setup)
        {
            return;
        }

        await AnalyzeAll(await PhotoPages.Read(this, photos, "shared", words => status.Text = words), setup);
    }

    /// <summary>
    /// Entry 258: a picture copied in another application, pasted, the phone's version of pasting an image into the desktop's window. The
    /// clipboard holds its content address; the picture is copied into the cache and read as a chosen one.
    /// </summary>
    private async Task Paste()
    {
        if (Setup() is not { } setup)
        {
            return;
        }

        if (await Phone.Platform.PastePicture(Phone.Platform.CacheFolder) is not { } copy)
        {
            status.Text = "There is no picture to paste. Copy one in another app first, then press Paste a picture.";
            return;
        }

        DiagnosticLog.Info("phone.paste", ("type", Path.GetExtension(copy)));
        await Analyze(copy, setup);
    }

    /// <summary>
    /// Entry 292 section 1.1: Choose a photograph opens the system photo picker, or the apps that offer pictures where there is none.
    /// Suggestion 73 (Alan's yes, 2026-12-10): the picker comes first, and where no caliber is set the question follows with the chosen
    /// photo shown, so the caliber is still given before its holes are found. Cancel there deletes the photo's copy.
    /// </summary>
    private async Task ChooseFirst(PhotoSource source)
    {
        // A caliber or distance already typed that cannot be read is said before the picker, as before.
        if (HasCalibre() && Setup() is null)
        {
            return;
        }

        // The picker hands a content address, not a path; the picture is copied into the cache, analyzed, and the copy deleted.
        status.Text = "";
        var photos = await PhotoPages.Pick(this, source, "chosen", words => status.Text = words);
        if (photos.Count == 0)
        {
            return;
        }

        AskFirst(() => _ = ReadChosen(photos), photos[0].Path, () => PhotoPages.Forget(photos));
    }

    private async Task ReadChosen(IReadOnlyList<PickedPhoto> photos)
    {
        if (Setup() is not { } setup)
        {
            PhotoPages.Forget(photos);
            return;
        }

        await AnalyzeAll(photos, setup);
    }

    /// <summary>Suggestion 73: the chosen photo in the question's sheet, made small as it is read, or nothing where it cannot be shown.</summary>
    private void ShowAskPicture(string? path)
    {
        var old = askPicture.Source as IDisposable;
        askPicture.Source = null;
        askPicture.IsVisible = false;
        old?.Dispose();
        if (path is null || !File.Exists(path))
        {
            return;
        }

        try
        {
            using var stream = File.OpenRead(path);
            askPicture.Source = Avalonia.Media.Imaging.Bitmap.DecodeToWidth(stream, 480);
            askPicture.IsVisible = true;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // A photo the phone cannot draw small, such as a HEIC where the drawing library has no decoder for it, is still read: the
            // question only goes without its picture.
            DiagnosticLog.Info("capture.ask.picture", ("shown", false), ("type", Path.GetExtension(path)));
        }
    }

    /// <summary>Whether the question's sheet is showing the chosen photo, for the tests.</summary>
    internal bool AskShowsPicture => askPicture.IsVisible;

    /// <summary>
    /// Entry 292 section 1.3: several pictures at once, each read and saved in turn. Entry 423 section 5: where every one is a sheet of one
    /// set, they open together as the set's checklist with the pooled group showing; otherwise the last one's result is shown, as before.
    /// A reduced copy is said to be one before it is read (section 1.4).
    /// </summary>
    private async Task AnalyzeAll(IReadOnlyList<PickedPhoto> photos, ShotSetup setup)
    {
        var read = new List<PhoneResult>();
        for (int i = 0; i < photos.Count; i++)
        {
            if (photos[i].Reduced is { } words && !await PhotoPages.UseReduced(this, words))
            {
                PhotoPages.Forget(photos.Skip(i));
                status.Text = "Share the photo into GroupLab from the app that keeps it, or download it to the phone and choose it again.";
                return;
            }

            if (photos.Count == 1)
            {
                await Analyze(photos[i].Path, setup);
                return;
            }

            var (go, result) = await ReadAhead(photos[i].Path, setup, i, photos.Count);
            if (!go)
            {
                PhotoPages.Forget(photos.Skip(i + 1));
                return;
            }

            if (result is not null)
            {
                read.Add(result);
            }
        }

        var units = Phone.Settings.LoadUnits();
        if (read.Count == photos.Count && SetPage.OneSet(read) is { } set)
        {
            string? date = read[0].SessionId is { } id ? PhoneAnalysis.Store().Get(id)?.ShotDate : null;
            DiagnosticLog.Info("phone.set.together", ("sheets", read.Count));
            Content = new SetPage(set, date, units, Camera, ShowStart, openPooled: true);
            return;
        }

        // Entry 460 section 2: copies of one single-page design, asked about once; pooled, they open as one group, as on the computer.
        if (read.Count == photos.Count && Copies(read) is { } design && await PoolCopies(this, read.Count, design.Name))
        {
            var pooled = SetPool.CompositeOfPictures([.. read.Select(r => r.State)]);
            DiagnosticLog.Info("phone.copies.pooled", ("pictures", read.Count), ("shots", pooled.Shots.Count));
            // Entry 495: a pooled group, saved as a pool of these pictures' sessions, never as a session of its own.
            Content = new ResultView(new PhoneResult(pooled, null, null, null, Pooled: true, PoolSheets: [.. read.Select(r => r.SessionId).OfType<long>()],
                PoolChoices: GroupLab.Core.Records.SessionPools.Choices(pictures: true)), new ShotSetup(pooled.Calibre, pooled.ShotDistanceInches), units, ShowStart);
            return;
        }

        if (read.Count > 0)
        {
            Present(read[^1], setup, units);
        }
        else
        {
            ShowStart();
        }
    }

    /// <summary>Entry 460 section 2: the single-page design two or more pictures read together are all copies of, or null.</summary>
    internal static TargetDefinition? Copies(IReadOnlyList<PhoneResult> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return read.Count >= 2 && read[0].Definition is { } first && CopiesQuestion.SinglePage(first)
            && read.All(r => r.Definition?.Name == first.Name && r.State.SetSheet is null) ? first : null;
    }

    /// <summary>Entry 460 section 2: the question, as the computer asks it; true for "Pool as one group".</summary>
    internal static Task<bool> PoolCopies(ContentControl host, int n, string design)
    {
        var answer = new TaskCompletionSource<bool>();
        object? before = host.Content;
        void Answer(bool pool)
        {
            host.Content = before;
            DiagnosticLog.Info("phone.copies.asked", ("pool", pool));
            answer.TrySetResult(pool);
        }

        host.Content = Screens.Page(new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Screens.Title(CopiesQuestion.Title(n)),
                Screens.Line(CopiesQuestion.Body(n, design)),
                Screens.Primary(CopiesQuestion.Pool, () => Answer(true)).Id("copies-pool"),
                Screens.Choice(CopiesQuestion.Keep, () => Answer(false)).Id("copies-keep"),
            },
        });
        return answer.Task;
    }

    /// <summary>One sheet of several read and saved without showing its result, with its own progress and Cancel; false where canceled.</summary>
    private async Task<(bool Go, PhoneResult? Result)> ReadAhead(string photo, ShotSetup setup, int index, int count)
    {
        // Entry 313 section 1: a Cancel that always works and a time limit, as for one picture.
        var reading = new Reading("phone.set.read");
        var (page, line, stop) = Screens.Progress(string.Create(CultureInfo.CurrentCulture, $"Reading sheet {index + 1} of {count}"));
        stop.Click += (_, _) =>
        {
            reading.Stop();
            line.Text = "Canceling…";
        };
        var before = Content;
        Content = DiagnosticsOverlay.Over(page, () => reading.Elapsed);
        var units = Phone.Settings.LoadUnits();
        ReadOutcome<PhoneResult> outcome;
        using (Phone.Platform.KeepRunning("Reading the sheet"))
        {
            outcome = await reading.Run(token => PhoneAnalysis.Run(photo, setup, units, Phone.Survey, token, words => Said(reading, line, words)), Reading.Limit, Late);
        }

        Delete(photo);
        switch (outcome.End)
        {
            case ReadEnd.Canceled:
                Content = before;
                return (false, null);
            case ReadEnd.Done:
                DiagnosticLog.Info("phone.set.read", ("sheet", index + 1), ("of", count), ("found", outcome.Value!.Definition is not null));
                return (true, outcome.Value);
            default:
                // Timed out or failed, which the log has: the set goes on with its next sheet, as it did after an error.
                DiagnosticLog.Info("phone.set.read", ("sheet", index + 1), ("of", count), ("ended", outcome.End));
                return (true, null);
        }
    }

    /// <summary>A reading's progress line, left saying "Canceling…" once Cancel is pressed.</summary>
    private static void Said(Reading reading, TextBlock line, string words) => Dispatcher.UIThread.Post(() =>
    {
        if (!reading.Stopping)
        {
            line.Text = words;
        }
    });

    /// <summary>A result that arrived after its reading was stopped: nobody will see it, so its session and working copy go.</summary>
    private static void Late(PhoneResult? late)
    {
        if (late is null)
        {
            return;
        }

        if (late.SessionId is { } id)
        {
            PhoneAnalysis.Store().Delete(id);
        }

        PhoneAnalysis.Discard(late.Image);
    }

    /// <summary>A picture deleted, where nothing else still has it open.</summary>
    private static void Delete(string photo)
    {
        try
        {
            File.Delete(photo);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            DiagnosticLog.Info("phone.photo.delete", ("error", e.GetType().Name));
        }
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 313 section 1.1: the picture whose reading was canceled, kept on the start with a line saying so, to
    /// read again or to choose its sheet, until another picture is taken or it is forgotten.
    /// </summary>
    private sealed record KeptPicture(string Path, bool Torch);

    private KeptPicture? kept;

    /// <summary>The kept picture's card on the start; hidden while there is none.</summary>
    private readonly Border keptCard;

    /// <summary>Whether a canceled picture is being kept, for the tests and the self-test.</summary>
    internal bool KeepingPicture => kept is not null;

    /// <summary>Whether the start of the tab is what shows, with or without the two buttons above it.</summary>
    internal bool AtStart => ReferenceEquals(Content, home) || (Content is DockPanel dock && dock.Children.Contains(home));

    private void Keep(string photo, bool torch)
    {
        Forget();
        kept = new KeptPicture(photo, torch);
        keptCard.IsVisible = true;
    }

    /// <summary>The kept picture let go of, and deleted.</summary>
    private void Forget()
    {
        if (kept is { } old)
        {
            Delete(old.Path);
        }

        kept = null;
        keptCard.IsVisible = false;
    }

    /// <summary>The kept picture read again from the start, with the caliber and distance as they are now.</summary>
    private void ReadKeptAgain()
    {
        if (kept is not { } picture || Setup() is not { } setup)
        {
            return;
        }

        kept = null;
        keptCard.IsVisible = false;
        _ = Analyze(picture.Path, setup, picture.Torch);
    }

    /// <summary>The kept picture offered with the sheets to choose from, its codes not read again (entry 313 section 1.2).</summary>
    private async Task ChooseKeptSheet()
    {
        if (kept is not { } picture || Setup() is not { } setup)
        {
            return;
        }

        kept = null;
        keptCard.IsVisible = false;
        await Unread(picture.Path, picture.Torch, setup, "Choose which sheet it is.");
    }

    /// <summary>A picture prepared without reading its codes and shown with the sheets to choose from and <paramref name="said"/>.</summary>
    private async Task Unread(string photo, bool torch, ShotSetup setup, string said)
    {
        var reading = new Reading("phone.unread");
        var (page, _, stop) = Screens.Progress("Getting the picture ready");
        stop.Click += (_, _) => reading.Stop();
        Content = DiagnosticsOverlay.Over(page, () => reading.Elapsed);
        var units = Phone.Settings.LoadUnits();
        var outcome = await reading.Run(_ => PhoneAnalysis.Unread(photo, said), Reading.Limit, Late);
        if (outcome.End is ReadEnd.Canceled or ReadEnd.TimedOut)
        {
            Keep(photo, torch);
            ShowStart();
            return;
        }

        Delete(photo);
        var result = outcome.Value ?? new PhoneResult(MarkingState.Empty, null, "The picture could not be read: " + outcome.Error?.Message, null);
        ShowResult(new ResultView(result, setup, units, ShowStart));
    }

    private async Task Analyze(string photo, ShotSetup setup, bool torch = false)
    {
        // A new picture replaces a kept one; reading the kept one again is this picture.
        if (kept is { } old && old.Path != photo)
        {
            Forget();
        }

        // Entry 313 section 1: Cancel always works, at once, from any stage, and a reading has a time limit. The reading runs on a pool
        // thread; Cancel returns to the start with the picture kept and leaves the reading to stop at its next check.
        var reading = new Reading("phone.detect");
        var (page, line, stop) = Screens.Progress("Reading the sheet");
        stop.Click += (_, _) =>
        {
            reading.Stop();
            line.Text = "Canceling…";
        };
        Shell.Current?.Immersive(false);
        // Entry 315 section 4: with Show diagnostics on the camera on, the stage, the time, the memory and the heat over the page.
        Content = DiagnosticsOverlay.Over(page, () => reading.Elapsed);
        var units = Phone.Settings.LoadUnits();
        string? onCodes = GroupLab.Core.Trace.StageWords.During("S0.identify");
        bool readingCodes = false;
        ReadOutcome<PhoneResult> outcome;
        using (Phone.Platform.KeepRunning("Reading the sheet"))
        {
            outcome = await reading.Run(token => PhoneAnalysis.Run(photo, setup, units, Phone.Survey, token, words =>
            {
                readingCodes = words == onCodes;
                Said(reading, line, words);
            }, torch), Reading.Limit, Late);
        }

        PhoneResult result;
        switch (outcome.End)
        {
            case ReadEnd.Canceled:
                // Entry 243 section 3.2 kept nothing from a canceled reading; entry 313 section 1.1 keeps the picture, to read again or to
                // choose its sheet. The working copy goes with the reading when it stops.
                DiagnosticLog.Info("phone.detect.cancel", ("ms", (long)outcome.Took.TotalMilliseconds));
                Keep(photo, torch);
                ShowStart();
                return;
            case ReadEnd.TimedOut:
                // Entry 313 section 1.2: stopped, and said what was tried, with the sheets to choose from.
                await Unread(photo, torch, setup, readingCodes
                    ? "The codes could not be read in time. Try again closer, or choose the sheet."
                    : "The picture could not be read in time. Try again closer and in even light, or choose the sheet.");
                return;
            case ReadEnd.Failed:
                // Every error ends the reading with a message; the log and the error report have where it happened.
                result = new PhoneResult(MarkingState.Empty, null, "The picture could not be analyzed: " + outcome.Error!.Message, null);
                break;
            default:
                result = outcome.Value!;
                break;
        }

        // The photograph itself is never kept: the session keeps its working copy.
        Delete(photo);
        Present(result, setup, units);
    }

    /// <summary>A reading's result shown, after the picture's check where it has one; one picture's, or the last of several.</summary>
    private void Present(PhoneResult result, ShotSetup setup, UnitSettings units)
    {
        // Entry 260, Feedback B: every picture is checked before its result, taken or chosen; taking it again forgets this one.
        void Show() => ShowResult(new ResultView(result, setup, units, ShowStart));
        DiagnosticLog.Info("camera.shutter", ("step", "analyzed"));
        Dispatcher.UIThread.Post(() => Content = result.Check is { } check
            ? new FeedbackView(check, result.Image?.Path, Show, () =>
            {
                if (result.SessionId is { } id)
                {
                    PhoneAnalysis.Store().Delete(id);
                }

                PhoneAnalysis.Discard(result.Image);
                DiagnosticLog.Info("phone.retake", ("score", check.Score));
                Camera();
            }, result.State.ViewQuarterTurns, result.Image is { } image ? () => _ = ByHand(check, image) : null)
            : WithResult(new ResultView(result, setup, units, ShowStart)));

        // Alan, 2026-12-12: Mark it by hand straight from the Retake card; Back comes back to the card. A session saved for a picture
        // GroupLab could not measure is forgotten, as taking it again forgets it.
        async Task ByHand(GroupLab.Core.Capture.PictureVerdict check, WorkingImage image)
        {
            var card = Content;
            DiagnosticLog.Info("phone.by-hand", ("from", "retake"), ("score", check.Score));
            Content = await MarkingAPage.ByHand(image.Path, image.Metadata.Orientation, setup, units, marked =>
            {
                if (result.SessionId is { } id)
                {
                    PhoneAnalysis.Store().Delete(id);
                }

                ShowResult(new ResultView(marked, setup, units, ShowStart));
            }, () => Content = card);
        }

        Control WithResult(ResultView view)
        {
            DiagnosticLog.Info("camera.shutter", ("step", "shown"));
            Shell.Current?.OpenTarget(view, Shell.Place.Capture);
            lastResult = view;
            return WithBar(view, true);
        }
    }
}
