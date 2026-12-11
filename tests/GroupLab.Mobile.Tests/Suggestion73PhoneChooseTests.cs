using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.Mobile.Dev;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Suggestion 73 (Alan's yes, 2026-12-10): on the phone, Choose a photo opens the picker first, and where no caliber is set the question
/// follows with the chosen photo shown in it, so the caliber still comes before the holes are found. Cancel there keeps nothing of the
/// photo. Take a picture is unchanged: the question comes before the camera.
/// </summary>
public class Suggestion73PhoneChooseTests
{
    private static Control Named(Shell shell, string id) =>
        shell.GetVisualDescendants().OfType<Control>().First(c => c.IsEffectivelyVisible && AutomationProperties.GetAutomationId(c) == id);

    private static void Press(Shell shell, string id)
    {
        // The question's sheet is laid out on the next pass after it opens, so its buttons exist only then.
        (TopLevel.GetTopLevel(shell) as Window)?.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        ((Button)Named(shell, id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static async Task Until(Func<bool> done)
    {
        for (int i = 0; i < 200 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }
    }

    /// <summary>A plain picture for the stand-in picker to hand back, as a person choosing a photo would.</summary>
    internal static string Picture(string name)
    {
        string path = Path.Combine(Phone.Platform!.CacheFolder, name);
        using var blank = new OpenCvSharp.Mat(400, 300, OpenCvSharp.MatType.CV_8UC3, OpenCvSharp.Scalar.White);
        OpenCvSharp.Cv2.ImWrite(path, blank);
        return path;
    }

    private static (Window Window, Shell Shell, CapturePage Capture, TestPhone Phone) Started(string calibre)
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        Scenario.AnswerFirstRun(Phone.Settings);
        var shell = new Shell();
        var window = new Window { Width = 402, Height = 874, Content = shell };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var capture = CapturePage.Latest!;
        capture.TypedCalibre = calibre;
        return (window, shell, capture, (TestPhone)Phone.Platform!);
    }

    private static string[] Chosen() =>
        Directory.EnumerateFiles(Phone.Platform!.CacheFolder, "chosen*").ToArray();

    [AvaloniaFact]
    public async Task ChooseAPhotoOpensThePickerFirstThenAsksWithThePhotoShown()
    {
        var (window, shell, capture, phone) = Started("");
        phone.PhotosToPick = [Picture("suggestion73.jpg")];
        try
        {
            foreach (var old in Chosen())
            {
                File.Delete(old);
            }

            Press(shell, "capture-choose-photo");
            await Until(() => capture.Asking);
            Assert.True(capture.Asking, "no question after the photo was chosen");
            Assert.True(capture.AskShowsPicture, "the question does not show the chosen photo");
            Assert.NotEmpty(Chosen());

            Press(shell, "capture-ask-cancel");
            Dispatcher.UIThread.RunJobs();
            Assert.False(capture.Asking);
            Assert.False(capture.AskShowsPicture, "the photo stayed in the sheet after Cancel");
            Assert.Empty(Chosen());
        }
        finally
        {
            phone.PhotosToPick = null;
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ChoosingNothingAsksNothing()
    {
        var (window, shell, capture, phone) = Started("");
        phone.PhotosToPick = [];
        try
        {
            Press(shell, "capture-choose-photo");
            await Until(() => capture.Asking);
            Assert.False(capture.Asking, "the question opened with no photo chosen");
        }
        finally
        {
            phone.PhotosToPick = null;
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task WithACaliberSetTheChosenPhotoIsReadWithNoQuestion()
    {
        var (window, shell, capture, phone) = Started(".308 Winchester");
        phone.PhotosToPick = [Picture("suggestion73-set.jpg")];
        try
        {
            Press(shell, "capture-choose-photo");
            await Until(() => capture.Asking);
            Assert.False(capture.Asking, "a question was asked with a caliber already set");
        }
        finally
        {
            phone.PhotosToPick = null;
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TakeAPictureStillAsksBeforeTheCamera()
    {
        var (window, shell, capture, _) = Started("");
        try
        {
            Press(shell, "capture-take-picture");
            Dispatcher.UIThread.RunJobs();
            Assert.True(capture.Asking, "Take a picture did not ask first");
            Assert.False(capture.AskShowsPicture, "Take a picture's question shows a photo");
            Press(shell, "capture-ask-cancel");
        }
        finally
        {
            window.Close();
        }
    }
}
