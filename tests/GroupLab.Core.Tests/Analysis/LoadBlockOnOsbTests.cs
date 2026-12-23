using System.Text.Json.Nodes;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Detection;
using GroupLab.Core.Gltd.Json;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Tests.Support;

namespace GroupLab.Core.Tests.Analysis;

/// <summary>
/// Alan's sheet of 2026-12-20, 25 shots at 25 bulls, about half an inch low of them, stapled to OSB and photographed. Nightly 275 missed the
/// torn hole beside bull 1, counted a staple by the load block, and moved the holes of bulls 7, 12, 19 and 25 one bull on each to give every
/// bull a mark. The photograph must read its 25 holes on their own bulls, and the matching must refuse that chain even with both faults back.
/// </summary>
public class LoadBlockOnOsbTests
{
    private static JsonNode Fixture() => JsonNode.Parse(File.ReadAllText(Repo.PathTo("tests", "GroupLab.Core.Tests", "Fixtures", "load-block-osb-2026-12-20.json")))!;

    private static Dictionary<int, PointD> Holes() =>
        Fixture()["holes"]!.AsArray().ToDictionary(h => (int)h![0]!, h => new PointD((double)h![1]! * 254, (double)h[2]! * 254));

    private static GroupLab.Core.Gltd.Model.TargetDefinition Sheet() =>
        GltdJsonReader.ReadFile(Repo.PathTo("targets", "frozen", "phase0", "GL-R0T0-384Z-HRBE-M0EW.gltd.json")).Definition!;

    /// <summary>The marks nightly 275 had: every hole but bull 1's, and the staple. The bull each is fired at, zero for the staple.</summary>
    private static List<(int Bull, PointD At)> AsNightly275() =>
        [.. Holes().Where(h => h.Key != 1).Select(h => (h.Key, h.Value)), (0, new PointD((double)Fixture()["staple"]![0]! * 254, (double)Fixture()["staple"]![1]! * 254))];

    [Fact]
    public void ThePhotographReadsEveryHoleOnItsOwnBull()
    {
        var fixture = Fixture();
        string path = TestData.Path((string)fixture["photo"]!, @"C:\Dev\grouplab-originals\photo-2026-12-20");
        if (!File.Exists(path))
        {
            Assert.True(true, "skipped: the photograph is not on this machine");
            return;
        }

        var definition = Sheet();
        var (grey, metadata) = ImageLoader.Load(path);
        var (value, _) = ImageLoader.LoadMaxChannel(path);
        var result = AutomaticMarking.Run(grey, value, metadata, definition, new OpenCvSharpBackend(), calibre: Calibre.Of(0.264));
        Assert.Null(result.Failure);
        Assert.Null(result.Assignment!.Refused);
        Assert.Equal(25, result.Detections.Count);
        foreach (var (label, at) in Holes())
        {
            int bull = definition.Bulls.ToList().FindIndex(b => b.Label == label.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var shot = Assert.Single(result.Detections, d => d.Assignment.Bull == bull);
            var page = result.Scale!.Mapping.ToPage(shot.Image);
            Assert.True(Math.Sqrt(Math.Pow(page.X - at.X, 2) + Math.Pow(page.Y - at.Y, 2)) < 0.03 * 254, $"bull {label}'s hole is off its place");
        }
    }

    [Fact]
    public void OneFalseMarkAndOneMissedHoleNoLongerMoveFourGoodShots()
    {
        var bulls = Sheet().Bulls.ToList();
        var marks = AsNightly275();
        var pages = bulls.Select(b => new PointD(b.X, b.Y)).ToList();
        var whole = ImpactOffsets.WholeSheet([.. marks.Select(m => new Offset(m.At.X, m.At.Y))], [.. pages.Select(p => new Offset(p.X, p.Y))],
            [.. Enumerable.Range(0, bulls.Count).Where(i => bulls[i].Scoring)]);
        Assert.NotNull(whole);
        var framed = marks.Select(m => new PointD(m.At.X - whole.Shift.X, m.At.Y - whole.Shift.Y)).ToList();
        var result = ShotAssignment.Assign(framed, pages, scoring: [.. bulls.Select(b => b.Scoring)]);

        for (int i = 0; i < marks.Count; i++)
        {
            if (marks[i].Bull > 0)
            {
                Assert.Equal(marks[i].Bull.ToString(System.Globalization.CultureInfo.InvariantCulture), bulls[result.Shots[i].Bull!.Value].Label);
            }
        }

        var refused = Assert.IsType<RefusedChain>(result.Refused);
        Assert.Equal("1", bulls[refused.EmptyBull].Label);
        Assert.Equal("25", bulls[refused.CrowdedBull].Label);
        Assert.Equal(4, refused.Shots);
        Assert.Equal(2, result.Shots.Count(s => s.Bull == refused.CrowdedBull && s.Ambiguous));
    }

    /// <summary>
    /// The same through the marking a person edits: with bull 1's hole deleted and the staple marked, the re-solve keeps every other shot at its
    /// own bull and says which two bulls to look at; taking the staple away again leaves nothing to say.
    /// </summary>
    [Fact]
    public void EditingTheMarksIntoThatChainKeepsTheGoodShotsAndSaysWhereToLook()
    {
        var fixture = Fixture();
        string path = TestData.Path((string)fixture["photo"]!, @"C:\Dev\grouplab-originals\photo-2026-12-20");
        if (!File.Exists(path))
        {
            Assert.True(true, "skipped: the photograph is not on this machine");
            return;
        }

        var (grey, metadata) = ImageLoader.Load(path);
        var (value, _) = ImageLoader.LoadMaxChannel(path);
        var result = AutomaticMarking.Run(grey, value, metadata, Sheet(), new OpenCvSharpBackend(), calibre: Calibre.Of(0.264));
        var session = new MarkingSession();
        session.Open(path);
        session.LoadDetections(result.Scale!, result.Bulls, result.Detections, result.Assignment, result.Rejected ?? [], result.Summary);
        int Bull(string label) => session.State.Bulls.Single(b => b.Label == label).Index;
        var before = session.State.Shots.ToDictionary(s => s.Id, s => s.Bull);
        int first = session.State.Shots.Single(s => s.Bull == Bull("1")).Id;

        session.DeleteShot(first);
        int staple = session.AddShot(result.Scale!.Mapping.ToImage(new PointD((double)fixture["staple"]![0]! * 254, (double)fixture["staple"]![1]! * 254)));

        Assert.All(session.State.Shots.Where(s => s.Id != staple), s => Assert.Equal(before[s.Id], s.Bull));
        Assert.Equal(new RefusedChain(Bull("1"), Bull("25"), 4), session.State.Assignment!.Refused);
        Assert.StartsWith("Bull 1 has no hole and bull 25 has two.", AssignmentReview.RefusedWords(session.State), StringComparison.Ordinal);

        session.DeleteShot(staple);
        Assert.Null(AssignmentReview.RefusedWords(session.State));
    }

    /// <summary>A sheet whose every shot is off by the same amount also moves shots in long chains, and rightly: nothing there is refused.</summary>
    [Fact]
    public void ShotsAllOffByTheSameAmountAreStillMatchedInTheirChain()
    {
        List<PointD> bulls = [.. Enumerable.Range(0, 6).Select(i => new PointD(i * 300, 0))];
        // Each shot about 190 of the 300 to the right of its bull, so the next bull is nearer; the last bull has none after it.
        List<PointD> shots = [.. bulls.Select((b, i) => new PointD(b.X + 190 + (i % 2 * 6), 4))];
        var result = ShotAssignment.Assign(shots, bulls);
        Assert.Null(result.Refused);
        Assert.Equal([0, 1, 2, 3, 4, 5], result.Shots.Select(s => s.Bull!.Value));
    }

    /// <summary>Two holes at one bull and none beside it is an ordinary sheet, and one-to-one matching still gives the farther one to the empty bull.</summary>
    [Fact]
    public void OneShotGivenToTheEmptyBullBesideItIsNotAChain()
    {
        List<PointD> bulls = [.. Enumerable.Range(0, 6).Select(i => new PointD(i * 300, 0))];
        List<PointD> shots = [new(10, 0), new(310, 5), new(440, 0), new(910, 0), new(1205, 8), new(1495, 0)];
        var result = ShotAssignment.Assign(shots, bulls);
        Assert.Null(result.Refused);
        Assert.Equal(2, result.Shots[2].Bull);
    }

    /// <summary>
    /// Two sheets Alan said the aims of. One mark more than bulls must not lose the row that landed near its neighbors' bulls, and a sheet with
    /// nine marks on 25 bulls keeps the shooting order his table gives, though fewer of its marks would then sit at their nearest bull.
    /// </summary>
    [Theory]
    [InlineData("lines", 20)]
    [InlineData("scan6", 0)]
    public void MarksGoToTheBullsAlanSaysTheyWereFiredAt(string which, int between)
    {
        var fixture = JsonNode.Parse(File.ReadAllText(Repo.PathTo("tests", "GroupLab.Core.Tests", "Fixtures", "aimed-bulls-2026-09-20.json")))!;
        var bulls = Sheet().Bulls.ToList();
        var pages = bulls.Select(b => new PointD(b.X, b.Y)).ToList();
        var marks = fixture[which]!.AsArray().Select(m => (Bull: (int)m![0]!, At: new PointD((double)m[1]! * 254, (double)m[2]! * 254))).ToList();
        var whole = ImpactOffsets.WholeSheet([.. marks.Select(m => new Offset(m.At.X, m.At.Y))], [.. pages.Select(p => new Offset(p.X, p.Y))],
            [.. Enumerable.Range(0, bulls.Count).Where(i => bulls[i].Scoring)]);
        Assert.NotNull(whole);
        var result = ShotAssignment.Assign([.. marks.Select(m => new PointD(m.At.X - whole.Shift.X, m.At.Y - whole.Shift.Y))], pages, scoring: [.. bulls.Select(b => b.Scoring)]);
        for (int i = 0; i < marks.Count; i++)
        {
            // Bull 20's hole lies halfway to bull 19; with a mark too many nothing is matched one to one, so it may go either way, and is flagged.
            if (marks[i].Bull == between)
            {
                Assert.True(result.Shots[i].Ambiguous);
                continue;
            }

            Assert.Equal(marks[i].Bull.ToString(System.Globalization.CultureInfo.InvariantCulture), bulls[result.Shots[i].Bull!.Value].Label);
        }

        Assert.Null(result.Refused);
    }

    [Fact]
    public void TheTwoBullsToLookAtAreNamed()
    {
        BullAim[] bulls = [new(0, "1", new PointD(0, 0)), new(1, "2", new PointD(9, 0))];
        var state = MarkingState.Empty with { Bulls = [.. bulls], Assignment = new AssignmentReview(AssignmentMethod.OneToOne, "", [], [], AssignmentMethod.OneToOne) };
        Assert.Null(AssignmentReview.RefusedWords(state));
        string said = AssignmentReview.RefusedWords(state with { Assignment = state.Assignment with { Refused = new RefusedChain(0, 1, 4) } })!;
        Assert.StartsWith("Bull 1 has no hole and bull 2 has two.", said, StringComparison.Ordinal);
        Assert.DoesNotContain("zero", said, StringComparison.Ordinal);
    }
}
