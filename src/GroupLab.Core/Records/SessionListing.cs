using System.Globalization;
using GroupLab.Core.Marking;
using GroupLab.Core.Statistics;

namespace GroupLab.Core.Records;

/// <summary>The columns of Session records, in the order they are shown.</summary>
public enum SessionColumn
{
    Date,
    Sheet,
    Rifle,
    Load,
    Distance,
    Shots,
    MeanRadius,
}

/// <summary>The order of the Session records list: by which column, and which way.</summary>
public sealed record SessionOrder(SessionColumn Column, bool Descending)
{
    /// <summary>Newest first, as the list has always been until a heading is clicked.</summary>
    public static SessionOrder Newest { get; } = new(SessionColumn.Date, true);

    /// <summary>
    /// The order after a click on a heading: the same column turned round, or another column the way it is most often wanted, the newest
    /// date and the most shots first, and everything else from its smallest.
    /// </summary>
    public SessionOrder Clicked(SessionColumn column) =>
        column == Column ? this with { Descending = !Descending } : new(column, column is SessionColumn.Date or SessionColumn.Shots);
}

/// <summary>
/// GitHub issue 5 (Alan's yes, 2026-12-23): Session records sorted by the column whose heading was clicked. GitHub issue 2, point 4 (the same
/// day): a session's mean radius in the lists as an angle, so sheets shot at different distances compare.
/// </summary>
public static class SessionListing
{
    /// <summary>
    /// A session's mean radius as a list shows it: in the person's mil or MOA where the session's distance is known, and as a size on the paper
    /// where it is not, or where <paramref name="onPaper"/> asks for that. Every row is in the setting's angle, never its own rifle's, so the
    /// column can be read down. Null where the session has none. <paramref name="range"/> adds its interval.
    /// </summary>
    public static string? MeanRadius(SessionSummary session, UnitSettings units, bool onPaper = false, bool range = false)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(units);
        if (session.MeanRadiusInches is not { } radius)
        {
            return null;
        }

        bool angle = !onPaper && units.Angle(radius, session.DistanceInches) is not null;
        string Number(double inches) => angle ? units.Angle(inches, session.DistanceInches)!.Value.ToString("0.00", CultureInfo.InvariantCulture) : units.Number(inches);
        return Number(radius) + " " + (angle ? UnitSettings.Symbol(units.Angular) : UnitSettings.Symbol(units.Linear))
            + (range && session is { MeanRadiusLowerInches: { } low, MeanRadiusUpperInches: { } high } ? $" ({Number(low)} to {Number(high)})" : "");
    }

    /// <summary>
    /// The sessions, given newest first, in <paramref name="order"/>. Rows equal in the column stay newest first, and a row with nothing in
    /// the column comes last whichever way it is sorted. The mean radius sorts as <see cref="MeanRadius"/> shows it: by angle, then the
    /// sessions with no distance by their size, or all by size where <paramref name="onPaper"/> shows sizes.
    /// </summary>
    public static IReadOnlyList<SessionSummary> Sorted(IReadOnlyList<SessionSummary> newestFirst, SessionOrder order, bool onPaper = false)
    {
        ArgumentNullException.ThrowIfNull(newestFirst);
        ArgumentNullException.ThrowIfNull(order);
        return order.Column switch
        {
            SessionColumn.Date => order.Descending ? newestFirst : [.. newestFirst.Reverse()],
            SessionColumn.Sheet => By(s => SessionNames.Titled(s.SheetName, s.Label), StringComparer.CurrentCultureIgnoreCase),
            SessionColumn.Rifle => By(s => s.Rifle, StringComparer.CurrentCultureIgnoreCase),
            SessionColumn.Load => By(s => s.Load, StringComparer.CurrentCultureIgnoreCase),
            SessionColumn.Distance => By(s => s.DistanceInches, Comparer<double?>.Default),
            SessionColumn.Shots => By(s => (int?)s.ShotCount, Comparer<int?>.Default),
            _ when onPaper => By(s => s.MeanRadiusInches, Comparer<double?>.Default),
            _ => [.. By(s => s.MeanRadiusInches is { } r ? UnitSettings.AngleIn(r, s.DistanceInches, AngularUnit.Moa) : null, Comparer<double?>.Default)
                .Where(s => s.MeanRadiusInches is not null && s.DistanceInches is > 0),
                .. By(s => s.MeanRadiusInches, Comparer<double?>.Default).Where(s => s.MeanRadiusInches is null || s.DistanceInches is not > 0)],
        };

        IReadOnlyList<SessionSummary> By<T>(Func<SessionSummary, T> key, IComparer<T> comparer)
        {
            // Enumerable's sorts are stable, so equal rows keep the order they came in.
            var some = newestFirst.OrderBy(s => key(s) is null or "");
            return [.. order.Descending ? some.ThenByDescending(key, comparer) : some.ThenBy(key, comparer)];
        }
    }
}
