using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;

namespace GroupLab.App.Tests;

/// <summary>
/// Suggestion 83 (Alan's yes, 2026-12-12): the calibers and shot distances set most recently are kept, newest first and once each, and
/// offered under their boxes on the computer; a click sets one, and nothing is filled in by itself.
/// </summary>
public class Suggestion83Tests
{
    [Fact]
    public void RecentCalibersAndDistancesAreKeptNewestFirstAndOnceEach()
    {
        string path = Path.Combine(Path.GetTempPath(), $"grouplab-settings-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AppSettingsStore(path);
            Assert.Empty(store.LoadRecentDistances());
            foreach (double yards in new[] { 100.0, 200, 100, 300, 600, 1000 })
            {
                store.RememberDistance(yards * 36);
            }

            store.RememberDistance(null);
            store.RememberDistance(-5);
            Assert.Equal([36000.0, 21600, 10800, 3600], store.LoadRecentDistances());

            store.RememberCalibre(".308");
            store.RememberCalibre("6.5 Creedmoor");
            store.RememberCalibre(".308");
            Assert.Equal([".308", "6.5 Creedmoor"], store.LoadRecentCalibres());

            // The phone's own save keeps both, as it always kept the caliber.
            store.SaveShotSetup("6 ARC", 50 * 36);
            Assert.Equal("6 ARC", store.LoadRecentCalibres()[0]);
            Assert.Equal(1800, store.LoadRecentDistances()[0]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void TheComputerOffersTheRecentOnesUnderTheirBoxes()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            Assert.Empty(window.RecentOffered.Calibres);
            window.CalibreBox.Text = "6.5 Creedmoor";
            window.SetCalibreFromBox();
            var distance = window.GetLogicalDescendants().OfType<TextBox>().First(t => t.Name == "ShotDistance");
            distance.Text = "300";
            window.SetShotDistanceFromBox();
            Dispatcher.UIThread.RunJobs();
            // Kept as the box shows it once set, the caliber's own name.
            string named = window.CalibreBox.Text!;
            Assert.Equal(named, Assert.Single(window.RecentOffered.Calibres));
            Assert.Equal(["300 yd"], window.RecentOffered.Distances);

            // A click sets it, as Set would.
            window.Session.SetShotDistance(null);
            var offered = window.GetLogicalDescendants().OfType<WrapPanel>().First(p => p.Name == "RecentDistances");
            offered.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(300 * 36, window.Session.State.ShotDistanceInches!.Value, 6);

            window.Session.SetCalibre(null);
            var calibres = window.GetLogicalDescendants().OfType<WrapPanel>().First(p => p.Name == "RecentCalibres");
            calibres.Children.OfType<Button>().First(b => (b.Content as string) == named).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(window.Session.State.Calibre);
        }
        finally
        {
            window.Close();
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
