using System.Runtime.CompilerServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace GroupLab.Tests.Support;

/// <summary>One line of tests/tour-matrix.json: a window size, scale, text size and look the guided demo is walked at (entry 526).</summary>
internal sealed record TourCombo(string Name, double Width, double Height, double Scale, bool Largest, bool Dark, int From, TourChange? Change, bool Ci)
{
    /// <summary>Findings known and accepted at this combination, by step and check, with why: reported every week, never a failure.</summary>
    public IReadOnlyList<(int Step, char Check, string Why)> Known { get; init; } = [];

    public override string ToString() => Name;

    /// <summary>The name made safe for a file.</summary>
    public string Slug => System.Text.RegularExpressions.Regex.Replace(string.Concat(Name.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-')), "-+", "-").Trim('-');
}

/// <summary>A resize or a change of scale as step <see cref="AtStep"/> (counted from 1) comes up.</summary>
internal sealed record TourChange(int AtStep, double Width, double Height, double Scale);

/// <summary>What one step of the tour shows, as measured on the screen, in the window's units.</summary>
internal sealed record TourStepView
{
    public required int Index { get; init; }
    public required int Count { get; init; }
    public required string Title { get; init; }
    public required string Says { get; init; }
    public required string CountShown { get; init; }
    public required string CountExpected { get; init; }
    public required Rect Screen { get; init; }
    public Rect? Control { get; init; }

    /// <summary>The part of the screen the control can be scrolled into view in (its scroller's viewport), or the screen.</summary>
    public Rect? Viewport { get; init; }
    public Rect? Outline { get; init; }
    public string? CoveredBy { get; init; }
    public required Rect Card { get; init; }
    public required bool CardScrolls { get; init; }
    public Rect? Badge { get; init; }
    public bool BadgeTextFits { get; init; } = true;
    public Point? PointerTip { get; init; }
    public required bool Largest { get; init; }
    public required IReadOnlyCollection<string> WordsOnScreen { get; init; }
    public required IReadOnlyList<string> CardLayout { get; init; }
}

/// <summary>
/// NOTES-FROM-PLANNING.md entry 526 section 1.3: the machine checks on every step of the guided demo, the same on the computer and the
/// phone, each finding naming the step, the platform and the combination. a: the step's control is found and on the screen, not cut by an
/// edge. b: nothing covers it (entry 525). c: the outline goes round it and only it. d: the card is wholly on the screen and never over the
/// outline, and scrolls only at the largest text. e: the badge is wholly on the screen, not over the card, its number whole. f: the pointer
/// is on the card's edge toward the outline. g: no word in the card is cut. h: "N of M" is right. i: every button, tab or name a step's
/// words say is on that screen is there, spelled as it shows.
/// </summary>
internal static class TourAudit
{
    private const double Edge = 1.5;

    private static string Repository([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    /// <summary>Whether the whole matrix is asked for (the weekly workflow) rather than the handful every push runs.</summary>
    public static bool Full => string.Equals(Environment.GetEnvironmentVariable("GROUPLAB_TOUR_AUDIT"), "full", StringComparison.OrdinalIgnoreCase);

    /// <summary>Where each step's picture goes, when asked for: GROUPLAB_TOUR_PICTURES.</summary>
    public static string? Pictures => Environment.GetEnvironmentVariable("GROUPLAB_TOUR_PICTURES") is { Length: > 0 } folder ? folder : null;

    /// <summary>The combinations for <paramref name="platform"/> ("computer" or "phone"): every one when <see cref="Full"/>, else the ci ones.</summary>
    public static IEnumerable<TourCombo> Combos(string platform, bool all = false)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repository(), "tour-matrix.json")));
        foreach (var line in json.RootElement.GetProperty(platform).EnumerateArray())
        {
            TourChange? change = line.TryGetProperty("change", out var c)
                ? new TourChange(c.GetProperty("atStep").GetInt32(), c.GetProperty("width").GetDouble(), c.GetProperty("height").GetDouble(), c.GetProperty("scale").GetDouble())
                : null;
            var combo = new TourCombo(
                line.GetProperty("name").GetString()!,
                line.GetProperty("width").GetDouble(),
                line.GetProperty("height").GetDouble(),
                line.GetProperty("scale").GetDouble(),
                line.TryGetProperty("text", out var t) && t.GetString() == "largest",
                line.TryGetProperty("theme", out var th) && th.GetString() == "dark",
                line.TryGetProperty("from", out var f) ? f.GetInt32() : 0,
                change,
                line.TryGetProperty("ci", out var ci) && ci.GetBoolean())
            {
                Known = line.TryGetProperty("known", out var known)
                    ? [.. known.EnumerateArray().Select(k => (k.GetProperty("step").GetInt32(), k.GetProperty("check").GetString()![0], k.GetProperty("why").GetString()!))]
                    : [],
            };
            if (all || Full || combo.Ci)
            {
                yield return combo;
            }
        }
    }

    /// <summary>
    /// What each step's words name as being on its own screen, by the step's title, and what they name that is elsewhere on purpose. A
    /// capital letter inside a sentence that is in neither, nor in <see cref="NotNames"/>, fails <c>EveryNameATourStepSaysIsDeclared</c>,
    /// so a new name in a step's words is checked from the day it is written.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, (string[] Here, string[] Elsewhere)>> Names =
        new Dictionary<string, IReadOnlyDictionary<string, (string[] Here, string[] Elsewhere)>>
        {
            ["phone"] = new Dictionary<string, (string[], string[])>
            {
                ["A sample sheet"] = (["Choose a photo"], []),
                ["Fix a hole"] = (["Fix holes"], []),
                ["Each shot"] = (["Shots"], []),
                // The tab the step is on; at the largest text the bar shows its icons alone, so the word is not always there.
                ["Where to get help"] = ([], ["Settings"]),
                ["Your picture, your choice"] = (["Save to gallery", "Share"], []),
            },
            ["computer"] = new Dictionary<string, (string[], string[])>
            {
                ["The review queue"] = (["Next unsure hole"], []),
                ["Accept and analyze"] = (["Accept and analyze"], []),
                ["Sessions and the report"] = ([], ["Report"]),
                ["Print a sheet"] = (["Targets", "Open to print"], []),
                ["Where to get help"] = (["Report a problem"], ["Settings"]),
            },
        };

    /// <summary>Words that start with a capital inside a sentence and name no button: the product, a unit, and the card's own Next.</summary>
    public static readonly IReadOnlySet<string> NotNames = new HashSet<string>(StringComparer.Ordinal) { "GroupLab", "GroupLab's", "MOA", "Next" };

    /// <summary>The capitalized words inside a step's sentences, for the declared-names test.</summary>
    public static IEnumerable<string> CapitalsInside(string says)
    {
        foreach (var sentence in says.Split([". ", ": ", "; "], StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var word in sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1))
            {
                string bare = word.Trim(',', '.', ';', ':', '"', '(', ')');
                if (bare.Length > 0 && char.IsUpper(bare[0]))
                {
                    yield return bare;
                }
            }
        }
    }

    /// <summary>Every check on one step; each finding starts with where.</summary>
    public static List<string> Check(TourStepView v, string platform, TourCombo combo)
    {
        var found = new List<string>();
        void Add(string what) => found.Add($"{platform}, {combo.Name}, step {v.Index + 1} \"{v.Title}\": {what}");

        // a
        if (v.Control is not { } control)
        {
            Add("a: its control is not on the screen");
        }
        else
        {
            // Cut by an edge where it would fit: a control larger than the room it scrolls in is shown in part by design.
            var room = (v.Viewport ?? v.Screen).Intersect(v.Screen);
            bool tooWide = control.Width > room.Width - 2 * Edge, tooTall = control.Height > room.Height - 2 * Edge;
            bool across = control.X < room.X - Edge || control.Right > room.Right + Edge, down = control.Y < room.Y - Edge || control.Bottom > room.Bottom + Edge;
            if (!control.Intersects(v.Screen))
            {
                Add($"a: its control {Show(control)} is off the screen {Show(v.Screen)}");
            }
            else if ((!tooWide && across) || (!tooTall && down))
            {
                Add($"a: its control {Show(control)} is cut by the edge of the room it shows in {Show(room)}");
            }
        }

        // b
        if (v.CoveredBy is { } over)
        {
            Add($"b: its control is covered by {over}");
        }

        // c
        if (v.Control is { } part && v.CoveredBy is null)
        {
            if (v.Outline is not { } ring)
            {
                Add("c: no outline is drawn");
            }
            else
            {
                // Round the control, or (entry 526) round the part of a control too large for the card's room that the card leaves in view,
                // cut where the card begins.
                var want = part.Inflate(4).Intersect(v.Screen);
                bool topCut = ring.Y > want.Y + 3 && v.Card.Bottom <= ring.Y + 0.5 && v.Card.Bottom >= ring.Y - 20;
                bool bottomCut = ring.Bottom < want.Bottom - 3 && v.Card.Y >= ring.Bottom - 0.5 && v.Card.Y <= ring.Bottom + 20;
                if (Math.Abs(ring.X - want.X) > 3 || Math.Abs(ring.Right - want.Right) > 3
                    || (Math.Abs(ring.Y - want.Y) > 3 && !topCut) || (Math.Abs(ring.Bottom - want.Bottom) > 3 && !bottomCut))
                {
                    Add($"c: the outline {Show(ring)} is not round its control {Show(want)}");
                }
            }
        }

        // d
        if (v.CoveredBy is null)
        {
            if (v.Card.X < v.Screen.X - Edge || v.Card.Y < v.Screen.Y - Edge || v.Card.Right > v.Screen.Right + Edge || v.Card.Bottom > v.Screen.Bottom + Edge)
            {
                Add($"d: the card {Show(v.Card)} is not wholly on the screen {Show(v.Screen)}");
            }

            if (v.Outline is { } outlined && Overlap(v.Card, outlined))
            {
                Add($"d: the card {Show(v.Card)} is over the outline {Show(outlined)}");
            }

            if (v.CardScrolls && !v.Largest)
            {
                Add("d: the card scrolls at the ordinary text size");
            }
        }

        // e
        if (v.Badge is { } badge)
        {
            if (badge.X < v.Screen.X - Edge || badge.Y < v.Screen.Y - Edge || badge.Right > v.Screen.Right + Edge || badge.Bottom > v.Screen.Bottom + Edge)
            {
                Add($"e: the badge {Show(badge)} is not wholly on the screen");
            }

            if (Overlap(badge, v.Card))
            {
                Add($"e: the badge {Show(badge)} is over the card {Show(v.Card)}");
            }

            if (!v.BadgeTextFits)
            {
                Add("e: the badge's number is cut");
            }
        }

        // f
        if (v.Outline is { } aimed && v.CoveredBy is null && !Overlap(v.Card, aimed))
        {
            if (v.PointerTip is not { } tip)
            {
                Add("f: the card is beside its outline with no pointer");
            }
            else if (!OnFacingEdge(v.Card, aimed, tip))
            {
                Add($"f: the pointer at {tip.X:0},{tip.Y:0} is not on the card's edge toward the outline");
            }
        }

        // g
        foreach (var cut in v.CardLayout)
        {
            Add("g: in the card, " + cut);
        }

        // h
        if (v.CountShown != v.CountExpected)
        {
            Add($"h: the card says \"{v.CountShown}\", not \"{v.CountExpected}\"");
        }

        // i
        if (Names.TryGetValue(platform, out var steps) && steps.TryGetValue(v.Title, out var names))
        {
            // A name as written, or leading a longer line ("Report a problem · camera diagnostics").
            foreach (var name in names.Here.Where(n => !v.WordsOnScreen.Any(w => w == n || w.StartsWith(n + " ", StringComparison.Ordinal))))
            {
                Add($"i: its words name \"{name}\", which is not on this screen as written");
            }
        }

        return found;
    }

    /// <summary>The findings that fail: every one but those the matrix lists as known for its combination.</summary>
    public static List<string> Failures(IEnumerable<string> findings, TourCombo combo) =>
        [.. findings.Where(f => !combo.Known.Any(k => (k.Step == 0 || f.Contains($", step {k.Step} \"", StringComparison.Ordinal)) && f.Contains($": {k.Check}: ", StringComparison.Ordinal)))];

    /// <summary>The words on show outside the demo's own layer, as written, with a trailing ellipsis taken off.</summary>
    public static HashSet<string> WordsOn(Visual root, Visual demoLayer)
    {
        var words = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in root.GetVisualDescendants().OfType<TextBlock>())
        {
            if (text.IsEffectivelyVisible && !demoLayer.IsVisualAncestorOf(text) && text.Text is { Length: > 0 } said)
            {
                string trimmed = said.Trim().TrimEnd('…').TrimEnd('.').Trim();
                words.Add(said.Trim());
                words.Add(trimmed);
            }
        }

        return words;
    }

    /// <summary>The window drawn as it is now, saved under <see cref="Pictures"/> where pictures are asked for.</summary>
    public static void Picture(TopLevel top, string platform, TourCombo combo, int index)
    {
        if (Pictures is not { } folder)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        if (Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(top) is { } frame)
        {
            frame.Save(Path.Combine(folder, $"{platform}--{combo.Slug}--{index + 1:00}.png"), new PngBitmapEncoderOptions());
        }
    }

    /// <summary>Every finding, written for the weekly workflow beside the pictures, one line each.</summary>
    public static void Record(string platform, TourCombo combo, IReadOnlyList<string> findings, int steps)
    {
        if (Pictures is not { } folder)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        File.AppendAllLines(Path.Combine(folder, $"findings-{platform}.tsv"),
            [$"{platform}\t{combo.Name}\t{steps}\t{findings.Count}", .. findings.Select(f => Failures([f], combo).Count == 0 ? $"\t\t\t(known) {f}" : $"\t\t\t{f}")]);
    }

    private static bool OnFacingEdge(Rect card, Rect outline, Point tip)
    {
        bool onTop = Math.Abs(tip.Y - card.Y) < 1.5, onBottom = Math.Abs(tip.Y - card.Bottom) < 1.5;
        bool onLeft = Math.Abs(tip.X - card.X) < 1.5, onRight = Math.Abs(tip.X - card.Right) < 1.5;
        return (onTop && outline.Bottom <= card.Y + 0.5) || (onBottom && outline.Y >= card.Bottom - 0.5)
            || (onLeft && outline.Right <= card.X + 0.5) || (onRight && outline.X >= card.Right - 0.5);
    }

    private static bool Overlap(Rect a, Rect b) => a.Intersect(b) is { Width: > 0.5, Height: > 0.5 };

    private static string Show(Rect r) => $"({r.X:0},{r.Y:0} {r.Width:0}x{r.Height:0})";
}
