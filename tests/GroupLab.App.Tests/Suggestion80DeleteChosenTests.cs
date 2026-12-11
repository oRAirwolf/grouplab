using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;

namespace GroupLab.App.Tests;

/// <summary>
/// Suggestion 80 (Alan's yes, 2026-12-10): in Session records, the rows ticked are deleted together by Delete the chosen, after one
/// question that counts them and names a pooled set left behind that uses one of them; Keep them deletes nothing.
/// </summary>
public class Suggestion80DeleteChosenTests
{
    [AvaloniaFact]
    public void TheTickedSessionsAreDeletedTogetherAfterOneQuestion()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            window.CalibreAnswered();
            window.Analyse();
            var saved = window.Sessions!.Get(window.CurrentSession!.Value)!;
            long Copy(int day) => window.Sessions.Save(saved with { Id = 0, CreatedUtc = $"2099-01-0{day}T00:00:00Z" });
            long a = Copy(1), b = Copy(2), c = Copy(3);
            // A pooled set of b and c: deleting b leaves it behind, so the question names it.
            long pool = SessionPools.Save(window.Sessions, null, [b, c], SessionPools.Choices(pictures: true), DateTime.UtcNow).Id;

            window.ShowSessions();
            Dispatcher.UIThread.RunJobs();
            window.DeleteChosen();
            Assert.Contains("Tick the sessions and pooled sets to delete first.", window.DeleteText);

            window.ChooseSession(a, true);
            window.ChooseSession(b, true);
            window.DeleteChosen();
            string asked = string.Join(" | ", window.DeleteText);
            Assert.StartsWith("Delete 2 sessions? Chosen sessions are in a pooled set:", asked, StringComparison.Ordinal);
            Assert.Contains("That pool keeps its other sheets", asked, StringComparison.Ordinal);
            Assert.NotNull(window.Sessions.Get(a));

            window.ConfirmDeleteChosen();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.Sessions.Get(a));
            Assert.Null(window.Sessions.Get(b));
            Assert.NotNull(window.Sessions.Get(c));
            Assert.NotNull(window.Sessions.GetPool(pool));
            Assert.Empty(window.DeleteText);
            window.Close();
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }

    [Fact]
    public void TheQuestionCountsSessionsAndPooledSets()
    {
        Assert.Equal("Delete 1 session?", SessionPools.DeleteChosenQuestion(1, 0, []));
        Assert.Equal("Delete 3 sessions and 1 pooled set? The pooled set's sheets stay in Session records unless they are chosen too.",
            SessionPools.DeleteChosenQuestion(3, 1, []));
        Assert.Equal("Deleted 2 sessions and 2 pooled sets.", SessionPools.DeletedChosenWords(2, 2));
    }
}
