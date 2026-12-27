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
}
