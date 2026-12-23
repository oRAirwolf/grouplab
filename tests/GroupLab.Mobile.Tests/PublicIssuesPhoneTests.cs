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
