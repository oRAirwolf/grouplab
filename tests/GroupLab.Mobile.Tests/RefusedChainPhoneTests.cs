using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.Core.Detection;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile.Tests;

/// <summary>Alan, 2026-12-23: when a long chain of shots moved to the next bull is refused, the phone's result says which two bulls to look at.</summary>
public class RefusedChainPhoneTests
{
    [AvaloniaFact]
    public void TheResultSaysWhichTwoBullsToLookAt()
    {
        var window = Entry480FoldTests.Started();
        try
        {
            var plain = Entry480FoldTests.Sample();
            var chained = plain with { State = plain.State with { Assignment = plain.State.Assignment! with { Refused = new RefusedChain(plain.State.Bulls[0].Index, plain.State.Bulls[1].Index, 4) } } };
            foreach (var (result, said) in new[] { (plain, false), (chained, true) })
            {
                var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
                window.Content = view;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(said, view.GetVisualDescendants().OfType<Avalonia.Controls.TextBlock>().Any(t => t.Text?.Contains(" has no hole and bull ", StringComparison.Ordinal) == true));
            }
        }
        finally
        {
            window.Close();
        }
    }
}
