using GroupLab.Core.Gltd.Binary;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Rendering;

namespace GroupLab.Core.Tests;

/// <summary>
/// Alan's queue of 2026-12-23, item c: a ring or a diamond is filled by runs of pixels, with the turn of a diamond worked out once, and is
/// the ring filled by asking every pixel, to the bit. The pixel by pixel fill is written out here as it was.
/// </summary>
public class SceneRasterizerRingTests
{
    [Fact]
    public void ARingFilledByRunsIsTheRingFilledPixelByPixel()
    {
        var random = new Random(20261223);
        for (int n = 0; n < 160; n++)
        {
            double outer = 20 + (random.NextDouble() * 500), inner = n % 4 == 0 ? 0 : n % 4 == 1 ? outer * 0.97 : outer * random.NextDouble();
            var shape = n % 3 == 0 ? DiscShape.Square : DiscShape.Circle;
            var within = n % 7 == 0 ? DiscShape.Square : shape;
            int turn = n % 2 == 0 ? 45 : random.Next(90);
            double dpi = 90 + (random.NextDouble() * 200), stretch = n % 5 == 0 ? 1.013 : 1;
            int cx = 550 + random.Next(100), cy = 550 + random.Next(100);
            var ink = new Rgb((byte)random.Next(120), (byte)random.Next(120), (byte)random.Next(120));
            var band = new DiscBand(default, ink, cx, cy, (long)outer, (long)inner, OuterShape: shape, OuterRotation: turn, InnerShape: within, InnerRotation: turn);
            var page = new Scene(1200, 1200, 0, [band]);
            var drawn = SceneRasterizer.Rasterize(page, dpi, stretchY: stretch);
            double k = dpi / 508.0;
            Outline o = band.Outer with { Radius = band.OuterRadius * k }, i = band.Inner with { Radius = band.InnerRadius * k };
            for (int v = 0; v < drawn.Height; v++)
            {
                for (int u = 0; u < drawn.Width; u++)
                {
                    double ink1 = Cover(u, v, cx * k, cy * (k * stretch), o, stretch) - Cover(u, v, cx * k, cy * (k * stretch), i, stretch);
                    double level = SceneRasterizer.Luminance(ink);
                    byte expected = ink1 <= 0 ? (byte)255 : (byte)Math.Clamp(Math.Round((255 * (1 - ink1)) + (level * ink1)), 0, 255);
                    Assert.True(expected == drawn.Pixels[(v * drawn.Width) + u], $"ring {n} at {u},{v}: {drawn.Pixels[(v * drawn.Width) + u]}, not {expected}");
                }
            }
        }
    }

    private static double Cover(int u, int v, double cx, double cy, Outline shape, double stretch)
    {
        double away = shape.Radius <= 0 ? 1 : shape.Distance(u + 0.5 - cx, (v + 0.5 - cy) / stretch, out _, out _);
        if (away >= 0.75 || away <= -0.75)
        {
            return away > 0 ? 0 : 1;
        }

        int inside = 0;
        for (int j = 0; j < 16; j++)
        {
            for (int i = 0; i < 16; i++)
            {
                double x = u + ((i + 0.5) / 16) - cx, y = (v + ((j + 0.5) / 16) - cy) / stretch;
                inside += shape.IsCircle ? ((x * x) + (y * y) <= shape.Radius * shape.Radius ? 1 : 0) : shape.Distance(x, y, out _, out _) <= 0 ? 1 : 0;
            }
        }

        return inside / 256.0;
    }
}
