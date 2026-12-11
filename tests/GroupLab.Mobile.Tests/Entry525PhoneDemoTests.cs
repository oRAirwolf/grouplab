using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.Mobile.Dev;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 525: on a phone with no caliber set, pressing Choose a photo or Take a picture on the guided demo's first
/// step opened the caliber question over the button, and the demo went on drawing its outline round where the button was, now across the
/// question's words, with its card over the question's fields and buttons. The demo now steps aside while the question is open and comes
/// back on the same step when it is cancelled; Next closes the question, dropping what it was going to do; Continue ends the demo.
/// </summary>
public class Entry525PhoneDemoTests
{
    private static async Task Until(Func<bool> done, int seconds = 20)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!done() && clock.Elapsed < TimeSpan.FromSeconds(seconds))
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(100);
        }
    }

    private static Control Named(Shell shell, string id) =>
        shell.GetVisualDescendants().OfType<Control>().First(c => c.IsEffectivelyVisible && AutomationProperties.GetAutomationId(c) == id);

    private static void Press(Shell shell, string id) => ((Button)Named(shell, id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static async Task<(Window Window, Shell Shell, CapturePage Capture)> StartedWithNoCaliber()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        Scenario.AnswerFirstRun(Phone.Settings);
        Phone.Settings.SaveDemoStep(0);
        var shell = new Shell();
        var window = new Window { Width = 402, Height = 874, Content = shell };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await shell.Demo.Start();
        await Until(() => shell.Demo.Spotlit is not null && shell.Demo.Outline.IsVisible && shell.Demo.Card.Bounds.Width > 0);
        var capture = CapturePage.Latest!;
        capture.TypedCalibre = "";
        // Suggestion 73: Choose a photo opens the picker first, so the stand-in picker hands a photo back before the question.
        ((TestPhone)Phone.Platform!).PhotosToPick = [Suggestion73PhoneChooseTests.Picture("entry525.jpg")];
        return (window, shell, capture);
    }

    [AvaloniaTheory]
    [InlineData("capture-choose-photo")]
    [InlineData("capture-take-picture")]
    public async Task TheDemoStepsAsideForTheCaliberQuestionAndComesBack(string button)
    {
        var (window, shell, capture) = await StartedWithNoCaliber();
        try
        {
            Assert.Equal(0, shell.Demo.At);
            Press(shell, button);
            await Until(() => capture.Asking && shell.Demo.Aside);
            Assert.True(capture.Asking, "the question did not open");
            Assert.True(shell.Demo.Aside, "the demo did not step aside for the question");
            Assert.True(shell.Demo.Running);
            Assert.False(shell.Demo.Outline.IsVisible, "the outline is drawn over the question");
            Assert.False(shell.Demo.Badge.IsVisible, "the badge is drawn over the question");
            Assert.False(shell.Demo.Pointer.IsVisible, "the pointer is drawn over the question");
            Assert.False(shell.Demo.Card.IsVisible, "the card is over the question's fields and buttons");

            // What a finger on Continue and on Cancel reaches is the question's own button, not the demo's card.
            foreach (var id in new[] { "capture-ask-continue", "capture-ask-cancel" })
            {
                var target = Named(shell, id);
                var middle = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
                var hit = window.InputHitTest(middle) as Visual;
                Assert.True(hit is not null && (hit == target || target.IsVisualAncestorOf(hit)), $"{id} is covered by {hit?.GetType().Name}");
            }

            Press(shell, "capture-ask-cancel");
            await Until(() => !capture.Asking && !shell.Demo.Aside && shell.Demo.Outline.IsVisible && shell.Demo.Card.IsVisible);
            Assert.False(shell.Demo.Aside, "the demo did not come back when the question was cancelled");
            Assert.True(shell.Demo.Outline.IsVisible && shell.Demo.Card.IsVisible);
            Assert.Equal(0, shell.Demo.At);
            Assert.Equal("capture-choose-photo", AutomationProperties.GetAutomationId(shell.Demo.Spotlit!));

            // Again, and Next with the question open: the question goes, with nothing it was to do, and the sample's result shows.
            Press(shell, button);
            await Until(() => capture.Asking && shell.Demo.Aside);
            Assert.True(capture.Asking);
            await shell.Demo.Next();
            Assert.False(capture.Asking, "Next left the question open");
            Assert.True(shell.Demo.Running);
            Assert.Equal(1, shell.Demo.At);
            await Until(() => shell.Demo.Spotlit is not null && !shell.Demo.Aside);
            Assert.False(shell.Demo.Aside);
            Assert.False(capture.Asking, "the question came back after the sample was read");
        }
        finally
        {
            ((TestPhone)Phone.Platform!).PhotosToPick = null;
            shell.Demo.End(keep: false);
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task AnsweringTheQuestionToReadYourOwnPictureEndsTheDemo()
    {
        var (window, shell, capture) = await StartedWithNoCaliber();
        try
        {
            Press(shell, "capture-choose-photo");
            await Until(() => capture.Asking && shell.Demo.Aside);
            capture.TypedCalibre = ".308 Winchester";
            Press(shell, "capture-ask-continue");
            await Until(() => !shell.Demo.Running);
            Assert.False(capture.Asking);
            Assert.False(shell.Demo.Running, "the demo went on while the person's own picture was being chosen");
            Assert.Null(shell.Demo.SamplePath);
        }
        finally
        {
            ((TestPhone)Phone.Platform!).PhotosToPick = null;
            shell.Demo.End(keep: false);
            window.Close();
        }
    }
}
