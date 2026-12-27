using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using Button = Avalonia.Controls.Button;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 219 item A4: what a photograph came to, on the phone. The group's figures in the person's own units, the
/// desktop's composite plot filled the same way from the same marking, and the photograph with every hole GroupLab found. Entry 291
/// section 2: the photograph is shown upright as the sheet is and is for looking only; the holes are corrected on a page of their own, Fix
/// holes, where nothing moves by accident. Every change is saved at once. Where the sheet could not be read, the reason and what to do
/// next, never a blank screen.
/// </summary>
public sealed class ResultView : UserControl, IOpenTarget
{
    /// <summary>Whether the sheet could not be read, so the result is the reason and the choices, not figures.</summary>
    private readonly bool failed;

    /// <summary>The place this target was opened in and is shown in again when switched to (several targets open at once).</summary>
    internal Shell.Place Home { get; set; } = Shell.Place.Capture;

    /// <summary>The result made inside this one where it was marked by hand from here, which is now what this target shows.</summary>
    private ResultView Innermost => Content is ResultView inner ? inner.Innermost : this;

    /// <summary>The page this target shows now, through any result made inside it.</summary>
    private object? Page => Content is ResultView inner ? inner.Page : Content;

    /// <summary>The target's name at the top of its screen: the sheet, with its label where it has one, or how it is being marked.</summary>
    internal string TargetName
    {
        get
        {
            var shown = Innermost;
            return shown.definition is null && shown.failed && Page is not MarkingAPage ? "Picture not read" : shown.Title();
        }
    }

    /// <summary>Whether a marking is open on it that is kept only when finished: marking by hand, or holes being fixed and not yet kept.</summary>
    internal bool Marking => Page is MarkingAPage or FixHolesPage { Changed: true };

    /// <summary>Whether that marking holds marks that closing the target would lose.</summary>
    internal bool UnsavedMarks => Page switch
    {
        MarkingAPage marking => marking.Unsaved,
        FixHolesPage holes => holes.Changed,
        _ => false,
    };

    /// <summary>The shots it has now, on the marking where one is open.</summary>
    internal int Shots => (Page switch
    {
        MarkingAPage marking => marking.State,
        FixHolesPage holes => holes.State,
        _ => Innermost.session.State,
    }).Shots.Count(s => s.IsShot);

    /// <summary>The session it is saved as.</summary>
    internal long? SessionId => Innermost.sessionId ?? sessionId;

    /// <summary>The quarter turns its picture is shown at.</summary>
    internal int PictureTurns => Page is MarkingAPage ? 0 : Innermost.picturePane?.Turns ?? Innermost.session.State.ViewQuarterTurns;

    private (string Path, Avalonia.Media.Imaging.Bitmap? Bitmap)? thumbnail;

    /// <summary>The target's picture, small, for the list of open targets; decoded once.</summary>
    internal Avalonia.Media.Imaging.Bitmap? Thumbnail()
    {
        string? path = Page is MarkingAPage marking ? marking.ImagePath : Innermost.session.State.ImagePath;
        if (path is null)
        {
            return null;
        }

        if (thumbnail is not { } kept || kept.Path != path)
        {
            thumbnail = (path, OpenTargetsSheet.Decode(path));
        }

        return thumbnail.Value.Bitmap;
    }

    string IOpenTarget.TargetName => TargetName;

    bool IOpenTarget.Marking => Marking;

    bool IOpenTarget.UnsavedMarks => UnsavedMarks;

    int IOpenTarget.Shots => Shots;

    long? IOpenTarget.SessionId => SessionId;

    private readonly MarkingSession session;
    private readonly TargetDefinition? definition;
    private UnitSettings units;
    private readonly CompositePlot plot = new CompositePlot { PlotHeight = 360, HorizontalAlignment = HorizontalAlignment.Stretch }.Id("result-plot");

    /// <summary>The plot, for the headless tests (entry 420: a pooled set's sheets in their shades).</summary>
    internal CompositePlot Plot => plot;

    /// <summary>The saved line, for the headless tests.</summary>
    internal string SavedText => saved.Text ?? "";

    /// <summary>A change made to the result as its pages make one, for the headless tests.</summary>
    internal void Change(Action<MarkingSession> edit)
    {
        edit(session);
        Changed();
    }

    /// <summary>Entry 259 screen 1: the tiles, the plot with its chips, and the sections that open, from the shared figures.</summary>
    private readonly FiguresView full;
    private readonly TextBlock saved = Screens.Line("");
    private SheetPicture? picturePane;

    /// <summary>Entry 422: the page's scroller, and the landing that brings the picture into view when a bull is chosen in Bull by bull.</summary>
    private readonly ScrollViewer pageScroll = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

    private Landing? pageLanding;

    /// <summary>For the headless tests: the page's scroller and what its last landing did.</summary>
    internal ScrollViewer PageScroll => pageScroll;

    internal Landing? PageLanding => pageLanding;

    /// <summary>Entry 318 section 1: the marks to check, a card that follows every change.</summary>
    private readonly StackPanel checks = new() { Spacing = 8 };
    private long? sessionId;

    /// <summary>Error report 46: a set's pooled group, read afresh from its sheets each time and never saved as a session of its own.</summary>
    private readonly bool pooled;

    /// <summary>Entry 495: the saved sheets a pooled group pools, how, and the pool record it is saved as; empty for one sheet's result.</summary>
    private readonly IReadOnlyList<long> poolSheets = [];

    private readonly string poolChoices = GroupLab.Core.Records.SessionPools.Choices(pictures: false);

    private long? poolId;

    private int poolSaved;

    /// <summary>The pool record this pooled group is saved as, for the headless tests.</summary>
    internal long? PoolId => poolId;

    /// <summary>
    /// Entry 495 section 3: a pooled group is saved as a pool record as soon as it shows, as the phone saves a sheet by itself (entry 281, A),
    /// and never as a session.
    /// </summary>
    private void SavePool()
    {
        if (!pooled || PhonePools.Save(poolSheets, poolChoices, poolId) is not { } pool)
        {
            return;
        }

        poolId = pool.Id;
        poolSaved = pool.Sheets.Count;
    }

    private string PoolSavedWords => poolId is null ? GroupLab.Core.Records.SessionPools.NothingToSaveWords : GroupLab.Core.Records.SessionPools.SavedWords(poolSaved);

    /// <summary>The session saved over itself, or for a pooled group nothing saved and the session it has (none).</summary>
    private long? SaveHere() => pooled || deleted ? sessionId : PhoneAnalysis.Save(session.State, definition, units, sessionId) ?? sessionId;

    /// <summary>Set once this result's session is deleted, so a change made afterwards does not save it again as a new one.</summary>
    private bool deleted;

    /// <summary>Said once a saved session is deleted from its result.</summary>
    internal const string SessionDeletedWords = "Deleted this session. It is no longer in Sessions; a pooled set that used it keeps its other sheets.";
    private readonly Action again;

    /// <summary>
    /// Entry 356 section 5: "Which target is this?", a sheet over the choices behind it, each with the line that says what it needs. Marking
    /// it by hand opens Marking A; a store-bought target opens Add a store-bought target; a GroupLab sheet leaves the list of sheets behind it.
    /// </summary>
    /// <param name="noScaleYet">Entry 518: come back to from a choice, where the picture still has no scale, so the question says so first.</param>
    private Control WhichTargetIsThis(Control behind, WorkingImage working, ShotSetup setup, UnitSettings units, Action again, bool noScaleYet = false)
    {
        void Dismissed()
        {
            // The choices behind the sheet come back as the screen, out of the layer they sat in.
            ProblemSheet.PutBack(this, behind);
        }

        // Entry 517 section 2: Back from marking by hand or from adding a store-bought target comes back to this same question, at the size it
        // first opened. It came back as the list behind it, larger, which a person took for the question opening too small the first time.
        void Back()
        {
            Content = null;
            (behind.Parent as Panel)?.Children.Remove(behind);
            Content = WhichTargetIsThis(behind, working, setup, units, again, noScaleYet: true);
        }

        var byHand = Screens.Row(GroupLab.Core.Registration.OpeningWords.ByHand.Label, GroupLab.Core.Registration.OpeningWords.ByHand.Says, async () =>
            Content = await MarkingAPage.ByHand(working.Path, working.Metadata.Orientation, setup, units, marked => Content = new ResultView(marked, setup, units, again), Back), explain: false)
            .Id("which-target-by-hand");
        var store = Screens.Row(GroupLab.Core.Registration.OpeningWords.StoreBought.Label, GroupLab.Core.Registration.OpeningWords.StoreBought.Says,
            () => Content = new FingerprintPage(Back), explain: false).Id("which-target-store");
        var sheet = Screens.Row(GroupLab.Core.Registration.OpeningWords.GroupLabSheet.Label, GroupLab.Core.Registration.OpeningWords.GroupLabSheet.Says, Dismissed, explain: false)
            .Id("which-target-grouplab");
        byHand.Classes.Add(PhoneStyles.Primary);
        var body = new StackPanel { Spacing = 10 };
        if (noScaleYet)
        {
            body.Children.Add(Screens.Line(GroupLab.Core.Registration.OpeningWords.StillNoScale).Id("which-target-still-no-scale"));
        }

        body.Children.Add(Screens.Dim(GroupLab.Core.Registration.OpeningWords.WhichSays));
        body.Children.Add(byHand);
        body.Children.Add(store);
        body.Children.Add(sheet);
        body.Children.Add(Screens.Quiet(GroupLab.Core.Registration.OpeningWords.WhichFooter));
        return ProblemSheet.Over(behind, GroupLab.Core.Registration.OpeningWords.WhichTitle, body, [byHand, store, sheet], Dismissed, fill: true);
    }

    /// <summary>
    /// Entry 356 section 7, board "B, final candidate, on a phone", stacked: the stages with "Looks like a GroupLab sheet" ticked, the sheet it
    /// looks like where the markers and the drawing say, Choose the sheet in amber, Take it again, then "Not a GroupLab sheet?" with
    /// Store-bought or hand-drawn, and More choices, which is everything behind the sheet.
    /// </summary>
    private Control SheetProblem(Control behind, PhoneResult result, WorkingImage working, ShotSetup setup, UnitSettings units, Action again)
    {
        void Back()
        {
            ProblemSheet.PutBack(this, behind);
        }

        int of = Math.Max(GroupLab.Core.Registration.OpeningWords.CornerCodes, result.Look?.Codes.Count ?? 0);
        var stages = new StackPanel { Spacing = 6 };
        foreach (var (mark, words, dim) in new[]
        {
            ("✓", GroupLab.Core.Registration.OpeningWords.LooksLikeGroupLab, false),
            ("✕", GroupLab.Core.Registration.OpeningWords.CornerCodesStage(0, of), false),
            ("○", GroupLab.Core.Registration.OpeningWords.WhichSheetThenHoles, true),
        })
        {
            stages.Children.Add(dim ? Screens.Quiet($"{mark}  {words}") : Screens.Line($"{mark}  {words}"));
        }

        var body = new StackPanel { Spacing = 11 };
        body.Children.Add(Screens.Card(stages));
        if (harderSaid is { } said)
        {
            body.Children.Add(Screens.Line(said));
        }

        if (result.LooksLike is { } likely)
        {
            body.Children.Add(Screens.Line(GroupLab.Core.Registration.OpeningWords.LooksLikeName(likely.Name)));
        }

        var choose = ProblemSheet.Choice(GroupLab.Core.Registration.OpeningWords.ChooseSheet, Back, primary: true).Id("problem-choose-sheet");
        var take = ProblemSheet.Choice(GroupLab.Core.Registration.OpeningWords.TakeAgain, () =>
        {
            PhoneAnalysis.Discard(result.Image);
            again();
        }).Id("problem-take-again");
        var notOurs = ProblemSheet.Choice(GroupLab.Core.Registration.OpeningWords.StoreOrDrawnShort, () =>
        {
            // Remembered for this picture and counted; no picture is sent.
            if (result.PictureHash is { } hash)
            {
                Phone.Settings.SaveNotGroupLab(hash);
            }

            GroupLab.App.Diagnostics.DiagnosticLog.Info("phone.not-grouplab", ("count", Phone.Settings.LoadNotGroupLabCount()));
            Back();
            var choicesPage = (Control)Content!;
            Content = null;
            Content = WhichTargetIsThis(choicesPage, working, setup, units, again);
        }).Id("problem-not-grouplab");
        var more = ProblemSheet.Choice(GroupLab.Core.Registration.OpeningWords.MoreChoices, Back).Id("problem-more-choices");
        body.Children.Add(choose);
        body.Children.Add(take);
        var choices = new List<Button> { choose, take };
        if (!readHarderRan)
        {
            var harder = ProblemSheet.Choice(GroupLab.Core.Registration.OpeningWords.ReadHarder, () => _ = ReadHarder(behind, result, working, setup, units, again))
                .Id("problem-read-harder");
            body.Children.Add(harder);
            choices.Add(harder);
        }

        body.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(90, 128, 128, 128)) });
        body.Children.Add(Screens.Quiet(GroupLab.Core.Registration.OpeningWords.NotGroupLab));
        body.Children.Add(notOurs);
        body.Children.Add(more);
        choices.Add(notOurs);
        choices.Add(more);
        return ProblemSheet.Over(behind, GroupLab.Core.Registration.OpeningWords.CodesTitle, body, choices, Back);
    }

    /// <summary>Whether reading harder has run on this result's picture, so it is offered once.</summary>
    private bool readHarderRan;

    /// <summary>What reading harder found when it named no sheet GroupLab has, said plainly on the sheet that comes back.</summary>
    private string? harderSaid;

    /// <summary>
    /// Entry 356 section 6 on the phone: the harder reading of the working picture, each step named, with Cancel and the time limit every
    /// reading has. A sheet it names is read as that sheet; nothing named brings the sheet back without the button.
    /// </summary>
    private async Task ReadHarder(Control behind, PhoneResult result, WorkingImage working, ShotSetup setup, UnitSettings units, Action again)
    {
        readHarderRan = true;
        var reading = new Reading("phone.harder");
        var (page, line, stop) = Screens.Progress(GroupLab.Core.Registration.OpeningWords.ReadHarder);
        stop.Click += (_, _) =>
        {
            reading.Stop();
            line.Text = "Canceling…";
        };
        (behind.Parent as Panel)?.Children.Remove(behind);
        Content = page;
        ReadOutcome<GroupLab.Core.Registration.SheetIdentity> outcome;
        using (Phone.Platform.KeepRunning("Reading harder"))
        {
            outcome = await reading.Run(token =>
            {
                var (grey, _) = GroupLab.Cli.Imaging.ImageLoader.Load(working.Path);
                return GroupLab.Core.Registration.SheetIdentification.IdentifyHarder(grey, PhoneAnalysis.Library(), new GroupLab.Cli.Imaging.OpenCvSharpBackend(), new GroupLab.Core.Trace.TraceRecorder(),
                    step => Dispatcher.UIThread.Post(() =>
                    {
                        if (!reading.Stopping)
                        {
                            line.Text = GroupLab.Core.Registration.SheetIdentification.HarderSteps[step] + "…";
                        }
                    }), token);
            }, Reading.Limit, _ => { });
        }

        GroupLab.App.Diagnostics.DiagnosticLog.Info("phone.harder", ("named", outcome.Value?.Definition is not null), ("stopped", outcome.Value is null));
        if (outcome.Value?.Definition is { } named)
        {
            await AsSheet(working, named, setup, again);
            return;
        }

        harderSaid = outcome.Value is null ? null
            : outcome.Value.DefinitionId is { } id ? GroupLab.Core.Registration.OpeningWords.UnknownReason(id)
            : "Reading harder did not read the codes either.";
        Content = SheetProblem(behind, result, working, setup, units, again);
    }

    internal ResultView(PhoneResult result, ShotSetup setup, UnitSettings units, Action again)
    {
        // Entry 273: a tap on any number switches units everywhere; this result shows them again.
        void Follow() => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            this.units = Phone.Settings.LoadUnits();
            Refresh();
        });
        AttachedToVisualTree += (_, _) => Shell.UnitsChanged += Follow;
        DetachedFromVisualTree += (_, _) => Shell.UnitsChanged -= Follow;

        this.units = units;
        this.again = again;
        definition = result.Definition;
        sessionId = result.SessionId;
        pooled = result.Pooled;
        poolSheets = result.PoolSheets ?? [];
        poolChoices = result.PoolChoices ?? poolChoices;
        poolId = result.PoolId;
        SavePool();
        session = new MarkingSession(result.State);
        // Entry 323 section 3: the plot's chips as they were left, the velocity band's among them.
        plot.Shown = Phone.Settings.LoadPlotMarks();
        full = new FiguresView(result.State, units, plot, ShowShotsToZero) { Definition = result.Definition, SessionId = result.SessionId, VelocityAction = VelocityAction, ConditionsChanged = ConditionsChanged };
        failed = result.Failure is not null;
        var column = new StackPanel { Spacing = 12 };
        // Several targets open at once (Alan, 2026-10-07): the target's name is the way to the others open, and to close one.
        column.Children.Add(OpenTargetsSheet.Switcher(big: true).Id("result-open-targets"));

        // Entry 363 section 3.5: a target read and shown goes, or is asked about, as the person chose; off until the stores' answers allow it.
        if (result.Failure is null && PhoneSending.After(result.State, session.State) is { } sending)
        {
            column.Children.Add(sending);
        }
        if (result.Failure is { } failure)
        {
            column.Children.Add(Screens.Line(failure));
            // Error report 64: the choices are one scroller, shown now and again on Back from marking by hand. A second scroller made for Back
            // round the same list threw "already has a visual parent" when it was shown, because the first still held the list.
            var choicesPage = Screens.Page(column);
            if (result.AskWhichSheet && result.Image is { } working)
            {
                if (result.LooksLike is { } likely)
                {
                    // Entry 281: the sheet the picture looks most like, by its markers and its drawing, to confirm with one press.
                    column.Children.Add(Screens.Line($"It looks like {likely.Name}."));
                    column.Children.Add(Screens.Primary("Yes, measure it as that sheet", () => _ = AsSheet(working, likely, setup, again)).Id("result-as-likely-sheet"));
                }

                // Entry 279 section 2: a target GroupLab did not print is marked by hand, Marking A.
                column.Children.Add(Screens.Choice("Not a GroupLab sheet: mark it by hand", async () => Content = await MarkingAPage.ByHand(working.Path, working.Metadata.Orientation, setup, units,
                    marked => Content = new ResultView(marked, setup, units, again), () => Content = choicesPage)).Id("result-mark-by-hand"));
                column.Children.Add(Screens.Line(result.LooksLike is null ? "Which sheet is it?" : "Or another sheet:"));
                foreach (var sheet in PhoneAnalysis.Library().OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase))
                {
                    column.Children.Add(Screens.Choice(sheet.Name, () => _ = AsSheet(working, sheet, setup, again)));
                }
            }

            column.Children.Add(Screens.Choice("Try another picture", () =>
            {
                PhoneAnalysis.Discard(result.Image);
                again();
            }));
            Content = choicesPage;

            // Entry 356 section 5, board "Not an error": a target GroupLab has not been told about asks which it is, calmly, over the choices,
            // marking it by hand first.
            if (result.Opening == GroupLab.Core.Registration.OpeningOutcome.NotGroupLab && result.Image is { } unknown)
            {
                Content = null;
                Content = WhichTargetIsThis(choicesPage, unknown, setup, units, again);
            }
            else if (result.Opening == GroupLab.Core.Registration.OpeningOutcome.LooksLikeGroupLab && result.Image is { } sheetLike)
            {
                // Entry 356 section 7, board "B, final candidate, on a phone": it looks like a GroupLab sheet and its codes would not read.
                Content = null;
                Content = SheetProblem(choicesPage, result, sheetLike, setup, units, again);
            }

            // Entry 340 section 1: a store-bought target GroupLab knows goes straight to marking it, its bulls placed and its printed size as
            // the scale, after "Which target is this?" where the picture cannot tell its sizes apart. Cancel comes back to the choices above.
            if (result.Recognized is { } seen && result.Image is { } image)
            {
                var choices = Content;
                if (seen.Recognition.AsksWhichSize)
                {
                    Content = new WhichTargetPage(seen, image.Path, image.Metadata.Orientation, match => MarkStoreTarget(result, seen, match, image, setup, units, again, choices));
                }
                else
                {
                    MarkStoreTarget(result, seen, seen.Recognition.Named, image, setup, units, again, choices);
                }
            }

            return;
        }

        // Entry 243 section 3.3: three parts, the numbers, the sheet and what to do next, which a phone shows one under the other in the
        // order it always had, and a big screen in landscape, at least ExpandedWidth wide, side by side: the sheet on the left, the numbers
        // and what to do next beside it. Entry 246 found the tablet in portrait, 924 wide, going side by side too, which the entry did not
        // ask for, and the phone's order changed; both are as they were now. Suggestion 69 (Alan's yes, 2026-12-05): on a phone the sheet
        // with its holes and Fix holes comes first, so what was found is checked before the figures are read; the figures come under it.
        var numbers = new StackPanel { Spacing = 12 };
        var picture = new StackPanel { Spacing = 12 };
        var actions = new StackPanel { Spacing = 12 };
        // Entry 511 section 1 (suggestion 56): the session's own name, as the computer's "Name this session"; saved with the session.
        if (!pooled)
        {
            numbers.Children.Add(SessionNameCard.Card(session.State.SheetLabel, definition?.Name ?? "Marked by hand", name =>
            {
                session.SetSheetLabel(name);
                Changed();
            }, "result-session-name", out var box).Id("result-session-name-card"));
            nameBox = box;
        }
        else if (result.PoolDrawnAs is { } drawnAs)
        {
            // Suggestion 68: sheets whose bulls are in the same places but have another shape are drawn as the first sheet, and say so.
            numbers.Children.Add(Screens.Line(drawnAs).Id("result-pool-drawn-as"));
        }

        numbers.Children.Add(full);
        // Entry 280 section 2, board MultiAim: on a target GroupLab did not print, a chip per aim point in its own color, its own figures,
        // and "+ Aim point"; the figures above stay the pooled ones.
        if (AimPoints(result, setup, again) is { } aims)
        {
            numbers.Children.Add(aims);
        }

        // Entry 273: the one-time hint card, until a number has been tapped once.
        if (!Phone.Settings.LoadUnitTapped())
        {
            numbers.Children.Add(Screens.Card(Screens.Line(GroupLab.Core.Marking.UnitSwitch.Hint + "."), Screens.Dim(GroupLab.Core.Marking.UnitSwitch.HintMore)));
        }
        // Alan, 2026-12-23: a long chain of shots each moved to the next bull was refused; which two bulls to look at in Fix holes is said.
        if (GroupLab.Core.Marking.AssignmentReview.RefusedWords(result.State) is { } refused)
        {
            numbers.Children.Add(Screens.Card(Screens.Line(refused)).Id("result-refused-chain"));
        }
        // Entry 341 section 2: a store-bought target's printed size is the scale, so the figures carry the warning and the way to check it.
        if (GroupLab.Core.StoreTargets.StoreTargetMatch.InPlay(result.State) && result.State.ImagePath is { } marked && File.Exists(marked))
        {
            numbers.Children.Add(Screens.Card(Screens.Line(GroupLab.Core.StoreTargets.StoreTargetMatch.Warning),
                Screens.Choice(GroupLab.Core.StoreTargets.StoreTargetMatch.CheckScale, () =>
                {
                    var here = Content;
                    Content = new MarkingAPage(marked, session.State.ExifOrientation, setup, units,
                        done => Content = new ResultView(done, setup, units, again), () => Content = here, session.State, sessionId, checkTheScale: true);
                }).Id("result-check-scale")));
        }

        // Entry 271: what the figures are measured in, and on a photograph the ruler that makes them real inches.
        if (PrinterCard.For(result, session, Changed) is { } printer)
        {
            numbers.Children.Add(printer);
        }

        if (result.State.ImagePath is { } path && File.Exists(path))
        {
            var bitmap = new Bitmap(path);
            int turns = ViewRotation.Upright(result.State.Scale, bitmap.PixelSize.Width, bitmap.PixelSize.Height, result.State.ViewQuarterTurns);
            picturePane = new SheetPicture(bitmap, turns, () => session.State.Shots.Where(s => s.IsShot).ToList(),
                definition is null && AimedByHand(result.State) ? shot => AimColour(session.State, shot.Bull) : null,
                () => ReviewQueue.MarksToCheck(session.State).Select(f => f.ShotId).ToHashSet(), () => session.State.Bulls);
            // Entry 376 section A4: a bull lit on the picture, or from Bull by bull, is said under it with where its shots landed.
            var litSays = Screens.Dim("");
            litSays.IsVisible = false;
            void SayLit(int? bull)
            {
                var state = session.State;
                litSays.IsVisible = bull is not null;
                if (bull is { } b && state.Bulls.FirstOrDefault(x => x.Index == b) is { } aim)
                {
                    var on = state.Shots.Where(s => s.IsShot && s.Bull == b).ToList();
                    string shotsWords = on.Count == 1 ? "1 shot" : on.Count + " shots";
                    litSays.Text = $"Bull {aim.Label}: {shotsWords}" + (ResultFigures.BullOffset(state, on, units, SizeAt(state)) is { } landed ? ", " + landed + " of its center." : ".");
                }
            }

            picturePane.Marking = () => session.State;
            picturePane.Print = BullPrint.Of(definition);
            picturePane.LinesToBulls = Phone.Settings.LoadLinesToBulls();
            picturePane.LitChanged += SayLit;
            full.BullChosen = bull =>
            {
                picturePane.Lit = bull;
                SayLit(bull);
                // Entry 422: the picture lands whole in view once the page has laid out, and flashes so the eye follows it.
                if (pageLanding is not null)
                {
                    pageLanding.On(picture, litSays.IsVisible ? litSays : picturePane, picturePane, picturePane);
                }
                else
                {
                    picturePane.BringIntoView();
                }
            };
            picture.Children.Add(checks);

            // Entry 291 section 2.2: the holes are fixed on their own page, and the result measures again when it comes back.
            picture.Children.Add(Screens.Primary("Fix holes", () =>
            {
                var here = Content;
                Content = new FixHolesPage(session.State, turns, fixedState =>
                {
                    Content = here;
                    if (fixedState is not null)
                    {
                        session.Load(fixedState);
                        Changed();
                    }
                }, units, BullPrint.Of(definition));
            }).Id("result-fix-holes"));
            picture.Children.Add(Screens.Dim("Move, add or remove a hole under a crosshair, with zoom and undo."));

            // Request 133 (issue 101): the question also stands here, because fixing holes comes first and the row further down was met only after
            // it. Entry 535 section 1, Alan's pick Row A: a card with the answer as it is and a Change button.
            if (session.State.Bulls.Count(b => b.Scoring) > 1)
            {
                var change = Screens.Choice("Change", () => ShowBulls()).Id("result-how-shot-first");
                Avalonia.Automation.AutomationProperties.SetName(change, "Change how you shot this sheet");
                change.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
                change.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
                var answer = new StackPanel
                {
                    Spacing = 2,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    Children = { Screens.Quiet("How you shot this sheet"), Screens.Line(SheetReading.Answer(session.State)).Id("result-how-shot-answer") },
                };
                Grid.SetColumn(change, 1);
                picture.Children.Add(Screens.Card(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, Children = { answer, change } }));
                picture.Children.Add(Screens.Quiet("Answer this before fixing holes if a bull took more than one shot."));
            }

            picture.Children.Add(picturePane);
            picture.Children.Add(litSays);
            picture.Children.Add(LinesSwitch(on => picturePane.LinesToBulls = on));
            if (BullLooks.Key(session.State) is { Length: > 0 } looks)
            {
                picture.Children.Add(Screens.Dim(looks).Id("result-looks"));
            }

            int unsure = BullLines.Unsure(session.State).Count;
            if (unsure > 0)
            {
                picture.Children.Add(Screens.Dim(BullChoosing.UnsureCount(unsure) + ", dashed in orange with a question mark: Fix holes steps through them."));
            }
        }

        // Entry 259 screen 6: a sheet of a set from Made for your optic leads to the set, pooled so far, and the sheets still to read.
        if (session.State.SetSheet is not null && definition?.Tiling is { } set && set.Cols * set.Rows > 1)
        {
            actions.Children.Insert(0, Screens.Row("Your set", "The sheets read so far pooled into one group, and those still to read", ShowSet));
        }

        // Entry 259 screen 5: the hit chance with this group carried in.
        actions.Children.Add(Screens.Row("Ballistics", "The dope, and the chance of a hit with this group", () => Shell.Current?.ShowBallistics(session.State)).Id("result-ballistics"));

        // Entry 259 screen 2: which bulls were fired at, so each shot is measured from its own. Entry 407 section 2: how the sheet was shot and
        // the loads on it, with what GroupLab will make of it read back.
        if (session.State.Bulls.Count(b => b.Scoring) > 1)
        {
            actions.Children.Add(Screens.Row("How you shot this sheet", SheetReading.ReadBack(session.State), () => ShowBulls()).Id("result-how-shot"));

            // Issues 95 and 96 (Alan's yes, 2026-12-24): a sheet split between loads was already possible there, and somebody never found it.
            actions.Children.Add(Screens.Row("More than one load on this sheet?", "Say which load each row, column or bull had", () => ShowBulls(atLoads: true)).Id("result-loads"));
        }

        // Entry 280 section 2, Shots A: every shot's offset and clicks, and which count.
        actions.Children.Add(Screens.Row("Shots", "Each shot's offset and clicks, and which count", () =>
        {
            var result = Content;
            Content = new ShotsPage(session, definition, units, Changed, () =>
            {
                Content = result;
                Refresh();
            });
        }).Id("result-shots"));

        // Entry 280 section 2, board ZeroFrom: the zero from this group, and on to Shots Needed to Zero.
        actions.Children.Add(Screens.Row("Zero from this group", "Where the group sits, the clicks, and how sure", () =>
        {
            var result = Content;
            Content = new ZeroFromPage(session.State, units, ShowShotsToZero, () => Content = result);
        }).Id("result-zero"));

        // Entry 280 section 2, board ShareA: the picture with a results box on it, saved to the gallery or shared.
        if (result.State.ImagePath is { } shared && File.Exists(shared))
        {
            actions.Children.Add(Screens.Row("Share a picture", "The target with its results box and the mean radius circle", () =>
            {
                var result = Content;
                Content = new SharePage(session.State, Title(), Date(), units, () => Content = result, BullPrint.Of(definition));
            }).Id("result-share-picture"));
        }

        // Entry 280 section 2, board Report: one dated page, shared or printed.
        actions.Children.Add(Screens.Row("Report", "One dated page: the picture, the plot, the figures and how sure", () =>
        {
            var result = Content;
            Content = new OnePageReportPage(session.State, Title(), Date(), units, () => Content = result, BullPrint.Of(definition));
        }).Id("result-report"));

        // Entry 279 section 3 and entry 281 section 2: Unholy's "Fudd buster mode", from twenty shots.
        if (FuddBusterPage.Shots(session.State).Count >= GroupLab.Core.Statistics.FuddBuster.LeastShots)
        {
            actions.Children.Add(Screens.Row(GroupLab.Core.Statistics.FuddBusterWords.Title, "Why a few shots mislead, shown with your own", () =>
            {
                var result = Content;
                Content = new FuddBusterPage(session.State, units, () => Content = result);
            }));
        }

        // Entry 281 section 2: the phone follows A, saved by itself, and says so from the start, not only after a change.
        saved.Text = pooled ? PoolSavedWords : SavedWords(sessionId);
        actions.Children.Add(saved);
        var shareSaid = Screens.Line("");
        // Entry 495 section 4: a pooled group is shared as one file with its sheets, so it opens whole on another GroupLab.
        actions.Children.Add(Screens.Choice(pooled ? "Share this pooled set" : "Share this session",
            () => shareSaid.Text = pooled ? PhonePools.Share(poolSheets, poolChoices, units) : SessionFiles.Share(session.State, definition, units) ?? "").Id("result-share-session"));
        actions.Children.Add(Screens.Choice("Share the shots as CSV", () => shareSaid.Text = SessionFiles.ShareCsv(session.State, definition) ?? "").Id("result-share-csv"));
        actions.Children.Add(shareSaid);
        // Entry 495 section 2: deleting a pool deletes only the pool, never its sheets, and says so.
        if (pooled && poolId is not null)
        {
            var deleting = new StackPanel { Spacing = 8 };
            deleting.Children.Add(Screens.Choice("Delete this pooled set", () =>
            {
                deleting.Children.Clear();
                deleting.Children.Add(Screens.Line(GroupLab.Core.Records.SessionPools.DeletePoolQuestion));
                deleting.Children.Add(Screens.Choice("Delete", () =>
                {
                    if (poolId is { } id)
                    {
                        PhoneAnalysis.Store().DeletePool(id);
                        GroupLab.App.Diagnostics.DiagnosticLog.Info("sessions.pool.delete", ("pool", id));
                    }

                    poolId = null;
                    deleting.Children.Clear();
                    deleting.Children.Add(Screens.Line(GroupLab.Core.Records.SessionPools.DeletedWords(poolSheets.Count)));
                    saved.Text = "";
                }).Id("result-pool-delete-yes"));
                deleting.Children.Add(Screens.Choice("Keep it", () =>
                {
                    deleting.Children.Clear();
                    deleting.Children.Add(Screens.Line(PoolSavedWords));
                }).Id("result-pool-delete-no"));
            }).Id("result-pool-delete"));
            actions.Children.Add(deleting);
        }

        // Entry 495's sheet question on the phone (Alan's queue of 2026-11-24): a saved session is deleted as on the computer, asking first and
        // naming each pooled set that uses it, which keeps its other sheets.
        if (!pooled && sessionId is not null)
        {
            var deleting = new StackPanel { Spacing = 8 };
            void Offer()
            {
                deleting.Children.Clear();
                deleting.Children.Add(Screens.Choice("Delete this session", Ask).Id("result-session-delete"));
            }

            void Ask()
            {
                if (sessionId is not { } asked)
                {
                    return;
                }

                deleting.Children.Clear();
                deleting.Children.Add(Screens.Line(PhoneAnalysis.DeleteSessionQuestion(asked, units)).Id("result-session-delete-question"));
                deleting.Children.Add(Screens.Choice("Delete", () =>
                {
                    if (sessionId is { } id)
                    {
                        PhoneAnalysis.DeleteSession(id);
                    }

                    sessionId = null;
                    deleted = true;
                    deleting.Children.Clear();
                    deleting.Children.Add(Screens.Line(SessionDeletedWords));
                    saved.Text = "";
                }).Id("result-session-delete-yes"));
                // Keep it puts the choice back as it was, so the person can still delete it later.
                deleting.Children.Add(Screens.Choice("Keep it", Offer).Id("result-session-delete-no"));
            }

            Offer();
            actions.Children.Add(deleting);
        }

        // Entry 472 section 1: the result's own way out, to Capture's start or the list of sessions, is what Android's back presses; before,
        // back on a result found no way back and closed GroupLab on Capture, or went to Capture from Sessions.
        actions.Children.Add(Screens.Choice("Another target", again).Id("result-another-target").LeavesPage());
        Refresh();

        var host = new Grid { Margin = new Thickness(16) };
        var left = new StackPanel { Spacing = 12 };
        var right = new StackPanel { Spacing = 12 };
        Grid.SetColumn(right, 2);
        bool? wide = null;
        void Arrange(Size size)
        {
            // Entry 342, the phone sweep: which way up is the screen's, not the page's. On an iPad upright the keyboard took 400 points off
            // the page's height, the page became wider than tall, and the result changed to its side-by-side layout under the person's
            // finger, losing the field being typed in under the keyboard.
            // Entry 480 section 3: the window's ClientSize, which changes before the layout pass, not its Bounds, which a window sets only
            // after laying out what is in it, so a phone turned or a Duo unfolded on its side still read as upright here.
            var screen = TopLevel.GetTopLevel(this)?.ClientSize is { Width: > 0 } whole ? whole : size;
            bool now = Shell.Across(size.Width) >= ExpandedWidth && screen.Width > screen.Height && picture.Children.Count > 0;
            if (wide == now)
            {
                return;
            }

            wide = now;
            host.Children.Clear();
            host.ColumnDefinitions.Clear();
            left.Children.Clear();
            right.Children.Clear();
            foreach (var part in new Control[] { numbers, picture, actions })
            {
                column.Children.Remove(part);
            }

            if (now)
            {
                // Entry 298 section 4: on a big screen in landscape the split between the sheet and the numbers can be dragged, and the
                // share it is left at is remembered; a grip drawn in the middle of a finger-wide strip.
                double share = Math.Clamp(Phone.Settings.LoadPaneShare(ResultSplit) ?? 0.6, 0.3, 0.75);
                host.MaxWidth = double.PositiveInfinity;
                host.ColumnDefinitions = new ColumnDefinitions
                {
                    new ColumnDefinition(share, GridUnitType.Star) { MinWidth = 320 },
                    new ColumnDefinition(24, GridUnitType.Pixel),
                    new ColumnDefinition(1 - share, GridUnitType.Star) { MinWidth = 280 },
                };
                left.Children.Add(column);
                left.Children.Add(picture);
                right.Children.Add(numbers);
                right.Children.Add(actions);
                host.Children.Add(left);
                host.Children.Add(right);
                var line = new Border { Width = 4, Height = 56, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center, Classes = { GroupLab.App.Theme.AppStyles.Divider } };
                var grip = new GridSplitter { Width = 24, Background = Brushes.Transparent, ResizeDirection = GridResizeDirection.Columns };
                grip.DragCompleted += (_, _) =>
                {
                    double a = host.ColumnDefinitions[0].ActualWidth, b = host.ColumnDefinitions[2].ActualWidth;
                    if (a + b > 0)
                    {
                        Phone.Settings.SavePaneShare(ResultSplit, a / (a + b));
                    }
                };
                Grid.SetColumn(line, 1);
                Grid.SetColumn(grip, 1);
                host.Children.Add(line);
                host.Children.Add(grip);
            }
            else
            {
                // Entry 376 item B2: the whole width, as every page now is.
                host.MaxWidth = double.PositiveInfinity;
                column.Children.Add(picture);
                column.Children.Add(numbers);
                column.Children.Add(actions);
                host.Children.Add(column);
            }
        }

        SizeChanged += (_, e) => Arrange(e.NewSize);
        Arrange(Bounds.Size);
        // The explanation sheet lies over the page at its bottom edge, and closes with its own button.
        Content = new Grid
        {
            Children =
            {
                PageWithLanding(host),
                full.Sheet,
            },
        };
        AskWhichBulls();
    }

    /// <summary>The page in its scroller, with the strip that flashes behind it (entry 422).</summary>
    private ScrollViewer PageWithLanding(Control host)
    {
        var palette = GroupLab.App.Theme.Tokens.For(Avalonia.Application.Current?.ActualThemeVariant);
        var strip = Landing.Strip(palette.AmberTint, palette.AmberTintBorder);
        var content = new Grid { Children = { strip, host } };
        pageScroll.Content = content;
        pageLanding = new Landing(pageScroll, content, strip);
        return pageScroll;
    }

    /// <summary>Whether the question below has been put for this result already; dismissing it keeps GroupLab's guess.</summary>
    private bool askedWhichBulls;

    /// <summary>
    /// Entry 376 section A2: where the holes fit more than one set of bulls equally well and nobody has said which were fired at, the
    /// question in the middle of the screen (the 2026-10-02 rule for anything needing a decision), GroupLab's guess first; "Choose the bulls
    /// myself" opens How you shot this sheet. Asked once a result; the × keeps the guess, which is what the figures already show.
    /// </summary>
    private void AskWhichBulls()
    {
        if (askedWhichBulls || session.WhichBulls() is not { } question || Content is not Control behind)
        {
            return;
        }

        askedWhichBulls = true;
        void Back() => ProblemSheet.PutBack(this, behind);

        var choices = question.Choices.Select((c, k) => ProblemSheet.Choice(c.Guess ? c.Words + " (GroupLab's guess)" : c.Words, () =>
        {
            Back();
            session.AnswerWhichBulls(c);
            Changed();
        }, primary: k == 0).Id("which-bulls-" + k.ToString(CultureInfo.InvariantCulture))).ToList();
        choices.Add(ProblemSheet.Choice(BullsQuestion.Other, () =>
        {
            Back();
            ShowBulls();
        }).Id("which-bulls-mine"));
        Content = null;
        Content = ProblemSheet.Over(behind, BullsQuestion.Title, Screens.Line(BullsQuestion.Why), choices, Back);
    }

    /// <summary>What the shared picture and the report are named by: the sheet, and the sheet's own label where it has one.</summary>
    // Entry 511 section 1: the session's own name first, the target's after it.
    private string Title() => (session.State.SheetLabel is { Length: > 0 } label ? label + ", " : "") + (definition?.Name ?? "Marked by hand");

    /// <summary>The result page's name box, entry 511 section 1; null on a pooled set, which has no name of its own.</summary>
    private TextBox? nameBox;

    /// <summary>The name box's text, for the tests.</summary>
    internal string? NameShown => Innermost.nameBox?.Text;

    /// <summary>A name given from Sessions while this result is open: taken here too, so the next save keeps it rather than the old one.</summary>
    internal void TakeName(string? label)
    {
        var shown = Innermost;
        if (shown.session.State.SheetLabel != label)
        {
            shown.session.SetSheetLabel(label);
            if (shown.nameBox is { } box)
            {
                box.Text = label ?? "";
            }

            shown.Refresh();
        }
    }

    /// <summary>The day the target was shot, as the session keeps it, or today.</summary>
    private string Date() =>
        (sessionId is { } id ? PhoneAnalysis.Store().Get(id)?.ShotDate : null) ?? DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Entry 259 screen 6: the set this sheet belongs to, as a checklist; photographing the next sheet goes to the camera.</summary>
    private void ShowSet()
    {
        var result = Content;
        string? date = sessionId is { } id ? PhoneAnalysis.Store().Get(id)?.ShotDate : null;
        Content = new SetPage(definition!, date, units, again, () => Content = result);
    }

    /// <summary>Entry 259 screen 2 and entry 407 section 2: how the sheet was shot and its loads, on the sheet's own layout, and back.</summary>
    /// <param name="atLoads">Open at Loads on this sheet, the page's second part.</param>
    private void ShowBulls(bool atLoads = false)
    {
        var result = Content;
        Content = new BullsPage(session, Changed, () => Content = result, atLoads);
    }

    /// <summary>Entry 259 screen 3: Shots Needed to Zero as its own page, from this result, and back to it.</summary>
    private void ShowShotsToZero()
    {
        var result = Content;
        Content = new ShotsToZeroPage(session.State, units, () => Content = result);
    }

    /// <summary>The width from which the sheet and the numbers sit side by side in landscape, Material's expanded window class, entry 243 section 3.3.</summary>
    internal const double ExpandedWidth = 840;

    /// <summary>Entry 298 section 4: the settings key of the wide result's split between the sheet and the numbers.</summary>
    internal const string ResultSplit = "phone.result";

    /// <summary>Whether the aim points were placed by hand on a target GroupLab did not print, where each has a color.</summary>
    internal static bool AimedByHand(MarkingState state) => ResultWords.AimedByHand(state);

    /// <summary>An aim point's color, the desktop's own (Tokens.BullMarks), by its place among the aim points.</summary>
    internal static IBrush AimColour(MarkingState state, int? bull)
    {
        int at = bull is { } b ? state.Bulls.FindIndex(x => x.Index == b) : -1;
        var marks = GroupLab.App.Theme.Tokens.BullMarks;
        return at < 0 ? Brushes.OrangeRed : new SolidColorBrush(marks[at % marks.Count]);
    }

    /// <summary>GitHub issue 3: a size as the figures give it, the scope's angle where the shot distance is known, a length where it is not.</summary>
    private Func<double, string> SizeAt(MarkingState state) => inches => units.AngleText(inches, state.ShotDistanceInches) ?? units.Length(inches);

    private Control? AimPoints(PhoneResult result, ShotSetup setup, Action again)
    {
        var state = session.State;
        if (definition is not null || !AimedByHand(state) || result.State.ImagePath is not { } path)
        {
            return null;
        }

        var figures = GroupAnalysis.ByAimPoint(state);
        var said = Screens.Line("Tap an aim point for its own figures.");
        var chips = new WrapPanel();
        foreach (var (aim, own) in figures)
        {
            var dot = new Avalonia.Controls.Shapes.Ellipse { Width = 12, Height = 12, Fill = AimColour(state, aim.Index), Margin = new Thickness(0, 0, 6, 0) };
            var chip = new Button { Content = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Children = { dot, new TextBlock { Text = "Aim " + aim.Label } } }, MinHeight = Screens.Touch, Margin = new Thickness(0, 0, 6, 6) };
            chip.Click += (_, _) => said.Text = ResultWords.AimPoint(aim, own, units, SizeAt(state));
            chips.Children.Add(chip);
        }

        var add = Screens.Choice("+ Aim point", () =>
        {
            var here = Content;
            Content = new MarkingAPage(path, session.State.ExifOrientation, setup, units,
                marked => Content = new ResultView(marked, setup, units, again), () => Content = here, session.State, sessionId);
        });
        return Screens.Card(Screens.Heading("Aim points"), chips, said, add,
            Screens.Dim(ResultWords.AimPointsPooled));
    }

    /// <summary>
    /// Entry 340: Marking A on a recognized store-bought target, its bulls placed and, where a size is known, its printed size as the scale;
    /// "Not sure" places the bull and starts at the scale.
    /// </summary>
    private void MarkStoreTarget(PhoneResult result, StoreTargetSeen seen, GroupLab.Core.StoreTargets.StoreTargetMatch? match, WorkingImage image, ShotSetup setup, UnitSettings units, Action again, object? back)
    {
        var marking = new MarkingSession(result.State);
        string said;
        if (match is null)
        {
            foreach (var bull in seen.Recognition.Family.FirstOrDefault()?.Bulls(seen.Width, seen.Height) ?? [])
            {
                marking.AddBull(bull);
            }

            said = GroupLab.Core.StoreTargets.FamilyQuestion.NotSureSaid;
        }
        else
        {
            marking.PlaceStoreTarget(match, seen.Width, seen.Height);
            said = match.Said(marking.State.Bulls.Count);
        }

        Content = new MarkingAPage(image.Path, image.Metadata.Orientation, setup, units, marked => Content = new ResultView(marked, setup, units, again), () => Content = back,
            marking.State, said: said);
    }

    /// <summary>Where the result is kept and that it is safe to close, entry 279 section 3 (Unholy) and entry 281 section 2 (A).</summary>
    private static string SavedWords(long? id) => id is null
        ? "This session could not be saved on the phone."
        : "Saved in Sessions on this phone, and every change as you make it: safe to close.";

    /// <summary>After a change: the figures and the plot again, and the session saved over itself.</summary>
    private void Changed()
    {
        sessionId = SaveHere();
        Refresh();
        AskWhichBulls();
    }

    /// <summary>
    /// Entry 323 section 4: where the velocity card's button goes. The readings and the distance open a page in place of the result and come
    /// back to it; the BC opens Ballistics on its load.
    /// </summary>
    private void VelocityAction(VelocityBlockState state)
    {
        var back = Content;
        void Return()
        {
            Content = back;
            Refresh();
        }

        switch (state)
        {
            case VelocityBlockState.NoReadings:
                Content = VelocityPages.Chronograph(sessionId, session.State, Return);
                break;
            case VelocityBlockState.NoDistance:
                Content = VelocityPages.Distance(units, inches =>
                {
                    session.SetShotDistance(inches);
                    sessionId = SaveHere();
                    full.SessionId = sessionId;
                    Return();
                }, Return);
                break;
            case VelocityBlockState.NoBc:
                Shell.Current?.ShowBallistics(session.State, open: "load");
                break;
        }
    }

    /// <summary>Entry 416 section 3: the conditions the sheet's Use these gave, into the session, saved, and the result shown again.</summary>
    private void ConditionsChanged(SessionConditions? conditions)
    {
        session.SetConditions(conditions);
        sessionId = SaveHere();
        full.SessionId = sessionId;
        Refresh();
    }

    private void Refresh()
    {
        var state = session.State;
        var labels = ShotLabels.For(state);
        string Label(int id) => labels.FirstOrDefault(l => l.ShotId == id) is { Text: { } text } ? text : id.ToString(CultureInfo.InvariantCulture);
        string Bull(int index) => state.Bulls.FirstOrDefault(b => b.Index == index)?.Label ?? index.ToString(CultureInfo.InvariantCulture);
        plot.Show(state, definition, units, Label, Bull);
        full.Show(state, units);
        saved.Text = pooled ? (poolId is null && poolSaved > 0 ? "" : PoolSavedWords) : SavedWords(sessionId);
        ShowChecks();
        picturePane?.InvalidateVisual();
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 318 section 1: a mark much bigger than the bullet goes to the person to check. Each one still standing is
    /// ringed in amber on the picture and said here in a sentence, with the review queue's own choices; it stays until one of them is taken
    /// or the shot is moved in Fix holes. Entry 318 section 2: so is a hole Find holes proposed and was not sure of.
    /// </summary>
    private void ShowChecks()
    {
        checks.Children.Clear();
        var state = session.State;
        var flags = ReviewQueue.MarksToCheck(state);
        var items = ReviewQueue.For(state).Where(i => i.Kind is ReviewKind.Joined or ReviewKind.Oversized or ReviewKind.Proposed or ReviewKind.OneHole).ToList();
        // Entry 374 section 4: two marks that are probably one hole, said with the marks to check.
        var oneHole = items.Where(i => i.Kind == ReviewKind.OneHole && !i.Resolved).ToList();
        var answered = items.Where(i => i.Resolved).ToList();
        checks.IsVisible = flags.Count > 0 || oneHole.Count > 0 || answered.Count > 0;
        if (!checks.IsVisible)
        {
            return;
        }

        var open = items.Where(i => !i.Resolved).ToList();
        int toCheck = flags.Count + oneHole.Count;
        var card = new List<Control> { Screens.Heading(toCheck == 0 ? "No marks left to check" : toCheck == 1 ? "1 mark to check" : $"{toCheck} marks to check") };
        foreach (var flag in flags)
        {
            card.Add(Screens.Line(flag.Sentence));
            if (open.FirstOrDefault(i => i.ShotId == flag.ShotId) is { } item)
            {
                foreach (var choice in item.Choices)
                {
                    card.Add(Screens.Choice(choice.Label, () =>
                    {
                        ReviewQueue.Apply(session, item, choice);
                        Changed();
                    }));
                }
            }
        }

        foreach (var item in oneHole)
        {
            card.Add(Screens.Line(item.Sentence));
            foreach (var choice in item.Choices)
            {
                card.Add(Screens.Choice(choice.Label, () =>
                {
                    ReviewQueue.Apply(session, item, choice);
                    Changed();
                }));
            }
        }

        if (flags.Count > 0)
        {
            card.Add(Screens.Dim("Each is ringed in amber on the picture. Moving the shot in Fix holes settles it too."));
        }

        // Entry 374 section 4: answered marks fold up under one line, and each can be asked again.
        if (answered.Count > 0)
        {
            var folded = new StackPanel { Spacing = 8, IsVisible = false };
            foreach (var item in answered)
            {
                folded.Children.Add(Screens.Dim(item.Sentence));
                folded.Children.Add(Screens.Choice(AskAgain, () =>
                {
                    ReviewQueue.Reopen(session, item);
                    Changed();
                }));
            }

            string shown = answered.Count == 1 ? "Show the 1 answered mark" : $"Show the {answered.Count} answered marks";
            Button? toggle = null;
            toggle = Screens.Choice(shown, () =>
            {
                folded.IsVisible = !folded.IsVisible;
                ((TextBlock)toggle!.Content!).Text = folded.IsVisible ? "Hide the answered marks" : shown;
            }).Id("result-answered-marks");
            card.Add(toggle);
            card.Add(folded);
        }

        checks.Children.Add(Screens.Card([.. card]));
    }

    /// <summary>The button that asks an answered mark again, as on the computer.</summary>
    internal const string AskAgain = "Ask again";

    private async Task AsSheet(WorkingImage working, TargetDefinition sheet, ShotSetup setup, Action again)
    {
        // Entry 313 section 1: a Cancel that always works, at once, and a time limit, as for a picture whose codes are read.
        var reading = new Reading("phone.detect");
        var (page, line, stop) = Screens.Progress($"Reading the sheet as {sheet.Name}");
        stop.Click += (_, _) =>
        {
            reading.Stop();
            line.Text = "Canceling…";
        };
        Content = page;
        ReadOutcome<PhoneResult> outcome;
        using (Phone.Platform.KeepRunning("Reading the sheet"))
        {
            outcome = await reading.Run(token => PhoneAnalysis.Detect(working, sheet, setup, units, Phone.Survey, token, words => Dispatcher.UIThread.Post(() =>
            {
                if (!reading.Stopping)
                {
                    line.Text = words;
                }
            })), Reading.Limit, late =>
            {
                // A reading stopped part way: nobody will see what it made, so its session and working copy go when it ends.
                if (late?.SessionId is { } id)
                {
                    PhoneAnalysis.Store().Delete(id);
                }

                PhoneAnalysis.Forget(working);
            });
        }

        switch (outcome.End)
        {
            case ReadEnd.Done:
                Content = new ResultView(outcome.Value!, setup, units, again);
                break;
            case ReadEnd.Failed:
                PhoneAnalysis.Forget(working);
                Content = new ResultView(new PhoneResult(MarkingState.Empty, sheet, "The picture could not be analyzed: " + outcome.Error!.Message, null), setup, units, again);
                break;
            case ReadEnd.TimedOut:
                Content = new ResultView(new PhoneResult(MarkingState.Empty, sheet,
                    $"Reading the picture as {sheet.Name} took longer than a minute and was stopped. Take it again closer, square on and in even light.", null), setup, units, again);
                break;
            default:
                // Entry 243 section 3.2: canceled, so the working copy goes when the reading stops, and the person is back where they started.
                GroupLab.App.Diagnostics.DiagnosticLog.Info("phone.detect.cancel", ("ms", (long)outcome.Took.TotalMilliseconds));
                again();
                break;
        }
    }

    /// <summary>
    /// Entry 246, look B: the figures as tiles, in the person's own units with the angle beneath where the distance is known: mean radius,
    /// the one that answers the question, extreme spread, the shots and the group's center from the aim. None where there is no group.
    /// </summary>
    internal static IReadOnlyList<(string Label, string Value, string Under, bool Headline)> Tiles(GroupFigures? figures, UnitSettings units, double? distanceInches)
    {
        if (figures is null || figures.Shots == 0 || (figures.MeanRadius is null && figures.ExtremeSpread is null))
        {
            return [];
        }

        string Angle(double inches) => units.Angle(inches, distanceInches) is { } angle ? $"{angle.ToString("0.00", CultureInfo.CurrentCulture)} {UnitSettings.Symbol(units.Angular)}" : "";
        var shown = new List<(string, string, string, bool)>();
        if (figures.MeanRadius is { } radius)
        {
            shown.Add(("Mean radius", units.Length(radius.Value), Angle(radius.Value), true));
        }

        if (figures.ExtremeSpread is { } spread)
        {
            shown.Add(("Extreme spread", units.Length(spread.Value), Angle(spread.Value) is { Length: > 0 } a ? a : "center to center", false));
        }

        shown.Add(("Shots", figures.Shots.ToString(CultureInfo.CurrentCulture), "on the sheet", false));
        if (figures.CentreFromAim is { } centre)
        {
            double off = Math.Sqrt((centre.X * centre.X) + (centre.Y * centre.Y));
            shown.Add(("Center from aim", units.Length(off), Angle(off) is { Length: > 0 } a ? a : "from the bulls' centers", false));
        }

        return shown;
    }

    /// <summary>The group in one or two sentences: how many shots, the extreme spread and the mean radius, with the angle where the distance is known.</summary>
    internal static string Figures(GroupFigures? figures, UnitSettings units, double? distanceInches)
    {
        if (figures is null || figures.Shots == 0)
        {
            return "No holes were found on this sheet. Add them with Fix holes, or take the picture again closer.";
        }

        string Size(double inches) => units.Angle(inches, distanceInches) is { } angle
            ? $"{units.Length(inches)} ({angle.ToString("0.00", CultureInfo.CurrentCulture)} {UnitSettings.Symbol(units.Angular)})"
            : units.Length(inches);
        string said = figures.Shots == 1 ? "1 shot." : $"{figures.Shots} shots.";
        if (figures.ExtremeSpread is { } spread)
        {
            said += $" Extreme spread {Size(spread.Value)}, center to center.";
        }

        if (figures.MeanRadius is { } radius)
        {
            said += $" Mean radius {Size(radius.Value)}.";
        }

        return said + (distanceInches is null ? " Enter the distance on Capture to see the angles." : "");
    }

    /// <summary>
    /// The working image across the whole width and exactly as tall as it needs, turned upright as the sheet is, with a ring on every hole.
    /// Entry 291 section 2: it takes no touches. Entry 281 section 1.7 already scaled it alike across and down and turned it with the
    /// marking's view; entry 291 found it turned twice, by itself and again by the box it sat in, which also stood a screen high and empty.
    /// </summary>
    /// <para>Entry 318 section 1: a shot whose mark is flagged for its size and not yet settled has a second ring around it, in amber.</para>
    /// <para>
    /// Entry 376 sections A3 and A4: a thin line from each bull's centre to every hole given to it, and a tap on a bull, a hole or a line
    /// lights all three in the selection colour; a tap on nothing puts them out. Taps only: a drag still scrolls the page.
    /// </para>
    /// <summary>Entry 407 section 1.1: the "Lines to bulls" switch, on by default and remembered, here and in Fix holes alike.</summary>
    internal static CheckBox LinesSwitch(Action<bool> changed)
    {
        var box = new CheckBox { Content = "Lines to bulls", IsChecked = Phone.Settings.LoadLinesToBulls(), MinHeight = Screens.Touch }.Id("lines-to-bulls");
        box.IsCheckedChanged += (_, _) =>
        {
            bool on = box.IsChecked == true;
            Phone.Settings.SaveLinesToBulls(on);
            changed(on);
        };
        return box;
    }

    internal sealed class SheetPicture(Bitmap image, int turns, Func<IReadOnlyList<MarkedShot>> shots, Func<MarkedShot, IBrush?>? colour = null,
        Func<IReadOnlySet<int>>? flagged = null, Func<IReadOnlyList<BullAim>>? bulls = null) : Control
    {
        /// <summary>The bull lit with its holes and lines, or none.</summary>
        internal int? Lit
        {
            get;
            set
            {
                field = value;
                InvalidateVisual();
            }
        }

        /// <summary>Raised when a tap lights a bull or puts it out.</summary>
        internal event Action<int?>? LitChanged;

        /// <summary>Entry 407 section 1: the marking, so the lines can say which are unsure; without it the lines are drawn plain.</summary>
        internal Func<MarkingState>? Marking { get; set; }

        /// <summary>Entry 407 section 1.1: "Lines to bulls"; off, only the lit bull's lines are drawn.</summary>
        internal bool LinesToBulls
        {
            get;
            set
            {
                field = value;
                InvalidateVisual();
            }
        } = true;

        /// <summary>How near a tap has to be to a hole, a bull or a line to count, in screen units: a fingertip.</summary>
        private const double Reach = 22;

        /// <summary>The most the picture is enlarged past fitting it, entry 506 section 3.</summary>
        internal const double MostZoom = 8;

        /// <summary>Entry 506 section 3: how many times larger than fitted the picture is shown, 1 when it fits, and where it has been moved to.</summary>
        private double zoom = 1;
        private Point offset;
        private Point? last;
        private Point? pressedAt;
        private double pinch = 1;
        private readonly TwoFingers fingers = new();

        /// <summary>What the sheet prints round each bull, so a tag goes outside its ring as on Fix holes; none where not known.</summary>
        internal BullPrint Print { get; set; } = BullPrint.None;

        private IReadOnlyDictionary<int, double> BullRings => Print.Rings;

        /// <summary>For a test: the sighters and bulls marked by hand as last drawn.</summary>
        internal IReadOnlyList<PlacedLook> LastLooks { get; private set; } = [];

        /// <summary>For a test: the zoom past fitting, 1 when the picture fits.</summary>
        internal double Zoom => zoom;

        /// <summary>For a test: whether the holes' tags were drawn the last time the picture was, and where.</summary>
        internal bool TagsShown { get; private set; }

        internal (TagLayout Layout, IReadOnlyList<TagHole> Holes)? LastTags { get; private set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            ClipToBounds = true;
            Tapped += (_, e) => TapAt(e.GetPosition(this));
            // Entry 506 section 3: the picture pinches in and out about its middle, as Fix holes does, and the tags appear once they fit.
            GestureRecognizers.Add(new PinchGestureRecognizer());
            AddHandler(InputElement.PinchEvent, (_, e) =>
            {
                if (pinch > 0 && e.Scale > 0)
                {
                    ZoomBy(e.Scale / pinch);
                }

                pinch = e.Scale;
                e.Handled = true;
            });
            AddHandler(InputElement.PinchEndedEvent, (_, _) => pinch = 1);
        }

        /// <summary>Makes the picture <paramref name="factor"/> times as large about its middle, never smaller than fitted; for a pinch and a test.</summary>
        internal void ZoomBy(double factor)
        {
            double to = Math.Clamp(zoom * factor, 1, MostZoom);
            var middle = new Point(Bounds.Width / 2, Bounds.Height / 2);
            var under = new Point((middle.X - offset.X) / zoom, (middle.Y - offset.Y) / zoom);
            zoom = to;
            offset = Kept(new Point(middle.X - (under.X * zoom), middle.Y - (under.Y * zoom)));
            InvalidateVisual();
        }

        /// <summary>An offset that keeps the enlarged picture over the whole of its place, so no gap opens at an edge.</summary>
        private Point Kept(Point wanted)
        {
            double width = Shown.Width * Scale * zoom, height = Shown.Height * Scale * zoom;
            return new Point(Math.Clamp(wanted.X, Math.Min(0, Bounds.Width - width), 0), Math.Clamp(wanted.Y, Math.Min(0, Bounds.Height - height), 0));
        }

        /// <summary>
        /// While the picture is enlarged it keeps a drag and moves with the finger (entry 374 section 4: the page must not scroll under it);
        /// fitted, a drag on it still scrolls the page.
        /// </summary>
        private bool KeepsDrags => zoom > 1.02;

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var at = e.GetPosition(this);
            last = pressedAt = at;
            if (KeepsDrags || fingers.Pinching)
            {
                // Error report 53's reply: the recognizers never see this finger, so the picture follows a pinch itself.
                fingers.Press(e.Pointer.Id, at);
                e.PreventGestureRecognition();
                e.Pointer.Capture(this);
                e.Handled = true;
            }
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (fingers.Has(e.Pointer.Id))
            {
                e.PreventGestureRecognition();
                if (fingers.Move(e.Pointer.Id, e.GetPosition(this)) is { } factor)
                {
                    ZoomBy(factor);
                    e.Handled = true;
                    return;
                }

                if (fingers.Pinching)
                {
                    return;
                }
            }

            if (!KeepsDrags || last is not { } was || pinch != 1)
            {
                return;
            }

            e.PreventGestureRecognition();
            var now = e.GetPosition(this);
            last = now;
            offset = Kept(offset + (now - was));
            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            bool pinched = fingers.Pinching;
            fingers.Release(e.Pointer.Id);
            if (!pinched && KeepsDrags && pressedAt is { } from && Distance(from, e.GetPosition(this)) < 6)
            {
                // A tap on an enlarged picture: the drag was kept, so the tap is taken here.
                TapAt(e.GetPosition(this));
            }

            last = pressedAt = null;
            if (e.Pointer.Captured == this)
            {
                e.Pointer.Capture(null);
            }
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            fingers.Release(e.Pointer.Id);
        }

        /// <summary>
        /// Error report 53's reply: a hole's circle on screen. At the fitted size it is the old fixed ring, which a fingertip can find; enlarged,
        /// it grows with the picture to the bullet's own size where the caliber and scale are known, as on Fix holes, so it sits on the hole's
        /// edge instead of shrinking inside it.
        /// </summary>
        internal double HoleRadius(PointD at)
        {
            const double fixedRing = 9;
            return Marking?.Invoke() is { Calibre.DiameterInches: var bullet } state && bullet > 0 && ScreenPerInch(state, at) is { } perInch
                ? Math.Max(fixedRing, bullet / 2 * perInch)
                : fixedRing;
        }

        /// <summary>The bull a tap at this point lights: a hole's, a line's, or the bull's own; null on nothing.</summary>
        internal int? BullAt(Point at)
        {
            var all = shots().Where(s => s.Bull is not null).ToList();
            var aims = bulls?.Invoke() ?? [];
            if (all.Where(s => Distance(ToScreen(s.Image), at) <= Reach).MinBy(s => Distance(ToScreen(s.Image), at)) is { } hole)
            {
                return hole.Bull;
            }

            var line = all.Select(s => (Shot: s, Aim: aims.FirstOrDefault(b => b.Index == s.Bull)))
                .Where(x => x.Aim is not null)
                .Select(x => (x.Shot, Away: FromSegment(at, ToScreen(x.Aim!.Image), ToScreen(x.Shot.Image))))
                .Where(x => x.Away <= Reach / 2)

                // Entry 457, crash report 36: MinBy over tuples throws on none, as a tap near no hole, line or bull found; this gives none.
                .OrderBy(x => x.Away)
                .FirstOrDefault();
            if (line.Shot is not null)
            {
                return line.Shot.Bull;
            }

            return aims.Where(b => Distance(ToScreen(b.Image), at) <= Reach).MinBy(b => Distance(ToScreen(b.Image), at))?.Index;
        }

        private static double Distance(Point a, Point b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

        private static double FromSegment(Point p, Point a, Point b)
        {
            var ab = b - a;
            double length = (ab.X * ab.X) + (ab.Y * ab.Y);
            double t = length == 0 ? 0 : Math.Clamp((((p.X - a.X) * ab.X) + ((p.Y - a.Y) * ab.Y)) / length, 0, 1);
            return Distance(p, a + (ab * t));
        }

        /// <summary>For the tests and the tap: lights what is at this point, as a finger's tap does.</summary>
        internal void TapAt(Point at)
        {
            Lit = BullAt(at);
            LitChanged?.Invoke(Lit);
        }

        /// <summary>The quarter turns the picture is shown by.</summary>
        internal int Turns => ViewRotation.Normalise(turns);

        /// <summary>The shots ringed in amber as marks to check, entry 318 section 1.</summary>
        internal IReadOnlySet<int> Flagged => flagged?.Invoke() ?? new HashSet<int>();

        private double PixelWidth => image.PixelSize.Width;

        private double PixelHeight => image.PixelSize.Height;

        /// <summary>The picture's size as it is shown, turned.</summary>
        internal (double Width, double Height) Shown => ViewRotation.DisplaySize(turns, PixelWidth, PixelHeight);

        /// <summary>Screen units per image pixel, the same across and down so the picture keeps its shape.</summary>
        private double Scale => Math.Min(Bounds.Width / Shown.Width, Bounds.Height / Shown.Height);

        protected override Size MeasureOverride(Size available)
        {
            double width = double.IsFinite(available.Width) ? available.Width : Shown.Width;
            return new Size(width, width * Shown.Height / Shown.Width);
        }

        private Point ToScreen(PointD image)
        {
            var shown = ViewRotation.ToDisplay(image, turns, PixelWidth, PixelHeight);
            double k = Scale * zoom;
            return new Point((shown.X * k) + offset.X, (shown.Y * k) + offset.Y);
        }

        /// <summary>Screen units an inch of the target takes at <paramref name="at"/>, from the marking's scale, or null where it is not known.</summary>
        private double? ScreenPerInch(MarkingState state, PointD at)
        {
            if (state.Scale is not { } scale)
            {
                return null;
            }

            var a = scale.ToTarget(at);
            var dx = scale.ToTarget(new PointD(at.X + 1, at.Y));
            var dy = scale.ToTarget(new PointD(at.X, at.Y + 1));
            double inchesPerPixel = (Math.Sqrt(Math.Pow(dx.X - a.X, 2) + Math.Pow(dx.Y - a.Y, 2)) + Math.Sqrt(Math.Pow(dy.X - a.X, 2) + Math.Pow(dy.Y - a.Y, 2))) / 2;
            return inchesPerPixel > 1e-12 ? Scale * zoom / inchesPerPixel : null;
        }

        /// <summary>
        /// Entry 506 section 3: the holes' tags, placed by look 1A's rule as on Fix holes, and whether they fit: only once the picture is enlarged,
        /// and only where no tag touches another or a hole. Null where they are not shown, which is always at the fitted size, because the shots
        /// are listed right under the picture.
        /// </summary>
        private (TagLayout Layout, IReadOnlyList<TagHole> Holes, Dictionary<int, string> Words)? Tags(IReadOnlyList<MarkedShot> all, IReadOnlyList<BullAim> aims, IReadOnlySet<int> marked)
        {
            if (zoom <= 1.02 || Marking?.Invoke() is not { } state)
            {
                return null;
            }

            var words = ShotLabels.For(state).Where(l => l.Text is not null).ToDictionary(l => l.ShotId, l => l.Text!);
            var tagBulls = aims.Select(bull =>
            {
                var at = ToScreen(bull.Image);
                double ring = BullRings.TryGetValue(bull.Index, out double inches) && ScreenPerInch(state, bull.Image) is { } perInch ? inches * perInch : 0;
                return new TagBull(bull.Index, new PointD(at.X, at.Y), ring, 0, 0);
            }).ToList();
            var tagHoles = all.Select(shot =>
            {
                var at = ToScreen(shot.Image);
                var (w, h) = words.TryGetValue(shot.Id, out string? text) && text is not null ? GroupLab.App.Theme.Marks.TagSize(text) : (0, 0);
                return new TagHole(shot.Id, new PointD(at.X, at.Y), HoleRadius(shot.Image) + (marked.Contains(shot.Id) ? 6 : 0), shot.Bull, w, h);
            }).ToList();
            var layout = MarkTags.Place(tagBulls, tagHoles);
            return MarkTags.Overlaps(layout, tagHoles).Count == 0 ? (layout, tagHoles, words) : null;
        }

        public override void Render(DrawingContext context)
        {
            var (a, b, c, d, e, f) = ViewRotation.Affine(turns, PixelWidth, PixelHeight);
            double k = Scale * zoom;
            using (context.PushTransform(new Matrix(a * k, d * k, b * k, e * k, (c * k) + offset.X, (f * k) + offset.Y)))
            {
                context.DrawImage(image, new Rect(image.Size), new Rect(0, 0, PixelWidth, PixelHeight));
            }

            var pen = new Pen(Brushes.OrangeRed, 2);
            // Entry 280 section 2, Shots A: a shot left out is dashed on the picture, still there.
            var leftOut = new Pen(Brushes.OrangeRed, 2, new DashStyle([2, 2], 0));
            var check = new Pen(new SolidColorBrush(GroupLab.App.Theme.Tokens.MarkSelected), 3);
            var marked = Flagged;
            var lit = BullLineInk.Lit;
            var aims = bulls?.Invoke() ?? [];
            var all = shots();
            // Entry 376 section A3: the lines first, under the rings, thin so the holes stay readable. Entry 407 section 1: the unsure ones
            // dashed in orange with a "?", the lit bull's blue, and all of them hidden but the lit bull's when "Lines to bulls" is off.
            var tags = Tags(all, aims, marked);
            TagsShown = tags is not null;
            LastTags = tags is { } shownTags ? (shownTags.Layout, shownTags.Holes) : null;
            if (Marking?.Invoke() is { } marking)
            {
                // Entry 535 section 2: a sighter bull faded and dashed under everything, and the tags placed clear of holes, tags and numbers.
                IReadOnlyList<TagHole> clear = tags?.Holes ?? [.. all.Select(s => new TagHole(s.Id, new PointD(ToScreen(s.Image).X, ToScreen(s.Image).Y), HoleRadius(s.Image) + (marked.Contains(s.Id) ? 6 : 0), s.Bull, 0, 0))];
                LastLooks = BullLooks.Place(marking, Print, p => new PointD(ToScreen(p).X, ToScreen(p).Y), w => GroupLab.App.Theme.LookInk.TagSize(w), clear, tags?.Layout.Holes.Select(h => h.Box));
                GroupLab.App.Theme.LookInk.Bulls(context, LastLooks, clear);
                BullLineInk.Draw(context, marking, ToScreen, Lit, picking: false, LinesToBulls, questions: tags is null);
            }

            if (Lit is { } shown && aims.FirstOrDefault(x => x.Index == shown) is { } litAim)
            {
                context.DrawEllipse(null, new Pen(lit, 3), ToScreen(litAim.Image), 14, 14);
            }

            foreach (var shot in all)
            {
                var ring = shot.Bull is { } own && own == Lit ? new Pen(lit, 3, shot.Exclusion is null ? null : new DashStyle([2, 2], 0))
                    : colour?.Invoke(shot) is { } brush ? new Pen(brush, 2, shot.Exclusion is null ? null : new DashStyle([2, 2], 0)) : shot.Exclusion is null ? pen : leftOut;
                double radius = HoleRadius(shot.Image);
                if ((shot.Bull is null || shot.Bull != Lit) && LookOf(shot) is { } look)
                {
                    GroupLab.App.Theme.LookInk.Hole(context, look, ToScreen(shot.Image), radius, shot.Exclusion is not null);
                }
                else
                {
                    context.DrawEllipse(null, ring, ToScreen(shot.Image), radius, radius);
                }

                if (marked.Contains(shot.Id))
                {
                    context.DrawEllipse(null, check, ToScreen(shot.Image), radius + 6, radius + 6);
                }
            }

            if (tags is { } placed && Marking?.Invoke() is { } state)
            {
                // Entry 506 section 3: zoomed in far enough, each hole's dark tag beside it as on Fix holes, and the "?" kept clear of them.
                foreach (var tag in placed.Layout.Holes)
                {
                    var shot = all.First(x => x.Id == tag.ShotId);
                    var ink = shot.Bull is { } own && own == Lit ? lit : LookOf(shot) ?? colour?.Invoke(shot) ?? Brushes.OrangeRed;
                    if (tag.LeaderFrom is { } from && tag.LeaderTo is { } to)
                    {
                        GroupLab.App.Theme.Marks.Leader(context, ink, from, to);
                    }

                    GroupLab.App.Theme.Marks.Tag(context, placed.Words[tag.ShotId], ink, tag.Box, ActualThemeVariant, selected: false);
                }

                var around = placed.Layout with { Bulls = [.. placed.Layout.Bulls, .. LastLooks.Select(l => new PlacedBullTag(l.Index, l.Tag))] };
                BullLineInk.Questions(context, state, Lit, false, LinesToBulls, around, placed.Holes);
            }

            GroupLab.App.Theme.LookInk.Tags(context, LastLooks);
        }

        /// <summary>The ink of a sighter's hole or of one on a bull marked by hand; null for any other.</summary>
        private IBrush? LookOf(MarkedShot shot) => Marking?.Invoke() is { } state ? GroupLab.App.Theme.LookInk.For(BullLooks.Of(state, shot)) : null;
    }
}
