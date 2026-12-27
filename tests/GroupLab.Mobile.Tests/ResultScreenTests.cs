using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using OpenCvSharp;
using Window = Avalonia.Controls.Window;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 291 section 2: the result screen. The picture upright as the sheet is, whichever way the phone was held,
/// across the width with nothing empty after it; the holes fixed on their own page and never by touching the result; the Camera and Result
/// buttons showing which is on screen without looking disabled.
/// </summary>
public class ResultScreenTests
{
    private static readonly TestPhone ThePhone = new();

    private static Window Started()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(ThePhone, Avalonia.Application.Current!, () => "US", null);
        }

        var window = new Window { Width = 412, Height = 915 };
        window.Show();
        return window;
    }

    /// <summary>The sample sheet at half its resolution, turned by <paramref name="turns"/> quarter turns clockwise, with no orientation tag.</summary>
    private static string Turned(int turns)
    {
        using var sheet = Cv2.ImRead(Repo.PathTo("samples", "gl-cf25-ltr-d-25-shots-600-dpi.png"), ImreadModes.Color);
        using var half = new Mat();
        Cv2.Resize(sheet, half, new OpenCvSharp.Size(0, 0), 0.5, 0.5, InterpolationFlags.Area);
        using var turned = new Mat();
        if (turns == 0)
        {
            half.CopyTo(turned);
        }
        else
        {
            Cv2.Rotate(half, turned, turns switch { 1 => RotateFlags.Rotate90Clockwise, 2 => RotateFlags.Rotate180, _ => RotateFlags.Rotate90Counterclockwise });
        }

        string path = Path.Combine(ThePhone.CacheFolder, $"held-{turns}.png");
        Cv2.ImWrite(path, turned);
        return path;
    }

    private static PhoneResult Analyzed(string photo)
    {
        var result = PhoneAnalysis.Run(photo, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, null, CancellationToken.None);
        Assert.Null(result.Failure);
        return result;
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheSheetIsShownUprightWhicheverWayThePhoneWasHeldAcrossTheWidthWithNothingEmptyAfterIt(int held)
    {
        var window = Started();
        var result = Analyzed(Turned(held));
        var sheet = Assert.IsType<SheetReference>(result.State.Scale);
        using var bitmap = new Avalonia.Media.Imaging.Bitmap(result.State.ImagePath!);
        double w = bitmap.PixelSize.Width, h = bitmap.PixelSize.Height;

        // The page's top middle is drawn above its bottom middle, and straight above it: the sheet upright, as the registration found it.
        int turns = result.State.ViewQuarterTurns;
        var top = ViewRotation.ToDisplay(sheet.Mapping.ToImage(new PointD(1080, 300)), turns, w, h);
        var bottom = ViewRotation.ToDisplay(sheet.Mapping.ToImage(new PointD(1080, 2500)), turns, w, h);
        Assert.True(bottom.Y - top.Y > 4 * Math.Abs(bottom.X - top.X), $"held {held}: turned {turns}, top {top}, bottom {bottom}");

        var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        var picture = view.GetVisualDescendants().OfType<ResultView.SheetPicture>().Single();
        Assert.Equal(turns, picture.Turns);
        Assert.True(picture.Shown.Height > picture.Shown.Width, "a portrait sheet is shown portrait");

        // Across the width of its column, and exactly as tall as the picture: no box a screen high with the picture in a corner of it.
        var column = (Control)picture.GetVisualParent()!;
        Assert.InRange(picture.Bounds.Width, column.Bounds.Width - 1, column.Bounds.Width + 1);
        Assert.InRange(picture.Bounds.Height, (picture.Bounds.Width * picture.Shown.Height / picture.Shown.Width) - 1, (picture.Bounds.Width * picture.Shown.Height / picture.Shown.Width) + 1);
        window.Close();
    }

    [AvaloniaFact]
    public void HolesAreFixedOnTheirOwnPageUnderACrosshairAndOnlyDoneOrAYesKeepsTheChanges()
    {
        var window = Started();
        var result = Analyzed(Turned(0));
        var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();

        // The result's picture takes no touch: it has nothing to move a hole with.
        var picture = view.GetVisualDescendants().OfType<ResultView.SheetPicture>().Single();
        Assert.False(picture.Focusable);

        FixHolesPage Open()
        {
            Press(view, "Fix holes");
            return view.GetVisualDescendants().OfType<FixHolesPage>().Single();
        }

        int Shots() => view.GetVisualDescendants().OfType<ResultView.SheetPicture>().Any()
            ? PhoneAnalysis.Store().Get(SessionId(view))!.ShotCount
            : -1;

        // A hole added and then undone is no change, and Back goes straight back.
        var page = Open();
        var viewer = page.Picture;
        viewer.CentreOn(new PointD(50, 50));
        page.Press();
        Assert.Equal(26, page.State.Shots.Count(s => s.IsShot));
        page.Undo();
        Assert.False(page.Changed);
        page.Leave();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(view.GetVisualDescendants().OfType<FixHolesPage>());

        // A change and then Back asks; throwing it away leaves the result as it was.
        page = Open();
        page.Picture.CentreOn(new PointD(50, 50));
        page.Press();
        page.Leave();
        Dispatcher.UIThread.RunJobs();
        Assert.True(page.Asking);
        Press(page, "Throw them away");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(25, Shots());

        // Move: pick up the hole under the crosshair, drag its circle (entry 309 section 3.3), put it down; Remove another; zoom in; Done
        // measures again.
        page = Open();
        var shots = page.State.Shots.Where(s => s.IsShot).ToList();
        page.Picture.ZoomBy(4);
        page.Picture.CentreOn(shots[0].Image);

        // Entry 309 section 3.1: each circle is the bullet's size, so it grows with the zoom rather than staying a fixed mark.
        double radius = page.Picture.HoleRadius(shots[0].Image);
        Assert.NotEqual(9, radius);
        page.Picture.ZoomBy(1.5);
        page.Picture.CentreOn(shots[0].Image);
        Assert.InRange(page.Picture.HoleRadius(shots[0].Image) / radius, 1.49, 1.51);
        page.Move();
        page.Picture.DragHeld(new Avalonia.Vector(12, 0));
        Assert.Equal(page.Picture.HeldAt, page.Picture.Centre);
        Assert.True(page.Picture.HeldMovedInches > 0);
        page.Press();
        var moved = page.State.Shots.Single(s => s.Id == shots[0].Id).Image;
        Assert.True(moved.X - shots[0].Image.X > 1, $"moved from {shots[0].Image} to {moved}");
        page.Picture.CentreOn(shots[1].Image);
        page.Remove();
        Assert.Equal(24, page.State.Shots.Count(s => s.IsShot));
        Press(page, "Done");
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(view.GetVisualDescendants().OfType<FixHolesPage>());
        Assert.Equal(24, Shots());
        window.Close();
    }

    /// <summary>
    /// Error report 27 and entry 401 (nightly 183, Android): a hole added in Fix holes asks which bull it was fired at, and whatever the
    /// answer, GroupLab's choice, another bull or the ×, the page went blank: the sheet had taken the page's picture into its own layer and
    /// handing it back failed, so nothing could be seen, fixed or kept. Each answer now gives the page back whole, and Done counts the hole.
    /// </summary>
    [AvaloniaFact]
    public void AnsweringWhichBullAHoleWasFiredAtGivesFixHolesBackWholeAndDoneCountsIt()
    {
        var window = Started();
        var result = Analyzed(Turned(0));
        var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();

        bool Whole(FixHolesPage page) => page.GetVisualDescendants().OfType<MarkingAPage.Viewer>().Any(v => v.IsEffectivelyVisible)
            && page.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "fix-done" || Words(b) == "Done");

        static string Named(Button b) => Avalonia.Automation.AutomationProperties.GetName(b) is { Length: > 0 } name ? name : b.Content as string ?? "";

        Button Answer(FixHolesPage page, Func<Button, bool> which) =>
            Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(page).OfType<Button>().First(which);

        foreach (string answer in new[] { "choice", "another", "dismiss" })
        {
            Press(view, "Fix holes");
            var page = view.GetVisualDescendants().OfType<FixHolesPage>().Single();
            page.Picture.CentreOn(new PointD(50, 50));
            page.Press();
            Dispatcher.UIThread.RunJobs();
            var bulls = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(page).OfType<Button>().Where(b => Named(b).StartsWith("Bull ", StringComparison.Ordinal)).ToList();
            Assert.True(bulls.Count >= 2, "the question of which bull was not asked: bulls " + page.State.Bulls.Count + ", content " + page.Content?.GetType().Name + ", buttons " + string.Join(" | ", Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(page).OfType<Button>().Select(Named)));
            var button = answer switch
            {
                "choice" => Answer(page, b => Named(b).EndsWith("(GroupLab's choice)", StringComparison.Ordinal)),
                "another" => Answer(page, b => Named(b).StartsWith("Bull ", StringComparison.Ordinal) && !Named(b).EndsWith("(GroupLab's choice)", StringComparison.Ordinal)),
                _ => Answer(page, b => b.Content as string == "×"),
            };
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.True(Whole(page), $"Fix holes is not whole after answering with {answer}");
            Assert.Equal(26, page.State.Shots.Count(s => s.IsShot));
            Press(page, "Done");
            Assert.Empty(view.GetVisualDescendants().OfType<FixHolesPage>());
            Assert.Equal(26, PhoneAnalysis.Store().Get(SessionId(view))!.ShotCount);
            Assert.NotEmpty(view.GetVisualDescendants().OfType<ResultView.SheetPicture>());

            // Back to 25 for the next answer: the hole is removed in Fix holes again.
            Press(view, "Fix holes");
            page = view.GetVisualDescendants().OfType<FixHolesPage>().Single();
            var added = page.State.Shots.Where(s => s.IsShot).MaxBy(s => s.Id)!;
            page.Picture.CentreOn(added.Image);
            page.Remove();
            Press(page, "Done");
            Assert.Equal(25, PhoneAnalysis.Store().Get(SessionId(view))!.ShotCount);
        }

        window.Close();
    }

    [AvaloniaFact]
    public void TheButtonForWhatIsShowingLooksSelectedAndNotDisabled()
    {
        var window = Started();
        var capture = new CapturePage();
        window.Content = capture;
        capture.ShowResult(new TextBlock { Text = "a result" });
        Dispatcher.UIThread.RunJobs();
        var buttons = capture.GetVisualDescendants().OfType<Button>().ToDictionary(Words, b => b);
        Assert.True(buttons["Result"].IsEffectivelyEnabled);
        // Issues 90 and 91: a tab, not a button: no fill on either, the one showing in amber over a thick amber line, the other plain.
        Assert.Contains(PhoneStyles.On, buttons["Result"].Classes);
        Assert.DoesNotContain(PhoneStyles.On, buttons["Capture"].Classes);
        foreach (string tab in new[] { "Capture", "Result" })
        {
            Assert.Contains(PhoneStyles.Tab, buttons[tab].Classes);
            Assert.DoesNotContain(PhoneStyles.Primary, buttons[tab].Classes);
        }
        window.Close();
    }

    /// <summary>
    /// Error report 26 (nightly 180, Android): with a result open, Capture shows the start inside the bar; closing that last target then
    /// showed the start alone while it was still in the bar's panel, and Avalonia refused it. Now the start is shown, with no bar.
    /// </summary>
    [AvaloniaFact]
    public void ClosingTheLastTargetAfterCaptureShowsTheStartAlone()
    {
        var window = Started();
        var capture = new CapturePage();
        window.Content = capture;
        var result = new TextBlock { Text = "a result" };
        capture.ShowResult(result);
        Dispatcher.UIThread.RunJobs();
        Press(capture, "Capture");
        Assert.Contains(capture.GetVisualDescendants().OfType<Button>(), b => Words(b) == "Result");

        capture.Closed(result);
        capture.ShowStart();
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(capture.GetVisualDescendants().OfType<Button>(), b => Words(b) == "Result");
        Assert.IsNotType<DockPanel>(capture.Content);
        window.Close();
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 318 section 1: a shot placed inside a mark much bigger than the bullet is on the phone's result, ringed on
    /// the picture and said in a sentence with the queue's own choices, and it goes when the person says the shot is on the hole.
    /// </summary>
    [AvaloniaFact]
    public void AMarkMuchBiggerThanTheBulletIsRingedAndSaidUntilThePersonSettlesIt()
    {
        var window = Started();
        var session = new MarkingSession();
        session.Open(Turned(0));
        session.SetCalibre(Calibre.Of(0.243));
        var scale = new LengthReference(new PointD(0, 0), new PointD(300, 0), 1);
        var assigned = new[] { new GroupLab.Core.Detection.AssignedShot(0, 0, 5, 0, 5, 3000, false), new GroupLab.Core.Detection.AssignedShot(1, 1, 5, 1, 5, 3000, false) };
        session.LoadDetections(scale, [new BullAim(0, "1", new PointD(300, 300)), new BullAim(1, "2", new PointD(700, 300))],
        [
            new DetectedShot(new PointD(300, 300), assigned[0], 0.22, new DetectedOversize(2.6, false, Joined: true, AcrossInches: 0.535, AcrossHoles: 2.3)),
            new DetectedShot(new PointD(700, 300), assigned[1], 0.24, null),
        ], new GroupLab.Core.Detection.ShotAssignmentResult(GroupLab.Core.Detection.AssignmentMethod.OneToOne, "test", assigned), [], "test");
        int flagged = session.State.Shots[0].Id;
        var view = new ResultView(new PhoneResult(session.State, null, null, null), new ShotSetup(Calibre.Of(0.243), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();

        string[] Said() => [.. view.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "")];
        var picture = view.GetVisualDescendants().OfType<ResultView.SheetPicture>().Single();
        Assert.Equal([flagged], picture.Flagged);
        Assert.Contains(Said(), t => t.Contains("2.2 times your bullet across", StringComparison.Ordinal));
        Assert.Contains("1 mark to check", Said());

        Press(view, "It is on the hole");
        Assert.Empty(view.GetVisualDescendants().OfType<ResultView.SheetPicture>().Single().Flagged);
        string[] Shown() => [.. view.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? "")];
        Assert.DoesNotContain(Shown(), t => t.Contains("times your bullet across", StringComparison.Ordinal));

        // Entry 374 section 4: the answered mark is folded up under one line, and Ask again brings it back to check.
        Assert.Contains("No marks left to check", Shown());
        Press(view, "Show the 1 answered mark");
        Assert.Contains(Shown(), t => t.Contains("times your bullet across", StringComparison.Ordinal));
        Press(view, ResultView.AskAgain);
        Assert.Equal([flagged], view.GetVisualDescendants().OfType<ResultView.SheetPicture>().Single().Flagged);
        Assert.Contains("1 mark to check", Said());
        window.Close();
    }

    private static long SessionId(ResultView view) =>
        (long)typeof(ResultView).GetField("sessionId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(view)!;

    /// <summary>
    /// A GL-CF25-LTR-C rendered at 300 dpi with fifteen holes at bulls 11 to 25, a third of an inch low and right, so they fit bulls 1 to 15
    /// two rows low just as well and the result asks which bulls were fired at (WhichBullsTests has the same sheet on the computer).
    /// </summary>
    private static string TwoWaysSheet()
    {
        var read = GroupLab.Core.Gltd.Json.GltdJsonReader.Read(File.ReadAllBytes(Repo.PathTo("targets", "GL-CF25-LTR-C.gltd.json")));
        var definition = read.Definition!;
        var render = GroupLab.Core.Rendering.SceneRasterizer.Rasterize(GroupLab.Core.Rendering.SceneBuilder.Build(definition).Pages[0], 300);
        var random = new Random(376);
        var scoring = definition.Bulls.Where(b => b.Scoring).ToList();
        double shift = 0.35 * 254;
        var holes = Enumerable.Range(10, 15).Select(k => GroupLab.Core.Detection.SyntheticSheet.SampleHole(random, scoring[k].X + shift + random.Next(-40, 41),
            scoring[k].Y + shift + random.Next(-40, 41), onInk: false, GroupLab.Core.Detection.HoleBacking.ScannerLid, 0.871)).ToList();
        double s = 254 / 300.0;
        var image = GroupLab.Core.Detection.SyntheticSheet.Compose(render, 300,
            new GroupLab.Core.Registration.HomographyMapping(new Homography([s, 0, 0.5 * s, 0, s, 0.5 * s, 0, 0, 1])), render.Width, render.Height, holes, [], random);
        string path = Path.Combine(ThePhone.CacheFolder, "two-ways.png");
        using (var mat = Mat.FromPixelData(image.Height, image.Width, MatType.CV_8UC1, image.Pixels))
        {
            Cv2.ImWrite(path, mat);
        }

        return path;
    }

    /// <summary>
    /// Error report 43 (nightly 222, iOS): on a sheet whose holes fit two sets of bulls, the × on "Which bulls did you fire at?" threw, because the
    /// result was put back while the question's layer still held it, and the person was left on the question. Every answer, GroupLab's guess,
    /// "Choose the bulls myself" and the ×, now takes the question away and leaves the result or How you shot this sheet on screen.
    /// </summary>
    [AvaloniaFact]
    public void EveryAnswerToWhichBullsPutsTheResultBackWithoutAnError()
    {
        var window = Started();
        var photo = TwoWaysSheet();
        foreach (string answer in new[] { "dismiss", "guess", "mine" })
        {
            var view = new ResultView(Analyzed(photo), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
            window.Content = view;
            Dispatcher.UIThread.RunJobs();
            var buttons = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(view).OfType<Button>().ToList();
            Assert.True(buttons.Any(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "which-bulls-mine"), "the sheet did not ask which bulls were fired at");
            Assert.All(buttons.Where(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b)?.StartsWith("which-bulls-", StringComparison.Ordinal) == true),
                b => Assert.True(b.IsEffectivelyVisible, "an answer to which bulls is not shown"));
            var button = answer switch
            {
                "dismiss" => buttons.First(b => b.Content as string == "×"),
                "guess" => buttons.First(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "which-bulls-0"),
                _ => buttons.First(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "which-bulls-mine"),
            };
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.DoesNotContain(Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(view).OfType<Button>(), b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "which-bulls-mine");
            if (answer == "mine")
            {
                Assert.IsType<BullsPage>(view.Content);
            }
            else
            {
                Assert.NotEmpty(view.GetVisualDescendants().OfType<ResultView.SheetPicture>());
            }
        }

        window.Close();
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 1 on the phone: in Fix holes a tap on a bull chooses it, a tap on another bull's hole gives the
    /// hole to it and a second tap takes it away, Done ends the choosing before it ends the page, and a tap on a hole with no bull chosen changes
    /// nothing, as Alan asked of this page.
    /// </summary>
    [AvaloniaFact]
    public void InFixHolesATapOnABullChoosesItAndATapOnAHoleGivesItOrTakesItAway()
    {
        var window = Started();
        var result = Analyzed(Turned(0));
        var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        Press(view, "Fix holes");
        var page = view.GetVisualDescendants().OfType<FixHolesPage>().Single();
        var viewer = page.Picture;
        viewer.ZoomBy(3);
        var state = page.State;
        var bull = state.Bulls.First(b => b.Scoring);
        var hole = state.Shots.First(s => s.IsShot && s.Bull is { } b && b != bull.Index);

        // A tap on a hole with no bull chosen changes nothing.
        viewer.CentreOn(hole.Image);
        viewer.TapAt(viewer.OnScreen(hole.Image));
        Assert.Null(page.Picking);
        Assert.False(page.Changed);

        // The bull's center, nearer than its own hole beside it.
        viewer.CentreOn(bull.Image);
        page.Tap(viewer.OnScreen(bull.Image));
        Assert.Equal(bull.Index, page.Picking);
        Assert.StartsWith($"Bull {bull.Label} chosen.", page.BullWords[0], StringComparison.Ordinal);

        viewer.CentreOn(hole.Image);
        page.Tap(viewer.OnScreen(hole.Image));
        Assert.Equal(bull.Index, page.State.Find(hole.Id)!.Bull);
        page.Tap(viewer.OnScreen(hole.Image));
        Assert.NotEqual(bull.Index, page.State.Find(hole.Id)!.Bull);

        Press(page, $"Done with bull {bull.Label}");
        Assert.Null(page.Picking);
        Assert.NotEmpty(view.GetVisualDescendants().OfType<FixHolesPage>());
        window.Close();
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 2 on the phone: "How you shot this sheet" opens the same two parts as the desktop's. The bulls
    /// fired at are GroupLab's until a bull is tapped, "Some bulls took two or more" turns a tap into a bull that took two, a load set on a row
    /// lands on that row's bulls, and the read-back says all of it.
    /// </summary>
    [AvaloniaFact]
    public void HowYouShotThisSheetTakesTheAnswerTheBullsTappedAndTheLoads()
    {
        var window = Started();
        var result = Analyzed(Turned(0));
        var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        var row = view.GetVisualDescendants().OfType<Button>().First(b => Words(b).StartsWith("How you shot this sheet", StringComparison.Ordinal));
        row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        var page = view.GetVisualDescendants().OfType<BullsPage>().Single();

        Assert.Equal(ShotPattern.OnePerBull, page.Pattern);
        Assert.StartsWith("Bulls left blank are found by themselves", page.UnusedText, StringComparison.Ordinal);

        var first = result.State.Bulls.First(b => b.Scoring).Index;
        page.Choose(ShotPattern.SomeTookMore);
        page.Tap(first);
        Assert.Contains(first, SheetReading.Doubled(view.GetVisualDescendants().OfType<BullsPage>().Single().Session.State.Rule));
        Assert.Contains("1 of them with two or more shots", page.ReadBackText, StringComparison.Ordinal);

        var rows = SheetReading.Rows(result.State.Bulls);
        page.Lay(LoadLayout.OneARow);
        page.SetLoad(rows[0], "Load A");
        Assert.Contains("row 1 as Load A", page.ReadBackText, StringComparison.Ordinal);
        window.Close();
    }

    /// <summary>
    /// Request 133 (issue 101): the question how the sheet was shot is also one line under Fix holes, before the figures, and opens the same page.
    /// </summary>
    [AvaloniaFact]
    public void HowYouShotTheSheetIsAlsoOfferedUnderFixHoles()
    {
        var window = Started();
        var view = new ResultView(Analyzed(Turned(0)), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        Button At(string id) => view.GetVisualDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == id);
        double Top(Visual v) => v.TranslatePoint(new Avalonia.Point(0, 0), view)!.Value.Y;
        Assert.True(Top(At("result-fix-holes")) < Top(At("result-how-shot-first")));
        Assert.True(Top(At("result-how-shot-first")) < Top(view.GetVisualDescendants().OfType<ResultView.SheetPicture>().First()));

        // Entry 535 section 1, Row A: the answer as it is, and a Change button a finger can press.
        Assert.Equal("One shot on each bull I used", view.GetVisualDescendants().OfType<TextBlock>()
            .Single(t => Avalonia.Automation.AutomationProperties.GetAutomationId(t) == "result-how-shot-answer").Text);
        Assert.True(At("result-how-shot-first").Bounds is { Height: >= 44, Width: >= 44 });

        At("result-how-shot-first").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Single(view.GetVisualDescendants().OfType<BullsPage>());
        window.Close();
    }

    /// <summary>
    /// Error report 100: with a bull set aside as a sighter, "Some bulls took two or more" pressed on its own card stays chosen before any bull
    /// is tapped, a bull tapped then takes two, and "One shot on each bull I used" can be chosen again. It went back by itself.
    /// </summary>
    [AvaloniaFact]
    public void SomeBullsTookTwoStaysChosenAfterSighters()
    {
        var window = Started();
        var view = new ResultView(Analyzed(Turned(0)), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        var row = view.GetVisualDescendants().OfType<Button>().First(b => Words(b).StartsWith("How you shot this sheet", StringComparison.Ordinal));
        row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        var page = view.GetVisualDescendants().OfType<BullsPage>().Single();
        List<RadioButton> Cards() => [.. page.GetVisualDescendants().OfType<RadioButton>().Where(r => r.GroupName == "shot-pattern")];
        void Press(int card)
        {
            Cards()[card].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
        }

        var bulls = page.Session.State.Bulls.Where(b => b.Scoring).Select(b => b.Index).ToList();
        page.PickSighters();
        page.Tap(bulls[1]);
        page.PickSighters();
        Dispatcher.UIThread.RunJobs();

        Press(1);
        Assert.Equal([false, true, false], Cards().Select(c => c.IsChecked == true));
        Assert.Contains(page.GetVisualDescendants().OfType<TextBlock>(), t => t.IsVisible && t.Text?.EndsWith(SheetReading.ThreeOrMore, StringComparison.Ordinal) == true);
        page.Tap(bulls[0]);
        Assert.Contains(bulls[0], SheetReading.Doubled(page.Session.State.Rule));
        page.Tap(bulls[0]);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([false, true, false], Cards().Select(c => c.IsChecked == true));

        Press(0);
        Assert.Equal([true, false, false], Cards().Select(c => c.IsChecked == true));
        window.Close();
    }

    /// <summary>
    /// Entry 532 section 3(a) on the phone: with sighters being chosen a tap sets a bull aside and a second counts it again; one set aside is
    /// still in its row, marked, and is not a bull a load or the group takes.
    /// </summary>
    [AvaloniaFact]
    public void ABullIsSetAsideAsASighterAndCountedAgain()
    {
        var window = Started();
        var view = new ResultView(Analyzed(Turned(0)), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        var row = view.GetVisualDescendants().OfType<Button>().First(b => Words(b).StartsWith("How you shot this sheet", StringComparison.Ordinal));
        row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        var page = view.GetVisualDescendants().OfType<BullsPage>().Single();
        MarkingState State() => page.Session.State;
        int Counted() => State().Shots.Count(s => s.IsShot && !GroupAnalysis.OnSighter(State(), s));
        var aim = State().Bulls.First(b => b.Scoring && State().Shots.Any(s => s.IsShot && s.Bull == b.Index));
        int before = Counted(), on = State().Shots.Count(s => s.IsShot && s.Bull == aim.Index);

        page.PickSighters();
        page.Tap(aim.Index);
        Dispatcher.UIThread.RunJobs();
        Assert.True(State().Bulls.First(b => b.Index == aim.Index) is { SetAside: true, Scoring: false });
        Assert.Equal(before - on, Counted());
        Assert.StartsWith("Set aside as a sighter, not counted in any load", page.SightersText, StringComparison.Ordinal);
        Assert.Contains(page.GetVisualDescendants().OfType<Button>(), b => Words(b).StartsWith("S " + aim.Label, StringComparison.Ordinal));

        // Back to the bulls fired at: a tap on a sighter changes nothing.
        page.PickSighters();
        page.Tap(aim.Index);
        Assert.True(State().Bulls.First(b => b.Index == aim.Index).SetAside);

        page.PickSighters();
        page.Tap(aim.Index);
        Assert.True(State().Bulls.First(b => b.Index == aim.Index) is { SetAside: false, Scoring: true });
        Assert.Equal(before, Counted());
        window.Close();
    }

    /// <summary>
    /// Entry 535 section 2, Marks A: on the result, on Fix holes and on the shared picture a sighter bull and a bull marked by hand carry their
    /// tags, clear of every hole, and the line under the result's picture says what gray and blue are.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASighterAndABullMarkedByHandAreTaggedOnEveryPicture(bool dark)
    {
        var window = Started();
        Avalonia.Application.Current!.RequestedThemeVariant = dark ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
        var result = Analyzed(Turned(0));
        var session = new MarkingSession();
        session.Load(result.State);
        var bulls = result.State.Bulls.Where(b => b.Scoring && result.State.Shots.Any(s => s.IsShot && s.Bull == b.Index)).Take(2).ToList();
        session.SetAsSighters([bulls[0].Index], aside: true);
        session.MarkByHand(bulls[1].Index, true);
        session.AddShot(new GroupLab.Core.Imaging.PointD(bulls[1].Image.X + 5, bulls[1].Image.Y + 5), bulls[1].Index);
        var view = new ResultView(result with { State = session.State }, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        void Draw()
        {
            Dispatcher.UIThread.RunJobs();
            Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Assert.NotNull(window.CaptureRenderedFrame());
        }

        void Tagged(IReadOnlyList<PlacedLook> looks)
        {
            Assert.Equal((bulls[0].Index, "Sighter"), looks.Where(l => l.Index == bulls[0].Index).Select(l => (l.Index, l.Word)).Single());
            Assert.Equal((bulls[1].Index, "By hand"), looks.Where(l => l.Index == bulls[1].Index).Select(l => (l.Index, l.Word)).Single());
        }

        Draw();
        Tagged(view.GetVisualDescendants().OfType<ResultView.SheetPicture>().First().LastLooks);
        Assert.Contains(view.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == BullLooks.Key(session.State) && t.IsVisible);

        Press(view, "Fix holes");
        Draw();
        var viewer = view.GetVisualDescendants().OfType<FixHolesPage>().Single().Picture;
        Tagged(viewer.LastLooks);
        Assert.All(viewer.LastLooks, l => Assert.DoesNotContain(viewer.LastTags!.Value.Holes, h => l.Tag.Overlaps(h.At, h.Radius)));

        var share = new SharePage(session.State, "Sheet", "2026-12-27", UnitSettings.Imperial, () => { }, BullPrint.Of(result.Definition));
        window.Content = share;
        Draw();
        Tagged(share.GetVisualDescendants().OfType<SharePicture>().Single().LastLooks);
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Default;
        window.Close();
    }

    /// <summary>
    /// Entry 532 section 3(b) on the phone: a bull chosen on Fix holes and marked by hand loses the holes GroupLab found on it, takes the ones
    /// added without asking which bull, and leaves every other bull as it was.
    /// </summary>
    [AvaloniaFact]
    public void OneBullIsMarkedByHandOnFixHoles()
    {
        var window = Started();
        var view = new ResultView(Analyzed(Turned(0)), new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        Press(view, "Fix holes");
        var page = view.GetVisualDescendants().OfType<FixHolesPage>().Single();
        var viewer = page.Picture;
        viewer.ZoomBy(3);
        var aim = page.State.Bulls.First(b => b.Scoring && page.State.Shots.Any(s => s.IsShot && s.Bull == b.Index));
        var others = page.State.Shots.Where(s => s.Bull != aim.Index).Select(s => (s.Id, s.Bull)).ToList();
        viewer.CentreOn(aim.Image);
        page.Tap(viewer.OnScreen(aim.Image));
        Assert.Equal(aim.Index, page.Picking);

        page.ByHand();
        Assert.DoesNotContain(page.State.Shots, s => s.Bull == aim.Index);
        page.Press();
        Dispatcher.UIThread.RunJobs();
        Assert.NotEmpty(view.GetVisualDescendants().OfType<FixHolesPage>());
        Assert.Equal(aim.Index, Assert.Single(page.State.Shots, s => s.Provenance == ShotProvenance.Manual).Bull);
        Assert.Equal(others, page.State.Shots.Where(s => s.Bull != aim.Index).Select(s => (s.Id, s.Bull)));
        window.Close();
    }

    /// <summary>
    /// Issues 95 and 96: "More than one load on this sheet?" on the result opens the same page with Loads on this sheet on the screen, and a
    /// load added there is kept, refused where its name is taken, and offered at once, on a phone with no load in its records.
    /// </summary>
    [AvaloniaFact]
    public void MoreThanOneLoadOpensTheLoadsAndALoadIsAddedThere()
    {
        var window = Started();
        var store = PhoneAnalysis.Store();
        var before = store.LoadBook();
        try
        {
            store.SaveBook(RecordBook.Empty);
            var result = Analyzed(Turned(0));
            var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
            window.Content = view;
            Dispatcher.UIThread.RunJobs();
            Button Named(string id) => view.GetVisualDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == id);
            void Tap(string id)
            {
                Named(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
            }

            Tap("result-loads");
            var page = view.GetVisualDescendants().OfType<BullsPage>().Single();
            var heading = page.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Loads on this sheet");
            double top = Avalonia.VisualExtensions.TranslatePoint(heading, default, window)!.Value.Y;
            Assert.True(top >= -1 && top < window.Bounds.Height * 0.6, $"Loads on this sheet is at {top:0} on a screen {window.Bounds.Height:0} high");

            void Add(string name)
            {
                Tap("bulls-add-load");
                page.GetVisualDescendants().OfType<TextBox>().Single(t => Avalonia.Automation.AutomationProperties.GetAutomationId(t) == "bulls-new-load").Text = name;
                Tap("bulls-add-load-keep");
            }

            Add(" Load 1 ");
            Add("Load 2");
            Assert.Equal(["Load 1", "Load 2"], store.LoadBook().Loads.Select(l => l.Name).Order());

            // The same name again is refused on the sheet, which stays until it is cancelled.
            Add("load 1");
            Assert.Contains(page.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.StartsWith("There is already a load", StringComparison.Ordinal) == true);
            Tap("bulls-add-load-cancel");
            Assert.Equal(2, store.LoadBook().Loads.Count);

            page.Lay(LoadLayout.OneARow);
            Dispatcher.UIThread.RunJobs();
            var list = page.GetVisualDescendants().OfType<ComboBox>().First();
            list.SelectedItem = "Load 2";
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("row 1 as Load 2", page.ReadBackText, StringComparison.Ordinal);

            Tap("bulls-done");
            Assert.Empty(view.GetVisualDescendants().OfType<BullsPage>());
        }
        finally
        {
            store.SaveBook(before);
            window.Close();
        }
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 3 on the phone: Shots is short rows, a tap opens one as a card under it, and "Delete, not a
    /// hole" there keeps the mark on the list, at the end, to be put back.
    /// </summary>
    [AvaloniaFact]
    public void ShotsOpensARowAsACardAndDeleteKeepsTheMark()
    {
        var window = Started();
        var result = Analyzed(Turned(0));
        var view = new ResultView(result, new ShotSetup(Calibre.Of(0.308), 3600), UnitSettings.Imperial, () => { });
        window.Content = view;
        Dispatcher.UIThread.RunJobs();
        var row = view.GetVisualDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "result-shots");
        row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        var page = view.GetVisualDescendants().OfType<ShotsPage>().Single();
        var shot = result.State.Shots.First(s => s.IsShot);
        page.Open = shot.Id;
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(page.GetVisualDescendants().OfType<CheckBox>(), c => c.Content as string == "Counted");
        Press(page, "Delete, not a hole");
        Dispatcher.UIThread.RunJobs();
        var session = PhoneAnalysis.Store().Get(SessionId(view))!;
        Assert.Equal(24, session.ShotCount);
        window.Close();
    }

    private static void Press(Control within, string words)
    {
        var button = within.GetVisualDescendants().OfType<Button>().First(b => Words(b) == words);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static string Words(Button button) =>
        string.Join(" ", button.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrWhiteSpace(t)));
}
