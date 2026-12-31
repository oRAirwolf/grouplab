using System.Globalization;
using System.Text.RegularExpressions;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Reporting;
using GroupLab.Core.Statistics;

namespace GroupLab.Core.Tests.Marking;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 538, Alan: an elevation or windage adjustment is shown as an angle and as a length at the shot distance, for a
/// ballistic app such as Applied Ballistics that takes a profile's elevation offset in inches or centimeters.
/// </summary>
public partial class Entry538Tests
{
    private static readonly PointD[] Group = [new(0.03, 0.01), new(0.01, -0.02), new(0.05, 0.02), new(0.02, 0.03), new(0.04, -0.01), new(0.025, 0.005)];

    /// <summary>A tight group about 1 in right and 2 in low of its aim, so both axes are worth dialing.</summary>
    private static MarkingState Off(double? distanceInches, Rifle? rifle = null) =>
        ShotCsv.Marking([.. Group.Select(p => new PointD(p.X + 1, p.Y + 2))], distanceInches) with { Rifle = rifle };

    [GeneratedRegex(@"(?<angle>\d+\.\d+) (?<unit>MOA|mil|SMOA) (?:up|left) \((?<length>\d+\.\d+) (?<linear>in|cm) at (?<at>[\d.]+) (?<distance>yd|m)\)")]
    private static partial Regex Both();

    /// <summary>What one of the angle subtends at one of the distance, from its definition and not from GroupLab's own conversion.</summary>
    private static double InchesAt(AngularUnit unit, double inches) => unit switch
    {
        AngularUnit.Moa => inches * Math.Tan(Math.PI / 180 / 60),
        AngularUnit.Smoa => inches / 3600,
        _ => inches / 1000,
    };

    [Theory]
    [InlineData(AngularUnit.Moa, false, 50)]
    [InlineData(AngularUnit.Moa, true, 50)]
    [InlineData(AngularUnit.Mrad, false, 100)]
    [InlineData(AngularUnit.Mrad, true, 100)]
    [InlineData(AngularUnit.Smoa, false, 200)]
    [InlineData(AngularUnit.Smoa, true, 200)]
    public void TheLengthIsTheAngleAtTheDistanceInBothUnitSystems(AngularUnit angular, bool metric, double far)
    {
        var units = (metric ? UnitSettings.Metric : UnitSettings.Imperial) with { Angular = angular };
        double inches = UnitSettings.DistanceToInches(far, units.Distance);
        var state = Off(inches);
        string dial = ZeroWords.For(Zeroing.For(state)!, state, units).Verdict;
        string page = string.Join(" ", ResultWords.ZeroFrom(state, units).Axes);
        string carried = ResultWords.ZeroOffsetFor(state, units)!.Words;
        foreach (string text in new[] { dial, page, carried })
        {
            var said = Both().Matches(text);
            Assert.Equal(2, said.Count);
            foreach (Match one in said)
            {
                double Read(string name) => double.Parse(one.Groups[name].Value, CultureInfo.InvariantCulture);
                Assert.Equal(UnitSettings.Symbol(angular), one.Groups["unit"].Value);
                Assert.Equal(metric ? "cm" : "in", one.Groups["linear"].Value);
                Assert.Equal(metric ? "m" : "yd", one.Groups["distance"].Value);
                Assert.Equal(far, Read("at"));
                // The angle is shown to hundredths, so the two agree to half of one, and half of the length's own last digit.
                double per = UnitSettings.FromInches(InchesAt(angular, inches), units.Linear);
                Assert.InRange(Math.Abs((Read("angle") * per) - Read("length")), 0, (0.00501 * per) + 0.0051);
            }
        }
    }

    [Fact]
    public void WithNoDistanceNothingIsGuessed()
    {
        var state = Off(null);
        string dial = ZeroWords.For(Zeroing.For(state)!, state, UnitSettings.Imperial).Verdict;
        Assert.Equal("Dial left and up by the figures above.", dial);
        Assert.DoesNotContain(ResultWords.ZeroFrom(state, UnitSettings.Imperial).Axes, a => a.Contains(" at ", StringComparison.Ordinal) || a.Contains("MOA", StringComparison.Ordinal));
        Assert.Equal("1.000 in up", UnitSettings.Imperial.Adjustment(1, null, "up"));
    }

    [Fact]
    public void ThePhonesRowsShowTheAngleThenTheLengthThenTheClicks()
    {
        var state = Off(3600, new Rifle("Test rifle", 0.1, AngularUnit.Mrad));
        var rows = ResultFigures.Build(state, UnitSettings.Imperial).Sections[0].Figures.Where(f => f.Key == "zero").ToList();
        Assert.Equal(["Zero, elevation", "Zero, windage"], rows.Select(r => r.Label));
        Assert.All(rows, r => Assert.Matches(@"^\d\.\d\d mil \(\d\.\d{3} in at 100 yd\)$", r.Value));
        Assert.All(rows, r => Assert.Matches(@"^(up|left), \d+ clicks? at 0\.1 mil$", r.Beneath!));
    }

    [Fact]
    public void AScopeInShootersMoaReadsAndClicksInIt()
    {
        var state = Off(3600, new Rifle("Test rifle", 0.25, AngularUnit.Smoa));
        var row = ResultFigures.Build(state, UnitSettings.Imperial).Sections[0].Figures.First(f => f.Key == "zero");
        Assert.Contains(" SMOA (", row.Value, StringComparison.Ordinal);
        Assert.EndsWith(" at 0.25 SMOA", row.Beneath!, StringComparison.Ordinal);
    }

    [Fact]
    public void ASharedPicturesCenterLineHasBothUnitsWhereTheDistanceIsKnown()
    {
        string Center(double? distance) => ShareCard.Lines(Off(distance), "Test", "", UnitSettings.Imperial).Single(l => l.Key == "center").Text;
        Assert.Matches(@"^Center \d\.\d{3} in \(\d\.\d\d MOA\) right, \d\.\d{3} in \(\d\.\d\d MOA\) low$", Center(3600));
        Assert.Matches(@"^Center \d\.\d{3} in right, \d\.\d{3} in low$", Center(null));
    }

    /// <summary>A tap on the angle, or on the length, still switches that one and leaves the other and the distance.</summary>
    [Fact]
    public void EachFigureStillSwitchesByATap()
    {
        string both = UnitSettings.Imperial.Adjustment(1, 3600, "up");
        Assert.Equal("0.95 MOA up (1.000 in at 100 yd)", both);
        Assert.Equal("0.95 MOA up (2.54 cm at 100 yd)", UnitSwitch.Convert(both, UnitKind.Length, "cm"));
        Assert.Equal("0.28 mil up (1.000 in at 100 yd)", UnitSwitch.Convert(both, UnitKind.Angle, "mil"));
    }
}
