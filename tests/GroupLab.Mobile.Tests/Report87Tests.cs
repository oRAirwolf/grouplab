using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App.Theme;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Error report 87, Alan's answer A: on the phone the caliber question was easy to take for part of the page in the dark theme, and taps
/// still reached the page behind it. Now the page is dimmed under it, a tap on the dimming is taken and does nothing, and the card is edged
/// in the field border on a shadow, still at the bottom; Continue and Cancel are the only ways out.
/// </summary>
public class Report87Tests
{
    private static readonly TestPhone ThePhone = new();

    /// <summary>Jobs run and a frame drawn: a tap is hit tested against the frame last drawn, which a busy run can leave behind the layout.</summary>
    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static string? Id(Control c) => Avalonia.Automation.AutomationProperties.GetAutomationId(c);

    private static string Words(Button b) => b.Content as string ?? (b.Content as TextBlock)?.Text ?? "";

    [AvaloniaFact]
    public void TheQuestionDimsThePageAndATapBehindItDoesNothing()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        var (was, wasInches) = Phone.Settings.LoadShotSetup();
        Phone.Settings.SaveShotSetup("", null);
        var window = new Window { Width = 412, Height = 915 };
        try
        {
            var page = new CapturePage();
            window.Content = page;
            window.Show();
            Settle();

            var take = page.GetVisualDescendants().OfType<Button>().First(b => Id(b) == "capture-take-picture");
            var middle = take.TranslatePoint(new Point(take.Bounds.Width / 2, take.Bounds.Height / 2), window)!.Value;
            Assert.True(Reaches(window, middle, take), "with no question up, a tap on Take a picture reaches it");

            bool went = false;
            page.AskFirst(() => went = true);
            page.UpdateLayout();
            Settle();
            Assert.True(page.Asking);

            var backdrop = page.GetVisualDescendants().OfType<Border>().Single(b => Id(b) == "capture-ask-backdrop");
            Assert.True(backdrop.IsEffectivelyVisible);
            Assert.Equal(Tokens.Scrim, Assert.IsAssignableFrom<ISolidColorBrush>(backdrop.Background).Color);
            Assert.Equal(window.Bounds.Size, backdrop.Bounds.Size);

            // The card: the field border, a shadow, and still at the bottom, so it sits above the keyboard when typing (entry 328).
            var go = page.GetVisualDescendants().OfType<Button>().First(b => Words(b) == "Continue");
            var card = go.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains(PhoneStyles.Question));
            var palette = Tokens.For(card.ActualThemeVariant);
            Assert.Equal(palette.FieldBorder, Assert.IsAssignableFrom<ISolidColorBrush>(card.BorderBrush).Color);
            Assert.Equal(Tokens.QuestionShadow, card.BoxShadow);
            var cardBottom = card.TranslatePoint(new Point(0, card.Bounds.Height), window)!.Value.Y;
            Assert.True(window.Height - cardBottom <= Tokens.Space12 + 0.5, $"the card ends {window.Height - cardBottom:0} above the bottom");

            // A tap where Take a picture shows through the dimming lands on the dimming, and the question stays up.
            Assert.True(middle.Y < card.TranslatePoint(default, window)!.Value.Y, "Take a picture is under the card, so the tap cannot be tried");
            Assert.False(Reaches(window, middle, take), "a tap on the dimmed page reached Take a picture");
            Assert.True(Reaches(window, middle, backdrop), "a tap on the dimmed page did not land on the dimming");
            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);
            Settle();
            Assert.True(page.Asking, "a tap on the dimming closed the question");
            Assert.False(went);

            // Cancel takes the dimming away with the question.
            var cancel = page.GetVisualDescendants().OfType<Button>().First(b => Words(b) == "Cancel");
            cancel.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.False(page.Asking);
            Assert.False(backdrop.IsVisible);
            Assert.True(Reaches(window, middle, take), "after Cancel a tap on Take a picture reaches it again");
        }
        finally
        {
            window.Close();
            Phone.Settings.SaveShotSetup(was, wasInches);
        }
    }

    /// <summary>Whether a tap at the point lands on the control or on something inside it.</summary>
    private static bool Reaches(Window window, Point at, Visual target) =>
        window.InputHitTest(at) is Visual hit && (hit == target || hit.GetVisualAncestors().Contains(target));
}
