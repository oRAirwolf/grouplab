using System.Globalization;
using Avalonia;
using Avalonia.Media;
using GroupLab.Core.Marking;

namespace GroupLab.App.Theme;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 535 section 2 (Marks A): a sighter bull and a bull marked by hand, drawn the same on the computer's picture, the
/// phone's and the shared one. <see cref="BullLooks"/> says which they are and where each tag goes. Every ring has a paper edge under it, so the
/// gray and the blue read on a bull's black as they do on the paper. <c>scale</c> enlarges strokes and words for a picture saved at full size.
/// </summary>
public static class LookInk
{
    private static readonly IBrush Sighter = new SolidColorBrush(Tokens.MarkSighter);
    private static readonly IBrush ByHand = new SolidColorBrush(Tokens.MarkByHand);
    private static readonly IBrush Words = new SolidColorBrush(Tokens.MarkLookText);
    private static readonly IBrush Edge = new SolidColorBrush(Tokens.Paper, 0.75);
    private static readonly IBrush Fade = new SolidColorBrush(Tokens.Paper, 0.5);

    /// <summary>The ring's ink for a hole of this look, or null where the hole keeps the ink it had.</summary>
    public static IBrush? For(BullLook look) => look switch
    {
        BullLook.Sighter => Sighter,
        BullLook.ByHand => ByHand,
        _ => null,
    };

    private static FormattedText Text(string word, double scale) =>
        new(word, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Tokens.Sans, FontStyle.Normal, FontWeight.SemiBold), Tokens.TableRowSize * scale, Words);

    public static (double Width, double Height) TagSize(string word, double scale = 1)
    {
        var text = Text(word, scale);
        return (text.Width + (12 * scale), text.Height + (2 * scale));
    }

    /// <summary>The sighter bulls themselves, under every line and hole: faded to about half strength, with a dashed gray ring at the outer ring, cut where a hole lies on it so no dash crosses the hole.</summary>
    public static void Bulls(DrawingContext context, IEnumerable<PlacedLook> looks, IEnumerable<TagHole> holes, bool fade = true, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(holes);
        var all = holes.ToList();
        foreach (var bull in looks.Where(l => l.Look == BullLook.Sighter))
        {
            var at = new Point(bull.At.X, bull.At.Y);
            if (fade)
            {
                context.DrawEllipse(Fade, null, at, bull.Ring, bull.Ring);
            }

            // Entry 537 section 1: the ring is drawn as the arcs no hole covers, never through a clip cut to the holes. On Android, once a picture
            // being made into a file has had such a clip, no word is drawn on it and nothing after the first word: a shared picture lost its tags.
            var beside = all.Select(h => (new Point(h.At.X, h.At.Y), h.Radius));
            foreach (var (start, sweep) in FreeArcs(at, bull.Ring, beside))
            {
                Arc(context, new Pen(Edge, 4 * scale), at, bull.Ring, start, sweep);
                // The dashes keep the places they have on a whole ring, wherever an arc begins.
                Arc(context, new Pen(Sighter, 2.5 * scale, new DashStyle([3, 2], start * bull.Ring / (2.5 * scale))), at, bull.Ring, start, sweep);
            }
        }
    }

    /// <summary>
    /// The parts of a ring that lie in none of the holes: where each begins and how far it runs, in radians, clockwise on the screen from the
    /// ring's right hand side. The whole ring where no hole reaches it, and nothing where the holes cover it all.
    /// </summary>
    internal static List<(double Start, double Sweep)> FreeArcs(Point at, double ring, IEnumerable<(Point At, double Radius)> holes)
    {
        const double Whole = 2 * Math.PI;
        var covered = new List<(double From, double To)>();
        foreach (var (hole, radius) in holes)
        {
            double away = Point.Distance(at, hole);
            if (away >= ring + radius || away + radius <= ring)
            {
                continue;
            }

            if (away + ring <= radius)
            {
                return [];
            }

            double half = Math.Acos(Math.Clamp(((away * away) + (ring * ring) - (radius * radius)) / (2 * away * ring), -1, 1));
            double from = Math.Atan2(hole.Y - at.Y, hole.X - at.X) - half;
            from -= Whole * Math.Floor(from / Whole);
            covered.Add((from, Math.Min(Whole, from + (2 * half))));
            if (from + (2 * half) > Whole)
            {
                covered.Add((0, from + (2 * half) - Whole));
            }
        }

        var free = new List<(double, double)>();
        double reached = 0;
        foreach (var (from, to) in covered.OrderBy(c => c.From))
        {
            if (from > reached)
            {
                free.Add((reached, from - reached));
            }

            reached = Math.Max(reached, to);
        }

        if (reached < Whole)
        {
            free.Add((reached, Whole - reached));
        }

        return free;
    }

    private static void Arc(DrawingContext context, Pen pen, Point at, double ring, double start, double sweep)
    {
        if (sweep >= 2 * Math.PI)
        {
            context.DrawEllipse(null, pen, at, ring, ring);
            return;
        }

        Point On(double angle) => new(at.X + (ring * Math.Cos(angle)), at.Y + (ring * Math.Sin(angle)));
        var arc = new StreamGeometry();
        using (var draw = arc.Open())
        {
            draw.BeginFigure(On(start), isFilled: false);
            draw.ArcTo(On(start + sweep), new Size(ring, ring), 0, sweep > Math.PI, SweepDirection.Clockwise);
            draw.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, pen, arc);
    }

    /// <summary>A hole's ring in its look's ink; dashed where the shot is left out.</summary>
    public static void Hole(DrawingContext context, IBrush ink, Point at, double radius, bool leftOut = false, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawEllipse(null, new Pen(Edge, 4 * scale), at, radius, radius);
        context.DrawEllipse(null, new Pen(ink, 2.5 * scale, leftOut ? new DashStyle([2, 2], 0) : null), at, radius, radius);
    }

    /// <summary>The tags, last, white on the look's own ink.</summary>
    public static void Tags(DrawingContext context, IEnumerable<PlacedLook> looks, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(looks);
        foreach (var bull in looks)
        {
            var box = new Rect(bull.Tag.X, bull.Tag.Y, bull.Tag.Width, bull.Tag.Height);
            context.DrawRectangle(For(bull.Look), null, box, box.Height / 2, box.Height / 2);
            context.DrawText(Text(bull.Word, scale), new Point(box.X + (6 * scale), box.Y + scale));
        }
    }
}
