using GroupLab.Core.Marking;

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

/// <summary>GitHub issue 5 (Alan's yes, 2026-12-23): Session records sorted by the column whose heading was clicked.</summary>
public static class SessionListing
{
    /// <summary>
    /// The sessions, given newest first, in <paramref name="order"/>. Rows equal in the column stay newest first, and a row with nothing in
    /// the column comes last whichever way it is sorted.
    /// </summary>
    public static IReadOnlyList<SessionSummary> Sorted(IReadOnlyList<SessionSummary> newestFirst, SessionOrder order)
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
            _ => By(s => s.MeanRadiusInches, Comparer<double?>.Default),
        };

        IReadOnlyList<SessionSummary> By<T>(Func<SessionSummary, T> key, IComparer<T> comparer)
        {
            // Enumerable's sorts are stable, so equal rows keep the order they came in.
            var some = newestFirst.OrderBy(s => key(s) is null or "");
            return [.. order.Descending ? some.ThenByDescending(key, comparer) : some.ThenBy(key, comparer)];
        }
    }
}
