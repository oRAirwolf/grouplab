using GroupLab.Core.Detection;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Registration;
using SheetReading = GroupLab.Core.Marking.SheetReading;

namespace GroupLab.Core.Tests.Marking;

/// <summary>
/// Question 124 (a), Alan's yes of 2026-12-26 (issue 101): a bull tapped under "Some bulls took two or more" keeps every hole nearest it,
/// however many, while no other tapped bull is short of its two. The page is its own picture, one pixel to one dmm, bulls 500 dmm apart.
/// </summary>
public class TwoOrMoreTests
{
    private static readonly SheetReference Page = new(new HomographyMapping(new Homography([1, 0, 0, 0, 1, 0, 0, 0, 1])), "test sheet");

    /// <summary>Holes at a bull, in a ring round it wide enough to be separate holes and close enough to be nobody else's.</summary>
    private static IEnumerable<PointD> At(BullAim bull, int holes) => Enumerable.Range(0, holes)
        .Select(i => new PointD(bull.Image.X + (90 * Math.Cos(i * 2.4)), bull.Image.Y + (90 * Math.Sin(i * 2.4))));

    private static MarkingSession Sheet(int side, params (int Bull, int Holes)[] fired)
    {
        BullAim[] bulls = [.. Enumerable.Range(0, side * side).Select(i =>
        {
            var at = new PointD(500 + (i % side * 500), 500 + (i / side * 500));
            return new BullAim(i, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), at, Declared: at);
        })];
        return Load(bulls, [.. fired.SelectMany(f => At(bulls[f.Bull], f.Holes))]);
    }

    private static MarkingSession Load(BullAim[] bulls, PointD[] shots)
    {
        var assignment = ShotAssignment.Assign(shots, [.. bulls.Select(b => b.Declared!.Value)]);
        var session = new MarkingSession();
        session.LoadDetections(Page, bulls, [.. shots.Select((p, i) => new DetectedShot(p, assignment.Shots[i]))], assignment, [], "test");
        return session;
    }

    private static void Tap(MarkingSession session, params int[] bulls)
    {
        foreach (int bull in bulls)
        {
            session.SetAssignmentRule(SheetReading.TapDoubled(session.State, bull));
        }
    }

    private static Dictionary<int, int> Held(MarkingSession session) =>
        session.State.Shots.Where(s => s.IsShot).GroupBy(s => s.Bull ?? -1).ToDictionary(g => g.Key, g => g.Count());

    [Fact]
    public void ATappedBullKeepsItsThirdShot()
    {
        var session = Sheet(5, (0, 1), (1, 1), (12, 1), (6, 3));
        Tap(session, 6);
        Assert.Equal(new Dictionary<int, int> { [0] = 1, [1] = 1, [12] = 1, [6] = 3 }, Held(session));
        Assert.DoesNotContain(ReviewQueue.For(session.State, false), i => i.Kind == ReviewKind.Doubled);
        Assert.All(session.State.Assignment!.Shots, s => Assert.Equal(s.NearestBull, s.Bull));
    }

    /// <summary>The sheet of issue 101: seven, three and ten shots on three bulls.</summary>
    [Fact]
    public void SevenThreeAndTenStayWhereTheyWereFired()
    {
        var session = Sheet(5, (6, 7), (8, 3), (18, 10));
        Tap(session, 6, 8, 18);
        Assert.Equal(new Dictionary<int, int> { [6] = 7, [8] = 3, [18] = 10 }, Held(session));
        Assert.Contains("3 of them with two or more shots", SheetReading.ReadBack(session.State), StringComparison.Ordinal);
    }

    [Fact]
    public void FourOnEachOfTwoTappedBullsDoNotSpread()
    {
        var session = Sheet(3, (3, 4), (5, 4));
        Tap(session, 3, 5);
        Assert.Equal(new Dictionary<int, int> { [3] = 4, [5] = 4 }, Held(session));
    }

    /// <summary>Two on each of two bulls, one of them strayed nearest the other: the tapped bull that is short still gets its second back.</summary>
    [Fact]
    public void AStrayGoesBackToATappedBullThatIsShort()
    {
        var plain = Sheet(3);
        BullAim[] bulls = [.. plain.State.Bulls];
        var session = Load(bulls, [.. At(bulls[3], 2), .. At(bulls[4], 1), new PointD(bulls[3].Image.X + 240, bulls[3].Image.Y)]);
        Tap(session, 3, 4);
        Assert.Equal(new Dictionary<int, int> { [3] = 2, [4] = 2 }, Held(session));
    }

    /// <summary>A bull a person already gave two shots to is still open to the others nearest it, and what was chosen stays chosen.</summary>
    [Fact]
    public void ShotsAlreadyChosenForATappedBullCountTowardsItsTwo()
    {
        var session = Sheet(5, (6, 4));
        Tap(session, 6);
        var ids = session.State.Shots.Select(s => s.Id).ToList();
        session.AssignBull(ids[0], 6);
        session.AssignBull(ids[1], 6);
        Assert.Equal(new Dictionary<int, int> { [6] = 4 }, Held(session));
    }

    /// <summary>A tapped bull holding five hides no missing shot: the count the sheet expects goes up with it.</summary>
    [Fact]
    public void TheExtraShotsDoNotHideABullWithNone()
    {
        var session = Sheet(3, (0, 1), (1, 1), (2, 1), (3, 1), (4, 5), (5, 1), (6, 1), (7, 1));
        Tap(session, 4);
        var count = Assert.Single(ReviewQueue.For(session.State, false), i => i.Kind == ReviewKind.Count);
        Assert.Contains("takes 13 shots and 12 are marked", count.Sentence, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherBullsAreStillMatchedOneToOne()
    {
        var plain = Sheet(3);
        BullAim[] bulls = [.. plain.State.Bulls];
        // Two holes at bull 1 and none at bull 2: the second still goes to bull 2, beside a tapped bull that took three.
        var session = Load(bulls, [bulls[0].Image, new PointD(bulls[0].Image.X + 230, bulls[0].Image.Y), .. At(bulls[4], 3)]);
        Tap(session, 4);
        Assert.Equal(new Dictionary<int, int> { [0] = 1, [1] = 1, [4] = 3 }, Held(session));
    }
}
