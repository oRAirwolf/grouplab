using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;
using GroupLab.Tests.Support;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Suggestion 81 (Alan's yes, 2026-12-11): on the phone, pooling is where people look for it. The open targets list offers Pool these when
/// two or more saved sheets are open, leaving out what is not saved, and Sessions has Pool sheets beside Compare loads; both pool through
/// the same Pool the chosen.
/// </summary>
public class Suggestion81PhonePoolTests
{
    private static void Start()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        GroupLab.Mobile.Dev.Scenario.AnswerFirstRun(Phone.Settings);
    }

    private static PhoneResult Analyzed(string name)
    {
        string copy = Path.Combine(((TestPhone)Phone.Platform!).CacheFolder, name);
        File.Copy(Repo.PathTo("samples", "gl-cf25-ltr-d-25-shots-600-dpi.png"), copy, overwrite: true);
        var result = PhoneAnalysis.Run(copy, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Null(result.Failure);
        return result;
    }

    private static ResultView View(PhoneResult result) => new(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });

    private static Button? Find(Window window, string id) =>
        window.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible && AutomationProperties.GetAutomationId(b) == id);

    private static void Press(Window window, string id)
    {
        Find(window, id)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle(window);
    }

    private static void Settle(Window window)
    {
        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    private static void ClearPools(SessionStore store, params long[] sheets)
    {
        var identities = sheets.Select(id => store.Get(id)).OfType<SessionRecord>().Select(DataExport.Identity).ToList();
        foreach (var p in store.Pools().Where(p => p.Sheets.Any(identities.Contains)))
        {
            store.DeletePool(p.Id);
        }
    }

    [Fact]
    public void PoolTheseTakesTheSavedSheetsOpenInOrderEachOnce()
    {
        Assert.Equal([5L, 3L], OpenTargetWords.PoolSheets([new Open(5), new Open(null), new Open(3), new Open(5)]));
        Assert.Empty(OpenTargetWords.PoolSheets([new Open(null)]));
        Assert.EndsWith("as one group, as Pool the chosen in Sessions does.", OpenTargetWords.PoolTheseWords(2, 0), StringComparison.Ordinal);
        Assert.EndsWith("; 1 not saved as a sheet is left out.", OpenTargetWords.PoolTheseWords(2, 1), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void TwoSavedSheetsOpenPoolFromTheOpenTargetsAndOneNotSavedIsLeftOut()
    {
        Start();
        var store = PhoneAnalysis.Store();
        var a = Analyzed("pool-81-a.png");
        var b = Analyzed("pool-81-b.png");
        long first = a.SessionId!.Value;
        long second = b.SessionId!.Value;
        int pools = store.Pools().Count;
        var shell = new Shell();
        var window = new Window { Width = 412, Height = 915, Content = shell };
        window.Show();
        try
        {
            shell.Show(Shell.Place.Capture);
            var capture = Assert.IsType<CapturePage>(shell.PageContent);
            capture.ShowResult(View(a));
            Settle(window);

            // One saved sheet open: nothing to pool, so no button.
            Press(window, "result-open-targets");
            Assert.Null(Find(window, "open-targets-pool"));
            Press(window, "open-targets-row-0");

            capture.ShowResult(View(a with { SessionId = null }));
            capture.ShowResult(View(b));
            Settle(window);
            Press(window, "result-open-targets");
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == OpenTargetWords.PoolTheseWords(2, 1));
            Assert.Empty(MobileSweepTests.Problems(window, "the open targets with Pool these"));

            Press(window, "open-targets-pool");
            Assert.Equal(pools + 1, store.Pools().Count);
            var pool = store.Pools().First(p => p.Sheets.Contains(DataExport.Identity(store.Get(first)!)));
            Assert.Equal([DataExport.Identity(store.Get(first)!), DataExport.Identity(store.Get(second)!)], pool.Sheets);
            Assert.Equal(Shell.Place.Sessions, shell.Showing);
            var opened = window.GetVisualDescendants().OfType<ResultView>().Single(v => v.IsEffectivelyVisible && v.PoolId == pool.Id);
            Assert.Contains(shell.Targets.All, v => ReferenceEquals(v, opened));
        }
        finally
        {
            ClearPools(store, first, second);
            store.Delete(first);
            store.Delete(second);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PoolSheetsInSessionsTicksSheetsOnlyAndPoolsTheChosen()
    {
        Start();
        var store = PhoneAnalysis.Store();
        long first = Analyzed("pool-81-c.png").SessionId!.Value;
        long second = Analyzed("pool-81-d.png").SessionId!.Value;
        int pools = store.Pools().Count;
        var window = new Window { Width = 412, Height = 915 };
        window.Show();
        try
        {
            var page = new SessionsPage();
            window.Content = page;
            Settle(window);
            Press(window, "sessions-pool-sheets");
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == SessionsPage.PoolSheetsWords);

            // Nothing ticked: said in amber, nothing saved.
            Press(window, "sessions-pool-sheets-pool");
            Assert.Equal(PoolRefusal.NothingTicked, page.GetLogicalDescendants().OfType<TextBlock>().Single(t => AutomationProperties.GetAutomationId(t) == "sessions-pool-refused").Text);
            Assert.Equal(pools, store.Pools().Count);

            foreach (long id in new[] { first, second })
            {
                page.GetLogicalDescendants().OfType<CheckBox>().Single(c => AutomationProperties.GetAutomationId(c) == $"sessions-choose-{id}").IsChecked = true;
            }

            Settle(window);
            Press(window, "sessions-pool-sheets-pool");
            Assert.Equal(pools + 1, store.Pools().Count);
            Assert.Single(page.GetLogicalDescendants().OfType<ResultView>());

            // A pooled set is a row in Sessions, never a box on Pool sheets.
            page = new SessionsPage();
            window.Content = page;
            Settle(window);
            Press(window, "sessions-pool-sheets");
            Assert.DoesNotContain(page.GetLogicalDescendants().OfType<CheckBox>(), c => AutomationProperties.GetAutomationId(c)!.StartsWith("sessions-choose--", StringComparison.Ordinal));
        }
        finally
        {
            ClearPools(store, first, second);
            store.Delete(first);
            store.Delete(second);
            window.Close();
        }
    }

    private sealed record Open(long? SessionId) : IOpenTarget
    {
        public string TargetName => "sheet";

        public bool Marking => false;

        public bool UnsavedMarks => false;

        public int Shots => 0;
    }
}
