using GroupLab.Core.Marking;
using GroupLab.Core.Records;
using GroupLab.Core.Statistics;

namespace GroupLab.Core.Tests.Records;

/// <summary>GitHub issue 2, point 4, and issue 5 (Alan's yes, 2026-12-23): the mean radius in the session lists, and the lists' order.</summary>
public class SessionListingTests
{
    private static SessionSummary Row(long id, double? distance, double? radius, int shots = 10) =>
        new(id, $"2026-12-{id:00}T00:00:00Z", $"2026-12-{id:00}", "Sheet", distance, null, null, shots, radius, radius * 0.8, radius * 1.3);

    /// <summary>One inch at 100 yards is 0.955 MOA and 0.278 mil; the same inch at 200 yards is half of each.</summary>
    [Fact]
    public void TheMeanRadiusIsAnAngleWhereTheDistanceIsKnown()
    {
        var moa = UnitSettings.Imperial;
        Assert.Equal("0.95 MOA", SessionListing.MeanRadius(Row(1, 3600, 1), moa));
        Assert.Equal("0.48 MOA (0.38 to 0.62)", SessionListing.MeanRadius(Row(1, 7200, 1), moa, range: true));
        Assert.Equal("0.28 mil", SessionListing.MeanRadius(Row(1, 3600, 1), moa with { Angular = AngularUnit.Mrad }));
        Assert.Equal("1.000 in (0.800 to 1.300)", SessionListing.MeanRadius(Row(1, null, 1), moa, range: true));
        Assert.Equal("1.000 in", SessionListing.MeanRadius(Row(1, 3600, 1), moa, onPaper: true));
        Assert.Null(SessionListing.MeanRadius(Row(1, 3600, null), moa));
    }

    /// <summary>The larger group at the longer distance is the better one by angle, and rows without a distance, then without a figure, are last.</summary>
    [Fact]
    public void SortingByTheMeanRadiusSortsWhatIsShown()
    {
        SessionSummary[] newestFirst = [Row(5, 3600, null), Row(4, null, 0.1), Row(3, 10800, 1.2), Row(2, 3600, 0.5), Row(1, 3600, 0.8)];
        string Ids(SessionOrder order, bool onPaper = false) => string.Join(",", SessionListing.Sorted(newestFirst, order, onPaper).Select(s => s.Id));
        Assert.Equal("3,2,1,4,5", Ids(new(SessionColumn.MeanRadius, false)));
        Assert.Equal("1,2,3,4,5", Ids(new(SessionColumn.MeanRadius, true)));
        Assert.Equal("4,2,1,3,5", Ids(new(SessionColumn.MeanRadius, false), onPaper: true));
        Assert.Equal("5,4,3,2,1", Ids(SessionOrder.Newest));
        Assert.Equal("1,2,3,4,5", Ids(SessionOrder.Newest.Clicked(SessionColumn.Date)));
        Assert.Equal("5,4,3,2,1", Ids(SessionOrder.Newest.Clicked(SessionColumn.Shots)));
    }
}
