using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.Core.Marking;
using GroupLab.Core.Registration;
using Mat = OpenCvSharp.Mat;
using MatType = OpenCvSharp.MatType;
using Scalar = OpenCvSharp.Scalar;
using Cv2 = OpenCvSharp.Cv2;
using Point = OpenCvSharp.Point;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 356 on the phone: a picture with no GroupLab marks asks "Which target is this?" as a sheet in the middle of
/// the screen, calmly, marking it by hand first; dismissing it leaves the choices that were behind it.
/// </summary>
public class ProblemSheetTests
{
    private static readonly TestPhone ThePhone = new();

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    [AvaloniaFact]
    public void APictureWithNoGroupLabMarksAsksWhichTargetItIs()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        string copy = Path.Combine(ThePhone.CacheFolder, "plain-356.png");
        using (var image = new Mat(1200, 900, MatType.CV_8UC3, new Scalar(235, 235, 235)))
        {
            Cv2.Circle(image, new Point(450, 600), 300, new Scalar(30, 30, 30), -1);
            Cv2.ImWrite(copy, image);
        }

        var setup = new ShotSetup(Calibre.Of(0.308), 3600);
        var result = PhoneAnalysis.Run(copy, setup, UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Equal(OpeningOutcome.NotGroupLab, result.Opening);
        Assert.Equal(OpeningWords.WhichSays, result.Failure);
        // A Discord post, 2026-12-12: no red "Retake" in front of it, since there are no markers to score and taking it again changes nothing.
        Assert.Null(result.Check);

        var window = new Avalonia.Controls.Window { Width = 390, Height = 844, FontSize = 16 };
        var view = new ResultView(result, setup, UnitSettings.Imperial, () => { });
        window.Content = view;
        window.Show();
        Settle();
        var texts = view.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.Contains(OpeningWords.WhichTitle, texts);
        var named = view.GetLogicalDescendants().OfType<Button>().Select(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b)).ToList();
        Assert.Contains("which-target-by-hand", named);
        Assert.Contains("which-target-store", named);
        Assert.Contains("which-target-grouplab", named);

        // Dismissed, the choices behind it are there: mark by hand and the sheets by name.
        var dismiss = view.GetLogicalDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetName(b) == OpeningWords.Dismiss);
        dismiss.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
        Assert.DoesNotContain(OpeningWords.WhichTitle, view.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
        Assert.Contains(view.GetLogicalDescendants().OfType<Button>(), b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "result-mark-by-hand");
        window.Close();
    }

    /// <summary>
    /// A Discord post, 2026-12-12: a store-bought sight-in grid photographed on a table, four groups circled in ink and none on a bull, came
    /// back as a GroupLab photo to take again. A printed grid with no GroupLab codes or markers is not one: no red card, and "Which target is
    /// this?" with marking it by hand first.
    /// </summary>
    [AvaloniaFact]
    public void APrintedGridTargetOnATableIsNotTakenForAGroupLabSheet()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        string copy = Path.Combine(ThePhone.CacheFolder, $"grid-table-{Guid.NewGuid():N}.png");
        using (var image = new Mat(1600, 1200, MatType.CV_8UC3, new Scalar(70, 110, 150)))
        {
            // The sheet a little off square on a wooden table, an inch grid of thick and thin lines, small filled squares at its corners as
            // sight-in grids print them, four groups circled in ink, and a shadow across one side.
            Cv2.FillConvexPoly(image, new[] { new Point(140, 180), new Point(1080, 150), new Point(1100, 1420), new Point(120, 1450) }, new Scalar(245, 245, 240));
            for (int i = 0; i <= 16; i++)
            {
                int t = i % 4 == 0 ? 5 : 2;
                Cv2.Line(image, new Point(200 + (i * 50), 230), new Point(200 + (i * 50), 1380), new Scalar(60, 60, 60), t);
                Cv2.Line(image, new Point(200, 230 + (i * 72)), new Point(1000, 230 + (i * 72)), new Scalar(60, 60, 60), t);
            }

            foreach (var (x, y) in new[] { (200, 230), (1000, 230), (200, 1380), (1000, 1380) })
            {
                Cv2.Rectangle(image, new Point(x - 30, y - 30), new Point(x + 30, y + 30), new Scalar(20, 20, 20), -1);
                Cv2.Rectangle(image, new Point(x - 20, y - 20), new Point(x + 20, y + 20), new Scalar(245, 245, 240), -1);
                Cv2.Rectangle(image, new Point(x - 10, y - 10), new Point(x + 10, y + 10), new Scalar(20, 20, 20), -1);
            }

            foreach (var (x, y) in new[] { (380, 420), (820, 450), (400, 1100), (800, 1150) })
            {
                Cv2.Circle(image, new Point(x, y), 60, new Scalar(160, 40, 40), 3);
                for (int k = 0; k < 3; k++)
                {
                    Cv2.Circle(image, new Point(x - 20 + (k * 18), y - 10 + (k * 9)), 7, new Scalar(15, 15, 15), -1);
                }
            }

            using var shadow = new Mat(image.Size(), MatType.CV_8UC3, new Scalar(0, 0, 0));
            Cv2.Rectangle(shadow, new Point(800, 0), new Point(1200, 1600), new Scalar(60, 60, 60), -1);
            Cv2.Subtract(image, shadow, image);
            Cv2.ImWrite(copy, image);
        }

        var setup = new ShotSetup(Calibre.Of(0.308), 3600);
        var result = PhoneAnalysis.Run(copy, setup, UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Equal(OpeningOutcome.NotGroupLab, result.Opening);
        Assert.Null(result.Check);
    }

    /// <summary>
    /// Board "B, final candidate, on a phone": a GroupLab sheet whose codes would not read, stacked, Choose the sheet first; "Store-bought or
    /// hand-drawn" is remembered for the picture and counted, and the same picture is asked about calmly from then on.
    /// </summary>
    [AvaloniaFact]
    public void ASheetWhoseCodesWouldNotReadSaysSoAndNotOursIsRemembered()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        var definition = GroupLab.Core.Gltd.Json.GltdJsonReader.ReadFile(Repo.PathTo("targets", "GL-RF25-LTR.gltd.json")).Definition!;
        var page = GroupLab.Core.Rendering.SceneBuilder.Build(definition).Pages[0];
        var codeless = page with { Items = [.. page.Items.Where(i => i.Layer != GroupLab.Core.Rendering.SceneLayer.Codes)] };
        var render = GroupLab.Core.Rendering.SceneRasterizer.Rasterize(codeless, 200);
        string copy = Path.Combine(ThePhone.CacheFolder, $"codeless-356-{Guid.NewGuid():N}.png");
        using (var mat = Mat.FromPixelData(render.Height, render.Width, MatType.CV_8UC1, render.Pixels))
        {
            Cv2.ImWrite(copy, mat);
        }

        var setup = new ShotSetup(Calibre.Of(0.308), 3600);
        var result = PhoneAnalysis.Run(copy, setup, UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Equal(OpeningOutcome.LooksLikeGroupLab, result.Opening);
        Assert.False(result.Check!.CanMeasure);

        // Alan, 2026-12-12: the Retake card offers Mark it by hand itself, with where the scale comes from.
        bool byHand = false;
        var card = new FeedbackView(result.Check, null, () => { }, () => { }, byHand: () => byHand = true);
        var cardWindow = new Avalonia.Controls.Window { Width = 390, Height = 844, FontSize = 16, Content = card };
        cardWindow.Show();
        Settle();
        Assert.Contains(OpeningWords.ByHandOnRetake.Says, card.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
        card.GetLogicalDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "feedback-by-hand")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(byHand);
        cardWindow.Close();

        var window = new Avalonia.Controls.Window { Width = 390, Height = 844, FontSize = 16 };
        var view = new ResultView(result, setup, UnitSettings.Imperial, () => { });
        window.Content = view;
        window.Show();
        Settle();
        Assert.Contains(OpeningWords.CodesTitle, view.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
        var ids = view.GetLogicalDescendants().OfType<Button>().Select(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b)).ToList();
        Assert.Equal(["problem-choose-sheet", "problem-take-again", "problem-read-harder", "problem-not-grouplab", "problem-more-choices"], ids.Where(i => i?.StartsWith("problem-", StringComparison.Ordinal) == true));

        int before = Phone.Settings.LoadNotGroupLabCount();
        view.GetLogicalDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "problem-not-grouplab")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
        Assert.Contains(OpeningWords.WhichTitle, view.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
        Assert.Equal(before + 1, Phone.Settings.LoadNotGroupLabCount());
        window.Close();

        var again = PhoneAnalysis.Run(copy, setup, UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Equal(OpeningOutcome.NotGroupLab, again.Opening);
        Assert.Null(again.Check);
    }
}
