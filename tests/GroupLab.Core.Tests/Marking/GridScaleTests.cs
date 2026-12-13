using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;

namespace GroupLab.Core.Tests.Marking;

/// <summary>Alan's queue of 2026-12-13 item 1: a printed grid as the scale, the squares apart times one square's size.</summary>
public class GridScaleTests
{
    [Fact]
    public void TheLengthIsTheSquaresTimesTheSize()
    {
        Assert.Equal(4, GridScale.Inches(4, 1, LinearUnit.Inch)!.Value, 9);
        Assert.Equal(2.5, GridScale.Inches(5, 0.5, LinearUnit.Inch)!.Value, 9);
        // Ten 1 cm squares are 10 cm, kept in inches as every scale is.
        Assert.Equal(10 / 2.54, GridScale.Inches(10, 1, LinearUnit.Centimetre)!.Value, 9);
        Assert.Equal(60 / 25.4, GridScale.Inches(6, 10, LinearUnit.Millimetre)!.Value, 9);

        var scale = GridScale.Reference(new PointD(100, 200), new PointD(500, 200), 4, 1, LinearUnit.Inch)!;
        Assert.Equal(new PointD(1, 2), scale.ToTarget(new PointD(100, 200)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(2.5, 1)]
    [InlineData(-3, 1)]
    [InlineData(4, 0)]
    [InlineData(4, -1)]
    [InlineData(4, double.NaN)]
    [InlineData(4, double.PositiveInfinity)]
    public void ANumberThatWillNotDoGivesNoScale(double squares, double size)
    {
        Assert.Null(GridScale.Inches(squares, size, LinearUnit.Inch));
        Assert.Null(GridScale.Reference(new PointD(0, 0), new PointD(100, 0), squares, size, LinearUnit.Inch));
    }

    [Fact]
    public void TwoEndsOnOnePointGiveNoScale() =>
        Assert.Null(GridScale.Reference(new PointD(50, 50), new PointD(50, 50), 4, 1, LinearUnit.Inch));
}
