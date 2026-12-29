namespace GroupLab.Core.Detection;

/// <summary>
/// Error report 60, the .338 sets of 2026-11-26: a large hole over a white backer, read from the torn paper round it.
/// <para>
/// A flatbed scan of a sheet shot over a white paper backer shows a hole as the backer's white, as light as the sheet's own paper, with
/// torn fibers scattered round it. On bare paper nothing else is left of the hole; on print a small white middle is left, with dark torn
/// petals of print round it. At 150 dpi the fibers break into specks of 0.03 to 0.07 in, every one too small to be a hole, and no outline
/// closes round them, so entry 417's rim test, which asks for an arc round half the hole, never sees one. The .224 sets shot the same day
/// over cardboard read 8 or 9 holes a page, and the .338 sets over the white backer 0 to 3 of about 10.
/// </para>
/// <para>
/// So on a scan with a caliber named, the specks are gathered: the pieces of the thresholded residual, before it is opened, that are no
/// wider than a hole, that are gray rather than colored (a red or blue pen line is dark in luminance and bright in its own color, and
/// torn paper is neither), and that do not lie on printed words, a marker, a code or the data block. A disc of the caliber's hole that
/// they fill, all the way round and not along a line, is a hole, placed at their centre and given the caliber's size, because the specks
/// say where the hole is and not how large it was.
/// </para>
/// </summary>
public static partial class RenderDifferenceHoleDetector
{
    /// <summary>
    /// The share of a disc of the caliber's hole the specks must fill. On the poster's six .338 pages the holes it should find filled 0.052
    /// to 0.36 (the faintest, on bare paper, 0.058 and 0.062; one more, at 0.033, is still missed); the printing that is not words, a pen
    /// line's broken end and the printed tick under the title filled 0.03 to 0.048.
    /// </summary>
    internal const double FibresFillAtLeast = 0.05;

    /// <summary>
    /// How many of eight sectors round the centre the specks must reach. Every hole found reached 7 or 8; a broken line reaches 2 to 4.
    /// </summary>
    internal const int FibresSectorsAtLeast = 7;

    /// <summary>
    /// How much longer than wide the specks inside the disc may lie, from their second moments. The holes found measured 1.0 to 1.75; the
    /// printed title, where its words are not subtracted, 3.5 to 4.7, and pen lines and print edges 7 to 37.
    /// </summary>
    internal const double FibresElongationAtMost = 2.0;

    /// <summary>
    /// How far, in grey levels, a speck's brightest channel may stand above its luminance and still be torn paper. Torn fibers over a white
    /// backer averaged 0 to 8.5 on the poster's pages, including those on the rainbow-banded print; the red pen lines and writing 55 to 77.
    /// </summary>
    internal const double SpeckColourAtMost = 24;

    /// <summary>
    /// How far from solid print a speck must lie, inches. The slivers a registration error leaves along a
    /// printed ring lie within it, and on the 600 dpi scans of the local bench, read as though shot with a .338, they made a round cluster
    /// at the center of every bull until this was added.
    /// </summary>
    internal const double FibresClearOfPrintInches = 0.03;

    /// <summary>
    /// How many holes across from a hole already found a cluster must lie. A hole throws torn fibers round it: on error report 60's first scan,
    /// read with its .22, a scatter of them 0.39 in from a found hole, at a bull's edge, was the one cluster taken for a hole that the poster's
    /// count says is not one. On the .338 sets every hole read from its fibers lay further than this from any other.
    /// </summary>
    internal const double FibresClearOfHoles = 2;

    /// <summary>
    /// The printed ink over a cluster's disc, 0 to 1, from which on a scan printed as dots it must hold a white middle, and the share of the
    /// disc that middle must fill. On the poster's .338 pages every hole over ink of 0.26 or more held one filling 0.018 to 0.10; on a
    /// laser screen drawn at 300 dpi, the specks round a bull's solid center dot made a cluster over ink of 0.77 holding none.
    /// </summary>
    internal const double FibresOnPrintInk = 0.3, FibresMiddleAtLeast = 0.01;

    /// <summary>The resolution the specks are gathered at, dpi: a 300 or 600 dpi scan is pooled down to it, so the thresholds hold and memory does not grow.</summary>
    internal const double FibresWorkingDpi = 150;

    /// <summary>A cluster of specks a hole over a white backer may be: its centre, image pixels, and what it is judged on.</summary>
    internal sealed record SpeckCluster(double X, double Y, double Fill, int Sectors, double Elongation);

    /// <summary>Whether a cluster is a hole by <see cref="FibresFillAtLeast"/>, <see cref="FibresSectorsAtLeast"/> and <see cref="FibresElongationAtMost"/>.</summary>
    internal static bool IsFibresHole(SpeckCluster c) =>
        c.Fill >= FibresFillAtLeast && c.Sectors >= FibresSectorsAtLeast && c.Elongation <= FibresElongationAtMost;

    /// <summary>
    /// The clusters of specks that fill a disc of <paramref name="radius"/> image pixels by <see cref="FibresFillAtLeast"/> or more, strongest
    /// first, none within a hole of another. <paramref name="over"/> is the thresholded residual before it is opened; <paramref name="colour"/>,
    /// where there is one, each pixel's brightest channel less its luminance; <paramref name="printedAt"/> says whether an image point lies on
    /// printing the residual does not subtract.
    /// </summary>
    internal static List<SpeckCluster> SpeckClusters(byte[] over, Func<int, int>? colour, int width, int height, double dpi, double radius, Func<double, double, bool> printedAt)
    {
        // Pooled to the working resolution: a cell holds a speck where a quarter of its pixels do, as a pixel of a 150 dpi scan darkens
        // where a quarter of it is fiber, and its colour is its pixels' mean. A cell that took any one pixel made a speck of every grain of
        // paper on a 600 dpi scan.
        int f = Math.Max(1, (int)Math.Floor(dpi / FibresWorkingDpi));
        int w = (width + f - 1) / f, h = (height + f - 1) / f;
        var on = f == 1 ? over : Pooled(over, width, height, f, w, h);

        // Entry 534 item 1: a cell's color is its pixels' mean, worked out where a speck is judged by it and nowhere else.
        double Tint(int j)
        {
            int left = j % w * f, top = j / w * f, total = 0, cells = 0;
            for (int y = top; y < Math.Min(height, top + f); y++)
            {
                for (int x = left; x < Math.Min(width, left + f); x++)
                {
                    total += colour!((y * width) + x);
                    cells++;
                }
            }

            return (double)total / Math.Max(1, cells);
        }

        double r = radius / f;
        var keep = Specks(on, colour is null ? null : Tint, w, h, (int)Math.Ceiling(2 * r), (x, y) => printedAt((x * f) + ((f - 1) / 2.0), (y * f) + ((f - 1) / 2.0)));

        // Entry 537 section 2: from here on only the set cells are asked, from a list of them row by row, and not the whole picture.
        var cells = new SetCells(keep, w, h);
        var seeds = Seeds(cells, w, h, Math.Max(1, (int)Math.Round(0.886 * r)));

        var found = new List<SpeckCluster>();
        foreach (var (sx, sy) in seeds)
        {
            if (NearOne(found, sx, sy, 4 * r * r))
            {
                continue;
            }

            // The centre moves to the specks' own centroid within the disc, a few times, so the disc settles over the hole.
            double cx = sx, cy = sy;
            for (int pass = 0; pass < 4; pass++)
            {
                var (mx, my, n) = cells.Centroid(cx, cy, r);
                if (n == 0 || (mx == cx && my == cy))
                {
                    break;
                }

                (cx, cy) = (mx, my);
            }

            // Most seeds settle on a cluster already found, so that is asked before the disc is judged.
            if (!NearOne(found, cx, cy, 4 * r * r) && Judge(keep, w, h, cx, cy, r) is var cluster && cluster.Fill >= FibresFillAtLeast)
            {
                found.Add(cluster);
            }
        }

        return [.. found.Select(c => c with { X = (c.X * f) + ((f - 1) / 2.0), Y = (c.Y * f) + ((f - 1) / 2.0) })];
    }

    /// <summary>Whether a point lies nearer one of the clusters than the square root of <paramref name="within"/>.</summary>
    private static bool NearOne(List<SpeckCluster> found, double x, double y, double within)
    {
        foreach (var c in found)
        {
            if (((c.X - x) * (c.X - x)) + ((c.Y - y) * (c.Y - y)) < within)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The mask at the working resolution, one cell for each <paramref name="f"/> pixels each way: 1 where a quarter of the cell's pixels are set.</summary>
    internal static byte[] Pooled(byte[] over, int width, int height, int f, int w, int h)
    {
        int least = Math.Max(1, (f * f) / 4);
        var on = new byte[w * h];
        Parallel.For(0, h, j =>
        {
            var count = new int[w];
            for (int y = j * f; y < Math.Min(height, (j + 1) * f); y++)
            {
                var row = over.AsSpan(y * width, width);
                for (int cell = 0, x = 0; cell < w; cell++)
                {
                    for (int end = Math.Min(width, x + f); x < end; x++)
                    {
                        count[cell] += row[x] != 0 ? 1 : 0;
                    }
                }
            }

            for (int cell = 0; cell < w; cell++)
            {
                on[(j * w) + cell] = count[cell] >= least ? (byte)1 : (byte)0;
            }
        });
        return on;
    }

    /// <summary>
    /// The pixels of every piece of <paramref name="on"/>, eight-connected, narrower and shorter than <paramref name="most"/>, gray, and not on
    /// printing, as 1; everything else 0.
    /// </summary>
    private static byte[] Specks(byte[] on, Func<int, double>? tint, int w, int h, int most, Func<double, double, bool> printedAt)
    {
        var seen = new bool[w * h];
        var keep = new byte[w * h];
        var stack = new Stack<int>();
        var members = new List<int>();
        for (int start = 0; start < on.Length; start++)
        {
            int next = on.AsSpan(start).IndexOfAnyExcept((byte)0);
            if (next < 0)
            {
                break;
            }

            start += next;
            if (seen[start])
            {
                continue;
            }

            members.Clear();
            int left = int.MaxValue, right = -1, top = int.MaxValue, bottom = -1;
            seen[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                members.Add(i);
                int x = i % w, y = i / w;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h && on[(ny * w) + nx] != 0 && !seen[(ny * w) + nx])
                        {
                            seen[(ny * w) + nx] = true;
                            stack.Push((ny * w) + nx);
                        }
                    }
                }
            }

            if (right - left >= most || bottom - top >= most
                || (tint is not null && members.Average(tint) > SpeckColourAtMost)
                || printedAt(members.Average(i => i % w), members.Average(i => i / w)))
            {
                continue;
            }

            foreach (int i in members)
            {
                keep[i] = 1;
            }
        }

        return keep;
    }

    /// <summary>The share of a disc of <paramref name="mask"/> that is set.</summary>
    private static double ShareOver(byte[] mask, int width, int height, double cx, double cy, double r)
    {
        int set = 0, n = 0;
        for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(height - 1, (int)(cy + r)); y++)
        {
            for (int x = Math.Max(0, (int)(cx - r)); x <= Math.Min(width - 1, (int)(cx + r)); x++)
            {
                if (((x - cx) * (x - cx)) + ((y - cy) * (y - cy)) <= r * r)
                {
                    set += mask[(y * width) + x] != 0 ? 1 : 0;
                    n++;
                }
            }
        }

        return n == 0 ? 0 : (double)set / n;
    }

    /// <summary>The mean printed ink over a disc of the expected artwork, 0 for paper and 1 for solid print.</summary>
    private static double InkOver(Imaging.GrayImage expected, int width, int height, double cx, double cy, double r)
    {
        double total = 0;
        int n = 0;
        for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(height - 1, (int)(cy + r)); y++)
        {
            for (int x = Math.Max(0, (int)(cx - r)); x <= Math.Min(width - 1, (int)(cx + r)); x++)
            {
                if (((x - cx) * (x - cx)) + ((y - cy) * (y - cy)) <= r * r)
                {
                    total += 1 - (expected.Pixels[(y * width) + x] / 255.0);
                    n++;
                }
            }
        }

        return n == 0 ? 0 : total / n;
    }

    /// <summary>The next set cell of a row from <paramref name="x"/> to <paramref name="right"/>, or one past it: most of a disc is empty, and is passed over many cells at a time.</summary>
    private static int NextSet(byte[] keep, int row, int x, int right)
    {
        if (x > right)
        {
            return right + 1;
        }

        int next = keep.AsSpan(row + x, right - x + 1).IndexOfAnyExcept((byte)0);
        return next < 0 ? right + 1 : x + next;
    }

    /// <summary>
    /// The places, every second cell each way, whose square of <paramref name="half"/> cells each way round them is filled by
    /// <see cref="FibresFillAtLeast"/> or more, the fullest first and equal ones in reading order. Each band of rows keeps how many set cells
    /// stand in each column of its square and moves it down by the rows that leave and enter, so a row of the picture with nothing near it costs nothing.
    /// </summary>
    internal static List<(int X, int Y)> Seeds(SetCells cells, int w, int h, int half)
    {
        const int Band = 32;
        double square = ((2 * half) + 1) * ((2 * half) + 1);
        int rows = Math.Max(0, (h - (2 * half)) / 2);
        var bands = new List<(int Count, int X, int Y)>[(rows + Band - 1) / Band];
        Parallel.For(0, bands.Length, b =>
        {
            var some = bands[b] = [];
            var column = new int[w];
            int from = 0, to = 0;
            for (int k = b * Band; k < Math.Min(rows, (b + 1) * Band); k++)
            {
                int y = half + (2 * k), top = y - half, bottom = y + half + 1;
                if (top >= to)
                {
                    Array.Clear(column);
                    from = to = top;
                }

                for (; from < top; from++)
                {
                    foreach (int x in cells.Row(from))
                    {
                        column[x]--;
                    }
                }

                for (; to < bottom; to++)
                {
                    foreach (int x in cells.Row(to))
                    {
                        column[x]++;
                    }
                }

                if (cells.Between(top, bottom) / square < FibresFillAtLeast)
                {
                    continue;
                }

                int count = 0;
                for (int x = 0; x < Math.Min(w, 2 * half); x++)
                {
                    count += column[x];
                }

                for (int x = half; x < w - half - 1; x += 2)
                {
                    count += column[x + half];
                    if (count / square >= FibresFillAtLeast)
                    {
                        some.Add((count, x, y));
                    }

                    count += column[x + half + 1] - column[x - half] - column[x - half + 1];
                }
            }
        });
        return [.. bands.SelectMany(b => b).OrderByDescending(s => s.Count).Select(s => (s.X, s.Y))];
    }

    /// <summary>The set cells of a mask, row by row, with the running total of their places along the row, so a run of a row is summed from its two ends.</summary>
    internal sealed class SetCells
    {
        private readonly int w, h;
        private readonly int[] starts;
        private readonly int[] places;
        private readonly long[] totals;

        public SetCells(byte[] mask, int width, int height)
        {
            (w, h) = (width, height);
            starts = new int[height + 1];
            var found = new List<int>();
            for (int y = 0; y < height; y++)
            {
                for (int x = NextSet(mask, y * width, 0, width - 1); x < width; x = NextSet(mask, y * width, x + 1, width - 1))
                {
                    found.Add(x);
                }

                starts[y + 1] = found.Count;
            }

            places = [.. found];
            totals = new long[places.Length + 1];
            for (int i = 0; i < places.Length; i++)
            {
                totals[i + 1] = totals[i] + places[i];
            }
        }

        public ReadOnlySpan<int> Row(int y) => places.AsSpan(starts[y], starts[y + 1] - starts[y]);

        /// <summary>How many cells are set in the rows from <paramref name="top"/> to before <paramref name="bottom"/>.</summary>
        public int Between(int top, int bottom) => starts[bottom] - starts[top];

        /// <summary>The mean place of the set cells within <paramref name="r"/> of a point, and how many they are; the point itself where there are none.</summary>
        public (double X, double Y, int N) Centroid(double cx, double cy, double r)
        {
            // Every sum is of whole numbers, so it is the same however it is added up.
            long sx = 0, sy = 0;
            int n = 0;
            int left = Math.Max(0, (int)(cx - r)), right = Math.Min(w - 1, (int)(cx + r));
            for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(h - 1, (int)(cy + r)); y++)
            {
                double down = (y - cy) * (y - cy), reach = (r * r) - down;
                var row = Row(y);
                if (row.IsEmpty || reach < 0)
                {
                    continue;
                }

                // The disc's run in this row: near its two ends by the square root, then to the cell by the disc's own test.
                double across = Math.Sqrt(reach);
                int first = Math.Max(left, (int)Math.Ceiling(cx - across) - 1), last = Math.Min(right, (int)Math.Floor(cx + across) + 1);
                while (first <= last && ((first - cx) * (first - cx)) + down > r * r)
                {
                    first++;
                }

                while (last >= first && ((last - cx) * (last - cx)) + down > r * r)
                {
                    last--;
                }

                int a = starts[y] + Before(row, first), b = starts[y] + Before(row, last + 1);
                if (b > a)
                {
                    sx += totals[b] - totals[a];
                    sy += (long)y * (b - a);
                    n += b - a;
                }
            }

            return n == 0 ? (cx, cy, 0) : ((double)sx / n, (double)sy / n, n);
        }

        /// <summary>How many of a row's set cells lie before <paramref name="x"/>.</summary>
        private static int Before(ReadOnlySpan<int> row, int x)
        {
            int at = row.BinarySearch(x);
            return at < 0 ? ~at : at;
        }
    }

    /// <summary>The disc's fill, the sectors of eight its specks reach (each holding a fortieth of them, and at least two cells), and their elongation.</summary>
    private static SpeckCluster Judge(byte[] keep, int w, int h, double cx, double cy, double r)
    {
        var sectors = new int[8];
        double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
        int n = 0, area = 0;
        for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(h - 1, (int)(cy + r)); y++)
        {
            // The disc's run in this row, from its two ends; every cell between them is in the disc.
            double dy = y - cy;
            int left = Math.Max(0, (int)(cx - r)), right = Math.Min(w - 1, (int)(cx + r));
            while (left <= right && ((left - cx) * (left - cx)) + (dy * dy) > r * r)
            {
                left++;
            }

            while (right >= left && ((right - cx) * (right - cx)) + (dy * dy) > r * r)
            {
                right--;
            }

            area += right - left + 1;
            for (int x = NextSet(keep, y * w, left, right); x <= right; x = NextSet(keep, y * w, x + 1, right))
            {
                double dx = x - cx;
                n++;
                sx += dx;
                sy += dy;
                sxx += dx * dx;
                syy += dy * dy;
                sxy += dx * dy;
                sectors[(int)Math.Floor((Math.Atan2(dy, dx) + Math.PI) / (Math.PI / 4)) & 7]++;
            }
        }

        if (n == 0)
        {
            return new SpeckCluster(cx, cy, 0, 0, double.PositiveInfinity);
        }

        double mx = sx / n, my = sy / n;
        double vxx = (sxx / n) - (mx * mx), vyy = (syy / n) - (my * my), vxy = (sxy / n) - (mx * my);
        double tr = vxx + vyy, det = (vxx * vyy) - (vxy * vxy), spread = Math.Sqrt(Math.Max(0, (tr * tr / 4) - det));
        double l1 = (tr / 2) + spread, l2 = Math.Max(1e-9, (tr / 2) - spread);
        return new SpeckCluster(cx, cy, (double)n / area, sectors.Count(c => c >= Math.Max(2, n / 40)), Math.Sqrt(l1 / l2));
    }
}
