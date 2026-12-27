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

            double reach = bull.Ring + (4 * scale);
            Geometry open = new RectangleGeometry(new Rect(at.X - reach, at.Y - reach, 2 * reach, 2 * reach));
            foreach (var hole in all.Where(h => Point.Distance(at, new Point(h.At.X, h.At.Y)) < reach + h.Radius))
            {
                open = new CombinedGeometry(GeometryCombineMode.Exclude, open, new EllipseGeometry(new Rect(hole.At.X - hole.Radius, hole.At.Y - hole.Radius, 2 * hole.Radius, 2 * hole.Radius)));
            }

            using (context.PushGeometryClip(open))
            {
                context.DrawEllipse(null, new Pen(Edge, 4 * scale), at, bull.Ring, bull.Ring);
                context.DrawEllipse(null, new Pen(Sighter, 2.5 * scale, new DashStyle([3, 2], 0)), at, bull.Ring, bull.Ring);
            }
        }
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
