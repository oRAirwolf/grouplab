using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.Core.Tests.Marking;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 532 section 3 (issues 95 and 96): a bull set aside as a sighter counts in no figure and no load, and one
/// bull is marked by hand on a sheet that was read, with every other bull left as it was.
/// </summary>
public class SightersAndByHandTests
{
    private static readonly LengthReference Scale = new(new PointD(0, 0), new PointD(100, 0), 1);

    /// <summary>A five by five sheet, bulls an inch apart, a shot 0.03 in right and 0.02 in down of each.</summary>
    private static MarkingSession Sheet()
    {
        var session = new MarkingSession();
        Read(session);
        return session;
    }

    private static List<BullAim> Bulls() => [.. Enumerable.Range(0, 25).Select(i => new BullAim(i, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
        new PointD(100 + (i % 5 * 100), 100 + (i / 5 * 100)), true, new PointD(400 + (i % 5 * 500), 300 + (i / 5 * 500))))];

    private static void Read(MarkingSession session)
    {
        var bulls = Bulls();
        session.LoadDetections(Scale, bulls, [.. bulls.Select(b => (new PointD(b.Image.X + 3, b.Image.Y + 2), (int?)b.Index))], "test");
    }

    private static List<int> On(MarkingSession session, int bull) => [.. session.State.Shots.Where(s => s.IsShot && s.Bull == bull).Select(s => s.Id)];

    [Fact]
    public void ABullSetAsideLeavesTheFiguresAndItsLoadAndComesBack()
    {
        var session = Sheet();
        session.SetExpectedShots(25);
        SheetReading.SetLoad(session, Enumerable.Range(0, 25), "A");
        // A far shot on bull 1, which would open the group if it counted.
        session.MoveShot(On(session, 0)[0], new PointD(130, 130));
        double with = GroupAnalysis.Analyse(session.State).AllShots!.ExtremeSpread!.Value;

        session.SetAsSighters([0, 1], aside: true);
        var state = session.State;
        Assert.Equal(23, state.Shots.Count(s => s.IsShot && !GroupAnalysis.OnSighter(state, s)));
        var report = GroupAnalysis.Analyse(state).AllShots!;
        Assert.Equal(23, report.Shots);
        Assert.True(report.ExtremeSpread!.Value < with);
        Assert.Equal(23, state.ExpectedShots);
        Assert.Null(state.Subgroups!.For(0));
        Assert.Equal("A", state.Subgroups.For(2));
        Assert.Equal("Set aside as sighters, not counted in any load: bulls 1, 2.", SheetReading.SightersLine(state));
        Assert.Contains("2 bulls set aside as sighters", SheetReading.ReadBack(state), StringComparison.Ordinal);

        session.SetAsSighters([0, 1], aside: false);
        Assert.Equal(25, session.State.ExpectedShots);
        Assert.All(session.State.Bulls, b => Assert.True(b is { Scoring: true, SetAside: false }));
        Assert.Equal("", SheetReading.SightersLine(session.State));

        session.Undo();
        Assert.Equal(23, session.State.ExpectedShots);
    }

    [Fact]
    public void ARoundCountThatAlreadyLeftTheSightersOutIsLeftAlone()
    {
        var session = Sheet();
        session.SetExpectedShots(20);
        session.SetAsSighters([0, 1, 2, 3, 4], aside: true);
        Assert.Equal(20, session.State.ExpectedShots);
    }

    [Fact]
    public void NoRowOrColumnChangesItsNumberWhenABullIsSetAside()
    {
        var session = Sheet();
        session.SetAsSighters([0, 5, 6, 7, 8, 9], aside: true);
        var rows = SheetReading.Lines(session.State.Bulls, byRow: true);
        Assert.Equal([1, 3, 4, 5], rows.Select(r => r.Number));
        Assert.Equal([1, 2, 3, 4], rows[0].Bulls);
        // Bull 2 stays in the second column though bull 1 beside it is a sighter now.
        var columns = SheetReading.Lines(session.State.Bulls, byRow: false);
        Assert.Equal([1, 11, 16, 21], columns.First(c => c.Number == 2).Bulls);
        Assert.Equal([10, 15, 20], columns.First(c => c.Number == 1).Bulls);
    }

    [Fact]
    public void TheBullsFiredAtForTheGroupLeaveTheSightersOut()
    {
        var session = Sheet();
        session.SetAssignmentRule(SheetReading.TapFiredAt(session.State, 24));
        session.SetAsSighters([0], aside: true);
        Assert.DoesNotContain(0, session.State.Rule!.Aimed!);
        Assert.StartsWith("GroupLab will read it as: 23 bulls fired at", SheetReading.ReadBack(session.State), StringComparison.Ordinal);
        session.SetAsSighters([0], aside: false);
        Assert.Contains(0, session.State.Rule!.Aimed!);
    }

    [Fact]
    public void OneBullByHandTakesOffOnlyItsOwnFoundHolesAndHoldsWhatIsPlaced()
    {
        var session = Sheet();
        session.MarkByHand(7, true);
        Assert.Empty(On(session, 7));
        Assert.Equal(24, session.State.Shots.Count);

        // Two holes placed there, neither naming the bull: both are its own.
        session.AddShot(new PointD(305, 205));
        session.AddShot(new PointD(296, 198));
        Assert.Equal(2, On(session, 7).Count);
        Assert.Equal(26, session.State.Shots.Count);

        // Reading the picture again puts nothing back on it, and doubles nothing elsewhere.
        Read(session);
        Assert.Equal(2, On(session, 7).Count);
        Assert.True(session.State.Bulls[7].ByHand);
        Assert.Equal(26, session.State.Shots.Count);
        Assert.All(Enumerable.Range(0, 25).Where(b => b != 7), b => Assert.Single(On(session, b)));
    }

    [Fact]
    public void AHoleAPersonAlreadyPlacedOrMovedOnTheBullIsKept()
    {
        var session = Sheet();
        int moved = On(session, 3)[0];
        session.MoveShot(moved, new PointD(404, 104));
        session.MarkByHand(3, true);
        Assert.Equal([moved], On(session, 3));
        session.Undo();
        Assert.False(session.State.Bulls[3].ByHand);
    }

    [Fact]
    public void BothChoicesAreKeptInTheFileAndSurviveASecondReading()
    {
        var session = Sheet();
        session.SetAsSighters([0], aside: true);
        session.MarkByHand(1, true);
        var opened = MarkingFile.Read(MarkingFile.Write(session.State)).State;
        Assert.True(opened.Bulls[0] is { SetAside: true, Scoring: false });
        Assert.True(opened.Bulls[1] is { ByHand: true, Scoring: true });
        Assert.True(opened.Bulls[2] is { SetAside: false, ByHand: false, Scoring: true });

        Read(session);
        Assert.True(session.State.Bulls[0] is { SetAside: true, Scoring: false });
        Assert.True(session.State.Bulls[1].ByHand);
    }

    /// <summary>
    /// On a GroupLab sheet the shots are matched again after every change, one to a bull, so a sighter bull's second and third holes used to be
    /// given to the bulls beside it. Set aside, it takes every hole nearest it, and the other bulls keep theirs.
    /// </summary>
    [Fact]
    public void ASighterBullTakesEveryHoleNearestItAndTheRestKeepTheirs()
    {
        var bulls = Bulls();
        // The page is five tenths of a thousandth to the picture's pixel: x is 5 (image - 20), y is 5 (image - 40).
        var sheet = new SheetReference(new GroupLab.Core.Registration.HomographyMapping(new Homography([5, 0, -100, 0, 5, -200, 0, 0, 1])), "test");
        var holes = bulls.Skip(2).Select(b => new PointD(b.Image.X + 3, b.Image.Y + 2))
            .Concat([new PointD(104, 96), new PointD(112, 108), new PointD(92, 103)]).ToList();
        var result = GroupLab.Core.Detection.ShotAssignment.Assign([.. holes.Select(sheet.Mapping.ToPage)], [.. bulls.Select(b => b.Declared!.Value)], scoring: [.. bulls.Select(b => b.Scoring)]);
        var session = new MarkingSession();
        session.LoadDetections(sheet, bulls, [.. holes.Select((h, i) => new DetectedShot(h, result.Shots[i], 0.3, null))], result, [], "test");

        session.SetAsSighters([0], aside: true);
        // Any change matches again.
        int added = session.AddShot(new PointD(108, 92));
        Assert.Contains(added, On(session, 0));
        Assert.Equal(4, On(session, 0).Count);
        Assert.All(Enumerable.Range(2, 23), b => Assert.Single(On(session, b)));

        // By hand on a neighbor: what is placed there stays there, though every shot is matched again.
        session.MarkByHand(6, true);
        Assert.Empty(On(session, 6));
        session.AddShot(new PointD(205, 205));
        session.AddShot(new PointD(197, 199));
        Assert.Equal(2, On(session, 6).Count);
        Assert.All(Enumerable.Range(2, 23).Where(b => b != 6), b => Assert.Single(On(session, b)));
    }
}
