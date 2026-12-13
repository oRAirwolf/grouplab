using GroupLab.Core.Imaging;

namespace GroupLab.Core.Marking;

/// <summary>
/// A printed grid as the scale for marking by hand, Alan's queue of 2026-12-13 item 1: a store-bought sight-in target's grid is the one
/// true length most of them carry, so the person puts the two ends where grid lines cross, several squares apart along one line, and
/// types how many squares apart they are and one square's size. The scale is an ordinary length, the count times the size, so it is
/// saved and opened as every other length is; counting several squares makes a tap's error a smaller share of it than one square would.
/// The phone and the computer say the same words.
/// </summary>
public static class GridScale
{
    /// <summary>The choice at the scale, beside a known length.</summary>
    public const string Choice = "Use a printed grid";

    /// <summary>The choice back to an ordinary length.</summary>
    public const string Back = "Use a known length instead";

    /// <summary>What to do with the two ends.</summary>
    public const string Says = "Put the crosshair where two grid lines cross and set it; then on another crossing along the same line, several squares away. The further apart, the truer the scale.";

    /// <summary>The computer's words with the length tool in hand, where the ends are tapped rather than set under a crosshair.</summary>
    public const string Taps = "On a printed grid, tap two places where grid lines cross, along one line and several squares apart, then enter how many squares apart they are and one square's size.";

    /// <summary>The first box: a whole number of squares.</summary>
    public const string SquaresLabel = "Squares apart";

    /// <summary>The second box, with the unit after it.</summary>
    public static string SizeLabel(LinearUnit unit) => $"Each square's size, {UnitSettings.Symbol(unit)}";

    /// <summary>What is said when either box does not hold a usable number.</summary>
    public const string Needs = "Type how many squares apart the two ends are, as a whole number, and one square's size.";

    /// <summary>The length between the ends in inches, or null where the squares are not a whole number of one or more, or the size is not above zero.</summary>
    public static double? Inches(double squares, double squareSize, LinearUnit unit) =>
        squares >= 1 && squares <= 1000 && Math.Abs(squares - Math.Round(squares)) < 1e-9 && squareSize > 0 && double.IsFinite(squareSize)
            ? UnitSettings.ToInches(Math.Round(squares) * squareSize, unit)
            : null;

    /// <summary>The scale from two ends on the grid, or null where the numbers will not do (<see cref="Inches"/>) or the ends are one point.</summary>
    public static LengthReference? Reference(PointD a, PointD b, double squares, double squareSize, LinearUnit unit) =>
        Inches(squares, squareSize, unit) is { } inches && (Math.Abs(a.X - b.X) > 1e-9 || Math.Abs(a.Y - b.Y) > 1e-9)
            ? new LengthReference(a, b, inches)
            : null;
}
