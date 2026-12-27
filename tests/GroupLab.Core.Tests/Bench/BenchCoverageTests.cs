using System.Reflection;
using GroupLab.Cli.Bench;
using GroupLab.Core.Marking;
using GroupLab.Core.Tests.Support;

namespace GroupLab.Core.Tests.Bench;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 117 section 3a: "a hand-written list of cases rots the moment somebody adds a feature. So the bench's
/// coverage is checked, in the manner of the README's own tests: a test enumerates the things that can be measured and fails when one has no
/// bench case."
/// <para>
/// A thing that can be measured is a class in GroupLab.Core that does work: a static class of methods, or a class with public methods that is
/// not a record. Records are data and are measured through whatever computes them. Everything else is covered by a bench case naming it, or
/// sits in <see cref="NotMeasured"/> with a reason in one line, which is section 3b's rule brought up a level: exclusion by name, never by
/// silence.
/// </para>
/// </summary>
public class BenchCoverageTests
{
    /// <summary>The namespaces the benchmark is answerable for: everything GroupLab computes.</summary>
    private static readonly string[] Namespaces =
    [
        "GroupLab.Core.Analysis",
        "GroupLab.Core.Ballistics",
        "GroupLab.Core.Gltd.Binary",
        "GroupLab.Core.Gltd.Derivation",
        "GroupLab.Core.Gltd.Json",
        "GroupLab.Core.Gltd.Validation",
        "GroupLab.Core.Marking",
        "GroupLab.Core.Printing",
        "GroupLab.Core.Records",
        "GroupLab.Core.Rendering",
        "GroupLab.Core.Rendering.Pdf",
        "GroupLab.Core.Reporting",
        "GroupLab.Core.Statistics",
        "GroupLab.Core.Trace",
    ];

    /// <summary>
    /// What has no bench case on purpose, each with its reason. A name here is a decision; a name missing from both here and the bench is a
    /// gap, and the test says so.
    /// </summary>
    private static readonly Dictionary<string, string> NotMeasured = new(StringComparer.Ordinal)
    {
        ["RecordsCopies"] = "Entry 468's daily copy of the records: one SQLite copy a day, away from the window; its time is the disk's, and nothing waits on it.",
        ["SessionListing"] = "Session records in the order of the heading clicked, and each row's mean radius as an angle: one sort of a list already in memory, once per click.",
        ["ScaleSaid"] = "Entry 465 4B's line under the scale's pill: words chosen from what each sheet's scale records, once per refresh; nothing is measured.",
        ["ScopeMount"] = "Entry 456's rail cant figures: a few additions on the zero angle the solver already gives, which a dope table's bench case times.",
        ["ScopeTracking"] = "Entry 456's tracking test: one division and a comparison, worked out when a person presses the button.",
        ["TopGun"] = "Entry 456's Top Gun trend: one line of arithmetic per load.",
        ["CopiesQuestion"] = "Entry 460's question about copies of one page: its words and a check of one definition's tiling, asked once per drop.",
        ["PointBlankCard"] = "Entry 455's point blank card: six lines of text laid out once when a person prints it; nothing a reading waits on.",
        ["PointBlankTargets"] = "Entry 455's list of targets and their sizes, a fixed table read when the view opens.",
        ["CaliberChoices"] = "The caliber box's list as one types: a filter over the cartridge table's 605 rows, done once per key press, too small to time against an analysis.",
        ["CartridgeLookup"] = "Loading the 605-row cartridge table once and matching a typed name against it; measured by nothing a reading waits on.",
        ["PrimerNumbers"] = "The website statistics primer's examples, drawn once on a fixed seed by `grouplab primer`; nothing is read from a target, and PrimerTests holds the file to it.",
        ["GridStyle2"] = "The zeroing grid's fixed numbers and its three sentences of scale. Drawing the grid is measured, in rendering the sheet.",
        ["GridStyle3"] = "The C3 zeroing grid's fixed numbers, its numbers' wording and its legend. Drawing it is rendering a sheet, which is measured.",
        ["BullColours"] = "Entry 297's three bull colors and their tints, fixed values; drawing a colored sheet is rendering a sheet, which is measured.",
        ["SceneSvg"] = "Entry 300's writer of a sheet's close-up as SVG for the website, used only by the screenshot walk, never by the application.",
        ["DataExport"] = "Entry 307's export and import, run by hand once in a while; its own test holds 300 sessions to about a second.",
        ["SessionNames"] = "What a saved session is called on screen, from its load, date and time: words, not a measurement. Entry 295 section 3.",
        ["ShotsToZero"] = "Shots Needed to Zero is arithmetic on one group, not the detection the bench times; its own test holds it to entry 252's half-second budget.",
        ["ScopeClicks"] = "Entry 294's list of the click values scopes are made with, four fixed numbers; there is nothing in it to time.",
        ["SheetGlyphs"] = "The outlines the Targets preview draws a sheet's words with; only a preview asks for them, and nothing that measures a render does.",
        ["ResultFigures"] = "The phone's figures laid out from the shared analysis, which is what the bench times; laying them out is formatting.",
        ["CompareSessions"] = "Saved sessions made into groups to compare: reading records and scaling offsets, no detection.",
        ["HitFromGroup"] = "A group's sigma turned into the hit chance's precision, three lines of arithmetic on the shared analysis.",
        ["GridStyle4"] = "The printer check page's fixed geometry and words; drawing it is rendering a sheet, which is measured.",
        ["PaperEdgeCheck"] = "The paper's edge found once per photograph and compared with a profile: one outline search, not the detection the bench times.",
        ["CardCheck"] = "A card's four sides on the printer check page, measured once per printer, not per target.",
        ["PrinterCheck"] = "The printer check from a picture of its page, run once per printer, not per target.",
        ["UnitSwitch"] = "Which unit a tap on a number chooses: a choice between settings, not a measurement.",
        ["CutSheet"] = "Moves a rendered assembly's items onto one page, once, when a person prints for a plotter. Rendering the tiles is measured.",
        ["CalibreList"] = "A generated document, written by grouplab calibres at release time and not by anything a person waits for.",
        ["AimedBulls"] = "It sorts a sheet's bulls into rows and builds a dictionary from them. The matching it feeds is measured; this is the sentence before it.",
        ["CalibreGuessList"] = "Twenty-two numbers and the nearest one to a reading. There is nothing in it whose speed or accuracy a figure could report.",
        ["CartridgeTable"] = "Forty names and fourteen diameters read once from an embedded file, and a list of strings for a box somebody is typing in. Entry 163.",
        ["TargetMaterial"] = "Two short lists of words and a check that a value is one of them. Entry 162.",
        ["BullLines"] = "Entry 407 section 1: one line a hole and a distance to each bull, drawn on the picture; the matching that decides the bull is measured.",
        ["BullChoosing"] = "Entry 407 section 1: the words for a chosen bull and one hole given or taken away, which is the matching again, measured already.",
        ["ZeroWords"] = "Entry 424: the zero correction's sentences, put together from a correction already worked out, which is measured; nothing in it takes time.",
        ["ClickWords"] = "Entry 422: one sentence for what a click on the picture did, a string put together from a name; nothing in it takes time.",
        ["SheetReading"] = "Entry 407 section 2: the Groups section's answers turned into the rule the matching takes, and the read-back line; the matching is measured.",
        ["ShotList"] = "Entry 407 section 3: the Shots list's rows and one shot's bulls by distance, formatting over offsets the analysis already measures.",
        ["BarrelMigration"] = "Entry 407 section 5: barrels put under their rifle once, when a database is opened after the upgrade; nothing a reading waits on.",
        ["ChronographFiles"] = "Reads one small text file a person chose, once; no image and nothing in a loop. Entry 331 section 2.",
        ["ChronographReconciliation"] = "Proposes marks for one string of at most a few hundred readings, once, when a person imports it. Entry 342.",
        ["ChronographMarks"] = "One mark a reading for a string of at most a few hundred readings, changed one at a time under a person's finger. Entry 351.",
        ["VelocityBlocks"] = "Words around VelocityVertical's one comparison, built once a screen refresh; nothing it adds costs time. Entry 323.",
        ["VelocityVertical"] = "Three solver runs to one distance and sums over a group's shots, once when a person asks for the comparison; no detection. Entry 322 section 3.",
        ["CanonicalJsonWriter"] = "Writing a definition back out happens in the editor's save, which is measured as a control.",
        ["MarkingFile"] = "Measured as part of saving and reopening a session, which is what writes and reads it.",
        ["MarkTags"] = "Entry 465 section 1A: where each number and tag is drawn on the picture, a few hundred box comparisons a frame; nothing it decides reaches a figure.",
        ["BullLooks"] = "Entry 535 section 2: which bulls are drawn as sighters or as marked by hand and where their tags go, a few dozen box comparisons a frame; nothing it decides reaches a figure.",
        ["TagBox"] = "The box MarkTags places, a record of four numbers.",
        ["ShotLabels"] = "A few dozen string comparisons inside the analysis, below the resolution of any figure here.",
        ["ChangeWords"] = "The undo tooltip's words, read from two markings once per edit, below the resolution of any figure here.",
        ["ShotCsv"] = "Reading or writing one CSV of shot coordinates when a person asks, a few hundred rows at most.",
        ["FuddBusterWords"] = "The sentences Fudd buster mode shows, made from numbers already worked out; nothing to time.",
        ["FuddBuster"] = "The small-sample lessons are arithmetic on one result's shots when a person asks, not the detection the bench times.",
        ["ShotOffsets"] = "Each shot's offset and clicks from its aim point: arithmetic on one group's marks, not the detection the bench times.",
        ["Glossary"] = "One small list read once, and a word search over a label or a line when it is shown.",
        ["Snapping"] = "It runs under a person's finger on the marking canvas, so it is measured as a control and not here.",
        ["ViewRotation"] = "The same: it is what the rotate buttons do, and those are measured as controls.",
        ["PointInches"] = "A point on the page, carried by the stage records that are already timed.",
        ["AssignmentCertainties"] = "It reads the review queue that is already in memory and counts two kinds of item. There is nothing in it to measure that the analysis it sits beside does not already dominate.",
        ["StatedResolutionScale"] = "Two comparisons against a number the image file already carries. It does not read the image.",
        ["FigureExplanations"] = "A fixed list of sentences looked up by name. There is nothing in it that takes time.",
        ["FourUnits"] = "Four divisions and a rounding, on one number the analysis has already worked out.",
        ["MeanRadiusScale"] = "One division to put a figure on a scale, and a sentence chosen by the shot count.",
        ["CalibreConfirmation"] = "A median over the holes already in memory, and a sentence built from it. It runs when a person opens the calibre field.",
        ["EquipmentForm"] = "It reads a few dozen fields off at most a few hundred records to offer earlier values back as a person types, which is a person's typing speed and not a measurement.",
        ["SessionRecords"] = "One record built from a marking when a session is saved: the marking file and the figures, both already measured where they are made. Entry 219 item A4.",
        ["SessionPackage"] = "Writing or reading one session file when a person shares or opens one; its time is the zip library's and the picture's size. Entry 219 item A5.",
        ["ShotEditor"] = "It builds the buttons of a popover from the state, looping over the bulls once, and converts an arrow key press through three calls to the scale. It runs under a person's finger like the canvas controls beside it.",
        ["ChosenPools"] = "It reads the few sessions a person ticked and says how they pool, when Pool the chosen is pressed, then hands them to SetPool. Alan's yes to report 57's general case, 2026-11-24.",
        ["PoolRefusal"] = "The words Pool the chosen says: sentences, not a measurement. Error report 57.",
        ["ReadFingerprint"] = "A short hash of what a phone reading found, written to its log so a change made for speed can be shown to change no result; part of the reading, which is measured. Alan's queue of 2026-11-24, part 3.",
        ["SetPool"] = "It groups a few saved sessions by their set and adds up their shots, when a person presses Pool the chosen. The analysis of each sheet is measured. Entry 243 section 3.1.",
        ["RingBox"] = "Four projections of a marker's box against a square bull, once per candidate marker when a sheet's markers are derived. Deriving them is measured. Entry 243 section 4.",
        ["StageWords"] = "A fixed sentence looked up by a stage's name as the stage finishes. There is nothing in it that takes time. Entry 243 section 3.2.",
        ["GridScale"] = "One multiplication of two numbers a person typed, when they set a scale from a printed grid. Alan's queue of 2026-12-13, item 1.",
    };

    [Fact]
    public void EverythingThatCanBeMeasuredHasABenchCase()
    {
        using var material = BenchMaterial.Prepare(Repo.Root);
        var covered = BenchSuite.All(material).SelectMany(c => c.Covers).ToHashSet(StringComparer.Ordinal);

        var missing = Measurable()
            .Where(t => !covered.Contains(t.Name) && !NotMeasured.ContainsKey(t.Name))
            .Select(t => t.Namespace + "." + t.Name)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(missing.Count == 0,
            $"{missing.Count} things can be measured and have no bench case. Give each one a case in BenchSuite, naming it in Covers, or a "
            + $"line in NotMeasured saying why not: {string.Join(", ", missing)}");
    }

    /// <summary>A name in the exclusion list that no longer exists is a stale excuse, and is removed rather than left to look like coverage.</summary>
    [Fact]
    public void NothingIsExcludedThatIsNotThere()
    {
        var names = Measurable().Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        var stale = NotMeasured.Keys.Where(k => !names.Contains(k)).Order(StringComparer.Ordinal).ToList();
        Assert.True(stale.Count == 0, $"these are excluded from the benchmark and no longer exist: {string.Join(", ", stale)}");
    }

    /// <summary>Every case names an area the record prints, so nothing lands in a section nobody reads.</summary>
    [Fact]
    public void EveryCaseBelongsToAnAreaAndSaysWhatItMeasures()
    {
        using var material = BenchMaterial.Prepare(Repo.Root);
        var cases = BenchSuite.All(material);
        Assert.NotEmpty(cases);
        Assert.All(cases, c =>
        {
            Assert.Contains(c.Area, BenchSuite.Areas);
            Assert.False(string.IsNullOrWhiteSpace(c.What), $"{c.Name} does not say what it measures");
            Assert.NotEmpty(c.Covers);
        });

        // Two cases of the same name would be two rows of the same name in the record, which cannot be read as a difference.
        Assert.Equal(cases.Count, cases.Select(c => c.Area + ": " + c.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.All(BenchSuite.Exclusions, e => Assert.False(string.IsNullOrWhiteSpace(e.Why), $"{e.Name} is excluded with no reason"));
    }

    private static IEnumerable<Type> Measurable() =>
        typeof(GroupAnalysis).Assembly.GetExportedTypes()
            .Where(t => t.Namespace is { } n && Namespaces.Contains(n, StringComparer.Ordinal))
            .Where(DoesWork);

    /// <summary>
    /// A type that does work rather than holds data: a static class, or a class with a public method of its own that is not a record's
    /// generated members. Enumerations, interfaces, exceptions and records are data or shape, and are measured through what computes them.
    /// </summary>
    private static bool DoesWork(Type type)
    {
        if (type.IsEnum || type.IsInterface || typeof(Exception).IsAssignableFrom(type) || IsRecord(type))
        {
            return false;
        }

        if (type is { IsAbstract: true, IsSealed: true })
        {
            return type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length > 0;
        }

        return type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Any(m => !m.IsSpecialName && m.DeclaringType == type);
    }

    private static bool IsRecord(Type type) =>
        type.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) is not null;
}
