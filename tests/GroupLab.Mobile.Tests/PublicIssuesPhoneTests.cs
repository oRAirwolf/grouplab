using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile.Tests;

/// <summary>The wishes from the public GitHub issues 2 to 5 that Alan said yes to on 2026-12-23, on the phone.</summary>
public class PublicIssuesPhoneTests
{
    private static readonly TestPhone ThePhone = new();

    private static readonly PointD[] Group = [new(0.3, 0.1), new(0.1, -0.2), new(0.5, 0.2), new(0.2, 0.3), new(0.4, -0.1), new(3, 2)];

    private static void Started()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }
    }

    /// <summary>Issue 2, point 5: the load's form on the phone keeps a price per shot and a batch number.</summary>
    [AvaloniaFact]
    public void ALoadKeepsItsPriceAndBatchFromThePhonesForm()
    {
        Started();
        var store = PhoneAnalysis.Store();
        var before = store.LoadBook();
        var window = new Window { Width = 402, Height = 874 };
        window.Show();
        try
        {
            store.SaveBook(RecordBook.Empty.With(new Load("Factory 140", null) { PricePerShot = 1.85, BatchNumber = "L24-117B" }));
            var page = new BallisticsPage(openForm: "load");
            window.Content = page;
            Dispatcher.UIThread.RunJobs();
            var boxes = page.GetLogicalDescendants().OfType<TextBox>().ToList();
            var price = Assert.Single(boxes, b => b.Text == "1.85");
            var batch = Assert.Single(boxes, b => b.Text == "L24-117B");
            price.Text = "2.1";
            batch.Text = " L25-003 ";
            page.GetLogicalDescendants().OfType<Button>().First(b => (b.Content as string ?? (b.Content as TextBlock)?.Text) == "Keep this load").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            var kept = store.LoadBook().FindLoad("Factory 140")!;
            Assert.Equal((2.1, "L25-003"), (kept.PricePerShot!.Value, kept.BatchNumber));
        }
        finally
        {
            store.SaveBook(before);
            window.Close();
        }
    }

    /// <summary>Issue 4: the chip is offered only where a shot is left out, and hides it on the plot, whose key counts it.</summary>
    [AvaloniaFact]
    public void AShotLeftOutOfTheCountCanBeHiddenFromThePhonesPlot()
    {
        Started();
        var before = Phone.Settings.LoadPlotMarks();
        var state = ShotCsv.Marking(Group, 3600);
        var plot = new CompositePlot();
        plot.Show(state, null, UnitSettings.Imperial, id => id.ToString(), b => b.ToString());
        var figures = new FiguresView(state, UnitSettings.Imperial, plot, null);
        var window = new Window { Width = 412, Height = 915, Content = figures };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Button? Chip() => figures.GetLogicalDescendants().OfType<Button>().SingleOrDefault(b => Equals(b.Content, "Hide not counted (1)"));
            Assert.Null(Chip());

            state = state with { Shots = [.. state.Shots.Select((s, i) => i == 5 ? s with { Exclusion = ExclusionReason.ByShooter } : s)] };
            plot.Show(state, null, UnitSettings.Imperial, id => id.ToString(), b => b.ToString());
            figures.Show(state, UnitSettings.Imperial);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(6, plot.DrawnNow.Count);
            Chip()!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(5, plot.DrawnNow.Count);
            Assert.Contains("1 not counted, hidden", plot.Legend);
            Assert.True(Phone.Settings.LoadPlotMarks().HideLeftOut);
        }
        finally
        {
            Phone.Settings.SavePlotMarks(before);
            window.Close();
        }
    }
}
