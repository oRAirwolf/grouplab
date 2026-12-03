using GroupLab.Core.Marking;
using GroupLab.Core.Records;
using GroupLab.Core.Tests.Support;

namespace GroupLab.Core.Tests.Records;

/// <summary>
/// Report 57's suggestion, Alan's yes to the general case (2026-11-24): the planner the computer's and the phone's Pool the chosen share.
/// Sheets of one set read as the set, a loose sheet with the set's bulls stands in, anything else pools as separate sheets in the order
/// ticked, and only one loose sheet, different distances or different calibers are refused.
/// </summary>
public class ChosenPoolsTests
{
    private static SessionRecord Sheet(string file, string id, int? setSheet, double distance = 3600, double calibre = 0.308)
    {
        var state = new MarkingState(null, null, null, [], [], 1, Calibre: Calibre.Of(calibre), ShotDistanceInches: distance, SetSheet: setSheet);
        return new SessionRecord(0, "2026-11-24T00:00:00Z", "2026-11-24", file, id, File.ReadAllText(Repo.PathTo("targets", file)), distance, null, null, null,
            calibre, MarkingFile.Write(state), 0, null, null, null, null, null, null, null);
    }

    [Fact]
    public void SheetsOfOneSetReadAsTheSet()
    {
        var plan = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 0), Sheet("GL-CF9-T-C.gltd.json", "SET", 2)]);
        Assert.Equal(ChosenPoolKind.Set, plan.Kind);
        Assert.NotNull(plan.Set);
    }

    /// <summary>
    /// Error report 66: two printed copies of sheet 3 of one set, relabelled and shot as one load, pooled as one sheet read twice, so only the
    /// last showed. Two different pictures of one sheet of a set are two sheets and pool separately; one picture ticked twice still counts once.
    /// </summary>
    [Fact]
    public void TwoPicturesOfOneSheetOfASetPoolAsSeparateSheets()
    {
        var copies = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 2) with { ImageSha256 = "first" }, Sheet("GL-CF9-T-C.gltd.json", "SET", 2) with { ImageSha256 = "second" }]);
        Assert.Equal(ChosenPoolKind.Mixed, copies.Kind);
        Assert.Equal(2, copies.Records.Count);
        Assert.StartsWith("Two different pictures ticked are both sheet 3 of ", copies.Words, StringComparison.Ordinal);
        Assert.Contains("The 2 sheets are pooled as separate sheets", copies.Words, StringComparison.Ordinal);

        var withTheRest = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 0) with { ImageSha256 = "a" }, Sheet("GL-CF9-T-C.gltd.json", "SET", 0) with { ImageSha256 = "b" },
            Sheet("GL-CF9-T-C.gltd.json", "SET", 2) with { ImageSha256 = "c" }, Sheet("GL-CF9-T-C.gltd.json", "SET", 2) with { ImageSha256 = "d" }]);
        Assert.Equal(ChosenPoolKind.Mixed, withTheRest.Kind);
        Assert.StartsWith("Sheets 1 and 3 of ", withTheRest.Words, StringComparison.Ordinal);

        var rescanned = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 2) with { ImageSha256 = "same" }, Sheet("GL-CF9-T-C.gltd.json", "SET", 2) with { ImageSha256 = "same" }]);
        Assert.Equal(ChosenPoolKind.Set, rescanned.Kind);
    }

    /// <summary>Entry 521: the rows ticked keep the order they were ticked in; one unticked and ticked again goes to the end.</summary>
    [Fact]
    public void TickedRowsKeepTheOrderTheyWereTickedIn()
    {
        var chosen = new List<long>();
        foreach (long id in new long[] { 3, 1, 2 })
        {
            SessionPools.Tick(chosen, id, true);
        }

        Assert.Equal([3, 1, 2], chosen);
        SessionPools.Tick(chosen, 2, true);
        Assert.Equal([3, 1, 2], chosen);
        SessionPools.Tick(chosen, 1, false);
        SessionPools.Tick(chosen, 1, true);
        Assert.Equal([3, 2, 1], chosen);
        SessionPools.Tick(chosen, 3, false);
        Assert.Equal([2, 1], chosen);
    }

    [Fact]
    public void ALooseSheetWithTheSetsBullsStandsInAndOneTooManyPoolsAsSeparateSheets()
    {
        var standIn = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 0), Sheet("GL-CF9-LTR-C.gltd.json", "LOOSE", null)]);
        Assert.Equal(ChosenPoolKind.StandIn, standIn.Kind);
        Assert.Equal([1, 2], standIn.StandIn!.Places);

        var full = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 0), Sheet("GL-CF9-T-C.gltd.json", "SET", 1), Sheet("GL-CF9-T-C.gltd.json", "SET", 2),
            Sheet("GL-CF9-LTR-C.gltd.json", "LOOSE", null)]);
        Assert.Equal(ChosenPoolKind.Mixed, full.Kind);
        Assert.StartsWith("Every sheet of ", full.Words, StringComparison.Ordinal);
        Assert.Contains("The 4 sheets are pooled as separate sheets", full.Words, StringComparison.Ordinal);
    }

    [Fact]
    public void DifferentDesignsAndLooseSheetsOfOneDesignPoolAsSeparateSheets()
    {
        var mixed = ChosenPools.Plan([Sheet("GL-CF9-T-C.gltd.json", "SET", 0), Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null)]);
        Assert.Equal(ChosenPoolKind.Mixed, mixed.Kind);
        Assert.Equal(PoolRefusal.Mixed(2), mixed.Words);

        var loose = ChosenPools.Plan([Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null), Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null, distance: 3600.2)]);
        Assert.Equal(ChosenPoolKind.Mixed, loose.Kind);
        Assert.Equal("2 pictures pooled", ChosenPools.MixedComposite(loose).SheetLabel);
    }

    [Fact]
    public void OneLooseSheetDifferentDistancesAndDifferentCalibresAreRefused()
    {
        Assert.Equal(PoolRefusal.NothingTicked, ChosenPools.Plan([]).Words);
        Assert.Equal(PoolRefusal.OneSheet, ChosenPools.Plan([Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null)]).Words);
        var far = ChosenPools.Plan([Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null), Sheet("GL-CF9-LTR-C.gltd.json", "LOOSE", null, distance: 3937)]);
        Assert.Equal(ChosenPoolKind.Refused, far.Kind);
        Assert.Equal(PoolRefusal.DifferentDistances, far.Words);
        var small = ChosenPools.Plan([Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null), Sheet("GL-CF9-LTR-C.gltd.json", "LOOSE", null, calibre: 0.224)]);
        Assert.Equal(PoolRefusal.DifferentCalibres, small.Words);
    }
}
