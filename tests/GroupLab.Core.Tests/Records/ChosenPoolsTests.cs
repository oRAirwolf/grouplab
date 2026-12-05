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

    /// <summary>
    /// Error report 68: two copies of one sheet of a set, pooled as separate sheets, opened as "Marked by hand" with no bull drawn. Sheets of
    /// one design, or of designs with the same bulls ring for ring, keep the first sheet's design; different bulls, or a sheet with no design,
    /// still draw none.
    /// </summary>
    [Fact]
    public void SheetsWithTheSameBullsPooledAsSeparateSheetsKeepTheirDesign()
    {
        var copies = SessionPools.PicturesDesign([Sheet("GL-CF9-T-C.gltd.json", "SET", 2), Sheet("GL-CF9-T-C.gltd.json", "SET", 2)]);
        Assert.NotNull(copies);
        Assert.NotNull(copies.Tiling);

        var looseOfOneDesign = SessionPools.PicturesDesign([Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null), Sheet("GL-CF25-LTR-D-C.gltd.json", "OTHER", null)]);
        Assert.NotNull(looseOfOneDesign);

        var setAndLoose = SessionPools.PicturesDesign([Sheet("GL-CF9-LTR-C.gltd.json", "LOOSE", null), Sheet("GL-CF9-T-C.gltd.json", "SET", 2)]);
        Assert.NotNull(setAndLoose);
        Assert.Null(setAndLoose.Tiling);

        // The same design printed in red keeps the first sheet's design; a stand-in still needs the set's own inks.
        var black = Sheet("GL-CF9-LTR-C.gltd.json", "BLACK", null);
        var red = black with { DefinitionId = "RED", DefinitionJson = black.DefinitionJson!.Replace("\"black\"", "\"red\"", StringComparison.Ordinal).Replace("#000000", "#C00000", StringComparison.Ordinal) };
        Assert.NotNull(SessionPools.PicturesDesign([black, red]));
        Assert.NotEqual(black.DefinitionJson, red.DefinitionJson);

        Assert.Null(SessionPools.PicturesDrawing([Sheet("GL-CF9-LTR-C.gltd.json", "C", null), Sheet("GL-CF9-LTR-C.gltd.json", "C", null)]).Words);
        Assert.Null(SessionPools.PicturesDesign([Sheet("GL-CF9-LTR-C.gltd.json", "C", null), Sheet("GL-CF25-LTR-D-C.gltd.json", "D", null)]));
        Assert.Null(SessionPools.PicturesDesign([Sheet("GL-CF9-LTR-C.gltd.json", "C", null), Sheet("GL-CF9-LTR-C.gltd.json", "C", null) with { DefinitionJson = null }]));
        Assert.Null(SessionPools.PicturesDesign([]));
    }

    /// <summary>
    /// Suggestion 68 (Alan's yes, 2026-12-05): a C bull sheet and an E bull sheet of the 3x3 2 MOA layout have their bulls in the same places
    /// with another shape, so the pool is drawn as the first sheet ticked and says so; a bull moved, or another page, draws nothing.
    /// </summary>
    [Fact]
    public void BullsInTheSamePlacesWithAnotherShapeAreDrawnAsTheFirstSheetTickedAndSaySo()
    {
        var c = Sheet("GL-CF9-LTR-C.gltd.json", "C", null);
        var e = Sheet("GL-CF9-LTR-E.gltd.json", "E", null);
        var (design, words) = SessionPools.PicturesDrawing([c, e, c]);
        Assert.Equal("GroupLab 3x3 2 MOA, C Bull, Letter", design!.Name);
        Assert.Equal("Drawn as GroupLab 3x3 2 MOA, C Bull, Letter; the other sheets' bulls have another shape.", words);
        Assert.Equal("GroupLab 3x3 2 MOA, E Bull, Letter", SessionPools.PicturesDesign([e, c])!.Name);

        // A bull an inch to the side, as an option that moves a bull would put it, is not the same places.
        var moved = e with { DefinitionJson = e.DefinitionJson!.Replace("\"x\": 446", "\"x\": 700", StringComparison.Ordinal) };
        Assert.NotEqual(e.DefinitionJson, moved.DefinitionJson);
        Assert.Equal((null, null), SessionPools.PicturesDrawing([c, moved]));
        Assert.False(SetPool.SameBullPlaces(SessionPools.PicturesDesign([e])!, SessionPools.PicturesDesign([moved])!));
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
