using System.Globalization;
using GroupLab.Core.Imaging;

namespace GroupLab.Core.Capture;

/// <summary>
/// A photograph's quality, NOTES-FROM-PLANNING.md entry 157 section 5: one number from 0 to 100 kept with the image, the words a person is
/// shown, and every part it was made from, so that a support conversation can tell a poor photograph from a poor detection. A part that
/// could not be measured is null and plays no part in the score.
/// </summary>
public sealed record CaptureQuality(
    int Score,
    string Words,
    double? BlurInches,
    double? FocusPart,
    double? ClippedShare,
    double? PaperLevel,
    double? ExposurePart,
    double OffAxisDegrees,
    double AnglePart,
    double LeastPixelsPerInch,
    double ResolutionPart,
    int? MarkingsRead,
    int? MarkingsExpected,
    double? MarkingsPart,
    double? WorstBlurInches = null)
{
    /// <summary>The part that set the score, in words, for a person who wants to know why.</summary>
    public string Weakest => new (string Name, double? Part)[]
    {
        ("focus", FocusPart),
        ("exposure", ExposurePart),
        ("angle", AnglePart),
        ("resolution", ResolutionPart),
        ("markings read", MarkingsPart),
    }.Where(p => p.Part is not null).MinBy(p => p.Part)!.Name;

    /// <summary>One line for a record or a report.</summary>
    public string Describe() => string.Create(CultureInfo.InvariantCulture,
        $"{Words}, {Score} of 100, set by its {Weakest}: {(BlurInches is { } b ? $"blur {b:0.0000} in, " : "")}{(ClippedShare is { } c ? $"{100 * c:0.#} percent of the paper blown out at level {PaperLevel:0}, " : "")}{OffAxisDegrees:0.#} degrees off square, {LeastPixelsPerInch:0} pixels an inch at the least{(MarkingsRead is { } r ? $", {r} of {MarkingsExpected} markings read" : "")}.");
}

/// <summary>
/// The quality score, so that it can be recomputed by hand from docs/MOBILE-CAPTURE.md section 5, where every figure below is given.
/// <para>
/// Each part is between 0 and 1, linear between the level at which it is perfect and the level at which it is worthless, and the score is
/// 100 times the least of them, rounded: a photograph is as good as its weakest part, and one blurred photograph with perfect light is still
/// blurred. 70 and above reads good, 40 and above usable, below that poor.
/// </para>
/// </summary>
public static class CaptureQualities
{
    public const double SharpBlurInches = 0.004;
    public const double UselessBlurInches = 0.015;
    public const double FineClipped = 0.02;
    public const double UselessClipped = 0.2;
    public const double FinePaperLevel = 140;
    public const double UselessPaperLevel = 70;
    /// <summary>
    /// Entry 260, checked on the Phase 0 photographs: 21 to 28 degrees off square registered to 0.003 in with no false marks, because the
    /// angle is corrected, so the angle costs nothing until 25 degrees; it was 10, which scored those pictures 41 to 60.
    /// </summary>
    public const double FineDegrees = 25;
    public const double FinePixelsPerInch = 150;

    /// <summary>The resolution part at <paramref name="pixelsPerInch"/>, from 0 at <see cref="UselessPixelsPerInch"/> to 1 at <see cref="FinePixelsPerInch"/>.</summary>
    public static double ResolutionPart(double pixelsPerInch) => Math.Clamp((pixelsPerInch - UselessPixelsPerInch) / (FinePixelsPerInch - UselessPixelsPerInch), 0, 1);

    public const double UselessPixelsPerInch = 50;
    public const double FineMarkings = 0.9;
    public const double UselessMarkings = 0.5;
    public const int Good = 70;
    public const int Usable = 40;

    /// <summary>The resolution the sheet is rectified to for measuring focus and exposure, at most, in pixels an inch.</summary>
    private const double RectifiedCap = 200;

    /// <summary>
    /// Measures a photograph of a sheet. <paramref name="pageToImage"/> takes page inches, (0, 0) at the sheet's top left, to image pixels, and
    /// the sheet is <paramref name="widthInches"/> by <paramref name="heightInches"/>. Markings are the markers or codes read against those the
    /// sheet has, null for a sheet with none.
    /// </summary>
    public static CaptureQuality Measure(GrayImage image, Homography pageToImage, double widthInches, double heightInches, double offAxisDegrees, int? markingsRead = null, int? markingsExpected = null, Action<string>? took = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(pageToImage);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double least = LeastPixelsPerInch(pageToImage, widthInches, heightInches);
        double ppi = Math.Clamp(least, 20, RectifiedCap);

        // The sheet rectified at no more than its own least resolution, a margin of 3 percent left off every edge.
        double inset = 0.03 * Math.Min(widthInches, heightInches);
        int w = (int)((widthInches - (2 * inset)) * ppi), h = (int)((heightInches - (2 * inset)) * ppi);
        double? blur = null, clipped = null, level = null, worst = null;
        if (w >= 40 && h >= 40)
        {
            var toRectified = Homography.Compose(pageToImage.Inverse(), new Homography([ppi, 0, -inset * ppi, 0, ppi, -inset * ppi, 0, 0, 1]));
            var sheet = PortableImaging.WarpPerspective(image, toRectified, w, h);
            Took("flatten");
            blur = Blur(sheet) is var sigma && !double.IsNaN(sigma) ? sigma / ppi : null;
            Took("focus");
            worst = DirectionalBlur(sheet) is var along && !double.IsNaN(along) ? along / ppi : null;
            Took("shake");
            (clipped, level) = Exposure(sheet);
            Took("exposure");
        }

        void Took(string step)
        {
            took?.Invoke(string.Create(CultureInfo.InvariantCulture, $"{step}={clock.ElapsedMilliseconds}"));
            clock.Restart();
        }

        static double Part(double value, double fine, double useless) =>
            fine > useless ? Math.Clamp((value - useless) / (fine - useless), 0, 1) : Math.Clamp((useless - value) / (useless - fine), 0, 1);

        double? focus = blur is { } b ? Part(b, SharpBlurInches, UselessBlurInches) : null;
        double? exposure = clipped is { } c && level is { } l ? Math.Min(Part(c, FineClipped, UselessClipped), Part(l, FinePaperLevel, UselessPaperLevel)) : null;
        double angle = Part(offAxisDegrees, FineDegrees, OffAxisLimit.Degrees);
        double resolution = Part(least, FinePixelsPerInch, UselessPixelsPerInch);
        double? markings = markingsRead is { } r && markingsExpected is { } e && e > 0 ? Part((double)r / e, FineMarkings, UselessMarkings) : null;
        double weakest = new[] { focus, exposure, angle, resolution, markings }.Where(p => p is not null).Min()!.Value;
        int score = (int)Math.Round(100 * weakest, MidpointRounding.AwayFromZero);
        return new CaptureQuality(score, Words(score), blur, focus, clipped, level, exposure, offAxisDegrees, angle, least, resolution, markingsRead, markingsExpected, markings, worst);
    }

    /// <summary>A score as a person is shown it: good, usable or poor, never the number.</summary>
    public static string Words(int score) => score >= Good ? "good" : score >= Usable ? "usable" : "poor";

    /// <summary>
    /// The fewest image pixels an inch of the sheet gets anywhere on it: the smaller singular value of the homography's Jacobian, at the four
    /// corners and the center, since a perspective's resolution is least at a corner.
    /// </summary>
    public static double LeastPixelsPerInch(Homography pageToImage, double widthInches, double heightInches)
    {
        ArgumentNullException.ThrowIfNull(pageToImage);
        double least = double.MaxValue;
        foreach (var p in new PointD[] { new(0, 0), new(widthInches, 0), new(widthInches, heightInches), new(0, heightInches), new(widthInches / 2, heightInches / 2) })
        {
            var (xx, xy, yx, yy) = pageToImage.Jacobian(p);
            double a = (xx * xx) + (yx * yx), b = (xx * xy) + (yx * yy), c = (xy * xy) + (yy * yy);
            double smaller = Math.Sqrt(Math.Max(0, ((a + c) / 2) - Math.Sqrt((((a - c) / 2) * ((a - c) / 2)) + (b * b))));
            least = Math.Min(least, smaller);
        }

        return least;
    }

    /// <summary>
    /// The blur of a sharp edge, in pixels, as the standard deviation of the Gaussian that would spread a step that far. At an edge of
    /// contrast A blurred by sigma the steepest slope is A / (sigma sqrt(2 pi)), so sigma is read from each of the strongest edges' slope
    /// against the contrast around it, and the median of those is the image's blur. A perfectly sharp step reads 2 / sqrt(2 pi), about 0.8
    /// pixel, because a central difference spreads it over two, so that floor is taken out in quadrature: a sharp photograph reads near
    /// nothing at any resolution, and the figure is the blur the camera added.
    /// </summary>
    public static double Blur(GrayImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        int w = image.Width, h = image.Height;
        var px = image.Pixels;

        // The slope is half the root of a whole number, the two differences' squares added, so the steepest are found by counting how many
        // pixels have each number instead of sorting every edge in the picture: the same edges, and nothing kept for the rest (entry 532).
        // 24 squared is a slope of 12.
        const int Least = 24 * 24;
        var counts = new int[(2 * 255 * 255) + 1];
        int edges = 0;
        for (int y = 5; y < h - 5; y++)
        {
            for (int i = (y * w) + 5, end = (y * w) + w - 5; i < end; i++)
            {
                int dx = px[i + 1] - px[i - 1], dy = px[i + w] - px[i - w];
                int n = (dx * dx) + (dy * dy);
                if (n >= Least)
                {
                    counts[n]++;
                    edges++;
                }
            }
        }

        if (edges < 50)
        {
            return double.NaN;
        }

        int take = Math.Max(50, edges / 50);
        var (cut, atCut) = Cut(counts, take);
        var sigmas = new double[take];
        int found = 0;
        for (int y = 5; y < h - 5 && found < take; y++)
        {
            for (int i = (y * w) + 5, end = (y * w) + w - 5; i < end; i++)
            {
                int dx = px[i + 1] - px[i - 1], dy = px[i + w] - px[i - w];
                int n = (dx * dx) + (dy * dy);
                if (n < cut || (n == cut && atCut-- <= 0))
                {
                    continue;
                }

                int low = 255, high = 0;
                for (int row = i - (4 * w); row <= i + (4 * w); row += w)
                {
                    for (int k = row - 4; k <= row + 4; k++)
                    {
                        int v = px[k];
                        low = Math.Min(low, v);
                        high = Math.Max(high, v);
                    }
                }

                sigmas[found++] = (high - low) / (Math.Sqrt(n / 4.0) * Math.Sqrt(2 * Math.PI));
            }
        }

        return Middle(sigmas);
    }

    /// <summary>
    /// The steepness the steepest <paramref name="take"/> edges reach down to, and how many of the edges exactly that steep are among them:
    /// the first of those in reading order, as a stable sort would take them.
    /// </summary>
    private static (int Cut, int AtCut) Cut(int[] counts, int take)
    {
        int cut = counts.Length - 1, above = 0;
        while (above + counts[cut] < take)
        {
            above += counts[cut--];
        }

        return (cut, take - above);
    }

    /// <summary>The middle edge's blur, with the part a perfectly sharp step reads taken out.</summary>
    private static double Middle(double[] sigmas)
    {
        Array.Sort(sigmas);
        double median = sigmas[sigmas.Length / 2], floor = 2 / Math.Sqrt(2 * Math.PI);
        return Math.Sqrt(Math.Max(0, (median * median) - (floor * floor)));
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 291 section 3.5: the blur as <see cref="Blur"/> measures it, taken apart by the edges' direction, and the
    /// worse of the two. A hand's shake smears a picture one way: edges along the shake stay sharp and are the steepest in the picture, so
    /// the median of the steepest, which <see cref="Blur"/> takes, barely sees it. Here the edges that face across and those that face down
    /// are measured apart, each the same way, and the blurrier is the answer; NaN where either has too few edges.
    /// </summary>
    public static double DirectionalBlur(GrayImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        int w = image.Width, h = image.Height;
        var px = image.Pixels;

        // Counted as Blur counts, each direction by its own whole difference, twice the slope; 24 is a slope of 12.
        int[] across = new int[256], down = new int[256];
        for (int y = 5; y < h - 5; y++)
        {
            CountEdges(px, (y * w) + 5, (y * w) + w - 5, w, across, down);
        }

        // Math.Max gives NaN where either is, so one direction with too few edges answers for both.
        int acrossEdges = across.Sum(), downEdges = down.Sum();
        if (acrossEdges < 50 || downEdges < 50)
        {
            return double.NaN;
        }

        double[] acrossSigmas = new double[Math.Max(50, acrossEdges / 50)], downSigmas = new double[Math.Max(50, downEdges / 50)];
        var (cutAcross, atAcross) = Cut(across, acrossSigmas.Length);
        var (cutDown, atDown) = Cut(down, downSigmas.Length);
        int foundAcross = 0, foundDown = 0;
        for (int y = 5; y < h - 5; y++)
        {
            for (int i = (y * w) + 5, end = (y * w) + w - 5; i < end; i++)
            {
                int ax = Size(px[i + 1] - px[i - 1]), ay = Size(px[i + w] - px[i - w]);
                if (ax >= cutAcross && ax >= 2 * ay && (ax > cutAcross || atAcross-- > 0))
                {
                    acrossSigmas[foundAcross++] = Along(px, i, 1, ax);
                }
                else if (ay >= cutDown && ay >= 2 * ax && (ay > cutDown || atDown-- > 0))
                {
                    downSigmas[foundDown++] = Along(px, i, w, ay);
                }
            }
        }

        return Math.Max(Middle(acrossSigmas), Middle(downSigmas));
    }

    /// <summary>
    /// A difference without its sign, and without asking which sign it has: on paper that is noise at every pixel, and Math.Abs on whole
    /// numbers asks, which took four times as long.
    /// </summary>
    private static int Size(int difference) => (difference ^ (difference >> 31)) - (difference >> 31);

    /// <summary>One row's edges, counted by how steep they are: those facing across and those facing down, each at least twice the other way.</summary>
    private static void CountEdges(byte[] px, int from, int end, int w, int[] across, int[] down)
    {
        for (int i = from; i < end; i++)
        {
            int ax = Size(px[i + 1] - px[i - 1]), ay = Size(px[i + w] - px[i - w]);
            if (ax >= 24 && ax >= 2 * ay)
            {
                across[ax]++;
            }
            else if (ay >= 24 && ay >= 2 * ax)
            {
                down[ay]++;
            }
        }
    }

    /// <summary>One edge's blur from the contrast along the line across it, four pixels each way, and its whole difference.</summary>
    private static double Along(byte[] px, int at, int step, int difference)
    {
        int low = 255, high = 0;
        for (int k = at - (4 * step); k <= at + (4 * step); k += step)
        {
            int v = px[k];
            low = Math.Min(low, v);
            high = Math.Max(high, v);
        }

        return (high - low) / (difference / 2.0 * Math.Sqrt(2 * Math.PI));
    }

    /// <summary>The share of the paper's pixels at 250 or above, and the paper's median level: the paper being the light side of Otsu's threshold.</summary>
    public static (double Clipped, double Level) Exposure(GrayImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        byte threshold = SheetOutline.Otsu(image.Pixels);
        var counts = new int[256];
        foreach (byte p in image.Pixels)
        {
            counts[p]++;
        }

        int paper = 0, blown = 0;
        for (int v = threshold + 1; v < 256; v++)
        {
            paper += counts[v];
            blown += v >= 250 ? counts[v] : 0;
        }

        if (paper == 0)
        {
            return (0, 0);
        }

        // The middle pixel of the paper from dark to light.
        int level = threshold + 1;
        for (int below = counts[level]; below <= paper / 2; below += counts[level])
        {
            level++;
        }

        return ((double)blown / paper, level);
    }
}

/// <summary>
/// How far off square a photograph may be before GroupLab refuses it, NOTES-FROM-PLANNING.md entry 157 section 3 item 4, set from what was
/// measured: docs/MOBILE-CAPTURE.md section 4 gives it. Every one of the 2026-09-20 range photographs registered up to 35 degrees, the
/// steepest, and the twelve measured against their scans up to 32 degrees kept the same hole error as the squarest. A rendered sheet
/// photographed through a known camera kept every bull within 0.001 in to 60 degrees and lost its markers past 65.
/// <para>
/// NOTES-FROM-PLANNING.md entry 238 moved it from 40 to 37 on the first real evidence past 35: nineteen phone photographs of one scanned
/// sheet from straight down to 66 degrees. Every one up to 36.2 degrees found all 25 shots, each within 0.013 to 0.019 in of the scan at
/// the median, with one extra mark in ten photographs; from 38.5 degrees on, marks that are not holes appeared (5, 2, 6, 17) and shots
/// began to be missed, and from 36 degrees the sheet's codes were missed on six of the ten. The limit sits between the last photograph that agreed with
/// the scan and the first that did not.
/// </para>
/// <para>
/// NOTES-FROM-PLANNING.md entry 321 section 3 measured it again for a sheet on a backer photographed upright, where Guided's square on test
/// is this limit in either position: the scoreboard's sheet turned about its upright axis through the 26 mm lens the pipeline assumes, on
/// two seeds, found all 50 holes with no false mark at every angle from 5 to 45 degrees in steps of 5. A rendered sheet has no lens to
/// fit and cannot find the edge, as the rendered sheet above could not; the real pictures can, and the ones since, at 9 and 15 degrees, read
/// every hole (docs/DETECTION-LEARNING-STUDY.md section 9). Nothing measured moves it, and it stands at 37.
/// </para>
/// </summary>
public static class OffAxisLimit
{
    /// <summary>The limit in degrees.</summary>
    public const double Degrees = 37;

    /// <summary>
    /// The refusal, naming the angle and the limit, or null inside it. Entry 328 section 2: an angle that prints as the limit, 37.3 degrees,
    /// is "a little over 37", never "37 degrees, and GroupLab corrects up to 37".
    /// </summary>
    public static string? Refusal(double degrees)
    {
        if (degrees <= Degrees)
        {
            return null;
        }

        string angle = string.Create(CultureInfo.InvariantCulture, $"{degrees:0}"), limit = string.Create(CultureInfo.InvariantCulture, $"{Degrees:0}");
        return $"This photograph was taken {(angle == limit ? "a little over " + limit : angle)} degrees off square to the sheet, and GroupLab corrects up to {limit} degrees. Hold the camera more squarely over the sheet and take it again.";
    }
}
