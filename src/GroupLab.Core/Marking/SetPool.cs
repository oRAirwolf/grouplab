using System.Collections.Immutable;
using System.Globalization;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Imaging;
using GroupLab.Core.Registration;

namespace GroupLab.Core.Marking;

/// <summary>Entry 512 section 3: a set, the chosen sheets that are loose sheets standing in for its sheets, and the places they may take.</summary>
public sealed record StandIn(TargetDefinition Set, IReadOnlyList<int> Loose, IReadOnlyList<int> Places);

/// <summary>What pooling the sheets of one set found: which sheets are here, missing or read twice, the bulls the set holds, and the group.</summary>
public sealed record SetPoolResult(int SetSize, IReadOnlyList<int> Found, IReadOnlyList<int> Missing, IReadOnlyList<int> Repeated, int BullsInSet,
    int Shots, GroupFigures? Figures, string Said);

/// <summary>
/// NOTES-FROM-PLANNING.md entry 243 section 3.1: a set of sheets from "Made for your optic" analyzed as one group. The sheets are scanned or
/// photographed in any order; each one's codes say which of the set it is (<see cref="MarkingState.SetSheet"/>), so the set knows how
/// many sheets it has and how many shots to expect, and says which sheets are still missing. The group is every shot about its own bull on
/// its own sheet, docs/STATISTICS.md's rule for groups shot at separate aim points. A sheet read twice counts once.
/// </summary>
public static class SetPool
{
    public static SetPoolResult Pool(TargetDefinition definition, IReadOnlyList<MarkingState> sheets)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(sheets);
        int size = definition.Tiling is { } set ? set.Cols * set.Rows : 1;
        int bulls = definition.Bulls.Count(b => b.Scoring) * size;
        var read = sheets.Where(s => s.SetSheet is not null).ToList();
        var found = read.Select(s => s.SetSheet!.Value).Distinct().Order().ToList();
        var repeated = read.GroupBy(s => s.SetSheet!.Value).Where(g => g.Count() > 1).Select(g => g.Key).Order().ToList();
        var missing = Enumerable.Range(0, size).Except(found).ToList();
        var once = read.GroupBy(s => s.SetSheet!.Value).Select(g => g.First()).ToList();
        var figures = GroupAnalysis.Pooled(once);
        int shots = figures?.Shots ?? 0;
        // Entry 358 section 3: a set of labels says label, not sheet.
        string noun = PageSizes.IsLabel(definition.Page.Size) ? "label" : "sheet";
        return new SetPoolResult(size, found, missing, repeated, bulls, shots, figures, Words(size, found, missing, repeated, bulls, shots, noun));
    }

    /// <summary>How far apart the sheets are laid in <see cref="Composite"/>, page dmm: a page's width and an inch, so no two bulls meet.</summary>
    private const double SheetGap = 254;

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 420 section 1: the pooled set as one marking, so the analysis screen shows it as it shows a sheet. Each
    /// sheet read (once, as <see cref="Pool"/> counts it) is laid beside the last on one page, its bulls where they print and each shot at
    /// its own offset from its own bull in inches, as its sheet measured it with that sheet's own scale; so every figure the screen works
    /// out from the marking is the pooled group's. A bull is named sheet.bull, "2.5" for bull 5 on sheet 2, which is how the Shots list says
    /// which sheet each shot came from, and <see cref="SheetOf"/> reads the sheet back from a bull's index.
    /// </summary>
    public static MarkingState Composite(TargetDefinition definition, IReadOnlyList<MarkingState> sheets)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(sheets);
        var once = sheets.Where(s => s.SetSheet is not null && s.Scale is not null).GroupBy(s => s.SetSheet!.Value).OrderBy(g => g.Key).Select(g => g.First()).ToList();
        int size = definition.Tiling is { } set ? set.Cols * set.Rows : 1;
        return Composite(definition.Page.Width + SheetGap, once,
            string.Create(CultureInfo.InvariantCulture, $"{once.Count} sheet{(once.Count == 1 ? "" : "s")} of {definition.Name} pooled, each shot about its own bull with its own sheet's scale"),
            string.Create(CultureInfo.InvariantCulture, $"{definition.Name}, {once.Count} of {size} sheets pooled"));
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 423 section 3: pictures with no codes to say what they are, a store-bought target or an untagged
    /// photograph, pooled as one group because the person said so. Each counts as a sheet of its own in the order given, with its own scale;
    /// a picture with no scale yet adds nothing until it has one.
    /// </summary>
    public static MarkingState CompositeOfPictures(IReadOnlyList<MarkingState> pictures)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        var numbered = pictures.Select((p, i) => p with { SetSheet = i }).Where(p => p.Scale is not null).ToList();
        return Composite(PictureGap, numbered,
            string.Create(CultureInfo.InvariantCulture, $"{numbered.Count} of {pictures.Count} pictures pooled, each shot about its own aim point with its own picture's scale"),
            string.Create(CultureInfo.InvariantCulture, $"{pictures.Count} picture{(pictures.Count == 1 ? "" : "s")} pooled"));
    }

    /// <summary>How far apart pictures with no page size are laid, page dmm: ten feet, wider than any target photographed whole.</summary>
    private const double PictureGap = 120 * 254;

    private static MarkingState Composite(double across, IReadOnlyList<MarkingState> once, string summary, string label)
    {
        var bulls = ImmutableList.CreateBuilder<BullAim>();
        var shots = ImmutableList.CreateBuilder<MarkedShot>();
        int next = 1;
        foreach (var sheet in once)
        {
            int k = sheet.SetSheet!.Value;
            var scale = sheet.Scale!;
            PointD Page(PointD image) => scale.ToTarget(image) is var t ? new PointD((k * across) + (t.X * 254), t.Y * 254) : default;
            var at = new Dictionary<int, PointD>();
            foreach (var bull in sheet.Bulls)
            {
                at[bull.Index] = Page(bull.Image);
                bulls.Add(new BullAim(Index(k, bull.Index), string.Create(CultureInfo.InvariantCulture, $"{k + 1}.{bull.Label}"), at[bull.Index], bull.Scoring));
            }

            var marked = sheet.Shots.Where(s => s.IsShot).ToList();
            var offsets = GroupAnalysis.CompositeOffsets(sheet, marked);
            for (int i = 0; i < marked.Count; i++)
            {
                var shot = marked[i];
                var image = shot.Bull is { } b && at.TryGetValue(b, out var origin) && offsets.Count == marked.Count
                    ? new PointD(origin.X + (offsets[i].X * 254), origin.Y + (offsets[i].Y * 254))
                    : Page(shot.Image);
                // Entry 424 section 3: a shot marked as a sighter or a flyer stays so in the pool, so the pool counts what its sheet counted.
                shots.Add(new MarkedShot(next++, image, shot.Provenance, shot.Exclusion, false, shot.Bull is { } own ? Index(k, own) : null, shot.BullChosen, shot.MeasuredDiameterInches)
                {
                    Sighter = shot.Sighter,
                    Flyer = shot.Flyer,
                });
            }
        }

        // The sheets measured in real inches stay real; one that was not makes the whole set sheet inches, as a sheet's own figures say.
        bool real = once.Count > 0 && once.All(s => s.Scale is SheetReference { RealInches: true });
        var identity = new HomographyMapping(new Homography([1, 0, 0, 0, 1, 0, 0, 0, 1]));
        T? Same<T>(Func<MarkingState, T?> of) => once.Select(of).Distinct().ToList() is [var only] ? only : default;
        return new MarkingState(null, new SheetReference(identity, summary) { PrintScale = real ? 1 : null }, null, bulls.ToImmutable(), shots.ToImmutable(), next,
            summary, Calibre: once.Select(s => s.Calibre).FirstOrDefault(c => c is not null), ShotDistanceInches: Same(s => s.ShotDistanceInches),
            Rifle: Same(s => s.Rifle), Barrel: Same(s => s.Barrel), Load: Same(s => s.Load), SheetLabel: label);
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 512 section 3 (report 57's suggestion, Alan's yes to the narrow case): whether a loose sheet of
    /// <paramref name="loose"/> can stand in for a sheet of the set <paramref name="set"/>, so a spoiled sheet can be replaced: one page,
    /// the same page size, and the same bulls where every sheet of the set has them, ring for ring. Mixing other designs waits on question 51.
    /// </summary>
    public static bool StandsIn(TargetDefinition set, TargetDefinition loose)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(loose);
        return set.Tiling is { } t && t.Cols * t.Rows >= 2 && loose.Tiling is null && SameBulls(set, loose);
    }

    /// <summary>
    /// Error report 68: whether two designs print the same bulls on the same page, ring for ring: the same page size, every bull in the same
    /// place with the same rings. A set's sheet and a loose sheet of its design are the same bulls; with <paramref name="anyInk"/>, so is one
    /// design printed in another color.
    /// </summary>
    public static bool SameBulls(TargetDefinition a, TargetDefinition b, bool anyInk = false)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Page.Width != b.Page.Width || a.Page.Height != b.Page.Height || !a.Bulls.SequenceEqual(b.Bulls))
        {
            return false;
        }

        // A ring is the same ring in another color: its size, shape and turn, and whether it is ink or bare paper, not which ink.
        object Ring(TargetDefinition d, Disc disc) => anyInk ? (disc.Diameter, disc.Shape, disc.Rotation, d.Inks.FirstOrDefault(i => i.Key == disc.Ink)?.Role) : disc;
        foreach (string key in a.Bulls.Select(x => x.RingSet).Distinct())
        {
            if (a.RingSets.FirstOrDefault(r => r.Key == key) is not { } ra || b.RingSets.FirstOrDefault(r => r.Key == key) is not { } rb
                || !ra.Discs.Select(x => Ring(a, x)).SequenceEqual(rb.Discs.Select(x => Ring(b, x))))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Suggestion 68 (Alan's yes, 2026-12-05): whether two designs put their bulls in the same places on the same page, whatever their shape:
    /// the same page size and every bull at the same center, in the same order, such as the C bull and E bull sheets of one layout. A bull
    /// that an option such as "Load block" moves is a center that differs, so those sheets are not the same places.
    /// </summary>
    public static bool SameBullPlaces(TargetDefinition a, TargetDefinition b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Page.Width == b.Page.Width && a.Page.Height == b.Page.Height && a.Bulls.Count == b.Bulls.Count
            && a.Bulls.Zip(b.Bulls).All(p => p.First.X == p.Second.X && p.First.Y == p.Second.Y);
    }

    /// <summary>
    /// Entry 512 section 3: sheets chosen together where one design is a set and every other is a loose sheet that stands in for its sheets
    /// (<see cref="StandsIn"/>): the set, which of the chosen are loose (their indices), and the set's sheets missing from those chosen, which
    /// they may stand in for, counting from 0. Null when the sheets are not that: one design only, two sets, a loose sheet whose bulls differ,
    /// or a set's sheet whose codes did not say which it is.
    /// </summary>
    public static StandIn? FindStandIn(IReadOnlyList<(string? Id, TargetDefinition? Definition, MarkingState State)> sheets)
    {
        ArgumentNullException.ThrowIfNull(sheets);
        var designs = sheets.GroupBy(s => s.Id ?? "").ToList();
        var sets = designs.Where(g => g.First().Definition is { Tiling: { } t } && t.Cols * t.Rows >= 2).ToList();
        if (designs.Count < 2 || sets.Count != 1 || sets[0].Any(s => s.State.SetSheet is null))
        {
            return null;
        }

        var set = sets[0].First().Definition!;
        var loose = new List<int>();
        for (int i = 0; i < sheets.Count; i++)
        {
            if ((sheets[i].Id ?? "") == sets[0].Key)
            {
                continue;
            }

            if (sheets[i].Definition is not { } d || !StandsIn(set, d) || sheets[i].State.SetSheet is not null)
            {
                return null;
            }

            loose.Add(i);
        }

        int size = set.Tiling!.Cols * set.Tiling.Rows;
        var here = sets[0].Select(s => s.State.SetSheet!.Value).ToHashSet();
        return new StandIn(set, loose, [.. Enumerable.Range(0, size).Where(k => !here.Contains(k))]);
    }

    /// <summary>Entry 420: which sheet of the set a bull of <see cref="Composite"/>'s marking is on, from its index, counting from 0.</summary>
    public static int SheetOf(int bullIndex) => bullIndex / BullsASheet;

    /// <summary>Issue 35: which bull of its own sheet a bull of <see cref="Composite"/>'s marking is, the definition's index; a sheet's own bull is itself.</summary>
    public static int BullOnSheet(int bullIndex) => bullIndex % BullsASheet;

    private const int BullsASheet = 10_000;

    private static int Index(int sheet, int bull) => (sheet * BullsASheet) + bull;

    private static string Words(int size, IReadOnlyList<int> found, IReadOnlyList<int> missing, IReadOnlyList<int> repeated, int bulls, int shots, string noun)
    {
        static string List(IEnumerable<int> sheets)
        {
            var n = sheets.Select(s => (s + 1).ToString(CultureInfo.InvariantCulture)).ToList();
            return n.Count switch
            {
                0 => "",
                1 => n[0],
                _ => string.Join(", ", n.Take(n.Count - 1)) + " and " + n[^1],
            };
        }

        string said = found.Count == 0
            ? string.Create(CultureInfo.InvariantCulture, $"None of the {size} {noun}s of this set has been read yet.")
            : missing.Count == 0
                ? string.Create(CultureInfo.InvariantCulture, $"All {size} {noun}s of the set are here.")
                : string.Create(CultureInfo.InvariantCulture, $"{Upper(noun)}{(found.Count == 1 ? "" : "s")} {List(found)} of {size} {(found.Count == 1 ? "is" : "are")} here; {List(missing)} {(missing.Count == 1 ? "is" : "are")} still missing.");
        said += string.Create(CultureInfo.InvariantCulture, $" {shots} shot{(shots == 1 ? "" : "s")} pooled, of the {bulls} bulls the set holds, one shot to a bull.");
        if (repeated.Count > 0)
        {
            said += string.Create(CultureInfo.InvariantCulture, $" {Upper(noun)}{(repeated.Count == 1 ? "" : "s")} {List(repeated)} {(repeated.Count == 1 ? "was" : "were")} read more than once and count{(repeated.Count == 1 ? "s" : "")} once.");
        }

        return said;
    }

    private static string Upper(string word) => char.ToUpperInvariant(word[0]) + word[1..];
}

/// <summary>
/// NOTES-FROM-PLANNING.md entry 460 section 2 (question 98, Alan's option B): several pictures of the same single-page design, their codes
/// read and no set sheet number on any, for example three copies of the 2 MOA page, are asked about once, on the computer and the phone,
/// since copies of one page are as often separate loads as one group. Pooled, they are pooled as pictures with no codes are, each its own
/// sheet in order (<see cref="SetPool.CompositeOfPictures"/>). The words are Alan's, from the planning canvas.
/// </summary>
public static class CopiesQuestion
{
    public const string Pool = "Pool as one group";

    public const string Keep = "Keep a tab each";

    public static string Title(int n) => string.Create(CultureInfo.InvariantCulture, $"Pool these {n} pictures as one group?");

    /// <summary>"They are three copies of the same page, GroupLab 3x3 2 MOA, Letter. Pool them if ..."</summary>
    public static string Body(int n, string design) => string.Create(CultureInfo.InvariantCulture,
        $"They are {Counted(n)} copies of the same page, {design}. Pool them if they are one group shot across the pages. Keep a tab each if they are separate loads or separate strings.");

    /// <summary>Whether a design prints one page, so its pictures are copies of it rather than sheets of a set.</summary>
    public static bool SinglePage(TargetDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.Tiling is not { } tiling || tiling.Cols * tiling.Rows < 2;
    }

    private static string Counted(int n) => n is >= 2 and <= 12
        ? ((string[])["two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"])[n - 2]
        : n.ToString(CultureInfo.InvariantCulture);
}
