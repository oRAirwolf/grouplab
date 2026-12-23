using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using GroupLab.App.Theme;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Reporting;
using GroupLab.Core.Statistics;

namespace GroupLab.App;

/// <summary>
/// One shot on the composite plot: its offset from its own bull's aim point in inches at the target, the bull it came from, and whether it
/// is excluded. The bull is what gets a reader from a mark on the plot back to a hole on the sheet (entry 105 section 3).
/// </summary>
internal sealed record PlotShot(int Id, string Label, string? Bull, PointD Offset, bool Excluded)
{
    /// <summary>Entry 376 section A6: the shot as <see cref="ShotLabels"/> names it, "Bull 7" or "Bull 7, shot 2"; null on a plain group.</summary>
    public ShotLabel? Named { get; init; }

    /// <summary>Entry 420: which sheet of a pooled set the shot is on, counting from 0, or null on a single sheet.</summary>
    public int? Sheet { get; init; }
}

/// <summary>One disc of the bull's artwork, outermost first, at its diameter in inches, and whether its ink is the paper.</summary>
internal sealed record PlotDisc(double DiameterInches, Color Colour, bool Paper = false, DiscShape Shape = DiscShape.Circle, int Rotation = 0);

/// <summary>
/// The composite plot, NOTES-FROM-PLANNING.md entry 103 section 1: the centre of the analysis state. One bull's artwork from the definition,
/// centred on the aim point, with every scoring shot's offset from its own bull's aim point plotted on it.
/// <list type="bullet">
/// <item>Sighters are never given to it. Marks set to not a shot are absent, because they are not shots. Excluded shots are drawn hollow
/// and dim, not removed: excluding is a human judgement, and a plot that hid it would make the group look better than the evidence.</item>
/// <item>A shot is a solid dot at its centre, the point the statistics use, so shots can be counted and the spread seen (entry 109 section 3).
/// With a calibre set, its outline at the calibre's diameter is drawn thin and faint behind the dot, on by default and hidden from the plot's
/// toggle. Every dot has the same halo, so a mark over the paper and a mark over the dark read as the same thing (entry 105 section 3).</item>
/// <item>Entry 204: the group centre is a pair of green lines across the whole plot, and the aim point a pair of blue ones, with CEP 50, 90
/// and 95 as green circles about the centre, dotted, solid and dashed, each on its own toggle beside the plot.</item>
/// <item>Extreme spread is the line between the two shots that make it, not a circle: a circle that size reads as a region the shots are
/// contained in, and extreme spread is the distance between two particular shots. Clicking the line picks both.</item>
/// <item>The view frames the group, not the bull: the shots with their calibre outlines and a narrow margin, entry 103 section 1 and entry 109
/// section 3, with the rings behind at true relative scale running off the frame when the group is smaller than the bull.</item>
/// <item>Entry 105 section 3: a key with each mark as drawn beside its name, and a tooltip naming whatever is under the pointer.</item>
/// </list>
/// </summary>
internal sealed class CompositePlot : Control
{
    /// <summary>
    /// The margin around the shots, as a share of their extent on each side. It was 0.35, and with the calibre outlines a 25 shot group framed
    /// the whole bull, so the rings filled the plot and the group sat in its middle half (entry 109 section 3).
    /// </summary>
    private const double FrameMargin = 0.1;

    /// <summary>
    /// Entry 169 section 3: every stroke at least this wide, and every mark at full strength in one of four inks, so nothing on the plot is
    /// thinner or lighter than can be read on a laptop in daylight. The rings are outlines in the ring grey, not faded fills.
    /// </summary>
    private const double Stroke = 1.5;

    /// <summary>The inks of the theme last drawn in; the key's swatches use them too.</summary>
    private PlotInks inks = Tokens.Plot(null);

    /// <summary>The smallest extent the view frames, in inches, so one shot or a tight cluster is not magnified without limit.</summary>
    private const double MinimumExtentInches = 0.25;

    /// <summary>How near the pointer must be to a thin mark, a circle's stroke or the centre, for the tooltip to name it.</summary>
    private const double StrokeReach = 5;

    /// <summary>
    /// Entry 204 section 1: how each layer is drawn, back to front. The bull's rings are wide and pale so they read as background; a shot's
    /// outline is thin and at half strength; the CEP circles are clearly wider than any outline; the centre lines are full length. The
    /// tests hold these in this order.
    /// </summary>
    internal const double BullStroke = 4;

    /// <summary>
    /// Entry 210 section 1.1: the rings' width in page units, so it stays in proportion as the view zooms. 0.05 in is about 19 pixels on
    /// the sample's group view, five times entry 204's 4; it is held between <see cref="BullStroke"/> and <see cref="BullStrokeMost"/>
    /// pixels so a wide view keeps a visible ring and a deep zoom does not bury the shots under one.
    /// </summary>
    internal const double BullRingInches = 0.05;

    internal const double BullStrokeMost = 40;

    /// <summary>How much one notch of the wheel zooms, and the furthest in and out the view goes from its fitted framing.</summary>
    private const double WheelStep = 1.15;

    private const double ZoomLeast = 0.25;

    private const double ZoomMost = 40;

    internal const double OutlineOpacity = 0.5;

    internal const double CepStroke = 2.5;

    internal const double SpreadStroke = 2;

    internal const double CentreLineStroke = 1.5;

    /// <summary>CEP 50 dotted, CEP 90 solid, CEP 95 dashed: one green, told apart by the stroke's pattern, which the key draws as it is.</summary>
    private static readonly IDashStyle Cep50Dash = new DashStyle([1, 2], 0);

    private static readonly IDashStyle Cep95Dash = new DashStyle([6, 3], 0);

    /// <summary>Entry 227 section 3: CEP 99 dash and dot, and a percent of one's own in long dashes, the same green.</summary>
    private static readonly IDashStyle Cep99Dash = new DashStyle([6, 2, 1, 2], 0);

    private static readonly IDashStyle CustomDash = new DashStyle([12, 4], 0);

    public IReadOnlyList<PlotDisc> Discs { get; set; } = [];

    public IReadOnlyList<PlotShot> Shots { get; set; } = [];

    /// <summary>
    /// Entry 420 section 1.2: on a pooled set, the one sheet whose shots alone are shown, chosen by tapping it in the key, or null for all.
    /// The figures are the whole set's either way; this only shows.
    /// </summary>
    public int? OnlySheet { get; set; }

    /// <summary>The sheets the shots come from, in order, where they come from more than one: a pooled set.</summary>
    internal IReadOnlyList<int> PooledSheets => Shots.Select(s => s.Sheet).OfType<int>().Distinct().Order().ToList() is { Count: > 1 } sheets ? sheets : [];

    /// <summary>The shots drawn: all of them, or one sheet's.</summary>
    private IEnumerable<PlotShot> Visible => OnlySheet is { } only ? Drawn.Where(s => s.Sheet == only) : Drawn;

    /// <summary>
    /// GitHub issue 4: every shot, or with <see cref="PlotMarks.HideLeftOut"/> only the counted ones and any left out shot that is picked, so
    /// one picked in the Shots list can still be found. The plot is framed on these, so a hidden flyer no longer shrinks the group.
    /// </summary>
    private IEnumerable<PlotShot> Drawn => Shown.HideLeftOut ? Shots.Where(s => !s.Excluded || Selected.Contains(s.Id)) : Shots;

    /// <summary>A pooled set's shot in its sheet's colour, the colours Compare gives its loads; null on a single sheet.</summary>
    private Color? SheetColour(PlotShot shot)
    {
        var sheets = PooledSheets;
        var colours = Tokens.Loads(ActualThemeVariant);
        return shot.Sheet is { } k && sheets.Count > 0 ? colours[sheets.ToList().IndexOf(k) % colours.Count] : null;
    }

    public double? CalibreInches { get; set; }

    /// <summary>Whether the key is drawn; the comparison's small plots leave it off and say what the marks are once, beneath them (entry 113 section 2).</summary>
    public bool ShowKey { get; set; } = true;

    /// <summary>Whether the calibre outlines are drawn behind the dots, entry 109 section 3: on unless the plot's toggle hides them.</summary>
    public bool ShowOutlines { get; set; } = true;

    public PointD? Centre { get; set; }

    public double? Cep50Inches { get; set; }

    public double? Cep90Inches { get; set; }

    public double? Cep95Inches { get; set; }

    public double? Cep99Inches { get; set; }

    /// <summary>The circle for <see cref="PlotMarks.CustomPercent"/>, when one is set.</summary>
    public double? CustomCepInches { get; set; }

    /// <summary>
    /// Every CEP circle the plot can draw, in one list the drawing, the key and the hover all read: its radius, percent, stroke, how the key
    /// names the stroke, whether its toggle is on, and how often a shot lands inside it.
    /// </summary>
    private IEnumerable<(double? Radius, string Percent, IDashStyle? Dash, string Look, bool On, string Often)> Circles()
    {
        yield return (Cep50Inches, "50", Cep50Dash, "dotted", Shown.Cep50, "half the time");
        yield return (Cep90Inches, "90", null, "solid", Shown.Cep90, "nine times in ten");
        yield return (Cep95Inches, "95", Cep95Dash, "dashed", Shown.Cep95, "19 times in 20");
        yield return (Cep99Inches, "99", Cep99Dash, "dash and dot", Shown.Cep99, "99 times in 100");
        if (Shown.CustomPercent is { } p)
        {
            string percent = p.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture);
            yield return (CustomCepInches, percent, CustomDash, "long dashed", true, $"{percent} times in 100");
        }
    }

    /// <summary>Entry 204 section 1.4: which of the optional marks are drawn, from the toggles beside the plot; the key lists only these.</summary>
    public PlotMarks Shown { get; set; } = PlotMarks.Default;

    /// <summary>
    /// Entry 210 section 2.1: the whole target, every ring with the group inside it, rather than the group alone. Setting it returns the
    /// view to its fitted framing.
    /// </summary>
    public bool WholeTarget
    {
        get => wholeTarget;
        set
        {
            wholeTarget = value;
            ResetView();
        }
    }

    private bool wholeTarget;

    /// <summary>Entry 210 section 2.2: the free zoom and pan on top of the fitted framing, a factor and a shift in pixels.</summary>
    internal double Zoom { get; private set; } = 1;

    private Vector pan;

    private Point? dragFrom;

    private double pinchStart = 1;

    /// <summary>
    /// Error report 78 (nightly 259 on Android): zoomed in, every press is kept from the gesture recognizers so a drag moves the plot and not
    /// the page (entry 376 item B11), which kept a pinch's second finger from them too: the plot could be panned and never made smaller
    /// again. It follows two fingers itself, as the result's picture has since error report 53.
    /// </summary>
    private readonly TwoFingers fingers = new();

    /// <summary>Back to the fitted framing, as a double click or tap does.</summary>
    public void ResetView()
    {
        Zoom = 1;
        pan = default;
        InvalidateVisual();
    }

    /// <summary>Zooms by <paramref name="factor"/> about a point on the control, which stays where it is.</summary>
    internal void ZoomAbout(Point at, double factor)
    {
        var area = DataRect;
        var (_, before) = Frame(area);
        double next = Math.Clamp(Zoom * factor, ZoomLeast, ZoomMost);
        factor = next / Zoom;
        var after = new Point(at.X - ((at.X - before.X) * factor), at.Y - ((at.Y - before.Y) * factor));
        Zoom = next;
        var (_, fitted) = Frame(area);
        pan += after - fitted;
        InvalidateVisual();
    }

    /// <summary>
    /// Entry 323 section 2: the vertical SD velocity alone would make and the vertical SD measured, in inches, where the block "Velocity and
    /// the vertical" has a result. Drawn about the group center when <see cref="PlotMarks.VelocityBand"/> is on; null draws nothing.
    /// </summary>
    public (double PredictedSdInches, double MeasuredSdInches)? VelocityBand { get; set; }

    /// <summary>Whether the band is drawn: there is one, its switch is on, and there is a centre to draw it about.</summary>
    internal bool BandShown => Shown.VelocityBand && VelocityBand is not null && Centre is not null;

    /// <summary>The band's edges, dashed, and the measured SD's lines, dotted.</summary>
    private static readonly IDashStyle BandEdge = new DashStyle([5, 3], 0);

    private static readonly IDashStyle MeasuredDots = new DashStyle([1, 3], 0);

    internal const double BandTint = 0.16;

    /// <summary>The two shots that make the extreme spread, by id.</summary>
    public (int First, int Second)? SpreadPair { get; set; }

    public IReadOnlySet<int> Selected { get; set; } = new HashSet<int>();

    /// <summary>How a length reads, in the person's units; the window sets it.</summary>
    public Func<double, string> Length { get; set; } = inches => string.Create(CultureInfo.InvariantCulture, $"{inches:0.000} in");

    /// <summary>Raised when a click picks shots: one shot, or the extreme spread's two.</summary>
    public event EventHandler<IReadOnlyList<int>>? ShotsClicked;

    /// <summary>The key's entries, in the order drawn, for the headless tests.</summary>
    public IReadOnlyList<string> Legend => [.. Key().Select(k => k.Text)];

    /// <summary>
    /// Fills the plot from a marking, entry 219 item A4, so the desktop and the phone draw the same plot from the same state: the scoring
    /// shots only, each from its own bull, excluded ones kept and drawn hollow, marks set to not a shot absent; the group's centre, its CEPs
    /// from five shots, the extreme spread's pair, and the first scoring bull's rings. Returns the shots it plotted.
    /// </summary>
    internal IReadOnlyList<PlotShot> Show(MarkingState state, TargetDefinition? definition, UnitSettings units, Func<int, string> shotLabel, Func<int, string> bullLabel)
    {
        ArgumentNullException.ThrowIfNull(state);
        // Entry 424 section 3: the shots the figures count, so a shot marked as a sighter is left out here as it is from the group's figures.
        var shots = state.Shots.Where(s => s.IsShot && !GroupAnalysis.OnSighter(state, s)).ToList();
        var offsets = GroupAnalysis.CompositeOffsets(state, shots);
        var named = ShotLabels.For(state).ToDictionary(l => l.ShotId);
        List<PlotShot> plotted = offsets.Count == shots.Count
            ? [.. shots.Select((s, i) => new PlotShot(s.Id, shotLabel(s.Id), s.Bull is { } b ? bullLabel(b) : null, offsets[i], s.Exclusion is not null) { Named = named.GetValueOrDefault(s.Id), Sheet = s.Bull is { } bi ? SetPool.SheetOf(bi) : null })]
            : [];
        Shots = plotted;
        OnlySheet = OnlySheet is { } only && plotted.Any(p => p.Sheet == only) && PooledSheets.Count > 0 ? only : null;
        CalibreInches = state.Calibre?.DiameterInches;
        Length = inches => units.Length(inches);
        var kept = plotted.Where(p => !p.Excluded).ToList();
        Centre = kept.Count > 0 ? GroupStatistics.Centre([.. kept.Select(p => p.Offset)]) : null;
        if (kept.Count >= GroupAnalysis.MinimumShotsForDispersion)
        {
            var rayleigh = GroupStatistics.Rayleigh([.. kept.Select(p => p.Offset)]);
            Cep50Inches = rayleigh.Cep(0.5).Value;
            Cep90Inches = rayleigh.Cep(0.9).Value;
            Cep95Inches = rayleigh.Cep(0.95).Value;
            Cep99Inches = rayleigh.Cep(0.99).Value;
            CustomCepInches = Shown.CustomPercent is { } p ? rayleigh.Cep(p / 100).Value : null;
        }
        else
        {
            Cep50Inches = Cep90Inches = Cep95Inches = Cep99Inches = CustomCepInches = null;
        }

        SpreadPair = kept.Count >= 2 && GroupGeometry.MaximumPairDistance([.. kept.Select(p => p.Offset)]) is var (_, first, second)
            ? (kept[first].Id, kept[second].Id)
            : null;
        Discs = DiscsFor(state, definition);
        InvalidateVisual();
        return plotted;
    }

    /// <summary>The first scoring bull's rings from the definition, in its own inks, or none where there is no definition or no scale.</summary>
    internal static IReadOnlyList<PlotDisc> DiscsFor(MarkingState state, TargetDefinition? definition)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (definition is null || definition.Bulls.FirstOrDefault(b => b.Scoring) is not { } bull
            || definition.RingSets.FirstOrDefault(r => r.Key == bull.RingSet) is not { } rings || state.Scale is null)
        {
            return [];
        }

        var inks = definition.Inks.ToDictionary(i => i.Key);
        return [.. rings.Discs.Select(d => inks.TryGetValue(d.Ink, out var ink)
            ? new PlotDisc(d.Diameter / 254.0, Tokens.Ink(ink.Srgb), ink.Role == InkRole.Paper, d.Shape, d.Rotation)
            : new PlotDisc(d.Diameter / 254.0, Tokens.Paper, true, d.Shape, d.Rotation))];
    }

    /// <summary>
    /// Error report 78: the fingers are taken here, before the gesture recognizers see the press (the event's own handlers come after them),
    /// or the pinch recognizer takes the first finger as the second lands and the plot never sees it again.
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!KeepsDrags && !fingers.Pinching)
        {
            return;
        }

        e.PreventGestureRecognition();
        fingers.Press(e.Pointer.Id, e.GetPosition(this));
        if (fingers.Pinching)
        {
            dragFrom = null;
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    public CompositePlot()
    {
        ClipToBounds = true;
        MinHeight = 200;
        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && KeyLayout() is { Collapsed: true } layout && KeyHit(layout.Key).Contains(e.GetPosition(this)))
            {
                keyOpen = !keyOpen;
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && SheetInKeyAt(e.GetPosition(this)) is { } sheet)
            {
                OnlySheet = OnlySheet == sheet ? null : sheet;
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && Pick(e.GetPosition(this)) is { Count: > 0 } picked)
            {
                ShotsClicked?.Invoke(this, picked);
                e.Handled = true;
            }
            else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
            {
                // Entry 210 section 2.2: a drag that starts on empty paper pans the view; one that starts on a shot picks it.
                dragFrom = e.GetPosition(this);
                e.Pointer.Capture(this);
                if (KeepsDrags)
                {
                    // Entry 376 item B11, the Fix holes fix: zoomed in on a phone, a drag moves the picture, not the page around it.
                    e.PreventGestureRecognition();
                    e.Handled = true;
                }
            }
        };
        PointerReleased += (_, e) =>
        {
            fingers.Release(e.Pointer.Id);
            dragFrom = null;
            e.Pointer.Capture(null);
        };
        PointerWheelChanged += (_, e) =>
        {
            ZoomAbout(e.GetPosition(this), Math.Pow(WheelStep, e.Delta.Y));
            e.Handled = true;
        };
        DoubleTapped += (_, e) =>
        {
            ResetView();
            e.Handled = true;
        };

        // A touchpad's pinch on the desktop, and a pinch on a touch screen.
        AddHandler(InputElement.PointerTouchPadGestureMagnifyEvent, (_, e) =>
        {
            ZoomAbout(e.GetPosition(this), 1 + e.Delta.X);
            e.Handled = true;
        });
        GestureRecognizers.Add(new PinchGestureRecognizer());
        AddHandler(InputElement.PinchEvent, (_, e) =>
        {
            ZoomAbout(e.ScaleOrigin, e.Scale / pinchStart);
            pinchStart = e.Scale;
            e.Handled = true;
        });
        AddHandler(InputElement.PinchEndedEvent, (_, _) => pinchStart = 1);

        PointerCaptureLost += (_, e) => fingers.Release(e.Pointer.Id);

        // Entry 105 section 3: the tooltip names what is under the pointer, and goes when nothing is.
        PointerMoved += (_, e) =>
        {
            if (fingers.Has(e.Pointer.Id))
            {
                e.PreventGestureRecognition();
                var middle = fingers.Middle;
                if (fingers.Move(e.Pointer.Id, e.GetPosition(this)) is { } factor)
                {
                    ZoomAbout(middle ?? e.GetPosition(this), factor);
                    e.Handled = true;
                    return;
                }

                if (fingers.Pinching)
                {
                    return;
                }
            }

            if (KeepsDrags && dragFrom is not null)
            {
                e.PreventGestureRecognition();
            }

            if (dragFrom is { } from)
            {
                var now = e.GetPosition(this);
                pan += now - from;
                dragFrom = now;
                InvalidateVisual();
                return;
            }

            ToolTip.SetTip(this, Describe(e.GetPosition(this)));
        };
        PointerExited += (_, _) => ToolTip.SetTip(this, null);
    }

    /// <summary>
    /// Entry 376 item B11: whether a drag belongs to the picture rather than to the page it scrolls in: once zoomed in, as Fix holes does.
    /// Fitted, a drag on it still scrolls the page.
    /// </summary>
    internal bool KeepsDrags => Zoom > 1.02;

    /// <summary>Where an offset in inches lands on the control.</summary>
    public Point ToScreen(PointD inches)
    {
        var (scale, origin) = Frame(DataRect);
        return new Point(origin.X + (inches.X * scale), origin.Y + (inches.Y * scale));
    }

    /// <summary>
    /// What a click at <paramref name="at"/> picks: the shot under it, within its drawn circle or a few pixels of a point, and otherwise both
    /// shots of the extreme spread when it lands on that line.
    /// </summary>
    public IReadOnlyList<int> Pick(Point at)
    {
        if (ShotAt(at) is { } shot)
        {
            return [shot.Id];
        }

        return Shown.Spread && SpreadAt(at) is var (a, b) ? [a.Id, b.Id] : [];
    }

    /// <summary>
    /// What is under the pointer, in words, entry 105 section 3: in the order <see cref="Pick"/> resolves and then past it, a shot, the extreme
    /// spread's line, the group centre, the CEP circles near their stroke, the aim point, the bull's rings, and nothing on empty paper. Each
    /// says what the thing is as well as its value, which is what connects the mark on the screen to the figure in the stack.
    /// </summary>
    public string? Describe(Point at)
    {
        var (scale, _) = Frame(DataRect);
        if (ShotAt(at) is { } shot)
        {
            var o = shot.Offset;
            string place = $"{Length(Math.Abs(o.X))} {(o.X >= 0 ? "right" : "left")} and {Length(Math.Abs(o.Y))} {(o.Y > 0 ? "low" : "high")} of its bull's aim point";
            string fromCentre = Centre is { } c ? $", {Length(Distance(o, c))} from the group center" : "";
            string bull = shot.Bull is { } b ? $", bull {b}" : "";
            return $"{shot.Named?.Name ?? "Shot " + shot.Label}{(shot.Named?.Name is null ? bull : "")}. {Capital(place)}{fromCentre}."
                + (shot.Excluded ? " Excluded: drawn hollow, and left out of every figure except the side-by-side ones that show it both ways." : "");
        }

        if (Shown.Spread && SpreadAt(at) is var (a, b2))
        {
            return $"Extreme spread, {Length(Distance(a.Offset, b2.Offset))}: the distance between {PairWords(a.Id, b2.Id)}, the two furthest apart. It is a distance between two shots, not a region the group sits inside.";
        }

        if (Centre is { } centre)
        {
            var cp = ToScreen(centre);
            double fromCentre = Distance(cp, at);
            if (fromCentre <= StrokeReach + 3)
            {
                return $"Group center: the mean of the {Shots.Count(s => !s.Excluded)} shots not excluded, {Length(Math.Abs(centre.X))} {(centre.X >= 0 ? "right" : "left")} and {Length(Math.Abs(centre.Y))} {(centre.Y > 0 ? "low" : "high")} of the aim point.";
            }

            foreach (var (radius, percent, _, _, on, often) in Circles())
            {
                if (on && radius is { } r && Math.Abs(fromCentre - (r * scale)) <= StrokeReach)
                {
                    return $"CEP {percent}, {Length(r)} in radius about the group center: a shot from this rifle would land inside it {often}, reckoned from sigma under the circular normal model.";
                }
            }
        }

        double fromAim = Distance(ToScreen(new PointD(0, 0)), at);
        if (fromAim <= StrokeReach + 3)
        {
            return "The aim point: every shot is plotted by its offset from its own bull's aim point, so twenty-five bulls read as one group.";
        }

        if (Discs.Count > 0 && fromAim <= Discs.Max(d => d.DiameterInches) * scale / 2)
        {
            return "The bull's rings, drawn from the sheet's definition at their true size behind the shots.";
        }

        return null;
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        inks = Tokens.Plot(ActualThemeVariant);
        var accent = new SolidColorBrush(inks.Accent);
        context.FillRectangle(new SolidColorBrush(inks.Paper), new Rect(Bounds.Size));
        var (area, _, _) = KeyLayout();
        var (scale, origin) = Frame(area);
        // Entry 465 item 2A: the key has its own box under the plot, so the drawing stops at the plot's edge and nothing runs under the key.
        // Entry 384's blank strip came from a key beside the plot; under it, the plot keeps the whole width.
        var drawn = area;
        if (PlotHeight is { } plotHeight && Math.Abs(Bounds.Height - (plotHeight + KeyRoom(Bounds.Width))) > 0.5)
        {
            // The key changed its length (a circle turned on, a shot picked): the phone's control grows or shrinks to hold it.
            Avalonia.Threading.Dispatcher.UIThread.Post(InvalidateMeasure);
        }
        using (context.PushClip(drawn))
        {
            // Entry 204 section 2, back to front: the rings, the shots, the CEP circles, the extreme spread, the centre lines, the selection.
            // The bull at true relative scale, centred on the aim point: each ring's edge a wide pale band, background to everything else.
            var bullPen = new Pen(new SolidColorBrush(inks.Bull), RingStroke(scale));
            foreach (var disc in Discs.Where(d => !d.Paper))
            {
                double radius = disc.DiameterInches * scale / 2;
                if (disc.Shape == DiscShape.Square)
                {
                    // Entry 243 section 4: the C bull's diamond, drawn as it is printed.
                    var corners = new Outline(radius, disc.Shape, disc.Rotation).Corners().Select(c => new Point(origin.X + c.X, origin.Y + c.Y)).ToList();
                    context.DrawGeometry(null, bullPen, new PolylineGeometry(corners, true));
                }
                else
                {
                    context.DrawEllipse(null, bullPen, origin, radius, radius);
                }
            }

            // Entry 323 section 2: the band velocity alone would make, behind the shots: a light amber tint one predicted vertical SD each
            // way of the group center with dashed edges, and dotted lines one measured vertical SD each way, each labelled at the right.
            if (BandShown && VelocityBand is { } band && Centre is { } bandCentre)
            {
                DrawBand(context, ToScreen(bandCentre).Y, band.PredictedSdInches * scale, band.MeasuredSdInches * scale, drawn);
            }

            // The outlines first, all of them, then every dot over them, so no outline covers another shot's centre. A picked shot waits
            // for the top.
            var unpicked = Visible.Where(s => !Selected.Contains(s.Id)).OrderBy(s => !s.Excluded).ToList();
            foreach (var shot in unpicked)
            {
                DrawOutline(context, shot, scale);
            }

            foreach (var shot in unpicked)
            {
                DrawShot(context, shot);
            }

            if (Centre is { } centre)
            {
                var c = ToScreen(centre);
                var green = new SolidColorBrush(inks.Group);
                foreach (var (radius, _, dash, _, on, _) in Circles())
                {
                    if (on && radius is { } r)
                    {
                        Marks.Ring(context, green, c, r * scale, CepStroke, dash);
                    }
                }
            }

            if (Shown.Spread && SpreadPair is { } pair && Shots.FirstOrDefault(s => s.Id == pair.First) is { } a && Shots.FirstOrDefault(s => s.Id == pair.Second) is { } b)
            {
                Marks.Line(context, accent, ToScreen(a.Offset), ToScreen(b.Offset), SpreadStroke, Marks.Dashed);
            }

            // Entry 204 sections 1.6 and 1.7: the aim point and the group centre as lines across the whole plot, blue and green, so each
            // can be followed to the edge and read against the other without a small cross to find.
            FullLines(context, new SolidColorBrush(inks.Aim), origin, drawn);
            if (Centre is { } groupCentre)
            {
                FullLines(context, new SolidColorBrush(inks.Group), ToScreen(groupCentre), drawn);
            }

            foreach (var shot in Visible.Where(s => Selected.Contains(s.Id)))
            {
                DrawOutline(context, shot, scale);
                DrawShot(context, shot);
            }

            if (BandShown && VelocityBand is { } labelled && Centre is { } labelCentre)
            {
                DrawBandLabels(context, ToScreen(labelCentre).Y, labelled.PredictedSdInches * scale, labelled.MeasuredSdInches * scale, area);
            }

            // Entry 425: the selection last of all, over the extreme spread's line, the centre lines and the band's labels.
            // The ring stands outside the caliber outline where one is drawn, and the crosshair runs in to the dot itself.
            foreach (var shot in Visible.Where(s => Selected.Contains(s.Id)))
            {
                double own = CalibreInches is { } calibre && ShowOutlines ? Math.Max(SelectedDot, calibre * scale / 2) : SelectedDot;
                Marks.Selection(context, ActualThemeVariant, ToScreen(shot.Offset), own + Tokens.SelectionGap, SelectedDot + 2);
            }
        }

        if (ShowKey)
        {
            DrawKey(context);
        }
    }

    /// <summary>The velocity band across the whole plot about a height on screen, and the measured SD's two dotted lines.</summary>
    private void DrawBand(DrawingContext context, double y, double predicted, double measured, Rect area)
    {
        var amber = Tokens.For(ActualThemeVariant).MarkAmber;
        context.FillRectangle(new SolidColorBrush(amber, BandTint), new Rect(area.Left, y - predicted, area.Width, 2 * predicted));
        var edge = new Pen(new SolidColorBrush(amber), Stroke, BandEdge);
        var dots = new Pen(new SolidColorBrush(inks.Ink), Stroke, MeasuredDots);
        foreach (double side in new[] { -1.0, 1.0 })
        {
            context.DrawLine(edge, new Point(area.Left, y + (side * predicted)), new Point(area.Right, y + (side * predicted)));
            context.DrawLine(dots, new Point(area.Left, y + (side * measured)), new Point(area.Right, y + (side * measured)));
        }

    }

    /// <summary>
    /// The band's two labels, each just above its upper line at the right, drawn last on a backing of the paper so no circle or shot crosses
    /// them; where the two lines are too close for both, the measured one goes below its lower line instead.
    /// </summary>
    private void DrawBandLabels(DrawingContext context, double y, double predicted, double measured, Rect area)
    {
        var amber = Tokens.For(ActualThemeVariant).MarkAmber;
        var typeface = new Typeface(Tokens.Sans);
        var band = new FormattedText(VelocityBlock.BandLabel, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, Tokens.SecondarySize, new SolidColorBrush(amber));
        var spread = new FormattedText(VelocityBlock.MeasuredLabel, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, Tokens.SecondarySize, new SolidColorBrush(inks.Ink));
        double bandTop = y - predicted - band.Height - 2;
        double spreadTop = y - measured - spread.Height - 2;
        if (Math.Abs(spreadTop - bandTop) < band.Height + 2)
        {
            spreadTop = y + measured + 2;
        }

        foreach (var (text, top) in new[] { (band, bandTop), (spread, spreadTop) })
        {
            var at = new Point(Math.Max(area.Left, area.Right - text.Width - 8), top);
            context.FillRectangle(new SolidColorBrush(inks.Paper, 0.85), new Rect(at.X - 3, at.Y, text.Width + 6, text.Height));
            context.DrawText(text, at);
        }
    }

    /// <summary>One horizontal and one vertical line through a point, across the whole plot.</summary>
    private static void FullLines(DrawingContext context, IBrush brush, Point at, Rect area)
    {
        var pen = new Pen(brush, CentreLineStroke);
        context.DrawLine(pen, new Point(area.Left, at.Y), new Point(area.Right, at.Y));
        context.DrawLine(pen, new Point(at.X, area.Top), new Point(at.X, area.Bottom));
    }

    /// <summary>A shot's hole at the calibre's size, an outline with no fill at half strength, so twenty-five of them never merge into one mass.</summary>
    private void DrawOutline(DrawingContext context, PlotShot shot, double scale)
    {
        if (CalibreInches is not { } calibre || !ShowOutlines)
        {
            return;
        }

        bool selected = Selected.Contains(shot.Id);
        var colour = shot.Excluded ? inks.Ring : SheetColour(shot) ?? inks.Ink;
        var pen = new Pen(new SolidColorBrush(colour, selected || shot.Excluded ? 1 : OutlineOpacity), selected ? 2.5 : Stroke, shot.Excluded ? Marks.Dashed : null);
        double radius = Math.Max(2, calibre * scale / 2);
        context.DrawEllipse(null, pen, ToScreen(shot.Offset), radius, radius);
    }

    /// <summary>
    /// One shot's centre as drawn: a solid dot with a halo, larger when picked, and hollow and dashed when excluded. With no calibre the dot
    /// is all there is of the shot, and it is drawn at half strength as the outline would be (entry 204 section 1.1).
    /// </summary>
    private void DrawShot(DrawingContext context, PlotShot shot)
    {
        var at = ToScreen(shot.Offset);
        bool selected = Selected.Contains(shot.Id);
        double opacity = selected || shot.Excluded || CalibreInches is not null ? 1 : OutlineOpacity;
        // Entry 425: a picked shot keeps its sheet's color, the red being the extreme spread's; the selection drawn over it says which it is.
        IBrush brush = new SolidColorBrush(shot.Excluded ? inks.Ring : SheetColour(shot) ?? inks.Ink, opacity);
        if (shot.Excluded)
        {
            Marks.Ring(context, brush, at, 3.5, selected ? 2.5 : Stroke, Marks.Dashed);
        }
        else
        {
            Marks.Dot(context, brush, at, selected ? SelectedDot : 3);
        }
    }

    /// <summary>A picked shot's dot, a little larger than the others' 3 pixels.</summary>
    private const double SelectedDot = 4.5;

    /// <summary>One entry of the key: its words, and how its swatch is drawn at a point.</summary>
    /// <summary>A row of the key; <paramref name="Sheet"/> is the pooled sheet a row stands for, which a tap on it shows alone (entry 472: said, never read from the words).</summary>
    private sealed record KeyEntry(string Text, Action<DrawingContext, Point> Swatch, int? Sheet = null);

    /// <summary>
    /// The key, entry 105 section 3: each mark drawn as it is on the plot, then its name, since entry 465 item 2A in a compact box directly
    /// under the plot rather than over it. A tooltip helps a person who suspects there is something to hover over; the key tells them.
    /// </summary>
    private List<KeyEntry> Key()
    {
        int kept = Shots.Count(s => !s.Excluded), excluded = Drawn.Count(s => s.Excluded), hidden = Shots.Count - kept - excluded;
        var entries = new List<KeyEntry>
        {
            CalibreInches is { } calibre && ShowOutlines
                ? new KeyEntry(string.Create(CultureInfo.InvariantCulture, $"{kept} shots, a dot at each center, the outline drawn at the {calibre:0.000} in caliber"), (c, p) =>
                {
                    c.DrawEllipse(null, new Pen(new SolidColorBrush(inks.Ink, OutlineOpacity), Stroke), p, 6, 6);
                    Marks.Dot(c, new SolidColorBrush(inks.Ink), p, 3);
                })
                : CalibreInches is not null
                    ? new KeyEntry($"{kept} shots, a dot at each center; the caliber outlines are hidden", (c, p) => Marks.Dot(c, new SolidColorBrush(inks.Ink), p, 3))
                    : new KeyEntry($"{kept} shots, drawn as points: no caliber is set, so there is no hole size to draw", (c, p) => Marks.Dot(c, new SolidColorBrush(inks.Ink, OutlineOpacity), p, 3)),
        };
        // Entry 420 section 1.2: a pooled set's sheets, each in its colour; tapping one shows its shots alone, and again shows them all.
        foreach (int sheet in PooledSheets)
        {
            var colour = SheetColour(Shots.First(s => s.Sheet == sheet))!.Value;
            int n = Shots.Count(s => s.Sheet == sheet && !s.Excluded);
            string shown = OnlySheet == sheet ? ", shown alone: tap for all" : OnlySheet is null ? ", tap to show alone" : "";
            entries.Add(new KeyEntry(string.Create(CultureInfo.InvariantCulture, $"Sheet {sheet + 1}: {n} shot{(n == 1 ? "" : "s")}{shown}"),
                (c, p) => Marks.Dot(c, new SolidColorBrush(colour, OnlySheet is null || OnlySheet == sheet ? 1 : OutlineOpacity), p, 4), sheet));
        }

        if (Selected.Count > 0)
        {
            entries.Add(new KeyEntry(Selected.Count == 1 ? "the shot you picked, ringed with a cross" : "the shots you picked, ringed with a cross",
                (c, p) => Marks.Selection(c, ActualThemeVariant, p, 4, 1.5, arm: 3)));
        }

        if (excluded > 0)
        {
            entries.Add(new KeyEntry($"{excluded} excluded, drawn hollow", (c, p) => Marks.Ring(c, new SolidColorBrush(inks.Ring), p, 3.5, Stroke, Marks.Dashed)));
        }

        // GitHub issue 4: hidden shots are always counted here, so nobody forgets them.
        if (hidden > 0)
        {
            entries.Add(new KeyEntry($"{hidden} not counted, hidden", (c, p) => Marks.Ring(c, new SolidColorBrush(inks.Ring, OutlineOpacity), p, 3.5, Stroke, Marks.Dashed)));
        }

        if (Shown.Spread && SpreadPair is { } pair)
        {
            entries.Add(new KeyEntry($"extreme spread, {PairWords(pair.First, pair.Second)}, the red dashed line", (c, p) => Marks.Line(c, new SolidColorBrush(inks.Accent), p + new Vector(-7, 0), p + new Vector(7, 0), SpreadStroke, Marks.Dashed)));
        }

        foreach (var (radius, percent, dash, look, on, _) in Circles())
        {
            if (on && radius is not null && Centre is not null)
            {
                entries.Add(new KeyEntry($"CEP {percent}, the green {look} circle", (c, p) => Marks.Ring(c, new SolidColorBrush(inks.Group), p, 6, CepStroke, dash)));
            }
        }

        if (BandShown)
        {
            var amber = Tokens.For(ActualThemeVariant).MarkAmber;
            entries.Add(new KeyEntry(VelocityBlock.BandLabel + ", the amber band", (c, p) =>
            {
                c.FillRectangle(new SolidColorBrush(amber, BandTint), new Rect(p.X - 8, p.Y - 5, 16, 10));
                c.DrawLine(new Pen(new SolidColorBrush(amber), Stroke, BandEdge), p + new Vector(-8, -5), p + new Vector(8, -5));
                c.DrawLine(new Pen(new SolidColorBrush(amber), Stroke, BandEdge), p + new Vector(-8, 5), p + new Vector(8, 5));
            }));
            entries.Add(new KeyEntry(VelocityBlock.MeasuredLabel + ", the dotted lines", (c, p) =>
                c.DrawLine(new Pen(new SolidColorBrush(inks.Ink), Stroke, MeasuredDots), p + new Vector(-8, 0), p + new Vector(8, 0))));
        }

        if (Centre is not null)
        {
            entries.Add(new KeyEntry("group center, the green lines", (c, p) => FullLinesSwatch(c, inks.Group, p)));
        }

        entries.Add(new KeyEntry("where you aimed, the blue lines", (c, p) => FullLinesSwatch(c, inks.Aim, p)));

        if (Discs.Count == 0)
        {
            entries.Add(new KeyEntry("no bull drawn: the sheet's definition is not known", (_, _) => { }));
        }

        return entries;
    }

    /// <summary>The key's swatch for a pair of full length lines: a small cross in their colour and weight.</summary>
    private static void FullLinesSwatch(DrawingContext context, Color colour, Point at)
    {
        var pen = new Pen(new SolidColorBrush(colour), CentreLineStroke);
        context.DrawLine(pen, at + new Vector(-7, 0), at + new Vector(7, 0));
        context.DrawLine(pen, at + new Vector(0, -7), at + new Vector(0, 7));
    }

    private const double KeyLine = 20, KeySwatch = 22, KeyPad = 10, KeyGap = 8, SmallestData = 240, KeyButtonHeight = 24;

    /// <summary>Entry 465 item 2A: the narrowest a column's words may wrap to before the key keeps to one column.</summary>
    private const double KeyColumnText = 180;

    /// <summary>
    /// The height of the strip the collapsed Key button sits in, all of it the button's to tap. The desktop's 28 fits a pointer; the phone
    /// sets a thumb's height (entry 290 section 6), and the button is drawn the same size in the middle of it.
    /// </summary>
    internal static double KeyStrip { get; set; } = 28;

    /// <summary>
    /// Entry 465 item 2A, on the phone: the plot's own height, with the control growing by the key's so the key sits in its box under the
    /// plot and never folds into a button. Null on the desktop, where the plot fills the space it is given and the key takes its share.
    /// </summary>
    internal double? PlotHeight { get; set; }

    /// <summary>What a tap on the collapsed Key button may land on: the button and the strip around it, not the plot beneath.</summary>
    private static Rect KeyHit(Rect button) => new(0, 0, button.Right + (KeyGap / 2), KeyStrip);

    /// <summary>Whether a collapsed key has been opened from its button.</summary>
    private bool keyOpen;

    private List<FormattedText> KeyTexts(IEnumerable<KeyEntry> entries) => [.. entries.Select(e => new FormattedText(e.Text, CultureInfo.InvariantCulture,
        FlowDirection.LeftToRight, new Typeface(Tokens.Sans), Tokens.SecondarySize, new SolidColorBrush(inks.Ink)))];

    /// <summary>The key arranged for a width: its box's size, and each entry's words and cell inside the box, in the key's order.</summary>
    private sealed record KeyArrangement(Size Size, IReadOnlyList<(KeyEntry Entry, FormattedText Text, Rect Cell)> Cells, int Columns);

    /// <summary>
    /// Entry 465 item 2A: the key in a compact box, two columns where each column's words still have <see cref="KeyColumnText"/> to wrap
    /// in, filled down the first column and then the second, and one column otherwise; words longer than their column wrap onto a second
    /// line rather than run past the box.
    /// </summary>
    private KeyArrangement ArrangeKey(List<KeyEntry> entries, double width)
    {
        var texts = KeyTexts(entries);
        double widest = texts.Count == 0 ? 0 : texts.Max(t => t.Width);
        double inner = Math.Max(0, width - (2 * KeyGap) - (2 * KeyPad));
        double half = ((inner - KeyGap) / 2) - KeySwatch;
        int columns = entries.Count >= 4 && half >= KeyColumnText ? 2 : 1;
        double textWidth = Math.Max(40, Math.Min(Math.Ceiling(widest) + 1, columns == 2 ? half : inner - KeySwatch));
        foreach (var text in texts)
        {
            text.MaxTextWidth = textWidth;
        }

        int rows = (entries.Count + columns - 1) / columns;
        var cells = new Rect[entries.Count];
        double y = KeyPad / 2;
        for (int r = 0; r < rows; r++)
        {
            double height = KeyLine;
            for (int c = 0; c < columns; c++)
            {
                if ((c * rows) + r is int i && i < entries.Count)
                {
                    height = Math.Max(height, texts[i].Height + 4);
                }
            }

            for (int c = 0; c < columns; c++)
            {
                if ((c * rows) + r is int i && i < entries.Count)
                {
                    cells[i] = new Rect(KeyPad + (c * (KeySwatch + textWidth + KeyGap)), y, KeySwatch + textWidth, height);
                }
            }

            y += height;
        }

        double boxWidth = (2 * KeyPad) + (columns * (KeySwatch + textWidth)) + ((columns - 1) * KeyGap);
        return new KeyArrangement(new Size(boxWidth, y + (KeyPad / 2)), [.. entries.Select((e, i) => (e, texts[i], cells[i]))], columns);
    }

    /// <summary>The control's height on the phone: the plot's own, the key's box and a gap either side of it.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (PlotHeight is not { } plot)
        {
            return base.MeasureOverride(availableSize);
        }

        double width = double.IsFinite(availableSize.Width) ? availableSize.Width : Bounds.Width;
        return new Size(0, plot + KeyRoom(width));
    }

    /// <summary>The height the key takes under the plot at a width, with its gaps; none when no key is drawn.</summary>
    private double KeyRoom(double width) => ShowKey && width > 0 ? ArrangeKey(Key(), width).Size.Height + (2 * KeyGap) : 0;

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 213 section 2, as entry 465 item 2A placed it: the key never covers the data. It sits in a compact box
    /// directly under the plot, and where that would leave the plot smaller than <see cref="SmallestData"/> it collapses to a small Key
    /// button in a strip of its own, which opens the key over the plot only when the person asks for it. On the phone the control grows to
    /// hold the key instead, so it never collapses there. <see cref="DataRect"/> is what is left for the plot, and every mark is drawn and
    /// clipped inside it.
    /// </summary>
    internal (Rect Data, Rect Key, bool Collapsed) KeyLayout()
    {
        var all = new Rect(Bounds.Size);
        if (!ShowKey)
        {
            return (all, default, false);
        }

        var size = ArrangeKey(Key(), all.Width).Size;
        double plotHeight = PlotHeight is { } fixedHeight ? Math.Min(fixedHeight, all.Height) : all.Height - size.Height - (2 * KeyGap);
        var data = new Rect(0, 0, all.Width, Math.Max(0, plotHeight));
        var key = new Rect(KeyGap, data.Bottom + KeyGap, Math.Min(size.Width, Math.Max(0, all.Width - (2 * KeyGap))), size.Height);
        if (PlotHeight is not null || (Math.Min(data.Width, data.Height) >= SmallestData && key.Width > 0))
        {
            return (data, key, false);
        }

        double button = Math.Min(KeyButtonHeight, KeyStrip - 4);
        return (new Rect(0, KeyStrip, all.Width, Math.Max(0, all.Height - KeyStrip)), new Rect(KeyGap / 2, (KeyStrip - button) / 2, 56, button), true);
    }

    /// <summary>The rectangle the plot itself is drawn in, clear of the key.</summary>
    internal Rect DataRect => KeyLayout().Data;

    /// <summary>The key's box where it is drawn, and its entries' cells there, or null while it is folded away.</summary>
    private (Rect Box, KeyArrangement Arranged)? KeyBox()
    {
        if (!ShowKey)
        {
            return null;
        }

        var (_, place, collapsed) = KeyLayout();
        if (collapsed && !keyOpen)
        {
            return null;
        }

        var arranged = ArrangeKey(Key(), Bounds.Width);
        double width = Math.Min(Math.Max(0, Bounds.Width - (2 * KeyPad)), arranged.Size.Width);
        return (collapsed ? new Rect(KeyPad, KeyStrip + 2, width, arranged.Size.Height) : place, arranged);
    }

    /// <summary>Entry 465 item 2A: the key's box as drawn, for the tests; null while it is folded into its button.</summary>
    internal Rect? KeyDrawn => KeyBox()?.Box;

    /// <summary>The number of columns the key is drawn in, for the tests.</summary>
    internal int KeyColumns => ArrangeKey(Key(), Bounds.Width).Columns;

    /// <summary>Entry 420: the pooled set's sheet whose row of the key is at a point, or null.</summary>
    internal int? SheetInKeyAt(Point at)
    {
        if (PooledSheets.Count == 0 || KeyBox() is not var (box, arranged) || !box.Contains(at))
        {
            return null;
        }

        var inside = new Point(at.X - box.X, at.Y - box.Y);
        foreach (var (entry, _, cell) in arranged.Cells)
        {
            if (cell.Contains(inside) && entry.Sheet is { } sheet)
            {
                return sheet;
            }
        }

        return null;
    }

    private void DrawKey(DrawingContext context)
    {
        var (_, place, collapsed) = KeyLayout();
        if (collapsed)
        {
            // The button: a small labelled box in its own strip above the plot.
            context.DrawRectangle(new SolidColorBrush(inks.Paper), new Pen(new SolidColorBrush(inks.Ring), 1), place, 3, 3);
            var label = new FormattedText(keyOpen ? "Key ▴" : "Key ▾", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Tokens.Sans), Tokens.SecondarySize, new SolidColorBrush(inks.Ink));
            context.DrawText(label, new Point(place.X + ((place.Width - label.Width) / 2), place.Y + ((place.Height - label.Height) / 2)));
            if (!keyOpen)
            {
                return;
            }
        }

        if (KeyBox() is not var (box, arranged))
        {
            return;
        }

        context.DrawRectangle(new SolidColorBrush(inks.Paper), new Pen(new SolidColorBrush(inks.Ring), 1), box, 3, 3);
        double oneLine = KeyTexts([new KeyEntry("Key", (_, _) => { })])[0].Height;
        using (context.PushClip(box))
        {
            foreach (var (entry, text, cell) in arranged.Cells)
            {
                var at = new Point(box.X + cell.X, box.Y + cell.Y);
                // The words centred in their row, and the swatch beside their first line where they wrap.
                double top = at.Y + ((cell.Height - text.Height) / 2);
                entry.Swatch(context, new Point(at.X + (KeySwatch / 2) - 4, top + (Math.Min(text.Height, oneLine) / 2)));
                context.DrawText(text, new Point(at.X + KeySwatch, top));
            }
        }
    }

    private PlotShot? ShotAt(Point at)
    {
        if (!DataRect.Contains(at))
        {
            return null;
        }

        var (scale, _) = Frame(DataRect);
        double reach = Math.Max(8, ShowOutlines ? (CalibreInches ?? 0) * scale / 2 : 0);
        return Visible
            .Select(s => (Shot: s, Distance: Distance(ToScreen(s.Offset), at)))
            .Where(x => x.Distance <= reach)
            .OrderBy(x => x.Distance)
            .FirstOrDefault().Shot;
    }

    private (PlotShot First, PlotShot Second)? SpreadAt(Point at) =>
        SpreadPair is { } pair && Shots.FirstOrDefault(s => s.Id == pair.First) is { } a && Shots.FirstOrDefault(s => s.Id == pair.Second) is { } b
            && DistanceToSegment(at, ToScreen(a.Offset), ToScreen(b.Offset)) <= 6
            ? (a, b)
            : null;

    private string Label(int id) => Shots.FirstOrDefault(s => s.Id == id)?.Label ?? id.ToString(CultureInfo.InvariantCulture);

    /// <summary>Entry 376 section A6: the extreme spread's two shots, "bulls 1 and 15" on a sheet, "shots 3 and 7" on a plain group.</summary>
    private string PairWords(int first, int second)
    {
        var a = Shots.FirstOrDefault(s => s.Id == first)?.Named;
        var b = Shots.FirstOrDefault(s => s.Id == second)?.Named;
        return a?.Name is not null && b?.Name is not null ? ShotLabels.Pair(a, b) : $"shots {Label(first)} and {Label(second)}";
    }

    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>The rings' stroke at a scale in pixels per inch: <see cref="BullRingInches"/> on the page, within its pixel bounds.</summary>
    internal static double RingStroke(double scale) => Math.Clamp(BullRingInches * scale, BullStroke, BullStrokeMost);

    /// <summary>The scale in pixels per inch, and the shots drawn, for the headless tests.</summary>
    internal double ScaleNow => Frame(DataRect).Scale;

    internal IReadOnlyList<PlotShot> DrawnNow => [.. Visible];

    /// <summary>The rings' stroke as drawn now, for the tests.</summary>
    internal double RingStrokeNow => RingStroke(Frame(DataRect).Scale);

    /// <summary>
    /// The scale in pixels per inch and where the aim point lands: the shots framed with a margin, or with <see cref="WholeTarget"/> every
    /// ring as well, then the free zoom and pan on top.
    /// </summary>
    private (double Scale, Point Origin) Frame(Rect area)
    {
        double half = (CalibreInches ?? 0) / 2;
        double minX = 0, maxX = 0, minY = 0, maxY = 0;
        var framed = Drawn.ToList();
        if (framed.Count > 0)
        {
            minX = framed.Min(s => s.Offset.X) - half;
            maxX = framed.Max(s => s.Offset.X) + half;
            minY = framed.Min(s => s.Offset.Y) - half;
            maxY = framed.Max(s => s.Offset.Y) + half;
        }

        if (WholeTarget && Discs.Count > 0)
        {
            double r = (Discs.Max(d => d.DiameterInches) / 2) + (BullRingInches / 2);
            (minX, maxX, minY, maxY) = (Math.Min(minX, -r), Math.Max(maxX, r), Math.Min(minY, -r), Math.Max(maxY, r));
        }

        double width = Math.Max(maxX - minX, MinimumExtentInches) * (1 + (2 * FrameMargin));
        double height = Math.Max(maxY - minY, MinimumExtentInches) * (1 + (2 * FrameMargin));
        double scale = Math.Min(area.Width / width, area.Height / height);
        if (!double.IsFinite(scale) || scale <= 0)
        {
            scale = 1;
        }

        var middle = new PointD((minX + maxX) / 2, (minY + maxY) / 2);
        var fitted = new Point(area.Center.X - (middle.X * scale), area.Center.Y - (middle.Y * scale));
        var zoomed = new Point(area.Center.X + ((fitted.X - area.Center.X) * Zoom), area.Center.Y + ((fitted.Y - area.Center.Y) * Zoom));
        return (scale * Zoom, zoomed + pan);
    }

    private static double Distance(Point a, Point b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    private static double Distance(PointD a, PointD b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    private static double DistanceToSegment(Point p, Point a, Point b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, length = (dx * dx) + (dy * dy);
        double t = length == 0 ? 0 : Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / length, 0, 1);
        return Distance(p, new Point(a.X + (t * dx), a.Y + (t * dy)));
    }
}
