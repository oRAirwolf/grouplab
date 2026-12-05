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
/// Suggestion 68 (Alan's yes, 2026-12-05), on the phone: a C bull sheet and an E bull sheet of the 3x3 2 MOA layout, ticked in that order
/// and pooled, open drawn as the C bull sheet with the line saying so; two copies of one sheet have no such line.
/// </summary>
public class Suggestion68PhonePoolTests
{
    private const string DrawnAs = "Drawn as GroupLab 3x3 2 MOA, C Bull, Letter; the other sheets' bulls have another shape.";

    private static T? ById<T>(Control root, string id) where T : Control =>
        root.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == id);

    private static void Press(Control root, string id)
    {
        ById<Button>(root, id)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void ACBullAndAnEBullSheetPoolDrawnAsTheFirstTickedAndSaySo()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        var window = new Window { Width = 412, Height = 915 };
        window.Show();
        var store = PhoneAnalysis.Store();
        string copy = Path.Combine(((TestPhone)Phone.Platform!).CacheFolder, "pool-68.png");
        File.Copy(Repo.PathTo("samples", "gl-cf25-ltr-d-25-shots-600-dpi.png"), copy, overwrite: true);
        var analyzed = PhoneAnalysis.Run(copy, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Null(analyzed.Failure);
        long first = analyzed.SessionId!.Value;
        var record = store.Get(first)!;
        SessionRecord As(string file, string id, string name, string created) => record with
        {
            Id = 0, CreatedUtc = created, DefinitionId = id, SheetName = name, DefinitionJson = File.ReadAllText(Repo.PathTo("targets", file)),
        };

        long c = store.Save(As("GL-CF9-LTR-C.gltd.json", "GL-CF9-LTR-C", "GroupLab 3x3 2 MOA, C Bull, Letter", "2099-03-01T00:00:00Z"));
        long e = store.Save(As("GL-CF9-LTR-E.gltd.json", "GL-CF9-LTR-E", "GroupLab 3x3 2 MOA, E Bull, Letter", "2099-03-02T00:00:00Z"));
        long[] mine = [first, c, e];
        try
        {
            var page = new SessionsPage();
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-compare-loads");
            ById<CheckBox>(page, $"sessions-choose-{c}")!.IsChecked = true;
            ById<CheckBox>(page, $"sessions-choose-{e}")!.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Press(page, "sessions-pool-chosen");

            var view = page.GetLogicalDescendants().OfType<ResultView>().Single();
            Assert.Equal(DrawnAs, ById<TextBlock>(view, "result-pool-drawn-as")?.Text);
            var pool = store.Pools().First(p => p.Sheets.Contains(DataExport.Identity(store.Get(e)!)));
            var (opened, _) = PhonePools.Open(pool.Id);
            Assert.Equal("GroupLab 3x3 2 MOA, C Bull, Letter", opened!.Definition?.Name);
            Assert.Equal(DrawnAs, opened.PoolDrawnAs);

            // Two copies of one sheet print the same bulls: drawn, with no line.
            long again = store.Save(As("GL-CF9-LTR-C.gltd.json", "GL-CF9-LTR-C", "GroupLab 3x3 2 MOA, C Bull, Letter", "2099-03-03T00:00:00Z"));
            mine = [.. mine, again];
            var copies = PhonePools.Save([c, again], SessionPools.Choices(pictures: true), null)!;
            var (same, _) = PhonePools.Open(copies.Id);
            Assert.NotNull(same!.Definition);
            Assert.Null(same.PoolDrawnAs);
        }
        finally
        {
            foreach (var p in store.Pools().Where(p => mine.Any(id => store.Get(id) is { } r && p.Sheets.Contains(DataExport.Identity(r)))).ToList())
            {
                store.DeletePool(p.Id);
            }

            foreach (long id in mine)
            {
                store.Delete(id);
            }

            window.Close();
        }
    }
}
