using GroupLab.Core.Imaging;

namespace GroupLab.Core.Detection;

/// <summary>
/// Error reports 86 and 88 (2026-12-14): on sheets printed in gray on a laser printer and photographed with the phone's light on, the gray's
/// printed dots, uneven in bands, read lighter or darker in patches the size of a large hole, and the finder took some for holes. Report 60's
/// dot-pattern rule judges only scans. This judges a mark lying on printed gray in any picture by what the same print around it shows: a
/// mark that is the print has the print's own tones and the print's own fine texture, while a hole has something the print does not, a
/// stretch smoother than any dot pattern (the backer, white or tan board, the dark through-hole) or a torn edge reading both lighter and
/// darker than the print round it.
/// <para>
/// Measured on the 34 local pictures with marks kept on printed gray (Alan's queue of 2026-12-14, item 1): the 54 marks it refuses were each
/// looked at and every one is printed gray or a printed center dot, and none of the real holes there is refused. The lines sit between the
/// two: the most of a refused mark that was smoother than the print round it was 0.185 against 0.259 for the nearest real hole, a big hole
/// over tan board; the most that strayed both ways was 0.012 against 0.019. The bench's stress run over every local picture is in
/// docs/PHASE1-RESULTS.md.
/// </para>
/// </summary>
public static partial class RenderDifferenceHoleDetector
{
    /// <summary>What a mark refused as the plain print is refused with.</summary>
    internal const string PlainPrint = "the printed gray itself, its dots and bands under the light, with nothing in it that the same print around it lacks";

    /// <summary>How far the picture is smoothed past the print's dots before its tones are compared, inches: three passes of a box this far each way.</summary>
    internal const double PlainPrintSmoothInches = 0.01;

    /// <summary>How far a pixel's neighbours reach for its fine texture, inches: two pixels on a phone's photograph of a sheet.</summary>
    internal const double PlainPrintTextureInches = 0.006;

    /// <summary>How far, in grey levels of the render, a pixel round the mark may be from the mark's own printed tone and still be the same print.</summary>
    internal const int PlainPrintTone = 40;

    /// <summary>
    /// The most of a mark, smoothed, that may read lighter than the lightest hundredth of the print round it or darker than its darkest, added
    /// together. Refused marks reached 0.488; the torn 5.56 holes this is also kept clear of by <see cref="PlainPrintBothWays"/> read 0.31 to 0.58.
    /// </summary>
    internal const double PlainPrintOutside = 0.5;

    /// <summary>The range of the mark's fine texture, as a share of the print's round it, that is the print's own: refused marks read 0.53 to 1.62.</summary>
    internal const double PlainPrintTextureLow = 0.5, PlainPrintTextureHigh = 1.7;

    /// <summary>The most of a mark that may be smoother than the smoothest tenth of the print round it: refused marks reached 0.185, real holes over a backer 0.259 and more.</summary>
    internal const double PlainPrintSmooth = 0.22;

    /// <summary>
    /// The most a mark may stray from the print's range both ways, the lesser of its share beyond the print's lightest hundredth and its share
    /// beyond the darkest, unsmoothed: refused marks reached 0.012; torn holes, light fibers and dark shadows, read 0.019 to 0.08.
    /// </summary>
    internal const double PlainPrintBothWays = 0.015;

    /// <summary>The fewest pixels of the same print round a mark for it to be judged at all.</summary>
    internal const int PlainPrintAround = 50;

    /// <summary>
    /// The least of the same print round a mark, as a share of the mark's own pixels, for it to be judged at all. A hole across thin
    /// printed lines, a zero sheet's grid crossing, takes the lines' pieces with it, and the little line left round it, 0.09 to 0.15 of
    /// the mark, is too little print to say the mark is like it; every mark this refused on the local pictures had 0.20 or more, and only
    /// one under 0.5.
    /// </summary>
    internal const double PlainPrintAroundOfMark = 0.3;

    /// <summary>
    /// Whether a mark lying on printed gray is that print: within the print's own tones once smoothed past its dots, with its fine texture, and
    /// with neither the smooth stretch nor the two-sided torn edge a hole has. <paramref name="smooth"/> is <paramref name="observed"/> smoothed by
    /// <see cref="PlainPrintSmoothInches"/>; <paramref name="ppi"/> the picture's pixels per inch at the mark.
    /// </summary>
    internal static bool IsPlainPrint(GrayImage observed, GrayImage smooth, GrayImage expected, double[] paper, int block, ImageBlob blob, double ppi)
    {
        int width = observed.Width, height = observed.Height;
        int reach = Math.Max(blob.Width, blob.Height) / 2;
        int left = Math.Max(0, blob.Left - reach), top = Math.Max(0, blob.Top - reach);
        int right = Math.Min(width, blob.Left + blob.Width + reach), bottom = Math.Min(height, blob.Top + blob.Height + reach);
        int boxWidth = right - left;
        var inMark = new bool[boxWidth * (bottom - top)];
        var markPixels = new List<int>();
        long tone = 0;
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                inMark[((y - top) * boxWidth) + x - left] = true;
                int k = (y * width) + x;
                markPixels.Add(k);
                tone += expected.Pixels[k];
            }
        }

        if (markPixels.Count == 0)
        {
            return false;
        }

        double markTone = (double)tone / markPixels.Count;
        bool SamePrint(int x, int y)
        {
            int k = (y * width) + x;
            return !inMark[((y - top) * boxWidth) + x - left] && expected.Pixels[k] < 230 && Math.Abs(expected.Pixels[k] - markTone) <= PlainPrintTone;
        }

        double Level(GrayImage image, int x, int y) => image.Pixels[(y * width) + x] / Math.Max(1, PaperAt(paper, block, width, height, x, y));

        var rawAround = new List<double>();
        var smoothAround = new List<double>();
        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                if (SamePrint(x, y))
                {
                    rawAround.Add(Level(observed, x, y));
                    smoothAround.Add(Level(smooth, x, y));
                }
            }
        }

        if (rawAround.Count < Math.Max(PlainPrintAround, PlainPrintAroundOfMark * markPixels.Count))
        {
            return false;
        }

        rawAround.Sort();
        smoothAround.Sort();
        static double At(List<double> sorted, double q) => sorted[(int)(q * (sorted.Count - 1))];
        double rawDarkest = At(rawAround, 0.01), rawLightest = At(rawAround, 0.99);
        double smoothDarkest = At(smoothAround, 0.01), smoothLightest = At(smoothAround, 0.99);
        int rawLight = 0, rawDark = 0, smoothOut = 0;
        foreach (int k in markPixels)
        {
            int x = k % width, y = k / width;
            double raw = Level(observed, x, y), smoothed = Level(smooth, x, y);
            rawLight += raw > rawLightest ? 1 : 0;
            rawDark += raw < rawDarkest ? 1 : 0;
            smoothOut += smoothed > smoothLightest || smoothed < smoothDarkest ? 1 : 0;
        }

        double count = markPixels.Count;
        if (smoothOut / count >= PlainPrintOutside || Math.Min(rawLight, rawDark) / count >= PlainPrintBothWays)
        {
            return false;
        }

        // The fine texture: how far each pixel stands from the mean of its neighbours, as a share of the paper, inside the mark against the
        // same print round it (every second pixel of it each way, which is plenty).
        int r = Math.Max(1, (int)Math.Round(PlainPrintTextureInches * ppi));
        double Texture(int x, int y)
        {
            double sum = 0;
            int n = 0;
            for (int v = -r; v <= r; v++)
            {
                int yy = Math.Clamp(y + v, 0, height - 1);
                for (int u = -r; u <= r; u++)
                {
                    sum += observed.Pixels[(yy * width) + Math.Clamp(x + u, 0, width - 1)];
                    n++;
                }
            }

            return Math.Abs(observed.Pixels[(y * width) + x] - (sum / n)) / Math.Max(1, PaperAt(paper, block, width, height, x, y));
        }

        var aroundTexture = new List<double>();
        for (int y = top; y < bottom; y += 2)
        {
            for (int x = left; x < right; x += 2)
            {
                if (SamePrint(x, y))
                {
                    aroundTexture.Add(Texture(x, y));
                }
            }
        }

        if (aroundTexture.Count == 0)
        {
            return false;
        }

        aroundTexture.Sort();
        double smoothestTenth = At(aroundTexture, 0.10), aroundMean = aroundTexture.Average();
        double markSum = 0;
        int smoother = 0;
        foreach (int k in markPixels)
        {
            double t = Texture(k % width, k / width);
            markSum += t;
            smoother += t < smoothestTenth ? 1 : 0;
        }

        double ratio = markSum / count / Math.Max(1e-9, aroundMean);
        return ratio > PlainPrintTextureLow && ratio < PlainPrintTextureHigh && smoother / count < PlainPrintSmooth;
    }
}
