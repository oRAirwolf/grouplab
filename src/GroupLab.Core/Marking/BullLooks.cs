using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Imaging;
using GroupLab.Core.Rendering;

namespace GroupLab.Core.Marking;

/// <summary>How a bull and its holes are drawn: as GroupLab found it, as a sighter, or as one a person marked by hand.</summary>
public enum BullLook
{
    Found,
    Sighter,
    ByHand,
}

/// <summary>
/// What a sheet prints round each bull, by the bull's index, in inches from the bull's center: its outer ring's radius, and the box its number
/// is printed in. Empty for a target GroupLab did not print.
/// </summary>
public sealed record BullPrint(IReadOnlyDictionary<int, double> Rings, IReadOnlyDictionary<int, TagBox> Numbers)
{
    public static BullPrint None { get; } = new(new Dictionary<int, double>(), new Dictionary<int, TagBox>());

    public static BullPrint Of(TargetDefinition? definition)
    {
        if (definition is null)
        {
            return None;
        }

        var numbers = new Dictionary<int, TagBox>();
        var outer = definition.RingSets.ToDictionary(r => r.Key, r => r.Discs.Count > 0 ? r.Discs.Max(d => d.Diameter) : 0);
        const double perInch = 508;
        for (int i = 0; i < definition.Bulls.Count && LabelLayout.Printed(definition); i++)
        {
            var bull = definition.Bulls[i];
            if (LabelLayout.Run(bull, outer.GetValueOrDefault(bull.RingSet), default) is { } run)
            {
                var box = LabelLayout.Box(run);
                numbers[i] = new TagBox((box.X0 - (2.0 * bull.X)) / perInch, (box.Y0 - (2.0 * bull.Y)) / perInch, (box.X1 - box.X0) / perInch, (box.Y1 - box.Y0) / perInch);
            }
        }

        return new BullPrint(MarkTags.OuterRingInches(definition), numbers);
    }
}

/// <summary>A bull drawn as a sighter or as marked by hand: where it is on screen, its outer ring's radius there, and where its tag goes.</summary>
public sealed record PlacedLook(int Index, BullLook Look, string Word, PointD At, double Ring, TagBox Tag);

/// <summary>
/// NOTES-FROM-PLANNING.md entry 535 section 2, Alan's pick Marks A: a sighter bull has its outer ring dashed in gray, is faded, has gray rings on
/// its holes and a small tag "Sighter" under it; a bull marked by hand has blue rings on its holes and a tag "By hand". The computer's
/// picture, the phone's two, the shared picture and the one-page report all ask here what is drawn how and where the tag goes, in their own
/// screen units. The tag moves, never the hole: it keeps off every hole, every tag and every bull's number, drawn or printed.
/// </summary>
public static class BullLooks
{
    /// <summary>The gray and the blue, red first, one place for the application's inks and the report's picture.</summary>
    public const int SighterRgb = 0x5f5f5f;

    public const int ByHandRgb = 0x1a5fb8;

    public const string SighterWord = "Sighter";

    public const string ByHandWord = "By hand";

    /// <summary>A sighter first: a bull that counts in nothing says so, whoever marked its holes.</summary>
    public static BullLook Of(BullAim bull)
    {
        ArgumentNullException.ThrowIfNull(bull);
        return !bull.Scoring ? BullLook.Sighter : bull.ByHand ? BullLook.ByHand : BullLook.Found;
    }

    /// <summary>How a hole is drawn: its bull's look, or a sighter's where the shot alone was called one.</summary>
    public static BullLook Of(MarkingState state, MarkedShot shot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(shot);
        return shot.Sighter ? BullLook.Sighter
            : shot.Bull is { } index && state.Bulls.FirstOrDefault(b => b.Index == index) is { } bull ? Of(bull)
            : BullLook.Found;
    }

    /// <summary>What the two looks mean, for under a picture; empty where neither is on it.</summary>
    public static string Key(MarkingState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var looks = state.Bulls.Select(Of).Concat(state.Shots.Where(s => s.IsShot && s.Sighter).Select(_ => BullLook.Sighter)).ToHashSet();
        return string.Join(" ", new[]
        {
            looks.Contains(BullLook.Sighter) ? "Gray: sighters, counted in no load and no figure." : "",
            looks.Contains(BullLook.ByHand) ? "Blue: the holes of a bull marked by hand." : "",
        }.Where(w => w.Length > 0));
    }

    /// <summary>
    /// Every sighter and every bull marked by hand on this picture, with its tag placed under it: straight below its ring first, then further
    /// down, above, and to either side.
    /// </summary>
    /// <param name="state">The marking.</param>
    /// <param name="print">What the sheet prints round each bull.</param>
    /// <param name="toScreen">Stored image pixels to the picture's own units.</param>
    /// <param name="tagSize">The size of a tag holding a word.</param>
    /// <param name="holes">Every hole, with the radius a tag keeps clear of.</param>
    /// <param name="taken">Tags and numbers already placed on the picture.</param>
    /// <param name="leastRing">The ring assumed where the sheet's is not known.</param>
    public static IReadOnlyList<PlacedLook> Place(MarkingState state, BullPrint print, Func<PointD, PointD> toScreen, Func<string, (double Width, double Height)> tagSize,
        IReadOnlyList<TagHole> holes, IEnumerable<TagBox>? taken = null, double leastRing = MarkTags.LeastRing)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(print);
        ArgumentNullException.ThrowIfNull(toScreen);
        ArgumentNullException.ThrowIfNull(tagSize);
        ArgumentNullException.ThrowIfNull(holes);
        if (state.Bulls.All(b => Of(b) == BullLook.Found))
        {
            return [];
        }

        var boxes = (taken ?? []).ToList();
        var rings = new List<(BullAim Bull, PointD At, double Ring)>();
        foreach (var bull in state.Bulls)
        {
            var at = toScreen(bull.Image);
            var beside = toScreen(new PointD(bull.Image.X + 1, bull.Image.Y));
            double perPixel = Distance(at, beside);
            double ring = state.Scale is { } scale && print.Rings.TryGetValue(bull.Index, out double inches)
                ? inches * HoleSize.PixelsPerInch(scale, bull.Image) * perPixel : leastRing;
            rings.Add((bull, at, ring));
            if (state.Scale is { } known && print.Numbers.TryGetValue(bull.Index, out var number) && Printed(known, bull.Image, number, toScreen) is { } box)
            {
                boxes.Add(box);
            }
        }

        var placed = new List<PlacedLook>();
        foreach (var (bull, at, ring) in rings.Where(r => Of(r.Bull) != BullLook.Found))
        {
            string word = Of(bull) == BullLook.Sighter ? SighterWord : ByHandWord;
            var (w, h) = tagSize(word);
            // What must never be covered weighs far more than another bull's rings, which are only better left clear.
            int Cost(TagBox box) => (100 * boxes.Count(b => b.Overlaps(box, 1))) + (100 * holes.Count(o => box.Overlaps(o.At, o.Radius + 1)))
                + rings.Count(r => r.Bull.Index != bull.Index && box.Overlaps(r.At, r.Ring));
            var candidates = Enumerable.Range(0, 16).SelectMany(step =>
            {
                double r = ring + MarkTags.Gap + (step * h / 2);
                return new TagBox[]
                {
                    new(at.X - (w / 2), at.Y + r, w, h),
                    new(at.X - (w / 2), at.Y - r - h, w, h),
                    new(at.X + r, at.Y - (h / 2), w, h),
                    new(at.X - r - w, at.Y - (h / 2), w, h),
                };
            }).ToList();
            var tag = candidates.Select((box, i) => (box, i, Cost: Cost(box))).OrderBy(c => c.Cost).ThenBy(c => c.i).First().box;
            boxes.Add(tag);
            placed.Add(new PlacedLook(bull.Index, Of(bull), word, at, ring, tag));
        }

        return placed;
    }

    /// <summary>A number's printed box on screen: its corners taken back through the scale's slope at the bull, then out to the picture.</summary>
    private static TagBox? Printed(ScaleReference scale, PointD bull, TagBox inches, Func<PointD, PointD> toScreen)
    {
        var o = scale.ToTarget(bull);
        var x = scale.ToTarget(new PointD(bull.X + 1, bull.Y));
        var y = scale.ToTarget(new PointD(bull.X, bull.Y + 1));
        double a = x.X - o.X, b = y.X - o.X, c = x.Y - o.Y, d = y.Y - o.Y, det = (a * d) - (b * c);
        if (Math.Abs(det) < 1e-18)
        {
            return null;
        }

        var corners = new[] { (inches.X, inches.Y), (inches.Right, inches.Y), (inches.X, inches.Bottom), (inches.Right, inches.Bottom) }
            .Select(p => toScreen(new PointD(bull.X + (((d * p.Item1) - (b * p.Item2)) / det), bull.Y + (((a * p.Item2) - (c * p.Item1)) / det)))).ToList();
        double left = corners.Min(p => p.X), top = corners.Min(p => p.Y);
        return new TagBox(left, top, corners.Max(p => p.X) - left, corners.Max(p => p.Y) - top);
    }

    private static double Distance(PointD a, PointD b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
}
