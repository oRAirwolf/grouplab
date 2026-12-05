using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;

namespace GroupLab.App.Tests;

/// <summary>
/// Suggestion 68 (Alan's yes, 2026-12-05): a C bull sheet and an E bull sheet of the 3x3 2 MOA layout, ticked in that order and pooled,
/// open drawn as the C bull sheet, the first ticked, with the line saying so under Pool the chosen and in the status bar, and the same
/// when the saved pool is opened again.
/// </summary>
public class Suggestion68PoolTests
{
    private static string Target(string file, [System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "targets", file));

    private const string DrawnAs = "Drawn as GroupLab 3x3 2 MOA, C Bull, Letter; the other sheets' bulls have another shape.";

    [AvaloniaFact]
    public void ACBullAndAnEBullSheetPoolDrawnAsTheFirstTickedAndSaySo()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            window.CalibreAnswered();
            window.Analyse();
            var saved = window.Sessions!.Get(window.CurrentSession!.Value)!;
            SessionRecord As(string file, string id, string name, string created) => saved with
            {
                Id = 0, CreatedUtc = created, DefinitionId = id, SheetName = name, DefinitionJson = File.ReadAllText(Target(file)),
            };

            long c = window.Sessions.Save(As("GL-CF9-LTR-C.gltd.json", "GL-CF9-LTR-C", "GroupLab 3x3 2 MOA, C Bull, Letter", "2099-01-01T00:00:00Z"));
            long e = window.Sessions.Save(As("GL-CF9-LTR-E.gltd.json", "GL-CF9-LTR-E", "GroupLab 3x3 2 MOA, E Bull, Letter", "2099-01-02T00:00:00Z"));

            window.ShowSessions();
            Dispatcher.UIThread.RunJobs();
            window.ChooseSession(c, true);
            window.ChooseSession(e, true);
            window.PoolChosen();
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(DrawnAs, window.PoolText);
            Assert.True(window.ShowingPool);
            Assert.True(window.Thumbnail.IsVisible);
            Assert.StartsWith(DrawnAs, window.StatusText, StringComparison.Ordinal);

            // Saved as a pool of pictures when the tab is accepted, and opened again drawn the same, saying so.
            window.BackToEditor();
            window.CalibreAnswered();
            window.Analyse();
            Dispatcher.UIThread.RunJobs();
            var pool = Assert.Single(window.Sessions.Pools());
            window.OpenSavedPool(pool.Id);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.Thumbnail.IsVisible);
            Assert.Contains(DrawnAs, window.StatusText, StringComparison.Ordinal);
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
