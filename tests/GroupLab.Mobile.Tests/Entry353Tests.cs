using Avalonia.LogicalTree;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 353, Fenix's report of TestFlight build 157 on an iPhone: "Take a picture button does nothing. Choose photo
/// does nothing. Done for caliber and distance doesn't work either." These press with the pointer, as a finger does: down, the layout
/// that follows it, then up where the finger still is. A button pressed only through the command bridge or by raising Click never goes
/// through that, which is how the sweep passed while every tap failed.
/// </summary>
public class Entry353Tests
{
    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
    }

    private static void Started()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }
    }

    private static (Shell Shell, Window Window, CapturePage Capture) OnCapture(string? calibre)
    {
        Started();
        GroupLab.Mobile.Dev.Scenario.AnswerFirstRun(Phone.Settings);
        Phone.Settings.SaveShotSetup(calibre, null);
        var shell = new Shell();
        var window = new Window { Width = 402, Height = 874, Content = shell };
        window.Show();
        Settle();
        var capture = shell.GetVisualDescendants().OfType<CapturePage>().Single();
        // Entry 376 item B3: the caliber is chosen for each target, never carried over, so it is typed into the page's box.
        if (calibre is not null)
        {
            capture.TypedCalibre = calibre;
            Settle();
        }

        return (shell, window, capture);
    }

    private static T Named<T>(Control within, string id) where T : Control =>
        within.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == id);

    /// <summary>The keyboard's room as it stands, for a failure's message.</summary>
    private static string Named(Window window)
    {
        var shell = (Shell)window.Content!;
        var bar = shell.Keyboard.Bar;
        return $"keyboard top {shell.Keyboard.KeyboardTop}, margin {shell.Margin.Bottom}, bar on the window {bar.GetVisualParent() is not null} at {bar.TranslatePoint(default, window)}, focus on {TopLevel.GetTopLevel(shell)?.FocusManager?.GetFocusedElement()}, shell {shell.Bounds}, active {window.IsActive}, sheet {string.Join(" / ", shell.GetVisualDescendants().OfType<ScrollViewer>().Where(s => s.IsEffectivelyVisible).Select(s => s.Bounds + " off " + s.Offset))}";
    }

    /// <summary>A finger's tap on the middle of <paramref name="control"/>: down, the layout pass a real screen runs, then up at the same point.</summary>
    private static void Tap(Window window, Control control)
    {
        // A tap is hit tested against the frame last drawn, which a busy run can leave behind the layout (report 87's tests found it).
        // The work run after a frame can move the page again, so frames are drawn until the one the press meets has the control under the
        // finger.
        Point at = default;
        object? under = null;
        for (int frame = 0; frame < 10; frame++)
        {
            Dispatcher.UIThread.RunJobs();
            Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
            under = window.InputHitTest(at);
            if ((under as Visual)?.GetSelfAndVisualAncestors().Contains(control) == true)
            {
                break;
            }
        }

        Assert.True((under as Visual)?.GetSelfAndVisualAncestors().Contains(control), $"{under} lies over {AutomationProperties.GetAutomationId(control) ?? control.GetType().Name} at {at}; {Named(window)}");
        window.MouseDown(at, MouseButton.Left);
        Settle();
        window.MouseUp(at, MouseButton.Left);
        Settle();
    }

    [AvaloniaFact]
    public void ContinueOnTheCaliberQuestionWorksWithTheKeyboardUp()
    {
        Started();
        string file = Phone.Settings.Path;
        byte[]? before = File.Exists(file) ? File.ReadAllBytes(file) : null;
        // Calibers and distances used lately, as anybody has after a few targets. They make the question taller; a test that ran before this one
        // left them now and then, and Continue was then partly under the keyboard's bar (2026-12-23).
        foreach (var (used, inches) in new[] { (".308 Winchester", 3600.0), (".223 Remington", 7200.0), (".22 LR", 1800.0), ("6mm ARC", 10800.0) })
        {
            Phone.Settings.SaveShotSetup(used, inches);
        }

        var (shell, window, capture) = OnCapture(null);
        try
        {
            capture.AskFirst(() => { });
            Settle();
            var box = capture.GetVisualDescendants().OfType<AutoCompleteBox>().First(b => b.IsEffectivelyVisible);
            var field = box.GetVisualDescendants().OfType<TextBox>().First();
            field.Focus();
            box.Text = "6.5 Creedmoor";
            box.IsDropDownOpen = false;
            shell.Keyboard.Opened(874 - 336);
            Settle();

            // The caliber is not the last field, so the bar says Next and the sheet stays at the field; a person scrolls down to Continue.
            var go = Named<Button>(capture, "capture-ask-continue");
            go.BringIntoView();
            Tap(window, go);
            Assert.False(capture.Asking, "Continue did nothing");
        }
        finally
        {
            window.Close();
            // The calibers above are taken back too, so no later test finds the question taller than it expects.
            if (before is null)
            {
                File.Delete(file);
            }
            else
            {
                File.WriteAllBytes(file, before);
            }
        }
    }

    /// <summary>
    /// A suggestion pressed in the caliber box's list takes the focus from the box while the finger is still down. The page must not move
    /// until the finger is up, or the list moves under it and the release picks another line ("makes it 22", issue 21).
    /// </summary>
    [AvaloniaFact]
    public void NothingMovesWhileAFingerIsDown()
    {
        var (shell, window, capture) = OnCapture("6.5 Creedmoor");
        try
        {
            Tap(window, Named<Button>(capture, "capture-change"));
            var field = capture.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible);
            field.Focus();
            shell.Keyboard.Opened(874 - 336);
            Settle();
            double margin = shell.Margin.Bottom;

            // Down on the keyboard's bar, which lies outside the Shell as a pop-up's list does; the focus then leaves the field.
            var bar = shell.Keyboard.Bar;
            var at = bar.TranslatePoint(new Point(10, bar.Bounds.Height / 2), window)!.Value;
            window.MouseDown(at, MouseButton.Left);
            TopLevel.GetTopLevel(shell)!.FocusManager!.Focus(null);
            Settle();
            Assert.Equal(margin, shell.Margin.Bottom);
            Assert.NotNull(shell.Keyboard.KeyboardTop);

            // Up: now the keyboard's room is given back.
            window.MouseUp(at, MouseButton.Left);
            Settle();
            Assert.Null(shell.Keyboard.KeyboardTop);
            Assert.Equal(0, shell.Margin.Bottom);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TheSetupRowsDoneWorksWithTheKeyboardUp()
    {
        var (was, wasInches) = Phone.Settings.LoadShotSetup();
        var (shell, window, capture) = OnCapture("6.5 Creedmoor");
        try
        {
            var change = Named<Button>(capture, "capture-change");
            Tap(window, change);
            Assert.Equal("Done", change.Content);
            var field = capture.GetVisualDescendants().OfType<TextBox>().Last(t => t.IsEffectivelyVisible);
            field.Focus();
            shell.Keyboard.Opened(874 - 336);
            Settle();

            Tap(window, change);
            Assert.Equal("Change", change.Content);
        }
        finally
        {
            window.Close();
            Phone.Settings.SaveShotSetup(was, wasInches);
        }
    }

    [AvaloniaFact]
    public void TakeAPictureWorksWhileABoxStillHasTheFocus()
    {
        var (was, wasInches) = Phone.Settings.LoadShotSetup();
        var (shell, window, capture) = OnCapture("6.5 Creedmoor");
        try
        {
            // The keyboard went away without a word from the system, and the caliber box kept the focus.
            Tap(window, Named<Button>(capture, "capture-change"));
            capture.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible).Focus();
            Settle();

            Tap(window, Named<Button>(capture, "capture-take-picture"));
            Assert.Contains(capture.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == CapturePage.CameraWords);
        }
        finally
        {
            window.Close();
            Phone.Settings.SaveShotSetup(was, wasInches);
        }
    }
}
