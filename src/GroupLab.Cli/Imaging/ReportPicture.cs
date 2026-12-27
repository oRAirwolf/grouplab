using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Reporting;
using OpenCvSharp;

namespace GroupLab.Cli.Imaging;

/// <summary>
/// What the report's picture marks (entry 535 section 2): the marking, what the sheet prints round each bull, and the size of the picture the
/// marking was measured on where it is not the file's own.
/// </summary>
public sealed record ReportMarks(MarkingState State, BullPrint Print, double FrameWidth = 0, double FrameHeight = 0);

/// <summary>
/// The picture on the one-page report, NOTES-FROM-PLANNING.md entry 280 section 2 (board Report): the stored pixels turned as the marking's
/// view turns them, no longer than <c>longest</c> pixels on a side, and encoded again as a JPEG, so nothing the original file carried, its
/// location above all, goes onto the page. The desktop and the phone both make it here.
/// </summary>
public static class ReportPicture
{
    /// <summary>The picture as a JPEG for the page, or null where it cannot be read.</summary>
    public static DocumentImage? From(string path, int quarterTurns, int longest = 1600, ReportMarks? marks = null)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var image = Read(path, ImreadModes.Color);
        if (image is null || image.Empty())
        {
            return null;
        }

        double k = Math.Min(1, (double)longest / Math.Max(image.Width, image.Height));
        using var scaled = k < 1 ? image.Resize(new Size(Math.Max(1, (int)Math.Round(image.Width * k)), Math.Max(1, (int)Math.Round(image.Height * k))), 0, 0, InterpolationFlags.Area) : image.Clone();
        using var turned = new Mat();
        switch (((quarterTurns % 4) + 4) % 4)
        {
            case 1:
                Cv2.Rotate(scaled, turned, RotateFlags.Rotate90Clockwise);
                break;
            case 2:
                Cv2.Rotate(scaled, turned, RotateFlags.Rotate180);
                break;
            case 3:
                Cv2.Rotate(scaled, turned, RotateFlags.Rotate90Counterclockwise);
                break;
            default:
                scaled.CopyTo(turned);
                break;
        }

        if (marks is not null)
        {
            Draw(turned, marks, quarterTurns, image.Width, image.Height);
        }

        Cv2.ImEncode(".jpg", turned, out byte[] jpeg, new ImageEncodingParam(ImwriteFlags.JpegQuality, 85));
        return new DocumentImage(jpeg, turned.Width, turned.Height);
    }

    /// <summary>
    /// Entry 535 section 2: a sighter bull faded, dashed and tagged with its holes gray, and the holes of a bull marked by hand blue with its tag,
    /// as on the result. The other holes stay bare, as the report's picture has always shown them.
    /// </summary>
    private static void Draw(Mat picture, ReportMarks marks, int quarterTurns, int width, int height)
    {
        var state = marks.State;
        double frameWidth = marks.FrameWidth > 0 ? marks.FrameWidth : width, frameHeight = marks.FrameHeight > 0 ? marks.FrameHeight : height;
        double k = picture.Width / ViewRotation.DisplaySize(quarterTurns, frameWidth, frameHeight).Width;
        double unit = Math.Max(picture.Width, picture.Height) / 640.0;
        PointD View(PointD stored)
        {
            var shown = ViewRotation.ToDisplay(stored, quarterTurns, frameWidth, frameHeight);
            return new PointD(shown.X * k, shown.Y * k);
        }

        double Radius(MarkedShot shot) => HoleSize.HoleDiameterInches(state) is { } inches && state.Scale is { } scale
            ? Math.Max(4 * unit, inches / 2 * HoleSize.PixelsPerInch(scale, shot.Image) * k) : 7 * unit;
        const double textScale = 0.34;
        const HersheyFonts font = HersheyFonts.HersheyDuplex;
        int stroke = Math.Max(1, (int)Math.Round(unit)), heavy = Math.Max(2, (int)Math.Round(2 * unit)), edge = heavy + (2 * stroke);
        Size Words(string word) => Cv2.GetTextSize(word, font, textScale * unit, stroke, out _);
        var shots = state.Shots.Where(s => s.IsShot).ToList();
        var looks = BullLooks.Place(state, marks.Print, View, w => (Words(w).Width + (14 * unit), Words(w).Height + (6 * unit)),
            [.. shots.Select(s => new TagHole(s.Id, View(s.Image), Radius(s) + edge, s.Bull, 0, 0))], leastRing: MarkTags.LeastRing * unit);
        static Point At(PointD p) => new((int)Math.Round(p.X), (int)Math.Round(p.Y));
        Scalar Ink(BullLook look) => look == BullLook.Sighter ? SighterInk : ByHandInk;
        foreach (var bull in looks.Where(l => l.Look == BullLook.Sighter))
        {
            int ring = (int)Math.Round(bull.Ring);
            using var faded = picture.Clone();
            Cv2.Circle(faded, At(bull.At), ring, PaperInk, -1, LineTypes.AntiAlias);
            Cv2.AddWeighted(faded, 0.5, picture, 0.5, 0, picture);
            Cv2.Circle(picture, At(bull.At), ring, PaperInk, edge, LineTypes.AntiAlias);
            // A dash three strokes long and a gap of two, and one more because the ends are round.
            int dashes = Math.Max(8, (int)(2 * Math.PI * ring / (6.0 * heavy)));
            for (int i = 0; i < dashes; i++)
            {
                double degrees = 360.0 * i / dashes, middle = (degrees + (90.0 / dashes)) * Math.PI / 180;
                var on = new PointD(bull.At.X + (ring * Math.Cos(middle)), bull.At.Y + (ring * Math.Sin(middle)));
                if (shots.Any(s => Math.Sqrt(Math.Pow(View(s.Image).X - on.X, 2) + Math.Pow(View(s.Image).Y - on.Y, 2)) < Radius(s) + heavy))
                {
                    // No dash crosses a hole.
                    continue;
                }

                Cv2.Ellipse(picture, At(bull.At), new Size(ring, ring), 0, degrees, degrees + (180.0 / dashes), SighterInk, heavy, LineTypes.AntiAlias);
            }
        }

        foreach (var shot in shots)
        {
            if (BullLooks.Of(state, shot) is var look and not BullLook.Found)
            {
                int radius = (int)Math.Round(Radius(shot));
                Cv2.Circle(picture, At(View(shot.Image)), radius, PaperInk, edge, LineTypes.AntiAlias);
                Cv2.Circle(picture, At(View(shot.Image)), radius, Ink(look), heavy, LineTypes.AntiAlias);
            }
        }

        foreach (var bull in looks)
        {
            double round = bull.Tag.Height / 2;
            Cv2.Rectangle(picture, At(new PointD(bull.Tag.X + round, bull.Tag.Y)), At(new PointD(bull.Tag.Right - round, bull.Tag.Bottom)), Ink(bull.Look), -1, LineTypes.AntiAlias);
            Cv2.Circle(picture, At(new PointD(bull.Tag.X + round, bull.Tag.Centre.Y)), (int)Math.Round(round), Ink(bull.Look), -1, LineTypes.AntiAlias);
            Cv2.Circle(picture, At(new PointD(bull.Tag.Right - round, bull.Tag.Centre.Y)), (int)Math.Round(round), Ink(bull.Look), -1, LineTypes.AntiAlias);
            Cv2.PutText(picture, bull.Word, At(new PointD(bull.Tag.X + (7 * unit), bull.Tag.Bottom - (3 * unit))), font, textScale * unit, Scalar.White, stroke, LineTypes.AntiAlias);
        }
    }

    /// <summary>A color blue first, as OpenCV keeps them.</summary>
    private static Scalar Bgr(int rgb) => new(rgb & 0xff, (rgb >> 8) & 0xff, (rgb >> 16) & 0xff);

    private static readonly Scalar SighterInk = Bgr(BullLooks.SighterRgb);

    private static readonly Scalar ByHandInk = Bgr(BullLooks.ByHandRgb);

    private static readonly Scalar PaperInk = Bgr(0xf2f1ec);

    /// <summary>The picture decoded through the loader, so a HEIC is read as the JPEG it became (suggestion 74); null where it cannot be.</summary>
    private static Mat? Read(string path, ImreadModes mode)
    {
        try
        {
            return Cv2.ImDecode(ImageLoader.Checked(path), mode | ImreadModes.IgnoreOrientation);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or OpenCVException)
        {
            return null;
        }
    }
}
