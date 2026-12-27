using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GroupLab.App;
using GroupLab.App.Diagnostics;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using Marks = GroupLab.App.Theme.Marks;

namespace GroupLab.Mobile;

/// <summary>
/// Marking a target GroupLab did not print, on the phone, NOTES-FROM-PLANNING.md entry 279 section 2: Marking A as drawn on the phone parity
/// canvas, boards MarkA1 and MarkA2, and Alan's choice of entry 278 section 1. Three steps: the scale, the aim point, the holes. The picture
/// pans and pinches under a crosshair fixed at the middle of the screen, and one button sets the point under it and counts ("Set end 2 of
/// 2", "Add hole here (6)"), with Undo. Once the scale is known the crosshair's ring is the bullet's real size. Holes GroupLab found are
/// rings tagged with their bull's number; holes added here are rings with a dot; a wrong mark is removed by putting the crosshair on it, when the button
/// says so. "Done: measure N shots" makes the result; "Keep as a template" keeps the aim points for the next sheet of the same target.
/// Entry 318 section 2, in GroupLab Dev only: at the holes, "Find holes (Experimental)" proposes them from the scale, each a found hole to
/// keep or remove here and move in Fix holes; one the finder is unsure of is ringed in amber and asked about on the result.
/// </summary>
internal sealed class MarkingAPage : UserControl
{
    private enum Step
    {
        Scale,
        Aim,
        Holes,
    }

    /// <summary>How near the crosshair, in screen units, a mark must be for the button to offer to remove it.</summary>
    private const double Reach = 18;

    private readonly MarkingSession session = new();
    private readonly Viewer viewer;
    private readonly UnitSettings units;
    private readonly Action<PhoneResult> done;
    private readonly Action cancel;
    private readonly TextBlock title = Screens.Title("");
    private readonly TextBlock words = Screens.Line("");
    private readonly TextBox length = Screens.Numeric(new() { MinHeight = Screens.Touch });

    /// <summary>Alan's queue of 2026-12-13 item 1: a printed grid as the scale, how many squares apart the ends are and one square's size.</summary>
    private readonly TextBox squares = Screens.Numeric(new() { MinHeight = Screens.Touch }).Id("marking-grid-squares");
    private readonly TextBox squareSize = Screens.Numeric(new() { MinHeight = Screens.Touch }).Id("marking-grid-size");
    private readonly Button gridChoice = Screens.Choice(GridScale.Choice, () => { }).Id("marking-grid");
    private bool grid;
    private readonly Button main = Screens.Primary("", () => { });
    private readonly Button undo = Screens.Choice("Undo", () => { });
    private readonly Button next = Screens.Choice("", () => { });
    private readonly Button template = Screens.Choice("Keep as a template", () => { });
    private readonly Button findHoles = Screens.Choice(FindHoles.Label, () => { }).Id("marking-find-holes");

    /// <summary>Entry 341 section 2: under a store-bought target's printed size as the scale, the warning and the scale check.</summary>
    private readonly TextBlock storeWarning = Screens.Dim(GroupLab.Core.StoreTargets.StoreTargetMatch.Warning);

    /// <summary>
    /// Entry 481 part E (question 108): a flatbed scan's own stated resolution, offered at the scale with its number and never applied by
    /// itself (entry 130 section 4.1); null for a photograph or a file that states nothing believable.
    /// </summary>
    private readonly StatedScale? statedOffer;

    private readonly TextBlock statedSays = Screens.Dim("");

    private readonly Button statedUse = Screens.Choice("", () => { }).Id("marking-stated-scale");
    private readonly Button checkScale = Screens.Choice(GroupLab.Core.StoreTargets.StoreTargetMatch.CheckScale, () => { }).Id("marking-check-scale");
    private readonly TextBlock intro = Screens.Line("");
    private readonly string imagePath;
    private readonly List<PointD> ends = [];
    private Step step = Step.Scale;
    private readonly long? sessionId;
    private string? found;

    /// <param name="existing">
    /// A marking to go on with, entry 280 section 2's "+ Aim point": its scale kept, starting at the aim points; or entry 340's store-bought
    /// target, its bulls placed and its printed size as the scale, starting at the aim points, or at the scale where no size was chosen.
    /// </param>
    /// <param name="said">What GroupLab recognized, said above the steps.</param>
    /// <param name="checkTheScale">Start at the scale, to check a store-bought target's printed size against a known length.</param>
    public MarkingAPage(string imagePath, int? exifOrientation, ShotSetup setup, UnitSettings units, Action<PhoneResult> done, Action cancel, MarkingState? existing = null, long? sessionId = null,
        string? said = null, bool checkTheScale = false)
    {
        WorkInProgress.HoldWhileShown(this);
        this.imagePath = imagePath;
        this.sessionId = sessionId;
        this.units = units;
        this.done = done;
        this.cancel = cancel;
        if (existing is not null && (existing.Scale is not null || existing.Bulls.Count > 0))
        {
            session.Load(existing);
            if (existing.Calibre is null)
            {
                session.SetCalibre(setup.Calibre);
            }

            if (existing.ShotDistanceInches is null)
            {
                session.SetShotDistance(setup.DistanceInches);
            }

            step = existing.Scale is null || checkTheScale ? Step.Scale : Step.Aim;
        }
        else
        {
            session.Open(imagePath, exifOrientation);
            session.SetCalibre(setup.Calibre);
            session.SetShotDistance(setup.DistanceInches);
        }

        opened = session.State;
        var bitmap = new Bitmap(imagePath);
        viewer = new Viewer(bitmap, session, ends) { Height = 420 };
        try
        {
            var metadata = ImageMetadataReader.Read(File.ReadAllBytes(imagePath));
            statedOffer = StatedResolutionScale.Stretched(metadata) is null ? StatedResolutionScale.Offer(metadata, bitmap.PixelSize.Width) : null;
        }
        catch (IOException)
        {
            statedOffer = null;
        }

        if (statedOffer is { } offer)
        {
            statedSays.Text = offer.Says;
            statedUse.Content = new TextBlock { Text = StatedResolutionScale.Use(offer), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
            statedUse.Click += (_, _) => UseStatedScale(offer);
        }
        viewer.Moved += Show;
        length.PlaceholderText = $"The length between the two ends, in {UnitSettings.Symbol(units.Linear)}";
        squares.PlaceholderText = GridScale.SquaresLabel;
        squareSize.PlaceholderText = GridScale.SizeLabel(units.Linear);
        Avalonia.Automation.AutomationProperties.SetName(squares, GridScale.SquaresLabel);
        Avalonia.Automation.AutomationProperties.SetName(squareSize, GridScale.SizeLabel(units.Linear));
        gridChoice.Click += (_, _) => UseGrid(!grid);
        main.Click += (_, _) => Press();
        undo.Click += (_, _) => Undo();
        next.Click += (_, _) => Next();
        template.Click += (_, _) => KeepTemplate();
        findHoles.Click += (_, _) => _ = FindHolesAsync();
        checkScale.Click += (_, _) => CheckTheScale();
        intro.Text = said ?? "";
        intro.IsVisible = said is not null;

        var buttons = new StackPanel { Spacing = 8, Children = { statedSays, statedUse, main, gridChoice, findHoles, template, storeWarning, checkScale } };
        // Suggestion 79: Undo and the step's Next (Done on the last) stay at the bottom of the screen, as on Fix holes.
        var closing = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, Children = { undo, next } };
        Grid.SetColumn(next, 1);
        var column = new StackPanel { Spacing = 10, Margin = new Thickness(16, 12, 16, 12) };
        // Several targets open at once (Alan, 2026-10-07): the target's name above the step, the way to the others open; hidden where this
        // marking is not one of them.
        column.Children.Add(OpenTargetsSheet.Switcher(big: false).Id("marking-open-targets"));
        column.Children.Add(title);
        column.Children.Add(intro);
        column.Children.Add(words);
        column.Children.Add(viewer);
        column.Children.Add(length);
        column.Children.Add(squares);
        column.Children.Add(squareSize);
        column.Children.Add(buttons);
        column.Children.Add(Screens.Choice("Cancel", cancel).LeavesPage());
        Content = Screens.Pinned(new ScrollViewer { Content = column }, closing);
        Show();
    }

    /// <summary>
    /// Entry 365: marking by hand, the markers in the photo looked for first. Where they give a scale the page opens at the point of aim;
    /// a card is blanked into a copy, which is what is marked.
    /// </summary>
    internal static async Task<MarkingAPage> ByHand(string path, int? orientation, ShotSetup setup, UnitSettings units, Action<PhoneResult> done, Action cancel)
    {
        var printer = Phone.Settings.LoadChosenPrinter();
        var boards = Phone.Settings.LoadBoards();
        var (state, said, use) = await Task.Run(() => GroupLab.Cli.Library.ScaleMarkerFinder.ForMarking(path, orientation, printer, boards, Path.Combine(PhoneAnalysis.Files, "blanked")));
        return new MarkingAPage(use, orientation, setup, units, done, cancel, state, said: said);
    }

    private int Shots => session.State.Shots.Count(s => s.IsShot);

    private void Show()
    {
        viewer.RingInches = step == Step.Holes ? session.State.Calibre?.DiameterInches : null;
        statedSays.IsVisible = statedUse.IsVisible = statedOffer is not null && step == Step.Scale && ends.Count == 0;
        length.IsVisible = step == Step.Scale && ends.Count == 2 && !grid;
        squares.IsVisible = squareSize.IsVisible = step == Step.Scale && ends.Count == 2 && grid;
        gridChoice.IsVisible = step == Step.Scale;
        gridChoice.Content = Label(grid ? GridScale.Back : GridScale.Choice);
        template.IsVisible = step == Step.Holes && session.State.Bulls.Count >= 2;

        // Entry 318 section 2: experimental, so in GroupLab Dev only, at the holes, where the scale is known.
        findHoles.IsVisible = FindHolesOffered;

        // Entry 341 section 2: wherever a store-bought target's printed size is the scale, the warning, and the scale check one tap away.
        storeWarning.IsVisible = checkScale.IsVisible = StoreScaleInPlay;
        undo.IsEnabled = step == Step.Scale ? ends.Count > 0 : session.CanUndo;
        switch (step)
        {
            case Step.Scale:
                title.Text = "1. The scale";
                words.Text = ends.Count < 2
                    ? grid ? GridScale.Says : "Put the crosshair on one end of a length you know, a ruler's mark or the target's printed size, and set it; then the other end."
                    : grid ? "Type how many squares apart the two ends are and one square's size, then go on to the aim point." : "Type how long it is, then go on to the aim point.";
                SetMain(ends.Count < 2 ? $"Set end {ends.Count + 1} of 2" : "Set end 2 again", ends.Count < 2);
                next.Content = Label("Next: the aim point");
                next.IsEnabled = ends.Count == 2;
                break;
            case Step.Aim:
                title.Text = "2. The aim point";
                words.Text = "Put the crosshair on the center of the bull you aimed at, and set it. A target with several bulls can have one for each.";
                SetMain(session.State.Bulls.Count == 0 ? "Set the aim point" : $"Add another aim point ({session.State.Bulls.Count + 1})", true);
                next.Content = Label("Next: the holes");
                next.IsEnabled = session.State.Bulls.Count > 0;
                break;
            default:
                title.Text = "3. The holes";
                words.Text = found ?? "Put the crosshair on the center of each hole and add it. To take one away, put the crosshair on it.";
                if (viewer.MarkUnderCrosshair(Reach) is { } near)
                {
                    SetMain("Remove this hole", true);
                    main.Tag = near;
                }
                else
                {
                    SetMain($"Add hole here ({Shots + 1})", true);
                    main.Tag = null;
                }

                next.Content = Label($"Done: measure {Shots} shots");
                next.IsEnabled = Shots >= 2;
                break;
        }

        viewer.InvalidateVisual();
    }

    private static TextBlock Label(string words) => new() { Text = words, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };

    private void SetMain(string words, bool enabled)
    {
        main.Content = Label(words);
        main.IsEnabled = enabled;
    }

    private void Press()
    {
        var at = viewer.Centre;
        switch (step)
        {
            case Step.Scale:
                if (ends.Count == 2)
                {
                    ends.RemoveAt(1);
                }

                ends.Add(at);
                break;
            case Step.Aim:
                session.AddBull(at);
                break;
            default:
                if (main.Tag is int id)
                {
                    session.DeleteShot(id);
                }
                else
                {
                    session.AddShot(at);
                }

                break;
        }

        Show();
    }

    private void Undo()
    {
        if (step == Step.Scale)
        {
            if (ends.Count > 0)
            {
                ends.RemoveAt(ends.Count - 1);
            }
        }
        else if (session.CanUndo)
        {
            session.Undo();
        }

        Show();
    }

    internal void Next()
    {
        switch (step)
        {
            case Step.Scale when grid:
                if (!double.TryParse(squares.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double count)
                    || !double.TryParse(squareSize.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double size)
                    || GridScale.Reference(ends[0], ends[1], count, size, units.Linear) is not { } gridScale)
                {
                    words.Text = GridScale.Needs;
                    return;
                }

                session.SetScale(gridScale);
                DiagnosticLog.Info("scale.grid", ("squares", count));
                step = Step.Aim;
                break;
            case Step.Scale:
                if (!double.TryParse(length.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) || value <= 0)
                {
                    words.Text = "Type the length between the two ends first, as a number.";
                    return;
                }

                double inches = UnitSettings.ToInches(value, units.Linear);
                session.SetScale(new LengthReference(ends[0], ends[1], inches));
                step = Step.Aim;
                break;
            case Step.Aim:
                step = Step.Holes;
                break;
            default:
                var state = session.State;
                long? id = PhoneAnalysis.Save(state, null, units, sessionId);
                DiagnosticLog.Info("marking.byhand", ("shots", Shots), ("aims", state.Bulls.Count));
                done(new PhoneResult(state, null, null, id));
                return;
        }

        Show();
    }

    /// <summary>Alan's queue of 2026-12-13 item 1: the scale from a printed grid, or back to a known length. The ends already set are kept.</summary>
    internal void UseGrid(bool on)
    {
        grid = on;
        Show();
    }

    /// <summary>Types the grid's numbers, for a test.</summary>
    internal void TypeGrid(string count, string size)
    {
        squares.Text = count;
        squareSize.Text = size;
    }

    /// <summary>Puts the crosshair on a point of the picture and presses the main button, for a test.</summary>
    internal void SetAt(PointD at)
    {
        viewer.CentreOn(at);
        Press();
    }

    /// <summary>Entry 481 part E: the scan's own stated resolution accepted as the scale, then on to the aim point as after a length.</summary>
    internal void UseStatedScale(StatedScale offer)
    {
        ends.Clear();
        session.SetScale(offer.Reference);
        DiagnosticLog.Info("scale.stated", ("dpi", offer.DotsPerInch));
        step = Step.Aim;
        Show();
    }

    /// <summary>Whether the scan's own resolution is offered at the scale, for a test.</summary>
    internal bool StatedScaleOffered => statedUse.IsVisible;

    /// <summary>Whether a store-bought target's printed size is the scale, past the scale step, where the warning is shown.</summary>
    internal bool StoreScaleInPlay => step != Step.Scale && GroupLab.Core.StoreTargets.StoreTargetMatch.InPlay(session.State);

    /// <summary>The scale check: back to the scale step, where a known length measured on the picture replaces the printed size.</summary>
    internal void CheckTheScale()
    {
        ends.Clear();
        step = Step.Scale;
        Show();
    }

    /// <summary>Whether "Find holes (Experimental)" is on the page: GroupLab Dev, at the holes, with the scale set.</summary>
    internal bool FindHolesOffered => Phone.Platform.IsDevBuild && step == Step.Holes && FindHoles.Offered(session.State);

    /// <summary>The marking as it stands, for a test.</summary>
    internal MarkingState State => session.State;

    /// <summary>
    /// Whether anything has been marked on this page that is not saved: an end of the scale, an aim point or a hole. Marking by hand is
    /// saved only when it is finished, so closing its target loses these (several targets open at once, Alan 2026-10-07).
    /// </summary>
    internal bool Unsaved => ends.Count > 0 || !ReferenceEquals(session.State.Bulls, opened.Bulls) || !ReferenceEquals(session.State.Shots, opened.Shots)
        || !Equals(session.State.Scale, opened.Scale);

    /// <summary>The marking as the page opened it, what closing its target goes back to.</summary>
    private readonly MarkingState opened;

    /// <summary>The picture being marked.</summary>
    internal string ImagePath => imagePath;

    /// <summary>
    /// Proposes the holes away from the screen's thread and places them as found holes, as one step Undo takes back. Nothing is kept until
    /// the person has seen them and pressed Done; one the finder is unsure of is ringed in amber here and asked about on the result.
    /// </summary>
    internal async Task FindHolesAsync()
    {
        if (!FindHolesOffered)
        {
            return;
        }

        var state = session.State;
        findHoles.IsEnabled = false;
        words.Text = "Finding holes, experimental…";
        try
        {
            ShowProposals(await Task.Run(() => FindHoles.Run(ImageLoader.LoadMaxChannel(imagePath).MaxChannel, state, new OpenCvSharpBackend())));
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or OpenCvSharp.OpenCVException)
        {
            found = "Find holes could not read this picture. Mark the holes by hand.";
            DiagnosticLog.Exception(LogLevel.Warn, "marking.findholes", ex);
            Show();
        }
        finally
        {
            findHoles.IsEnabled = true;
        }
    }

    /// <summary>Finds and places the holes on the calling thread, for a test.</summary>
    internal void FindHolesNow() => ShowProposals(FindHoles.Run(ImageLoader.LoadMaxChannel(imagePath).MaxChannel, session.State, new OpenCvSharpBackend()));

    private void ShowProposals(GroupLab.Core.Detection.AnyTargetFinding finding)
    {
        int placed = session.ProposeHoles(finding.Holes);
        int doubted = session.State.Shots.Count(s => ReviewQueue.StillDoubted(session.State, s));
        found = FindHoles.Said(placed, doubted) + (doubted > 0 ? " Those ringed in amber are the ones to check." : "");
        DiagnosticLog.Info("marking.findholes", ("proposed", finding.Holes.Count), ("placed", placed), ("doubted", doubted));
        Show();
    }

    private void KeepTemplate()
    {
        if (BullTemplate.From(string.Create(CultureInfo.CurrentCulture, $"{session.State.Bulls.Count} aim points, {DateTime.Now:d MMM yyyy}"), session.State) is { } kept)
        {
            Phone.Settings.SaveBullTemplate(kept);
            words.Text = "Kept: the next sheet of this target needs only its first two aim points set.";
        }
    }

    /// <summary>
    /// The picture under a fixed crosshair: one finger pans it, two pinch it about the crosshair. It draws the scale's ends, the aim
    /// points, and the holes, found ones as rings tagged with their bull's number and added ones as rings with a dot, and the crosshair with the bullet's ring.
    /// Entry 291 section 2.2: Fix holes is built on it too, with the picture turned upright (<paramref name="turns"/>, as
    /// <see cref="ViewRotation"/>) and a hole being moved drawn under the crosshair.
    /// </summary>
    internal sealed class Viewer : Control
    {
        private readonly Bitmap image;
        private readonly MarkingSession session;
        private readonly IReadOnlyList<PointD> ends;
        private readonly int turns;
        private double zoom;
        private Point offset;
        private Point? last;
        private double pinch = 1;
        private readonly TwoFingers fingers = new();

        public Viewer(Bitmap image, MarkingSession session, IReadOnlyList<PointD> ends, int turns = 0)
        {
            this.image = image;
            this.session = session;
            this.ends = ends;
            this.turns = ViewRotation.Normalise(turns);
            ClipToBounds = true;
            GestureRecognizers.Add(new PinchGestureRecognizer());
            AddHandler(InputElement.PinchEvent, (_, e) =>
            {
                if (pinch > 0 && e.Scale > 0)
                {
                    ZoomAboutCentre(e.Scale / pinch);
                }

                pinch = e.Scale;
                e.Handled = true;
            });
            AddHandler(InputElement.PinchEndedEvent, (_, _) => pinch = 1);
        }

        public event Action? Moved;

        /// <summary>The bullet's diameter in inches, for the crosshair's ring, once the scale is known.</summary>
        public double? RingInches { get; set; }

        /// <summary>
        /// The hole being moved; null while none is. Entry 309 section 3: picking it up leaves its circle where it was, a finger drags the
        /// circle itself (<see cref="HeldAt"/>) with the crosshair on its center, and a dashed ghost stays where it started.
        /// </summary>
        public int? Held
        {
            get => held;
            set
            {
                held = value;
                HeldFrom = value is { } id && session.State.Shots.FirstOrDefault(s => s.Id == id) is { } shot ? shot.Image : null;
                HeldAt = HeldFrom;
                InvalidateVisual();
            }
        }

        private int? held;

        /// <summary>Where the hole being moved started, and where its circle is now, in image pixels.</summary>
        public PointD? HeldFrom { get; private set; }

        public PointD? HeldAt { get; private set; }

        /// <summary>How far the hole being moved has gone, in inches on the target, where the scale is known.</summary>
        public double? HeldMovedInches => HeldFrom is { } from && HeldAt is { } at && session.State.Scale is { } scale
            ? Math.Sqrt(Math.Pow(scale.ToTarget(at).X - scale.ToTarget(from).X, 2) + Math.Pow(scale.ToTarget(at).Y - scale.ToTarget(from).Y, 2))
            : null;

        /// <summary>The image point under the crosshair: the middle, or while a hole is being moved, its circle's center.</summary>
        public PointD Centre => HeldAt ?? ToImage(new Point(Bounds.Width / 2, Bounds.Height / 2));

        /// <summary>How near an edge, in screen units, the circle being moved can come before the picture scrolls under it.</summary>
        internal const double EdgeRoom = 48;

        /// <summary>
        /// Moves the circle of the hole being moved by <paramref name="by"/> screen units, as a finger dragging it does, and scrolls the picture
        /// when the circle comes near an edge so it never leaves the view.
        /// </summary>
        internal void DragHeld(Vector by)
        {
            if (HeldAt is not { } at)
            {
                return;
            }

            var screen = ToScreen(at) + by;
            double x = Math.Clamp(screen.X, EdgeRoom, Math.Max(EdgeRoom, Bounds.Width - EdgeRoom));
            double y = Math.Clamp(screen.Y, EdgeRoom, Math.Max(EdgeRoom, Bounds.Height - EdgeRoom));
            HeldAt = ToImage(screen);
            if (x != screen.X || y != screen.Y)
            {
                offset += new Vector(x - screen.X, y - screen.Y);
            }

            InvalidateVisual();
            Moved?.Invoke();
        }

        /// <summary>The zoom, screen units a stored pixel, for a test.</summary>
        internal double Zoom => zoom;

        private double PixelWidth => image.PixelSize.Width;

        private double PixelHeight => image.PixelSize.Height;

        /// <summary>The picture's size as it is shown, turned.</summary>
        private (double Width, double Height) Shown => ViewRotation.DisplaySize(turns, PixelWidth, PixelHeight);

        private PointD ToImage(Point p) => ViewRotation.ToImage(new PointD((p.X - offset.X) / zoom, (p.Y - offset.Y) / zoom), turns, PixelWidth, PixelHeight);

        private Point ToScreen(PointD p)
        {
            var shown = ViewRotation.ToDisplay(p, turns, PixelWidth, PixelHeight);
            return new((shown.X * zoom) + offset.X, (shown.Y * zoom) + offset.Y);
        }

        /// <summary>A zoom that makes the picture <paramref name="factor"/> times as large about the crosshair, for a test and a button.</summary>
        internal void ZoomBy(double factor) => ZoomAboutCentre(factor);

        /// <summary>Moves the picture so the crosshair is on <paramref name="image"/>, as panning to it by hand does.</summary>
        internal void CentreOn(PointD image)
        {
            var at = ToScreen(image);
            Pan(new Vector((Bounds.Width / 2) - at.X, (Bounds.Height / 2) - at.Y));
        }

        /// <summary>Moves the picture by <paramref name="by"/> screen units, as a finger dragging it does.</summary>
        internal void Pan(Vector by)
        {
            offset += by;
            InvalidateVisual();
            Moved?.Invoke();
        }

        /// <summary>Entry 376 section A4: the bull lit with its holes and lines.</summary>
        public int? Lit { get; set; }

        /// <summary>
        /// Entry 465 section 1A: the radius of each bull's outer printed ring in inches, by its index, for the tags to sit outside; empty
        /// where the sheet's design is not known, and the tags go round the bull's own holes instead.
        /// </summary>
        public IReadOnlyDictionary<int, double> BullRings => Print.Rings;

        /// <summary>What the sheet prints round each bull, for the tags to keep clear of.</summary>
        public BullPrint Print { get; set; } = BullPrint.None;

        /// <summary>For a test: the sighters and bulls marked by hand as last drawn.</summary>
        internal IReadOnlyList<PlacedLook> LastLooks { get; private set; } = [];

        /// <summary>The bull numbers and hole tags as last drawn, and the holes they keep clear of, for the tests.</summary>
        internal (TagLayout Layout, IReadOnlyList<TagHole> Holes)? LastTags { get; private set; }

        /// <summary>Entry 407 section 1.3: whether <see cref="Lit"/> is a bull chosen to give holes to, which dims every other bull.</summary>
        public bool Picking { get; set; }

        /// <summary>Entry 407 section 1.1: "Lines to bulls"; off, only the lit bull's lines are drawn.</summary>
        public bool LinesToBulls { get; set; } = true;

        /// <summary>
        /// Entry 407 section 1.3: a tap on the picture, a press let go where it began, with the point in image pixels and on screen. A drag
        /// or a pinch is never a tap, so panning cannot choose a bull or give it a hole.
        /// </summary>
        public event Action<PointD, Point>? TappedAt;

        private Point? pressedAt;

        /// <summary>How far a press may move, in screen units, and still be a tap.</summary>
        private const double TapSlop = 8;

        /// <summary>The hole that is a shot nearest a screen point, within <paramref name="reach"/>.</summary>
        internal int? ShotNear(Point at, double reach) => session.State.Shots.Where(s => s.IsShot).Select(s => (s.Id, Distance: Point.Distance(ToScreen(s.Image), at)))
            .Where(s => s.Distance <= reach).OrderBy(s => s.Distance).Select(s => (int?)s.Id).FirstOrDefault();

        /// <summary>The bull whose center is nearest a screen point, within <paramref name="reach"/>.</summary>
        internal int? BullNear(Point at, double reach) => session.State.Bulls.Select(b => (b.Index, Distance: Point.Distance(ToScreen(b.Image), at)))
            .Where(b => b.Distance <= reach).OrderBy(b => b.Distance).Select(b => (int?)b.Index).FirstOrDefault();

        /// <summary>
        /// What a tap at a screen point is on: the hole or the bull center nearest it within <paramref name="reach"/>, whichever is nearer, so
        /// a bull with its hole beside its center can still be tapped. Both null on nothing.
        /// </summary>
        internal (int? Hole, int? Bull) TapTarget(Point at, double reach)
        {
            // Issue 25: MinBy over value tuples throws on an empty sequence, so they are nullable here.
            var hole = session.State.Shots.Where(s => s.IsShot).Select(s => ((int Id, double Distance)?)(s.Id, Point.Distance(ToScreen(s.Image), at)))
                .Where(s => s!.Value.Distance <= reach).MinBy(s => s!.Value.Distance);
            var bull = session.State.Bulls.Select(b => ((int Index, double Distance)?)(b.Index, Point.Distance(ToScreen(b.Image), at)))
                .Where(b => b!.Value.Distance <= reach).MinBy(b => b!.Value.Distance);
            return hole is { } h && (bull is not { } near || h.Distance <= near.Distance) ? (h.Id, null) : bull is { } b2 ? (null, b2.Index) : (null, null);
        }

        /// <summary>Where an image point is on screen, for a test to tap it.</summary>
        internal Point OnScreen(PointD image) => ToScreen(image);

        /// <summary>For the tests: a tap at a screen point, as a finger's is.</summary>
        internal void TapAt(Point at) => TappedAt?.Invoke(ToImage(at), at);

        /// <summary>The hole under the crosshair, within <paramref name="reach"/> screen units, if any.</summary>

        public int? MarkUnderCrosshair(double reach)
        {
            var middle = new Point(Bounds.Width / 2, Bounds.Height / 2);
            return session.State.Shots.Where(s => s.IsShot && s.Id != Held).Select(s => (s.Id, Distance: Point.Distance(ToScreen(s.Image), middle)))
                .Where(s => s.Distance <= reach).OrderBy(s => s.Distance).Select(s => (int?)s.Id).FirstOrDefault();
        }

        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);
            if (zoom == 0 && Bounds.Width > 0)
            {
                // The whole picture in view to start with, centered.
                zoom = Math.Min(Bounds.Width / Shown.Width, Bounds.Height / Shown.Height);
                offset = new Point((Bounds.Width - (Shown.Width * zoom)) / 2, (Bounds.Height - (Shown.Height * zoom)) / 2);
                Moved?.Invoke();
            }
            else if (zoom > 0 && e.PreviousSize.Width > 0 && e.PreviousSize.Height > 0)
            {
                // Entry 480 section 4: a phone folded or unfolded, or turned, keeps the zoom and the place under the crosshair; before, the
                // crosshair moved with the screen's middle and stood over another part of the target.
                var before = new Point(e.PreviousSize.Width / 2, e.PreviousSize.Height / 2);
                var now = new Point(Bounds.Width / 2, Bounds.Height / 2);
                offset += now - before;
                InvalidateVisual();
                Moved?.Invoke();
            }
        }

        private void ZoomAboutCentre(double factor)
        {
            double fit = Math.Min(Bounds.Width / Shown.Width, Bounds.Height / Shown.Height);
            double to = Math.Clamp(zoom * factor, fit / 2, 8);
            var middle = new Point(Bounds.Width / 2, Bounds.Height / 2);
            var under = new Point((middle.X - offset.X) / zoom, (middle.Y - offset.Y) / zoom);
            zoom = to;
            offset = new Point(middle.X - (under.X * zoom), middle.Y - (under.Y * zoom));
            InvalidateVisual();
            Moved?.Invoke();
        }

        /// <summary>
        /// Entry 374 section 4: Alan at the range, "once it is zoomed in, it tried to drag the entire screen when I was trying to pan on the
        /// target only". The page's scroll view took the drag as its own scroll gesture. While the picture is larger than it fits, or a hole is
        /// held, the picture keeps every drag; fitted, a drag on it still scrolls the page as before.
        /// </summary>
        private bool KeepsDrags => HeldAt is not null || (zoom > 0 && zoom > 1.02 * Math.Min(Bounds.Width / Shown.Width, Bounds.Height / Shown.Height));

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            last = e.GetPosition(this);
            pressedAt = last;
            if (KeepsDrags || fingers.Pinching)
            {
                // Error report 53's reply: the recognizers never see this finger, so the picture follows a pinch itself.
                fingers.Press(e.Pointer.Id, last.Value);
                e.PreventGestureRecognition();
                e.Pointer.Capture(this);
            }

            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (KeepsDrags || fingers.Has(e.Pointer.Id))
            {
                e.PreventGestureRecognition();
            }

            if (fingers.Has(e.Pointer.Id))
            {
                if (fingers.Move(e.Pointer.Id, e.GetPosition(this)) is { } factor)
                {
                    if (HeldAt is null)
                    {
                        ZoomAboutCentre(factor);
                    }

                    e.Handled = true;
                    return;
                }

                if (fingers.Pinching)
                {
                    return;
                }
            }

            if (last is { } was && pinch == 1)
            {
                var now = e.GetPosition(this);
                last = now;
                if (HeldAt is not null)
                {
                    // Entry 309 section 3.3: while a hole is being moved, a finger moves its circle, not the picture.
                    DragHeld(now - was);
                }
                else
                {
                    offset += now - was;
                    InvalidateVisual();
                    Moved?.Invoke();
                }

                e.Handled = true;
            }
        }

        /// <summary>
        /// Screen units an inch of the target takes at <paramref name="at"/>, from the scale, or null where it is not known. Entry 309 section
        /// 3.1: each hole's circle is drawn at the bullet's diameter, so a correct circle sits on the edge of its hole.
        /// </summary>
        private double? ScreenPerInch(PointD at)
        {
            if (session.State.Scale is not { } scale)
            {
                return null;
            }

            var a = scale.ToTarget(at);
            var dx = scale.ToTarget(new PointD(at.X + 1, at.Y));
            var dy = scale.ToTarget(new PointD(at.X, at.Y + 1));
            double inchesPerPixel = (Math.Sqrt(Math.Pow(dx.X - a.X, 2) + Math.Pow(dx.Y - a.Y, 2)) + Math.Sqrt(Math.Pow(dy.X - a.X, 2) + Math.Pow(dy.Y - a.Y, 2))) / 2;
            return inchesPerPixel > 1e-12 ? zoom / inchesPerPixel : null;
        }

        /// <summary>A hole's circle's radius on screen: the bullet's where the caliber and scale are known, and the old fixed size otherwise.</summary>
        internal double HoleRadius(PointD at) => RingInches is { } bullet && ScreenPerInch(at) is { } perInch ? Math.Max(3, bullet / 2 * perInch) : 9;

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            last = null;
            bool pinched = fingers.Pinching;
            fingers.Release(e.Pointer.Id);
            if (!pinched && pressedAt is { } from && pinch == 1 && HeldAt is null && Point.Distance(from, e.GetPosition(this)) <= TapSlop)
            {
                TapAt(from);
            }

            pressedAt = null;
            if (e.Pointer.Captured == this)
            {
                e.Pointer.Capture(null);
            }
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            fingers.Release(e.Pointer.Id);
        }

        private PointD Plain(PointD image) => new(ToScreen(image).X, ToScreen(image).Y);

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
            var (ta, tb, tc, td, te, tf) = ViewRotation.Affine(turns, PixelWidth, PixelHeight);
            using (context.PushTransform(new Matrix(ta * zoom, td * zoom, tb * zoom, te * zoom, (tc * zoom) + offset.X, (tf * zoom) + offset.Y)))
            {
                context.DrawImage(image, new Rect(image.Size), new Rect(0, 0, PixelWidth, PixelHeight));
            }

            var amber = new SolidColorBrush(Color.FromRgb(232, 150, 46));
            foreach (var end in ends)
            {
                context.DrawEllipse(amber, null, ToScreen(end), 5, 5);
            }

            if (ends.Count == 2)
            {
                context.DrawLine(new Pen(amber, 2), ToScreen(ends[0]), ToScreen(ends[1]));
            }

            var blue = new Pen(new SolidColorBrush(Color.FromRgb(90, 160, 240)), 2);
            // Entry 535 section 2: a sighter bull is faded and its ring dashed, under everything drawn on it.
            GroupLab.App.Theme.LookInk.Bulls(context, BullLooks.Place(session.State, Print, Plain, w => GroupLab.App.Theme.LookInk.TagSize(w), []),
                session.State.Shots.Where(s => s.IsShot && s.Id != Held).Select(s => new TagHole(s.Id, Plain(s.Image), HoleRadius(s.Image), s.Bull, 0, 0)));

            // Entry 376 sections A3 and A4: a thin line from each bull to every hole given to it, and the lit bull's (the hole under the
            // crosshair, the one being moved, or the bull chosen) blue with its holes. Entry 407 section 1: the unsure ones dashed in orange
            // with a "?", and while a bull is chosen every other line dims.
            var lit = BullLineInk.Lit;
            BullLineInk.Draw(context, session.State, ToScreen, Lit, Picking, LinesToBulls, id => id == Held ? HeldAt : null, questions: false);

            var labels = ShotLabels.For(session.State).ToDictionary(l => l.ShotId, l => l.Text);
            var tagBulls = new List<TagBull>();
            foreach (var bull in session.State.Bulls)
            {
                var at = ToScreen(bull.Image);
                if (bull.Index == Lit)
                {
                    context.DrawEllipse(null, new Pen(lit, 3), at, 16, 16);
                }

                context.DrawLine(blue, new Point(at.X - 12, at.Y), new Point(at.X + 12, at.Y));
                context.DrawLine(blue, new Point(at.X, at.Y - 12), new Point(at.X, at.Y + 12));
                var (w, h) = Marks.NumberSize(bull.Label);
                double ring = BullRings.TryGetValue(bull.Index, out double inches) && ScreenPerInch(bull.Image) is { } perInch ? inches * perInch : 0;
                tagBulls.Add(new TagBull(bull.Index, new PointD(at.X, at.Y), ring, w, h));
            }

            var found = new Pen(Brushes.OrangeRed, 2);
            var added = new Pen(Brushes.LimeGreen, 2);
            var tagHoles = new List<TagHole>();
            var tagWords = new Dictionary<int, (string Text, IBrush Ink)>();
            foreach (var shot in session.State.Shots.Where(s => s.IsShot))
            {
                bool moving = shot.Id == Held && HeldAt is not null;
                var at = moving ? ToScreen(HeldAt!.Value) : ToScreen(shot.Image);
                double radius = HoleRadius(moving ? HeldAt!.Value : shot.Image);
                bool byHand = shot.Provenance == ShotProvenance.Manual;
                if (moving && HeldFrom is { } from)
                {
                    // Where it started, dashed, with a dashed line to where it is now.
                    var ghost = new Pen(Brushes.White, 1.5, new DashStyle([3, 3], 0));
                    var start = ToScreen(from);
                    context.DrawEllipse(null, ghost, start, HoleRadius(from), HoleRadius(from));
                    context.DrawLine(ghost, start, at);
                }

                // Entry 318 section 2: a hole Find holes proposed and is unsure of is ringed in amber, as a mark to check is on the result.
                bool doubted = ReviewQueue.StillDoubted(session.State, shot);
                // Entry 535 section 2: a sighter's holes gray and those of a bull marked by hand blue, unless their bull is lit or one is being chosen.
                var look = Picking || (shot.Bull is not null && shot.Bull == Lit) ? null : GroupLab.App.Theme.LookInk.For(BullLooks.Of(session.State, shot));
                var ring = shot.Bull is { } own && own == Lit ? new Pen(lit, 3) : Picking ? new Pen(new SolidColorBrush(Colors.Gray, 0.5), 1.5) : look is not null ? new Pen(look, 2.5) : byHand ? added : doubted ? new Pen(amber, 2.5) : found;
                if (look is not null)
                {
                    GroupLab.App.Theme.LookInk.Hole(context, look, at, radius);
                }
                else
                {
                    context.DrawEllipse(null, ring, at, radius, radius);
                }

                if (byHand)
                {
                    context.DrawEllipse(look ?? Brushes.LimeGreen, null, at, 2.5, 2.5);
                }

                // Entry 376 section A6: a hole carries its bull's number, never a count, so a hole on a marking with no bulls has no tag, as on
                // the computer (entry 471, question 107). Entry 465 section 1A: in a dark tag placed with the computer's, outside the bull's
                // ring where it lies on nothing else; a hole being moved keeps clear of its selection ring.
                string? text = labels.GetValueOrDefault(shot.Id);
                var (w, h) = text is null ? (0, 0) : Marks.TagSize(text);
                double clear = shot.Id == Held ? radius + GroupLab.App.Theme.Tokens.SelectionGap + GroupLab.App.Theme.Tokens.SelectionArm : radius;
                tagHoles.Add(new TagHole(shot.Id, new PointD(at.X, at.Y), clear, shot.Bull, w, h));
                if (text is not null)
                {
                    tagWords[shot.Id] = (text, ring.Brush ?? Brushes.OrangeRed);
                }
            }

            var tags = MarkTags.Place(tagBulls, tagHoles);
            LastTags = (tags, tagHoles);
            var muted = new SolidColorBrush(GroupLab.App.Theme.Tokens.MarkFaint);
            foreach (var bullTag in tags.Bulls)
            {
                var bull = session.State.Bulls.First(b => b.Index == bullTag.Index);
                Marks.Number(context, bull.Label, bull.Index == Lit ? lit : muted, bullTag.Box);
            }

            var selectionInk = new SolidColorBrush(GroupLab.App.Theme.Tokens.Selection(ActualThemeVariant).Ink);
            foreach (var tag in tags.Holes)
            {
                var (text, ink) = tagWords[tag.ShotId];
                bool selected = tag.ShotId == Held;
                if (tag.LeaderFrom is { } from && tag.LeaderTo is { } to)
                {
                    Marks.Leader(context, selected ? selectionInk : ink, from, to);
                }

                Marks.Tag(context, text, ink, tag.Box, ActualThemeVariant, selected);
            }

            LastLooks = BullLooks.Place(session.State, Print, Plain, w => GroupLab.App.Theme.LookInk.TagSize(w), tagHoles, tags.Bulls.Select(b => b.Box).Concat(tags.Holes.Select(h => h.Box)));
            var around = tags with { Bulls = [.. tags.Bulls, .. LastLooks.Select(l => new PlacedBullTag(l.Index, l.Tag))] };
            BullLineInk.Questions(context, session.State, Lit, Picking, LinesToBulls, around, tagHoles);
            GroupLab.App.Theme.LookInk.Tags(context, LastLooks);

            // The crosshair, fixed at the middle while no hole is being moved; its ring the bullet's real size where the scale and caliber are
            // known.
            if (HeldAt is { } holding)
            {
                // Entry 465 section 1A: the hole being moved is the selected one, an open magenta ring with four short ticks outside it as
                // on the computer, so the hole stays in sight and its center is pointed at from four sides.
                double r = HoleRadius(holding) + GroupLab.App.Theme.Tokens.SelectionGap;
                Marks.Selection(context, ActualThemeVariant, ToScreen(holding), r, r);
                return;
            }

            var middle = new Point(Bounds.Width / 2, Bounds.Height / 2);
            var cross = new Pen(Brushes.White, 1.5);
            context.DrawLine(cross, new Point(middle.X - 30, middle.Y), new Point(middle.X - 6, middle.Y));
            context.DrawLine(cross, new Point(middle.X + 6, middle.Y), new Point(middle.X + 30, middle.Y));
            context.DrawLine(cross, new Point(middle.X, middle.Y - 30), new Point(middle.X, middle.Y - 6));
            context.DrawLine(cross, new Point(middle.X, middle.Y + 6), new Point(middle.X, middle.Y + 30));
            if (RingInches is not null && ScreenPerInch(Centre) is not null)
            {
                double ring = HoleRadius(Centre);
                context.DrawEllipse(null, cross, middle, ring, ring);
            }
        }
    }
}
