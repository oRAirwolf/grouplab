using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;

namespace GroupLab.App.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 521 (suggestion 67, Alan's yes of 2026-12-03): Compare loads letters the loads in the order they were ticked,
/// on the screen and in the export, says so in one line, and a load unticked and ticked again goes to the end; Pool the chosen takes its
/// sheets in the order ticked, as its words say.
/// </summary>
public sealed class Entry521TickOrderTests
{
    private static int Letter(IReadOnlyList<string> names, string load) => names.ToList().FindIndex(n => n.Contains(load, StringComparison.Ordinal));

    [AvaloniaFact]
    public void LoadsAreLetteredAndPooledInTheOrderTicked()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            window.Session.SetCalibre(Calibre.Of(0.308));
            window.Session.SetShotDistance(3600);
            window.CalibreAnswered();
            window.Analyse();
            Dispatcher.UIThread.RunJobs();
            var saved = window.Sessions!.Get(window.CurrentSession!.Value)!;
            long a = window.Sessions.Save(saved with { Id = 0, CreatedUtc = "2099-01-01T00:00:00Z", ShotDate = "2099-01-01", Load = "Load A 22.2" });
            long b = window.Sessions.Save(saved with { Id = 0, CreatedUtc = "2099-01-02T00:00:00Z", ShotDate = "2099-01-02", Load = "Load B 22.6" });
            long c = window.Sessions.Save(saved with { Id = 0, CreatedUtc = "2099-01-03T00:00:00Z", ShotDate = "2099-01-03", Load = "Load C 22.8" });

            // Ticked C, A, B: C is A, A is B and B is C, on the screen and in the export, and the page says why.
            foreach (long id in new[] { c, a, b })
            {
                window.ChooseSession(id, true);
            }

            window.CompareChosen();
            Dispatcher.UIThread.RunJobs();
            var names = window.Comparison!.Groups.Select(g => g.Name).ToList();
            Assert.Equal([0, 1, 2], new[] { Letter(names, "Load C"), Letter(names, "Load A"), Letter(names, "Load B") });
            var exported = window.BuildComparisonPage()!.Loads.Select(l => l.Name).ToList();
            Assert.Equal([0, 1, 2], new[] { Letter(exported, "Load C"), Letter(exported, "Load A"), Letter(exported, "Load B") });
            Assert.Contains(SessionPools.TickOrderWords, window.CompareText);

            // Unticked and ticked again, A goes to the end; ticked again while ticked, B stays where it is.
            window.ChooseSession(a, false);
            window.ChooseSession(a, true);
            window.ChooseSession(b, true);
            window.CompareChosen();
            Dispatcher.UIThread.RunJobs();
            names = [.. window.Comparison!.Groups.Select(g => g.Name)];
            Assert.Equal([0, 1, 2], new[] { Letter(names, "Load C"), Letter(names, "Load B"), Letter(names, "Load A") });

            // Pool the chosen takes them in the same order: the saved pool lists its sheets as ticked.
            window.ShowSessions();
            Dispatcher.UIThread.RunJobs();
            window.PoolChosen();
            Dispatcher.UIThread.RunJobs();
            window.BackToEditor();
            window.CalibreAnswered();
            window.Analyse();
            Dispatcher.UIThread.RunJobs();
            var pool = Assert.Single(window.Sessions.Pools());
            Assert.Equal(new[] { c, b, a }.Select(id => DataExport.Identity(window.Sessions.Get(id)!)), pool.Sheets);
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
