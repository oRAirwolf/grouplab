using GroupLab.Core.Gltd.Derivation;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Imaging;
using GroupLab.Core.Registration;
using GroupLab.Core.Rendering;

namespace GroupLab.Core.Detection;

/// <summary>
/// The settings of <see cref="RenderDifferenceHoleDetector"/>. Every length is in inches and every threshold a fraction of
/// the local paper-to-ink range, never a grey level, because docs/DETECTION-PIPELINE.md stage S7 measured one absolute
/// threshold needing 28, 18 and 12 at 600, 93 and 300 DPI on the same targets.
/// <para>
/// The opening is not the survey's. Its 0.032 in radius exists to erase printed artwork, which in a difference has already
/// cancelled, and on synthetic sheets it erased holes whose rim is thinner than the 0.064 in disk around a core near paper
/// level, the misses of both detectors (docs/PHASE1-RESULTS.md M2.2). What is left to remove after differencing is the thin
/// sliver a registration error leaves along every printed edge, so the opening here is sized for that.
/// </para>
/// <para>
/// The split threshold is 1.80, NOTES-FROM-PLANNING.md entry 81 section 1. It was 1.45, set between the elongation of single synthetic
/// holes, 99th percentile 1.26 to 1.37 by case, and that of merged neighbours, 5th percentile 1.51 and 1.58, on the development seeds
/// (docs/PHASE1-RESULTS.md M2.2). Real holes overruled it: at 1.45 a real hole joined to printed or photographed ink is cut in two, which
/// invents a shot nobody can see, and at 1.80 no real hole in the corpus is split (entry 80 section 2). A merged pair left whole is the
/// louder failure, one mark of about twice a hole's area, which the oversize flag reports.
/// </para>
/// </summary>
public sealed record RenderDifferenceOptions(
    double OpenRadiusInches = 0.012,
    double CloseRadiusInches = 0.055,
    double ResidualFraction = 0.15,
    double MinimumDiameterInches = 0.15,
    double MaximumDiameterInches = 0.60,
    double MinimumSolidity = 0.55,
    double MaximumAspect = 2.2,
    double PaperBlockInches = 0.125,
    double MaximumShiftInches = 0.1,
    double MinimumClosure = 0,
    double SplitElongation = 1.80,
    /// <summary>The size a single hole is detected at, inches: the calibre times what holes of it measure, never the bullet diameter itself.</summary>
    double? CalibreInches = null,
    double SplitMinimumHoles = 1.5,
    double OversizeHoles = 1.35,
    double ResidueElongation = 2.2,
    /// <summary>
    /// The most area, in single holes, a long mark may have and still be called residue at <see cref="ResidueElongation"/>.
    /// <para>
    /// Entry 130 section 2b.6. Residue is a sliver, and a sliver is smaller than a hole; being too small to be two holes is not the same as
    /// being too small to be one, and this rule read as though it were. Scan 4's torn hole has 1.25 holes' own area at an elongation of 3.38
    /// and was refused for length alone, which is how a sheet of twenty three read twenty two.
    /// </para>
    /// </summary>
    double ResidueAtMostHoles = 1.0,
    /// <summary>
    /// The length at which a mark is residue whatever its area. The slivers this rule exists to refuse measure 16 to 18 times longer than
    /// wide, a clean hole reaches 1.72 and the one torn hole measured reached 3.38, so the gap between them is wide enough to sit in.
    /// </summary>
    double AlwaysResidueElongation = 6.0,
    /// <summary>
    /// The length at which a mark too small to be two holes is residue, NOTES-FROM-PLANNING.md entry 318 section 1. On the photograph taken 9
    /// degrees off square both false marks were slivers of printed ring 5.05 and 5.14 times longer than wide, with the area of 1.15 holes: too
    /// large for the sliver rule at one hole and too short for <see cref="AlwaysResidueElongation"/>. The longest real hole measured is the
    /// torn one at 3.38, so the line sits between them, and it asks that the mark be too small to be two holes, so a line of merged holes is
    /// still judged as it was.
    /// </summary>
    double LongResidueElongation = 4.5,
    double SmallestHoleInches = 0.16,
    double LargestHoleInches = 0.60,
    int MarksForSheetSize = 12,
    int MarksForTentativeSize = 5,
    bool KeepResidual = false,
    /// <summary>
    /// How far inside the page's edge the local paper level stops being measured, inches. NOTES-FROM-PLANNING.md entry 233: on three kitchen
    /// counter photographs the paper's own edge lay up to about 0.1 in inside the edge the markers put it at, so a strip of bright counter sat
    /// inside the sheet. It raised the paper level beside it, the paper next to it read darker than it should, and every photograph gained
    /// two holes that were plain paper. Holes are still looked for in the band: a flyer can land there, and entry 130 section 2b.4 keeps it.
    /// </summary>
    double EdgeBandInches = 0.15,
    /// <summary>
    /// How many single holes across a mark must be before it is examined as a hole joined to what lies beside it, NOTES-FROM-PLANNING.md
    /// entry 291 section 7 item 4. Two holes merged into one mark measure at most about 1.8 holes across by their hull, and three about 1.9,
    /// so a mark twice a hole across or more is not a merge of whole holes. On the photographs taken 9 and 15 degrees off square, every miss
    /// and false mark was such a mark, 2.1 to 2.3 holes across: a hole joined to the printed rings beside it, placed up to 0.18 in off it.
    /// </summary>
    double JoinedDiameters = 2.0,
    /// <summary>The largest mark, in single holes across, examined for a joined hole; beyond it a hole-sized part is as likely a shadow's.</summary>
    double JoinedMostDiameters = 3.0,
    /// <summary>
    /// The radius of the opening that keeps only what a hole could fill, as a fraction of a single hole across: a ring's line and the paper
    /// beside a hole are narrower than 0.7 of a hole, and a hole survives it whole.
    /// </summary>
    double JoinedOpening = 0.35,
    /// <summary>
    /// The widest opening tried, as a fraction of a single hole across, in steps of 0.05 from <see cref="JoinedOpening"/>. Where a hole meets
    /// a ring the neck between them can be two thirds of a hole wide, and one of the four joined marks measured needed 0.45 to cut it.
    /// </summary>
    double JoinedOpeningMost = 0.45,
    /// <summary>Whether a ragged or a long mark is judged by its middle (RenderDifferenceHoleDetector.SolidCore.cs); off only for comparing.</summary>
    bool SolidCores = true,
    /// <summary>
    /// The most of the mark's own area the hole-sized part may keep. Holes merged with each other survive the opening nearly whole, so a
    /// part that keeps more than this is the mark itself, and it is judged as it always was.
    /// </summary>
    double JoinedKeepsAtMost = 0.75,
    /// <summary>
    /// Whether a mark past everything the sheet printed is refused as the sheet's margin, NOTES-FROM-PLANNING.md entry 354 section 1.2. Set
    /// for a photograph, where a curled or torn edge, its shadow and the board behind the paper show in the margin. A flatbed scan holds the
    /// paper flat under glass, and a stray shot in its margin is a shot: scan 5 of 2026-09-20 has one 0.2 in from its edge, which Alan's
    /// own table counts.
    /// </summary>
    bool RefuseMargin = false,
    /// <summary>
    /// Whether the picture is a flatbed scan GroupLab believes, error report 60: a scan's print is looked at for a printed dot pattern, and where
    /// it is one, the print shows a hole only where it reaches near the paper's white, as a hole seen through to the lid does.
    /// </summary>
    bool Scan = false);

/// <summary>Where the size of a single hole came from, NOTES-FROM-PLANNING.md entry 82.</summary>
public enum HoleSizeSource
{
    /// <summary>
    /// The calibre the person named, times what holes of it measure, used only where the sheet has too few marks to measure a hole from.
    /// Entry 161: it keeps a single hole from being split and flags nothing, because the ratio it assumes was measured at 0.765 to 1.127.
    /// </summary>
    Calibre,

    /// <summary>The sheet's own quarter-point round mark, from enough marks to trust.</summary>
    Sheet,

    /// <summary>The sheet's own quarter-point round mark, from too few marks to trust fully: its flags are tentative, and a split is vetoed against the calibre where one was named.</summary>
    SheetTentative,

    /// <summary>No size the sheet can give, so only the smallest hole any bullet makes: enough to veto a split, never to flag.</summary>
    Bound,

    /// <summary>
    /// The round marks fall into two sizes. Entry 149 section 2: the hole size is the quarter-point of the smaller group, so the larger
    /// marks are flagged, and the person is still asked for the calibre because which group is a single shot is the thing not known.
    /// </summary>
    TwoSizes,
}

/// <summary>
/// The size of a single hole a pass judged marks against, inches, and where it came from. <see cref="VetoInches"/> is the size a split is
/// vetoed against and <see cref="FlagInches"/> the size oversized marks are flagged against, null where the source cannot support it.
/// </summary>
public sealed record HoleSizeReference(HoleSizeSource Source, double VetoInches, double? FlagInches, int RoundMarks, string Description,
    double? MarksMedianInches = null, double? CalibreHoleInches = null);

/// <summary>
/// A hole found by render-and-difference, image pixels: the intensity-weighted centroid of its residual, its hull diameter,
/// whether it sits on printed ink, its rim closure, the fraction of 360 rays from the centre that meet residual, the ratio of
/// the principal standard deviations of that residual, and whether it is one of two holes split from a single blob.
/// <see cref="InkFraction"/> is how much of the expected printed artwork lies inside the detection's own footprint, the mean ink coverage
/// over its hull: the quantity NOTES-FROM-PLANNING.md entry 86 section 3 asks for, which tells a hole centred on a ring from one beside it
/// where the distance to the nearest edge cannot.
/// <para>
/// <see cref="AreaInches"/>, <see cref="HullAreaInches"/> and <see cref="Aspect"/> are the shape, NOTES-FROM-PLANNING.md entry 88 section 1: a
/// mark larger than one hole has three possible causes and the flag named two of them. The third is one ordinary hole with a torn rim, and it
/// is what four of the five flags on real material turned out to be. <see cref="AreaInches"/> is the mark's own area, in square inches at its
/// own scale, and <see cref="HullAreaInches"/> is the area of the convex hull thrown around it; a ragged hole's hull holds twice its ink.
/// <see cref="Aspect"/> is the bounding box's long side over its short side, <see cref="Elongation"/> is the same quantity from the
/// residual-weighted second moments, which is orientation-free where the box is not, and <see cref="Solidity"/> is the ratio of the two areas,
/// which is what a waist between two lobes and a torn rim both show in.
/// </para>
/// <para>
/// A split half carries its parent blob's geometry, as it already does for the diameter, because a half has no separate hull.
/// </para>
/// <para>
/// <see cref="JoinedHoles"/> is set on a hole found inside a mark twice a hole across or more, NOTES-FROM-PLANNING.md entry 291 section 7
/// item 4: the whole mark's own area in single holes. The hole's geometry is the hole-sized part's, and the mark is shown for review.
/// <see cref="JoinedAcrossInches"/> is the whole mark's hull across, inches, and <see cref="JoinedAcrossHoles"/> the same in single holes
/// across, so the person can be told how much bigger than the bullet the mark was (NOTES-FROM-PLANNING.md entry 318 section 1).
/// </para>
/// <para>
/// <see cref="Beside"/> names the sheet's own printing a mark lies on or within a crinkle's reach of, a marker, a code or a line of words,
/// so that when there are more marks than rounds the review can show those first (NOTES-FROM-PLANNING.md entry 354 section 1.6).
/// </para>
/// <para>
/// <see cref="Fibres"/> is set on a hole read from the torn paper round it over a white backer (error report 60, the .338 sets): its place is
/// the specks' centre and its size the caliber's, because the specks say where the hole is and not how large it was.
/// </para>
/// </summary>
public sealed record RenderDifferenceHole(double X, double Y, double HullX, double HullY, double DiameterInches, double Solidity, bool OnInk, double Closure,
    double Elongation = double.NaN, bool PossibleMerge = false, bool Oversized = false, double? CalibreHoles = null, bool SplitVetoed = false,
    double? SizeHoles = null, bool OversizeTentative = false, double InkFraction = 0, double AreaInches = 0, double Aspect = double.NaN,
    double HullAreaInches = 0, PointD? SplitA = null, PointD? SplitB = null, double? JoinedHoles = null, double? JoinedAcrossInches = null,
    double? JoinedAcrossHoles = null, string? Beside = null, bool Fibres = false);

/// <summary>
/// One render-and-difference pass: the resolution, the measured ink level as a fraction of paper, the resolved residual
/// threshold in grey levels, what was kept and what was refused, the local shift, pixels, each bull's cell was aligned by, and the
/// expected artwork in image pixels after that alignment, which is where the printed rings, numerals and markers are. The marking
/// screen's snap and size check read it to tell printed ink from a hole (NOTES-FROM-PLANNING.md entry 40 section 1).
/// </summary>
public sealed record RenderDifferenceResult(double Dpi, double InkFraction, double Threshold, IReadOnlyList<RenderDifferenceHole> Holes, IReadOnlyList<RejectedBlob> Rejected, IReadOnlyList<PointD> CellShifts, GrayImage? Expected = null, HoleSizeReference? HoleSize = null, GrayImage? Residual = null, HalftoneRead? Halftone = null)
{
    /// <summary>
    /// Phase 9 on the phones (Alan's queue of 2026-11-24, part 3): where the detection's time went, step by step in milliseconds, such as
    /// "render=40 warp=12 ...", for the phone's log, where nothing else says which step is slow. Never part of a trace or a report.
    /// </summary>
    public string? Took { get; init; }

    /// <summary>
    /// The candidates an exclusion zone swallowed, NOTES-FROM-PLANNING.md entry 77 section 3 item 1: each passed every size, compactness and
    /// shape filter and was refused only because it lies inside a zone. A zone is blind, so a hole there is dropped from every figure, and this
    /// count is how that shows as a number rather than as nothing.
    /// </summary>
    public IReadOnlyList<RejectedBlob> InsideZones => [.. Rejected.Where(r => r.Zone is not null)];
}

/// <summary>
/// Render-and-difference, stages S5 to S8 of docs/DETECTION-PIPELINE.md and docs/PHASE1-BRIEF.md section 4.2. A GroupLab
/// sheet is registered and its definition says exactly what was printed, so the expected image is rendered through the
/// registration and whatever the observed image has that the expected one does not is what a shot did.
/// <list type="number">
/// <item><b>S5, alignment.</b> A registration is never exact, and every printed edge it misses by leaves a sliver in the
/// difference that a small opening cannot remove: on synthetic sheets a 0.02 in error cost 40 percent of holes and 0.04 in
/// all of them (docs/PHASE1-RESULTS.md M2.2). The printed rings are fiducials in their own right, so each bull's cell of the
/// expected image is aligned to the observed one by phase correlation, up to <see cref="RenderDifferenceOptions.MaximumShiftInches"/>,
/// and the rest of the page by the median of those shifts.</item>
/// <item><b>S5.</b> The definition is rasterised and resampled into image space (<see cref="ExpectedImage"/>). Paper is
/// estimated locally, as the 95th percentile of the observed pixels the render calls paper in blocks of an eighth of an inch (entry 233; a quarter inch until then),
/// smoothed and interpolated, never globally. The ink level is measured as the median ratio of observed to local paper
/// where the render calls solid ink.</item>
/// <item><b>S6.</b> Observed and expected are both normalised by local paper, and the residual is the absolute difference
/// as a fraction of the paper-to-ink range: darker than expected where a rim darkens paper, and lighter than expected where
/// a perforation removes printed ink, which is the only signal a hole on a black disc gives.</item>
/// <item><b>S7.</b> The residual is opened with a disk wider than any printed stroke, which also erases the thin slivers a
/// small registration error leaves along every printed edge, thresholded at a fraction of the range, closed, filled, and
/// each blob measured by its convex hull.</item>
/// <item><b>S8.</b> The survey's size, compactness and elongation filters; a candidate centred inside a zone the definition
/// declares printed matter, a marker footprint, a code, the data block or the identifier, is refused with the zone named;
/// and one centred outside every bull's cell is refused, which is the position prior that would have removed every false
/// positive the survey's baselines made. An accepted hole's centre is the residual-weighted centroid over its hull, not the
/// hull's centroid, because a lobed rim puts a hull centroid wherever the lobes fall. Rim closure, S8's added signature, is
/// measured and recorded but not gated: the fraction of 360 rays from that centre meeting thresholded residual within one
/// hull diameter read 0.65 to 0.81 on synthetic arrowheads against holes as low as 0.73, and a real rim is often a C, which
/// the synthesis does not draw (docs/PHASE1-RESULTS.md M2.2).</item>
/// <item><b>S8, merged neighbours.</b> Two holes within a closing radius of each other become one blob, as at bull 20 of
/// <c>300_nm_hand_load</c>, which docs/DETECTION-PIPELINE.md's corpus table requires reported as two shots or flagged, never
/// silently as one. A blob whose residual's principal standard deviations differ by a ratio of at least
/// <see cref="RenderDifferenceOptions.SplitElongation"/>, up to twice the largest single hole's area, is split by weighted
/// two-means into two holes, each flagged as a possible merge. A whole mark with the area of
/// <see cref="RenderDifferenceOptions.OversizeHoles"/> single holes or more is flagged as oversized, because an overlapping pair's
/// residual can be as round as a single hole's and no split finds it; a single hole is the calibre's size, or without one the sheet's
/// 25th percentile whole mark.</item>
/// </list>
/// </summary>
public static partial class RenderDifferenceHoleDetector
{
    private sealed record Zone(string Name, double Left, double Top, double Right, double Bottom);

    /// <param name="observed">The image, grey, as V or luminance.</param>
    /// <param name="registration">Image pixels to page dmm.</param>
    /// <param name="dpi">The image's resolution at the page, to convert inches to pixels and to rasterise the definition at.</param>
    /// <param name="pageRender">The tile's render at <paramref name="dpi"/>, when the caller already has one.</param>
    /// <param name="luminance">
    /// The same picture as luminance, where the caller has it: on a scan, error report 60's dot pattern is looked for in it and a hole must reach
    /// near the paper's white in it, because a blue or red print reads light in <paramref name="observed"/> and dark in luminance.
    /// </param>
    public static RenderDifferenceResult Detect(GrayImage observed, TargetDefinition definition, int tile, IPageMapping registration, double dpi, IImagingBackend backend,
        RenderDifferenceOptions? options = null, GrayImage? pageRender = null, GrayImage? luminance = null)
    {
        ArgumentNullException.ThrowIfNull(observed);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(registration);
        ArgumentNullException.ThrowIfNull(backend);
        options ??= new RenderDifferenceOptions();
        // The expected artwork of a sheet already printed, drawn even when today's validator would refuse to print it: the Phase 0 sheets
        // fail test 26f since entry 13 made it an error, and a sheet on paper is what it is (found by the first end-to-end run, entry 33).
        var pages = SceneBuilder.Build(definition, new RenderOptions(AllowInvalid: true)).Pages;
        if (tile < 0 || tile >= pages.Count)
        {
            throw new InvalidOperationException(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"the definition renders {pages.Count} page(s), so tile {tile} has no expected artwork to difference against"));
        }

        var scene = pages[tile];
        var took = new StepClock();
        pageRender ??= Artwork(scene, dpi);
        took.Step("render");
        int width = observed.Width, height = observed.Height;
        var expected = ExpectedImage.Render(pageRender, dpi, registration, width, height);
        took.Step("warp");

        // Detection runs inside the registered sheet, NOTES-FROM-PLANNING.md entry 23 section 4 and docs/DETECTION-PIPELINE.md before S5.
        // Beyond the page's edge the observed image is replaced by the sheet's own paper level before any stage reads it, so a dark mat
        // around a photographed sheet can neither lower the local paper estimate nor become a residual, whatever image the caller passed.
        var inside = SheetMask(definition.Page.Width, definition.Page.Height, registration, width, height);
        observed = WithinSheet(observed, expected, inside);
        took.Step("mask");

        // Error report 60: a bull printed as a grey made of dots, on a black and white laser printer, and scanned in color, reads as rainbow
        // bands and a coarse speckle, and the finder took patches of both for holes. Where a scan's solid print is a dot pattern, a smoothed
        // copy of the picture, past the dots, decides where the print shows a hole: only where it reaches near the paper's white, as the
        // scanner's white lid does through a hole. It is judged in luminance where the caller has it, in which a blue or red print is dark.
        HalftoneRead? halftone = null;
        GrayImage? smooth = null;
        double smoothPaper = 1;
        DarkPrint? darkPrint = null;
        if (options.Scan)
        {
            var lightness = luminance is { } l && l.Width == width && l.Height == height ? l : observed;
            double lightPaper = SheetPaper(lightness, expected, inside);
            double texture = Texture(lightness, expected, inside, Math.Max(4, (int)Math.Round(TextureBlockInches * dpi)),
                Math.Max(1, (int)Math.Round(TextureReachInches * dpi)), lightPaper);
            halftone = new HalftoneRead(texture, texture >= HalftoneTextureAtLeast, 0);
            if (halftone.DotPattern)
            {
                smooth = Smoothed(lightness, Math.Max(1, (int)Math.Round(HalftoneSmoothInches * dpi)));
                smoothPaper = lightPaper / Math.Max(1, SheetPaper(observed, expected, inside));

                // Error report 65: over a dark backer a hole in the dotted print reads far darker than the print, never near the paper's white.
                darkPrint = DarkPrint.Of(lightness, expected, inside, dpi);
            }
        }

        took.Step("halftone");

        // S5: local paper, from pixels the render calls paper, and the ink level against it.
        int block = Math.Max(4, (int)Math.Round(options.PaperBlockInches * dpi));
        var paper = PaperField(observed, expected, block, SheetMask(definition.Page.Width, definition.Page.Height, registration, width, height, options.EdgeBandInches * 254));
        double inkFraction = InkFraction(observed, expected, paper, block);

        // Entry 297: bulls printed in blue or red, found from the photograph rather than told. Where much of the solid ink reads light, as a
        // color does in the value image, the bulls' lines, their large solid areas and everything else are each measured on their own and
        // the expected artwork is drawn with the three ink levels the photograph shows; a black sheet measures one level for all three and
        // is drawn exactly as before.
        if (LightInkShare(observed, expected, paper, block) >= ColourGate
            && Inks(observed, scene, dpi, registration, expected, paper, block, inkFraction) is { } inks)
        {
            expected = inks.Expected;
            inkFraction = inks.Rest;
        }

        took.Step("paper");

        // S5, alignment: each bull's cell by phase correlation, the rest by the median shift.
        var cells = DetectionCells(definition);
        var (aligned, shifts) = Align(observed, expected, paper, block, inkFraction, cells, registration, options.MaximumShiftInches * dpi, backend);
        expected = aligned;
        inkFraction = InkFraction(observed, expected, paper, block);
        took.Step("align");

        // S6: the residual as a fraction of the paper-to-ink range, both signs. And nothing beyond the page's edge can become a candidate: on
        // the N568 photograph the mat merged into one blob that swallowed every hole.
        double range = Math.Max(0.05, 1 - inkFraction);
        double threshold = options.ResidualFraction * 255;
        var residual = new byte[width * height];
        var over = new byte[width * height];
        var white = smooth is null ? null : new byte[width * height];
        var pattern = smooth is null ? null : new byte[width * height];
        var dark = smooth is null ? null : new byte[width * height];
        // Entry 474 section 1: the paper level's place along a row is the same on every row, so it is worked out once, and the level itself
        // by the same sum PaperAt makes.
        int paperWidth = (width + block - 1) / block;
        var columns = PaperPlaces(block, width, paperWidth);
        var rows = PaperPlaces(block, height, (height + block - 1) / block);
        Parallel.For(0, height, y =>
        {
            var (j0, j1, ty) = rows[y];
            for (int x = 0; x < width; x++)
            {
                int i = (y * width) + x;
                if (!inside[i])
                {
                    over[i] = threshold <= 0 ? (byte)1 : (byte)0;
                    continue;
                }

                var (i0, i1, tx) = columns[x];
                double p = Math.Max(1, ((1 - ty) * (((1 - tx) * paper[(j0 * paperWidth) + i0]) + (tx * paper[(j0 * paperWidth) + i1])))
                    + (ty * (((1 - tx) * paper[(j1 * paperWidth) + i0]) + (tx * paper[(j1 * paperWidth) + i1]))));
                double e = 1 - ((1 - (expected.Pixels[i] / 255.0)) * (1 - inkFraction));
                double n = observed.Pixels[i] / p;
                residual[i] = (byte)Math.Clamp(Math.Round(255 * Math.Abs(e - n) / range), 0, 255);
                over[i] = residual[i] >= threshold ? (byte)1 : (byte)0;

                // Error report 60: on a scan whose print is a dot pattern, printed paper shows a hole where it reads near the paper's white, as
                // the scanner's lid does through a hole, and its torn grey edge beside that; anything else darker there is the pattern and its
                // bands. Bare paper is judged as always.
                if (smooth is not null && expected.Pixels[i] < 230)
                {
                    if (smooth.Pixels[i] >= HoleReachesPaper * p * smoothPaper)
                    {
                        white![i] = 1;
                    }
                    else if (n < e && darkPrint!.Through(x, y))
                    {
                        dark![i] = 1;
                    }
                    else
                    {
                        pattern![i] = 1;
                    }
                }
            }
        });

        byte[]? besideMiddles = null, middlePixels = null;
        if (smooth is not null)
        {
            int open0 = Math.Max(2, (int)Math.Round(options.OpenRadiusInches * dpi, MidpointRounding.ToEven));
            var middles = backend.Morphology(new GrayImage(width, height, white!), MorphologyOperation.Open, open0);
            var beside = Grown(middles.Pixels, width, height, Math.Max(1, (int)Math.Round(TornEdgeInches * dpi)));
            besideMiddles = beside;
            middlePixels = middles.Pixels;

            // Error report 65: a hole seen through to a dark backer keeps its torn edge too, without being taken for a white middle.
            var keep = beside;
            if (darkPrint is not null)
            {
                var darkMiddles = backend.Morphology(new GrayImage(width, height, dark!), MorphologyOperation.Open, open0);
                var nearDark = Grown(darkMiddles.Pixels, width, height, Math.Max(1, (int)Math.Round(DarkPrint.EdgeInches * dpi)));
                keep = new byte[width * height];
                for (int i = 0; i < keep.Length; i++)
                {
                    keep[i] = (byte)(beside[i] | nearDark[i]);
                }
            }

            Parallel.For(0, height, y =>
            {
                for (int i = y * width, end = i + width; i < end; i++)
                {
                    if (pattern![i] == 1 && keep[i] == 0)
                    {
                        residual[i] = 0;
                        over[i] = 0;
                    }
                }
            });
        }

        took.Step("residual");

        // S7: threshold, open, close, fill, hull. Phase 9 (2026-10-20): the threshold is taken before the open rather than after, which for a
        // flat element gives the same pixels (BinaryMorphology.Open says why), and opens a 0 and 1 image instead of a grey one.
        int open = Math.Max(2, (int)Math.Round(options.OpenRadiusInches * dpi, MidpointRounding.ToEven));
        int close = Math.Max(3, (int)Math.Round(options.CloseRadiusInches * dpi, MidpointRounding.ToEven));
        var binary = backend.Morphology(new GrayImage(width, height, over), MorphologyOperation.Open, open).Pixels;

        var closed = backend.Morphology(new GrayImage(width, height, binary), MorphologyOperation.Close, close);
        took.Step("morphology");

        // S8: filters, declared zones, the position prior, and the weighted centre.
        var zones = Zones(definition, scene, tile);
        var printed = Printed(definition, tile);
        var dots = PrintedDots(scene, options);
        // NOTES-FROM-PLANNING.md entry 83 section 2: every size is converted at the blob's own scale. One scale for the whole image read holes
        // on the near side of an oblique photograph up to 30 percent large, which is what the oversize flags on those frames were.
        double largestSquareInches = Math.PI * Math.Pow(options.MaximumDiameterInches / 2, 2);
        GrayImage? plainSmooth = null;
        var holes = new List<RenderDifferenceHole>();
        var rejected = new List<RejectedBlob>();
        var elongatedBlobs = new List<(ImageBlob Blob, BlobMoments Moments, double AreaInches, double MarkAreaInches, double Hx, double Hy, double DiameterInches, double Solidity, double Closure, double? CalibreHoles)>();
        var large = new List<(ImageBlob Blob, double Hx, double Hy, double Ppi, double MarkAreaInches)>();
        var ragged = new List<(ImageBlob Blob, double Hx, double Hy, double Ppi)>();
        foreach (var blob in backend.FilledBlobs(closed))
        {
            var (area, hx, hy) = Polygon(blob.Hull);
            if (area <= 0)
            {
                continue;
            }

            double diameter = 2 * Math.Sqrt(area / Math.PI), solidity = blob.Area / area;
            double ppi = LocalPixelsPerInch(registration, new PointD(hx, hy));
            double diameterIn = diameter / ppi, areaIn = area / (ppi * ppi), markAreaIn = blob.Area / (ppi * ppi);
            // Entry 130 section 2b.3: the floor follows the calibre the shooter named, because a hole in paper is reliably narrower than
            // the bullet that made it. A fixed floor refused five real .22 LR holes on scan 4.
            double smallestHole = HoleSizeGate.MinimumDiameter(options.CalibreInches, options.MinimumDiameterInches);
            bool tooSmall = diameterIn < smallestHole;
            double aspect = BoxAspect(blob);
            var page = registration.ToPage(new PointD(hx, hy));
            var zone = zones.FirstOrDefault(z => page.X >= z.Left && page.X <= z.Right && page.Y >= z.Top && page.Y <= z.Bottom);
            // A mark with more than two of the largest holes' area is too large whatever its moments are, which are then asked for only by the test of
            // a clean hole; a web of creases the size of the page took most of a phone's time here for sums nothing read.
            bool farTooLarge = areaIn > 2 * largestSquareInches;
            var moments = tooSmall || (farTooLarge && !(solidity >= CleanHoleSolidity && aspect <= CleanHoleAspect)) ? default : Moments(residual, expected, width, blob);
            double? calibreHoles = options.CalibreInches is { } calibre ? markAreaIn / (Math.PI * Math.Pow(calibre / 2, 2)) : null;
            bool elongated = moments.Elongation >= options.SplitElongation && !farTooLarge;
            // Entry 130 section 2b.4: a mark off the bull grid is still a shot if it is near the grid. The prior that refused everything
            // outside a cell is narrowed rather than dropped, because it is what removed every false positive the survey's baselines made,
            // and an invented hole is worse than a missed one: the shooter can see a shot that is missing and cannot see one that is not
            // there. Near the grid is kept and left unassigned; far out in the margins is still refused.
            bool insideACell = cells.Any(c => Math.Abs(page.X - c.X) <= c.HalfWidth && Math.Abs(page.Y - c.Y) <= c.HalfHeight);
            bool nearTheGrid = insideACell || OutsideTheGrid.NearEnoughToBeAMissedShot(
                page.X, page.Y, [.. cells.Select(c => (c.X, c.Y, c.HalfWidth, c.HalfHeight))]);

            // Entry 130 section 2b.1: the hole on scan 1 bull 2 was seen and refused for hull solidity 0.54 against a floor of 0.55. A torn
            // hole is ragged; so is handwriting. What separates them is being the calibre's size and sitting on a bull, so that is what the
            // rescue asks for, and it asks for a stated calibre because without one there is no size to judge against.
            // The cells are page dmm, like everything else in this stage, and the gate reasons in inches.
            double fromCellCentre = cells.Count == 0
                ? double.PositiveInfinity
                : cells.Min(c => Math.Sqrt(((page.X - c.X) * (page.X - c.X)) + ((page.Y - c.Y) * (page.Y - c.Y)))) / 254.0;
            bool torn = TornHole.Rescues(solidity, options.MinimumSolidity, diameterIn, options.CalibreInches, insideACell, fromCellCentre);

            // NOTES-FROM-PLANNING.md entry 417: a hole seen through to a backing as light as the paper, as a flatbed scan with its white lid
            // shows one, leaves only its rim in the residual, and where the rim is faint in places the ring has gaps, no outline closes, and
            // its solidity reads as a scrap's. A round hull of a hole's size whose rim goes round its centre and whose inside reads as paper
            // is that hole; it is placed at the rim's centre, not at its darkest side.
            var ring = !tooSmall && !farTooLarge && !torn && solidity < options.MinimumSolidity && aspect <= CleanHoleAspect ? RimCircle(binary, width, blob) : null;
            bool rim = ring is { } circle
                && 2 * circle.Radius / ppi >= smallestHole
                && 2 * circle.Radius / ppi <= (options.CalibreInches is { } held ? held * TornHole.WidestInCalibres : options.LargestHoleInches)
                && LightInside(binary, width, height, circle.X, circle.Y, circle.Radius * RimClear)
                && Closure(binary, width, height, circle.X, circle.Y, circle.Radius * RimReach) >= RimClosure;
            string? shape = tooSmall ? FormattableString.Invariant($"too small, {diameterIn:0.000} in, under {smallestHole:0.000} in")
                : diameterIn > options.MaximumDiameterInches && !elongated ? FormattableString.Invariant($"too large, {diameterIn:0.000} in")
                : solidity < options.MinimumSolidity && !torn && !rim ? FormattableString.Invariant($"not compact, hull solidity {solidity:0.00}")
                : aspect > options.MaximumAspect && !elongated ? FormattableString.Invariant($"elongated, aspect {aspect:0.00}")
                : null;

            // NOTES-FROM-PLANNING.md entry 354 section 1. A mark past everything the sheet printed is on its margin, not on the sheet: the submitted
            // .22 sheet, stapled crinkled to a board, gave marks on its torn top corner, along its curled top edge and on the print instruction
            // at its lifted bottom edge, where the board behind showed through. And a mark lying wholly on a bull's printed number, within what
            // a crinkle moves it, is the number: the expected artwork leaves words out, and a photograph's blur thickens them past the opening.
            // A clean round hole of a bullet's size is still a stray shot there: scan 5 of 2026-09-20 has one 0.2 in from the corner, and the
            // range photographs of that sheet showed it. What the margin gave on the .22 sheet was torn, split from a long mark or too small.
            bool cleanHole = solidity >= CleanHoleSolidity && aspect <= CleanHoleAspect && moments.Elongation < options.SplitElongation
                && (calibreHoles is { } holesOfCalibre ? holesOfCalibre >= CleanHoleOfCalibre : diameterIn >= options.SmallestHoleInches);
            bool pastThePrint = !tooSmall && options.RefuseMargin && !cleanHole && IsPastThePrint(printed, page);
            string? words = tooSmall || pastThePrint ? null : WordsUnder(printed, blob.Hull, registration);

            // NOTES-FROM-PLANNING.md entry 415 section 2: a mark the sheet's own printing makes where a crinkle moved or blurred an edge. On the
            // crinkled .22 diamond sheet the windows' edges sat up to 0.035 in off the render on one side, softly, and the bands of residue
            // along two edges closed into one mark. A mark that is not a clean round hole of a bullet's size, and whose every pixel of residue
            // the print moved as one piece, by no more than it may move and still be that print, explains, is that print. A hole is not: the
            // render has no hole in it, and no one shift of the print makes one.
            bool movedPrint = shape is null && zone is null && !pastThePrint && words is null && nearTheGrid && !cleanHole
                && ExplainedByMovedPrint(observed, expected, paper, block, binary, width, blob, inkFraction, range, threshold, MovedPrintInches * ppi, open);

            // Error report 52: a dark mark lying wholly inside a printed dot of a hole's size is the dot, read darker than the rest of the print.
            bool printedDot = shape is null && zone is null && dots.Count > 0
                && InsideAPrintedDot(dots, blob.Hull, registration, PrintedDotSlackInches * 254)
                && DarkerThanThePrint(observed, expected, paper, block, blob, width, inkFraction);

            // Error report 60: on a scan whose print is a dot pattern, a mark that never reaches near the paper's white is a band of the
            // pattern. A hole there shows the scanner's white lid through it.
            // Error report 65: over a dark backer the hole reads far darker than the print instead, and that is not the pattern either.
            // Error report 65 too: the pattern is only on the print, so a mark lying mostly on bare paper is judged as on any scan.
            bool notPaperWhite = smooth is not null && !tooSmall && zone is null && PrintShare(expected, blob) >= 0.5
                && BrightestTenth(smooth, paper, block, blob) / smoothPaper < HoleReachesPaper
                && !(darkPrint is not null && darkPrint.Through(blob));

            // Error reports 86 and 88: a mark on printed gray that has nothing in it the same print around it lacks is that print, read lighter or
            // darker in bands under the light. Judged only where nothing else refused the mark, and on the picture smoothed once, when first needed.
            bool plainPrint = shape is null && zone is null && !printedDot && !notPaperWhite && !pastThePrint && words is null && nearTheGrid && !movedPrint
                && PrintShare(expected, blob) >= 0.5
                && IsPlainPrint(observed, plainSmooth ??= Smoothed(observed, Math.Max(1, (int)Math.Round(PlainPrintSmoothInches * dpi))), expected, paper, block, blob, ppi);

            string? why = shape
                ?? (zone is not null ? $"inside {zone.Name}"
                : printedDot ? PrintedDot
                : notPaperWhite ? NotPaperWhite
                : pastThePrint ? PastThePrint
                : words is not null ? $"the sheet's own printed words, \"{words}\""
                : !nearTheGrid ? OutsideTheGrid.TooFarOut
                : movedPrint ? MovedPrint
                : plainPrint ? PlainPrint
                : null);

            // Entry 291 section 7 item 4: a mark large enough that it may be a hole joined to what lies beside it is kept aside, whatever its
            // shape made of it, and looked at again once the size of a single hole is known.
            if (!tooSmall && zone is null && !printedDot && !notPaperWhite && !pastThePrint && words is null && nearTheGrid && !movedPrint && !plainPrint && diameterIn >= options.JoinedDiameters * options.SmallestHoleInches)
            {
                large.Add((blob, hx, hy, ppi, markAreaIn));
            }
            // Refused for compactness alone, in a bull's cell: looked at again below, once the size of a single hole is known.
            if (shape is not null && solidity < options.MinimumSolidity && insideACell && !tooSmall && zone is null && !printedDot && !notPaperWhite && !pastThePrint && words is null && nearTheGrid)
            {
                ragged.Add((blob, hx, hy, ppi));
            }

            if (why is not null)
            {
                rejected.Add(new RejectedBlob(hx, hy, diameterIn, why, shape is null ? zone?.Name : null));
                continue;
            }

            double cx = rim ? ring!.Value.X : moments.X, cy = rim ? ring!.Value.Y : moments.Y;
            double closure = Closure(binary, width, height, cx, cy, diameter);
            if (closure < options.MinimumClosure)
            {
                rejected.Add(new RejectedBlob(hx, hy, diameterIn, FormattableString.Invariant($"open, rim closure {closure:0.00}")));
                continue;
            }

            if (elongated && !rim)
            {
                elongatedBlobs.Add((blob, moments, areaIn, markAreaIn, hx, hy, diameterIn, solidity, closure, calibreHoles));
                continue;
            }

            // A blob the size says holds two or more holes, and whose shape gives no split, is reported as it is rather than cut to agree.
            // Where it is large enough that the flag may fire on it, the two centres a split would give are carried with it, so that a person
            // told "this may be two shots" can take both without a mouse (NOTES-FROM-PLANNING.md entry 94 section 4).
            var halves = markAreaIn >= options.OversizeHoles * Math.PI * Math.Pow(options.SmallestHoleInches / 2, 2)
                ? Split(residual, width, blob, moments)
                : null;
            holes.Add(new RenderDifferenceHole(cx, cy, hx, hy, diameterIn, solidity, moments.Ink > 0.3, closure, moments.Elongation, CalibreHoles: calibreHoles, InkFraction: moments.Ink,
                AreaInches: markAreaIn, Aspect: aspect, HullAreaInches: areaIn,
                SplitA: halves is null ? null : new PointD(halves[0].X, halves[0].Y), SplitB: halves is null ? null : new PointD(halves[1].X, halves[1].Y)));
        }

        // S8, the split, decided once the size of a single hole is known (NOTES-FROM-PLANNING.md entries 78, 81 and 82). An elongated blob
        // with less area than SplitMinimumHoles such holes is not two holes, so the size can stop a split but never make one. Such a blob is
        // kept as one hole unless it is also at least ResidueElongation long, which no real hole in the corpus came near (at most 1.72): then
        // it is a sliver of photographed residue and is refused (entry 78 section 2). The size is graded, SizeReference.
        var reference = SizeReference([.. holes.Select(h => h.DiameterInches)], options);
        foreach (var (blob, moments, areaIn, markAreaIn, hx, hy, diameterIn, solidity, closure, calibreHoles) in elongatedBlobs)
        {
            // Entry 130 section 2b.6: the mark's own area, not its convex hull's. This line used the hull, and the comment below the oversize
            // flag says in as many words why the hull cannot do this job: a torn single hole reads about 2.1 holes of hull and a genuinely
            // merged pair about 2.2, while their own areas are about 1 and about 2. Scan 4 had a torn hole of 1.25 holes' own area and 2.1 of
            // hull; the hull carried it over the veto and it was cut into two shots, which is the twenty fourth hole on a sheet of twenty
            // three. Entry 94 section 1 made this same correction for the oversize flag and the veto was left behind.
            double sizeHoles = markAreaIn / (Math.PI * Math.Pow(reference.VetoInches / 2, 2));
            bool vetoed = sizeHoles < options.SplitMinimumHoles;
            // Residue is either something so long that its area no longer matters, or a sliver: long and smaller than a single hole. A torn
            // hole is long and bigger than a hole, and it is neither of those. The first test does not ask whether the split was vetoed,
            // because a mark sixteen times longer than it is wide is not two holes either.
            bool residue = moments.Elongation >= options.AlwaysResidueElongation
                || (vetoed && moments.Elongation >= options.LongResidueElongation)
                || (vetoed && moments.Elongation >= options.ResidueElongation && sizeHoles < options.ResidueAtMostHoles);
            if (residue)
            {
                rejected.Add(new RejectedBlob(hx, hy, diameterIn,
                    FormattableString.Invariant($"residue: elongation {moments.Elongation:0.00} with the area of {sizeHoles:0.00} holes, too small to be two and longer than a hole")));
                continue;
            }

            if (vetoed)
            {
                holes.Add(new RenderDifferenceHole(moments.X, moments.Y, hx, hy, diameterIn, solidity, moments.Ink > 0.3, closure, moments.Elongation, CalibreHoles: calibreHoles, SplitVetoed: true, InkFraction: moments.Ink,
                    AreaInches: markAreaIn, Aspect: BoxAspect(blob), HullAreaInches: areaIn));
                continue;
            }

            // NOTES-FROM-PLANNING.md entry 354 section 1.3: a half that lies in a marker or a code is that marker's or code's own printing, joined
            // to a hole beside it, exactly as a whole mark there is refused. the submitted .22 sheet split a hole and the edge of the marker beside it
            // into two shots, 12b and 12c. The other half is the hole, alone.
            var halves = Split(residual, width, blob, moments);
            var onPrint = halves.Select(h => registration.ToPage(new PointD(h.X, h.Y)))
                .Select(p => zones.FirstOrDefault(z => p.X >= z.Left && p.X <= z.Right && p.Y >= z.Top && p.Y <= z.Bottom)).ToList();
            for (int k = 0; k < halves.Length; k++)
            {
                var (mx, my) = halves[k];
                if (onPrint[k] is { } printedZone)
                {
                    rejected.Add(new RejectedBlob(mx, my, diameterIn, $"inside {printedZone.Name}, half of a mark joined to a hole beside it", printedZone.Name));
                    continue;
                }

                holes.Add(new RenderDifferenceHole(mx, my, hx, hy, diameterIn, solidity, moments.Ink > 0.3, closure, moments.Elongation, PossibleMerge: onPrint.All(z => z is null), CalibreHoles: calibreHoles, InkFraction: moments.Ink,
                    AreaInches: markAreaIn, Aspect: BoxAspect(blob), HullAreaInches: areaIn));
            }
        }

        // S8, a hole joined to what lies beside it, NOTES-FROM-PLANNING.md entry 291 section 7 item 4. On photographs taken 9 and 15 degrees
        // off square, every miss and false mark was one mark 2.1 to 2.3 holes across: a hole and the printed rings or paper beside it read as
        // one, its centre placed up to 0.18 in off the hole or the mark refused as not compact. No merge of whole holes is that wide. So a mark
        // twice a hole across or more is opened with a disc a hole can fill and a ring's line cannot, and where exactly one hole-sized part is
        // left, and it is less than most of the mark, the shot is placed on that part and shown for review with the mark's size. Otherwise the
        // mark is judged as it always was: holes merged with each other survive the opening whole.
        if ((reference.FlagInches ?? options.CalibreInches) is { } single)
        {
            foreach (var (blob, hx, hy, ppi, markAreaIn) in large)
            {
                double across = 2 * Math.Sqrt(Polygon(blob.Hull).Area / Math.PI) / ppi;
                if (across < options.JoinedDiameters * single || across > options.JoinedMostDiameters * single
                    || JoinedHole(closed.Pixels, binary, residual, expected, width, height, blob, ppi, single, markAreaIn, options, backend) is not { } joined)
                {
                    continue;
                }

                int at = holes.FindIndex(h => h.HullX == hx && h.HullY == hy);
                holes.RemoveAll(h => h.HullX == hx && h.HullY == hy);
                rejected.RemoveAll(r => r.X == hx && r.Y == hy);
                holes.Insert(at >= 0 ? at : holes.Count, joined with { JoinedAcrossInches = across, JoinedAcrossHoles = across / single });
            }
        }

        // Alan's targets of the weekend of 2026-12-20: once the size of a single hole is known, a mark refused only because its tears stretch its
        // outline is a hole where it has a hole's solid, dark middle, and on a photograph a long mark with no part as wide as a hole, or whose
        // widest part is mostly bare paper, is not one (RenderDifferenceHoleDetector.SolidCore.cs).
        if (options.SolidCores && reference.Source != HoleSizeSource.Bound && (reference.FlagInches ?? options.CalibreInches) is { } coreHole)
        {
            var picture = new CorePicture(observed, expected, closed.Pixels, binary, paper, block);
            foreach (var (blob, hx, hy, ppi) in ragged)
            {
                var core = CoreOf(picture, blob, ppi, coreHole, backend);
                if ((core.IsAHole ? core.Part : DarkDisc(picture, blob, ppi, coreHole)) is not { } middle)
                {
                    continue;
                }

                var hole = HoleAt(middle, binary, residual, expected, width, height, ppi, options);
                if (DarkRound(picture, hole.X, hole.Y, RoundTheCore * coreHole * ppi) > RoundDarkShare
                    || holes.Any(h => Math.Pow(h.X - hole.X, 2) + Math.Pow(h.Y - hole.Y, 2) < Math.Pow(CoreClearOfHoles * coreHole * ppi, 2)))
                {
                    continue;
                }

                rejected.RemoveAll(r => r.X == hx && r.Y == hy);
                holes.Add(hole);
            }

            if (!options.Scan)
            {
                foreach (var g in elongatedBlobs)
                {
                    int at = holes.FindIndex(h => h.HullX == g.Hx && h.HullY == g.Hy && h.SplitVetoed);
                    if (at < 0)
                    {
                        continue;
                    }

                    var core = CoreOf(picture, g.Blob, LocalPixelsPerInch(registration, new PointD(g.Hx, g.Hy)), coreHole, backend);
                    string? thin = core.Widest < CoreAsWideAsAHole && RimShare(picture, g.Blob) < RimDarkShare ? FormattableString.Invariant($"long and thin, no part of it wider than {core.Widest:0.00} of a hole")
                        : core.Part is not null && core.Residue < CoreMostlyMarked ? FormattableString.Invariant($"long, and {1 - core.Residue:0%} of its widest part is bare paper")
                        : null;
                    if (thin is not null)
                    {
                        holes.RemoveAt(at);
                        rejected.Add(new RejectedBlob(g.Hx, g.Hy, g.DiameterInches, thin));
                    }
                }
            }
        }

        // Error report 60, the .338 sets: on a scan with a caliber named, a hole over a white backer that left only torn fibers, every speck
        // of them too small to be a hole, is read from the specks where they fill a disc of the caliber's hole all the way round
        // (RenderDifferenceHoleDetector.WhiteBacker.cs). Nowhere a hole was already found, on printing, or far off the grid.
        if (options.Scan && options.CalibreInches is { } fibreHole)
        {
            double slack = MovedPrintInches * 254;
            // Report 60's leftovers, 2026-12-13: a marker is kept clear of by its own square, not its quiet zone as well. Two .338 holes beside
            // a marker were refused because their fibers lay in its white quiet zone, where torn paper shows as it does anywhere; the slivers a
            // registration error leaves round a marker gather on the marker itself, which stays refused.
            double markerQuiet = definition.Fiducials?.QuietZone ?? 0;
            bool OnPrinting(PointD at) =>
                zones.Any(z =>
                {
                    double inset = z.Name.StartsWith("marker ", StringComparison.Ordinal) ? markerQuiet : 0;
                    return at.X >= z.Left + inset - slack && at.X <= z.Right - inset + slack && at.Y >= z.Top + inset - slack && at.Y <= z.Bottom - inset + slack;
                })
                || printed.Words.Any(w => at.X >= w.Left - slack && at.X <= w.Right + slack && at.Y >= w.Top - slack && at.Y <= w.Bottom + slack);
            // Entry 534 item 1: asked only for the pixels of a speck being judged. Worked out for the whole picture, it was most of this stage on a phone.
            Func<int, int>? colour = luminance is { } lit && lit.Width == width && lit.Height == height
                ? i => Math.Max(0, observed.Pixels[i] - lit.Pixels[i])
                : null;
            double radius = fibreHole / 2 * dpi, holeArea = Math.PI * Math.Pow(fibreHole / 2, 2);
            var found = holes.ToList();
            // Where the print is solid, specks count only on paper it does not come near: along a printed edge a registration error leaves
            // slivers that break into specks all the way round a ring. Where it is a dot pattern, its own light dots are specks too, so a speck
            // on print counts only beside a hole's white middle, as the torn edge does above, and bare paper counts as it is; the pattern's
            // edges are soft and leave no slivers (the poster's six pages had none).
            var specks = new byte[over.Length];
            if (besideMiddles is null)
            {
                var print = new byte[over.Length];
                Parallel.For(0, height, y =>
                {
                    for (int i = y * width, end = i + width; i < end; i++)
                    {
                        print[i] = expected.Pixels[i] < 230 ? (byte)1 : (byte)0;
                    }
                });

                var nearPrint = Grown(print, width, height, Math.Max(1, (int)Math.Round(FibresClearOfPrintInches * dpi)));
                Parallel.For(0, height, y =>
                {
                    for (int i = y * width, end = i + width; i < end; i++)
                    {
                        specks[i] = nearPrint[i] == 0 ? over[i] : (byte)0;
                    }
                });
            }
            else
            {
                Parallel.For(0, height, y =>
                {
                    for (int i = y * width, end = i + width; i < end; i++)
                    {
                        specks[i] = expected.Pixels[i] >= 230 || besideMiddles[i] != 0 ? over[i] : (byte)0;
                    }
                });
            }

            foreach (var c in SpeckClusters(specks, colour, width, height, dpi, radius, (x, y) => OnPrinting(registration.ToPage(new PointD(x, y)))))
            {
                var page = registration.ToPage(new PointD(c.X, c.Y));
                if (!IsFibresHole(c) || OnPrinting(page) || IsPastThePrint(printed, page)
                    || found.Any(k => Math.Pow(k.X - c.X, 2) + Math.Pow(k.Y - c.Y, 2) < Math.Pow(FibresClearOfHoles * 2 * radius, 2))
                    || !(cells.Any(k => Math.Abs(page.X - k.X) <= k.HalfWidth && Math.Abs(page.Y - k.Y) <= k.HalfHeight)
                        || OutsideTheGrid.NearEnoughToBeAMissedShot(page.X, page.Y, [.. cells.Select(k => (k.X, k.Y, k.HalfWidth, k.HalfHeight))])))
                {
                    continue;
                }

                // On a scan printed as dots, a hole over the print shows the backer's white through it; specks there with no white middle
                // at all are the edge of something printed solid, such as a bull's center dot.
                double ink = InkOver(expected, width, height, c.X, c.Y, radius);
                if (middlePixels is not null && ink >= FibresOnPrintInk && ShareOver(middlePixels, width, height, c.X, c.Y, radius) < FibresMiddleAtLeast)
                {
                    continue;
                }

                // The specks this hole is made of were each refused as too small or not compact; they are the hole now.
                rejected.RemoveAll(k => k.Zone is null && Math.Pow(k.X - c.X, 2) + Math.Pow(k.Y - c.Y, 2) <= radius * radius
                    && (k.Reason.StartsWith("too small", StringComparison.Ordinal) || k.Reason.StartsWith("not compact", StringComparison.Ordinal)));
                holes.Add(new RenderDifferenceHole(c.X, c.Y, c.X, c.Y, fibreHole, c.Fill, ink > 0.3, c.Sectors / 8.0, c.Elongation, CalibreHoles: 1,
                    InkFraction: ink, AreaInches: holeArea, Aspect: 1, HullAreaInches: holeArea, Fibres: true));
            }
        }

        // S8: a whole mark holding the area of OversizeHoles single holes or more is flagged, never cut (NOTES-FROM-PLANNING.md entry 81
        // section 2), and tentatively where the size came from too few marks to trust (entry 82 section 7).
        //
        // The area counted is the mark's own, not its convex hull's (entry 94 section 1). The hull cannot do this job: a torn single hole
        // reads about 2.1 holes of hull and a genuinely merged pair about 2.2, while their own areas are about 1 and about 2. Four of the five
        // flags this detector raised on real material were ordinary holes with ragged rims, and a flag that is wrong four times in five is
        // noise rather than a loud failure. The reference size is still a hull diameter, from the sheet's round marks or from the calibre, so
        // a clean hole reads about 0.94 rather than 1.00 of it and the threshold is that much harder to reach; the separation it has to make
        // is a factor of two, and the measured margin after the change is 0.91 for a single hole against 1.40 for a pair barely touching.
        //
        // Every mark is given its size in holes, flagged or not, against the flag's size where there is one and otherwise against the veto's,
        // so that when a person says how many rounds they fired and the marks disagree, the ones nearest two holes can be named (entry 95
        // section 2). Only the flag's size can raise the flag.
        bool tentative = reference.Source == HoleSizeSource.SheetTentative;
        double oneHole = Math.PI * Math.Pow((reference.FlagInches ?? reference.VetoInches) / 2, 2);
        for (int k = 0; k < holes.Count; k++)
        {
            double holesOf = holes[k].AreaInches / oneHole;
            holes[k] = holes[k] with { SizeHoles = holesOf };
            if (reference.FlagInches is not null && !holes[k].PossibleMerge && holesOf >= options.OversizeHoles)
            {
                holes[k] = holes[k] with { Oversized = true, OversizeTentative = tentative };
            }
        }

        // NOTES-FROM-PLANNING.md entry 243 section 2.1, answering question 57: with two to four marks there is no size to flag against, but a
        // mark with at least twice the area of the others' median still stands out, as a merged pair or three shots through one ragged hole
        // does. A wrong caliber scales every mark alike and cannot make one stand out, which is what entry 161 guarded against. Tentative
        // only, said with the sentence that already says it was judged from too few marks.
        if (reference.FlagInches is null && holes.Count is >= 2 and <= 4)
        {
            for (int k = 0; k < holes.Count; k++)
            {
                var others = holes.Where((_, j) => j != k).Select(h => h.AreaInches).Order().ToList();
                double middle = others.Count % 2 == 1 ? others[others.Count / 2] : (others[(others.Count / 2) - 1] + others[others.Count / 2]) / 2;
                if (!holes[k].PossibleMerge && middle > 0 && holes[k].AreaInches >= StandsOut * middle)
                {
                    holes[k] = holes[k] with { Oversized = true, OversizeTentative = true, SizeHoles = holes[k].AreaInches / middle };
                }
            }
        }

        // DESIGN.md section 19 [r3] and NOTES-FROM-PLANNING.md entry 98 section 5: the residual is the stage's own picture, the printed artwork
        // gone and the holes left, and it is kept only when an interactive analysis asks, so a batch run pays nothing for it.
        // Entry 354 section 1.6: the printing each mark lies on or beside, named, so a review with more marks than rounds can lead with them.
        for (int k = 0; k < holes.Count; k++)
        {
            double reach = (holes[k].DiameterInches / 2) + MovedPrintInches;
            holes[k] = holes[k] with { Beside = Beside(zones, printed, registration.ToPage(new PointD(holes[k].X, holes[k].Y)), reach * 254) };
        }

        took.Step("marks");
        return new RenderDifferenceResult(dpi, inkFraction, threshold, holes, rejected, shifts, expected, reference, options.KeepResidual ? new GrayImage(width, height, residual) : null,
            halftone is null ? null : halftone with { NotPaperWhite = rejected.Count(r => r.Reason == NotPaperWhite) }) { Took = took.Said };
    }

    /// <summary>Times the detection's steps one after another, for <see cref="RenderDifferenceResult.Took"/>.</summary>
    private sealed class StepClock
    {
        private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        private readonly System.Text.StringBuilder said = new();

        public void Step(string name)
        {
            said.Append(said.Length == 0 ? "" : " ").Append(name).Append('=').Append(clock.ElapsedMilliseconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            clock.Restart();
        }

        public string Said => said.ToString();
    }

    /// <summary>
    /// Entry 417: a light hole's rim, in the radius of the circle fitted through it: looked for out to 1.2 of it from the circle's centre, met
    /// by half the rays from that centre or more, so the arc goes round more than half of it and fixes the circle, and nothing within a third
    /// of it of the centre. A ring, in round numbers. On Quack's three scans the faint side of a rim was often missing and the arcs met 0.59
    /// to 0.79 of the rays.
    /// </summary>
    internal const double RimReach = 1.2, RimClosure = 0.5, RimClear = 1.0 / 3;

    /// <summary>Entry 417: the circle through a blob's own pixels, the hole's centre where its rim shows only as an arc; null where they make none.</summary>
    private static (double X, double Y, double Radius)? RimCircle(byte[] binary, int width, ImageBlob blob)
    {
        var points = new List<(double X, double Y)>();
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                if (binary[(y * width) + x] != 0)
                {
                    points.Add((x, y));
                }
            }
        }

        return FitCircle(points);
    }

    /// <summary>
    /// Entry 417: the circle through <paramref name="points"/> by least squares on x squared plus y squared (Kasa's fit), so an arc gives the
    /// centre of its circle where a hull or a mean would give the arc's own. Null for fewer than ten points or points on no circle.
    /// </summary>
    internal static (double X, double Y, double Radius)? FitCircle(IReadOnlyList<(double X, double Y)> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 10)
        {
            return null;
        }

        // Centred on the points' mean, so the sums stay small.
        double mx = points.Average(p => p.X), my = points.Average(p => p.Y);
        double sxx = 0, syy = 0, sxy = 0, sxz = 0, syz = 0, sz = 0;
        foreach (var (px, py) in points)
        {
            double u = px - mx, v = py - my, z = (u * u) + (v * v);
            sxx += u * u; syy += v * v; sxy += u * v; sxz += u * z; syz += v * z; sz += z;
        }

        // u^2 + v^2 = a u + b v + c; with u and v of mean zero the first two normal equations do not involve c.
        double det = (sxx * syy) - (sxy * sxy);
        if (Math.Abs(det) < 1e-9)
        {
            return null;
        }

        double a = ((sxz * syy) - (syz * sxy)) / det, b = ((syz * sxx) - (sxz * sxy)) / det, c = sz / points.Count;
        double radius2 = c + (a * a / 4) + (b * b / 4);
        return radius2 <= 0 ? null : (mx + (a / 2), my + (b / 2), Math.Sqrt(radius2));
    }

    /// <summary>Entry 417: whether nothing of the residual lies within <paramref name="radius"/> pixels of the centre, so a hole's inside reads as paper.</summary>
    private static bool LightInside(byte[] binary, int width, int height, double cx, double cy, double radius)
    {
        for (int y = Math.Max(0, (int)(cy - radius)); y <= Math.Min(height - 1, (int)(cy + radius)); y++)
        {
            for (int x = Math.Max(0, (int)(cx - radius)); x <= Math.Min(width - 1, (int)(cx + radius)); x++)
            {
                if (((x - cx) * (x - cx)) + ((y - cy) * (y - cy)) <= radius * radius && binary[(y * width) + x] != 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>What a mark the sheet's own printing explains, moved or blurred within <see cref="MovedPrintInches"/>, is refused with.</summary>
    internal const string PrintedDot = "the bull's own printed center dot, read darker than the rest of the print, and wholly inside it";

    /// <summary>
    /// How far past a printed dot's edge a mark may reach and still lie inside it, inches: the registration's worst residual on the reported
    /// photograph was 0.009 in, and a photograph's blur spreads a dot's edge by about as much again.
    /// </summary>
    internal const double PrintedDotSlackInches = 0.02;

    /// <summary>
    /// Error report 52: the solid dots of a bull no wider than the largest hole, in page dmm. The 2 MOA sheet's center dot is 0.197 in across;
    /// the C bull's black disc and every ring are far wider, and a ring is not a solid disc.
    /// </summary>
    private static List<(double X, double Y, double Radius)> PrintedDots(Scene scene, RenderDifferenceOptions options) =>
        [.. scene.Items.OfType<DiscBand>()
            .Where(d => d.Layer == SceneLayer.Bulls && d.InnerRadius == 0 && d.OuterShape == DiscShape.Circle
                && (d.Colour.R + d.Colour.G + d.Colour.B) < 3 * 128 && d.OuterRadius / 254.0 <= options.LargestHoleInches)
            .Select(d => (d.CentreX / 2.0, d.CentreY / 2.0, d.OuterRadius / 2.0))];

    /// <summary>Whether every corner of a mark's hull lies within a printed dot, widened by <paramref name="slack"/> page dmm.</summary>
    private static bool InsideAPrintedDot(List<(double X, double Y, double Radius)> dots, IReadOnlyList<PointD> hull, IPageMapping registration, double slack)
    {
        if (hull.Count == 0)
        {
            return false;
        }

        var corners = hull.Select(registration.ToPage).ToList();
        return dots.Any(d => corners.All(c => Math.Sqrt(((c.X - d.X) * (c.X - d.X)) + ((c.Y - d.Y) * (c.Y - d.Y))) <= d.Radius + slack));
    }

    /// <summary>
    /// Whether a mark reads darker than the render expects there, on average: a hole seen through to a light backing makes print lighter, and
    /// one seen through to a dark backing inside a solid dot cannot be told from the dot. A dot the photograph shows darker than the rest of
    /// the print is darker.
    /// </summary>
    private static bool DarkerThanThePrint(GrayImage observed, GrayImage expected, double[] paper, int block, ImageBlob blob, int width, double inkFraction)
    {
        double sum = 0;
        int n = 0;
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                int i = (y * width) + x;
                double e = 1 - ((1 - (expected.Pixels[i] / 255.0)) * (1 - inkFraction));
                sum += (observed.Pixels[i] / Math.Max(1, PaperAt(paper, block, observed.Width, observed.Height, x, y))) - e;
                n++;
            }
        }

        return n > 0 && sum < 0;
    }

    internal const string MovedPrint = "the sheet's own printing, moved or blurred by a crinkle, and not a clean round hole";

    /// <summary>
    /// Entry 415 section 2: whether the print moved as one piece by no more than <paramref name="reach"/> image pixels, and blurred by no more
    /// than the opening ignores, explains every pixel of residue in <paramref name="blob"/>: for some one shift, each pixel lies between the
    /// darkest and the lightest the shifted render has within the opening's radius of it. One shift for the whole mark, because a crinkle moves
    /// the print, not each pixel on its own; allowed each its own, a hole on a fine grid's crossing was explained away by the lines around it.
    /// Residue left over that the opening would keep, a disc of its radius, means something the print cannot explain is there.
    /// </summary>
    private static bool ExplainedByMovedPrint(GrayImage observed, GrayImage expected, double[] paper, int block, byte[] binary, int width, ImageBlob blob,
        double inkFraction, double range, double threshold, double reach, int open)
    {
        int height = observed.Height, r = Math.Max(1, (int)Math.Ceiling(reach));
        double least = Math.PI * open * open;

        // The residue's own pixels and their place against the paper.
        var pixels = new List<(int X, int Y, double N)>();
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                int i = (y * width) + x;
                if (binary[i] != 0)
                {
                    pixels.Add((x, y, observed.Pixels[i] / Math.Max(1, PaperAt(paper, block, width, height, x, y))));
                }
            }
        }

        if (pixels.Count < least)
        {
            return false;
        }

        // The render's darkest and lightest within the opening's radius, over the box the shifts can reach.
        int left = Math.Max(0, blob.Left - r), top = Math.Max(0, blob.Top - r);
        int right = Math.Min(width - 1, blob.Left + blob.Width - 1 + r), bottom = Math.Min(height - 1, blob.Top + blob.Height - 1 + r);
        int bw = right - left + 1, bh = bottom - top + 1;
        var (darkest, lightest) = DiscExtremes(expected, left, top, bw, bh, open);

        int step = Math.Max(1, r / 8);
        for (int dy = -r; dy <= r; dy += step)
        {
            for (int dx = -r; dx <= r; dx += step)
            {
                if ((dx * dx) + (dy * dy) > r * r)
                {
                    continue;
                }

                int unexplained = 0;
                foreach (var (x, y, n) in pixels)
                {
                    int u = Math.Clamp(x + dx, left, right) - left, v = Math.Clamp(y + dy, top, bottom) - top;
                    double low = 1 - ((1 - (darkest[(v * bw) + u] / 255.0)) * (1 - inkFraction));
                    double high = 1 - ((1 - (lightest[(v * bw) + u] / 255.0)) * (1 - inkFraction));
                    if (255 * Math.Max(0, Math.Max(low - n, n - high)) / range >= threshold && ++unexplained >= least)
                    {
                        break;
                    }
                }

                if (unexplained < least)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The darkest and lightest of <paramref name="image"/> within <paramref name="radius"/> of each pixel of a box, the disc clipped to the
    /// image. Entry 474 section 1: the disc is taken row by row, each of its rows a stretch along an image row, and each image row's stretches
    /// of every half width come from the one before by two more pixels, so a pixel costs about three times the radius rather than the
    /// disc's area; the extremes are the disc's own (<c>DiscExtremesTests</c> holds them to the pixel against the disc walked whole).
    /// </summary>
    internal static (byte[] Darkest, byte[] Lightest) DiscExtremes(GrayImage image, int left, int top, int bw, int bh, int radius)
    {
        int width = image.Width, height = image.Height, right = left + bw - 1, bottom = top + bh - 1;
        var darkest = new byte[bw * bh];
        var lightest = new byte[bw * bh];
        Array.Fill(darkest, (byte)255);

        // A disc's half width d rows from its centre.
        var half = new int[radius + 1];
        for (int d = 0; d <= radius; d++)
        {
            while (((half[d] + 1) * (half[d] + 1)) + (d * d) <= radius * radius)
            {
                half[d]++;
            }
        }

        var lo = new byte[bw];
        var hi = new byte[bw];
        for (int v = Math.Max(0, top - radius); v <= Math.Min(height - 1, bottom + radius); v++)
        {
            int row = v * width;
            for (int w = 0; w <= radius; w++)
            {
                // The stretch of half width w about each x of the box, from the one of half width w - 1.
                for (int x = left; x <= right; x++)
                {
                    int k = x - left;
                    if (w == 0)
                    {
                        lo[k] = hi[k] = image.Pixels[row + x];
                        continue;
                    }

                    if (x - w >= 0)
                    {
                        byte e = image.Pixels[row + x - w];
                        lo[k] = Math.Min(lo[k], e);
                        hi[k] = Math.Max(hi[k], e);
                    }

                    if (x + w <= width - 1)
                    {
                        byte e = image.Pixels[row + x + w];
                        lo[k] = Math.Min(lo[k], e);
                        hi[k] = Math.Max(hi[k], e);
                    }
                }

                // Every pixel of the box this image row is d rows from, where the disc's row there is this half width.
                for (int d = 0; d <= radius; d++)
                {
                    if (half[d] != w)
                    {
                        continue;
                    }

                    foreach (int y in d == 0 ? (ReadOnlySpan<int>)[v] : [v - d, v + d])
                    {
                        if (y < top || y > bottom)
                        {
                            continue;
                        }

                        int at = (y - top) * bw;
                        for (int k = 0; k < bw; k++)
                        {
                            darkest[at + k] = Math.Min(darkest[at + k], lo[k]);
                            lightest[at + k] = Math.Max(lightest[at + k], hi[k]);
                        }
                    }
                }
            }
        }

        return (darkest, lightest);
    }

    /// <summary>Image pixels per page inch at an image point, from the registration's local area scale.</summary>
    /// <summary>The long side of a blob's bounding box over its short side: the shape number of NOTES-FROM-PLANNING.md entry 88 section 1.</summary>
    internal static double BoxAspect(ImageBlob blob)
    {
        ArgumentNullException.ThrowIfNull(blob);
        return Math.Max(blob.Width, blob.Height) / Math.Max(1.0, Math.Min(blob.Width, blob.Height));
    }

    internal static double LocalPixelsPerInch(IPageMapping registration, PointD image)
    {
        var (xx, xy, yx, yy) = registration.Jacobian(image);
        return 254 / Math.Sqrt(Math.Abs((xx * yy) - (xy * yx)));
    }

    /// <summary>
    /// The size of a single hole, graded by what supports it (NOTES-FROM-PLANNING.md entries 81 and 82).
    /// <list type="bullet">
    /// <item><b>The sheet's own marks first</b>, where it has enough of them (NOTES-FROM-PLANNING.md entry 141 section 4, replacing the
    /// first rule of entry 82). A hole is not the bullet, and how much smaller it is depends on the paper, the backing, the velocity and,
    /// on a photograph, the light it was taken in: question 38 measured the same holes at 0.90 to 1.45 times the bullet across nine
    /// photographs of four sheets of known calibre, where the scans of those sheets read 0.92 to 0.95. The sheet's own marks carry all of
    /// that already, because whatever the light did to one hole it did to all of them.</item>
    /// <item><b>A calibre</b> named is the fallback, used as it is for the veto and the flags.</item>
    /// <item><b>Without one, the sheet's quarter-point round mark</b>, clamped to the sizes a bullet hole can have, SmallestHoleInches to
    /// LargestHoleInches, so no reference outside what a bullet makes is ever adopted. From MarksForSheetSize round marks it is trusted for
    /// both. From MarksForTentativeSize it only flags, tentatively, because the quarter-point of a handful of marks is little better than
    /// a guess, and the veto falls back to the bound.</item>
    /// <item><b>Two sizes.</b> Where the round marks fall clearly into two groups, no one size fits: a sheet shot with two calibres, or one
    /// with as many merged pairs as single holes. Nothing is flagged, the veto falls back to the bound, and the description asks for the
    /// calibre, one sentence rather than a flag on half the sheet (entry 82 section 3).</item>
    /// <item><b>The bound alone</b> otherwise: the smallest hole any bullet makes. A blob with less area than SplitMinimumHoles of those is
    /// not two holes of any calibre, so the veto still works on a sheet with no holes to learn from, which is where the residue is worst.
    /// It flags nothing, because every real hole is larger than the smallest.</item>
    /// </list>
    /// </summary>
    /// <summary>How many times the others' median area a mark must have to stand out on a sheet of two to four marks, entry 243 section 2.1.</summary>
    internal const double StandsOut = 2.0;

    internal static HoleSizeReference SizeReference(IReadOnlyList<double> roundDiameters, RenderDifferenceOptions options)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        int n = roundDiameters.Count;
        double bound = options.SmallestHoleInches;
        var order = roundDiameters.Order().ToList();

        // NOTES-FROM-PLANNING.md entry 161 section 3, which amends entry 141 section 4: a named calibre never replaces the sheet's own
        // measured reference for the doubles test. Entry 141 let the sheet outrank a calibre from twelve marks and said that below twelve
        // there was no evidence either way. Entry 161 is that evidence: a friend's scan of ten 6.5 Creedmoor shots, detected perfectly, whose
        // holes measure 0.297 in across the middle against the 0.249 in the calibre predicts. With the calibre named, five of the ten were
        // called possibly two holes, every one of them a false alarm, and the reading got worse for being told the truth.
        //
        // The marks are a measurement. The calibre is a fact about the bullet. The relationship between the two is the thing not known,
        // and it has now been measured at 0.765 to 1.127 across scans alone, so a reference made by multiplying the calibre by one constant
        // is wrong by up to half a hole's area in one direction or the other. So wherever the sheet has marks enough for any reference, the
        // reference is the sheet's, and a calibre does only what nothing else can: keep a single small hole from being split, which only
        // needs it to be roughly right.
        //
        // The quarter-point is what makes it safe to do this on a sheet that may hold the very doubles it is judging. A merged pair measures
        // larger than anything else on the sheet, so it sits at the top of the order and moves the lower quartile not at all.
        double? named = options.CalibreInches;
        double? median = n > 0 ? order[n / 2] : null;
        string Against(string said) =>
            named is { } c && median is { } m && Math.Abs((m / c) - 1) > CalibreDisagrees
                ? said + string.Create(inv, $"; these marks measure {m:0.000} in across the middle and the caliber named would make about {c:0.000} in, so the sheet's own marks are used")
                : said;

        if (n >= options.MarksForSheetSize && TwoSizes(order) is { } groups)
        {
            // NOTES-FROM-PLANNING.md entry 149 section 2, answering question 40, and it amends entry 82 section 3 rather than working
            // around it: where the marks fall into two clear sizes, the quarter-point of the SMALLER group is the hole size, instead of
            // refusing to read one. If the smaller marks are singles, the doubles are flagged. If they are a second, smaller calibre, the
            // larger holes are flagged and entry 140 section 3.2's guard turns that flood into one question about the calibre. Entry 161
            // agrees: this is the sheet's own reference, so it applies whether or not a calibre was named.
            double smaller = Math.Clamp(order[Math.Max(0, groups.Cut / 4)], bound, options.LargestHoleInches);
            // The calibre still vetoes a split here, which is the one job it does that the sheet cannot: a stroke of hand ink joined to a
            // single hole is one hole, and on a sheet of two sizes the sheet's own marks are the thing in doubt.
            return new HoleSizeReference(HoleSizeSource.TwoSizes, named ?? bound, smaller, n, string.Create(inv,
                $"the marks fall into two sizes, about {groups.Small:0.00} and {groups.Large:0.00} in across; a hole is taken as {smaller:0.000} in, the quarter-point of the {groups.Cut} smaller marks, so the larger ones are flagged: name the caliber to be sure which of the two sizes a single shot makes"),
                median, named);
        }

        double quarter = n > 0 ? Math.Clamp(order[n / 4], bound, options.LargestHoleInches) : bound;
        if (n >= options.MarksForSheetSize)
        {
            return new HoleSizeReference(HoleSizeSource.Sheet, quarter, quarter, n,
                Against(string.Create(inv, $"a hole is taken as {quarter:0.000} in, the quarter-point of {n} round marks")), median, named);
        }

        if (n >= options.MarksForTentativeSize)
        {
            // A handful of marks is enough to flag against, tentatively, and not enough to veto a split with. The calibre is the better
            // veto here where there is one, because a veto only needs it to be roughly right.
            return new HoleSizeReference(HoleSizeSource.SheetTentative, named ?? bound, quarter, n, Against(named is null
                ? string.Create(inv, $"a hole is taken as about {quarter:0.000} in from only {n} round marks, so oversized marks are flagged tentatively; name the caliber to be sure")
                : string.Create(inv, $"a hole is taken as about {quarter:0.000} in from only {n} round marks, so oversized marks are flagged tentatively")), median, named);
        }

        // Too few marks to measure a reference from. A calibre keeps a single hole from being split, and flags nothing: a flag from the
        // calibre alone would be the constant again, wrong by up to half a hole's area on the scans measured so far.
        if (named is { } calibre)
        {
            return new HoleSizeReference(HoleSizeSource.Calibre, calibre, null, n, string.Create(inv,
                $"this sheet has {n} round mark{(n == 1 ? "" : "s")} of its own, too few to measure a hole from, so no mark is judged oversized; the caliber named keeps a single hole from being split"),
                median, named);
        }

        return new HoleSizeReference(HoleSizeSource.Bound, bound, null, n, string.Create(inv,
            $"with {n} round mark{(n == 1 ? "" : "s")} and no caliber, a hole is only known to be at least {bound:0.00} in, so no mark is judged oversized"), median, named);
    }

    /// <summary>
    /// How far, as a fraction, the marks' own median and the hole the calibre predicts must differ before the description says so. Entry 161
    /// section 3.2: a disagreement that large is information the shooter wants, and it is how that defect would have been caught. A tenth,
    /// because the scans measured so far put a sheet's own hole within that of its neighbours and outside it of the constant.
    /// </summary>
    public const double CalibreDisagrees = 0.10;

    /// <summary>
    /// Two clearly separate sizes among the round marks, or null: the split of the sorted log areas with the largest between-group
    /// variance, each group at least a quarter of the marks, whose group medians differ by at least the oversize ratio in area and whose
    /// gap is at least five pooled standard deviations. A continuous spread of sizes, however wide, is not two sizes: an even spread cut in
    /// half is only about three and a half apart.
    /// </summary>
    internal static (double Small, double Large, int Cut)? TwoSizes(IReadOnlyList<double> sortedDiameters)
    {
        var logs = sortedDiameters.Select(d => 2 * Math.Log(d)).ToList();
        int n = logs.Count, least = Math.Max(3, (int)Math.Ceiling(n / 4.0));
        int bestCut = -1;
        double bestBetween = 0;
        for (int cut = least; cut <= n - least; cut++)
        {
            double m1 = logs.Take(cut).Average(), m2 = logs.Skip(cut).Average();
            double between = cut * (n - cut) * (m2 - m1) * (m2 - m1);
            if (between > bestBetween)
            {
                (bestBetween, bestCut) = (between, cut);
            }
        }

        if (bestCut < 0)
        {
            return null;
        }

        var small = logs.Take(bestCut).ToList();
        var large = logs.Skip(bestCut).ToList();
        static double Sd(List<double> v)
        {
            double m = v.Average();
            return Math.Sqrt(v.Sum(x => (x - m) * (x - m)) / Math.Max(1, v.Count - 1));
        }

        double pooled = Math.Sqrt((Sd(small) * Sd(small) + (Sd(large) * Sd(large))) / 2);
        double gap = large.Average() - small.Average();
        double medianSmall = sortedDiameters[bestCut / 2], medianLarge = sortedDiameters[bestCut + ((n - bestCut) / 2)];
        return gap >= Math.Log(1.35) && gap >= 5 * pooled ? (medianSmall, medianLarge, bestCut) : null;
    }

    /// <summary>
    /// The expected image aligned to the observed one: each bull's cell shifted by the phase correlation of its expected and
    /// observed patches, both normalised by local paper, where the peak is clear and the shift within reach; everything else by
    /// the median of those shifts. The shifts are held on a grid of 16 pixels.
    /// </summary>
    private static (GrayImage Aligned, IReadOnlyList<PointD> Shifts) Align(GrayImage observed, GrayImage expected, double[] paper, int block, double inkFraction,
        IReadOnlyList<(double X, double Y, double HalfWidth, double HalfHeight)> cells, IPageMapping registration, double maximumShift, IImagingBackend backend)
    {
        int width = observed.Width, height = observed.Height;
        var found = new List<(int Left, int Top, int Right, int Bottom, PointD Shift)>();
        var shifts = new List<PointD>();

        // Entry 352 item 4: each cell is measured on its own, from images nothing writes to, so the cells are measured at once and their
        // results gathered in the cells' order, which is all that reads them: the same shifts, a fifth of the time on the bench's sheet.
        var each = new (int Left, int Top, int Right, int Bottom, PointD Shift, bool Usable)[cells.Count];

        // Alan's queue of 2026-12-11, item 3: the render's level depends only on its byte, so it is looked up; and the paper's level is
        // blended from the same columns and rows, with the same weights, as PaperAt works them out pixel by pixel, so every byte is the same.
        var shaded = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            shaded[v] = (byte)Math.Clamp(Math.Round(255 * (1 - ((1 - (v / 255.0)) * (1 - inkFraction)))), 0, 255);
        }

        int bw = (width + block - 1) / block, bh = (height + block - 1) / block;
        Parallel.For(0, cells.Count, k =>
        {
            var cell = cells[k];
            var corners = new[] { new PointD(cell.X - cell.HalfWidth, cell.Y - cell.HalfHeight), new PointD(cell.X + cell.HalfWidth, cell.Y - cell.HalfHeight), new PointD(cell.X + cell.HalfWidth, cell.Y + cell.HalfHeight), new PointD(cell.X - cell.HalfWidth, cell.Y + cell.HalfHeight) }
                .Select(registration.ToImage).ToList();
            int left = Math.Max(0, (int)Math.Floor(corners.Min(c => c.X))), top = Math.Max(0, (int)Math.Floor(corners.Min(c => c.Y)));
            int right = Math.Min(width - 1, (int)Math.Ceiling(corners.Max(c => c.X))), bottom = Math.Min(height - 1, (int)Math.Ceiling(corners.Max(c => c.Y)));
            int w = right - left + 1, h = bottom - top + 1;
            if (w < 32 || h < 32)
            {
                each[k] = (left, top, right, bottom, new PointD(double.NaN, double.NaN), false);
                return;
            }

            var e = new byte[w * h];
            var n = new byte[w * h];
            var columns = new PaperAxis[w];
            for (int x = 0; x < w; x++)
            {
                columns[x] = PaperAxis.Of(left + x, block, bw);
            }

            for (int y = 0; y < h; y++)
            {
                var row = PaperAxis.Of(top + y, block, bh);
                for (int x = 0; x < w; x++)
                {
                    int i = ((top + y) * width) + left + x;
                    double p = Math.Max(1, PaperAxis.Blend(paper, bw, columns[x], row));
                    e[(y * w) + x] = shaded[expected.Pixels[i]];
                    n[(y * w) + x] = (byte)Math.Clamp(Math.Round(255 * observed.Pixels[i] / p), 0, 255);
                }
            }

            var (shift, response) = backend.PhaseCorrelate(new GrayImage(w, h, e), new GrayImage(w, h, n));
            bool usable = response >= 0.05 && Math.Sqrt((shift.X * shift.X) + (shift.Y * shift.Y)) <= maximumShift;
            each[k] = (left, top, right, bottom, usable ? shift : new PointD(double.NaN, double.NaN), usable);
        });

        foreach (var (left, top, right, bottom, shift, usable) in each)
        {
            shifts.Add(shift);
            if (usable)
            {
                found.Add((left, top, right, bottom, shift));
            }
        }

        var median = found.Count == 0 ? new PointD(0, 0) : new PointD(Median(found.Select(f => f.Shift.X)), Median(found.Select(f => f.Shift.Y)));
        const int grid = 16;
        int gw = (width + grid - 1) / grid, gh = (height + grid - 1) / grid;
        var sx = new double[gw * gh];
        var sy = new double[gw * gh];
        for (int j = 0; j < gh; j++)
        {
            for (int i = 0; i < gw; i++)
            {
                int cx = (i * grid) + (grid / 2), cy = (j * grid) + (grid / 2);
                var covering = found.FirstOrDefault(f => cx >= f.Left && cx <= f.Right && cy >= f.Top && cy <= f.Bottom);
                var s = covering.Right > 0 ? covering.Shift : median;
                sx[(j * gw) + i] = s.X;
                sy[(j * gw) + i] = s.Y;
            }
        }

        var pixels = new byte[width * height];
        Parallel.For(0, height, y =>
        {
            int j = y / grid;
            for (int x = 0; x < width; x++)
            {
                int g = (j * gw) + (x / grid);
                pixels[(y * width) + x] = Sample(expected, x - sx[g], y - sy[g]);
            }
        });

        return (new GrayImage(width, height, pixels), shifts);
    }

    private static byte Sample(GrayImage image, double x, double y)
    {
        if (!(x >= 0 && y >= 0 && x <= image.Width - 1 && y <= image.Height - 1))
        {
            return 255;
        }

        int x0 = (int)x, y0 = (int)y, x1 = Math.Min(x0 + 1, image.Width - 1), y1 = Math.Min(y0 + 1, image.Height - 1);
        double fx = x - x0, fy = y - y0;
        var p = image.Pixels;
        int w = image.Width;
        return (byte)Math.Clamp(Math.Round(((1 - fy) * (((1 - fx) * p[(y0 * w) + x0]) + (fx * p[(y0 * w) + x1]))) + (fy * (((1 - fx) * p[(y1 * w) + x0]) + (fx * p[(y1 * w) + x1])))), 0, 255);
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        int n = sorted.Length;
        return n % 2 == 1 ? sorted[n / 2] : (sorted[(n / 2) - 1] + sorted[n / 2]) / 2;
    }

    /// <summary>
    /// The image pixels inside the page, NOTES-FROM-PLANNING.md entry 23 section 4: the page's edge in dmm, 64 points a side, mapped into
    /// the image through the registration, and filled row by row by the even-odd rule at pixel centres. The points along each side
    /// follow a photograph's curved mapping as well as a scan's straight one.
    /// </summary>
    /// <summary>
    /// Where shots are looked for: each bull's cell, from the spacing of the bulls. NOTES-FROM-PLANNING.md entry 189 section 4, Unholy: a
    /// sheet with one bull, such as every zeroing grid, has no spacing, so its one cell was a point, every hole on it was refused as out in
    /// the margins, and none of the four zeroing grids could find a single hole. A bull with no cell of its own takes the measurement grid
    /// it sits in, which is where a zeroing group lands; one with no grid either keeps the point, and is refused as before rather than
    /// guessed at. The renderer's own use of the cells, keeping the sheet's name clear of them, is not changed.
    /// </summary>
    internal static IReadOnlyList<(double X, double Y, double HalfWidth, double HalfHeight)> DetectionCells(TargetDefinition definition)
    {
        var cells = BullCells.Of(definition);
        if (definition.Grids is not { Count: > 0 } grids || cells.All(c => c.HalfWidth > 0 && c.HalfHeight > 0))
        {
            return cells;
        }

        return [.. cells.Select(c => c.HalfWidth > 0 && c.HalfHeight > 0
            ? c
            : grids.FirstOrDefault(g => Math.Abs(c.X - g.CentreX) <= g.HalfX && Math.Abs(c.Y - g.CentreY) <= g.HalfY) is { } grid
                ? ((double)grid.CentreX, (double)grid.CentreY, (double)grid.HalfX, (double)grid.HalfY)
                : c)];
    }

    internal static bool[] SheetMask(int pageWidth, int pageHeight, IPageMapping registration, int width, int height, double inset = 0)
    {
        double left = inset, top = inset, right = pageWidth - inset, bottom = pageHeight - inset;
        const int PerSide = 64;
        var edge = new List<PointD>(4 * PerSide);
        for (int side = 0; side < 4; side++)
        {
            for (int k = 0; k < PerSide; k++)
            {
                double t = (double)k / PerSide;
                var page = side switch
                {
                    0 => new PointD(left + (t * (right - left)), top),
                    1 => new PointD(right, top + (t * (bottom - top))),
                    2 => new PointD(right - (t * (right - left)), bottom),
                    _ => new PointD(left, bottom - (t * (bottom - top))),
                };
                edge.Add(registration.ToImage(page));
            }
        }

        var inside = new bool[width * height];
        Parallel.For(0, height, y =>
        {
            var crossings = new List<double>();
            for (int k = 0; k < edge.Count; k++)
            {
                PointD a = edge[k], b = edge[(k + 1) % edge.Count];
                if ((a.Y <= y) != (b.Y <= y))
                {
                    crossings.Add(a.X + ((y - a.Y) * (b.X - a.X) / (b.Y - a.Y)));
                }
            }

            crossings.Sort();
            for (int c = 0; c + 1 < crossings.Count; c += 2)
            {
                int x0 = Math.Max(0, (int)Math.Ceiling(crossings[c])), x1 = Math.Min(width - 1, (int)Math.Floor(crossings[c + 1]));
                for (int x = x0; x <= x1; x++)
                {
                    inside[(y * width) + x] = true;
                }
            }
        });

        return inside;
    }

    /// <summary>
    /// The observed image with every pixel beyond the sheet set to the sheet's paper level: the 90th percentile of the pixels inside the
    /// sheet that the render calls paper. The caller's image is not changed.
    /// </summary>
    private static GrayImage WithinSheet(GrayImage observed, GrayImage expected, bool[] inside)
    {
        if (Array.TrueForAll(inside, i => i))
        {
            return observed;
        }

        // Phase 9 (2026-10-20): counted a row at a time on every core and added up; a count is the same whatever order it is added in.
        int width = observed.Width;
        var histogram = new long[256];
        Parallel.For(0, observed.Height, () => new long[256], (y, _, local) =>
        {
            for (int i = y * width, end = i + width; i < end; i++)
            {
                if (inside[i] && expected.Pixels[i] >= 250)
                {
                    local[observed.Pixels[i]]++;
                }
            }

            return local;
        }, local =>
        {
            lock (histogram)
            {
                for (int level = 0; level < 256; level++)
                {
                    histogram[level] += local[level];
                }
            }
        });
        long count = histogram.Sum();

        byte paper = 255;
        for (int level = 0, seen = 0; level < 256 && count > 0; level++)
        {
            seen += (int)histogram[level];
            if (seen >= 0.9 * count)
            {
                paper = (byte)level;
                break;
            }
        }

        var pixels = new byte[observed.Pixels.Length];
        Parallel.For(0, observed.Height, y =>
        {
            for (int i = y * width, end = i + width; i < end; i++)
            {
                pixels[i] = inside[i] ? observed.Pixels[i] : paper;
            }
        });

        return new GrayImage(observed.Width, observed.Height, pixels);
    }

    /// <summary>The 95th percentile of the observed pixels inside the sheet's edge band that the render calls paper, per block, with empty blocks filled from their neighbours and every block then the median of itself and its eight.</summary>
    private static double[] PaperField(GrayImage observed, GrayImage expected, int block, bool[] inside)
    {
        int bw = (observed.Width + block - 1) / block, bh = (observed.Height + block - 1) / block;
        var level = new double[bw * bh];
        Parallel.For(0, bh, j =>
        {
            var histogram = new int[256];
            for (int i = 0; i < bw; i++)
            {
                Array.Clear(histogram);
                int count = 0;
                for (int y = j * block; y < Math.Min(observed.Height, (j + 1) * block); y++)
                {
                    for (int x = i * block; x < Math.Min(observed.Width, (i + 1) * block); x++)
                    {
                        int k = (y * observed.Width) + x;
                        if (inside[k] && expected.Pixels[k] >= 230)
                        {
                            histogram[observed.Pixels[k]]++;
                            count++;
                        }
                    }
                }

                level[(j * bw) + i] = count < 16 ? double.NaN : Quantile(histogram, count, 0.95);
            }
        });

        for (int pass = 0; pass < Math.Max(bw, bh) && level.Any(double.IsNaN); pass++)
        {
            var next = (double[])level.Clone();
            for (int j = 0; j < bh; j++)
            {
                for (int i = 0; i < bw; i++)
                {
                    if (!double.IsNaN(level[(j * bw) + i]))
                    {
                        continue;
                    }

                    var around = Neighbours(level, bw, bh, i, j).Where(v => !double.IsNaN(v)).ToList();
                    next[(j * bw) + i] = around.Count == 0 ? double.NaN : around.Average();
                }
            }

            level = next;
        }

        // NOTES-FROM-PLANNING.md entry 233: the median of each block and its eight, not their mean. A mean carries a lit block's level a block
        // and a half into a shadow beside it, and on three kitchen counter photographs the paper there read darker than it was: a hand's shadow
        // across the bottom third made false holes and hid a real one. A median follows a shadow's edge to within a block.
        var smoothed = new double[level.Length];
        for (int j = 0; j < bh; j++)
        {
            for (int i = 0; i < bw; i++)
            {
                var around = new List<double>();
                for (int dj = -1; dj <= 1; dj++)
                {
                    for (int di = -1; di <= 1; di++)
                    {
                        if (i + di >= 0 && i + di < bw && j + dj >= 0 && j + dj < bh && !double.IsNaN(level[((j + dj) * bw) + i + di]))
                        {
                            around.Add(level[((j + dj) * bw) + i + di]);
                        }
                    }
                }

                around.Sort();
                smoothed[(j * bw) + i] = around.Count == 0 ? 245 : around[around.Count / 2];
            }
        }

        return smoothed;
    }

    private static IEnumerable<double> Neighbours(double[] level, int bw, int bh, int i, int j)
    {
        for (int dj = -1; dj <= 1; dj++)
        {
            for (int di = -1; di <= 1; di++)
            {
                if ((di != 0 || dj != 0) && i + di >= 0 && i + di < bw && j + dj >= 0 && j + dj < bh)
                {
                    yield return level[((j + dj) * bw) + i + di];
                }
            }
        }
    }

    /// <summary>Along one axis, the two blocks either side of each pixel and the second's share, exactly as <see cref="PaperAt"/> works them out.</summary>
    private static (int A, int B, double T)[] PaperPlaces(int block, int length, int blocks)
    {
        var places = new (int A, int B, double T)[length];
        for (int x = 0; x < length; x++)
        {
            double f = ((x + 0.5) / block) - 0.5;
            int a = Math.Clamp((int)Math.Floor(f), 0, blocks - 1);
            places[x] = (a, Math.Min(a + 1, blocks - 1), Math.Clamp(f - a, 0, 1));
        }

        return places;
    }

    private static double PaperAt(double[] level, int block, int width, int height, int x, int y)
    {
        int bw = (width + block - 1) / block, bh = (height + block - 1) / block;
        return PaperAxis.Blend(level, bw, PaperAxis.Of(x, block, bw), PaperAxis.Of(y, block, bh));
    }

    /// <summary>
    /// One column's or one row's place among the paper's blocks: the two blocks either side and the weight of the second, which
    /// <see cref="PaperAt"/> and <see cref="Align"/> share, so a level worked out once for a whole row is the very number worked out alone.
    /// </summary>
    private readonly record struct PaperAxis(int Lower, int Upper, double Weight)
    {
        public static PaperAxis Of(int at, int block, int blocks)
        {
            double f = ((at + 0.5) / block) - 0.5;
            int lower = Math.Clamp((int)Math.Floor(f), 0, blocks - 1);
            return new PaperAxis(lower, Math.Min(lower + 1, blocks - 1), Math.Clamp(f - lower, 0, 1));
        }

        public static double Blend(double[] level, int blocksAcross, PaperAxis column, PaperAxis row)
        {
            int i0 = column.Lower, i1 = column.Upper, j0 = row.Lower, j1 = row.Upper;
            double tx = column.Weight, ty = row.Weight;
            return ((1 - ty) * (((1 - tx) * level[(j0 * blocksAcross) + i0]) + (tx * level[(j0 * blocksAcross) + i1]))) + (ty * (((1 - tx) * level[(j1 * blocksAcross) + i0]) + (tx * level[(j1 * blocksAcross) + i1])));
        }
    }

    /// <summary>
    /// The share of solid ink reading lighter than <see cref="LightInk"/> of its paper from which the bulls may be in a color (entry 297): a red
    /// or blue bull reads near 0.8 in the value image and black ink near 0.2, and the bulls hold most of a sheet's ink.
    /// </summary>
    internal const double ColourGate = 0.15, LightInk = 0.55;

    /// <summary>The share of the pixels the render calls solid ink that read lighter than <see cref="LightInk"/> of their paper.</summary>
    private static double LightInkShare(GrayImage observed, GrayImage expected, double[] paper, int block)
    {
        int ink = 0, light = 0;
        for (int y = 0; y < observed.Height; y += 3)
        {
            for (int x = 0; x < observed.Width; x += 3)
            {
                int k = (y * observed.Width) + x;
                if (expected.Pixels[k] <= 20)
                {
                    ink++;
                    light += observed.Pixels[k] / Math.Max(1, PaperAt(paper, block, observed.Width, observed.Height, x, y)) > LightInk ? 1 : 0;
                }
            }
        }

        return ink == 0 ? 0 : (double)light / ink;
    }

    /// <summary>The three ink levels of a sheet whose bulls may be in a color, and the expected artwork drawn with them.</summary>
    private sealed record ColourInks(GrayImage Expected, double Rest, double Lines, double Solid);

    /// <summary>
    /// Entry 297: the bulls' lines and numbers, their large solid areas (<see cref="BullColours.Solid"/>) and every other ink measured on their
    /// own in the photograph, each as the median ratio to local paper where the render calls it solid, and the expected artwork redrawn so
    /// that each pixel is as dark as its inks' coverage at the levels measured, relative to the black ink the residual is scaled by. Null
    /// where a part has too few pixels to measure.
    /// </summary>
    private static ColourInks? Inks(GrayImage observed, Scene scene, double dpi, IPageMapping registration, GrayImage all, double[] paper, int block, double inkAll)
    {
        int width = observed.Width, height = observed.Height;
        GrayImage Part(Func<SceneItem, bool> keep) =>
            ExpectedImage.Render(Artwork(scene with { Items = [.. scene.Items.Where(keep)] }, dpi), dpi, registration, width, height);
        var lines = Part(i => BullColours.Coloured(i.Layer) && !BullColours.Solid(i));
        var solid = Part(i => BullColours.Coloured(i.Layer) && BullColours.Solid(i));
        double? Level(Func<int, bool> where)
        {
            var ratios = new List<double>();
            for (int y = 0; y < height; y += 2)
            {
                for (int x = 0; x < width; x += 2)
                {
                    int k = (y * width) + x;
                    if (where(k))
                    {
                        ratios.Add(observed.Pixels[k] / Math.Max(1, PaperAt(paper, block, width, height, x, y)));
                    }
                }
            }

            if (ratios.Count < 50)
            {
                return null;
            }

            ratios.Sort();
            return Math.Min(1, ratios[ratios.Count / 2]);
        }

        double rest = Level(k => all.Pixels[k] <= 20 && lines.Pixels[k] >= 235 && solid.Pixels[k] >= 235) ?? inkAll;
        if (Level(k => lines.Pixels[k] <= 20) is not { } lineLevel)
        {
            return null;
        }

        double solidLevel = Level(k => solid.Pixels[k] <= 20) ?? lineLevel;
        double scale = Math.Max(0.05, 1 - rest);
        var pixels = new byte[width * height];
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                int k = (y * width) + x;
                double cLines = 1 - (lines.Pixels[k] / 255.0), cSolid = 1 - (solid.Pixels[k] / 255.0);
                double cRest = Math.Max(0, 1 - (all.Pixels[k] / 255.0) - cLines - cSolid);
                double dark = (cRest * (1 - rest)) + (cLines * (1 - lineLevel)) + (cSolid * (1 - solidLevel));
                pixels[k] = (byte)Math.Clamp(Math.Round(255 * (1 - (dark / scale))), 0, 255);
            }
        });

        return new ColourInks(new GrayImage(width, height, pixels), rest, lineLevel, solidLevel);
    }

    /// <summary>The median ratio of observed to local paper where the render calls solid ink.</summary>
    private static double InkFraction(GrayImage observed, GrayImage expected, double[] paper, int block)
    {
        var histogram = new int[1001];
        int count = 0;
        for (int y = 0; y < observed.Height; y += 2)
        {
            for (int x = 0; x < observed.Width; x += 2)
            {
                int k = (y * observed.Width) + x;
                if (expected.Pixels[k] <= 20)
                {
                    double ratio = observed.Pixels[k] / Math.Max(1, PaperAt(paper, block, observed.Width, observed.Height, x, y));
                    histogram[Math.Clamp((int)Math.Round(ratio * 1000), 0, 1000)]++;
                    count++;
                }
            }
        }

        if (count == 0)
        {
            return 0.25;
        }

        int seen = 0;
        for (int b = 0; b <= 1000; b++)
        {
            seen += histogram[b];
            if (seen * 2 >= count)
            {
                return b / 1000.0;
            }
        }

        return 0.25;
    }

    private static double Quantile(int[] histogram, int count, double q)
    {
        long target = Math.Max(1, (long)Math.Ceiling(q * count)), seen = 0;
        for (int i = 0; i < histogram.Length; i++)
        {
            seen += histogram[i];
            if (seen >= target)
            {
                return i;
            }
        }

        return histogram.Length - 1;
    }

    private readonly record struct BlobMoments(double X, double Y, double Ink, double Elongation, double AxisX, double AxisY, double Major);

    /// <summary>
    /// The residual-weighted centroid inside the hull, the mean expected ink coverage there, and the weighted second moments:
    /// the ratio of the principal standard deviations, the major axis, and the standard deviation along it, pixels.
    /// </summary>
    private static BlobMoments Moments(byte[] residual, GrayImage expected, int width, ImageBlob blob)
    {
        double sw = 0, sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0, ink = 0;
        int n = 0;
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                int i = (y * width) + x;
                double weight = residual[i];
                sw += weight;
                sx += weight * x;
                sy += weight * y;
                sxx += weight * x * x;
                syy += weight * y * y;
                sxy += weight * x * y;
                ink += 1 - (expected.Pixels[i] / 255.0);
                n++;
            }
        }

        if (sw == 0)
        {
            return new BlobMoments(blob.Left + (blob.Width / 2.0), blob.Top + (blob.Height / 2.0), 0, 1, 1, 0, 0);
        }

        double mx = sx / sw, my = sy / sw;
        double a = (sxx / sw) - (mx * mx), c = (syy / sw) - (my * my), b = (sxy / sw) - (mx * my);
        double mean = (a + c) / 2, root = Math.Sqrt((((a - c) / 2) * ((a - c) / 2)) + (b * b));
        double major = Math.Max(0, mean + root), minor = Math.Max(1e-9, mean - root), angle = 0.5 * Math.Atan2(2 * b, a - c);
        return new BlobMoments(mx, my, ink / Math.Max(1, n), Math.Sqrt(major / minor), Math.Cos(angle), Math.Sin(angle), Math.Sqrt(major));
    }

    /// <summary>Two centres by residual-weighted two-means over the hull, started one standard deviation either side of the centroid along the major axis.</summary>
    private static (double X, double Y)[] Split(byte[] residual, int width, ImageBlob blob, BlobMoments m)
    {
        // Entry 352 item 4: which pixels take part does not change between iterations, so they are found once, in the order they were
        // always visited, rather than twenty times with a test against the hull for each; and once an iteration leaves both centres exactly
        // where they were, every later one would too, so the loop stops there. The sums are the same additions in the same order, so the
        // centres are the same to the last bit; this was half of finding the holes on the bench's sheet.
        var pixels = new List<(int X, int Y, double Weight)>();
        for (int y = blob.Top; y < blob.Top + blob.Height; y++)
        {
            var (from, to) = RowInside(blob, y);
            for (int x = from; x <= to; x++)
            {
                double weight = residual[(y * width) + x];
                if (weight != 0)
                {
                    pixels.Add((x, y, weight));
                }
            }
        }

        var centres = new (double X, double Y)[] { (m.X - (m.Major * m.AxisX), m.Y - (m.Major * m.AxisY)), (m.X + (m.Major * m.AxisX), m.Y + (m.Major * m.AxisY)) };
        // Entry 410 section 3: squares as products rather than Math.Pow, and the pixels in flat arrays; the sums are the same additions in
        // the same order, and a square written as a product is the correctly rounded one on every platform.
        int count = pixels.Count;
        var px = new double[count];
        var py = new double[count];
        var pw = new double[count];
        for (int p = 0; p < count; p++)
        {
            (px[p], py[p], pw[p]) = (pixels[p].X, pixels[p].Y, pixels[p].Weight);
        }

        for (int iteration = 0; iteration < 20; iteration++)
        {
            var sw = new double[2];
            var sx = new double[2];
            var sy = new double[2];
            double ax = centres[0].X, ay = centres[0].Y, bx = centres[1].X, by = centres[1].Y;
            for (int p = 0; p < count; p++)
            {
                double x = px[p], y = py[p], weight = pw[p];
                double dax = x - ax, day = y - ay, dbx = x - bx, dby = y - by;
                int k = (dax * dax) + (day * day) <= (dbx * dbx) + (dby * dby) ? 0 : 1;
                sw[k] += weight;
                sx[k] += weight * x;
                sy[k] += weight * y;
            }

            var before = (centres[0], centres[1]);
            for (int k = 0; k < 2; k++)
            {
                if (sw[k] > 0)
                {
                    centres[k] = (sx[k] / sw[k], sy[k] / sw[k]);
                }
            }

            if (before == (centres[0], centres[1]))
            {
                break;
            }
        }

        return centres;
    }

    /// <summary>
    /// The one hole-sized part of a mark joined to what lies beside it, or null, entry 291 section 7 item 4. The mark's own pixels, filled, are
    /// opened with a disc <see cref="RenderDifferenceOptions.JoinedOpening"/> of a hole across, widened in steps to
    /// <see cref="RenderDifferenceOptions.JoinedOpeningMost"/> until it works: a hole survives it and a ring's line or a strip of paper does
    /// not. A hole is returned only where exactly one part of at least a quarter of a hole survives, it holds half a hole
    /// to 1.6 holes, and it keeps no more than <see cref="RenderDifferenceOptions.JoinedKeepsAtMost"/> of the mark; its centre is the residual
    /// weighted centroid over its own hull, and it carries the whole mark's area in holes as <see cref="RenderDifferenceHole.JoinedHoles"/>.
    /// </summary>
    private static RenderDifferenceHole? JoinedHole(byte[] closed, byte[] binary, byte[] residual, GrayImage expected, int width, int height, ImageBlob blob,
        double ppi, double single, double markAreaIn, RenderDifferenceOptions options, IImagingBackend backend)
    {
        var (mask, left, top, w, h) = FilledMask(closed, width, height, blob, (int)Math.Ceiling(options.JoinedOpeningMost * single * ppi) + 2);
        int total = mask.Count(v => v != 0);
        double oneHole = Math.PI * Math.Pow(single / 2, 2);
        ImageBlob? part = null;
        // The smallest opening that leaves one hole-sized part: a wider neck where the hole meets a ring needs a wider disc to cut.
        for (double fraction = options.JoinedOpening; part is null && total > 0 && fraction <= options.JoinedOpeningMost + 1e-9; fraction += 0.05)
        {
            int radius = Math.Max(2, (int)Math.Round(fraction * single * ppi));
            var opened = backend.Morphology(new GrayImage(w, h, mask), MorphologyOperation.Open, radius);
            var parts = backend.FilledBlobs(opened).Where(p => p.Area / (ppi * ppi) >= 0.25 * oneHole).ToList();
            if (parts.Count == 0)
            {
                break;
            }

            double holesOf = parts[0].Area / (ppi * ppi) / oneHole;
            if (parts.Count == 1 && holesOf >= 0.5 && holesOf <= 1.6 && parts[0].Area <= options.JoinedKeepsAtMost * total)
            {
                part = parts[0];
            }
        }

        if (part is null)
        {
            return null;
        }
        var placed = new ImageBlob(part.Area, part.Left + left, part.Top + top, part.Width, part.Height, [.. part.Hull.Select(q => new PointD(q.X + left, q.Y + top))]);
        return Polygon(placed.Hull).Area > 0 ? HoleAt(placed, binary, residual, expected, width, height, ppi, options) with { JoinedHoles = markAreaIn / oneHole } : null;
    }

    /// <summary>The largest 8-connected part of a 0/1 mask, with every gap inside it that the border cannot reach filled.</summary>
    private static byte[] LargestFilled(byte[] mask, int w, int h)
    {
        var label = new int[w * h];
        int best = 0, bestCount = 0, next = 0;
        var queue = new Queue<int>();
        for (int start = 0; start < mask.Length; start++)
        {
            if (mask[start] == 0 || label[start] != 0)
            {
                continue;
            }

            int count = 0;
            label[start] = ++next;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                count++;
                int x = i % w, y = i / w;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                        {
                            continue;
                        }

                        int j = (ny * w) + nx;
                        if (mask[j] != 0 && label[j] == 0)
                        {
                            label[j] = next;
                            queue.Enqueue(j);
                        }
                    }
                }
            }

            if (count > bestCount)
            {
                (best, bestCount) = (next, count);
            }
        }

        // Background the border reaches, 4-connected, stays background; everything else is the part, its gaps filled.
        var outside = new bool[w * h];
        for (int i = 0; i < mask.Length; i++)
        {
            int x = i % w, y = i / w;
            if ((x == 0 || y == 0 || x == w - 1 || y == h - 1) && label[i] != best)
            {
                outside[i] = true;
                queue.Enqueue(i);
            }
        }

        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            int x = i % w, y = i / w;
            Span<int> near = [x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, y > 0 ? i - w : -1, y < h - 1 ? i + w : -1];
            foreach (int j in near)
            {
                if (j >= 0 && !outside[j] && label[j] != best)
                {
                    outside[j] = true;
                    queue.Enqueue(j);
                }
            }
        }

        var filled = new byte[w * h];
        for (int i = 0; i < filled.Length; i++)
        {
            filled[i] = best != 0 && !outside[i] ? (byte)1 : (byte)0;
        }

        return filled;
    }

    /// <summary>The fraction of 360 rays from the centre, one pixel steps, that meet a foreground pixel of <paramref name="binary"/> within <paramref name="reach"/> pixels.</summary>
    private static double Closure(byte[] binary, int width, int height, double cx, double cy, double reach)
    {
        int closed = 0;
        for (int k = 0; k < 360; k++)
        {
            double dx = Math.Cos(k * Math.PI / 180), dy = Math.Sin(k * Math.PI / 180);
            for (double r = 0; r <= reach; r++)
            {
                int x = (int)Math.Round(cx + (r * dx)), y = (int)Math.Round(cy + (r * dy));
                if (x < 0 || y < 0 || x >= width || y >= height)
                {
                    break;
                }

                if (binary[(y * width) + x] != 0)
                {
                    closed++;
                    break;
                }
            }
        }

        return closed / 360.0;
    }

    /// <summary>
    /// Entry 410 section 3: the pixels of one row of a blob's box that are inside its hull, as the first and last, or an empty run (first after
    /// last). A hull is convex and <see cref="Inside"/> asks one sign of each edge's cross product, which along a row changes at most once
    /// per edge, so the pixels it accepts on a row are one run: found from the two ends, they are exactly the pixels testing every one gave,
    /// in the same order, at a fraction of the tests. A hull of fewer than three points is tested pixel by pixel as before.
    /// </summary>
    internal static (int From, int To) RowInside(ImageBlob blob, int y)
    {
        int first = blob.Left, last = blob.Left + blob.Width - 1;
        if (blob.Hull.Count < 3)
        {
            return (first, last) is var all && Enumerable.Range(first, blob.Width).All(x => Inside(blob.Hull, x, y)) ? all : NotAHullRow(blob, y);
        }

        // Entry 447 section 4.3: a pixel is inside where no edge of the hull puts it on the other side, and each edge's test, as it is
        // computed, changes side at most once along a row, so the pixels inside a row are one run. From one pixel known to be inside, the
        // run's two ends are found by halving rather than by testing every pixel from each end of the box, which on a large mark with a
        // long hull was most of the time spent on its moments. The ends are the same pixels; a row where no inside pixel is found where
        // the hull's edges cross it is walked as before.
        if (InsideOnRow(blob.Hull, y, first, last) is { } inside)
        {
            int low = first, high = inside;
            while (low < high)
            {
                int middle = low + ((high - low) / 2);
                if (Inside(blob.Hull, middle, y))
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            int from = low;
            low = inside;
            high = last;
            while (low < high)
            {
                int middle = low + ((high - low + 1) / 2);
                if (Inside(blob.Hull, middle, y))
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return (from, low);
        }

        return RowInsideWalked(blob, y);
    }

    /// <summary>A pixel of row <paramref name="y"/> inside the hull, between where its edges cross the row, or null where that one is not inside.</summary>
    private static int? InsideOnRow(IReadOnlyList<PointD> hull, int y, int first, int last)
    {
        double low = double.PositiveInfinity, high = double.NegativeInfinity;
        for (int i = 0; i < hull.Count; i++)
        {
            var a = hull[i];
            var b = hull[(i + 1) % hull.Count];
            if ((a.Y > y || y > b.Y) && (b.Y > y || y > a.Y))
            {
                continue;
            }

            double x0 = a.Y == b.Y ? Math.Min(a.X, b.X) : a.X + ((y - a.Y) * (b.X - a.X) / (b.Y - a.Y));
            double x1 = a.Y == b.Y ? Math.Max(a.X, b.X) : x0;
            low = Math.Min(low, x0);
            high = Math.Max(high, x1);
        }

        if (!(low <= high))
        {
            return null;
        }

        int middle = (int)Math.Clamp(Math.Round((low + high) / 2), first, last);
        return Inside(hull, middle, y) ? middle : null;
    }

    /// <summary>The row's run found pixel by pixel from each end of the box, as it always was.</summary>
    internal static (int From, int To) RowInsideWalked(ImageBlob blob, int y)
    {
        int first = blob.Left, last = blob.Left + blob.Width - 1;
        while (first <= last && !Inside(blob.Hull, first, y))
        {
            first++;
        }

        while (last >= first && !Inside(blob.Hull, last, y))
        {
            last--;
        }

        return (first, last);
    }

    /// <summary>A degenerate hull's row: its single run where it has one, or no pixels where its inside pixels are not one run.</summary>
    private static (int From, int To) NotAHullRow(ImageBlob blob, int y)
    {
        var inside = Enumerable.Range(blob.Left, blob.Width).Where(x => Inside(blob.Hull, x, y)).ToList();
        if (inside.Count == 0)
        {
            return (blob.Left, blob.Left - 1);
        }

        if (inside[^1] - inside[0] + 1 != inside.Count)
        {
            throw new InvalidOperationException("a hull of fewer than three points whose inside pixels are not one run");
        }

        return (inside[0], inside[^1]);
    }

    private static bool Inside(IReadOnlyList<PointD> hull, double x, double y)
    {
        int sign = 0;
        for (int i = 0; i < hull.Count; i++)
        {
            var a = hull[i];
            var b = hull[(i + 1) % hull.Count];
            double cross = ((b.X - a.X) * (y - a.Y)) - ((b.Y - a.Y) * (x - a.X));
            if (cross == 0)
            {
                continue;
            }

            int s = Math.Sign(cross);
            if (sign == 0)
            {
                sign = s;
            }
            else if (s != sign)
            {
                return false;
            }
        }

        return true;
    }

    private static (double Area, double X, double Y) Polygon(IReadOnlyList<PointD> hull)
    {
        double a = 0, sx = 0, sy = 0;
        for (int i = 0; i < hull.Count; i++)
        {
            var p = hull[i];
            var q = hull[(i + 1) % hull.Count];
            double cross = (p.X * q.Y) - (q.X * p.Y);
            a += cross;
            sx += (p.X + q.X) * cross;
            sy += (p.Y + q.Y) * cross;
        }

        return a == 0 ? (0, double.NaN, double.NaN) : (Math.Abs(a) / 2, sx / (3 * a), sy / (3 * a));
    }

    /// <summary>
    /// The declared exclusion zones of stage S5, page dmm: every marker's footprint with its quiet zone, every code's modules
    /// with its quiet zone, the data block, and the identifier text.
    /// </summary>
    private static List<Zone> Zones(TargetDefinition definition, Scene scene, int tile)
    {
        var zones = new List<Zone>();
        if (definition.Fiducials is { } fiducials)
        {
            double half = (fiducials.MarkerSize / 2.0) + fiducials.QuietZone;
            zones.AddRange(PageRegistration.ExpectedMarkers(definition, tile).Select(m => new Zone($"marker {m.Id}", m.X - half, m.Y - half, m.X + half, m.Y + half)));
        }

        var codeItems = scene.Items.OfType<RectFill>().Where(r => r.Layer == SceneLayer.Codes).ToList();
        if (definition.Codes is { } codes && codeItems.Count > 0)
        {
            double quiet = (codes.QuietZone ?? 4) * codes.ModuleSize;
            foreach (var group in codeItems.GroupBy(r => codes.Positions.Select((p, k) => (k, Distance: Math.Pow((r.X / 2.0) - p.X, 2) + Math.Pow((r.Y / 2.0) - p.Y, 2))).MinBy(t => t.Distance).k))
            {
                zones.Add(new Zone($"code {group.Key}", group.Min(r => r.X / 2.0) - quiet, group.Min(r => r.Y / 2.0) - quiet, group.Max(r => (r.X + r.Width) / 2.0) + quiet, group.Max(r => (r.Y + r.Height) / 2.0) + quiet));
            }
        }

        if (definition.DataBlock is { } data)
        {
            zones.Add(new Zone("the data block", data.X, data.Y, data.X + data.Width, data.Y + data.Height));
        }

        foreach (var text in scene.Items.OfType<TextRun>().Where(t => t.Layer == SceneLayer.Identifier))
        {
            double size = text.FontSize / 2.0, length = 0.6 * size * text.Text.Length, x = text.X / 2.0, baseline = text.Baseline / 2.0;
            double left = text.Anchor switch { TextAnchor.Centre => x - (length / 2), TextAnchor.Right => x - length, _ => x };
            zones.Add(new Zone("the identifier", left - 10, baseline - size - 10, left + length + 10, baseline + (0.3 * size) + 10));
        }

        return zones;
    }
}
