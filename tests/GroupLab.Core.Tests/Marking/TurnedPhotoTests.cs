using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.Core.Tests.Marking;

/// <summary>
/// Error report 93, 2026-12-23: a photo lying on its side, turned upright with Rotate left, then its scale, aim and holes marked by hand. The
/// plot and the zero correction had across and up exchanged. Whatever way the file lies, what is up on the screen is up in every figure.
/// </summary>
public class TurnedPhotoTests
{
    private const double Width = 1000, Height = 800;

    /// <summary>Holes as the person sees them, 100 pixels an inch: about an inch right of the aim and two high.</summary>
    private static readonly (double Right, double Up)[] Seen = [(0.9, 2.1), (1.1, 1.9), (1.0, 2.2), (1.05, 1.95), (0.95, 1.85)];

    private static MarkingSession Marked(int turns, Func<Func<double, double, PointD>, MarkingSession, bool> scale, bool onBull)
    {
        var session = new MarkingSession();
        session.Open("photo.jpg");
        session.Rotate(turns);
        PointD At(double right, double up) => ViewRotation.ToImage(new PointD(400 + (100 * right), 400 - (100 * up)), turns, Width, Height);
        if (onBull)
        {
            session.AddBull(At(0, 0));
        }
        else
        {
            session.SetPointOfAim(At(0, 0));
        }

        scale(At, session);
        foreach (var (right, up) in Seen)
        {
            session.AddShot(At(right, up));
        }

        return session;
    }

    private static void IsHighAndRight(MarkingState state)
    {
        var offsets = GroupAnalysis.CompositeOffsets(state, state.Shots);
        for (int i = 0; i < Seen.Length; i++)
        {
            Assert.Equal(Seen[i].Right, offsets[i].X, 6);
            Assert.Equal(-Seen[i].Up, offsets[i].Y, 6);
        }

        var zero = Zeroing.For(state)!;
        Assert.Equal(("down", "left"), (zero.Elevation.Dial, zero.Windage.Dial));
        Assert.Equal(2.0, Math.Abs(zero.Elevation.OffsetInches), 6);
        Assert.Equal(1.0, Math.Abs(zero.Windage.OffsetInches), 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ALengthDrawnOnATurnedPhotoGivesTheGroupAsItIsSeen(int turns) =>
        IsHighAndRight(Marked(turns, (at, s) => { s.SetScale(new LengthReference(at(0, -1), at(2, -1), 2)); return true; }, onBull: false).State);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AScaleDrawnAtTheBullGivesTheGroupAsItIsSeen(int turns)
    {
        IsHighAndRight(Marked(turns, (at, s) => { s.SetBullScale(s.State.Bulls[0].Index, new DrawnLength(at(0, 0), at(1, 0), 1), null); return true; }, onBull: true).State);
        IsHighAndRight(Marked(turns, (at, s) => { s.SetBullScale(s.State.Bulls[0].Index, new DrawnLength(at(0, 0), at(1, 0), 1), new DrawnLength(at(0, 0), at(0, 1), 1)); return true; }, onBull: true).State);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ThePapersFoundCornersStartAtTheTopLeftAsShown(int turns) =>
        IsHighAndRight(Marked(turns, (at, s) =>
        {
            // The finder's order: clockwise from the stored picture's top left.
            PointD[] stored = [new(100, 100), new(700, 100), new(700, 600), new(100, 600)];
            var shown = ViewRotation.CornersAsShown(stored, turns);
            bool odd = turns % 2 != 0;
            s.SetScale(new RectangleReference(shown, odd ? 5 : 6, odd ? 6 : 5));
            return true;
        }, onBull: false).State);

    /// <summary>
    /// Question 123 (b): the rectangle tapped before the photo was turned, whose first corner is then no longer the top left shown; on a
    /// photo a little off square too, where the middle's slope decides.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ARectangleTappedBeforeThePhotoWasTurnedGivesTheGroupAsItIsSeen(int turns)
    {
        PointD[] tapped = [new(100, 100), new(700, 100), new(700, 600), new(100, 600)];
        IsHighAndRight(Marked(turns, (_, s) => { s.SetScale(new RectangleReference(tapped, 6, 5)); return true; }, onBull: false).State);

        PointD[] leaning = [new(130, 100), new(700, 140), new(660, 600), new(100, 560)];
        var state = Marked(turns, (_, s) => { s.SetScale(new RectangleReference(leaning, 6, 5)); return true; }, onBull: false).State;
        Assert.All(GroupAnalysis.CompositeOffsets(state, state.Shots), o => Assert.True(o.X > 0 && o.Y < 0, $"{o} is not high and right"));
        var zero = Zeroing.For(state)!;
        Assert.Equal(("down", "left"), (zero.Elevation.Dial, zero.Windage.Dial));
    }

    /// <summary>A recognized store-bought target's own top is known, so its figures keep it however the photo is turned.</summary>
    [Fact]
    public void ARecognizedTargetKeepsItsOwnTop()
    {
        PointD[] corners = [new(100, 100), new(700, 100), new(700, 600), new(100, 600)];
        var session = Marked(0, (_, s) => { s.SetScale(new RectangleReference(corners, 6, 5) { PrintedTarget = "a printed target" }); return true; }, onBull: false);
        IsHighAndRight(session.State);
        session.Rotate(1);
        IsHighAndRight(session.State);
    }
}
