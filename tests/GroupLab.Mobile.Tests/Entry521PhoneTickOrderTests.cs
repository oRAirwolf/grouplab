using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;
using GroupLab.Tests.Support;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 521 (suggestion 67, Alan's yes of 2026-12-03), on the phone: Compare loads letters the loads in the order they
/// were ticked, on the page and in the export, and says so; a load unticked and ticked again goes to the end; Pool the chosen takes its
/// sheets in the order ticked.
/// </summary>
public class Entry521PhoneTickOrderTests
{
    private static Window Started()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        var window = new Window { Width = 412, Height = 915 };
        window.Show();
        return window;
    }

    private static T? ById<T>(Control root, string id) where T : Control =>
        root.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == id);

    private static void Press(Control root, string id)
    {
        ById<Button>(root, id)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Tick(Control root, long id, bool on)
    {
        ById<CheckBox>(root, $"sessions-choose-{id}")!.IsChecked = on;
        Dispatcher.UIThread.RunJobs();
    }

    private static int Letter(IReadOnlyList<string> names, string load) => names.ToList().FindIndex(n => n.Contains(load, StringComparison.Ordinal));

    [AvaloniaFact]
    public void LoadsAreLetteredAndPooledInTheOrderTicked()
    {
        var window = Started();
        var store = PhoneAnalysis.Store();
        string copy = Path.Combine(((TestPhone)Phone.Platform!).CacheFolder, "tick-order-521.png");
        File.Copy(Repo.PathTo("samples", "gl-cf25-ltr-d-25-shots-600-dpi.png"), copy, overwrite: true);
        var result = PhoneAnalysis.Run(copy, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Null(result.Failure);
        long first = result.SessionId!.Value;
        var saved = store.Get(first)!;
        long a = store.Save(saved with { Id = 0, CreatedUtc = "2099-03-01T00:00:00Z", ShotDate = "2099-03-01", Load = "Load A 22.2" });
        long b = store.Save(saved with { Id = 0, CreatedUtc = "2099-03-02T00:00:00Z", ShotDate = "2099-03-02", Load = "Load B 22.6" });
        long c = store.Save(saved with { Id = 0, CreatedUtc = "2099-03-03T00:00:00Z", ShotDate = "2099-03-03", Load = "Load C 22.8" });
        int pools = store.Pools().Count;
        try
        {
            var page = new SessionsPage();
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-compare-loads");
            Assert.Contains(page.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == SessionsPage.ChooseWords);

            // Ticked C, A, B: C is A, A is B and B is C, on the page and in the export, and the page says why.
            foreach (long id in new[] { c, a, b })
            {
                Tick(page, id, true);
            }

            Press(page, "sessions-compare-chosen");
            var compare = Assert.IsType<ComparePage>(page.Content);
            var exported = compare.ExportPage!.Loads.Select(l => l.Name).ToList();
            Assert.Equal([0, 1, 2], new[] { Letter(exported, "Load C"), Letter(exported, "Load A"), Letter(exported, "Load B") });
            var names = compare.ExportPage!.Report.Groups.Select(g => g.Name).ToList();
            Assert.Equal([0, 1, 2], new[] { Letter(names, "Load C"), Letter(names, "Load A"), Letter(names, "Load B") });
            Assert.Equal(SessionPools.TickOrderWords, ById<TextBlock>(compare, "compare-tick-order")!.Text);

            // The choices afresh: unticked and ticked again, A goes to the end.
            page = new SessionsPage();
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-compare-loads");
            foreach (long id in new[] { c, a, b })
            {
                Tick(page, id, true);
            }

            Tick(page, a, false);
            Tick(page, a, true);
            Press(page, "sessions-compare-chosen");
            compare = Assert.IsType<ComparePage>(page.Content);
            exported = [.. compare.ExportPage!.Loads.Select(l => l.Name)];
            Assert.Equal([0, 1, 2], new[] { Letter(exported, "Load C"), Letter(exported, "Load B"), Letter(exported, "Load A") });

            // Pool the chosen takes the sheets in the order ticked: the saved pool lists them so.
            page = new SessionsPage();
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-compare-loads");
            foreach (long id in new[] { c, a, b })
            {
                Tick(page, id, true);
            }

            Press(page, "sessions-pool-chosen");
            Assert.Equal(pools + 1, store.Pools().Count);
            var pool = store.Pools().First(p => p.Sheets.Contains(DataExport.Identity(store.Get(c)!)));
            Assert.Equal(new[] { c, a, b }.Select(id => DataExport.Identity(store.Get(id)!)), pool.Sheets);
        }
        finally
        {
            foreach (var p in store.Pools().Where(p => p.Sheets.Contains(DataExport.Identity(store.Get(c)!))))
            {
                store.DeletePool(p.Id);
            }

            foreach (long id in new[] { first, a, b, c })
            {
                store.Delete(id);
            }
        }
    }
}
