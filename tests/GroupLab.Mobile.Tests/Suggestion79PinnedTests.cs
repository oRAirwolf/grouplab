using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Suggestion 79 (Alan's yes, 2026-12-10): on the phone the buttons that finish a page stay at the bottom of the screen, outside the part
/// that scrolls, so Done is never below the fold: Undo and Done on Fix holes, Undo and Next on marking by hand, and Done on How did you
/// shoot this sheet. The Capture and Result switch is left as it is.
/// </summary>
public class Suggestion79PinnedTests
{
    /// <summary>A short phone, the fold's halves, and the fold on its side.</summary>
    private static readonly (double Width, double Height)[] Sizes = [(360, 640), .. Entry480FoldTests.Duo];

    private static string Words(Button b) => b.Content as string ?? (b.Content as TextBlock)?.Text ?? AutomationProperties.GetName(b) ?? "";

    private static void Press(Control within, Func<Button, bool> which)
    {
        within.GetVisualDescendants().OfType<Button>().First(which).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Each button is whole on the screen at every size, and none is inside the part that scrolls.</summary>
    private static void HeldAtTheFoot(Window window, Control page, string what, Func<Button, bool> finishing, int count)
    {
        foreach (var size in Sizes)
        {
            Entry480FoldTests.Fold(window, size);
            var buttons = page.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && finishing(b)).ToList();
            Assert.True(buttons.Count == count, $"{what} at {size}: {buttons.Count} finishing buttons, not {count}");
            foreach (var button in buttons)
            {
                Assert.False(button.GetVisualAncestors().OfType<ScrollViewer>().Any(), $"{what} at {size}: {Words(button)} scrolls with the page");
                var top = button.TranslatePoint(new Point(0, 0), window)!.Value;
                Assert.True(top.Y >= 0 && top.Y + button.Bounds.Height <= window.Bounds.Height + 0.5,
                    $"{what} at {size}: {Words(button)} at {top.Y:0}, {button.Bounds.Height:0} high, is off a screen {window.Bounds.Height:0} high");
            }
        }
    }

    [AvaloniaFact]
    public void FixHolesKeepsUndoAndDoneAtTheBottom()
    {
        var window = Entry480FoldTests.Started();
        try
        {
            var view = new ResultView(Entry480FoldTests.Sample(), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
            window.Content = view;
            Dispatcher.UIThread.RunJobs();
            Press(view, b => Words(b) == "Fix holes");
            var page = view.GetVisualDescendants().OfType<FixHolesPage>().Single();
            HeldAtTheFoot(window, page, "Fix holes", b => AutomationProperties.GetAutomationId(b) is "fix-undo" or "fix-done", 2);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void HowYouShotThisSheetKeepsDoneAtTheBottom()
    {
        var window = Entry480FoldTests.Started();
        try
        {
            var view = new ResultView(Entry480FoldTests.Sample(), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
            window.Content = view;
            Dispatcher.UIThread.RunJobs();
            Press(view, b => Words(b).StartsWith("How you shot this sheet", StringComparison.Ordinal));
            var page = view.GetVisualDescendants().OfType<BullsPage>().Single();
            HeldAtTheFoot(window, page, "How you shot this sheet", b => AutomationProperties.GetAutomationId(b) == "bulls-done", 1);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void MarkingByHandKeepsUndoAndNextAtTheBottom()
    {
        var window = Entry480FoldTests.Started();
        string picture = Path.Combine(Phone.Platform!.CacheFolder, $"suggestion79-{Guid.NewGuid():N}.png");
        using (var blank = new OpenCvSharp.Mat(2200, 1700, OpenCvSharp.MatType.CV_8UC3, OpenCvSharp.Scalar.White))
        {
            OpenCvSharp.Cv2.ImWrite(picture, blank);
        }

        try
        {
            var page = new MarkingAPage(picture, null, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, _ => { }, () => { });
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            var foot = page.GetVisualDescendants().OfType<Border>().Single(b => AutomationProperties.GetAutomationId(b) == "pinned-foot");
            HeldAtTheFoot(window, page, "Marking by hand", b => b.GetVisualAncestors().Contains(foot), 2);
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), b => b.GetVisualAncestors().Contains(foot) && Words(b) == "Undo");
        }
        finally
        {
            window.Close();
            File.Delete(picture);
        }
    }
}
