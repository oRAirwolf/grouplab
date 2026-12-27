using System.Collections.Immutable;
using System.Globalization;
using GroupLab.Core.Detection;
using GroupLab.Core.Imaging;
using GroupLab.Core.Registration;

namespace GroupLab.Core.Marking;

/// <summary>Where a shot's position came from, DESIGN.md section 13: provenance keeps the statistics honest about their source.</summary>
public enum ShotProvenance
{
    /// <summary>Placed by detection and not touched.</summary>
    Automatic,

    /// <summary>Placed by detection and then moved or reassigned by the user.</summary>
    Corrected,

    /// <summary>Placed by hand.</summary>
    Manual,
}

/// <summary>
/// The short list of reasons a shot may be excluded, docs/STATISTICS.md section 10: exclusion is permitted for the legitimate
/// cases, requires a reason, and the reason is recorded.
/// </summary>
public enum ExclusionReason
{
    /// <summary>The shooter called the shot as a flyer when it broke.</summary>
    CalledFlyer,

    /// <summary>A round the shooter knows was bad: a misfeed, a squib, a mismeasured charge.</summary>
    BadRound,

    /// <summary>A shot the shooter knows they pulled.</summary>
    PulledShot,

    /// <summary>
    /// Entry 280 section 2, Shots A: left out with the "Counted" switch, which asks for no other reason; the record says the shooter left it
    /// out, which is true and all that the switch knows.
    /// </summary>
    ByShooter,
}

/// <summary>
/// An exclusion reason as a person reads it, NOTES-FROM-PLANNING.md entry 111 section 3: "Called flyer", never the enum's name "CalledFlyer".
/// The saved marking keeps the enum's name, which is a file format, not something a person reads.
/// </summary>
public static class ExclusionReasons
{
    /// <summary>The reason as it starts a line or fills a list: "Called flyer".</summary>
    public static string Words(this ExclusionReason reason) => reason switch
    {
        ExclusionReason.CalledFlyer => "Called flyer",
        ExclusionReason.BadRound => "Bad round",
        ExclusionReason.ByShooter => "Left out by the shooter",
        _ => "Pulled shot",
    };

    /// <summary>The reason inside a sentence: "excluded as called flyer".</summary>
    public static string InSentence(this ExclusionReason reason) => reason.Words().ToLowerInvariant();
}

/// <summary>
/// One impact on the image: its position in image pixels, where that came from, whether it is excluded and why, whether it has
/// been marked as not a shot at all (a detection that was handwriting, a staple, a tear), and the bull it is assigned to, if any.
/// <para>
/// <see cref="BullChosen"/> says whether a person chose that bull, NOTES-FROM-PLANNING.md entry 74 section 1. It is deliberately not
/// <see cref="Provenance"/>: placing a hole says "there is a hole here", choosing a bull says "it belongs there", and only the second
/// constrains the matching. A shot placed by hand whose bull the software picked has a person's position and the software's bull.
/// </para>
/// <para>
/// <see cref="MeasuredDiameterInches"/> is the diameter the detector measured for a detected shot, the number that shows a merged pair
/// or ink under a mark (entry 76 section 4). A shot placed by hand has none, and moving a shot clears it, because the measurement
/// described the point the detector chose and not the one the person chose instead. <see cref="Oversize"/> is the detector's flag on
/// the same measurement, entry 82 section 6, and is cleared with it.
/// </para>
/// </summary>
public sealed record MarkedShot(int Id, PointD Image, ShotProvenance Provenance, ExclusionReason? Exclusion = null, bool NotAShot = false, int? Bull = null, bool BullChosen = false, double? MeasuredDiameterInches = null, DetectedOversize? Oversize = null, MarkSize? Size = null)
{
    /// <summary>Counted in the group: not marked as not a shot. Excluded shots are counted in the full figures and left out of the reduced ones.</summary>
    public bool IsShot => !NotAShot;

    /// <summary>
    /// A shot the person called out as a flyer but kept, NOTES-FROM-PLANNING.md entry 131 section 2. It is a mark on the sheet and in the
    /// list and it changes no figure, which is the whole difference between it and <see cref="Exclusion"/>: pointing at a shot and dropping
    /// it from the group are two different acts, and a screen that ran them together would quietly shrink a group because somebody wanted a
    /// shot looked at.
    /// </summary>
    public bool Flyer { get; init; }

    /// <summary>
    /// A sighting shot on a marking whose sheet does not say so, entry 131 section 2. On a GroupLab sheet a sighter is a property of the
    /// bull, and this stays false there; on a plain group, where there are no bulls to carry it, this is the only place the fact can live.
    /// </summary>
    public bool Sighter { get; init; }

    /// <summary>
    /// The hole's diameter in inches as a person set it, entry 131 section 2's "adjust the diameter ring if the detected size is wrong". It
    /// is kept apart from <see cref="MeasuredDiameterInches"/> rather than overwriting it, so what the detector measured is still on record
    /// after somebody disagrees with it.
    /// </summary>
    public double? ChosenDiameterInches { get; init; }

    /// <summary>A note the person typed against this shot, entry 131 section 2, or null. Nothing reads it: it is theirs.</summary>
    public string? Note { get; init; }

    /// <summary>
    /// The shot's place in the firing order, counted from 1, as the person gave it in the Shots list's Fired list (NOTES-FROM-PLANNING.md
    /// entry 407 section 3.2), or null where it was not given. A chronograph string mapped to the shots says the order too, and wins.
    /// </summary>
    public int? Fired { get; init; }

    /// <summary>
    /// Where Find holes, the experimental finder for a target GroupLab did not print, proposed this shot (NOTES-FROM-PLANNING.md entry 318
    /// section 2): how the hole looked and, where the finder was unsure, why. Null for every other shot.
    /// </summary>
    public HoleProposal? Proposal { get; init; }

    /// <summary>What the hole is taken to measure: what a person set, else what the detector measured, else nothing.</summary>
    public double? DiameterInches => ChosenDiameterInches ?? MeasuredDiameterInches;
}

/// <summary>
/// A bull a shot can be assigned to: its index and label in the target definition, its centre in image pixels, and, for a detected sheet,
/// its declared centre in page dmm. The image centre is where the bull was located, and offsets are measured from it; the declared centre
/// is the definition's exact geometry, and assignment classifies against it (NOTES-FROM-PLANNING.md entry 70 section 5).
/// </summary>
public sealed record BullAim(int Index, string Label, PointD Image, bool Scoring = true, PointD? Declared = null)
{
    /// <summary>
    /// Entry 532 section 3(a): a scoring bull a person set aside as a sighter. <see cref="Scoring"/> is false with it, which is what every
    /// figure goes by, so it counts exactly as a printed sighter does; this says it was a person's choice and can be taken back.
    /// </summary>
    public bool SetAside { get; init; }

    /// <summary>
    /// Entry 532 section 3(b): a person marks this bull's holes themselves. Its holes are only the ones they placed on it: none is matched to
    /// it, and reading the picture again puts none back.
    /// </summary>
    public bool ByHand { get; init; }
}

/// <summary>
/// Entry 376 section A2: one answer to "Which bulls did you fire at?": the bulls in words ("bulls 1 to 15"), where the group landed on that
/// reading, the bulls' indexes, and whether it is GroupLab's guess, the one the figures use until the person answers.
/// </summary>
public sealed record BullsChoice(string Bulls, string Landed, IReadOnlyList<int> Indexes, bool Guess)
{
    /// <summary>The choice as a button says it: "Bulls 1 to 15, the group about 1.02 in low and 0.44 in right".</summary>
    public string Words => char.ToUpperInvariant(Bulls[0]) + Bulls[1..] + ", the group " + Landed;
}

/// <summary>Entry 376 section A2: the question, its choices with GroupLab's guess first.</summary>
public sealed record BullsQuestion(IReadOnlyList<BullsChoice> Choices)
{
    public const string Title = "Which bulls did you fire at?";

    public const string Why = "The holes fit more than one set of bulls equally well, so GroupLab cannot tell which bull each shot was fired at. Until you choose, the figures use GroupLab's guess, the first choice.";

    public const string Other = "Choose the bulls myself";
}

/// <summary>
/// Which bulls hold which load, NOTES-FROM-PLANNING.md entry 94 section 2: a name for each bull that carries one, kept in the session and
/// never in the target definition. It is what lets one sheet carry six charge weights and be compared load against load, which is the
/// analysis Jeff's thirty bulls are for (entry 89 section 3).
/// <para>
/// <b>Why here rather than in the format.</b> The comparison half was already built and had nothing to feed it: every test in
/// <see cref="GroupLab.Core.Statistics.GroupComparison"/> takes a group label per shot, and no layer of GLTD could supply one. A bull carries
/// only <c>scoring</c>, a two-way split; the data block holds one field set for the whole sheet; and <c>instance</c> is a flat map excluded
/// from the definition and its identifier. A session mapping needs no format change, so it works on today's thirty-bull sheets and cannot be
/// wrong in a way that outlives a definition identifier. When a specification arrives the format question reopens with this as the fallback
/// that already works.
/// </para>
/// </summary>
public sealed record SubgroupMap(ImmutableDictionary<int, string> ByBull)
{
    public static SubgroupMap Empty { get; } = new(ImmutableDictionary<int, string>.Empty);

    /// <summary>The subgroup a bull belongs to, or null where it belongs to none.</summary>
    public string? For(int bull) => ByBull.TryGetValue(bull, out string? name) ? name : null;

    /// <summary>The subgroup names in the order they first appear by bull index, so a report lists them the way the sheet is shot.</summary>
    public IReadOnlyList<string> Names => [.. ByBull.OrderBy(p => p.Key).Select(p => p.Value).Distinct(StringComparer.Ordinal)];
}

/// <summary>
/// How a sheet's shots are to be read against its bulls when it breaks one shot a bull on purpose, NOTES-FROM-PLANNING.md entry 113 section 4:
/// every shot to its nearest bull, never matched; or matched with the named bulls each taking the number of shots given. The doubles sheet,
/// two shots into each of bulls 1 to 10 and none into 11 to 25, is read either way; without either, one-to-one matching pushes each second
/// shot onto an empty neighbour, and the review queue raises every one of them.
/// </summary>
public sealed record AssignmentRule(bool NearestOnly, ImmutableDictionary<int, int> PerBull)
{
    public static AssignmentRule Nearest { get; } = new(true, ImmutableDictionary<int, int>.Empty);

    /// <summary>The shots a bull is expected to hold under this rule: its named number, or one.</summary>
    public int For(int bull) => PerBull.TryGetValue(bull, out int shots) ? shots : 1;

    /// <summary>
    /// Question 92 (planning, 2026-10-08): the bulls aimed at, given separately from how many shots each holds, or null for every scoring bull.
    /// "Two on this bull" says only how many; before this, its one named bull was taken as the only bull aimed at, and a full sheet's shots
    /// below it moved up a bull. A rule made from choosing the bulls aimed at says so here.
    /// </summary>
    public ImmutableHashSet<int>? Aimed { get; init; }
}

/// <summary>
/// What a marking's detection was run with, NOTES-FROM-PLANNING.md entry 80 section 5: the calibre named, or none, and the size its holes were
/// taken to measure. The same image detects differently with a calibre and without, so two markings are comparable only when these agree.
/// </summary>
public sealed record DetectionRecord(Calibre? Calibre, double? HoleSizeInches)
{
    public string Describe() => Calibre is { } calibre
        ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"detected with the caliber {calibre.Name}, whose holes were taken to measure {HoleSizeInches:0.000} in")
        : "detected without a caliber, so whether a mark was one hole or two was judged by its shape alone";
}

/// <summary>
/// Everything a marking holds at one moment. It is immutable, so undo is keeping the previous one and every screen reads a
/// state that cannot change under it.
/// <para>
/// Every position is in the stored pixel frame, <see cref="ViewRotation.StoredPixelFrame"/>. <see cref="ViewQuarterTurns"/> is how the
/// screen turns the image for display, clockwise, and is part of the state only so that undo covers it and a saved marking reopens
/// the way it was left (NOTES-FROM-PLANNING.md entry 26); it never changes a position. <see cref="ExifOrientation"/> is the image's
/// tag as read, or null when it has none, as a flatbed scan does not.
/// </para>
/// </summary>
public sealed record MarkingState(
    string? ImagePath,
    ScaleReference? Scale,
    PointD? PointOfAim,
    ImmutableList<BullAim> Bulls,
    ImmutableList<MarkedShot> Shots,
    int NextId,
    string? RegistrationSummary = null,
    int ViewQuarterTurns = 0,
    int? ExifOrientation = null,
    Calibre? Calibre = null,
    double? ShotDistanceInches = null,
    AssignmentReview? Assignment = null,
    DetectionRecord? Detection = null,
    ImmutableHashSet<string>? Dismissed = null,
    SubgroupMap? Subgroups = null,
    int? ExpectedShots = null,
    Rifle? Rifle = null,
    string? Barrel = null,
    string? Load = null,
    AssignmentRule? Rule = null,
    string? Paper = null,
    string? Backing = null,
    GroupLab.Core.Capture.CaptureRecord? Capture = null,
    string? SheetLabel = null,
    int? SetSheet = null,
    SessionConditions? Conditions = null)
{
    public static MarkingState Empty { get; } = new(null, null, null, [], [], 1);

    public MarkedShot? Find(int id) => Shots.FirstOrDefault(s => s.Id == id);
}

/// <summary>
/// The marking screen's model, NOTES-FROM-PLANNING.md entry 21 section 3: one screen that is both the manual path, where a user
/// sets a scale, marks the point of aim and taps each impact on any photograph, and the correction interface DESIGN.md section 13
/// requires for the automatic path, where detection pre-fills the shots and the user accepts, moves, reassigns or deletes them.
/// <para>
/// Every change is a new <see cref="MarkingState"/>, pushed onto the undo stack, so undo and redo work throughout, as section 13
/// requires. Nothing here draws or reads the mouse: the screen translates taps into these operations, which is also what lets the
/// operations be tested without a screen and used from a touch interface later without change.
/// </para>
/// </summary>
public sealed class MarkingSession
{
    private readonly Stack<MarkingState> undo = new();
    private readonly Stack<MarkingState> redo = new();

    public MarkingSession(MarkingState? initial = null)
    {
        State = initial ?? MarkingState.Empty;
    }

    public MarkingState State { get; private set; }

    public bool CanUndo => undo.Count > 0;

    public bool CanRedo => redo.Count > 0;

    /// <summary>What undo would take back, "move shot 6", or null when there is nothing to undo. Entry 166 section 2.</summary>
    public string? UndoWords => undo.Count > 0 ? ChangeWords.Describe(undo.Peek(), State) : null;

    /// <summary>What redo would put back, or null when there is nothing to redo.</summary>
    public string? RedoWords => redo.Count > 0 ? ChangeWords.Describe(State, redo.Peek()) : null;

    /// <summary>Raised after every change, undo and redo included.</summary>
    public event EventHandler? Changed;

    private void Apply(MarkingState next)
    {
        if (next == State)
        {
            return;
        }

        undo.Push(State);
        redo.Clear();
        State = next;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Undo()
    {
        if (undo.Count == 0)
        {
            return;
        }

        redo.Push(State);
        State = undo.Pop();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Redo()
    {
        if (redo.Count == 0)
        {
            return;
        }

        undo.Push(State);
        State = redo.Pop();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Starts a new marking on an image, forgetting the previous one and its history. The view starts turned as the image's EXIF
    /// Orientation tag asks, NOTES-FROM-PLANNING.md entry 24 section 4, so the common phone photograph needs no interaction; that is
    /// where the marking starts, not an undo step.
    /// </summary>
    public void Open(string imagePath, int? exifOrientation = null) =>
        Load(MarkingState.Empty with { ImagePath = imagePath, ExifOrientation = exifOrientation, ViewQuarterTurns = ViewRotation.FromExifOrientation(exifOrientation) });

    /// <summary>Replaces the marking with a whole state, a saved marking reopened, forgetting the history.</summary>
    public void Load(MarkingState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        undo.Clear();
        redo.Clear();
        State = state;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Turns the view by quarter turns, positive clockwise, on any image at any time, whether or not it had a tag and whether or not
    /// the tag was obeyed (entry 26). It is an undo step like every other action, and nothing but the view changes: no mark moves.
    /// </summary>
    public void Rotate(int quarterTurns) => Apply(State with { ViewQuarterTurns = ViewRotation.Normalise(State.ViewQuarterTurns + quarterTurns) });

    public void SetScale(ScaleReference? scale) => Apply(State with { Scale = scale });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 340 section 1: a store-bought target GroupLab recognized, its printed size set as the scale and its bulls
    /// placed where its fingerprint has them, as one step that Undo takes back. Bulls already placed are replaced; every shot goes to its
    /// nearest bull unless the person chose one. Entry 341: the scale carries where it came from, so the warning follows it.
    /// </summary>
    public void PlaceStoreTarget(StoreTargets.StoreTargetMatch match, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(match);
        var bulls = match.Bulls(width, height).Select((p, i) => new BullAim(i, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), p));
        var shots = State.Shots.Select(s => s.BullChosen ? s : s with { Bull = null }).ToImmutableList();
        Apply(Reassigned(State with { Scale = match.Scale(), Bulls = [.. bulls], Shots = shots }));
    }

    /// <summary>Sets the group's calibre, or clears it with null (NOTES-FROM-PLANNING.md entry 24 section 5).</summary>
    public void SetCalibre(Calibre? calibre) => Apply(State with { Calibre = calibre });

    /// <summary>
    /// Sets the distance the group was shot at, in inches whatever unit it was typed in, or clears it with null. Angular figures need it
    /// and are absent without it (docs/STATISTICS.md section 13, NOTES-FROM-PLANNING.md entry 25 section 1).
    /// </summary>
    public void SetShotDistance(double? inches) => Apply(State with { ShotDistanceInches = inches });

    public void SetPointOfAim(PointD? image) => Apply(State with { PointOfAim = image });

    /// <summary>
    /// Places a shot by hand, and returns its id. Where the marking has bulls, a shot given no bull is assigned to its nearest,
    /// NOTES-FROM-PLANNING.md entry 39 section 1: a person marking a GroupLab sheet by hand should not have to know that assignment is a
    /// separate step, and an unassigned shot on such a sheet is measured from the wrong place. That nearest bull is the software's choice,
    /// so the shot takes part in the matching like a detection (entry 74 section 1); a bull passed in is the caller's choice, and is kept.
    /// </summary>
    public int AddShot(PointD image, int? bull = null)
    {
        int id = State.NextId;
        // A hole placed at a bull marked by hand is that bull's: nothing is matched to such a bull, so it is chosen here.
        bull ??= NearestBull(State, image) is { } near && State.Bulls.Any(b => b.Index == near && b.ByHand) ? near : null;
        Apply(Rematch(State with { Shots = State.Shots.Add(new MarkedShot(id, image, ShotProvenance.Manual, Bull: bull ?? NearestBull(State, image), BullChosen: bull is not null)), NextId = id + 1 }));
        return id;
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 318 section 2: the holes Find holes proposed on a target GroupLab did not print, placed as detected shots,
    /// each on its nearest bull, as one step that can be undone, and returns how many were placed. Proposals from an earlier Find holes that
    /// nobody has touched are replaced; every shot the person placed, moved or settled is kept, and a proposal within half a bullet of one is
    /// dropped, so one hole never becomes two marks. Each is a normal mark the person can confirm, move or remove.
    /// </summary>
    public int ProposeHoles(IReadOnlyList<ProposedHole> proposals)
    {
        ArgumentNullException.ThrowIfNull(proposals);
        var kept = State.Shots.Where(s => !(s.Proposal is not null && s.Provenance == ShotProvenance.Automatic && s.IsShot)).ToList();
        PointD Plane(PointD p) => State.Scale is { } scale ? scale.ToTarget(p) : p;
        double apart = 0.5 * (State.Calibre?.DiameterInches ?? 0.2);
        int id = State.NextId;
        var placed = new List<MarkedShot>();
        foreach (var hole in proposals)
        {
            var at = Plane(hole.Image);
            if (kept.Concat(placed).Any(s => s.IsShot && Math.Sqrt(Math.Pow(Plane(s.Image).X - at.X, 2) + Math.Pow(Plane(s.Image).Y - at.Y, 2)) < apart))
            {
                continue;
            }

            placed.Add(new MarkedShot(id++, hole.Image, ShotProvenance.Automatic, Bull: NearestBull(State, hole.Image), MeasuredDiameterInches: hole.DiameterInches)
            {
                Proposal = new HoleProposal(hole.Look, hole.Doubt),
            });
        }

        Apply(Rematch(State with { Shots = [.. kept, .. placed], NextId = id }));
        return placed.Count;
    }

    /// <summary>
    /// Moves a shot; a detected shot the user moves becomes corrected. A shot on its nearest bull stays on its nearest bull wherever it is
    /// moved, and a shot the user assigned elsewhere, or unassigned, keeps that choice (entry 39 section 1).
    /// </summary>
    public void MoveShot(int id, PointD image) => Update(id, s => s with
    {
        Image = image,
        MeasuredDiameterInches = image == s.Image ? s.MeasuredDiameterInches : null,
        Oversize = image == s.Image ? s.Oversize : null,
        Size = image == s.Image ? s.Size : null,
        Bull = s.Bull == NearestBull(State, s.Image) ? NearestBull(State, image) : s.Bull,
        Provenance = Touched(s.Provenance),
    });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 447 section 1: a shot moved by <paramref name="by"/> image pixels from the keyboard, as <see cref="MoveShot"/>
    /// moves it. The first press of a run is a step Undo takes back; with <paramref name="joinRun"/> a later press joins that step, so one
    /// Undo takes back the whole run however many presses it had.
    /// </summary>
    public void NudgeShot(int id, PointD by, bool joinRun)
    {
        if (State.Find(id) is not { } shot)
        {
            return;
        }

        int steps = undo.Count;
        MoveShot(id, new PointD(shot.Image.X + by.X, shot.Image.Y + by.Y));
        if (joinRun && steps > 0 && undo.Count == steps + 1)
        {
            undo.Pop();
        }
    }

    /// <summary>The bull a shot at this image point is nearest to, <see cref="NearestBull(MarkingState, PointD)"/>.</summary>
    public int? NearestBull(PointD image) => NearestBull(State, image);

    /// <summary>
    /// The nearest-bull rule the detector's assignment falls back to, <see cref="ShotAssignment"/>, for a single shot: nearest on the
    /// target plane when a scale is set, which is where a sheet's bulls are evenly spaced, and in image pixels otherwise. Null when the
    /// marking has no bulls.
    /// </summary>
    private static int? NearestBull(MarkingState state, PointD image)
    {
        if (state.Bulls.Count == 0)
        {
            return null;
        }

        PointD Plane(PointD p) => state.Scale is { } scale ? scale.ToTarget(p) : p;
        var at = Plane(image);
        return state.Bulls.MinBy(b =>
        {
            var c = Plane(b.Image);
            return ((c.X - at.X) * (c.X - at.X)) + ((c.Y - at.Y) * (c.Y - at.Y));
        })!.Index;
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 228 section 1: bulls placed by hand on a target GroupLab did not print. Each tap is a bull's aim point,
    /// numbered in the order placed; shots nobody assigned by hand go to their nearest bull again whenever a bull is placed, moved or taken
    /// away. Returns the new bull's index.
    /// </summary>
    public int AddBull(PointD image)
    {
        int index = State.Bulls.Count == 0 ? 0 : State.Bulls.Max(b => b.Index) + 1;
        string label = (State.Bulls.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        Apply(Reassigned(State with { Bulls = State.Bulls.Add(new BullAim(index, label, image)) }));
        return index;
    }

    public void MoveBull(int index, PointD image)
    {
        if (State.Bulls.FirstOrDefault(b => b.Index == index) is not { } bull)
        {
            return;
        }

        Apply(Reassigned(State with { Bulls = State.Bulls.Replace(bull, bull with { Image = image }) }));
    }

    /// <summary>Takes a placed bull away; its shots go to the nearest bull left, and the bulls are numbered again in order.</summary>
    public void DeleteBull(int index)
    {
        if (State.Bulls.FirstOrDefault(b => b.Index == index) is not { } bull)
        {
            return;
        }

        var bulls = State.Bulls.Remove(bull);
        bulls = [.. bulls.Select((b, i) => b with { Label = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) })];
        var shots = State.Shots.Select(s => s.Bull == index ? s with { Bull = null, BullChosen = false } : s).ToImmutableList();
        var scale = State.Scale is PerBullReference pb
            ? pb.Scales.Where(s => s.Bull != index).ToList() is { Count: > 0 } kept ? new PerBullReference(kept, pb.Bulls.Where(b => b.Key != index).ToDictionary()) : null
            : State.Scale;
        Apply(Reassigned(State with { Bulls = bulls, Shots = shots, Scale = scale }));
    }

    /// <summary>
    /// Entry 228 section 2.2: the scale at one bull, one length across and, best, one up and down. Every bull's scale lives in one
    /// <see cref="PerBullReference"/>; setting one replaces any other kind of scale.
    /// </summary>
    public void SetBullScale(int bull, DrawnLength across, DrawnLength? upDown)
    {
        var scales = (State.Scale as PerBullReference)?.Scales.Where(s => s.Bull != bull).ToList() ?? [];
        scales.Add(new BullScale(bull, across, upDown));
        Apply(Reassigned(State with { Scale = new PerBullReference(scales, State.Bulls.ToDictionary(b => b.Index, b => b.Image)) }));
    }

    /// <summary>
    /// Entry 228 section 1.4: with the first two bulls placed, places the rest of a template's bulls; they are then nudged like any other.
    /// Returns how many were placed; none unless exactly the first two are down.
    /// </summary>
    public int ApplyTemplate(BullTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (State.Bulls.Count != 2 || template.BullsInches.Count <= 2)
        {
            return 0;
        }

        var places = template.Place(State.Bulls[0].Image, State.Bulls[1].Image);
        var bulls = State.Bulls;
        int next = bulls.Max(b => b.Index) + 1;
        foreach (var place in places.Skip(2))
        {
            bulls = bulls.Add(new BullAim(next++, (bulls.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), place));
        }

        Apply(Reassigned(State with { Bulls = bulls }));
        return places.Count - 2;
    }

    /// <summary>Shots not assigned by hand go to their nearest bull, and a per-bull scale follows the bulls where they now are.</summary>
    private static MarkingState Reassigned(MarkingState state)
    {
        if (state.Scale is PerBullReference pb)
        {
            state = state with { Scale = new PerBullReference(pb.Scales.Where(s => state.Bulls.Any(b => b.Index == s.Bull)).ToList() is { Count: > 0 } kept ? kept : pb.Scales, state.Bulls.ToDictionary(b => b.Index, b => b.Image)) };
        }

        if (state.Bulls.Count == 0 || state.Scale is SheetReference)
        {
            return state;
        }

        var shots = state.Shots.Select(s => s.BullChosen ? s : s with { Bull = NearestBull(state, s.Image) }).ToImmutableList();
        return state with { Shots = shots };
    }

    /// <summary>
    /// Entry 374 section 4: two marks taken as one shot, as one step Undo takes back. The first is kept, moved to the middle of the two, and
    /// becomes the person's; the second goes.
    /// </summary>
    public void MergeShots(int keep, int drop)
    {
        if (keep != drop && State.Find(keep) is { } kept && State.Find(drop) is { } dropped)
        {
            var middle = new PointD((kept.Image.X + dropped.Image.X) / 2, (kept.Image.Y + dropped.Image.Y) / 2);
            var moved = kept with
            {
                Image = middle,
                MeasuredDiameterInches = null,
                Oversize = null,
                Size = null,
                Bull = kept.Bull == NearestBull(State, kept.Image) ? NearestBull(State, middle) : kept.Bull,
                Provenance = Touched(kept.Provenance),
            };
            Apply(Rematch(State with { Shots = State.Shots.Replace(kept, moved).Remove(dropped) }));
        }
    }

    public void DeleteShot(int id)
    {
        if (State.Find(id) is { } shot)
        {
            Apply(Rematch(State with { Shots = State.Shots.Remove(shot) }));
        }
    }

    /// <summary>Excludes a shot with its reason, or restores it with null.</summary>
    public void SetExclusion(int id, ExclusionReason? reason) => Update(id, s => s with { Exclusion = reason });

    /// <summary>Puts back a whole earlier state as one undoable step, as the editor's Discard edits does.</summary>
    public void Restore(MarkingState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Apply(state);
    }

    /// <summary>Records that a person looked at a review item and chose to leave the marking as it is, <see cref="ReviewQueue"/>.</summary>
    public void Dismiss(string reviewKey) => Apply(State with { Dismissed = (State.Dismissed ?? []).Add(reviewKey) });

    /// <summary>
    /// Entry 374 section 4: asks an answered review question again, as one step that can be undone. A "leave it as it is" is forgotten, and
    /// a bull the person chose for <paramref name="unchooseShot"/> is let go, so the matching places that shot again.
    /// </summary>
    public void Reopen(string reviewKey, int? unchooseShot = null)
    {
        var next = State.Dismissed is { } dismissed && dismissed.Contains(reviewKey) ? State with { Dismissed = dismissed.Remove(reviewKey) } : State;
        if (unchooseShot is { } id && next.Find(id) is { BullChosen: true } shot)
        {
            next = Rematch(next with { Shots = next.Shots.Replace(shot, shot with { BullChosen = false }) });
        }

        if (!ReferenceEquals(next, State))
        {
            Apply(next);
        }
    }

    /// <summary>Marks a detection as not a shot, or restores it.</summary>
    public void SetNotAShot(int id, bool notAShot) => Update(id, s => s with { NotAShot = notAShot, Provenance = Touched(s.Provenance) });

    /// <summary>
    /// Calls a shot out as a flyer while keeping it in the group, NOTES-FROM-PLANNING.md entry 131 section 2. No figure changes: to leave a
    /// shot out of the figures is <see cref="SetExclusion"/>, and it needs a reason, which this deliberately does not.
    /// </summary>
    public void SetFlyer(int id, bool flyer) => Update(id, s => s with { Flyer = flyer });

    /// <summary>Marks a shot as a sighting shot, or unmarks it, on a marking whose sheet has no sighter bull to say it.</summary>
    public void SetSighter(int id, bool sighter) => Update(id, s => s with { Sighter = sighter });

    /// <summary>
    /// Sets the hole's diameter in inches by hand, or clears it with null and goes back to what the detector measured. It is not a
    /// correction of the position, so the shot's provenance does not change: the detector still placed it where it is.
    /// </summary>
    public void SetHoleDiameter(int id, double? inches) => Update(id, s => s with { ChosenDiameterInches = inches is > 0 ? inches : null });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 3.2: a shot's place in the firing order, or null for not known. Two shots cannot share a place,
    /// so a shot already holding it takes this shot's old place, and the two swap as one step.
    /// </summary>
    public void SetFired(int id, int? place)
    {
        if (State.Find(id) is not { } shot || shot.Fired == place)
        {
            return;
        }

        var shots = State.Shots;
        if (place is not null && shots.FirstOrDefault(s => s.Id != id && s.Fired == place) is { } holder)
        {
            shots = shots.Replace(holder, holder with { Fired = shot.Fired });
        }

        shots = shots.Replace(shots.First(s => s.Id == id), shot with { Fired = place });
        Apply(State with { Shots = shots });
    }

    /// <summary>Puts a note on a shot, or clears it. Blank is null, so a note emptied leaves nothing behind in the file.</summary>
    public void SetNote(int id, string? note) => Update(id, s => s with { Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim() });

    /// <summary>
    /// Moves a shot by one press of an arrow key, <see cref="ShotEditor.Nudged"/>: dx and dy are −1, 0 or 1 on the image's axes, and
    /// <paramref name="coarse"/> is Shift held. It is <see cref="MoveShot"/> underneath, so a nudged detection becomes corrected and its
    /// measured diameter is cleared with the move like any other.
    /// </summary>
    public void NudgeShot(int id, int dx, int dy, bool coarse)
    {
        if (State.Find(id) is { } shot && (dx != 0 || dy != 0))
        {
            MoveShot(id, ShotEditor.Nudged(State, shot.Image, dx, dy, coarse));
        }
    }

    /// <summary>
    /// Assigns a shot to a bull, or to none, DESIGN.md section 13's click a hole then click a bull. It is the one place a person chooses a
    /// bull, so the choice is pinned against the matching (entry 74 section 1), and a detected shot reassigned becomes corrected.
    /// </summary>
    public void AssignBull(int id, int? bull) => Update(id, s => s with { Bull = bull, BullChosen = true, Provenance = Touched(s.Provenance) });

    /// <summary>
    /// Assigns several shots to one bull at once, NOTES-FROM-PLANNING.md entry 141 section 5.3.3.
    /// <para>
    /// <b>It is one undo step, not one per shot.</b> A person who ticks eight shots and puts them on bull 3 did one thing, and pressing
    /// Ctrl+Z should undo that one thing rather than seven eighths of it. That is the same rule <see cref="MoveShot"/> follows for a drag,
    /// however far the mark travelled.
    /// </para>
    /// </summary>
    public void AssignBulls(IReadOnlyList<int> ids, int? bull)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var shots = State.Shots;
        foreach (int id in ids.Distinct())
        {
            if (State.Find(id) is { } shot)
            {
                shots = shots.Replace(shot, shot with { Bull = bull, BullChosen = true, Provenance = Touched(shot.Provenance) });
            }
        }

        Apply(Rematch(State with { Shots = shots }));
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 1.5: a hole taken away from the bull it is on. A person's choice no longer holds it, so it goes
    /// back to the nearest-bull assignment and the sheet is matched again under its rule, as any shot nobody chose is. Where that puts it
    /// straight back on the bull it was taken from (it is that bull's nearest hole, and the bull has room), it goes to the next nearest bull
    /// instead and is held there, because taking it away has to take it away. One undo step. Returns the bull it is on now.
    /// </summary>
    public int? TakeFromBull(int id)
    {
        if (State.Find(id) is not { } shot)
        {
            return null;
        }

        int? from = shot.Bull;
        var freed = shot with { BullChosen = false, Bull = NearestBull(State, shot.Image), Provenance = Touched(shot.Provenance) };
        var next = Rematch(State with { Shots = State.Shots.Replace(shot, freed) });
        if (from is { } was && next.Find(id)?.Bull == was && NextNearestBull(State, shot.Image, was) is { } other)
        {
            var moved = next.Find(id)!;
            next = Rematch(next with { Shots = next.Shots.Replace(moved, moved with { Bull = other, BullChosen = true }) });
        }

        Apply(next);
        return State.Find(id)?.Bull;
    }

    /// <summary>The bull nearest a point other than <paramref name="not"/>, measured as <see cref="NearestBull(MarkingState, PointD)"/> does.</summary>
    private static int? NextNearestBull(MarkingState state, PointD image, int not)
    {
        PointD Plane(PointD p) => state.Scale is { } scale ? scale.ToTarget(p) : p;
        var at = Plane(image);
        return state.Bulls.Where(b => b.Index != not).Select(b => (b.Index, Away: Math.Pow(Plane(b.Image).X - at.X, 2) + Math.Pow(Plane(b.Image).Y - at.Y, 2)))
            .OrderBy(b => b.Away).Select(b => (int?)b.Index).FirstOrDefault();
    }

    /// <summary>
    /// Puts a bull in a subgroup, or takes it out of one when the name is null or blank (NOTES-FROM-PLANNING.md entry 94 section 2). Nothing
    /// about the sheet changes: this is the session saying which bulls hold which load.
    /// </summary>
    public void SetSubgroup(int bull, string? name)
    {
        var map = State.Subgroups ?? SubgroupMap.Empty;
        string? trimmed = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        var next = trimmed is null ? map.ByBull.Remove(bull) : map.ByBull.SetItem(bull, trimmed);
        if (next != map.ByBull)
        {
            Apply(State with { Subgroups = next.IsEmpty ? null : new SubgroupMap(next) });
        }
    }

    /// <summary>
    /// Entry 532 section 3(a): sets bulls aside as sighters, or counts them again, as one step. The shots on them now stay on them; a bull set
    /// aside carries no load and is no longer one of the bulls fired at for the group, and a number of rounds said that counted its shots
    /// is lowered with them, since that number leaves sighters out. A printed sighter is left as it is.
    /// </summary>
    public void SetAsSighters(IEnumerable<int> bulls, bool aside)
    {
        ArgumentNullException.ThrowIfNull(bulls);
        var asked = bulls.ToHashSet();
        var changing = State.Bulls.Where(b => asked.Contains(b.Index) && (aside ? b.Scoring : b.SetAside)).Select(b => b.Index).ToHashSet();
        if (changing.Count == 0)
        {
            return;
        }

        int before = Group(State);
        var rule = State.Rule;
        if (rule is not null)
        {
            var per = rule.PerBull;
            foreach (int bull in changing)
            {
                per = aside || rule.Aimed is null ? per.Remove(bull) : per.SetItem(bull, 1);
            }

            rule = rule with { PerBull = per, Aimed = rule.Aimed is { } aimed ? aside ? aimed.Except(changing) : aimed.Union(changing) : null };
        }

        var next = State with
        {
            Bulls = [.. State.Bulls.Select(b => changing.Contains(b.Index) ? b with { Scoring = !aside, SetAside = aside } : b)],
            Shots = [.. State.Shots.Select(s => s.IsShot && s.Bull is { } b && changing.Contains(b) ? s with { BullChosen = true } : s)],
            Subgroups = aside && State.Subgroups?.ByBull.RemoveRange(changing) is { } left ? left.IsEmpty ? null : new SubgroupMap(left) : State.Subgroups,
            Rule = rule,
        };
        Apply(Rematch(next with { ExpectedShots = State.ExpectedShots == before ? Group(next) : State.ExpectedShots }));

        static int Group(MarkingState state) => state.Shots.Count(s => s.IsShot && !GroupAnalysis.OnSighter(state, s));
    }

    /// <summary>
    /// Entry 532 section 3(b): one bull marked by hand on a sheet that was read. The holes GroupLab found on it and nobody has touched are taken
    /// off, every other bull keeps its own, and from now on it holds only what is placed on it. With false it is GroupLab's again: the holes
    /// placed on it stay, and reading the picture again may add to them. One step.
    /// </summary>
    public void MarkByHand(int bull, bool byHand)
    {
        if (State.Bulls.FirstOrDefault(b => b.Index == bull) is not { } aim || aim.ByHand == byHand)
        {
            return;
        }

        bool shifted = WholeSheetShift() is { Certain: true, Moved: true };
        Apply(Rematch(State with
        {
            Bulls = State.Bulls.Replace(aim, aim with { ByHand = byHand }),
            Shots = byHand
                ? [.. State.Shots.Where(s => s.Provenance != ShotProvenance.Automatic || !(s.Bull == bull || (!shifted && !s.BullChosen && NearestBull(State, s.Image) == bull))).Select(s => s.IsShot && s.Bull == bull ? s with { BullChosen = true } : s)]
                : State.Shots,
        }));
    }

    /// <summary>
    /// How the sheet's shots are read against its bulls, NOTES-FROM-PLANNING.md entry 113 section 4: by nearest bull, or matched with named
    /// bulls taking more than one, or null for the default one-to-one matching. Every shot whose bull nobody chose is matched again under it.
    /// </summary>
    public void SetAssignmentRule(AssignmentRule? rule)
    {
        if (rule != State.Rule)
        {
            // The rule is how the sheet is read, not an edit: what it assigns becomes the reading edits are measured from, so no shot it
            // places is flagged as moved by an edit.
            var next = Rematch(State with { Rule = rule });
            Apply(next.Assignment is { } review ? next with { Assignment = review with { Shots = [.. review.Shots.Select(d => d with { DetectedBull = d.Bull })] } } : next);
        }
    }

    /// <summary>
    /// How many rounds the person says they fired at the group, sighters not counted, or null to stop checking (NOTES-FROM-PLANNING.md
    /// entry 95 section 2). The detector can never know this and the shooter always does, so it turns "is this mark two holes", which the
    /// image cannot answer, into "you fired ten and nine are marked", which arithmetic can.
    /// </summary>
    /// <summary>
    /// What the sheet was shot on, NOTES-FROM-PLANNING.md entry 162 section 3.2: the paper and the backing, each one of
    /// <see cref="TargetMaterial"/>'s choices or null. Anything else is recorded as null rather than kept, so no sixth word appears.
    /// </summary>
    /// <summary>
    /// Entry 229 section 1: a person's own name for this sheet, such as the letter written in its serial box. The printed codes name the
    /// design, which every copy printed from one PDF shares, so this is what tells three copies apart.
    /// </summary>
    /// <summary>Entry 416: the session's own conditions on the day; nothing entered is null.</summary>
    public void SetConditions(SessionConditions? conditions) => Apply(State with { Conditions = conditions is { IsEmpty: false } ? conditions : null });

    public void SetSheetLabel(string? label) => Apply(State with { SheetLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim() });

    /// <summary>
    /// Which sheet of a set this is, from nought, NOTES-FROM-PLANNING.md entry 243 section 3.1: read from the sheet's own codes when its
    /// design is a set of several sheets, so the sheets of one set can be pooled in any order.
    /// </summary>
    public void SetSetSheet(int? sheet) => Apply(State with { SetSheet = sheet });

    public void SetMaterial(string? paper, string? backing)
    {
        string? p = TargetMaterial.Paper(paper), b = TargetMaterial.Backing(backing);
        if (p != State.Paper || b != State.Backing)
        {
            Apply(State with { Paper = p, Backing = b });
        }
    }

    public void SetExpectedShots(int? shots)
    {
        int? value = shots is > 0 ? shots : null;
        if (value != State.ExpectedShots)
        {
            Apply(State with { ExpectedShots = value });
        }
    }

    /// <summary>
    /// Which rifle, barrel and load the sheet was shot with (NOTES-FROM-PLANNING.md entry 97 section 2). The rifle is kept whole, click value
    /// included, so a correction read from a saved marking is the one that was right when it was shot, whatever the record book says since.
    /// </summary>
    public void SetEquipment(Rifle? rifle, string? barrel, string? load)
    {
        string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var next = State with { Rifle = rifle, Barrel = Clean(barrel), Load = Clean(load) };
        if (next != State)
        {
            Apply(next);
        }
    }

    /// <summary>Takes every bull out of its subgroup.</summary>
    public void ClearSubgroups()
    {
        if (State.Subgroups is not null)
        {
            Apply(State with { Subgroups = null });
        }
    }

    /// <summary>
    /// Take one mark as two shots, NOTES-FROM-PLANNING.md entry 94 section 4: the shot moves to the first half and a second appears at the
    /// other, both on the bull the mark held. The size flag goes from both, because it was a statement about one mark that is now two, and
    /// the pair shows up in the queue as a bull holding two shots, which is the item that asks whether that is what happened.
    /// </summary>
    /// <returns>The id of the second shot.</returns>
    public int SplitShot(int id, PointD first, PointD second)
    {
        var shot = State.Find(id) ?? throw new ArgumentOutOfRangeException(nameof(id), id, "no such shot");
        Update(id, s => s with { Image = first, Oversize = null, Size = null, MeasuredDiameterInches = null, Provenance = Touched(s.Provenance) });
        return AddShot(second, shot.Bull);
    }

    /// <summary>
    /// Replaces the bulls and the detected shots with what the automatic path found, keeping shots placed by hand, as one step that
    /// can be undone. A kept shot that has no bull is assigned to its nearest under the new registration: marking by hand and then
    /// detecting left every hand-placed shot unassigned, measured from one aim across the whole sheet (entry 39 section 1).
    /// </summary>
    public void LoadDetections(ScaleReference scale, IEnumerable<BullAim> bulls, IEnumerable<(PointD Image, int? Bull)> detections, string summary)
    {
        ArgumentNullException.ThrowIfNull(detections);
        Load(scale, bulls, [.. detections.Select(d => (d.Image, d.Bull, (double?)null, (DetectedOversize?)null, (MarkSize?)null))], summary, null, null, null, (_, _) => null);
    }

    /// <summary>
    /// The same, with what the matching decided and what the detector refused, NOTES-FROM-PLANNING.md entry 70 section 4: each detected
    /// shot's figures are kept under the id it is given here, with the method, its reason and the refused candidates, so the editor can
    /// show a contested case and count what needs review. A shot kept from before carries no figures, because the matching did not place it.
    /// </summary>
    public void LoadDetections(ScaleReference scale, IEnumerable<BullAim> bulls, IReadOnlyList<DetectedShot> detections, ShotAssignmentResult? assignment, IEnumerable<RejectedCandidate> rejected, string summary, DetectionRecord? detection = null, GroupLab.Core.Capture.CaptureRecord? capture = null, int? setSheet = null)
    {
        ArgumentNullException.ThrowIfNull(detections);
        ArgumentNullException.ThrowIfNull(rejected);
        // The surviving detections are the ones no correction already speaks for (entry 143, question 42), so the details are built from
        // those rather than from every detection: an id here has to be the id the shot was actually given.
        Load(scale, bulls, [.. detections.Select(d => (d.Image, d.Assignment.Bull, d.DiameterInches, d.Oversize, d.Size))], summary, detection, capture, setSheet, (firstId, surviving) => assignment is null
            ? null
            : new AssignmentReview(assignment.Method, assignment.Reason,
                [.. surviving.Select((at, i) => AssignmentReview.Detail(firstId + i, detections[at].Assignment, detections[at].Assignment.Bull))],
                [.. rejected], assignment.Method) { Refused = assignment.Refused is { } r && bulls.ToList() is var all ? new RefusedChain(all[r.EmptyBull].Index, all[r.CrowdedBull].Index, r.Shots) : null });
    }

    private void Load(ScaleReference scale, IEnumerable<BullAim> bulls, IReadOnlyList<(PointD Image, int? Bull, double? Diameter, DetectedOversize? Oversize, MarkSize? Size)> detections, string summary, DetectionRecord? detection, GroupLab.Core.Capture.CaptureRecord? capture, int? setSheet, Func<int, IReadOnlyList<int>, AssignmentReview?> review)
    {
        int id = State.NextId;

        // Entry 532 section 3: what a person said of a bull survives a second reading of the same sheet, and a bull they mark by hand takes
        // none of the holes found again. The same bull is the same place in the design with the same label.
        var said = State.Bulls.Where(b => b.SetAside || b.ByHand).ToList();
        bulls = [.. bulls.Select(b => said.FirstOrDefault(s => s.Index == b.Index && s.Label == b.Label && s.Declared == b.Declared) is { } s
            ? b with { Scoring = b.Scoring && !s.SetAside, SetAside = s.SetAside, ByHand = s.ByHand } : b)];
        var byHand = bulls.Where(b => b.ByHand).Select(b => b.Index).ToHashSet();
        bool shifted = byHand.Count > 0 && WholeSheetShift() is { Certain: true, Moved: true };
        var registered = State with { Scale = scale, Bulls = [.. bulls], RegistrationSummary = summary, Detection = detection, Capture = capture, SetSheet = setSheet };

        // Entry 143, question 42: a correction survives a second detection. Only shots placed by hand used to be kept, so every hole a
        // person had moved or reassigned went back to where the detector put it, with nothing saying so.
        var kept = State.Shots
            .Where(s => s.Provenance is ShotProvenance.Manual or ShotProvenance.Corrected)
            .Select(s => s.Bull is null ? s with { Bull = NearestBull(registered, s.Image) } : s)
            .ToList();

        // The person's position and their chosen bull win over the detector's, so a detection they have already corrected is dropped rather
        // than added beside it. One hole never becomes two marks.
        var superseded = Superseded(scale, kept, detections, HoleWidth(detection, detections)).ToHashSet();
        var surviving = Enumerable.Range(0, detections.Count).Where(i => !superseded.Contains(i) && !OnByHand(detections[i].Image, detections[i].Bull)).ToList();
        bool OnByHand(PointD at, int? bull) => byHand.Count > 0 && ((bull is { } on && byHand.Contains(on)) || (!shifted && NearestBull(registered, at) is { } near && byHand.Contains(near)));

        int firstId = id;
        var detected = surviving.Select(i => detections[i])
            .Select(d => new MarkedShot(id++, d.Image, ShotProvenance.Automatic, Bull: d.Bull, MeasuredDiameterInches: d.Diameter, Oversize: d.Oversize, Size: d.Size))
            .ToList();

        Apply(Rematch(registered with
        {
            Shots = [.. kept, .. detected],
            NextId = id,
            Assignment = review(firstId, surviving),
        }));
    }

    /// <summary>
    /// How wide one hole is on this sheet, in inches, or null where nothing here can say.
    /// <para>
    /// Entry 143, question 42: the sheet's own size reference where it exists, and the stated calibre where it does not.
    /// <see cref="DetectionRecord.HoleSizeInches"/> is already that choice made, entry 141 section 4, so this reads it rather than making
    /// it again. The measured marks are the last resort, for the older call that carries no record.
    /// </para>
    /// </summary>
    private static double? HoleWidth(DetectionRecord? detection, IReadOnlyList<(PointD Image, int? Bull, double? Diameter, DetectedOversize? Oversize, MarkSize? Size)> detections)
    {
        if (detection?.HoleSizeInches is > 0 and var stated)
        {
            return stated;
        }

        if (detection?.Calibre?.DiameterInches is > 0 and var calibre)
        {
            return calibre;
        }

        var measured = detections.Select(d => d.Diameter).OfType<double>().Where(d => d > 0).Order().ToList();
        if (measured.Count > 0)
        {
            return measured[measured.Count / 2];
        }

        // Nothing here can say, which is the older call that carries no record and no measurements. The smallest hole any bullet makes is
        // the answer that cannot be too generous: a correction further than that from a fresh detection is a different mark on any sheet,
        // whatever was shot at it. Returning nothing instead would leave one hole carrying two marks, which is worse than either mistake
        // this rule can make.
        return SmallestHoleInches;
    }

    /// <summary>
    /// The smallest hole any bullet makes, in inches, as the detector uses it. It is the last-resort width for matching a correction to a
    /// fresh detection where the sheet has no size reference and no calibre was named.
    /// </summary>
    private const double SmallestHoleInches = 0.16;

    /// <summary>
    /// Which of the fresh detections are the same holes as shots the person has already corrected, by index.
    /// <para>
    /// Entry 143, question 42: nearest within one hole's width, so a correction that moved a mark onto the hole beside it is recognised as
    /// that hole, and a correction moved further than a hole's width survives on its own because nothing fresh is the same mark. Each
    /// detection can answer for one corrected shot only, or two corrections a person made close together would both swallow it.
    /// </para>
    /// <para>
    /// A shot placed by hand is never matched. It was not the detector's to begin with, and the detector finding a hole there now is the
    /// detector finding a hole the person already knew about, which is the case where two marks for one hole would be wrong in the other
    /// direction: the person's mark is the record and the fresh one is the duplicate.
    /// </para>
    /// </summary>
    private static List<int> Superseded(ScaleReference scale, IReadOnlyList<MarkedShot> kept, IReadOnlyList<(PointD Image, int? Bull, double? Diameter, DetectedOversize? Oversize, MarkSize? Size)> fresh, double? holeInches)
    {
        var gone = new List<int>();
        if (holeInches is not > 0 || fresh.Count == 0)
        {
            return gone;
        }

        var taken = new bool[fresh.Count];
        var at = fresh.Select(d => scale.ToTarget(d.Image)).ToList();

        foreach (var shot in kept.Where(s => s.Provenance == ShotProvenance.Corrected))
        {
            var here = scale.ToTarget(shot.Image);
            int best = -1;
            double closest = holeInches.Value;

            for (int i = 0; i < fresh.Count; i++)
            {
                if (taken[i])
                {
                    continue;
                }

                double dx = at[i].X - here.X, dy = at[i].Y - here.Y;
                double away = Math.Sqrt((dx * dx) + (dy * dy));
                if (away <= closest)
                {
                    closest = away;
                    best = i;
                }
            }

            if (best >= 0)
            {
                taken[best] = true;
                gone.Add(best);
            }
        }

        return gone;
    }

    /// <summary>
    /// How many hand corrections a second detection would carry over, so the button can say it before it is pressed.
    /// <para>
    /// Entry 143, question 42: "make the button honest". A person who has spent ten minutes settling a sheet is entitled to know that
    /// pressing this keeps that work, and a count is the shortest way to say it.
    /// </para>
    /// </summary>
    public int CorrectionsThatWouldBeKept() => State.Shots.Count(s => s.Provenance is ShotProvenance.Manual or ShotProvenance.Corrected);

    /// <summary>
    /// The matching rule of NOTES-FROM-PLANNING.md entry 70 section 3, applied after every change to the shots.
    /// <list type="number">
    /// <item><b>A person's choice of bull is a constraint, not an input.</b> A shot whose bull a person chose keeps it; every other shot is
    /// matched, including one placed by hand whose bull the software picked, because placing a hole is not choosing a bull (entry 74
    /// section 1, correcting entry 70). Re-solving the chosen ones too would let one reassignment silently reverse another, which
    /// DESIGN.md section 2 rules out. Positions are never re-solved: a mark a person placed or moved stays where they put it.</item>
    /// <item><b>The rest re-solve on every edit</b>, against the bulls no such decision holds, so a shot added, moved or deleted never leaves
    /// an answer computed for a different set of shots.</item>
    /// <item><b>A shot the re-solve moves stays visible</b> as moved, <see cref="AssignmentReview.Moved"/>, for as long as it stays moved.</item>
    /// <item><b>Section 13's counts rule holds live.</b> More unplaced shots than free bulls, and no matching is forced: each goes to its nearest
    /// free bull, every one is flagged, and <see cref="AssignmentReview.MethodChanged"/> says so. Sighter and scoring bulls are separate
    /// pools with the rule applied in each, so a sighter's hole is never matched to a scoring bull (entry 73 section 1).</item>
    /// <item><b>Undo restores the pins</b> as well as the positions, because both are the state undo keeps.</item>
    /// </list>
    /// It runs while a detected sheet is loaded: it needs the page mapping and each bull's declared position, and classifies against the
    /// declared geometry (entry 70 section 5). A marking with no detection, or one reopened from a file, which keeps no mapping, is left
    /// to the nearest-bull rule it has always used.
    /// </summary>
    private static MarkingState Rematch(MarkingState state)
    {
        if (state.Assignment is not { } previous || state.Scale is not SheetReference sheet || state.Bulls.Any(b => b.Declared is null))
        {
            return state;
        }

        // A bull a person's choice holds is full once it holds what the rule expects of it, one unless the rule names more (entry 113 section 4).
        var held = state.Shots.Where(s => s.IsShot && s.BullChosen && s.Bull is not null).GroupBy(s => s.Bull!.Value).ToDictionary(g => g.Key, g => g.Count());
        var rule = state.Rule;
        int Room(int bull) => (rule?.For(bull) ?? 1) - held.GetValueOrDefault(bull);
        var taken = held.Keys.ToHashSet();
        var free = state.Shots.Where(s => s.IsShot && !s.BullChosen).ToList();
        var open = state.Bulls.Where(b => !b.ByHand && (rule is { NearestOnly: true } || Room(b.Index) > 0)).ToList();

        var placed = free.Select(s => sheet.Mapping.ToPage(s.Image)).ToList();
        var impact = SheetOffset(state, rule, open, placed);
        if (impact is { Certain: true, Moved: true })
        {
            // Entry 130 section 3.1: assign in the shifted frame. The shots are moved back by the offset so that each one is compared with
            // the bull it was aimed at rather than the bull it happens to have landed nearest, which is the whole defect. Nothing stored
            // moves: this is a frame the matching runs in, and the shots keep the positions they were detected at.
            placed = [.. placed.Select(p => new PointD(p.X - impact.Shift.X, p.Y - impact.Shift.Y))];
        }

        // Entry 532 section 3(a): a bull set aside as a sighter takes every hole nearest it, however many, and the rest are matched without it.
        var bulls = new Dictionary<int, int?>();
        if (state.Bulls.Any(b => b.SetAside))
        {
            for (int i = free.Count - 1; i >= 0; i--)
            {
                var at = placed[i];
                var nearest = state.Bulls.MinBy(b => Math.Pow(b.Declared!.Value.X - at.X, 2) + Math.Pow(b.Declared!.Value.Y - at.Y, 2))!;
                if (nearest is { SetAside: true, ByHand: false })
                {
                    bulls[free[i].Id] = nearest.Index;
                    free.RemoveAt(i);
                    placed.RemoveAt(i);
                }
            }

            open = [.. open.Where(b => !b.SetAside)];
        }

        var kept = KeptAtTapped(state, rule, placed, held);
        if (kept is not null)
        {
            // A tapped bull already full of shots the person chose for it still takes the others nearest it.
            var keeps = kept.Where(k => k is not null).Select(k => k!.Value).ToHashSet();
            open = [.. state.Bulls.Where(b => open.Contains(b) || keeps.Contains(b.Index))];
        }

        int Places(int bull) => Math.Max(Math.Max(1, Room(bull)), kept?.Count(k => k == bull) ?? 0);
        var result = ShotAssignment.Assign([.. placed], [.. open.Select(b => b.Declared!.Value)], scoring: [.. open.Select(b => b.Scoring)],
            capacity: rule is null ? ShotAssignment.OneBullTakesAll([.. open.Select(b => b.Scoring)], placed.Count) : [.. open.Select(b => Places(b.Index))],
            nearestOnly: rule?.NearestOnly == true,
            kept: kept is null ? null : [.. kept.Select(k => k is { } bull ? open.FindIndex(b => b.Index == bull) : (int?)null)]);
        int? Index(int? position) => position is { } p && p >= 0 ? open[p].Index : null;

        var details = new List<ShotAssignmentDetail>(free.Count);
        for (int i = 0; i < free.Count; i++)
        {
            var matched = result.Shots[i];
            int? bull = Index(matched.Bull);
            bulls[free[i].Id] = bull;
            // A shot the matching has not placed before, one just placed by hand, is measured against the bull it was given when placed.
            details.Add(AssignmentReview.Detail(free[i].Id, matched with { Bull = bull, NearestBull = Index(matched.NearestBull) ?? -1 }, previous.For(free[i].Id) is { } before ? before.DetectedBull : free[i].Bull));
        }

        string reason = taken.Count == 0
            ? result.Reason
            : string.Create(CultureInfo.InvariantCulture, $"{result.Reason}, over the {free.Count} shots whose bull nobody chose and the {open.Count} bulls no choice of yours holds");
        return state with
        {
            Shots = [.. state.Shots.Select(s => bulls.TryGetValue(s.Id, out int? bull) ? s with { Bull = bull } : s)],
            Assignment = previous with { Method = result.Method, Reason = reason, Shots = [.. details], Refused = result.Refused is { } r ? new RefusedChain(open[r.EmptyBull].Index, open[r.CrowdedBull].Index, r.Shots) : null },
        };
    }

    /// <summary>
    /// Question 124 (a), Alan's yes of 2026-12-26: a bull tapped under "Some bulls took two or more" keeps every hole nearest it, however many,
    /// while no tapped bull is short of the two its tap promised. Where one is short, a hole nearest another tapped bull may be the one it is
    /// missing, so null is returned and the sheet is matched with two places a tapped bull, as it always was. The bull each of
    /// <paramref name="placed"/> stays at, or null for a hole to be matched.
    /// </summary>
    private static IReadOnlyList<int?>? KeptAtTapped(MarkingState state, AssignmentRule? rule, IReadOnlyList<PointD> placed, IReadOnlyDictionary<int, int> held)
    {
        if (rule is null || rule.NearestOnly)
        {
            return null;
        }

        // A bull said not to be fired at takes no hole, so a hole nearest it is judged by the nearest bull that was.
        var bulls = state.Bulls.Where(b => !b.ByHand && rule.For(b.Index) > 0).ToList();
        var tapped = bulls.Where(b => b.Scoring && rule.For(b.Index) > 1).Select(b => b.Index).ToHashSet();
        if (tapped.Count == 0)
        {
            return null;
        }

        int?[] kept = [.. placed.Select(p => bulls.MinBy(b => Math.Pow(b.Declared!.Value.X - p.X, 2) + Math.Pow(b.Declared!.Value.Y - p.Y, 2))!.Index)
            .Select(b => tapped.Contains(b) ? b : (int?)null)];
        return tapped.All(b => held.GetValueOrDefault(b) + kept.Count(k => k == b) >= rule.For(b)) ? kept : null;
    }

    /// <summary>
    /// The sheet's point of impact, NOTES-FROM-PLANNING.md entry 130 section 3.1, or null where it must not be applied.
    /// <para>
    /// <b>The restraint is real, and it is the matching that delivers it, not this solve.</b> Question 46 measured both readings on scan 5,
    /// and they return the same shift: solving over every printed bull and solving over only the aimed ones give -0.995, -0.924 in alike.
    /// They differ in confidence, and an offset only moves anything when it is certain. The wide solve is not certain, so it does nothing,
    /// the assignment falls through to the matching, which does consider only the bulls the shooter named, and scan 5 comes out exactly as
    /// his table says.
    /// <para>
    /// Narrowing this to the aimed bulls, which an earlier version of this comment described as the whole of the design, does not improve
    /// the offset by a thousandth of an inch. It makes the solver <i>certain</i> of a shift a quarter of an inch from the one the shooter's
    /// own table implies, and acting on it put five of twenty shots on bulls nobody aimed at. `SheetOffsetWideOrNarrowTests` pins all of
    /// that, including the 0.247 in gap, which is the number to watch: the solver is not recovering this sheet's offset, and until it does,
    /// being uncertain is the only thing keeping it from being wrong out loud.
    /// </para>
    /// </para>
    /// <para>
    /// The offset has to be both certain and worth more than a tenth of an inch before it moves anything, so an ordinary sheet shot at its
    /// own bulls is assigned exactly as it was before this existed.
    /// </para>
    /// </summary>
    private static ImpactOffset? SheetOffset(MarkingState state, AssignmentRule? rule, IReadOnlyList<BullAim> open, IReadOnlyList<PointD> placed)
    {
        // Entry 229 section 4: with no rule chosen, a sheet of one shot per bull all off by the same amount; choosing nearest bull undoes it.
        if (rule is null && placed.Count > 0)
        {
            return ImpactOffsets.WholeSheet([.. placed.Select(p => new Offset(p.X, p.Y))], [.. open.Select(b => new Offset(b.Declared!.Value.X, b.Declared!.Value.Y))],
                [.. open.Select((b, i) => (b, i)).Where(x => x.b.Scoring).Select(x => x.i)]);
        }

        if (rule is null || rule.NearestOnly || rule.PerBull.IsEmpty || placed.Count == 0)
        {
            return null;
        }

        var aimed = new List<int>();
        for (int i = 0; i < open.Count; i++)
        {
            // Every scoring bull, not only the ones aimed at: AimedBulls.For lists them all and gives nought shots to the rest. Measured
            // both ways in question 46, the shift is identical and only the confidence changes, so this stays as it is deliberately.
            // Question 92: the bulls aimed at come from the rule's own list where it has one, never from which bulls it names a count for.
            if (rule.Aimed is { } aimedBulls ? aimedBulls.Contains(open[i].Index) : open[i].Scoring)
            {
                aimed.Add(i);
            }
        }

        return aimed.Count == 0
            ? null
            : ImpactOffsets.Solve(
                "the sheet",
                [.. placed.Select(p => new Offset(p.X, p.Y))],
                [.. open.Select(b => new Offset(b.Declared!.Value.X, b.Declared!.Value.Y))],
                aimed);
    }

    /// <summary>
    /// Entry 229 section 4: the common offset the shots were assigned in, where the whole-sheet rule moved them, for the screen to say so and
    /// offer the undo; null otherwise.
    /// </summary>
    public ImpactOffset? WholeSheetShift()
    {
        var state = State;
        if (state.Rule is not null || state.Scale is not SheetReference sheet || state.Bulls.Count == 0 || state.Bulls.Any(b => b.Declared is null))
        {
            return null;
        }

        var free = state.Shots.Where(s => s.IsShot && !s.BullChosen).ToList();
        return SheetOffset(state, null, state.Bulls.ToList(), [.. free.Select(s => sheet.Mapping.ToPage(s.Image))]);
    }

    /// <summary>
    /// Entry 376 section A2: where the holes fit more than one set of bulls equally well and nobody has said which were fired at, the
    /// question to put to the person in the middle of the screen, with GroupLab's guess first; null where nothing needs asking. The guess
    /// is what the figures use until it is answered. Answering is <see cref="AnswerWhichBulls"/>, the same rule "Bulls you fired at" sets.
    /// </summary>
    public BullsQuestion? WhichBulls()
    {
        var state = State;
        if (state.Rule is not null || state.Scale is not SheetReference sheet || state.Bulls.Count == 0 || state.Bulls.Any(b => b.Declared is null))
        {
            return null;
        }

        var open = state.Bulls.ToList();
        var free = state.Shots.Where(s => s.IsShot && !s.BullChosen).Select(s => sheet.Mapping.ToPage(s.Image)).ToList();
        var read = ImpactOffsets.ReadWholeSheet([.. free.Select(p => new Offset(p.X, p.Y))], [.. open.Select(b => new Offset(b.Declared!.Value.X, b.Declared!.Value.Y))],
            [.. open.Select((b, i) => (b, i)).Where(x => x.b.Scoring).Select(x => x.i)]);
        if (read is not { Ask: true })
        {
            return null;
        }

        return new BullsQuestion([.. read.Choices.Select(c => new BullsChoice(
            AimedBulls.Words([.. c.Bulls.Select(i => open[i].Label)]),
            ImpactOffsets.Landed(c.Shift),
            [.. c.Bulls.Select(i => open[i].Index)],
            c == read.Taken))]);
    }

    /// <summary>Entry 376 section A2: the person's answer, as the rule "Bulls you fired at" makes, one shot each.</summary>
    public void AnswerWhichBulls(BullsChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        SetAssignmentRule(AimedBulls.For(State.Bulls, choice.Indexes));
    }

    private void Update(int id, Func<MarkedShot, MarkedShot> change)
    {
        if (State.Find(id) is not { } shot)
        {
            return;
        }

        Apply(Rematch(State with { Shots = State.Shots.Replace(shot, change(shot)) }));
    }

    private static ShotProvenance Touched(ShotProvenance provenance) => provenance == ShotProvenance.Automatic ? ShotProvenance.Corrected : provenance;
}
