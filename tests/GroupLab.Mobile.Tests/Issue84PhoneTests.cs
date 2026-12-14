using System.Collections.Immutable;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Statistics;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Issue 84 and request 128 (Alan's yes, 2026-12-14): Fudd buster mode on the phone says in two sentences what it shows, under the title
/// and the credit, before its three sections, in the same words as the computer's window.
/// </summary>
public class Issue84PhoneTests
{
    [AvaloniaFact]
    public void FuddBusterSaysWhatItShowsBeforeItsSections()
    {
        var shots = Enumerable.Range(0, 25)
            .Select(i => new MarkedShot(i + 1, new PointD(1000 + (37 * (i % 5)), 1000 + (29 * (i / 5))), ShotProvenance.Automatic))
            .ToImmutableList();
        var state = new MarkingState(null, null, null, [], shots, shots.Count + 1);
        var page = new FuddBusterPage(state, UnitSettings.Imperial, () => { });
        var words = page.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToList();
        int summary = words.IndexOf(FuddBusterWords.Summary);
        Assert.True(summary >= 0, "the summary is on the page");
        Assert.True(summary > words.IndexOf(FuddBusterWords.Credit), "the summary comes after the credit");
        int sections = words.FindIndex(w => w.StartsWith("Three shots from the same rifle", StringComparison.Ordinal) || w.StartsWith("It needs at least", StringComparison.Ordinal));
        Assert.True(sections < 0 || summary < sections, "the summary comes before the sections");
    }
}
