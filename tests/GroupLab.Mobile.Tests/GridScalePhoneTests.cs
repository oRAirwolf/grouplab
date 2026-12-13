using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Registration;
using GroupLab.Tests.Support;
using Cv2 = OpenCvSharp.Cv2;
using Mat = OpenCvSharp.Mat;
using MatType = OpenCvSharp.MatType;
using Point = OpenCvSharp.Point;
using Point2f = OpenCvSharp.Point2f;
using Scalar = OpenCvSharp.Scalar;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Alan's queue of 2026-12-13 item 1: store-bought targets made easier. On Mark it by hand the scale can come from a printed grid, two
/// crossings set, how many squares apart and one square's size typed; and a photo of the common store grid targets, the Redfield style
/// sight-in Champion sells among them, goes straight to "Which target is this?" with Mark it by hand first and no red check before it.
/// </summary>
public class GridScalePhoneTests
{
    private static TestPhone Started()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        return (TestPhone)Phone.Platform!;
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    [AvaloniaFact]
    public void APrintedGridSetsTheScaleFromTheSquaresApart()
    {
        var phone = Started();
        string picture = Path.Combine(phone.CacheFolder, $"grid-scale-{Guid.NewGuid():N}.png");
        using (var image = new Mat(1100, 850, MatType.CV_8UC3, new Scalar(245, 245, 245)))
        {
            for (int i = 0; i <= 8; i++)
            {
                Cv2.Line(image, new Point(25 + (i * 100), 100), new Point(25 + (i * 100), 900), new Scalar(40, 40, 40), 2);
                Cv2.Line(image, new Point(25, 100 + (i * 100)), new Point(825, 100 + (i * 100)), new Scalar(40, 40, 40), 2);
            }

            Cv2.ImWrite(picture, image);
        }

        try
        {
            var page = new MarkingAPage(picture, null, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, _ => { }, () => { });
            var window = new Window { Width = 412, Height = 915, Content = page };
            window.Show();
            Settle();
            var grid = page.GetLogicalDescendants().OfType<Button>().Single(b => AutomationProperties.GetAutomationId(b) == "marking-grid");
            Assert.True(grid.IsVisible);
            page.UseGrid(true);
            Settle();
            var words = page.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains(GridScale.Says, words);

            // Two crossings four squares apart along one line; a count that is not whole is refused and the scale step stays.
            page.SetAt(new PointD(225, 500));
            page.SetAt(new PointD(625, 500));
            Settle();
            var boxes = page.GetLogicalDescendants().OfType<TextBox>().Where(b => AutomationProperties.GetAutomationId(b) is "marking-grid-squares" or "marking-grid-size").ToList();
            Assert.Equal(2, boxes.Count);
            Assert.All(boxes, b => Assert.True(b.IsVisible));
            page.TypeGrid("3.5", "1");
            page.Next();
            Settle();
            Assert.Null(page.State.Scale);
            Assert.Contains(GridScale.Needs, page.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));

            page.TypeGrid("4", "1");
            page.Next();
            Settle();
            var scale = Assert.IsType<LengthReference>(page.State.Scale);
            Assert.Equal(4, scale.Inches, 9);
            Assert.Equal(400, Math.Sqrt(Math.Pow(scale.B.X - scale.A.X, 2) + Math.Pow(scale.B.Y - scale.A.Y, 2)), 0);
            // Past the scale the grid choice and its boxes are gone.
            Assert.False(grid.IsVisible);
            Assert.All(boxes, b => Assert.False(b.IsVisible));
            window.Close();
        }
        finally
        {
            File.Delete(picture);
        }
    }

    /// <summary>The common store grid targets, drawn as a phone photographs them: on a table, a little off square, a shadow across one side.</summary>
    public static TheoryData<string> StoreGrids => new() { "redfield", "redfield-five", "champion-grid", "square-bulls" };

    [AvaloniaTheory]
    [MemberData(nameof(StoreGrids))]
    public void ACommonStoreGridTargetGoesStraightToWhichTargetIsThis(string kind)
    {
        var phone = Started();
        string picture = Path.Combine(phone.CacheFolder, $"store-{kind}-{Guid.NewGuid():N}.png");
        StoreGrid(kind, picture);
        try
        {
            var setup = new ShotSetup(Calibre.Of(0.308), 9000);
            var result = PhoneAnalysis.Run(picture, setup, UnitSettings.Imperial, null, CancellationToken.None);
            Assert.True(result.Opening is OpeningOutcome.NotGroupLab or OpeningOutcome.StoreTarget, $"{kind}: {result.Opening}");
            Assert.Null(result.Check);

            var window = new Window { Width = 390, Height = 844, FontSize = 16 };
            var view = new ResultView(result, setup, UnitSettings.Imperial, () => { });
            window.Content = view;
            window.Show();
            Settle();
            if (result.Opening == OpeningOutcome.NotGroupLab)
            {
                Assert.Contains(OpeningWords.WhichTitle, view.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
                var named = view.GetLogicalDescendants().OfType<Button>().Select(b => AutomationProperties.GetAutomationId(b)).Where(id => id?.StartsWith("which-target-", StringComparison.Ordinal) == true).ToList();
                Assert.Equal("which-target-by-hand", named.First());
            }

            window.Close();
        }
        finally
        {
            File.Delete(picture);
        }
    }

    /// <summary>Draws a store grid target at 120 pixels an inch on letter paper, then photographs it.</summary>
    internal static void StoreGrid(string kind, string path)
    {
        const int Ppi = 120;
        int w = (int)(8.5 * Ppi), h = 11 * Ppi;
        using var sheet = new Mat(h, w, MatType.CV_8UC3, new Scalar(242, 244, 244));
        var ink = new Scalar(45, 45, 45);
        var red = new Scalar(40, 50, 205);
        int left = (w - (8 * Ppi)) / 2, top = (int)(1.5 * Ppi);
        bool fine = kind == "champion-grid";
        for (int i = 0; i <= (fine ? 32 : 8); i++)
        {
            int at = fine ? i * Ppi / 4 : i * Ppi;
            int thick = !fine || i % 4 == 0 ? 2 : 1;
            var colour = !fine || i % 4 == 0 ? ink : new Scalar(150, 150, 150);
            Cv2.Line(sheet, new Point(left + at, top), new Point(left + at, top + (8 * Ppi)), colour, thick);
            Cv2.Line(sheet, new Point(left, top + at), new Point(left + (8 * Ppi), top + at), colour, thick);
        }

        int cx = left + (4 * Ppi), cy = top + (4 * Ppi);
        void Diamond(int x, int y, int half)
        {
            var points = new[] { new Point(x, y - half), new Point(x + half, y), new Point(x, y + half), new Point(x - half, y) };
            Cv2.Polylines(sheet, new[] { points }, true, red, Ppi / 6);
            Cv2.Rectangle(sheet, new Point(x - (Ppi / 4), y - (Ppi / 4)), new Point(x + (Ppi / 4), y + (Ppi / 4)), ink, -1);
        }

        switch (kind)
        {
            case "redfield":
                Diamond(cx, cy, 2 * Ppi);
                break;
            case "redfield-five":
                Diamond(cx, cy, Ppi);
                foreach (int dx in new[] { -2, 2 })
                {
                    foreach (int dy in new[] { -2, 2 })
                    {
                        Diamond(cx + (dx * Ppi), cy + (dy * Ppi), Ppi * 3 / 4);
                    }
                }

                break;
            case "champion-grid":
                Cv2.Rectangle(sheet, new Point(cx - (Ppi / 2), cy - (Ppi / 2)), new Point(cx + (Ppi / 2), cy + (Ppi / 2)), red, -1);
                for (int i = 1; i <= 8; i++)
                {
                    Cv2.PutText(sheet, i.ToString(System.Globalization.CultureInfo.InvariantCulture), new Point(left + (i * Ppi) - 20, top - 12), OpenCvSharp.HersheyFonts.HersheySimplex, 0.7, ink, 2);
                    Cv2.PutText(sheet, i.ToString(System.Globalization.CultureInfo.InvariantCulture), new Point(left - 30, top + (i * Ppi) - 10), OpenCvSharp.HersheyFonts.HersheySimplex, 0.7, ink, 2);
                }

                break;
            default:
                // Five solid squares with a white cross in each, the sight-in squares sold in packs.
                foreach (var (x, y) in new[] { (cx, cy), (cx - (2 * Ppi), cy - (2 * Ppi)), (cx + (2 * Ppi), cy - (2 * Ppi)), (cx - (2 * Ppi), cy + (2 * Ppi)), (cx + (2 * Ppi), cy + (2 * Ppi)) })
                {
                    Cv2.Rectangle(sheet, new Point(x - (Ppi * 3 / 4), y - (Ppi * 3 / 4)), new Point(x + (Ppi * 3 / 4), y + (Ppi * 3 / 4)), ink, -1);
                    Cv2.Line(sheet, new Point(x - (Ppi * 3 / 4), y), new Point(x + (Ppi * 3 / 4), y), new Scalar(242, 244, 244), 3);
                    Cv2.Line(sheet, new Point(x, y - (Ppi * 3 / 4)), new Point(x, y + (Ppi * 3 / 4)), new Scalar(242, 244, 244), 3);
                }

                break;
        }

        // A few holes, and the maker's words along the foot.
        foreach (var (x, y) in new[] { (cx + 30, cy - 50), (cx + 55, cy - 20), (cx + 10, cy - 70) })
        {
            Cv2.Circle(sheet, new Point(x, y), 4, new Scalar(15, 15, 15), -1);
        }

        Cv2.PutText(sheet, "SIGHT-IN TARGET  1 INCH GRID", new Point(left, h - (Ppi / 2)), OpenCvSharp.HersheyFonts.HersheySimplex, 1.0, ink, 2);

        // On a wooden table, a little off square, and a shadow over the right side.
        using var photo = new Mat(1700, 1300, MatType.CV_8UC3, new Scalar(60, 100, 140));
        var from = new[] { new Point2f(0, 0), new Point2f(w, 0), new Point2f(w, h), new Point2f(0, h) };
        var to = new[] { new Point2f(170, 160), new Point2f(1130, 120), new Point2f(1170, 1560), new Point2f(130, 1590) };
        using var warp = Cv2.GetPerspectiveTransform(from, to);
        Cv2.WarpPerspective(sheet, photo, warp, photo.Size(), OpenCvSharp.InterpolationFlags.Linear, OpenCvSharp.BorderTypes.Transparent);
        using var shadow = new Mat(photo.Size(), MatType.CV_8UC3, new Scalar(0, 0, 0));
        Cv2.Rectangle(shadow, new Point(900, 0), new Point(1300, 1700), new Scalar(50, 50, 50), -1);
        Cv2.Subtract(photo, shadow, photo);
        Cv2.GaussianBlur(photo, photo, new OpenCvSharp.Size(3, 3), 0);
        Cv2.ImWrite(path, photo);
    }
}
