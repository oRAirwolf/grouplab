using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GroupLab.App.Theme;
using GroupLab.Core.Marking;
using GroupLab.Core.Imaging;

namespace GroupLab.App.Tests;

/// <summary>
/// Entry 537 section 1: a sighter's dashed ring is drawn as the arcs no hole covers. Through a clip cut to the holes, the words of a picture
/// made into a file were lost on Android.
/// </summary>
public class SighterRingTests(ITestOutputHelper output)
{
    private static readonly Point At = new(200, 150);
    private const double Ring = 60;

    public static TheoryData<string, double[][]> Holes => new()
    {
        { "no hole", [] },
        { "a hole well inside the ring", [[205, 150, 10]] },
        { "a hole far away", [[400, 150, 10]] },
        { "one hole on the ring's left", [[140, 150, 12]] },
        { "one hole where the ring begins", [[260, 150, 12]] },
        { "two holes that overlap", [[200, 90, 14], [212, 92, 14]] },
        { "four holes, one off the ring's line", [[260, 150, 9], [200, 210, 9], [146, 122, 15], [200, 60, 34]] },
        { "a hole over the whole bull", [[200, 150, 80]] },
    };

    [Theory]
    [MemberData(nameof(Holes))]
    public void TheArcsAreExactlyThePartsNoHoleCovers(string what, double[][] holes)
    {
        var beside = holes.Select(h => (new Point(h[0], h[1]), h[2])).ToList();
        var arcs = LookInk.FreeArcs(At, Ring, beside);
        for (int i = 0; i < 7200; i++)
        {
            double angle = (i + 0.5) * Math.PI / 3600;
            var on = new Point(At.X + (Ring * Math.Cos(angle)), At.Y + (Ring * Math.Sin(angle)));
            // A point within a hundredth of a pixel of a hole's edge may fall either way.
            if (beside.Any(h => Math.Abs(Point.Distance(on, h.Item1) - h.Item2) < 0.01))
            {
                continue;
            }

            bool free = beside.All(h => Point.Distance(on, h.Item1) > h.Item2);
            Assert.True(free == arcs.Any(a => angle > a.Start && angle < a.Start + a.Sweep), $"{what}: at {angle:0.000} radians");
        }
    }

    /// <summary>The ring looks as it did through the clip: the dashes in the same places, and nothing of it in a hole.</summary>
    [AvaloniaFact]
    public void TheRingLooksAsItDidThroughTheClip()
    {
        foreach (var row in Holes)
        {
            var holes = row.Data.Item2.Select((h, i) => new TagHole(i, new PointD(h[0], h[1]), h[2], null, 0, 0)).ToList();
            var now = Pixels(c => LookInk.Bulls(c, [new PlacedLook(0, BullLook.Sighter, "Sighter", new PointD(At.X, At.Y), Ring, new TagBox(0, 0, 1, 1))], holes, fade: false));
            var before = Pixels(c =>
            {
                Geometry open = new RectangleGeometry(new Rect(0, 0, 500, 300));
                foreach (var h in holes)
                {
                    open = new CombinedGeometry(GeometryCombineMode.Exclude, open, new EllipseGeometry(new Rect(h.At.X - h.Radius, h.At.Y - h.Radius, 2 * h.Radius, 2 * h.Radius)));
                }

                using (c.PushGeometryClip(open))
                {
                    c.DrawEllipse(null, new Pen(new SolidColorBrush(Tokens.Paper, 0.75), 4), At, Ring, Ring);
                    c.DrawEllipse(null, new Pen(new SolidColorBrush(Tokens.MarkSighter), 2.5, new DashStyle([3, 2], 0)), At, Ring, Ring);
                }
            });
            int far = now.Zip(before).Count(p => Math.Abs(p.First - p.Second) > 90);
            output.WriteLine($"{row.Data.Item1}: {far} of {now.Length} values differ by more than 90, {now.Count(v => v < 250)} painted");
            Assert.True(far < 150, $"{row.Data.Item1}: {far}");
        }
    }

    private static byte[] Pixels(Action<DrawingContext> draw)
    {
        var size = new PixelSize(500, 300);
        using var bitmap = new RenderTargetBitmap(size);
        using (var context = bitmap.CreateDrawingContext())
        {
            context.FillRectangle(Brushes.White, new Rect(0, 0, 500, 300));
            draw(context);
        }

        var bytes = new byte[500 * 300 * 4];
        var pin = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            bitmap.CopyPixels(new PixelRect(size), pin.AddrOfPinnedObject(), bytes.Length, 500 * 4);
        }
        finally
        {
            pin.Free();
        }

        return bytes;
    }

    /// <summary>The drawing shared by the screen, the shared picture and the report asks for no clip but a plain rectangle.</summary>
    [Fact]
    public void NothingDrawnIntoAFileGoesThroughAShapedClip()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "GroupLab.slnx")))
        {
            root = root.Parent ?? throw new InvalidOperationException("No GroupLab.slnx above the tests.");
        }

        foreach (string file in new[] { "Theme/LookInk.cs", "Theme/Marks.cs", "SharePicture.cs" })
        {
            string text = File.ReadAllText(Path.Combine(root.FullName, "src", "GroupLab.App", file));
            Assert.DoesNotContain("PushGeometryClip", text, StringComparison.Ordinal);
        }
    }
}
