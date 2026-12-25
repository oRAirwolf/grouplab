using GroupLab.Core.Capture;
using GroupLab.Core.Imaging;
using GroupLab.Core.Registration;

namespace GroupLab.Core.Tests.Capture;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 532 section 1: the picture check counts where it used to sort every edge in the picture, and flattens the sheet
/// on every processor. It must answer to the bit what it answered before, so the code as it was is kept here and both are asked.
/// </summary>
public class CaptureQualitySpeedTests
{
    [Fact]
    public void CountingAnswersToTheBitWhatSortingAnswered()
    {
        var random = new Random(532);
        for (int round = 0; round < 60; round++)
        {
            var image = Picture(random, 60 + random.Next(240), 60 + random.Next(240), round);
            Assert.Equal(SortedBlur(image), CaptureQualities.Blur(image));
            Assert.Equal(SortedDirectionalBlur(image), CaptureQualities.DirectionalBlur(image));
            Assert.Equal(SortedExposure(image), CaptureQualities.Exposure(image));
        }
    }

    [Fact]
    public void FlatteningOnEveryProcessorGivesTheSamePixels()
    {
        var random = new Random(533);
        for (int round = 0; round < 20; round++)
        {
            var image = Picture(random, 200, 160, round);
            double Near(double v, double by) => v + (by * ((2 * random.NextDouble()) - 1));
            // Past every edge as well as inside, so both ways of reading a pixel are asked.
            var transform = new Homography([Near(1, 0.4), Near(0, 0.3), Near(0, 40), Near(0, 0.3), Near(1, 0.4), Near(0, 40), Near(0, 0.0008), Near(0, 0.0008), 1]);
            Assert.Equal(OneRowAtATime(image, transform, 230, 210).Pixels, PortableImaging.WarpPerspective(image, transform, 230, 210).Pixels);
        }
    }

    /// <summary>Blocks and noise, from none to a lot, some with few gray levels so many edges are exactly as steep, some nearly blank, one black.</summary>
    private static GrayImage Picture(Random random, int w, int h, int round)
    {
        var pixels = new byte[w * h];
        int noise = (round % 5) * 12, levels = round % 3 == 0 ? 60 : 1;
        Array.Fill(pixels, (byte)(round == 59 ? 0 : 200 + random.Next(56)));
        for (int block = round % 7 == 0 ? 1 : 40; block > 0 && round != 59; block--)
        {
            int x0 = random.Next(w), y0 = random.Next(h), bw = random.Next(4, 40), bh = random.Next(4, 40);
            byte ink = (byte)random.Next(256);
            for (int y = y0; y < Math.Min(h, y0 + bh); y++)
            {
                Array.Fill(pixels, ink, (y * w) + x0, Math.Min(bw, w - x0));
            }
        }

        for (int i = 0; i < pixels.Length && round != 59; i++)
        {
            pixels[i] = (byte)(Math.Clamp(pixels[i] + random.Next(-noise, noise + 1), 0, 255) / levels * levels);
        }

        return new GrayImage(w, h, pixels);
    }

    private static double SortedBlur(GrayImage image)
    {
        int w = image.Width, h = image.Height;
        var slopes = new List<(double Slope, int X, int Y)>();
        for (int y = 5; y < h - 5; y++)
        {
            for (int x = 5; x < w - 5; x++)
            {
                double gx = (image[x + 1, y] - image[x - 1, y]) / 2.0, gy = (image[x, y + 1] - image[x, y - 1]) / 2.0;
                double g = Math.Sqrt((gx * gx) + (gy * gy));
                if (g >= 12)
                {
                    slopes.Add((g, x, y));
                }
            }
        }

        if (slopes.Count < 50)
        {
            return double.NaN;
        }

        var strongest = slopes.OrderByDescending(s => s.Slope).Take(Math.Max(50, slopes.Count / 50)).ToList();
        var sigmas = new List<double>();
        foreach (var (slope, x, y) in strongest)
        {
            int low = 255, high = 0;
            for (int dy = -4; dy <= 4; dy++)
            {
                for (int dx = -4; dx <= 4; dx++)
                {
                    int v = image[x + dx, y + dy];
                    low = Math.Min(low, v);
                    high = Math.Max(high, v);
                }
            }

            sigmas.Add((high - low) / (slope * Math.Sqrt(2 * Math.PI)));
        }

        sigmas.Sort();
        double median = sigmas[sigmas.Count / 2], floor = 2 / Math.Sqrt(2 * Math.PI);
        return Math.Sqrt(Math.Max(0, (median * median) - (floor * floor)));
    }

    private static double SortedDirectionalBlur(GrayImage image)
    {
        int w = image.Width, h = image.Height;
        var across = new List<(double Slope, int X, int Y)>();
        var down = new List<(double Slope, int X, int Y)>();
        for (int y = 5; y < h - 5; y++)
        {
            for (int x = 5; x < w - 5; x++)
            {
                double gx = (image[x + 1, y] - image[x - 1, y]) / 2.0, gy = (image[x, y + 1] - image[x, y - 1]) / 2.0;
                double ax = Math.Abs(gx), ay = Math.Abs(gy);
                if (ax >= 12 && ax >= 2 * ay)
                {
                    across.Add((ax, x, y));
                }
                else if (ay >= 12 && ay >= 2 * ax)
                {
                    down.Add((ay, x, y));
                }
            }
        }

        double Sigma(List<(double Slope, int X, int Y)> slopes)
        {
            if (slopes.Count < 50)
            {
                return double.NaN;
            }

            var sigmas = new List<double>();
            foreach (var (slope, x, y) in slopes.OrderByDescending(s => s.Slope).Take(Math.Max(50, slopes.Count / 50)))
            {
                int low = 255, high = 0;
                for (int d = -4; d <= 4; d++)
                {
                    int v = ReferenceEquals(slopes, across) ? image[x + d, y] : image[x, y + d];
                    low = Math.Min(low, v);
                    high = Math.Max(high, v);
                }

                sigmas.Add((high - low) / (slope * Math.Sqrt(2 * Math.PI)));
            }

            sigmas.Sort();
            double median = sigmas[sigmas.Count / 2], floor = 2 / Math.Sqrt(2 * Math.PI);
            return Math.Sqrt(Math.Max(0, (median * median) - (floor * floor)));
        }

        return Math.Max(Sigma(across), Sigma(down));
    }

    private static (double Clipped, double Level) SortedExposure(GrayImage image)
    {
        byte threshold = SheetOutline.Otsu(image.Pixels);
        var paper = image.Pixels.Where(p => p > threshold).ToArray();
        if (paper.Length == 0)
        {
            return (0, 0);
        }

        Array.Sort(paper);
        return ((double)paper.Count(p => p >= 250) / paper.Length, paper[paper.Length / 2]);
    }

    private static GrayImage OneRowAtATime(GrayImage image, Homography transform, int width, int height)
    {
        var inverse = transform.Inverse();
        double m00 = inverse[0, 0], m01 = inverse[0, 1], m02 = inverse[0, 2];
        double m10 = inverse[1, 0], m11 = inverse[1, 1], m12 = inverse[1, 2];
        double m20 = inverse[2, 0], m21 = inverse[2, 1], m22 = inverse[2, 2];
        var pixels = new byte[width * height];
        int sw = image.Width, sh = image.Height;
        var src = image.Pixels;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                double w = (m20 * x) + (m21 * y) + m22;
                double sx = ((m00 * x) + (m01 * y) + m02) / w;
                double sy = ((m10 * x) + (m11 * y) + m12) / w;
                int x0 = (int)Math.Floor(sx), y0 = (int)Math.Floor(sy);
                double fx = sx - x0, fy = sy - y0;
                double v00 = At(x0, y0), v01 = At(x0 + 1, y0), v10 = At(x0, y0 + 1), v11 = At(x0 + 1, y0 + 1);
                double top = v00 + ((v01 - v00) * fx);
                double bottom = v10 + ((v11 - v10) * fx);
                double v = top + ((bottom - top) * fy);
                pixels[(y * width) + x] = (byte)Math.Clamp((int)Math.Floor(v + 0.5), 0, 255);
            }
        }

        return new GrayImage(width, height, pixels);

        double At(int px, int py) => px < 0 || py < 0 || px >= sw || py >= sh ? 255 : src[(py * sw) + px];
    }
}
