using GroupLab.Cli.Imaging;
using GroupLab.Core.Detection;
using GroupLab.Core.Imaging;
using GroupLab.Core.Registration;
using GroupLab.Core.Rendering;
using GroupLab.Core.Tests.Support;

namespace GroupLab.Core.Tests.Detection;

/// <summary>
/// Alan's targets of the weekend of 2026-12-20 (nightly 275 on Android): a 25-shot sheet stapled to a board read 25 holes, one of them a
/// staple beside the load block, and missed the hole above bull 1, whose hairline tears stretched its outline past the compactness floor. A
/// sheet drawn with the same: dark holes over a board, one of them torn and two calibers from its bull, a staple, and a crease.
/// </summary>
public class SolidCoreTests
{
    private const double Dpi = 200, Calibre = 0.249;
    private const string Target = "GL-CF25-LTR.gltd.json";

    private sealed record Drawn(GrayImage Image, IPageMapping Truth, GrayImage Render, IReadOnlyList<PointD> Holes, PointD Torn);

    /// <summary>The sheet, with the torn hole's tears drawn when asked for and its dark middle left out when <paramref name="middle"/> is false.</summary>
    private static Drawn Sheet(bool middle = true, Action<byte[], int, IPageMapping>? also = null)
    {
        var definition = BuiltIns.Load(Target);
        var render = SceneRasterizer.Rasterize(SceneBuilder.Build(definition).Pages[0], Dpi);
        double s = 254 / Dpi;
        var truth = new HomographyMapping(new Homography([s, 0, 0.5 * s, 0, s, 0.5 * s, 0, 0, 1]));
        var observed = SyntheticSheet.Compose(render, Dpi, truth, render.Width, render.Height, [], [], new Random(1220));
        var pixels = (byte[])observed.Pixels.Clone();
        var bulls = definition.Bulls.Where(b => b.Scoring).Select(b => truth.ToImage(new PointD(b.X, b.Y))).ToList();
        var holes = new List<PointD>();
        for (int k = 1; k < bulls.Count; k++)
        {
            double angle = 0.7 * k;
            var at = new PointD(bulls[k].X + (0.3 * Dpi * Math.Cos(angle)), bulls[k].Y + (0.3 * Dpi * Math.Sin(angle)));
            Disc(pixels, render.Width, at, 0.13 * Dpi, 55);
            holes.Add(truth.ToPage(at));
        }

        // Two calibers from the first bull's middle, as the weekend's was: past where the torn-hole rescue reaches.
        var torn = new PointD(bulls[0].X + (0.47 * Dpi), bulls[0].Y + (0.28 * Dpi));
        if (middle)
        {
            Disc(pixels, render.Width, torn, 0.13 * Dpi, 55);
        }

        for (int t = 0; t < 5; t++)
        {
            double angle = 0.3 + (t * 2 * Math.PI / 5);
            Line(pixels, render.Width, new PointD(torn.X + (0.1 * Dpi * Math.Cos(angle)), torn.Y + (0.1 * Dpi * Math.Sin(angle))),
                new PointD(torn.X + (0.26 * Dpi * Math.Cos(angle)), torn.Y + (0.3 * Dpi * Math.Sin(angle))), 0.03 * Dpi, 110);
        }

        also?.Invoke(pixels, render.Width, truth);
        return new Drawn(new GrayImage(observed.Width, observed.Height, pixels), truth, render, holes, truth.ToPage(torn));
    }

    private static void Disc(byte[] pixels, int width, PointD at, double radius, byte value)
    {
        for (int y = (int)(at.Y - radius); y <= at.Y + radius; y++)
        {
            for (int x = (int)(at.X - radius); x <= at.X + radius; x++)
            {
                if (((x - at.X) * (x - at.X)) + ((y - at.Y) * (y - at.Y)) <= radius * radius)
                {
                    pixels[(y * width) + x] = value;
                }
            }
        }
    }

    private static void Line(byte[] pixels, int width, PointD from, PointD to, double thick, byte value)
    {
        double length = Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Y - from.Y, 2));
        for (double t = 0; t <= length; t += 0.5)
        {
            Disc(pixels, width, new PointD(from.X + ((to.X - from.X) * t / length), from.Y + ((to.Y - from.Y) * t / length)), thick / 2, value);
        }
    }

    private static double Inches(IPageMapping truth, RenderDifferenceHole h, PointD page)
    {
        var p = truth.ToPage(new PointD(h.X, h.Y));
        return Math.Sqrt(Math.Pow(p.X - page.X, 2) + Math.Pow(p.Y - page.Y, 2)) / 254;
    }

    private static RenderDifferenceResult Detect(Drawn sheet, bool scan = false) =>
        RenderDifferenceHoleDetector.Detect(sheet.Image, BuiltIns.Load(Target), 0, sheet.Truth, Dpi, new OpenCvSharpBackend(),
            new RenderDifferenceOptions(Scan: scan, CalibreInches: Calibre, RefuseMargin: !scan), sheet.Render);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHoleWhoseTearsStretchItsOutlineIsFoundWhereItsMiddleIs(bool scan)
    {
        var sheet = Sheet();
        var result = Detect(sheet, scan);
        Assert.Single(result.Holes, h => Inches(sheet.Truth, h, sheet.Torn) <= 0.03);
        Assert.All(sheet.Holes, hole => Assert.Single(result.Holes, h => Inches(sheet.Truth, h, hole) <= 0.03));
        Assert.Equal(sheet.Holes.Count + 1, result.Holes.Count);
        Assert.DoesNotContain(result.Rejected, r => r.Reason.StartsWith("not compact", StringComparison.Ordinal)
            && Math.Abs(sheet.Truth.ToPage(new PointD(r.X, r.Y)).X - sheet.Torn.X) < 50 && Math.Abs(sheet.Truth.ToPage(new PointD(r.X, r.Y)).Y - sheet.Torn.Y) < 50);
    }

    /// <summary>The same tears with no hole in the middle of them, a scribbled star, are still nothing: raggedness alone never makes a shot.</summary>
    [Fact]
    public void TearsAroundNoHoleAreNotAHole()
    {
        var sheet = Sheet(middle: false);
        var result = Detect(sheet);
        Assert.Equal(sheet.Holes.Count, result.Holes.Count);
        Assert.DoesNotContain(result.Holes, h => Inches(sheet.Truth, h, sheet.Torn) <= 0.3);
    }

    /// <summary>
    /// On bare paper between two bulls: a staple with the line beside it, which closing joins into one long mark of a hole's area that is mostly
    /// paper, and the dark side of a crease, nowhere as wide as a hole. Each was counted as a shot until the weekend's sheets; neither is.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALongMarkOnAPhotographWithNoHolesMiddleIsNotAHole(bool staple)
    {
        var bulls = BuiltIns.Load(Target).Bulls.Where(b => b.Scoring).ToList();
        var between = new PointD((bulls[6].X + bulls[7].X) / 2.0, bulls[6].Y);
        var sheet = Sheet(also: (pixels, width, truth) =>
        {
            var at = truth.ToImage(between);
            if (staple)
            {
                Bar(pixels, width, at.X - (0.055 * Dpi), at.Y, 0.07 * Dpi, 0.40 * Dpi, 95);
                Bar(pixels, width, at.X + (0.08 * Dpi), at.Y, 0.026 * Dpi, 0.40 * Dpi, 150);
            }
            else
            {
                Bar(pixels, width, at.X, at.Y, 0.12 * Dpi, 0.24 * Dpi, 175);
            }
        });
        var result = Detect(sheet);
        Assert.True(!result.Holes.Any(h => Inches(sheet.Truth, h, between) <= 0.3), Near(sheet, result, between));
        Assert.Contains(result.Rejected, r => r.Reason.StartsWith("long", StringComparison.Ordinal));
        Assert.Equal(sheet.Holes.Count + 1, result.Holes.Count);
    }

    /// <summary>
    /// A hole over a light board, as three real photographs show it: the board shows through as light as the paper, and only the shadow along the
    /// lower rim is dark. It is a long, thin mark too, but a very dark one, and it stays a hole.
    /// </summary>
    [Fact]
    public void AHoleOverALightBoardThatIsOnlyItsShadowedRimIsKept()
    {
        var bulls = BuiltIns.Load(Target).Bulls.Where(b => b.Scoring).ToList();
        var between = new PointD((bulls[6].X + bulls[7].X) / 2.0, bulls[6].Y);
        var sheet = Sheet(also: (pixels, width, truth) =>
        {
            var at = truth.ToImage(between);
            Disc(pixels, width, at, 0.125 * Dpi, 40);
            Disc(pixels, width, new PointD(at.X, at.Y - (0.095 * Dpi)), 0.125 * Dpi, 250);
        });
        var result = Detect(sheet);
        Assert.True(result.Holes.Any(h => Inches(sheet.Truth, h, between) <= 0.2), Near(sheet, result, between));
        var hole = Assert.Single(result.Holes, h => Inches(sheet.Truth, h, between) <= 0.2);
        Assert.True(hole.SplitVetoed, "drawn as the long mark the rule is about");
        Assert.Equal(sheet.Holes.Count + 2, result.Holes.Count);
    }

    /// <summary>
    /// A hole run into something else dark beside it, as three real sheets show it (a printed edge, a marker): the mark is far more than one hole, so
    /// its middle is no hole's, but a disc one hole across in it is all marked and nearly black with paper round most of it. A wide patch of the board has
    /// no paper round any such disc, a gray one is not black, and a pen's stroke holds no such disc.
    /// </summary>
    [Theory]
    [InlineData("joined", true)]
    [InlineData("board", false)]
    [InlineData("gray", false)]
    [InlineData("stroke", false)]
    public void AHoleRunIntoSomethingElseIsFoundByTheDarkDiscInIt(string drawn, bool found)
    {
        const int Side = 200, Block = 40;
        const double Single = 0.2;
        var seen = Enumerable.Repeat((byte)240, Side * Side).ToArray();
        var at = new PointD(100, 100);
        byte value = drawn == "gray" ? (byte)150 : (byte)50;
        if (drawn != "stroke")
        {
            Disc(seen, Side, at, drawn == "board" ? 60 : 22, value);
        }

        // What it runs into: a dark bar off to one side, narrower than the hole.
        Bar(seen, Side, 145, 100, 60, drawn == "stroke" ? 8 : 18, value);
        var binary = seen.Select(v => (byte)(v < 200 ? 255 : 0)).ToArray();
        var paper = Enumerable.Repeat(240.0, (Side / Block) * (Side / Block)).ToArray();
        var blank = new GrayImage(Side, Side, Enumerable.Repeat((byte)255, Side * Side).ToArray());
        PointD[] box = [new(30, 30), new(185, 30), new(185, 170), new(30, 170)];
        var disc = RenderDifferenceHoleDetector.DarkDisc(new(new GrayImage(Side, Side, seen), blank, binary, binary, paper, Block),
            new ImageBlob(binary.Count(v => v != 0), 30, 30, 155, 140, box), 200, Single);
        Assert.Equal(found, disc is not null);
        if (disc is not null)
        {
            Assert.InRange(disc.Hull.Average(p => p.X), 98, 104);
            Assert.InRange(disc.Hull.Average(p => p.Y), 98, 102);
        }
    }

    /// <summary>
    /// A patch of the board beside the sheet's edge is as dark and solid as a hole's middle and is not one: the board goes on past it. Paper
    /// round it, or the sheet's own black printing, is not the board. (On a real photograph the board beside a sheet read 0.40, real holes 0.15 at most.)
    /// </summary>
    [Fact]
    public void TheBoardBesideASheetIsToldFromAHoleByWhatIsRoundIt()
    {
        const int Side = 200, Block = 40;
        double Round(bool boardOnTheRight, bool printed)
        {
            var seen = new byte[Side * Side];
            var expected = new byte[Side * Side];
            for (int k = 0; k < seen.Length; k++)
            {
                bool right = boardOnTheRight && k % Side > 105;
                seen[k] = (byte)(right ? 60 : 240);
                expected[k] = (byte)(right && printed ? 0 : 255);
            }

            Disc(seen, Side, new PointD(100, 100), 20, 60);
            var paper = Enumerable.Repeat(240.0, (Side / Block) * (Side / Block)).ToArray();
            var none = new byte[Side * Side];
            return RenderDifferenceHoleDetector.DarkRound(new(new GrayImage(Side, Side, seen), new GrayImage(Side, Side, expected), none, none, paper, Block),
                100, 100, RenderDifferenceHoleDetector.RoundTheCore * 45);
        }

        Assert.Equal(0, Round(boardOnTheRight: false, printed: false));
        Assert.True(Round(boardOnTheRight: true, printed: false) > RenderDifferenceHoleDetector.RoundDarkShare);
        Assert.Equal(0, Round(boardOnTheRight: true, printed: true));
    }

    /// <summary>What the detector said of anything within a third of an inch or so of a place, for a failure's message.</summary>
    private static string Near(Drawn sheet, RenderDifferenceResult result, PointD page) =>
        string.Join("; ", result.Rejected.Where(r => Math.Abs(sheet.Truth.ToPage(new PointD(r.X, r.Y)).X - page.X) < 80 && Math.Abs(sheet.Truth.ToPage(new PointD(r.X, r.Y)).Y - page.Y) < 80).Select(r => r.Reason))
        + " | " + string.Join("; ", result.Holes.Where(h => Inches(sheet.Truth, h, page) <= 0.3));

    private static void Bar(byte[] pixels, int width, double cx, double cy, double wide, double tall, byte value)
    {
        for (int y = (int)(cy - (tall / 2)); y <= cy + (tall / 2); y++)
        {
            for (int x = (int)(cx - (wide / 2)); x <= cx + (wide / 2); x++)
            {
                pixels[(y * width) + x] = value;
            }
        }
    }
}
