using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Suggestion 83 (Alan's yes, 2026-12-12): on the phone the recent calibers and distances are one-tap choices under their boxes wherever
/// they are typed into: under Change on Capture as in the question for a new target. Under Change a tap only fills the box.
/// </summary>
public class Suggestion83PhoneTests
{
    private static readonly TestPhone ThePhone = new();

    private static string Words(Button b) => b.Content as string ?? (b.Content as TextBlock)?.Text ?? "";

    [AvaloniaFact]
    public void ChangeOffersTheRecentCalibersAndDistances()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        var (was, wasInches) = Phone.Settings.LoadShotSetup();
        var units = Phone.Settings.LoadUnits();
        Phone.Settings.SaveUnits(GroupLab.Core.Marking.UnitSettings.Imperial);
        Phone.Settings.RememberDistance(200 * 36);
        Phone.Settings.SaveShotSetup("6.5 Creedmoor", 100 * 36);
        var window = new Window { Width = 412, Height = 915 };
        try
        {
            var page = new CapturePage();
            window.Content = page;
            window.Show();
            Dispatcher.UIThread.RunJobs();
            page.GetLogicalDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "capture-change")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            var calibers = page.GetLogicalDescendants().OfType<Button>().Where(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "capture-recent-caliber").ToList();
            Assert.Equal("6.5 Creedmoor", Words(calibers[0]));
            var distances = page.GetLogicalDescendants().OfType<Button>().Where(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "capture-recent-distance").ToList();
            Assert.Equal(["100 yd", "200 yd"], distances.Take(2).Select(Words));

            // The caliber starts empty for every new target (entry 376 item B3); a tap fills it and asks nothing.
            var box = page.GetLogicalDescendants().OfType<AutoCompleteBox>().Single();
            Assert.True(string.IsNullOrEmpty(box.Text));
            calibers[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            distances[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("6.5 Creedmoor", box.Text);
            Assert.False(page.Asking);
            var distance = page.GetLogicalDescendants().OfType<TextBox>().First(t => Avalonia.Automation.AutomationProperties.GetAutomationId(t) == "capture-distance");
            Assert.Equal("200", distance.Text);
        }
        finally
        {
            window.Close();
            Phone.Settings.SaveUnits(units);
            Phone.Settings.SaveShotSetup(was, wasInches);
        }
    }
}
