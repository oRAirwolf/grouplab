using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.Core.Tests.Marking;

/// <summary>NOTES-FROM-PLANNING.md entry 535 section 2, Marks A: which bulls are drawn as sighters or as marked by hand, and where their tags go.</summary>
public class BullLooksTests
{
    private static readonly LengthReference Scale = new(new PointD(0, 0), new PointD(100, 0), 1);

    private static MarkingSession Sheet()
    {
        var session = new MarkingSession();
        var bulls = Enumerable.Range(0, 9).Select(i => new BullAim(i, $"{i + 1}", new PointD(100 + (i % 3 * 150), 100 + (i / 3 * 150)), true, new PointD(400 + (i % 3 * 500), 300 + (i / 3 * 500)))).ToList();
        session.LoadDetections(Scale, bulls, [.. bulls.Select(b => (new PointD(b.Image.X + 3, b.Image.Y + 2), (int?)b.Index))], "test");
        return session;
    }

    private static BullPrint Print() => new(Enumerable.Range(0, 9).ToDictionary(i => i, _ => 0.4), Enumerable.Range(0, 9).ToDictionary(i => i, _ => new TagBox(-0.6, -0.05, 0.1, 0.1)));

    private static IReadOnlyList<PlacedLook> Place(MarkingState state, params TagHole[] holes) => BullLooks.Place(state, Print(), p => p, _ => (40, 12), holes);

    [Fact]
    public void ASheetWithNeitherHasNoTagsAndNoKey()
    {
        var state = Sheet().State;
        Assert.Empty(Place(state));
        Assert.Equal("", BullLooks.Key(state));
    }

    [Fact]
    public void ASighterAndABullMarkedByHandAreTaggedStraightUnderTheirRings()
    {
        var session = Sheet();
        session.SetAsSighters([0], aside: true);
        session.MarkByHand(4, true);
        var looks = Place(session.State);
        Assert.Equal([(0, BullLook.Sighter, "Sighter"), (4, BullLook.ByHand, "By hand")], looks.Select(l => (l.Index, l.Look, l.Word)));
        Assert.All(looks, l =>
        {
            Assert.Equal(l.At.X, l.Tag.Centre.X, 6);
            Assert.Equal(40, l.Ring, 6);
            Assert.Equal(l.At.Y + 40 + MarkTags.Gap, l.Tag.Y, 6);
        });
        Assert.Equal("Gray: sighters, counted in no load and no figure. Blue: the holes of a bull marked by hand.", BullLooks.Key(session.State));
        Assert.Equal(BullLook.Sighter, BullLooks.Of(session.State, session.State.Shots.First(s => s.Bull == 0)));
        Assert.Equal(BullLook.Found, BullLooks.Of(session.State, session.State.Shots.First(s => s.Bull == 1)));
    }

    [Fact]
    public void ABullSetAsideAndMarkedByHandIsASighter()
    {
        var session = Sheet();
        session.MarkByHand(0, true);
        session.SetAsSighters([0], aside: true);
        Assert.Equal(BullLook.Sighter, Assert.Single(Place(session.State)).Look);
    }

    [Fact]
    public void TheTagMovesOffAHoleAndOffAPrintedNumber()
    {
        var session = Sheet();
        session.SetAsSighters([4], aside: true);
        var under = new TagHole(1, new PointD(250, 298), 8, 4, 0, 0);
        var above = new TagHole(2, new PointD(250, 202), 8, 4, 0, 0);
        var tag = Assert.Single(Place(session.State, under, above)).Tag;
        Assert.False(tag.Overlaps(under.At, under.Radius));
        Assert.False(tag.Overlaps(above.At, above.Radius));
        // The printed number of its own bull, 0.6 in left of the center, 0.1 in square.
        Assert.False(tag.Overlaps(new TagBox(190, 245, 10, 10)));
    }

    [Fact]
    public void TheAnswerInTheCardIsTheQuestionsOwnWords()
    {
        var session = Sheet();
        Assert.Equal("One shot on each bull I used", SheetReading.Answer(session.State));
        session.SetAssignmentRule(SheetReading.TapDoubled(session.State, 0));
        Assert.Equal("Some bulls took two or more", SheetReading.Answer(session.State));
        session.SetAssignmentRule(SheetReading.Choose(session.State, ShotPattern.Nearest));
        Assert.Equal("Every hole to its nearest bull", SheetReading.Answer(session.State));
    }
}
