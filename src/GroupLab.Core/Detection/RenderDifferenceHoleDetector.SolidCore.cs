using GroupLab.Core.Imaging;

namespace GroupLab.Core.Detection;

/// <summary>
/// Alan's targets of the weekend of 2026-12-20: what a mark is made of, not how ragged its outline is.
/// <para>
/// A 25-shot sheet, stapled to a board and photographed, read 25 holes, and one was missing and one invented. The hole above bull 1 was
/// refused for hull solidity 0.51 against a floor of 0.55: hairline tears stretched its outline, and the torn-hole rescue
/// (<see cref="TornHole"/>) reaches only 1.5 holes from a bull's middle. A staple beside the data block's corner was kept, because closing
/// joined it to the printed line beside it into one long mark of a hole's area. With one missing and one too many the count still matched the
/// bulls, so the matching carried four good shots to other bulls to make room for the staple.
/// </para>
/// <para>
/// A hole has a middle a hole wide, solid, and darker than the paper, however far its tears reach. So a mark refused only as not compact is
/// opened with a disc 0.7 of a hole across: tears, pen strokes and slivers of printed ring vanish, and a hole's middle is left. And on a
/// photograph a long mark, kept until now because it was too small to be two holes, has to have such a middle too, unless much of it is
/// very dark: over a light board a real hole can be only the shadow along its rim. A flatbed scan is left out of the second rule: over the
/// scanner's white lid a real hole is only its rim, and pale. A ragged mark's middle must also have paper round it, or it is the board
/// beyond the sheet's edge. The figures behind each line are in docs/PHASE1-RESULTS.md, from every local picture.
/// </para>
/// </summary>
public static partial class RenderDifferenceHoleDetector
{
    /// <summary>The radius of the disc a mark is opened with, as a fraction of a single hole across: <see cref="RenderDifferenceOptions.JoinedOpening"/>'s.</summary>
    private const double CoreOpening = 0.35;

    /// <summary>The area, in single holes, a ragged mark's middle must have to be one hole.</summary>
    private const double CoreLeastHoles = 0.5, CoreMostHoles = 1.6;

    /// <summary>The longest a ragged mark's middle may be for its width.</summary>
    private const double CoreAspect = 1.6;

    /// <summary>The least of a ragged mark's middle that must differ from the print, be darker than <see cref="CoreDark"/> of the paper, and the most that may be print.</summary>
    private const double CoreSolid = 0.7, CoreDarkShare = 0.6, CorePrint = 0.3;

    /// <summary>How dark a pixel is, as a share of the paper round it, to show the backer rather than shaded paper.</summary>
    private const double CoreDark = 0.75;

    /// <summary>How near another hole a ragged mark's middle may not be, in single holes across.</summary>
    private const double CoreClearOfHoles = 0.6;

    /// <summary>The widest disc a long mark on a photograph must hold, as a fraction of a hole across.</summary>
    private const double CoreAsWideAsAHole = 0.57;

    /// <summary>The least of a long mark's widest part that must differ from the print: closing joins a staple to a line with bare paper between.</summary>
    private const double CoreMostlyMarked = 0.55;

    /// <summary>How dark a pixel of a hole's shadowed rim is, and the least of a long mark that must be so for it to be kept however thin it is.</summary>
    private const double RimDark = 0.6, RimDarkShare = 0.4;

    /// <summary>How far from a ragged mark's middle, in single holes across, the paper round it is looked at, and the most of it that may be dark.</summary>
    internal const double RoundTheCore = 0.8, RoundDarkShare = 0.25;

    /// <summary>What a mark's middle is judged from.</summary>
    internal readonly record struct CorePicture(GrayImage Observed, GrayImage Expected, byte[] Closed, byte[] Binary, double[] Paper, int Block);

    /// <summary>
    /// A mark's middle: the widest disc in it as a fraction of a hole across; what is left of it once opened, in image pixels, or null; how many
    /// parts were left; and over the largest, its area in holes, its aspect, and the shares that differ from the print, are dark, and are print.
    /// </summary>
    private readonly record struct MarkCore(double Widest, ImageBlob? Part, int Parts, double Holes, double Aspect, double Residue, double Dark, double Printed)
    {
        public bool IsAHole => Part is not null && Parts == 1 && Holes is >= CoreLeastHoles and <= CoreMostHoles && Aspect <= CoreAspect
            && Residue >= CoreSolid && Dark >= CoreDarkShare && Printed <= CorePrint;
    }

    /// <summary>The middle of a mark, for a single hole <paramref name="single"/> inches across.</summary>
    private static MarkCore CoreOf(CorePicture picture, ImageBlob blob, double ppi, double single, IImagingBackend backend)
    {
        int width = picture.Observed.Width, height = picture.Observed.Height;
        var (mask, left, top, w, h) = FilledMask(picture.Closed, width, height, blob, (int)Math.Ceiling(CoreOpening * single * ppi) + 2);
        double widest = 2 * WidestDisc(mask, w, h) / ppi / single;
        int radius = Math.Max(2, (int)Math.Round(CoreOpening * single * ppi));
        var parts = backend.FilledBlobs(backend.Morphology(new GrayImage(w, h, mask), MorphologyOperation.Open, radius)).OrderByDescending(p => p.Area).ToList();
        if (parts.Count == 0 || Polygon(parts[0].Hull).Area <= 0)
        {
            return new MarkCore(widest, null, 0, 0, 0, 0, 0, 0);
        }

        var part = parts[0];
        var placed = new ImageBlob(part.Area, part.Left + left, part.Top + top, part.Width, part.Height, [.. part.Hull.Select(q => new PointD(q.X + left, q.Y + top))]);
        int count = 0, marked = 0, dark = 0, printed = 0;
        for (int y = placed.Top; y < placed.Top + placed.Height; y++)
        {
            var (from, to) = RowInside(placed, y);
            for (int x = from; x <= to; x++)
            {
                int k = (y * width) + x;
                count++;
                marked += picture.Binary[k] != 0 ? 1 : 0;
                printed += picture.Expected.Pixels[k] < 230 ? 1 : 0;
                dark += picture.Observed.Pixels[k] < CoreDark * Math.Max(1, PaperAt(picture.Paper, picture.Block, width, height, x, y)) ? 1 : 0;
            }
        }

        double n = Math.Max(1, count);
        return new MarkCore(widest, placed, parts.Count, placed.Area / (ppi * ppi) / (Math.PI * Math.Pow(single / 2, 2)), BoxAspect(placed), marked / n, dark / n, printed / n);
    }

    /// <summary>The share of a mark that is far darker than the paper: a hole's shadowed rim, and not a crease, a shadow's edge or a sliver of line.</summary>
    private static double RimShare(CorePicture picture, ImageBlob blob)
    {
        int width = picture.Observed.Width, height = picture.Observed.Height, count = 0, dark = 0;
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                int k = (y * width) + x;
                if (picture.Binary[k] != 0)
                {
                    count++;
                    dark += picture.Observed.Pixels[k] < RimDark * Math.Max(1, PaperAt(picture.Paper, picture.Block, width, height, x, y)) ? 1 : 0;
                }
            }
        }

        return dark / (double)Math.Max(1, count);
    }

    /// <summary>The share of a circle round a place that is dark where nothing is printed, off the picture counted as dark: the board beyond the sheet.</summary>
    internal static double DarkRound(CorePicture picture, double cx, double cy, double radius)
    {
        const int Directions = 72;
        int width = picture.Observed.Width, height = picture.Observed.Height, dark = 0;
        for (int i = 0; i < Directions; i++)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * i / Directions);
            int x = (int)Math.Round(cx + (radius * cos)), y = (int)Math.Round(cy + (radius * sin)), k = (y * width) + x;
            dark += x < 0 || y < 0 || x >= width || y >= height
                || (picture.Expected.Pixels[k] >= 230 && picture.Observed.Pixels[k] < CoreDark * Math.Max(1, PaperAt(picture.Paper, picture.Block, width, height, x, y))) ? 1 : 0;
        }

        return dark / (double)Directions;
    }

    /// <summary>The hole a part of a mark is: centred on the residual over its own hull, with the part's own geometry.</summary>
    private static RenderDifferenceHole HoleAt(ImageBlob part, byte[] binary, byte[] residual, GrayImage expected, int width, int height, double ppi, RenderDifferenceOptions options)
    {
        var (area, hx, hy) = Polygon(part.Hull);
        var moments = Moments(residual, expected, width, part);
        double diameter = 2 * Math.Sqrt(area / Math.PI), partAreaIn = part.Area / (ppi * ppi);
        double? calibreHoles = options.CalibreInches is { } calibre ? partAreaIn / (Math.PI * Math.Pow(calibre / 2, 2)) : null;
        return new RenderDifferenceHole(moments.X, moments.Y, hx, hy, diameter / ppi, part.Area / area, moments.Ink > 0.3,
            Closure(binary, width, height, moments.X, moments.Y, diameter), moments.Elongation, CalibreHoles: calibreHoles, InkFraction: moments.Ink,
            AreaInches: partAreaIn, Aspect: BoxAspect(part), HullAreaInches: area / (ppi * ppi));
    }

    /// <summary>A mark's own pixels, filled, in a box <paramref name="pad"/> pixels wider than it each way.</summary>
    private static (byte[] Mask, int Left, int Top, int Width, int Height) FilledMask(byte[] closed, int width, int height, ImageBlob blob, int pad)
    {
        int left = Math.Max(0, blob.Left - pad), top = Math.Max(0, blob.Top - pad);
        int w = Math.Min(width, blob.Left + blob.Width + pad) - left, h = Math.Min(height, blob.Top + blob.Height + pad) - top;
        var mask = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            var (from, to) = top + y >= blob.Top && top + y < blob.Top + blob.Height ? RowInside(blob, top + y) : (0, -1);
            for (int x = from - left; x <= to - left; x++)
            {
                if (closed[((top + y) * width) + left + x] != 0)
                {
                    mask[(y * w) + x] = 1;
                }
            }
        }

        return (LargestFilled(mask, w, h), left, top, w, h);
    }

    /// <summary>The radius, pixels, of the largest disc lying wholly inside a mask, to within a few percent: a chamfer distance.</summary>
    private static double WidestDisc(byte[] mask, int w, int h)
    {
        const int Straight = 3, Slant = 4;
        var far = new int[mask.Length];
        int widest = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = (y * w) + x;
                if (mask[i] == 0)
                {
                    continue;
                }

                int up = y > 0 ? far[i - w] : 0, before = x > 0 ? far[i - 1] : 0;
                int upLeft = y > 0 && x > 0 ? far[i - w - 1] : 0, upRight = y > 0 && x < w - 1 ? far[i - w + 1] : 0;
                far[i] = Math.Min(Math.Min(up, before) + Straight, Math.Min(upLeft, upRight) + Slant);
            }
        }

        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = w - 1; x >= 0; x--)
            {
                int i = (y * w) + x;
                if (mask[i] == 0)
                {
                    continue;
                }

                int down = y < h - 1 ? far[i + w] : 0, after = x < w - 1 ? far[i + 1] : 0;
                int downLeft = y < h - 1 && x > 0 ? far[i + w - 1] : 0, downRight = y < h - 1 && x < w - 1 ? far[i + w + 1] : 0;
                far[i] = Math.Min(far[i], Math.Min(Math.Min(down, after) + Straight, Math.Min(downLeft, downRight) + Slant));
                widest = Math.Max(widest, far[i]);
            }
        }

        return widest / (double)Straight;
    }
}
