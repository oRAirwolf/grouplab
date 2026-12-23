using System.Collections.Immutable;
using GroupLab.Core.Detection;
using GroupLab.Core.Imaging;

namespace GroupLab.Core.Marking;

/// <summary>
/// A shot as the automatic path found it: its position in image pixels, how stage S9 assigned it (NOTES-FROM-PLANNING.md entry 70 section
/// 4), and the diameter the detector measured, which the canvas draws (entry 76 section 4).
/// </summary>
public sealed record DetectedShot(PointD Image, AssignedShot Assignment, double? DiameterInches = null, DetectedOversize? Oversize = null, MarkSize? Size = null);

/// <summary>
/// How many single holes' area a detected mark holds, and where its two halves would sit if it is two, NOTES-FROM-PLANNING.md entry 95
/// section 2. It rides on every detected mark rather than only on flagged ones, because when a person says how many rounds they fired and
/// the count disagrees, the marks nearest the threshold are the ones to look at, and those are mostly below it.
/// <para>
/// <see cref="Beside"/> names the sheet's own printing the mark lies on or within a crinkle's reach of, "marker 18" or the printed words
/// "25", where there is any: with more marks than rounds those are looked at first (NOTES-FROM-PLANNING.md entry 354 section 1.6).
/// </para>
/// </summary>
public sealed record MarkSize(double Holes, PointD? SplitA = null, PointD? SplitB = null, string? Beside = null);

/// <summary>
/// A detection flagged as oversized, NOTES-FROM-PLANNING.md entry 82 section 6: about how many single holes' area it holds, and whether the
/// size it was judged against came from too few marks to trust. It reaches the marking so the person sees it, not only the analysis.
/// <para>
/// <see cref="SplitA"/> and <see cref="SplitB"/> are where the two halves sit if the mark is two holes, in image pixels, from the same
/// weighted split the detector uses when it does cut a blob. They exist so that taking the mark as two shots is a key press rather than a
/// tap on the image: NOTES-FROM-PLANNING.md entry 94 section 4 found the two-minute loop breaking at exactly the item the flag exists to
/// raise, because the only way to add the second shot was the mouse.
/// </para>
/// <para>
/// <see cref="Joined"/> marks a shot placed on the one hole-sized part of a mark twice a hole across or more, NOTES-FROM-PLANNING.md entry
/// 291 section 7 item 4: a hole read together with the printed rings or paper beside it. <see cref="Holes"/> is then the whole mark's area in
/// holes, and the shot itself is a single hole where it was placed, so it is shown for review rather than offered as two shots.
/// <see cref="AcrossInches"/> is that whole mark's size across, inches at the sheet's own scale, and <see cref="AcrossHoles"/> the same in
/// single holes across, so the sentence can say how much bigger than the bullet the mark was (NOTES-FROM-PLANNING.md entry 318 section 1).
/// </para>
/// </summary>
public sealed record DetectedOversize(double Holes, bool Tentative, PointD? SplitA = null, PointD? SplitB = null, double? CalibreHoles = null, bool Joined = false,
    double? AcrossInches = null, double? AcrossHoles = null)
{
    /// <summary>
    /// The sentence for a shot, in plain words and without naming one cause. <paramref name="bulletInches"/> is the caliber named, where
    /// there is one: a mark joined to what lies beside it is then said in bullets across, the size a shooter knows, and otherwise in holes.
    /// </summary>
    public string Describe(string shot, double? bulletInches = null) => Joined
        ? (AcrossInches, bulletInches, AcrossHoles) switch
        {
            ({ } across, { } bullet, _) when bullet > 0 => Checked(shot, across / bullet, "your bullet"),
            (_, _, { } holes) => Checked(shot, holes, "a single hole"),
            _ => string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{shot} was read as one mark about {Holes:0.0} holes' area, a hole joined to the print or paper beside it, and was placed on the part the size of one hole. Check it sits on the hole, and move it if it does not."),
        }
        : Tentative
        ? string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{shot} may be two holes: it covers about {Holes:0.0} holes' area, judged from too few marks to be sure. Look at it, and name the caliber if it is not named.{More}")
        : string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{shot} covers about {Holes:0.0} holes' area: two shots through one hole, or a hole joined to ink, would each read this way. Look at it, and take it as two shots if it is.{More}");

    /// <summary>Entry 318 section 1: a mark much bigger than the bullet, said as how many times across, and what to check.</summary>
    private static string Checked(string shot, double times, string against) => string.Create(System.Globalization.CultureInfo.InvariantCulture,
        $"The mark under {ShotLabels.InSentence(shot)} is {times:0.0} times {against} across, a hole read together with the print or paper beside it, and the shot was put on the part the size of one hole. Check that the hole is where GroupLab put it, and move it if it is not.");

    /// <summary>
    /// Entries 196 section 2.3 and 197: where the area holds about three holes of the named caliber, it may be three shots. Three places
    /// cannot be read from one ragged outline honestly: the two-way split already sits toward the middle, and a three-way one would put a
    /// shot where the outline merely bulges. So it is said, and the person takes it as two and marks the rest by hand. Without a caliber
    /// no count past two is guessed; the sentence says a caliber is what would tell. <see cref="CalibreHoles"/> is the mark's area in
    /// holes of the named caliber, null when none was named.
    /// </summary>
    private string More => CalibreHoles switch
    {
        >= 2.5 => " It may be three or more: take it as two shots, then mark any more by hand with Impact.",
        null when Holes >= 2.5 => " Name the caliber and GroupLab can say whether it may be three.",
        _ => "",
    };
}

/// <summary>
/// A candidate the hole detector refused: where it was in image pixels, how large it read, and why. The concept's review queue shows two
/// kinds, a candidate below the size gate and a marker caption rejected on stroke width, so they reach the marking rather than only the
/// trace (NOTES-FROM-PLANNING.md entry 70 section 4).
/// </summary>
public sealed record RejectedCandidate(PointD Image, double DiameterInches, string Reason);

/// <summary>
/// One shot's assignment as a person reviews it, in inches: the bull it holds and its distance there, its nearest bull and that distance,
/// the margin between its nearest and second-nearest bulls, and whether it wants a look, because the margin is small or the matching gave
/// it a bull other than its nearest. Keyed by the marking's shot id, not by a position in a list. <see cref="DetectedBull"/> is the bull
/// detection first gave it, so a shot the matching has since moved can be shown as moved for as long as it stays moved (entry 70 section 3).
/// </summary>
public sealed record ShotAssignmentDetail(int ShotId, int? Bull, double DistanceInches, int NearestBull, double NearestInches, double MarginInches, bool Ambiguous, int? DetectedBull);

/// <summary>
/// What the matching decided, carried into the marking so the editor shows it rather than rebuilding it from the trace (NOTES-FROM-PLANNING.md
/// entry 70 section 4): the method and its one-line reason, each detected shot's figures, and the candidates detection refused.
/// <para>
/// <see cref="Reason"/> is a note about the method, such as "as many shots as bulls". The contested card's sentence is not stored: it is
/// composed where it is shown, from one shot's figures and the other shots' bulls.
/// </para>
/// </summary>
public sealed record AssignmentReview(AssignmentMethod Method, string Reason, ImmutableList<ShotAssignmentDetail> Shots, ImmutableList<RejectedCandidate> Rejected, AssignmentMethod DetectedMethod)
{
    /// <summary>
    /// The shots the matching has moved off the bull they first had, the one detection gave them or, for a shot placed by hand, the one it
    /// was placed with, because an edit elsewhere took that bull or freed another (entry 70 section 3 item 3). Resolving one contested case
    /// can cause a second, and the second must never be invisible.
    /// </summary>
    public IEnumerable<ShotAssignmentDetail> Moved => Shots.Where(s => s.Bull != s.DetectedBull);

    /// <summary>A long chain of shifts the matching asked for and was refused, by the bulls' own indexes, or null (<see cref="RefusedChain"/>).</summary>
    public RefusedChain? Refused { get; init; }

    /// <summary>What a person is told when a long chain of shifts was refused, naming the bull with no hole and the one with two; null otherwise.</summary>
    public static string? RefusedWords(MarkingState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Assignment?.Refused is not { } chain)
        {
            return null;
        }

        string Label(int index) => state.Bulls.FirstOrDefault(b => b.Index == index)?.Label ?? (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Bull {Label(chain.EmptyBull)} has no hole and bull {Label(chain.CrowdedBull)} has two. Giving each bull one would have moved {chain.Shots} other shots off their own bulls, so GroupLab left them where they are. Look for a hole not marked at bull {Label(chain.EmptyBull)}, and for a mark that is not a hole at bull {Label(chain.CrowdedBull)}.");
    }

    /// <summary>
    /// Whether the method is no longer the one detection used: an edit took the unplaced shots above the bulls left to them, so matching
    /// stopped being forced, or back below. A method that changes without saying so is a confident wrong answer (entry 70 section 3 item 4).
    /// </summary>
    public bool MethodChanged => Method != DetectedMethod;

    /// <summary>The figures for one shot, or null for a shot the matching did not place, such as one whose bull a person chose.</summary>
    public ShotAssignmentDetail? For(int shotId) => Shots.FirstOrDefault(s => s.ShotId == shotId);

    /// <summary>How many shots want a person's look: the concept's "2 of 26 need review".</summary>
    public int NeedingReview => Shots.Count(s => s.Ambiguous);

    /// <summary>A matched shot's figures, from the page dmm <see cref="ShotAssignment"/> works in to inches.</summary>
    internal static ShotAssignmentDetail Detail(int shotId, AssignedShot shot, int? detectedBull) =>
        new(shotId, shot.Bull, shot.Distance / DmmPerInch, shot.NearestBull, shot.NearestDistance / DmmPerInch, shot.Margin / DmmPerInch, shot.Ambiguous, detectedBull);

    private const double DmmPerInch = 254;
}
