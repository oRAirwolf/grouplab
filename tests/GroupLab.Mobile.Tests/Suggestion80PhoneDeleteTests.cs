using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;
using GroupLab.Tests.Support;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Suggestion 80 (Alan's yes, 2026-12-10): on the phone a session is deleted from the Sessions list, by holding its row for its menu and
/// choosing Delete, which asks first; and several are deleted together, ticked under Delete several, after one question.
/// </summary>
public class Suggestion80PhoneDeleteTests
{
    private static T? ById<T>(Control root, string id) where T : Control =>
        root.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == id);

    private static void Press(Control root, string id)
    {
        ById<Button>(root, id)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static Button RowOf(SessionsPage page, string name) =>
        ById<Border>(page, "sessions-list")!.GetLogicalDescendants().OfType<Button>()
            .First(b => b.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text?.StartsWith(name, StringComparison.Ordinal) == true));

    private static (Window Window, SessionStore Store, long[] Ids) Saved()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        var window = new Window { Width = 412, Height = 915 };
        window.Show();
        var store = PhoneAnalysis.Store();
        string copy = Path.Combine(((TestPhone)Phone.Platform!).CacheFolder, "delete-80.png");
        File.Copy(Repo.PathTo("samples", "gl-cf25-ltr-d-25-shots-600-dpi.png"), copy, overwrite: true);
        var analyzed = PhoneAnalysis.Run(copy, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Null(analyzed.Failure);
        var record = store.Get(analyzed.SessionId!.Value)!;
        long Copy(string label, string created)
        {
            long id = store.Save(record with { Id = 0, CreatedUtc = created });
            store.Rename(id, label);
            return id;
        }

        long[] ids = [analyzed.SessionId!.Value, Copy("Delete me 80", "2099-04-01T00:00:00Z"), Copy("Also me 80", "2099-04-02T00:00:00Z"),
            Copy("And me 80", "2099-04-03T00:00:00Z")];
        return (window, store, ids);
    }

    [AvaloniaFact]
    public void HoldingARowOffersDeleteWhichAsksFirst()
    {
        var (window, store, ids) = Saved();
        try
        {
            var page = new SessionsPage();
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            var row = RowOf(page, "Delete me 80");
            // A finger held on the row, as Avalonia raises it (its constructor is not public).
            row.RaiseEvent((HoldingRoutedEventArgs)Activator.CreateInstance(typeof(HoldingRoutedEventArgs), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                null, [HoldingState.Started, new Point(10, 10), PointerType.Touch, null], null)!);
            Dispatcher.UIThread.RunJobs();
            Assert.True(row.ContextMenu!.IsOpen, "holding the row did not open its menu");
            var items = row.ContextMenu.Items.OfType<MenuItem>().ToList();
            Assert.Equal(["Open", "Delete"], items.Select(i => i.Header as string));

            // Let go: the press that opened the menu does not also open the session.
            row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(page.GetLogicalDescendants().OfType<ResultView>());

            items[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Delete this session?", ById<TextBlock>(page, "sessions-delete-question")?.Text);
            Press(page, "sessions-delete-keep");
            Assert.NotNull(store.Get(ids[1]));

            RowOf(page, "Delete me 80").ContextMenu!.Items.OfType<MenuItem>().Last().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-delete-yes");
            Assert.Null(store.Get(ids[1]));
            Assert.NotNull(ById<Border>(page, "sessions-list"));
        }
        finally
        {
            foreach (long id in ids)
            {
                if (store.Get(id) is not null)
                {
                    store.Delete(id);
                }
            }

            window.Close();
        }
    }

    [AvaloniaFact]
    public void SeveralTickedAreDeletedTogetherAfterOneQuestion()
    {
        var (window, store, ids) = Saved();
        try
        {
            var page = new SessionsPage();
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-delete-several");
            Assert.False(ById<Button>(page, "sessions-delete-chosen")!.IsEnabled);
            ById<CheckBox>(page, $"sessions-delete-{ids[2]}")!.IsChecked = true;
            ById<CheckBox>(page, $"sessions-delete-{ids[3]}")!.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-delete-chosen");
            Assert.Equal("Delete 2 sessions?", ById<TextBlock>(page, "sessions-delete-question")?.Text);

            // Keep goes back to the ticks as they were.
            Press(page, "sessions-delete-keep");
            Assert.True(ById<CheckBox>(page, $"sessions-delete-{ids[2]}")!.IsChecked);
            Press(page, "sessions-delete-chosen");
            Press(page, "sessions-delete-yes");
            Assert.Null(store.Get(ids[2]));
            Assert.Null(store.Get(ids[3]));
            Assert.NotNull(store.Get(ids[1]));
        }
        finally
        {
            foreach (long id in ids)
            {
                if (store.Get(id) is not null)
                {
                    store.Delete(id);
                }
            }

            window.Close();
        }
    }
}
