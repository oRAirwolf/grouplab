using GroupLab.Core.Imaging;

namespace GroupLab.Core.Detection;

/// <summary>
/// Error report 60's last misses and Alan's item (b) of 2026-12-23: a ragged mark refused because it is more than one hole's middle, a hole run
/// into a printed edge, a marker or the aim dot. Every ragged mark refused on every local picture was measured and looked at; the figures are in
/// docs/PHASE1-RESULTS.md.
/// </summary>
public static partial class RenderDifferenceHoleDetector
{
    /// <summary>A hole joined to something else: the least of its disc that is marked, dark, and darker than <see cref="DiscBlack"/> of the paper, and the most that is print.</summary>
    private const double DiscMarked = 0.88, DiscDarkShare = 0.85, DiscBlack = 0.5, DiscBlackShare = 0.35, DiscPrint = 0.15;

    /// <summary>How far out, in the disc's radii, the band round it reaches, and the most of it that may be marked.</summary>
    private const double DiscBand = 1.3, DiscRound = 0.55;

    /// <summary>
    /// A hole that runs into something else, a printed edge, a marker, the aim dot or another hole, so its mark's middle is no single hole's: the disc
    /// one hole across that is most nearly all marked, and is a hole when nearly all of it is, most of it dark and much of it very dark, hardly any
    /// of it is print, and the band round it is mostly clear. Null when there is none.
    /// </summary>
    internal static ImageBlob? DarkDisc(CorePicture picture, ImageBlob blob, double ppi, double single)
    {
        int width = picture.Observed.Width, height = picture.Observed.Height;
        double radius = single * ppi / 2, band = DiscBand * radius;
        int step = Math.Max(1, (int)(radius / 6)), skip = Math.Max(1, (int)(radius / 12)), reach = (int)radius;

        // The disc is asked at every skip-th pixel. The mark's own pixels are summed along each row at that same stride, so a row of the disc is
        // one subtraction rather than a test a pixel: a mark can be the size of the page, with thousands of places to try.
        int left = blob.Left - reach - skip, w = blob.Width + 1 + (2 * (reach + skip));
        var sums = new int[blob.Height * w];
        for (int y = 0; y < blob.Height; y++)
        {
            var (from, to) = RowInside(blob, blob.Top + y);
            int row = y * w, line = (blob.Top + y) * width;
            for (int x = skip; x < w; x++)
            {
                int at = left + x;
                sums[row + x] = sums[row + x - skip] + (at >= from && at <= to && picture.Binary[line + at] != 0 ? 1 : 0);
            }
        }

        // Each row of the disc: how far down, and its first and last sampled pixel across.
        var rows = new List<(int Down, int First, int Last)>();
        int all = 0;
        for (int dy = -reach; dy <= radius; dy += skip)
        {
            int first = -reach, last = -reach - skip;
            for (int dx = -reach; dx <= radius; dx += skip)
            {
                if ((dx * dx) + (dy * dy) <= radius * radius)
                {
                    first = last < -reach ? dx : first;
                    last = dx;
                    all++;
                }
            }

            if (last >= first)
            {
                rows.Add((dy, first, last));
            }
        }

        double Marked(int cx, int cy)
        {
            int on = 0;
            foreach (var (down, first, last) in rows)
            {
                int y = cy + down - blob.Top;
                if (y >= 0 && y < blob.Height)
                {
                    on += sums[(y * w) + cx + last - left] - sums[(y * w) + cx + first - skip - left];
                }
            }

            return on / (double)Math.Max(1, all);
        }

        var tried = new List<(int X, int Y, double Share)>();
        for (int y = blob.Top; y <= blob.Top + blob.Height; y += step)
        {
            for (int x = blob.Left; x <= blob.Left + blob.Width; x += step)
            {
                tried.Add((x, y, Marked(x, y)));
            }
        }

        double best = tried.Max(t => t.Share);
        if (best < DiscMarked)
        {
            return null;
        }

        // The places as good as the best are a small patch where the mark is wider than the disc: its middle.
        var good = tried.Where(t => t.Share >= best - 0.02).ToList();
        double atX = good.Average(t => t.X), atY = good.Average(t => t.Y);
        int inside = 0, printed = 0, dark = 0, black = 0, round = 0, roundMarked = 0, area = 0;
        for (int y = (int)(atY - band); y <= atY + band; y++)
        {
            for (int x = (int)(atX - band); x <= atX + band; x++)
            {
                double away = Math.Sqrt(Math.Pow(x - atX, 2) + Math.Pow(y - atY, 2));
                if (away > band)
                {
                    continue;
                }

                bool off = x < 0 || y < 0 || x >= width || y >= height;
                int k = (y * width) + x;
                if (away > radius)
                {
                    round++;
                    roundMarked += off || picture.Binary[k] != 0 ? 1 : 0;
                    continue;
                }

                if (off)
                {
                    return null;
                }

                double level = picture.Observed.Pixels[k] / Math.Max(1, PaperAt(picture.Paper, picture.Block, width, height, x, y));
                inside++;
                area += picture.Binary[k] != 0 ? 1 : 0;
                printed += picture.Expected.Pixels[k] < 230 ? 1 : 0;
                dark += level < CoreDark ? 1 : 0;
                black += level < DiscBlack ? 1 : 0;
            }
        }

        if (area < DiscMarked * inside || printed > DiscPrint * inside || dark < DiscDarkShare * inside || black < DiscBlackShare * inside || roundMarked > DiscRound * round)
        {
            return null;
        }

        return new ImageBlob(area, (int)(atX - radius), (int)(atY - radius), (int)(2 * radius) + 1, (int)(2 * radius) + 1,
            [.. Enumerable.Range(0, 32).Select(i => new PointD(atX + (radius * Math.Cos(2 * Math.PI * i / 32)), atY + (radius * Math.Sin(2 * Math.PI * i / 32))))]);
    }
}
