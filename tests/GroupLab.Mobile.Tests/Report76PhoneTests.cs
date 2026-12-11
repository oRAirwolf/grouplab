using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Error report 76's leftovers, on the phone: a pooled set is renamed from Sessions' Rename a session as a session is, the name kept with
/// the pool as the computer keeps it, and the name leads the pool where it opens and in Compare; taking it away gives back what pooling
/// called it.
/// </summary>
public class Report76PhoneTests
{
    private static readonly TestPhone ThePhone = new();

    private static Window Started()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        var window = new Window { Width = 412, Height = 915 };
        window.Show();
        return window;
    }

    private static T ById<T>(Control root, string id) where T : Control =>
        root.GetLogicalDescendants().OfType<T>().First(c => AutomationProperties.GetAutomationId(c) == id);

    private static void Press(Control root, string id)
    {
        ById<Button>(root, id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void SessionsRenamesAPooledSetAndItsNameLeadsItEverywhere()
    {
        var window = Started();
        string copy = Path.Combine(((TestPhone)Phone.Platform!).CacheFolder, "chosen-report-76.png");
        File.Copy(Repo.PathTo("samples", "gl-cf25-ltr-d-25-shots-600-dpi.png"), copy, overwrite: true);
        var analyzed = PhoneAnalysis.Run(copy, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Null(analyzed.Failure);
        long id = analyzed.SessionId!.Value;
        var store = PhoneAnalysis.Store();
        var pool = SessionPools.Save(store, null, [id, id], SessionPools.Choices(pictures: true), DateTime.UtcNow);
        long row = SessionPools.RowId(pool.Id);
        string unnamed = PhonePools.Open(pool.Id).Result!.State.SheetLabel!;

        var page = new SessionsPage();
        window.Content = page;
        Dispatcher.UIThread.RunJobs();
        Press(page, "sessions-rename");
        Press(page, $"sessions-rename-{row}");
        Assert.Contains(page.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "Name this pooled set");
        ById<TextBox>(page, "sessions-rename-pool-box").Text = "  Range day ";
        Press(page, "sessions-rename-pool-save");

        Assert.Equal("Range day", SessionPools.NameOf(store.GetPool(pool.Id)!));
        Assert.Contains(page.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "Range day");
        Assert.Equal("Range day", PhonePools.Open(pool.Id).Result!.State.SheetLabel);
        var units = UnitSettings.Imperial;
        Assert.Equal("Range day", CompareSessions.From(SessionPools.Chosen(store, units, [row, id]), units).Groups[0].Name);

        // An empty name takes it away, and the pool is called what pooling called it again.
        Press(page, $"sessions-rename-{row}");
        ById<TextBox>(page, "sessions-rename-pool-box").Text = "";
        Press(page, "sessions-rename-pool-save");
        Assert.Null(SessionPools.NameOf(store.GetPool(pool.Id)!));
        Assert.Equal(unnamed, PhonePools.Open(pool.Id).Result!.State.SheetLabel);
        store.DeletePool(pool.Id);
        window.Close();
    }
}
