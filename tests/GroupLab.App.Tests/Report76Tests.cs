using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Records;

namespace GroupLab.App.Tests;

/// <summary>
/// Error report 76 (Discord, nightly 259 on a Mac): a session row in Session records could be renamed from its menu or with F2 (entry 511),
/// and a pooled set's row could not: it had no menu at all. It has the same Open and Rename now, and the name is kept with the pool, so it
/// stays when the pool is saved again and pooling the same sheets the same way finds the named pool rather than making another.
/// </summary>
public class Report76Tests
{
    private static void Settle() => Dispatcher.UIThread.RunJobs();

    [Avalonia.Headless.XUnit.AvaloniaFact]
    public void APooledSetsRowIsRenamedAndKeepsItsName()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            window.CalibreAnswered();
            window.Analyse();
            long id = window.CurrentSession!.Value;
            var store = window.Sessions!;
            string choices = SessionPools.Choices(pictures: true);
            var pool = SessionPools.Save(store, null, [id, id], choices, DateTime.UtcNow);
            long row = SessionPools.RowId(pool.Id);
            window.ShowSessions();
            Settle();

            int PoolRow() => window.SessionRowTexts.ToList().FindIndex(t => t.Contains("Pooled set of", StringComparison.Ordinal));
            int at = PoolRow();
            Assert.True(at >= 0, "the pool has no row: " + string.Join(" // ", window.SessionRowTexts));
            Assert.Equal(["Open", "Rename"], window.SessionRowMenu(at));
            window.RenameSessionRow(at);
            Settle();
            Assert.NotNull(window.RenamingBox);
            window.FinishRenaming(row, "  Range day  ");
            Settle();

            Assert.Equal("Range day", SessionPools.NameOf(store.GetPool(pool.Id)!));
            Assert.Contains(" | Range day, Pooled set of", window.SessionRowTexts[PoolRow()], StringComparison.Ordinal);
            Assert.Equal("The pooled set is now called Range day.", window.StatusText);

            // Saved again as its tab saves it, and pooled again from the same sheets: the one pool, still named.
            var again = SessionPools.Save(store, pool.Id, [id, id], choices, DateTime.UtcNow);
            Assert.Equal("Range day", SessionPools.NameOf(again));
            var found = SessionPools.Save(store, null, [id, id], choices, DateTime.UtcNow);
            Assert.Equal(pool.Id, found.Id);
            Assert.Single(store.Pools());

            // An empty name takes it away.
            window.FinishRenaming(row, "");
            Settle();
            Assert.Null(SessionPools.NameOf(store.GetPool(pool.Id)!));
            Assert.DoesNotContain(window.SessionRowTexts, t => t.Contains("Range day", StringComparison.Ordinal));
            window.Close();
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
