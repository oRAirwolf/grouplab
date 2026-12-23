using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;

namespace GroupLab.App.Tests;

/// <summary>
/// The wishes from the public GitHub issues 2 to 5 that Alan said yes to on 2026-12-23, on the computer. Issue 3's is in
/// <see cref="Entry228Tests"/>.
/// </summary>
public class PublicIssuesTests
{
    /// <summary>
    /// Issue 4: off by default and offered only where a shot is left out; on, the shot is not drawn, the key counts it, the plot is framed
    /// without it, the figures do not change, and the choice is remembered. A hidden shot that is picked is drawn while it is picked.
    /// </summary>
    [AvaloniaFact]
    public void ShotsLeftOutOfTheCountCanBeHiddenOnThePlotAndAreCountedInItsKey()
    {
        var window = Entry204Tests.Sample();
        string store = window.SettingsStore.Path;
        try
        {
            Assert.False(window.HideLeftOutBox.IsVisible);
            Assert.False(window.Plot.Shown.HideLeftOut);

            // The shot farthest from the aim, so the frame depends on it.
            var far = window.Plot.Shots.MaxBy(s => (s.Offset.X * s.Offset.X) + (s.Offset.Y * s.Offset.Y))!;
            window.Session.SetExclusion(far.Id, ExclusionReason.ByShooter);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.HideLeftOutBox.IsVisible);
            Assert.Equal("Hide not counted (1)", window.HideLeftOutBox.Content);
            Assert.Contains("1 excluded, drawn hollow", window.Plot.Legend);
            var figures = window.FigureNames.ToList();
            double scale = window.Plot.ScaleNow;

            window.HideLeftOutBox.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("1 not counted, hidden", window.Plot.Legend);
            Assert.DoesNotContain("1 excluded, drawn hollow", window.Plot.Legend);
            Assert.DoesNotContain(window.Plot.DrawnNow, s => s.Id == far.Id);
            Assert.True(window.Plot.ScaleNow > scale);
            Assert.Equal(figures, window.FigureNames);
            Assert.True(window.SettingsStore.LoadPlotMarks().HideLeftOut);

            window.PickShots([far.Id]);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(window.Plot.DrawnNow, s => s.Id == far.Id);
        }
        finally
        {
            window.Close();
            GroupLab.Tests.Support.Temp.DeleteFile(store);
        }
    }
}
