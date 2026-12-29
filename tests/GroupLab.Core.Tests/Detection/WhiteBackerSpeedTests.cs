using GroupLab.Core.Detection;
using Xunit;

namespace GroupLab.Core.Tests.Detection;

/// <summary>
/// Entry 534 item 1: the search for a hole's torn fibers was made faster by reading fewer pixels. What it reads is compared here with the plain
/// way of working each thing out, pixel by pixel.
/// </summary>
public class WhiteBackerSpeedTests
{
    private static byte[] Mask(int width, int height, double share, int seed)
    {
        var random = new Random(seed);
        return [.. Enumerable.Range(0, width * height).Select(_ => random.NextDouble() < share ? (byte)1 : (byte)0)];
    }

    [Theory]
    [InlineData(37, 29, 3)]
    [InlineData(256, 40, 1)]
    [InlineData(600, 50, 12)]
    [InlineData(20, 700, 9)]
    public void AGrownMaskIsEveryPixelWithinReachEachWay(int width, int height, int radius)
    {
        var mask = Mask(width, height, 0.002, width + height);
        mask[^1] = 1;
        var grown = RenderDifferenceHoleDetector.Grown(mask, width, height, radius);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool near = false;
                for (int v = Math.Max(0, y - radius); v <= Math.Min(height - 1, y + radius) && !near; v++)
                {
                    near = mask.AsSpan((v * width) + Math.Max(0, x - radius), Math.Min(width - 1, x + radius) - Math.Max(0, x - radius) + 1).Contains((byte)1);
                }

                Assert.Equal(near ? 1 : 0, grown[(y * width) + x]);
            }
        }
    }

    [Theory]
    [InlineData(40, 30, 2)]
    [InlineData(41, 31, 2)]
    [InlineData(43, 35, 4)]
    [InlineData(50, 47, 8)]
    public void APooledCellIsSetWhereAQuarterOfItsPixelsAre(int width, int height, int f)
    {
        var over = Mask(width, height, 0.25, f);
        int w = (width + f - 1) / f, h = (height + f - 1) / f;
        var on = RenderDifferenceHoleDetector.Pooled(over, width, height, f, w, h);
        for (int j = 0; j < w * h; j++)
        {
            int count = Enumerable.Range(0, over.Length).Count(i => over[i] != 0 && ((i / width / f * w) + (i % width / f)) == j);
            Assert.Equal(count >= f * f / 4 ? 1 : 0, on[j]);
        }
    }

    [Theory]
    [InlineData(150)]
    [InlineData(300)]
    [InlineData(600)]
    public void SpecksInColorAreNoHoleAndGrayOnesAre(double dpi)
    {
        // A scatter of specks all round a disc, once gray and once as bright in one channel as a red pen.
        int size = (int)(1.4 * dpi), f = (int)(dpi / 150);
        double radius = 0.16 * dpi, middle = size / 2.0;
        var over = new byte[size * size];
        for (int k = 0; k < 160; k++)
        {
            double at = k * 2.399963, out_ = radius * 0.9 * Math.Sqrt((k + 0.5) / 160);
            int x = (int)(middle + (out_ * Math.Cos(at))) / f * f, y = (int)(middle + (out_ * Math.Sin(at))) / f * f;
            for (int dy = 0; dy < f; dy++)
            {
                over.AsSpan(((y + dy) * size) + x, f).Fill(1);
            }
        }

        List<RenderDifferenceHoleDetector.SpeckCluster> Read(int color) =>
            RenderDifferenceHoleDetector.SpeckClusters(over, _ => color, size, size, dpi, radius, (_, _) => false);
        Assert.Contains(Read((int)RenderDifferenceHoleDetector.SpeckColourAtMost), RenderDifferenceHoleDetector.IsFibresHole);
        Assert.Empty(Read((int)RenderDifferenceHoleDetector.SpeckColourAtMost + 1));
    }

    /// <summary>Entry 537 section 2: the starting points come from counts kept up row by row, and must be those of adding up every square whole, in the same order.</summary>
    [Theory]
    [InlineData(90, 170, 7, 0.06)]
    [InlineData(131, 77, 11, 0.05)]
    [InlineData(64, 300, 3, 0.04)]
    [InlineData(23, 23, 11, 0.2)]
    [InlineData(20, 60, 11, 0.2)]
    public void TheStartingPointsAreThoseOfEverySquareAddedUp(int w, int h, int half, double share)
    {
        var mask = Mask(w, h, share, w * h);
        // An empty stretch, longer than a square, so the counts are begun afresh below it.
        mask.AsSpan(h / 3 * w, Math.Min(h / 4, 40) * w).Clear();
        double square = ((2 * half) + 1) * ((2 * half) + 1);
        var plain = new List<(double Fill, int X, int Y)>();
        for (int y = half; y < h - half - 1; y += 2)
        {
            for (int x = half; x < w - half - 1; x += 2)
            {
                int count = 0;
                for (int v = y - half; v <= y + half; v++)
                {
                    for (int u = x - half; u <= x + half; u++)
                    {
                        count += mask[(v * w) + u];
                    }
                }

                if (count / square >= RenderDifferenceHoleDetector.FibresFillAtLeast)
                {
                    plain.Add((count / square, x, y));
                }
            }
        }

        Assert.Equal(plain.OrderByDescending(s => s.Fill).Select(s => (s.X, s.Y)), RenderDifferenceHoleDetector.Seeds(new(mask, w, h), w, h, half));
    }

    [Fact]
    public void ADiscsCentroidIsThatOfEveryCellAskedOneByOne()
    {
        const int W = 83, H = 61;
        var random = new Random(537);
        foreach (double share in new[] { 0, 0.01, 0.1, 0.9 })
        {
            var mask = Mask(W, H, share, (int)(share * 100));
            var cells = new RenderDifferenceHoleDetector.SetCells(mask, W, H);
            for (int k = 0; k < 400; k++)
            {
                // Whole places and whole radii too, where cells lie exactly on the disc's edge.
                double r = k % 2 == 0 ? random.Next(1, 20) : 1 + (random.NextDouble() * 19);
                double cx = k % 4 < 2 ? random.Next(0, W) : random.NextDouble() * (W - 1), cy = k % 4 < 2 ? random.Next(0, H) : random.NextDouble() * (H - 1);
                double sx = 0, sy = 0;
                int n = 0;
                for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(H - 1, (int)(cy + r)); y++)
                {
                    for (int x = Math.Max(0, (int)(cx - r)); x <= Math.Min(W - 1, (int)(cx + r)); x++)
                    {
                        if (mask[(y * W) + x] != 0 && ((x - cx) * (x - cx)) + ((y - cy) * (y - cy)) <= r * r)
                        {
                            (sx, sy, n) = (sx + x, sy + y, n + 1);
                        }
                    }
                }

                Assert.Equal(n == 0 ? (cx, cy, 0) : (sx / n, sy / n, n), cells.Centroid(cx, cy, r));
            }
        }
    }
}
