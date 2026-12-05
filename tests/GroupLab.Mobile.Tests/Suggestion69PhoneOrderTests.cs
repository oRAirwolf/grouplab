using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Suggestion 69 (Alan's yes, 2026-12-05): on a phone the result shows the sheet with its holes and Fix holes first, and the figures under
/// it, so what was found is checked before the numbers are read. A big screen on its side keeps the sheet beside the figures (entry 243).
/// </summary>
public class Suggestion69PhoneOrderTests
{
    private static string Words(Button b) => b.Content as string ?? (b.Content as TextBlock)?.Text ?? Avalonia.Automation.AutomationProperties.GetName(b) ?? "";

    [AvaloniaFact]
    public void OnAPhoneTheSheetAndFixHolesComeBeforeTheFigures()
    {
        var window = Entry480FoldTests.Started();
        try
        {
            var view = new ResultView(Entry480FoldTests.Sample(), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
            window.Content = view;
            foreach (var size in Entry480FoldTests.Duo)
            {
                Entry480FoldTests.Fold(window, size);
                Point At(Visual v) => v.TranslatePoint(new Point(0, 0), view) ?? throw new InvalidOperationException("not on the page");
                var sheet = At(view.GetVisualDescendants().OfType<ResultView.SheetPicture>().First());
                var fix = At(view.GetVisualDescendants().OfType<Button>().First(b => Words(b) == "Fix holes"));
                var figures = At(view.GetVisualDescendants().OfType<FiguresView>().First());
                if (size.Width > size.Height)
                {
                    Assert.True(sheet.X < figures.X, $"{size}: on its side the sheet is beside the figures; sheet {sheet}, figures {figures}");
                }
                else
                {
                    Assert.True(sheet.Y < figures.Y, $"{size}: the sheet at {sheet} is not above the figures at {figures}");
                    Assert.True(fix.Y < figures.Y, $"{size}: Fix holes at {fix} is not above the figures at {figures}");
                }
            }

            Assert.DoesNotContain("below", ResultView.Figures(null, UnitSettings.Imperial, null), StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }
}
