using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Rendering;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.App;

/// <summary>What a tap on the image does.</summary>
public enum MarkingTool
{
    /// <summary>Drag to move the view. Always available with the middle button or two fingers' worth of patience.</summary>
    Pan,

    /// <summary>
    /// Tap two points a known distance apart (NOTES-FROM-PLANNING.md entry 21 section 4, the fast scale). The line is drawn as it is
    /// made and either end can be dragged, before and after the length is used (entry 39 section 3).
    /// </summary>
    Length,

    /// <summary>Tap four corners of a known rectangle, top left first and around (entry 21 section 4, the accurate scale); any corner can be dragged.</summary>
    Rectangle,

    /// <summary>Tap the point of aim.</summary>
    Aim,

    /// <summary>
    /// Press on an impact, drag it to where it belongs, and let go to set it; it snaps to the hole under it then (entry 39 section 4), unless
    /// Snap to holes is off or Alt is held (entry 499). A shot already placed and dragged with Select is put exactly where it is let go.
    /// </summary>
    Impact,

    /// <summary>Tap a shot to select it, drag it to move it, then tap a bull to assign it there (DESIGN.md section 13); drag an end of the scale to adjust it.</summary>
    Select,

    /// <summary>
    /// Entry 228 section 1: on a target GroupLab did not print, tap each bull's aim point to place it, drag one to move it, and Delete takes
    /// the chosen one away. Shots go to their nearest bull.
    /// </summary>
    Bulls,

    /// <summary>Entry 228 section 1.2: draw round several shots, then tap a bull, and they all go to it.</summary>
    Lasso,
}

/// <summary>
/// The image with everything marked on it, and the taps that mark it. It holds a view (a zoom and an offset), the taps of a scale
/// reference being made or waiting for its size, and an impact being placed; every mark itself lives in the <see cref="MarkingSession"/>,
/// so undo covers it, and so does the view's rotation, which the canvas follows. Every position it hands the session is in stored pixels,
/// whatever the rotation.
/// <para>
/// Nothing here needs a mouse. Every action is a single tap or a drag, which a finger does as well as a pointer, and zoom has
/// buttons as well as the wheel: entry 21 section 6 asks that the marking screen not be gratuitously desktop-only.
/// </para>
/// <para>
/// Every mark is legible on a photograph of a target, NOTES-FROM-PLANNING.md entry 39 section 5, drawn as <see cref="Marks"/> draws it
/// (entry 42 section 5): a two tone stroke in the mark's own colour. An impact is a ring at the calibre's diameter once the calibre and
/// the scale are known, because it is a measurement and an oversized mark hides the thing it marks. A hole that reads too large for the
/// calibre is ringed again in alert at the size it reads, so the disagreement is visible on the image (entry 46 section 1).
/// </para>
/// </summary>
public sealed class MarkingCanvas : Control, ICustomHitTest
{
    // The rule every length on this canvas follows, NOTES-FROM-PLANNING.md entries 98 section 2 and 101 section 3:
    //
    //   A target the person is aiming at is measured on the paper. A minimum the person has to see is measured on the screen.
    //
    // A target is anything a tap or a click has to land on: the snap's reach, a shot's hit area, a bull's click area. It is sized in sheet
    // units, from the hole, the ring or the bull spacing, so it covers the same paper at every zoom and no change to the window's layout can
    // move it. The only screen quantity allowed inside a target is the pointing tolerance, because a person's aim misses by screen pixels.
    // A minimum is anything that has to stay visible: a mark's stroke, its smallest drawn radius, the gap between a ring and its alert ring,
    // a label's plate. It is in screen pixels, so it never shrinks below what an eye can resolve when the view zooms out.
    // Anything measured in the wrong one of the two breaks the first time a layout moves: the snap was, and a timeline strip taking height
    // from the image was enough to pull taps onto the neighbouring hole. The constants below are all minimums or pointing tolerances.
    // HitRadius is the whole reach only for a target with no size on the paper, a scale reference's end point, where there is nothing but
    // aim; everywhere else it is a floor under a reach measured on the paper. Without a scale there are no sheet units at all, and the
    // snap falls back to it until one is set.
    private const double MarkRadius = 11, HitRadius = 18, EndRadius = 4, MinimumImpactRadius = 3;

    /// <summary>
    /// How far a person's aim is off, in screen pixels, NOTES-FROM-PLANNING.md entry 98 section 2. It is the one part of the snap that is a
    /// screen quantity, because a finger or a mouse misses by pixels whatever the zoom; the hole's own extent, in sheet units, is the rest.
    /// </summary>
    private const double PointingTolerance = 4;

    private Bitmap? bitmap;
    private GrayImage? value;

    // The image's size in its own pixels, from the decode the pipeline measures, never from the bitmap: a bitmap's size follows the
    // file's DPI tag and would scale every mark with it.
    private double imageWidth, imageHeight;
    private double zoom = 1;
    private Vector offset;
    private int turns;
    private Point? panFrom;
    private int? dragging;

    // Entry 417: the hole pressed while a bull is chosen, given or taken on release unless it was dragged.
    private (int Bull, int Shot)? pickTap;
    private PointD dragAt;

    /// <summary>The shot the arrow keys are moving in a run of presses, and when the last press was: entry 447 section 1.</summary>
    private int? nudging;

    private DateTime nudgedAt;

    // Entry 228: a bull being dragged, and a lasso being drawn.
    private int? draggingBull;
    private PointD bullDragAt;
    private readonly List<PointD> lasso = [];

    /// <summary>The colours of the bulls placed by hand, one after another, so a shot on the wrong bull shows up as the wrong colour.</summary>
    internal static readonly IBrush[] BullColours = [.. Tokens.BullMarks.Select(c => (IBrush)new SolidColorBrush(c))];

    /// <summary>The bull placed by hand that is chosen, which Delete takes away.</summary>
    public int? ChosenBull { get; set; }

    /// <summary>The shots the lasso holds, waiting for a bull to be tapped.</summary>
    public IReadOnlySet<int> Lassoed { get; private set; } = new HashSet<int>();

    /// <summary>Whether a marking's bulls were placed by hand rather than read from a GroupLab sheet.</summary>
    internal static bool PlacedByHand(MarkingState state) => state.Bulls.Count > 0 && state.Scale is not SheetReference && state.Bulls.All(b => b.Declared is null);

    private static IBrush ColourOf(MarkingState state, int bull)
    {
        int at = state.Bulls.FindIndex(b => b.Index == bull);
        return BullColours[Math.Max(0, at) % BullColours.Length];
    }
    private readonly List<PointD> pending = [];
    private readonly List<PointD> awaiting = [];
    private PointD? hover;
    private (Handle Kind, int Index)? handle;
    private PointD handleAt;
    private PointD? placing;

    /// <summary>Whether Alt (Option on a Mac) was held at the last pointer event, so the preview shows what letting go will do (entry 499).</summary>
    private bool altHeld;

    /// <summary>
    /// Entry 499 section 2: Snap to holes, on by default. Off, a new impact goes exactly where it is let go, and the preview while pressing is
    /// a ring at the pointer with no dashed line. Alt held does the same for one placement whatever this says.
    /// </summary>
    public bool SnapToHoles { get; set; } = true;

    /// <summary>Which scale points a dragged end belongs to: one being made, one waiting for its size, or the reference in use.</summary>
    private enum Handle
    {
        Pending,
        Awaiting,
        Committed,
    }

    /// <summary>
    /// Entry 531, request 105: a control Avalonia draws nothing for has no part in what a screen reader is told, so NVDA said nothing when Tab
    /// reached the picture, whatever its name. It is told of as an image, with that name.
    /// </summary>
    protected override Avalonia.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new PicturePeer(this);

    private sealed class PicturePeer(MarkingCanvas owner) : Avalonia.Automation.Peers.ControlAutomationPeer(owner)
    {
        protected override Avalonia.Automation.Peers.AutomationControlType GetAutomationControlTypeCore() => Avalonia.Automation.Peers.AutomationControlType.Image;

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }

    public MarkingCanvas()
    {
        ClipToBounds = true;
        Focusable = true;
        // Entry 447 section 2: what a screen reader says when Tab reaches the picture.
        Avalonia.Automation.AutomationProperties.SetName(this, "The picture. With a hole selected the arrow keys move it, and otherwise they move the view");
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();

        // Entry 166 section 3: a Mac trackpad's pinch, and a touch screen's two finger pinch.
        AddHandler(PointerTouchPadGestureMagnifyEvent, (_, e) =>
        {
            double magnification = e.Delta.X != 0 ? e.Delta.X : e.Delta.Y;
            DiagnosticLog.Debug("input.magnify", ("delta", magnification));
            Magnify(magnification, e.GetPosition(this));
            e.Handled = true;
        });
        GestureRecognizers.Add(new PinchGestureRecognizer());
        AddHandler(PinchEvent, (_, e) =>
        {
            DiagnosticLog.Debug("input.pinch", ("scale", e.Scale));
            if (pinchScale > 0 && e.Scale > 0)
            {
                ZoomBy(e.Scale / pinchScale, e.ScaleOrigin);
            }

            pinchScale = e.Scale;
            e.Handled = true;
        });
        AddHandler(PinchEndedEvent, (_, _) => pinchScale = 1);
    }

    /// <summary>The pinch's scale at its last step: Avalonia reports it against where the fingers started, and the zoom takes the change.</summary>
    private double pinchScale = 1;

    /// <summary>A trackpad's magnify step, zoomed about the pointer.</summary>
    internal void Magnify(double magnification, Point about) => ZoomBy(SheetGestures.MagnifyFactor(magnification), about);

    public MarkingSession? Session { get; set; }

    public MarkingTool Tool
    {
        get;
        set
        {
            field = value;
            pending.Clear();
            hover = null;
            placing = null;
            InvalidateVisual();
        }
    } = MarkingTool.Pan;

    /// <summary>The selected shot, if any.</summary>
    public int? Selected { get; set; }

    /// <summary>
    /// Entry 376 section A4: the bull lit with its holes and the lines between them, chosen by clicking the bull, one of its holes or a line,
    /// or a row of Bull by bull. Without it, the selected shot's bull is lit.
    /// </summary>
    public int? LitBull { get; set; }

    /// <summary>Entry 407 section 1.1: the lines from each bull to its holes, on unless a person hid them with "Lines to bulls".</summary>
    public bool LinesToBulls { get; set; } = true;

    /// <summary>
    /// Entry 407 section 1.3: the bull chosen with a click, whose ring and lines are blue while every other bull dims; a click on a hole then
    /// gives it to this bull or takes it away. Null while none is.
    /// </summary>
    public int? PickingBull { get; private set; }

    /// <summary>Raised when a bull is chosen or the choosing ends, and when a click gives a hole to it or takes one away.</summary>
    public event EventHandler? PickingChanged;

    /// <summary>Chooses a bull to give holes to, or with null ends the choosing: Done, Escape, or a click on the chosen bull again.</summary>
    public void Pick(int? bull)
    {
        PickingBull = bull;
        LitBull = bull;
        if (bull is not null)
        {
            Selected = null;
        }

        PickingChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }

    /// <summary>
    /// Entry 407 section 2: while the Groups panel is taking taps on bulls ("tap the bulls that took two", "Wrong? Tap them"), a click anywhere
    /// in a bull's share of the sheet goes to it, with the bull's index, instead of choosing the bull or a hole. Null otherwise.
    /// </summary>
    public Action<int>? BullTapTaker { get; set; }

    /// <summary>Entry 407 section 2.2: words drawn beside the sheet's rows or columns, the load each carries, at image points.</summary>
    public IReadOnlyList<(PointD At, string Text)> SideLabels { get; set; } = [];

    private bool ClickForBullTaps(MarkingSession session, Point position)
    {
        if (BullTapTaker is not { } take)
        {
            return false;
        }

        if (BullAt(session.State, position) is { } bull)
        {
            take(bull.Index);
            InvalidateVisual();
        }

        return true;
    }

    /// <summary>A click while a bull is chosen: on a hole gives or takes it, on the chosen bull ends, on another bull chooses that one.</summary>
    private bool ClickWhilePicking(MarkingSession session, Point position, PointerPressedEventArgs? press = null)
    {
        if (PickingBull is not { } bull)
        {
            return false;
        }

        var state = session.State;
        if (OnBullItself(state, position) is { } onBull)
        {
            Pick(onBull == bull ? null : onBull);
        }
        else if (state.Shots.Where(x => x.IsShot && Distance(ToControl(x.Image), position) <= ShotReach(state, x)).MinBy(x => Distance(ToControl(x.Image), position)) is { } hole)
        {
            // NOTES-FROM-PLANNING.md entry 417, Quack: with a bull chosen, a hole could no longer be dragged, and a click on a bull with no hole
            // marked on it, as a missed hole's bull is, chooses one. So a press on a hole starts a drag as it always has: let go where it was
            // pressed and it is a tap, which gives the hole to the chosen bull or takes it away; move it and the hole moves.
            if (press is null)
            {
                // A click already let go of, as the hand tool's: nothing to drag.
                Notice?.Invoke(this, BullChoosing.Tap(session, bull, hole.Id));
                PickingChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                dragging = hole.Id;
                dragAt = hole.Image;
                pickTap = (bull, hole.Id);
                press.Pointer.Capture(this);
            }
        }
        else if (BullAt(state, position) is { } other)
        {
            Pick(other.Index == bull ? null : other.Index);
        }

        return true;
    }

    /// <summary>The bull lit now: <see cref="LitBull"/>, or the selected shot's.</summary>
    internal int? Lit(MarkingState state) => LitBull ?? (Selected is { } id ? state.Find(id)?.Bull : null);

    /// <summary>
    /// Entry 376 section A4: what a click lights. A hole, then the line from a bull to one of its holes, then the bull; null where none is
    /// near. The shot is the one held or reached by its line.
    /// </summary>
    private (int? Shot, int? Bull)? LightAt(MarkingState state, Point position)
    {
        if (state.Shots.Where(x => x.IsShot && Distance(ToControl(x.Image), position) <= ShotReach(state, x)).MinBy(x => Distance(ToControl(x.Image), position)) is { } shot)
        {
            return (shot.Id, shot.Bull);
        }

        var onLine = state.Shots.Where(x => x.IsShot && x.Bull is not null)
            .Select(x => (Shot: x, Bull: state.Bulls.FirstOrDefault(b => b.Index == x.Bull)))
            .Where(x => x.Bull is not null)
            .Select(x => (x.Shot, x.Bull, Away: FromSegment(position, ToControl(x.Bull!.Image), ToControl(x.Shot.Image))))
            .Where(x => x.Away <= PointingTolerance)
            .Select(x => ((MarkedShot Shot, BullAim Bull, double Away)?)(x.Shot, x.Bull!, x.Away))
            .MinBy(x => x!.Value.Away);
        // Issue 25: MinBy over value tuples throws on an empty sequence, so a click with no line near it crashed; as nullable it is null.
        if (onLine is { } near)
        {
            return (near.Shot.Id, near.Bull.Index);
        }

        return state.Bulls.Where(b => Distance(ToControl(b.Image), position) <= 2 * HitRadius).MinBy(b => Distance(ToControl(b.Image), position)) is { } bull ? (null, bull.Index) : null;
    }

    /// <summary>
    /// Entry 407 section 1.3: a click on a bull's own center, nearer it than any hole. Every line starts there, so the bull is looked for before
    /// the lines are, within the reach a bull has always had.
    /// </summary>
    private int? OnBullItself(MarkingState state, Point position)
    {
        var bull = state.Bulls.Where(b => Distance(ToControl(b.Image), position) <= 2 * HitRadius).MinBy(b => Distance(ToControl(b.Image), position));
        var hole = state.Shots.Where(x => x.IsShot && Distance(ToControl(x.Image), position) <= ShotReach(state, x)).MinBy(x => Distance(ToControl(x.Image), position));
        return bull is not null && (hole is null || Distance(ToControl(bull.Image), position) < Distance(ToControl(hole.Image), position)) ? bull.Index : null;
    }

    /// <summary>How far a point is from the segment between two others, on screen.</summary>
    private static double FromSegment(Point p, Point a, Point b)
    {
        var ab = b - a;
        double length = (ab.X * ab.X) + (ab.Y * ab.Y);
        double t = length == 0 ? 0 : Math.Clamp((((p.X - a.X) * ab.X) + ((p.Y - a.Y) * ab.Y)) / length, 0, 1);
        return Distance(p, a + (ab * t));
    }

    /// <summary>
    /// The bulls a person has chosen, NOTES-FROM-PLANNING.md entry 115 section 2, so a load can be set on a row of them at once. It is the
    /// window's, since the load field beside the canvas reads it.
    /// </summary>
    public IReadOnlySet<int> SelectedBulls { get; set; } = new HashSet<int>();

    /// <summary>Raised when the select tool picks a bull with no shot held: the bull's index, and whether it joins the chosen ones.</summary>
    public event EventHandler<(int Bull, bool Add)>? BullClicked;

    /// <summary>Marks found and set aside, sighters that are not being analysed (entry 105 section 8): drawn faint and unlabelled.</summary>
    public IReadOnlySet<int> SetAside { get; set; } = new HashSet<int>();

    /// <summary>Printed markers the registration expected and did not find, image pixels, drawn so the user sees what is missing.</summary>
    public IReadOnlyList<PointD> MissingMarkers { get; set; } = [];

    /// <summary>
    /// Shots whose hole reads too large for the group's calibre (entry 24 section 5 point 3), each with the extent it reads across in
    /// inches. Each is ringed again in alert at that measured size, so an oversized hole looks oversized on the image and not only in the
    /// text (NOTES-FROM-PLANNING.md entry 46 section 1).
    /// </summary>
    /// <summary>How far outside a mark the detector's alert ring is drawn, screen pixels.</summary>
    private const double AlertRingGap = 4;

    /// <summary>
    /// The shots the detector flagged as oversized, NOTES-FROM-PLANNING.md entry 82 section 6, with whether the flag is tentative: an alert ring
    /// just outside the mark, and a faint one when the size behind it came from too few marks.
    /// </summary>
    public IReadOnlyDictionary<int, bool> DetectorFlags { get; set; } = new Dictionary<int, bool>();

    /// <summary>
    /// The flagged shots placed on the hole inside a larger mark, NOTES-FROM-PLANNING.md entry 318 section 1: their ring is amber, the colour
    /// of something for the person to check, where a mark that may be two holes stays in the alert colour.
    /// </summary>
    public IReadOnlySet<int> JoinedFlags { get; set; } = new HashSet<int>();

    /// <summary>
    /// The shots the review queue still wants a decision on, drawn amber, and the one the editor is on now, whose line to its bull is drawn
    /// amber and dashed as the concept draws it (NOTES-FROM-PLANNING.md entry 97 section 1).
    /// </summary>
    public IReadOnlySet<int> NeedsPerson { get; set; } = new HashSet<int>();

    public int? ReviewShot { get; set; }

    /// <summary>
    /// The stage the timeline is on: where each thing it rejected was, in image pixels, drawn faint, and the one a person clicked, drawn amber
    /// and ringed so it can be found (DESIGN.md section 19 [r3]: clicking a rejection highlights it on the image).
    /// </summary>
    public IReadOnlyList<PointD> StageRejections { get; set; } = [];

    public PointD? Highlight { get; set; }

    /// <summary>
    /// The picture of the stage the timeline is on, DESIGN.md section 19 [r3] and NOTES-FROM-PLANNING.md entry 98 section 5, drawn in the
    /// image's own pixels: the residual of the difference stage in place of the photograph, where the printed artwork has vanished and the
    /// holes are what is left; the markers the fiducial stage found, outlined; and each registration corner ringed by how far the fit left it.
    /// </summary>
    public Avalonia.Media.Imaging.Bitmap? StageImage { get; set; }

    public IReadOnlyList<IReadOnlyList<PointD>> StageMarkers { get; set; } = [];

    public IReadOnlyList<(PointD Image, double RadiusPixels, bool Inlier)> StageCorners { get; set; } = [];

    /// <summary>Raised when two taps complete a reference length; the window asks for its size.</summary>
    public event EventHandler<IReadOnlyList<PointD>>? LengthTapped;

    /// <summary>Raised when four taps complete a reference rectangle; the window asks for its size.</summary>
    public event EventHandler<IReadOnlyList<PointD>>? RectangleTapped;

    /// <summary>Raised when the selection changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Entry 422: what a click on the picture did, raised after the selection or the choosing has changed.</summary>
    public event EventHandler<PictureClick>? Clicked;

    /// <summary>Raised with a sentence the user should see about the last action, such as a tap not snapped onto printed artwork.</summary>
    public event EventHandler<string>? Notice;

    /// <summary>
    /// The sheet's printed artwork in image pixels when the image was detected as a GroupLab sheet, so a tap never snaps onto a printed
    /// ring or numeral (NOTES-FROM-PLANNING.md entry 40 section 1). Null otherwise.
    /// </summary>
    public GrayImage? Artwork { get; set; }

    /// <summary>The taps of an incomplete scale reference, image pixels.</summary>
    public IReadOnlyList<PointD> PendingTaps => pending;

    /// <summary>
    /// The taps of a scale reference that is complete and waiting for its size, image pixels. It stays drawn and draggable until it is
    /// used, because a measurement you cannot see is one you cannot check (entry 39 section 3).
    /// </summary>
    public IReadOnlyList<PointD> AwaitingTaps => awaiting;

    /// <summary>Where the pointer is over the image while a scale reference is being made, which the line being made is drawn to.</summary>
    internal PointD? Hover => hover;

    /// <summary>
    /// Places a rectangle's four corners as if they had been tapped, top left first and around, and asks for its size: what finding the
    /// paper's edges does (NOTES-FROM-PLANNING.md entry 157 section 4). The corners stay draggable like tapped ones.
    /// </summary>
    public void PlaceRectangle(IReadOnlyList<PointD> corners)
    {
        ArgumentNullException.ThrowIfNull(corners);
        pending.Clear();
        awaiting.Clear();
        awaiting.AddRange(corners);
        InvalidateVisual();
        RectangleTapped?.Invoke(this, [.. awaiting]);
    }

    /// <summary>Forgets a completed scale reference once it has been used; the reference in use is drawn from the session.</summary>
    public void ClearAwaiting()
    {
        awaiting.Clear();
        InvalidateVisual();
    }

    /// <summary>
    /// The picture shown and the frame every mark is measured in, which is the working copy's size where the picture was read reduced: Share
    /// A draws the same picture over the same marks (NOTES-FROM-PLANNING.md entry 280 section 2).
    /// </summary>
    internal (Bitmap? Picture, double Width, double Height) Frame => (bitmap, imageWidth, imageHeight);

    public void SetImage(Bitmap? image, GrayImage? valueImage)
    {
        bitmap?.Dispose();
        bitmap = image;
        value = valueImage;
        imageWidth = valueImage?.Width ?? image?.PixelSize.Width ?? 0;
        imageHeight = valueImage?.Height ?? image?.PixelSize.Height ?? 0;
        pending.Clear();
        awaiting.Clear();
        hover = null;
        placing = null;
        handle = null;
        Selected = null;
        MissingMarkers = [];
        Artwork = null;
        FitToView();
    }

    /// <summary>The view's zoom, screen pixels per image pixel, and its offset, for the headless tests of the target tabs.</summary>
    internal (double Zoom, Vector Offset) View => (zoom, offset);

    /// <summary>
    /// Several targets open at once (planning, 2026-10-07): the picture and the view of the target leaving the screen, handed to its tab and
    /// taken off the canvas without being disposed, because the tab still owns it. The canvas is left empty.
    /// </summary>
    internal CanvasView TakeView()
    {
        var view = new CanvasView(bitmap, value, imageWidth, imageHeight, zoom, offset, Artwork, MissingMarkers);
        bitmap = null;
        value = null;
        imageWidth = imageHeight = 0;
        zoom = 1;
        offset = default;
        ForgetGesture();
        Artwork = null;
        MissingMarkers = [];
        InvalidateVisual();
        return view;
    }

    /// <summary>Shows a target's parked picture at the zoom and the place it was left, its session already set.</summary>
    internal void ShowView(CanvasView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (!ReferenceEquals(bitmap, view.Picture))
        {
            bitmap?.Dispose();
        }

        bitmap = view.Picture;
        value = view.Value;
        imageWidth = view.Width;
        imageHeight = view.Height;
        turns = Session?.State.ViewQuarterTurns ?? 0;
        zoom = view.Zoom;
        offset = view.Offset;
        ForgetGesture();
        Artwork = view.Artwork;
        MissingMarkers = view.MissingMarkers;
        InvalidateVisual();
    }

    private void ForgetGesture()
    {
        pending.Clear();
        awaiting.Clear();
        hover = null;
        placing = null;
        handle = null;
        panFrom = null;
        dragging = null;
        Selected = null;
    }

    public void FitToView()
    {
        Fit();
        InvalidateVisual();
    }

    /// <summary>Shows an image point at the centre of the control at a zoom of screen pixels per image pixel, for the screenshots of entry 42 section 7.</summary>
    internal void ShowAt(PointD image, double screenPerImagePixel)
    {
        EnsureView();
        zoom = screenPerImagePixel;
        var display = ViewRotation.ToDisplay(image, turns, imageWidth, imageHeight);
        offset = new Vector((Bounds.Width / 2) - (display.X * zoom), (Bounds.Height / 2) - (display.Y * zoom));
        InvalidateVisual();
    }

    /// <summary>Fits the turned image to the control without asking for a redraw, which may not be asked for during one.</summary>
    private void Fit()
    {
        turns = Session?.State.ViewQuarterTurns ?? 0;
        var (width, height) = ViewRotation.DisplaySize(turns, imageWidth, imageHeight);
        if (bitmap is null || width <= 0 || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            zoom = 1;
            offset = default;
        }
        else
        {
            zoom = Math.Min(Bounds.Width / width, Bounds.Height / height);
            offset = new Vector((Bounds.Width - (width * zoom)) / 2, (Bounds.Height - (height * zoom)) / 2);
        }
    }

    /// <summary>
    /// Entry 465 3B: a part of the picture, two opposite corners in stored image pixels, brought whole into view with <paramref name="margin"/>
    /// screen units round it: at the zoom it is shown at where it fits, smaller where it does not, and moved to the middle of the control.
    /// </summary>
    internal void KeepWhole(PointD topLeft, PointD bottomRight, double margin)
    {
        EnsureView();
        if (bitmap is null || Bounds.Width <= 2 * margin || Bounds.Height <= 2 * margin)
        {
            return;
        }

        PointD[] corners = [topLeft, new(bottomRight.X, topLeft.Y), bottomRight, new(topLeft.X, bottomRight.Y)];
        var shown = corners.Select(c => ViewRotation.ToDisplay(c, turns, imageWidth, imageHeight)).ToList();
        double left = shown.Min(p => p.X), right = shown.Max(p => p.X), top = shown.Min(p => p.Y), bottom = shown.Max(p => p.Y);
        double fits = Math.Min((Bounds.Width - (2 * margin)) / Math.Max(1, right - left), (Bounds.Height - (2 * margin)) / Math.Max(1, bottom - top));
        zoom = Math.Min(zoom, fits);
        offset = new Vector((Bounds.Width / 2) - ((left + right) / 2 * zoom), (Bounds.Height / 2) - ((top + bottom) / 2 * zoom));
        InvalidateVisual();
    }

    /// <summary>Brings an image point to the centre of the control at the current zoom, for the review queue.</summary>
    public void CentreOn(PointD image)
    {
        var at = ToControl(image);
        offset += new Vector((Bounds.Width / 2) - at.X, (Bounds.Height / 2) - at.Y);
        InvalidateVisual();
    }

    /// <summary>Zooms by a factor about a point of the control, the centre when none is given.</summary>
    public void ZoomBy(double factor, Point? about = null)
    {
        EnsureView();
        var at = about ?? new Point(Bounds.Width / 2, Bounds.Height / 2);
        double x = (at.X - offset.X) / zoom, y = (at.Y - offset.Y) / zoom;
        zoom = Math.Clamp(zoom * factor, 0.02, 40);
        offset = new Vector(at.X - (x * zoom), at.Y - (y * zoom));
        InvalidateVisual();
    }

    /// <summary>The whole canvas takes taps, including where nothing is drawn yet, so a first tap on an empty area still marks.</summary>
    public bool HitTest(Point point) => true;

    /// <summary>A control point as stored image pixels, through the view's zoom, offset and rotation.</summary>
    public PointD ToImage(Point control)
    {
        EnsureView();
        return ViewRotation.ToImage(new PointD((control.X - offset.X) / zoom, (control.Y - offset.Y) / zoom), turns, imageWidth, imageHeight);
    }

    /// <summary>A stored image point as a control point, through the view's rotation, zoom and offset.</summary>
    public Point ToControl(PointD image)
    {
        EnsureView();
        var display = ViewRotation.ToDisplay(image, turns, imageWidth, imageHeight);
        return new Point((display.X * zoom) + offset.X, (display.Y * zoom) + offset.Y);
    }

    /// <summary>
    /// Refits the view when the session's rotation has changed, by a button, a key or an undo, before anything is drawn or tapped.
    /// The rotation lives in the session so undo covers it (NOTES-FROM-PLANNING.md entry 26 point 5); the canvas only follows it.
    /// </summary>
    private void EnsureView()
    {
        // Every session change already redraws the canvas through the window, so this only refits.
        if ((Session?.State.ViewQuarterTurns ?? 0) != turns)
        {
            Fit();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (e.PreviousSize.Width <= 0)
        {
            FitToView();
        }
    }

    public override void Render(DrawingContext context)
    {
        var palette = Tokens.For(ActualThemeVariant);
        context.FillRectangle(new SolidColorBrush(palette.Sunk), new Rect(Bounds.Size));
        var paper = new SolidColorBrush(Tokens.Paper);
        var paperEdge = new Pen(new SolidColorBrush(Tokens.PaperEdge), 1);
        if (bitmap is null)
        {
            // Entry 97 section 1: even empty, the document is a sheet of paper on dark chrome, at a letter page's proportions.
            double height = Math.Max(0, Bounds.Height - 48), width = Math.Min(Bounds.Width - 48, height * 8.5 / 11);
            var sheet = new Rect((Bounds.Width - width) / 2, 24, Math.Max(0, width), height);
            context.FillRectangle(paper, sheet);
            context.DrawRectangle(paperEdge, sheet);
            var hint = new FormattedText("Open a photograph or scan of a target to start marking.", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Tokens.Sans), Tokens.BodySize, new SolidColorBrush(Tokens.PaperText));
            context.DrawText(hint, new Point(sheet.X + 24, sheet.Y + 24));
            return;
        }

        // The image is drawn through the same map as every mark, stored pixels to the turned frame, then zoom and offset. The pixels
        // themselves are never turned or re-encoded (entry 26 point 1), and the marks' labels stay upright.
        EnsureView();
        var (xFromX, xFromY, x0, yFromX, yFromY, y0) = ViewRotation.Affine(turns, imageWidth, imageHeight);
        using (context.PushTransform(new Matrix(xFromX * zoom, yFromX * zoom, xFromY * zoom, yFromY * zoom, (x0 * zoom) + offset.X, (y0 * zoom) + offset.Y)))
        {
            // Entry 93 section 2 and entry 97 section 1: the document is light and the application is dark, so the image sits on a paper
            // mount a little larger than itself, edged by one line, rather than straight on the chrome.
            double margin = 0.015 * Math.Max(imageWidth, imageHeight);
            var mount = new Rect(-margin, -margin, imageWidth + (2 * margin), imageHeight + (2 * margin));
            context.FillRectangle(paper, mount);
            context.DrawRectangle(new Pen(paperEdge.Brush, 1 / Math.Max(zoom, 1e-6)), mount);
            context.DrawImage(StageImage ?? bitmap, new Rect(0, 0, imageWidth, imageHeight));
        }

        if (Session is not { } session)
        {
            return;
        }

        var state = session.State;
        foreach (var quad in StageMarkers)
        {
            for (int i = 0; i < quad.Count; i++)
            {
                Marks.Line(context, Marks.Found, ToControl(quad[i]), ToControl(quad[(i + 1) % quad.Count]));
            }
        }

        foreach (var (at, radius, inlier) in StageCorners)
        {
            Marks.Ring(context, inlier ? Marks.Found : Marks.Alert, ToControl(at), Math.Max(2, radius * zoom), 1);
        }

        foreach (var rejected in StageRejections)
        {
            Marks.Saltire(context, Marks.Faint, ToControl(rejected), 5);
        }

        if (Highlight is { } highlighted)
        {
            var h = ToControl(highlighted);
            Marks.Ring(context, Marks.NeedsPerson, h, 14, Tokens.MarkSelectedCoreWidth);
            Marks.Ring(context, Marks.NeedsPerson, h, 22, 1, Marks.Dashed);
            Marks.Saltire(context, Marks.NeedsPerson, h, 6, Tokens.MarkSelectedCoreWidth);
        }
        foreach (var marker in MissingMarkers)
        {
            Marks.Saltire(context, Marks.Alert, ToControl(marker), 9, 2);
        }

        // Entry 535 section 2: a sighter bull is faded and its ring dashed, under everything drawn on it.
        LookInk.Bulls(context, Looks(state, [], null), state.Shots.Where(s => s.IsShot).Select(s => new TagHole(s.Id, new PointD(ToControl(s.Image).X, ToControl(s.Image).Y), ImpactRadius(state, s.Image, s.MeasuredDiameterInches), s.Bull, 0, 0)), fade: !SightersAnalysed);
        bool byHand = PlacedByHand(state);
        var bullInk = new Dictionary<int, IBrush>();
        if (lasso.Count > 1)
        {
            for (int i = 1; i < lasso.Count; i++)
            {
                Marks.Line(context, Marks.Selected, ToControl(lasso[i - 1]), ToControl(lasso[i]), 1.5, Marks.Dashed);
            }
        }

        foreach (var bull in state.Bulls.Where(_ => byHand))
        {
            // Entry 228 section 1.1: a bull placed by hand is a ring and its number in its own colour, drawn where it is being dragged to.
            var c = ToControl(draggingBull == bull.Index ? bullDragAt : bull.Image);
            var colour = ColourOf(state, bull.Index);
            Marks.Ring(context, colour, c, 16, ChosenBull == bull.Index ? Tokens.MarkSelectedCoreWidth : Tokens.MarkCoreWidth);
            Marks.Cross(context, colour, c, 6);
            bullInk[bull.Index] = colour;
        }

        int? lit = Lit(state);
        foreach (var bull in state.Bulls.Where(_ => !byHand))
        {
            var c = ToControl(bull.Image);
            // Entry 115 section 2: a chosen bull is ringed, so a row picked for a load can be seen as one; entry 376 section A4, so is the lit one.
            // Entry 407 section 1.3: the bull chosen to give holes to is ringed in blue, and the others dim.
            if (PickingBull is { } picking)
            {
                bool mine = picking == bull.Index;
                Marks.Cross(context, mine ? Marks.Chosen : Marks.Dimmed, c, 8);
                if (mine)
                {
                    Marks.Ring(context, Marks.Chosen, c, 13, Tokens.MarkSelectedCoreWidth);
                }

                bullInk[bull.Index] = mine ? Marks.Chosen : Marks.Dimmed;
                continue;
            }

            bool chosen = SelectedBulls.Contains(bull.Index) || lit == bull.Index;
            Marks.Cross(context, chosen ? Marks.Selected : Marks.Faint, c, 8);
            if (chosen)
            {
                Marks.Ring(context, Marks.Selected, c, 13, Tokens.MarkSelectedCoreWidth);
            }

            bullInk[bull.Index] = chosen ? Marks.Selected : Marks.Faint;
        }

        foreach (var (at, text) in SideLabels)
        {
            Marks.Label(context, text, Marks.Teal, ToControl(at));
        }

        // The scale: the reference in use, one complete and waiting for its size, and one being made, each a teal line with a filled circle at
        // every end, and the one being made drawn out to the pointer (entry 39 section 3, entry 42 section 5).
        var committed = ScalePoints(state.Scale);
        DrawReference(context, [.. committed.Select((p, i) => Shown(Handle.Committed, i, p))], closed: committed.Count == 4);
        DrawReference(context, [.. awaiting.Select((p, i) => Shown(Handle.Awaiting, i, p))], closed: awaiting.Count == 4);
        var making = pending.Select((p, i) => Shown(Handle.Pending, i, p)).ToList();
        DrawReference(context, making, closed: false);
        if (making.Count > 0 && hover is { } towards && handle is null && Tool is MarkingTool.Length or MarkingTool.Rectangle)
        {
            Marks.Line(context, Marks.Teal, ToControl(making[^1]), ToControl(towards), dash: Marks.Dashed);
            Marks.Dot(context, Marks.Teal, ToControl(towards), EndRadius);
        }

        // The point of aim is a cross, never a circle, so it never reads as a shot (entry 42 section 5).
        if (state.PointOfAim is { } aim)
        {
            Marks.Cross(context, Marks.Teal, ToControl(aim), 14, 2);
        }

        // NOTES-FROM-PLANNING.md entry 75: a shot carries its bull's number and nothing else, and a doubled bull or a shot with no bull is
        // drawn in the alert colour so it looks as abnormal as it is. A plain group has no printed numbers, and its marks carry none.
        var labels = ShotLabels.For(state).ToDictionary(l => l.ShotId);
        var lines = BullLines.For(state).ToDictionary(l => l.Shot);
        var tagHoles = new List<TagHole>();
        var unsure = new List<int>();
        var tagWords = new Dictionary<int, (string Text, IBrush Ink)>();
        foreach (var shot in state.Shots)
        {
            var at = dragging == shot.Id ? dragAt : shot.Image;
            var c = ToControl(at);
            if (shot.NotAShot)
            {
                Marks.Saltire(context, Marks.Faint, c, 6);
                tagHoles.Add(new TagHole(shot.Id, new PointD(c.X, c.Y), 6, null, 0, 0));
                continue;
            }

            // NOTES-FROM-PLANNING.md entry 105 section 8: a sighter's mark while sighters are not analysed is found and set aside, drawn gray
            // (entry 535) and unlabelled so it does not read as work. It is still a mark, and selecting it still works.
            if (SetAside.Contains(shot.Id) && shot.Id != Selected)
            {
                double aside = ImpactRadius(state, at, shot.MeasuredDiameterInches);
                LookInk.Hole(context, LookInk.For(BullLook.Sighter)!, c, aside, shot.Exclusion is not null);
                tagHoles.Add(new TagHole(shot.Id, new PointD(c.X, c.Y), aside, null, 0, 0));
                continue;
            }

            bool selected = shot.Id == Selected;
            bool lights = PickingBull is null && lit is not null && shot.Bull == lit;
            bool mine = PickingBull is { } picked && shot.Bull == picked;
            IBrush colour = mine ? Marks.Chosen
                : PickingBull is not null ? Marks.Dimmed
                : lights || Lassoed.Contains(shot.Id) ? Marks.Selected
                : NeedsPerson.Contains(shot.Id) && shot.Exclusion is null ? Marks.NeedsPerson
                : BullLooks.Of(state, shot) == BullLook.ByHand ? LookInk.For(BullLook.ByHand)!
                : shot.Exclusion is not null ? Marks.Excluded
                : byHand && shot.Bull is { } own ? ColourOf(state, own)
                : shot.Provenance == ShotProvenance.Automatic ? Marks.Found
                : Marks.Placed;
            double radius = ImpactRadius(state, at, shot.MeasuredDiameterInches);
            if (lines.TryGetValue(shot.Id, out var line) && (LinesToBulls || mine))
            {
                // Entry 376 section A3: a thin line from the bull's centre to each hole given to it, so which bull a shot belongs to is
                // never a guess; the lit bull's lines in the selection colour (section A4), the one under review in the review colour.
                // Entry 407 section 1: always on unless "Lines to bulls" hides them; an unsure one dashed in orange with a "?" by its hole,
                // and while a bull is chosen its lines blue and every other line dimmed.
                bool now = ReviewShot == shot.Id;
                var from = ToControl(line.From);
                var dash = line.Unsure ? Marks.Dashed : null;
                if (mine)
                {
                    Marks.Line(context, Marks.Chosen, from, c, Tokens.MarkSelectedCoreWidth);
                }
                else if (PickingBull is not null)
                {
                    Marks.Line(context, Marks.Dimmed, from, c, 1, dash);
                }
                else if (now || lights)
                {
                    Marks.Line(context, now ? Marks.NeedsPerson : Marks.Selected, from, c, Tokens.MarkCoreWidth, dash);
                }
                else
                {
                    Marks.Line(context, line.Unsure ? Marks.Unsure : Marks.Faint, from, c, line.Unsure ? Tokens.MarkCoreWidth : 1, dash);
                }

                if (line.Unsure && PickingBull is null)
                {
                    // Entry 505 section 3.2: drawn once the tags are placed, where it lies on none of them.
                    unsure.Add(shot.Id);
                }
            }

            if (dragging == shot.Id)
            {
                // Entry 309 section 3.4: a hole being dragged leaves a dashed ghost where it was, with a dashed line to where it is going.
                var from = ToControl(shot.Image);
                Marks.Ring(context, Marks.Faint, from, ImpactRadius(state, shot.Image, shot.MeasuredDiameterInches), 1, Marks.Dashed);
                Marks.Line(context, Marks.Faint, from, c, 1, Marks.Dashed);
            }

            if (ReferenceEquals(colour, LookInk.For(BullLook.ByHand)))
            {
                LookInk.Hole(context, colour, c, radius, shot.Exclusion is not null);
            }
            else
            {
                Marks.Ring(context, colour, c, radius, selected ? Tokens.MarkSelectedCoreWidth : Tokens.MarkCoreWidth, shot.Exclusion is null ? null : Marks.Dashed);
            }

            if (MeasuredRadius(state, at, shot.MeasuredDiameterInches) is { } measured)
            {
                // Entry 76 section 4, turned round by entry 309 section 3.4: the size the detector measured beside the calibre's circle, faint
                // and dashed, so the comparison behind a size warning is visible rather than only described.
                Marks.Ring(context, Marks.Faint, c, measured, dash: Marks.Dashed);
            }
            if (DetectorFlags.TryGetValue(shot.Id, out bool tentative))
            {
                Marks.Ring(context, JoinedFlags.Contains(shot.Id) ? Marks.NeedsPerson : tentative ? Marks.Faint : Marks.Alert, c, radius + AlertRingGap, tentative ? 1 : Tokens.MarkCoreWidth, Marks.Dashed);
            }

            Marks.Dot(context, colour, c, 1);
            var label = labels[shot.Id];
            string text = string.Join(" ", new[] { label.Text, shot.Exclusion is null ? null : "excluded" }.Where(t => t is not null));
            // Entry 465 section 1A: the tag is kept clear of the hole's circle, its flag ring, and for the selected shot the selection's
            // ring and ticks; where it goes is decided once every hole is known.
            double clear = selected ? radius + Tokens.SelectionGap + Tokens.SelectionArm : DetectorFlags.ContainsKey(shot.Id) ? radius + AlertRingGap : radius;
            var (tagWidth, tagHeight) = text.Length > 0 ? Marks.TagSize(text) : (0, 0);
            tagHoles.Add(new TagHole(shot.Id, new PointD(c.X, c.Y), clear, shot.Bull, tagWidth, tagHeight));
            if (text.Length > 0)
            {
                tagWords[shot.Id] = (text, label.Abnormal && !selected ? Marks.Alert : colour);
            }
        }

        // Entry 465 section 1A: each bull's number outside its outer ring at the top left, plain and muted, and each hole's tag just outside
        // the ring where it lies on nothing else, the tags of several holes on one bull in a column on short leader lines.
        var tagBulls = state.Bulls.Where(b => bullInk.ContainsKey(b.Index)).Select(b =>
        {
            var c = ToControl(byHand && draggingBull == b.Index ? bullDragAt : b.Image);
            var (w, h) = Marks.NumberSize(b.Label);
            return new TagBull(b.Index, new PointD(c.X, c.Y), byHand ? 0 : RingOnScreen(state, b), w, h);
        }).ToList();
        var tags = MarkTags.Place(tagBulls, tagHoles);
        LastTags = (tags, tagHoles);
        foreach (var number in tags.Bulls)
        {
            Marks.Number(context, state.Bulls.First(b => b.Index == number.Index).Label, bullInk[number.Index], number.Box);
        }

        foreach (var tag in tags.Holes)
        {
            var (text, ink) = tagWords[tag.ShotId];
            bool selected = tag.ShotId == Selected;
            if (tag.LeaderFrom is { } from && tag.LeaderTo is { } to)
            {
                Marks.Leader(context, selected ? new SolidColorBrush(Tokens.Selection(ActualThemeVariant).Ink) : ink, from, to);
            }

            Marks.Tag(context, text, ink, tag.Box, ActualThemeVariant, selected);
        }

        LastLooks = Looks(state, tagHoles, tags.Bulls.Select(b => b.Box).Concat(tags.Holes.Select(h => h.Box)));
        LookInk.Tags(context, LastLooks);
        if (unsure.Count > 0)
        {
            var around = tags with { Bulls = [.. tags.Bulls, .. LastLooks.Select(l => new PlacedBullTag(l.Index, l.Tag))] };
            var (qw, qh) = Marks.LabelSize("?");
            foreach (var box in MarkTags.Questions(unsure, qw, qh, around, tagHoles).Values)
            {
                Marks.Label(context, "?", Marks.Unsure, box);
            }
        }

        // An impact being placed is "this one", in amber: a cross where the pointer is, and a ring where it will snap when let go (entry 39 section 4).
        if (placing is { } placed)
        {
            var c = ToControl(placed);
            var snap = Placement(session, placed, altHeld).At;
            var snapped = ToControl(snap);
            Marks.Cross(context, Marks.Selected, c, 10);
            if (Distance(c, snapped) > 1)
            {
                Marks.Line(context, Marks.Selected, c, snapped, 1, Marks.Dashed);
            }

            Marks.Ring(context, Marks.Selected, snapped, ImpactRadius(state, snap, null), dash: Marks.Dashed);
        }

        // Entry 425: the selected shot last, above every other mark and line, in its own ink with a crosshair, so it is found at a glance.
        if (Selected is { } selectedId && state.Shots.FirstOrDefault(s => s.Id == selectedId) is { NotAShot: false } selectedShot)
        {
            var at = dragging == selectedShot.Id ? dragAt : selectedShot.Image;
            double radius = ImpactRadius(state, at, selectedShot.MeasuredDiameterInches);
            // Entry 465 section 1A: an open ring with four short ticks outside it, so the hole itself stays in plain sight.
            Marks.Selection(context, ActualThemeVariant, ToControl(at), radius + Tokens.SelectionGap, radius + Tokens.SelectionGap);
        }
    }

    /// <summary>
    /// Entry 465 section 1A: the radius of the outer printed ring of each bull, in inches by its index, from the sheet's definition; empty on a
    /// target GroupLab did not print, where the tags go round the bull's own holes instead.
    /// </summary>
    public IReadOnlyDictionary<int, double> BullRings { get; set; } = new Dictionary<int, double>();

    /// <summary>What the sheet prints round each bull, for the sighter and by hand tags to keep clear of (entry 535).</summary>
    public BullPrint Print { get; set; } = BullPrint.None;

    /// <summary>Whether sighters are analyzed as a group of their own: their bull then keeps its dashed ring and tag and is not faded.</summary>
    public bool SightersAnalysed { get; set; }

    /// <summary>For the tests: the sighters and bulls marked by hand as last drawn.</summary>
    internal IReadOnlyList<PlacedLook> LastLooks { get; private set; } = [];

    private IReadOnlyList<PlacedLook> Looks(MarkingState state, IReadOnlyList<TagHole> holes, IEnumerable<TagBox>? taken) =>
        BullLooks.Place(state, Print, p => new PointD(ToControl(p).X, ToControl(p).Y), w => LookInk.TagSize(w), holes, taken);

    /// <summary>The bull numbers and hole tags as last drawn, and the holes they keep clear of, for the tests.</summary>
    internal (TagLayout Layout, IReadOnlyList<TagHole> Holes)? LastTags { get; private set; }

    /// <summary>A bull's outer ring radius on screen, or 0 where it is not known.</summary>
    private double RingOnScreen(MarkingState state, BullAim bull) => state.Scale is { } scale && BullRings.TryGetValue(bull.Index, out double inches)
        ? inches * HoleSize.PixelsPerInch(scale, bull.Image) * zoom
        : 0;

    /// <summary>
    /// An impact's ring radius on screen, in sheet units so it scales with the image. NOTES-FROM-PLANNING.md entry 309 section 3.4, Alan: the
    /// circle should match the caliber's diameter, so a correct circle sits on the edge of the hole. So it is the bullet's diameter once the
    /// calibre and the scale are known (entry 42 section 5); before a calibre, a detected shot is drawn at the diameter the detector measured
    /// (entry 76 section 4), and anything else at a fixed ring. Never so small it cannot be seen.
    /// </summary>
    private double ImpactRadius(MarkingState state, PointD image, double? measuredInches) => state.Scale is { } scale && (state.Calibre?.DiameterInches ?? measuredInches) is { } diameter
        ? Math.Max(MinimumImpactRadius, diameter / 2 * HoleSize.PixelsPerInch(scale, image) * zoom)
        : MarkRadius;

    /// <summary>The size the detector measured on screen beside the calibre's circle, when there are both; null otherwise.</summary>
    private double? MeasuredRadius(MarkingState state, PointD image, double? measuredInches) =>
        measuredInches is { } measured && state.Calibre is not null && state.Scale is { } scale
            ? Math.Max(MinimumImpactRadius, measured / 2 * HoleSize.PixelsPerInch(scale, image) * zoom)
            : null;

    /// <summary>The drawn diameters in inches of a shot's impact ring, the measured ring beside it when there is one, and its alert ring when it is flagged; for the tests.</summary>
    internal (double Impact, double? Measured, double? Oversize) RingDiametersInches(int shotId)
    {
        var state = Session?.State;
        if (state?.Shots.FirstOrDefault(s => s.Id == shotId) is not { } shot || state.Scale is not { } scale)
        {
            return (double.NaN, null, null);
        }

        double inchesPerScreenPixel = 1 / (HoleSize.PixelsPerInch(scale, shot.Image) * zoom);
        double impact = ImpactRadius(state, shot.Image, shot.MeasuredDiameterInches);
        double? measured = MeasuredRadius(state, shot.Image, shot.MeasuredDiameterInches);
        double? oversize = DetectorFlags.ContainsKey(shotId) ? impact + AlertRingGap : null;
        return (2 * impact * inchesPerScreenPixel, measured * 2 * inchesPerScreenPixel, oversize * 2 * inchesPerScreenPixel);
    }

    /// <summary>A scale reference's segments and a filled circle at every end.</summary>
    private void DrawReference(DrawingContext context, IReadOnlyList<PointD> points, bool closed)
    {
        for (int i = 1; i < points.Count; i++)
        {
            Marks.Line(context, Marks.Teal, ToControl(points[i - 1]), ToControl(points[i]));
        }

        if (closed)
        {
            Marks.Line(context, Marks.Teal, ToControl(points[^1]), ToControl(points[0]));
        }

        foreach (var point in points)
        {
            Marks.Dot(context, Marks.Teal, ToControl(point), EndRadius);
        }
    }

    /// <summary>A scale point as drawn: where it is being dragged to, when it is the one being dragged.</summary>
    private PointD Shown(Handle kind, int index, PointD point) => handle is { } h && h.Kind == kind && h.Index == index ? handleAt : point;

    /// <summary>The draggable points of the reference in use: a length's two ends or a rectangle's four corners. A registered sheet has none.</summary>
    private static IReadOnlyList<PointD> ScalePoints(ScaleReference? scale) => scale switch
    {
        LengthReference length => [length.A, length.B],
        RectangleReference rectangle => rectangle.Corners,
        _ => [],
    };

    /// <summary>The nearest scale point within reach of a control point, of a reference being made, waiting for its size, or in use.</summary>
    private (Handle Kind, int Index)? HitHandle(MarkingSession session, Point position)
    {
        (Handle Kind, int Index)? best = null;
        double nearest = HitRadius;
        foreach (var (kind, points) in new (Handle, IReadOnlyList<PointD>)[] { (Handle.Pending, pending), (Handle.Awaiting, awaiting), (Handle.Committed, ScalePoints(session.State.Scale)) })
        {
            for (int i = 0; i < points.Count; i++)
            {
                double d = Distance(ToControl(points[i]), position);
                if (d <= nearest)
                {
                    nearest = d;
                    best = (kind, i);
                }
            }
        }

        return best;
    }

    /// <summary>
    /// The snap for an impact at an image point. With a calibre and a scale it reaches one bullet diameter (entry 24 section 5 point 2);
    /// otherwise a finger's width on screen. On a detected sheet it never lands on printed artwork (entry 40 section 1).
    /// </summary>
    /// <summary>Entry 499: where a new impact let go at <paramref name="image"/> goes: the snap, or exactly there with the switch off or Alt held.</summary>
    private SnapResult Placement(MarkingSession session, PointD image, bool alt) => SnapToHoles && !alt ? Snap(session, image) : new SnapResult(image, null);

    private SnapResult Snap(MarkingSession session, PointD image) => value is null
        ? new SnapResult(image, null)
        : Snapping.ToHole(value, image, SnapRadius(session.State, image), Artwork);

    /// <summary>
    /// The snap's reach in image pixels, entry 98 section 2: one hole's extent in sheet units, which no zoom or layout can move, plus the
    /// pointing tolerance in screen pixels. Without a scale there are no sheet units, and the screen-pixel reach is all there is.
    /// </summary>
    internal double SnapRadius(MarkingState state, PointD image) =>
        HoleSize.SnapRadiusPixels(state, image) is { } physical ? physical + (PointingTolerance / zoom) : 2 * HitRadius / zoom;

    /// <summary>
    /// Whether a click is on a shot: within the ring drawn for it, which is its true size and grows with zoom, or within the pointing reach
    /// when the ring is small on screen. A fixed screen radius stopped reaching the rim of a hole once it was zoomed in (entry 98 section 2).
    /// </summary>
    private double ShotReach(MarkingState state, MarkedShot shot) => Math.Max(HitRadius, ImpactRadius(state, shot.Image, shot.MeasuredDiameterInches) + PointingTolerance);

    /// <summary>
    /// Whether a click is on a bull, for click-a-hole-then-a-bull: within half the distance to its nearest neighbour, which is the bull's own
    /// share of the sheet at any zoom, rather than a screen radius that covered several bulls zoomed out and part of one zoomed in.
    /// </summary>
    private BullAim? BullAt(MarkingState state, Point position)
    {
        var nearest = state.Bulls.MinBy(b => Distance(ToControl(b.Image), position));
        if (nearest is null)
        {
            return null;
        }

        double spacing = state.Bulls.Where(b => b.Index != nearest.Index).Select(b => Distance(ToControl(b.Image), ToControl(nearest.Image))).DefaultIfEmpty(6 * HitRadius).Min();
        return Distance(ToControl(nearest.Image), position) <= spacing / 2 ? nearest : null;
    }

    /// <summary>
    /// Whether the picture is zoomed in past fitting the control. Entry 374 section 4: on the phone, a drag to pan a zoomed target moved the
    /// whole page instead, because the page's scroll view took the touch as its own scroll gesture; while zoomed, the picture keeps every drag.
    /// </summary>
    private bool ZoomedIn
    {
        get
        {
            var (width, height) = ViewRotation.DisplaySize(turns, imageWidth, imageHeight);
            return bitmap is not null && width > 0 && height > 0 && zoom > 1.02 * Math.Min(Bounds.Width / width, Bounds.Height / height);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (ZoomedIn)
        {
            e.PreventGestureRecognition();
        }

        nudging = null;
        Focus();
        if (bitmap is null || Session is not { } session)
        {
            return;
        }

        var point = e.GetCurrentPoint(this);
        var image = ToImage(point.Position);
        // Entry 169 section 7: the right button drags the sheet in every tool, as the middle one already did (entry 163). A right click that
        // does not move pans nowhere, so it stays free for a context menu later.
        if (Tool == MarkingTool.Pan || point.Properties.IsMiddleButtonPressed || point.Properties.IsRightButtonPressed)
        {
            panFrom = point.Position;

            // NOTES-FROM-PLANNING.md entry 163 section 1: the default tool pans on a drag over the sheet and selects on a click on a mark,
            // because a new user's first act is to look around and their second is to click what they see. A press only becomes a
            // selection when it is let go close to where it began, so a drag that starts on a mark pans and never moves the mark: entry 143
            // settled that a stray drag must not move a measurement, and only the select tool drags shots.
            panPressedAt = Tool == MarkingTool.Pan && point.Properties.IsLeftButtonPressed ? point.Position : null;
            e.Pointer.Capture(this);
            return;
        }

        switch (Tool)
        {
            case MarkingTool.Length:
            case MarkingTool.Rectangle:
                if (HitHandle(session, point.Position) is { } grabbed)
                {
                    StartHandle(session, grabbed, e);
                    break;
                }

                TapScalePoint(image);
                break;

            case MarkingTool.Aim:
                session.SetPointOfAim(image);
                break;

            case MarkingTool.Bulls:
                if (session.State.Bulls.Where(b => Distance(ToControl(b.Image), point.Position) <= 2 * HitRadius).MinBy(b => Distance(ToControl(b.Image), point.Position)) is { } grabbedBull)
                {
                    draggingBull = grabbedBull.Index;
                    bullDragAt = grabbedBull.Image;
                    ChosenBull = grabbedBull.Index;
                    e.Pointer.Capture(this);
                }
                else
                {
                    ChosenBull = session.AddBull(image);
                }

                SelectionChanged?.Invoke(this, EventArgs.Empty);
                break;

            case MarkingTool.Lasso:
                if (Lassoed.Count > 0 && BullAt(session.State, point.Position) is { } target)
                {
                    int moved = Lassoed.Count;
                    session.AssignBulls([.. Lassoed], target.Index);
                    Lassoed = new HashSet<int>();
                    Notice?.Invoke(this, $"{moved} shot{(moved == 1 ? "" : "s")} put on bull {target.Label}.");
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    break;
                }

                lasso.Clear();
                lasso.Add(image);
                e.Pointer.Capture(this);
                break;

            case MarkingTool.Impact:
                // Placed when let go, so a press that missed is dragged onto the hole rather than tapped again blind (entry 39 section 4).
                placing = image;
                altHeld = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
                e.Pointer.Capture(this);
                break;

            case MarkingTool.Select when e.KeyModifiers.HasFlag(KeyModifiers.Shift) || CommandKey.Held(e.KeyModifiers):
                // Entry 115 section 2: shift or the command key with the select tool chooses bulls, for the load field, and never a hole. On a shot
                // sheet every bull has a hole on it, so a plain click there is the hole, which is what the editor has always done with it.
                if (BullAt(session.State, point.Position) is { } picked)
                {
                    BullClicked?.Invoke(this, (picked.Index, true));
                    Clicked?.Invoke(this, PictureClick.BullForLoad);
                }

                break;

            case MarkingTool.Select when ClickForBullTaps(session, point.Position) || ClickWhilePicking(session, point.Position, e):
                break;

            case MarkingTool.Select:
                var hit = session.State.Shots.Where(s => Distance(ToControl(s.Image), point.Position) <= ShotReach(session.State, s)).MinBy(s => Distance(ToControl(s.Image), point.Position));
                LitBull = null;
                PictureClick? did = null;
                if (hit is not null)
                {
                    Selected = hit.Id;
                    did = PictureClick.ShotSelected;
                    dragging = hit.Id;
                    dragAt = hit.Image;
                    e.Pointer.Capture(this);
                }
                else if (HitHandle(session, point.Position) is { } end)
                {
                    StartHandle(session, end, e);
                }
                else if (Selected is { } selected && BullAt(session.State, point.Position) is { } bull)
                {
                    // Click a hole, then click a bull: DESIGN.md section 13's reassignment.
                    session.AssignBull(selected, bull.Index);
                }
                else if (OnBullItself(session.State, point.Position) is { } own)
                {
                    // Entry 407 section 1.3: the bull's own center, where every one of its lines starts, chooses the bull.
                    BullClicked?.Invoke(this, (own, false));
                    Pick(own);
                    did = PictureClick.BullChosen;
                }
                else if (LightAt(session.State, point.Position) is { Shot: { } byLine } line)
                {
                    // Entry 376 section A4: a click on the line from a bull to a hole lights them, as a click on either does.
                    Selected = byLine;
                    LitBull = line.Bull;
                    did = PictureClick.ShotSelected;
                }
                else if (BullAt(session.State, point.Position) is { } chosen)
                {
                    // A bull with no hole on it and no hole held: chosen on its own, for the load field (entry 115 section 2), and chosen to
                    // give holes to (entry 407 section 1.3).
                    BullClicked?.Invoke(this, (chosen.Index, false));
                    Pick(chosen.Index);
                    did = PictureClick.BullChosen;
                }
                else
                {
                    Selected = null;
                }

                SelectionChanged?.Invoke(this, EventArgs.Empty);
                if (did is { } done)
                {
                    Clicked?.Invoke(this, done);
                }

                break;
        }

        InvalidateVisual();
    }

    private void StartHandle(MarkingSession session, (Handle Kind, int Index) grabbed, PointerPressedEventArgs e)
    {
        handle = grabbed;
        handleAt = grabbed.Kind switch
        {
            Handle.Pending => pending[grabbed.Index],
            Handle.Awaiting => awaiting[grabbed.Index],
            _ => ScalePoints(session.State.Scale)[grabbed.Index],
        };
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (ZoomedIn || panFrom is not null)
        {
            e.PreventGestureRecognition();
        }

        var position = e.GetPosition(this);
        if (panFrom is { } from)
        {
            offset += position - from;
            panFrom = position;
        }
        else if (dragging is not null)
        {
            dragAt = ToImage(position);
        }
        else if (draggingBull is not null)
        {
            bullDragAt = ToImage(position);
        }
        else if (lasso.Count > 0)
        {
            lasso.Add(ToImage(position));
        }
        else if (handle is not null)
        {
            handleAt = ToImage(position);
        }
        else if (placing is not null)
        {
            placing = ToImage(position);
            altHeld = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
        }
        else if (pending.Count > 0 && Tool is MarkingTool.Length or MarkingTool.Rectangle)
        {
            hover = ToImage(position);
        }
        else
        {
            return;
        }

        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (Session is { } session)
        {
            if (dragging is { } id && session.State.Find(id) is { } shot && Distance(ToControl(shot.Image), ToControl(dragAt)) > 3)
            {
                // One move, one undo step, however long the drag.
                session.MoveShot(id, dragAt);
            }
            else if (pickTap is { } tap)
            {
                // Entry 417: a press on a hole with a bull chosen, let go where it was made: entry 407's tap.
                Notice?.Invoke(this, BullChoosing.Tap(session, tap.Bull, tap.Shot));
                PickingChanged?.Invoke(this, EventArgs.Empty);
            }

            pickTap = null;

            if (handle is { } grabbed)
            {
                ReleaseHandle(session, grabbed);
            }

            if (draggingBull is { } bullIndex && session.State.Bulls.FirstOrDefault(b => b.Index == bullIndex) is { } movedBull
                && Distance(ToControl(movedBull.Image), ToControl(bullDragAt)) > 3)
            {
                session.MoveBull(bullIndex, bullDragAt);
            }

            if (lasso.Count > 2)
            {
                var loop = lasso.ToList();
                Lassoed = session.State.Shots.Where(s => s.IsShot && Inside(loop, s.Image)).Select(s => s.Id).ToHashSet();
                Notice?.Invoke(this, Lassoed.Count == 0 ? "No shot inside that loop." : $"{Lassoed.Count} shot{(Lassoed.Count == 1 ? "" : "s")} held: tap the bull they belong to.");
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }

            if (placing is { } placed)
            {
                placing = null;
                bool alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
                var snap = Placement(session, placed, alt);
                if (!SnapToHoles || alt)
                {
                    // Entry 499 section 2.6: which way round the snap was left out, and nothing else new.
                    DiagnosticLog.Debug("marking.place", ("snap", SnapToHoles ? "snap skipped (Alt)" : "snap off"));
                }

                Selected = session.AddShot(snap.At);
                if (snap.NotSnapped is { } note)
                {
                    Notice?.Invoke(this, note);
                }

                SelectionChanged?.Invoke(this, EventArgs.Empty);
                Clicked?.Invoke(this, PictureClick.HoleAdded);
            }
        }

        if (panPressedAt is { } pressed && Session is { } s && Distance(pressed, e.GetPosition(this)) <= ClickSlop)
        {
            if (!ClickForBullTaps(s, pressed) && !ClickWhilePicking(s, pressed))
            {
                // Entry 376 section A4: a click on a hole, on the line to its bull, or on the bull lights all three. Entry 407 section 1.3: a
                // click on a bull itself, away from its holes and lines, chooses it to give holes to.
                var lit = LightAt(s.State, pressed);
                PictureClick? did = null;
                if (OnBullItself(s.State, pressed) is { } bullOnly)
                {
                    Pick(bullOnly);
                    did = PictureClick.BullChosen;
                }
                else
                {
                    Selected = lit?.Shot;
                    LitBull = lit?.Bull;
                    did = lit?.Shot is null ? null : PictureClick.ShotSelected;
                }

                SelectionChanged?.Invoke(this, EventArgs.Empty);
                if (did is { } done)
                {
                    Clicked?.Invoke(this, done);
                }
            }
        }

        dragging = null;
        draggingBull = null;
        lasso.Clear();
        handle = null;
        placing = null;
        panFrom = null;
        panPressedAt = null;
        e.Pointer.Capture(null);
        InvalidateVisual();
    }

    /// <summary>Whether a point is inside a closed loop, by counting the edges a ray from it crosses.</summary>
    internal static bool Inside(IReadOnlyList<PointD> loop, PointD p)
    {
        bool inside = false;
        for (int i = 0, j = loop.Count - 1; i < loop.Count; j = i++)
        {
            var a = loop[i];
            var b = loop[j];
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < ((b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y)) + a.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>How far, in screen pixels, a press may move and still be a click rather than a pan.</summary>
    internal const double ClickSlop = 4;

    private Point? panPressedAt;

    /// <summary>One tap of a scale reference being made; the last one asks for its size.</summary>
    private void TapScalePoint(PointD image)
    {
        if (pending.Count == 0)
        {
            awaiting.Clear();
        }

        pending.Add(image);
        hover = image;
        if (pending.Count == (Tool == MarkingTool.Length ? 2 : 4))
        {
            awaiting.AddRange(pending);
            pending.Clear();
            hover = null;
            (Tool == MarkingTool.Length ? LengthTapped : RectangleTapped)?.Invoke(this, [.. awaiting]);
        }
    }

    /// <summary>
    /// Places a length's two ends as if they had been tapped and asks for the distance: how the scale in use is given a new size
    /// (NOTES-FROM-PLANNING.md entry 189 section 5). The ends stay draggable like tapped ones.
    /// </summary>
    public void PlaceLength(PointD a, PointD b)
    {
        pending.Clear();
        awaiting.Clear();
        awaiting.AddRange([a, b]);
        InvalidateVisual();
        LengthTapped?.Invoke(this, [.. awaiting]);
    }

    /// <summary>
    /// Puts a dragged scale point where it was let go: in the taps being made or waiting, or, for the reference in use, as a new reference
    /// of the same size, one undo step. A press on an end of the reference in use that does not move it is a tap there, which starts a new
    /// reference: entry 189 section 5, Unholy, who could not set a scale again by tapping the same two marks, because each tap grabbed an end
    /// and let it go where it was. A drag still moves the end and nothing else, as entry 143 settled.
    /// </summary>
    private void ReleaseHandle(MarkingSession session, (Handle Kind, int Index) grabbed)
    {
        switch (grabbed.Kind)
        {
            case Handle.Pending:
                pending[grabbed.Index] = handleAt;
                break;
            case Handle.Awaiting:
                awaiting[grabbed.Index] = handleAt;
                break;
            case Handle.Committed when Distance(ToControl(ScalePoints(session.State.Scale)[grabbed.Index]), ToControl(handleAt)) <= 1:
                if (Tool is MarkingTool.Length or MarkingTool.Rectangle)
                {
                    TapScalePoint(ScalePoints(session.State.Scale)[grabbed.Index]);
                }

                break;
            case Handle.Committed when session.State.Scale is LengthReference length:
                session.SetScale(grabbed.Index == 0 ? length with { A = handleAt } : length with { B = handleAt });
                break;
            case Handle.Committed when session.State.Scale is RectangleReference rectangle:
                var corners = rectangle.Corners.ToArray();
                corners[grabbed.Index] = handleAt;
                try
                {
                    // Entry 341: a store-bought target's corners moved onto its print keep its printed size, and the warning with it.
                    session.SetScale(new RectangleReference(corners, rectangle.WidthInches, rectangle.HeightInches) { PrintedTarget = rectangle.PrintedTarget });
                }
                catch (ArgumentException ex)
                {
                    Notice?.Invoke(this, "The corner was not moved: " + ex.Message);
                    DiagnosticLog.Exception(LogLevel.Warn, "scale.corner", ex);
                }

                break;
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        Scroll(e.Delta, e.KeyModifiers, e.GetPosition(this));
        e.Handled = true;
    }

    /// <summary>A scroll, zooming or panning as <see cref="SheetGestures"/> decides for this platform.</summary>
    internal WheelAction Scroll(Vector delta, KeyModifiers modifiers, Point about)
    {
        var action = SheetGestures.ForWheel(delta, CommandKey.Held(modifiers), OperatingSystem.IsMacOS());
        DiagnosticLog.Debug("input.wheel", ("dx", delta.X), ("dy", delta.Y), ("modifiers", modifiers), ("action", action));
        if (action == WheelAction.Zoom)
        {
            ZoomBy(SheetGestures.ZoomFactor(delta.Y), about);
        }
        else
        {
            PanBy(delta * SheetGestures.PixelsPerUnit);
        }

        return action;
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 447 section 1: with a hole selected, an arrow key nudges it one pixel of the picture, Shift and an arrow ten,
    /// in the direction it points on the screen however the view is turned; a run of presses is one step Undo takes back. With nothing
    /// selected the arrows pan the view. Only while the picture has the focus, so never while a text or number box has it.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down) || (e.KeyModifiers & ~KeyModifiers.Shift) != KeyModifiers.None)
        {
            nudging = null;
            return;
        }

        var toward = e.Key switch
        {
            Key.Left => new Vector(-1, 0),
            Key.Right => new Vector(1, 0),
            Key.Up => new Vector(0, -1),
            _ => new Vector(0, 1),
        };
        bool far = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if (Session is { } session && Selected is { } id && session.State.Find(id) is { NotAShot: false } shot && bitmap is not null)
        {
            // The screen's direction in the picture's own pixels: a turned view turns the arrows with it.
            var at = ToControl(shot.Image);
            PointD from = ToImage(at), to = ToImage(at + toward);
            double dx = to.X - from.X, dy = to.Y - from.Y, length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length > 0)
            {
                int pixels = far ? 10 : 1;
                bool join = nudging == id && DateTime.UtcNow - nudgedAt < NudgeRun;
                session.NudgeShot(id, new PointD(Math.Round(dx / length) * pixels, Math.Round(dy / length) * pixels), join);
                nudging = id;
                nudgedAt = DateTime.UtcNow;
                InvalidateVisual();
            }
        }
        else
        {
            nudging = null;
            PanBy(-toward * (far ? 200 : 40));
        }

        e.Handled = true;
    }

    /// <summary>How long a pause ends a run of arrow presses, so the next press is an Undo step of its own.</summary>
    internal static readonly TimeSpan NudgeRun = TimeSpan.FromSeconds(2);

    /// <summary>Moves the sheet by a distance on screen, the way the content of any scrolled view follows the fingers.</summary>
    public void PanBy(Vector by)
    {
        EnsureView();
        offset += by;
        InvalidateVisual();
    }

    private static double Distance(Point a, Point b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}

/// <summary>
/// A target's picture and view while its tab is not showing: the picture, the pixels the marks are measured on, their size, the zoom and the
/// place the view was left, and the sheet's expected artwork and missing markers.
/// </summary>
internal sealed record CanvasView(Bitmap? Picture, GrayImage? Value, double Width, double Height, double Zoom, Vector Offset, GrayImage? Artwork, IReadOnlyList<PointD> MissingMarkers);

/// <summary>Entry 422: what a click on the picture did, so the side panel can land on the section it changed and say so.</summary>
public enum PictureClick
{
    /// <summary>A bull chosen to give holes to.</summary>
    BullChosen,

    /// <summary>A bull added to or taken from the bulls a load is set on (shift or the command key).</summary>
    BullForLoad,

    /// <summary>A hole selected, by a click on it or on the line from its bull.</summary>
    ShotSelected,

    /// <summary>A hole placed by the Impact tool.</summary>
    HoleAdded,
}
