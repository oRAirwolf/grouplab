using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;

namespace GroupLab.App.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 407 section 1 on the desktop: a click on a bull chooses it, a click on a hole then gives it to that bull or takes it
/// away, Escape ends it, and the switch hiding the lines is remembered.
/// </summary>
public class BullChoosingTests
{
    private static void Click(MainWindow window, Point onCanvas)
    {
        var at = window.Canvas.TranslatePoint(onCanvas, window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Drawn(MainWindow window)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Assert.NotNull(window.CaptureRenderedFrame());
    }

    [AvaloniaFact]
    public void ClickingABullChoosesItAndClickingAnotherBullsHoleGivesItThatHole()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            var canvas = window.Canvas;
            canvas.Tool = MarkingTool.Pan;
            canvas.FitToView();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            var state = window.Session.State;
            var first = state.Bulls.First(b => b.Scoring);
            var hole = state.Shots.First(s => s.IsShot && s.Bull is { } b && b != first.Index);

            // The bull's own center, where every one of its lines starts, nearer it than its hole.
            Click(window, canvas.ToControl(first.Image));
            Assert.Equal(first.Index, canvas.PickingBull);
            Assert.StartsWith($"Bull {first.Label} chosen.", window.BullLinesText[0], StringComparison.Ordinal);

            Click(window, canvas.ToControl(hole.Image));
            Assert.Equal(first.Index, window.Session.State.Find(hole.Id)!.Bull);
            Assert.True(window.Session.State.Find(hole.Id)!.BullChosen);
            Assert.Contains(window.BullLinesText, t => t.Contains(first.Label + " has ", StringComparison.Ordinal));

            // A second click on the same hole takes it away again, and Escape ends the choosing.
            Click(window, canvas.ToControl(hole.Image));
            Assert.NotEqual(first.Index, window.Session.State.Find(hole.Id)!.Bull);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(canvas.PickingBull);
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }

    /// <summary>Entry 532 section 3 on the computer: a chosen bull marked by hand, and bulls set aside as sighters and counted again.</summary>
    [AvaloniaFact]
    public void AChosenBullIsMarkedByHandAndBullsAreSetAsideAsSighters()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            var bulls = window.Session.State.Bulls.Where(b => b.Scoring && window.Session.State.Shots.Any(s => s.IsShot && s.Bull == b.Index)).ToList();
            int shots = window.Session.State.Shots.Count(s => s.IsShot);
            window.Canvas.Pick(bulls[0].Index);
            window.MarkChosenByHand();
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.Session.State.Shots, s => s.Bull == bulls[0].Index);
            Assert.Equal(MarkingTool.Impact, window.Canvas.Tool);
            // Entry 535 section 2: tagged under the bull, and the key says what the blue is.
            Drawn(window);
            Assert.Equal((bulls[0].Index, "By hand"), Assert.Single(window.Canvas.LastLooks, l => l.Look == BullLook.ByHand) is var hand ? (hand.Index, hand.Word) : default);
            // The sheet's own printed sighters look as one set aside does.
            Assert.Equal(window.Session.State.Bulls.Count(b => !b.Scoring), window.Canvas.LastLooks.Count(l => l.Look == BullLook.Sighter));
            Assert.EndsWith("Blue: the holes of a bull marked by hand.", window.LooksKeyText, StringComparison.Ordinal);
            window.Session.Undo();
            Assert.Equal(shots, window.Session.State.Shots.Count(s => s.IsShot));

            window.ChooseLoadLayout(LoadLayout.PickBulls);
            window.ChooseBulls([bulls[1].Index]);
            window.SetChosenAside(true);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.Session.State.Bulls.First(b => b.Index == bulls[1].Index).SetAside);
            Assert.StartsWith("Set aside as a sighter", window.SightersText, StringComparison.Ordinal);
            Drawn(window);
            var aside = Assert.Single(window.Canvas.LastLooks, l => l.Index == bulls[1].Index);
            Assert.Equal(BullLook.Sighter, aside.Look);
            Assert.All(window.Canvas.LastTags!.Value.Holes, h => Assert.False(aside.Tag.Overlaps(h.At, h.Radius)));
            Assert.All(window.Canvas.LastTags!.Value.Layout.Bulls, b => Assert.False(aside.Tag.Overlaps(b.Box)));
            Assert.Contains("Gray: sighters", window.LooksKeyText, StringComparison.Ordinal);
            Assert.Contains("Gray: sighters", window.BuildOnePageReport().PictureKey, StringComparison.Ordinal);
            window.ChooseBulls([bulls[1].Index]);
            window.SetChosenAside(false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("", window.SightersText);
        }
        finally
        {
            window.Close();
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }

    [AvaloniaFact]
    public void TheLinesSwitchIsOnAtFirstAndRemembered()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            Assert.True(window.LinesShown);
            Assert.True(window.Canvas.LinesToBulls);
            window.LinesShown = false;
            Assert.False(window.Canvas.LinesToBulls);
            Assert.False(window.Settings.LoadLinesToBulls());
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }

    [AvaloniaFact]
    public void NextUnsureHoleSaysWhyOrThatThereAreNone()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            int unsure = BullLines.Unsure(window.Session.State).Count;
            Assert.Contains(BullChoosing.UnsureCount(unsure), window.BullLinesText);
            window.NextUnsureHole();
            if (unsure == 0)
            {
                Assert.Equal("No unsure holes.", window.StatusText);
            }
            else
            {
                Assert.NotNull(window.Canvas.Selected);
            }
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
