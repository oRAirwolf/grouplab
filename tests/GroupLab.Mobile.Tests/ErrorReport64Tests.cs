using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.Core.Marking;
using GroupLab.Core.Registration;
using Mat = OpenCvSharp.Mat;
using MatType = OpenCvSharp.MatType;
using Scalar = OpenCvSharp.Scalar;
using Cv2 = OpenCvSharp.Cv2;
using Point = OpenCvSharp.Point;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Error report 64, Android, nightly 249: "The control StackPanel already has a visual parent ScrollContentPresenter". The page of choices
/// for a picture GroupLab could not read was put in two scrollers, one shown and one kept for Back from "Not a GroupLab sheet: mark it by
/// hand"; Back (the marking page's Cancel) showed the second while the first still held the list. The page is one scroller now, and Back shows it again.
/// </summary>
public class ErrorReport64Tests
{
    private static readonly TestPhone ThePhone = new();

    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static Button Named(Control view, string id) =>
        view.GetLogicalDescendants().OfType<Button>().First(b => AutomationProperties.GetAutomationId(b) == id);

    [AvaloniaFact]
    public void BackFromMarkingByHandShowsTheChoicesAgain()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        string copy = Path.Combine(ThePhone.CacheFolder, "plain-report-64.png");
        using (var image = new Mat(1200, 900, MatType.CV_8UC3, new Scalar(235, 235, 235)))
        {
            Cv2.Circle(image, new Point(450, 600), 300, new Scalar(30, 30, 30), -1);
            Cv2.ImWrite(copy, image);
        }

        var setup = new ShotSetup(Calibre.Of(0.308), 3600);
        var result = PhoneAnalysis.Run(copy, setup, UnitSettings.Imperial, null, CancellationToken.None);
        var window = new Window { Width = 390, Height = 844, FontSize = 16 };
        var view = new ResultView(result, setup, UnitSettings.Imperial, () => { });
        window.Content = view;
        window.Show();
        var thrown = new List<Exception>();
        void Caught(object? sender, DispatcherUnhandledExceptionEventArgs e)
        {
            thrown.Add(e.Exception);
            e.Handled = true;
        }

        Dispatcher.UIThread.UnhandledException += Caught;
        try
        {
            Settle();
            // The question over the choices dismissed, the choices are the screen.
            view.GetLogicalDescendants().OfType<Button>().First(b => AutomationProperties.GetName(b) == OpeningWords.Dismiss)
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            var choices = view.Content;
            Named(view, "result-mark-by-hand").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var until = DateTime.UtcNow.AddSeconds(30);
            while (view.Content is not MarkingAPage && DateTime.UtcNow < until)
            {
                Settle();
                Thread.Sleep(20);
            }

            Assert.IsType<MarkingAPage>(view.Content);
            Settle();
            // The marking page's way back is its Cancel.
            view.GetLogicalDescendants().OfType<Button>().First(b => b.IsEffectivelyVisible && (b.Content as string == "Cancel"
                    || AutomationProperties.GetName(b) == "Cancel" || b.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text == "Cancel")))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            window.UpdateLayout();
            Assert.Empty(thrown);
            Assert.Same(choices, view.Content);
            Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible && AutomationProperties.GetAutomationId(b) == "result-mark-by-hand");
        }
        finally
        {
            Dispatcher.UIThread.UnhandledException -= Caught;
            window.Close();
        }
    }
}
