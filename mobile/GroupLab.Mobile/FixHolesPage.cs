using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 291 section 2.2: correcting the holes GroupLab found, on a page of its own, built on Marking A (entries 278
/// and 279). Alan: "There is no option to zoom into the photo and accidentally touching one of the holes moves it and screws up everything."
/// So the result's picture is for looking only, and here the picture pans and pinches under a crosshair fixed at the middle, and nothing
/// changes until a button is pressed: Add a hole where the crosshair is, or with a hole under it, Move it (pick it up, bring the crosshair
/// to where it belongs, put it down) or Remove it. Every change can be undone. Done takes the changes back to the result, which measures
/// again; leaving any other way, by Back or Android's back, asks whether to keep them.
/// <para>
/// Entry 407 section 1 (concept 4A): a tap on a bull chooses it, ringed in blue with its lines while the others dim, and a tap on a hole then
/// gives the hole to that bull or takes it away. Tapping the bull again, Done or Android's back ends it. A tap on a hole with no bull chosen
/// still changes nothing, which is what Alan asked of this page. Under the picture: how many shots the chosen bull has, how many holes are
/// unsure, and Next unsure hole, which brings the crosshair to each orange line's hole in turn.
/// </para>
/// </summary>
internal sealed class FixHolesPage : UserControl
{
    /// <summary>How near the crosshair, in screen units, a hole must be to be the one the buttons act on: Marking A's reach.</summary>
    internal const double Reach = 18;

    private readonly MarkingSession session;
    private readonly MarkingAPage.Viewer viewer;
    private readonly Action<MarkingState?> finished;
    private readonly TextBlock words = Screens.Line("");
    private readonly Button main = Screens.Primary("", () => { }).Id("fix-main");
    private readonly Button move = Screens.Choice("Move this hole", () => { }).Id("fix-move");
    private readonly Button remove = Screens.Choice("Remove this hole", () => { }).Id("fix-remove");
    private readonly Button undo = Screens.Choice("Undo", () => { }).Id("fix-undo");
    private readonly Button done = Screens.Primary("Done", () => { }).Id("fix-done");
    private readonly Border ask;
    private readonly TextBlock trueSize = Screens.Dim("");
    private readonly UnitSettings units;
    private readonly TextBlock banner = Screens.Line("").Id("fix-bull-banner");
    private readonly TextBlock holds = Screens.Line("").Id("fix-bull-holds");
    private readonly TextBlock byHandSays = Screens.Dim("").Id("fix-by-hand-says");
    private readonly Button byHand = Screens.Choice("", () => { }).Id("fix-by-hand");
    private readonly TextBlock unsureSays = Screens.Dim("").Id("fix-unsure-count");
    private readonly Button nextUnsure = Screens.Choice("Next unsure hole", () => { }).Id("fix-next-unsure");
    private int? under;
    private int? picking;
    private int? lastUnsure;

    /// <param name="state">The result's marking; it is copied, so nothing reaches the result until Done or a yes to keeping the changes.</param>
    /// <param name="turns">The quarter turns the result shows the picture upright by.</param>
    /// <param name="finished">Called once with the corrected marking, or null where the changes were thrown away or none were made.</param>
    /// <param name="units">The person's units, for how far a hole being moved has gone.</param>
    /// <param name="bullRings">Each bull's outer ring radius in inches, from the sheet's design, for the tags to sit outside (entry 465 section 1A).</param>
    public FixHolesPage(MarkingState state, int turns, Action<MarkingState?> finished, UnitSettings? units = null, IReadOnlyDictionary<int, double>? bullRings = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        WorkInProgress.HoldWhileShown(this);
        this.finished = finished;
        this.units = units ?? UnitSettings.Imperial;
        session = new MarkingSession(state);
        viewer = new MarkingAPage.Viewer(new Bitmap(state.ImagePath!), session, [], turns)
        {
            Height = 420,
            RingInches = state.Calibre?.DiameterInches,
            BullRings = bullRings ?? new Dictionary<int, double>(),
        };
        viewer.Moved += Show;
        viewer.TappedAt += (_, screen) => Tap(screen);
        viewer.LinesToBulls = Phone.Settings.LoadLinesToBulls();
        nextUnsure.Click += (_, _) => NextUnsure();
        byHand.Click += (_, _) => ByHand();
        main.Click += (_, _) => Press();
        move.Click += (_, _) => Move();
        remove.Click += (_, _) => Remove();
        undo.Click += (_, _) => Undo();
        done.Click += (_, _) => DonePressed();

        ask = Screens.Card(
            Screens.Heading("Keep the changes you made?"),
            Screens.Choice("Keep them", () => Finish(session.State)).Id("fix-keep"),
            Screens.Choice("Throw them away", () => Finish(null)).Id("fix-throw-away"),
            Screens.Choice("Go on fixing", GoOn).Id("fix-go-on"));
        ask.IsVisible = false;

        var pair = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, Children = { move, remove } };
        Grid.SetColumn(remove, 1);
        var closing = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, Children = { undo, done } };
        Grid.SetColumn(done, 1);
        var column = new StackPanel { Spacing = 10, Margin = new Thickness(16, 12, 16, 12) };
        column.Children.Add(Screens.Title("Fix holes"));
        column.Children.Add(words);
        column.Children.Add(viewer);
        column.Children.Add(trueSize);
        column.Children.Add(banner);
        column.Children.Add(holds);
        column.Children.Add(byHandSays);
        column.Children.Add(byHand);
        column.Children.Add(unsureSays);
        column.Children.Add(main);
        column.Children.Add(pair);
        column.Children.Add(nextUnsure);
        column.Children.Add(ResultView.LinesSwitch(on =>
        {
            viewer.LinesToBulls = on;
            viewer.InvalidateVisual();
        }));
        column.Children.Add(ask);
        column.Children.Add(Screens.BackButton("Back to the result", Leave).Id("fix-back"));
        // Suggestion 79 (Alan's yes, 2026-12-10): Undo and Done stay at the bottom of the screen, never scrolled to.
        Content = Screens.Pinned(new ScrollViewer { Content = column }, closing);

        // The picture takes most of the screen, the buttons under it within a thumb's reach.
        SizeChanged += (_, e) => viewer.Height = Math.Max(300, e.NewSize.Height * 0.55);
        AttachedToVisualTree += (_, _) => Shell.BackOverride = BackPressed;
        DetachedFromVisualTree += (_, _) =>
        {
            if (Shell.BackOverride == BackPressed)
            {
                Shell.BackOverride = null;
            }
        };
        Show();
    }

    /// <summary>Whether anything has been changed since the page opened.</summary>
    internal bool Changed => session.CanUndo;

    /// <summary>The marking as it stands on this page.</summary>
    internal MarkingState State => session.State;

    /// <summary>The picture, for a test to pan and pinch.</summary>
    internal MarkingAPage.Viewer Picture => viewer;

    /// <summary>Whether the question about keeping the changes is showing.</summary>
    internal bool Asking => ask.IsVisible;

    /// <summary>The bull chosen to give holes to, or null.</summary>
    internal int? Picking => picking;

    /// <summary>For the tests: the words under the picture, the banner first.</summary>
    internal IReadOnlyList<string> BullWords => [.. new[] { banner, holds, unsureSays }.Where(t => t.IsVisible).Select(t => t.Text ?? "")];

    /// <summary>
    /// Entry 407 section 1.3: a tap on the picture. With a bull chosen, a hole gives it to that bull or takes it away, the chosen bull ends the
    /// choosing and another bull is chosen instead; with none, a tap on a bull chooses it, and anything else does nothing. A tap is on whichever
    /// of a hole and a bull's center is nearer it.
    /// </summary>
    internal void Tap(Point screen)
    {
        if (viewer.Held is not null)
        {
            return;
        }

        var (onHole, onBull) = viewer.TapTarget(screen, Reach);
        if (picking is { } bull)
        {
            if (onHole is { } hole)
            {
                words.Text = BullChoosing.Tap(session, bull, hole);
                DiagnosticLog.Info("result.fixholes.tap-hole", ("bull", bull));
                Show(keepWords: true);
                return;
            }

            if (onBull is { } other)
            {
                picking = other == bull ? null : other;
            }
        }
        else if (onBull is { } chosen)
        {
            picking = chosen;
            DiagnosticLog.Info("result.fixholes.choose-bull", ("bull", chosen));
        }

        Show();
    }

    /// <summary>Entry 407 section 1.4: brings the crosshair to the next unsure hole.</summary>
    internal void NextUnsure()
    {
        if (BullLines.NextUnsure(session.State, lastUnsure) is { } next && session.State.Find(next) is { } shot)
        {
            lastUnsure = next;
            picking = null;
            viewer.Held = null;
            viewer.CentreOn(shot.Image);
            var line = BullLines.For(session.State).FirstOrDefault(l => l.Shot == next);
            words.Text = $"{ShotLabels.Start(ShotName(next))}: {(line is null ? "unsure" : BullLines.Words(line.Doubt))}. Tap its bull, or another, to choose it.";
            Show(keepWords: true);
        }
    }

    private void DonePressed()
    {
        if (picking is not null)
        {
            picking = null;
            Show();
            return;
        }

        Finish(session.State);
    }

    private int Shots => session.State.Shots.Count(s => s.IsShot);

    private void Show() => Show(keepWords: false);

    private void Show(bool keepWords)
    {
        string kept = words.Text ?? "";
        under = viewer.Held is null ? viewer.MarkUnderCrosshair(Reach) : null;
        viewer.Lit = picking ?? ((viewer.Held ?? under) is { } near ? session.State.Find(near)?.Bull : null);
        viewer.Picking = picking is not null;
        var state = session.State;
        var aim = picking is { } chosen ? state.Bulls.FirstOrDefault(b => b.Index == chosen) : null;
        banner.Text = aim is null ? "" : BullChoosing.Banner(aim.Label);
        holds.Text = aim is null ? "" : BullChoosing.Holds(state, aim.Index);
        int unsure = BullLines.Unsure(state).Count;
        unsureSays.Text = BullChoosing.UnsureCount(unsure);
        banner.IsVisible = aim is not null;
        holds.IsVisible = aim is not null;
        byHand.IsVisible = aim is not null && viewer.Held is null;
        byHand.Content = Label(BullChoosing.ByHandButton(aim?.ByHand == true));
        byHandSays.Text = aim is null ? "" : BullChoosing.ByHandSays(state, aim.Index);
        byHandSays.IsVisible = byHandSays.Text.Length > 0;
        nextUnsure.IsEnabled = unsure > 0;
        done.Content = Label(aim is null ? "Done" : "Done with bull " + aim.Label);
        // Entry 309 section 3.1: the circles are the bullet's size where the caliber is known; where it is not, a line says what would make them so.
        trueSize.Text = viewer.RingInches is null ? "Set the caliber on the result and each circle is drawn at the bullet's true size." : "";
        trueSize.IsVisible = trueSize.Text.Length > 0;
        if (viewer.Held is { } held)
        {
            // Entry 309 section 3.3: the circle is dragged itself, the crosshair on its center, with how far it has gone.
            string gone = viewer.HeldMovedInches is { } inches ? $" Moved {units.Length(inches)}." : "";
            words.Text = $"Drag the circle of {ShotName(held)} with your finger until it sits on the hole's edge, then put it there.{gone}";
            main.Content = Label("Put the hole here");
            move.Content = Label("Cancel");
            move.IsEnabled = true;
            remove.IsEnabled = false;
        }
        else
        {
            words.Text = under is { } id
                ? $"The crosshair is on {ShotName(id)}; its bull and line are lit. Move it or remove it; to add a hole beside it, bring the crosshair a little away."
                : "Pinch to zoom and drag the picture to put the crosshair on a hole. Add a hole GroupLab missed, or put the crosshair on a ring to move or remove it.";
            main.Content = Label("Add a hole here");
            move.Content = Label("Move this hole");
            move.IsEnabled = under is not null;
            remove.IsEnabled = under is not null;
        }

        main.IsEnabled = viewer.Held is not null || under is null;
        undo.IsEnabled = session.CanUndo;
        if (keepWords)
        {
            words.Text = kept;
        }

        viewer.InvalidateVisual();
    }

    private static TextBlock Label(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };

    /// <summary>Entry 376 section A6: a hole by its bull, "the shot on bull 7", never by a count.</summary>
    private string ShotName(int id) => ShotLabels.For(session.State).FirstOrDefault(l => l.ShotId == id)?.Name is { } name ? ShotLabels.InSentence(name)
        : "hole " + session.State.Shots.Where(s => s.IsShot).Select((s, i) => (s.Id, Number: i + 1)).FirstOrDefault(s => s.Id == id).Number.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Entry 376 section A5: after a hole is added or put down, which bull it belongs to, from a list with GroupLab's choice first and
    /// marked; the bulls nearest the hole follow. Choosing another bull fixes it there; the × or GroupLab's choice leaves it to the matching.
    /// </summary>
    private void AskBull(int id)
    {
        var state = session.State;
        if (state.Bulls.Count < 2 || state.Find(id) is not { } shot || Content is not Control behind)
        {
            return;
        }

        var page = state.Scale;
        double Away(BullAim b) => page is null
            ? Math.Sqrt(Math.Pow(b.Image.X - shot.Image.X, 2) + Math.Pow(b.Image.Y - shot.Image.Y, 2))
            : Math.Sqrt(Math.Pow(page.ToTarget(b.Image).X - page.ToTarget(shot.Image).X, 2) + Math.Pow(page.ToTarget(b.Image).Y - page.ToTarget(shot.Image).Y, 2));
        var guess = state.Bulls.FirstOrDefault(b => b.Index == shot.Bull);
        var listed = (guess is null ? [] : new[] { guess }).Concat(state.Bulls.Where(b => b != guess).OrderBy(Away).Take(5)).ToList();
        // Error report 27 (entry 401): the sheet holds the page in its own layer, so the page is taken out of it before it is shown again;
        // putting it back while the layer still held it left Fix holes blank, with nothing to see, fix or keep.
        void Back()
        {
            ProblemSheet.PutBack(this, behind);
            Show();
        }

        var choices = listed.Select(b => ProblemSheet.Choice(b == guess ? $"Bull {b.Label} (GroupLab's choice)" : $"Bull {b.Label}", () =>
        {
            if (b != guess)
            {
                session.AssignBull(id, b.Index);
            }

            Back();
        }, primary: b == guess).Id("fix-bull-" + b.Label)).ToList();

        // The sheet shows what it is given under its title, so the bulls are given with the sentence; without them only the × was there.
        var body = new StackPanel { Spacing = 11, Children = { Screens.Line("The line on the picture goes to the bull GroupLab chose. Pick another if it is wrong.") } };
        foreach (var choice in choices)
        {
            body.Children.Add(choice);
        }

        Content = null;
        Content = ProblemSheet.Over(behind, "Which bull was this hole fired at?", body, choices, Back);
    }

    /// <summary>Adds a hole under the crosshair, or puts down the hole being moved there.</summary>
    internal void Press()
    {
        if (viewer.Held is { } held)
        {
            var to = viewer.Centre;
            viewer.Held = null;
            session.MoveShot(held, to);
            Show();
            AskBull(held);
            return;
        }
        else if (under is null)
        {
            // A bull chosen and marked by hand takes the hole itself, so there is nothing to ask (entry 532 section 3).
            int? mine = picking is { } chosen && session.State.Bulls.Any(b => b.Index == chosen && b.ByHand) ? chosen : null;
            int id = session.AddShot(viewer.Centre, mine);
            Show();
            if (mine is null)
            {
                AskBull(id);
            }

            return;
        }

        Show();
    }

    /// <summary>
    /// Entry 532 section 3(b): the chosen bull is marked by hand from here: the holes GroupLab found on it go, the crosshair comes to it, and
    /// each hole added is its own. Pressed again, it stops. A plain first look; its design is to come.
    /// </summary>
    internal void ByHand()
    {
        if (picking is not { } bull || session.State.Bulls.FirstOrDefault(b => b.Index == bull) is not { } aim)
        {
            return;
        }

        session.MarkByHand(bull, !aim.ByHand);
        if (!aim.ByHand)
        {
            viewer.CentreOn(aim.Image);
        }

        DiagnosticLog.Info("result.fixholes.by-hand", ("bull", bull), ("on", !aim.ByHand));
        Show();
    }

    /// <summary>Picks up the hole under the crosshair, or puts back the one picked up where it was.</summary>
    internal void Move()
    {
        viewer.Held = viewer.Held is null ? under : null;
        Show();
    }

    /// <summary>Removes the hole under the crosshair.</summary>
    internal void Remove()
    {
        if (viewer.Held is null && under is { } id)
        {
            session.DeleteShot(id);
        }

        Show();
    }

    internal void Undo()
    {
        viewer.Held = null;
        session.Undo();
        Show();
    }

    /// <summary>Back, from the page's own button or Android's: straight back where nothing changed, and otherwise the question.</summary>
    internal void Leave()
    {
        if (!Changed)
        {
            Finish(null);
            return;
        }

        viewer.Held = null;
        ask.IsVisible = true;
        ask.BringIntoView();
    }

    private void GoOn()
    {
        ask.IsVisible = false;
        Show();
    }

    private bool BackPressed()
    {
        // Entry 407 section 1.3: Android's back ends the choosing of a bull before it leaves the page.
        if (picking is not null)
        {
            picking = null;
            Show();
            return true;
        }

        Leave();
        return true;
    }

    private void Finish(MarkingState? kept)
    {
        if (Shell.BackOverride == BackPressed)
        {
            Shell.BackOverride = null;
        }

        DiagnosticLog.Info("result.fixholes", ("kept", kept is not null && Changed), ("shots", Shots));
        finished(kept is not null && Changed ? kept : null);
    }
}
