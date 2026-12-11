using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using GroupLab.App;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Core.Detection;

namespace GroupLab.Mobile;

/// <summary>What Next does on a step for whoever would rather not do it themselves.</summary>
internal enum DemoAct
{
    None,

    /// <summary>Opens the sample sheet as a chosen picture, from the application's own files, and waits for its result.</summary>
    OpenSample,

    /// <summary>Presses the control the step outlines.</summary>
    Press,

    /// <summary>The page's own way back, to the screen before it.</summary>
    Back,
}

/// <summary>
/// One step of the phone's guided demo, NOTES-FROM-PLANNING.md entry 446 (entry 439 section 5): the place along the bottom it is on, the
/// control it outlines (its automation id, as the scenarios name it), what it says, and what Next does.
/// </summary>
internal sealed record PhoneDemoStep(Shell.Place Place, string Control, string Title, string Says, DemoAct Act = DemoAct.None);

/// <summary>
/// Entry 446: the desktop's guided demo on the phone's own screens. Each step outlines the real control with a numbered badge and a card
/// that says what it is; Next does the step for whoever would rather not, and the card's close button or the phone's Back ends it.
/// Nothing the demo makes is kept unless the last step's box is ticked.
/// </summary>
internal sealed class PhoneDemo
{
    /// <summary>
    /// The tour, in order, as data. The scenario step "demo" and the headless tests walk every step and fail when one names a control that is
    /// not on its screen, so a renamed button breaks a test rather than the tour.
    /// </summary>
    internal static IReadOnlyList<PhoneDemoStep> Steps { get; } =
    [
        new(Shell.Place.Capture, "capture-choose-photo", "A sample sheet",
            "Choose a photo reads a sheet you have photographed. Next opens a sample GroupLab made for this tour, so it is nobody's target.",
            DemoAct.OpenSample),
        new(Shell.Place.Capture, "result-plot", "GroupLab reads it by itself",
            "The codes in the corners say which sheet it is and how big. GroupLab found every hole, gave each one to its bull, and drew every shot on one bull from its own aim point."),
        new(Shell.Place.Capture, "result-fix-holes", "Fix a hole",
            "Anything GroupLab is unsure of is shown, never guessed at quietly. Fix holes moves, adds or removes a hole under a crosshair, with zoom and undo."),
        new(Shell.Place.Capture, "result-figures", "The group, and its figures",
            "Each figure comes with the range it could really be. Tap a number to switch between inches, MOA and mils; a section opens to say why."),
        new(Shell.Place.Capture, "result-shots", "Each shot",
            "Shots lists every shot's offset and clicks. Tap a shot there to call it a flyer, leave it out of the figures with your reason, or delete it as not a hole."),
        new(Shell.Place.Capture, "result-zero", "Zero from this group",
            "How far the group's center is from your aim, in your scope's clicks. When the shots cannot tell a click from luck, it says to leave it, and why."),
        new(Shell.Place.Capture, "result-share-picture", "Share a picture",
            "The target with its results box and the mean radius circle, to save or send. Next opens it.", DemoAct.Press),
        new(Shell.Place.Capture, "share-picture", "Your picture, your choice",
            "Drag the box anywhere and tap it to choose its lines. Nothing leaves the phone until you press Save to gallery or Share. Next goes back.", DemoAct.Back),
        new(Shell.Place.Sessions, "sessions-list", "Sessions",
            "Every target you analyze is saved here by load, date and time, to reopen or compare loads."),
        new(Shell.Place.Targets, "targets-optic", "Targets",
            "Every sheet GroupLab prints, and one made for your optic: say how far and the magnification, and its bulls are sized to center on. The tour stops here: printing is always your own press."),
        new(Shell.Place.Ballistics, "ballistics-tabs", "Ballistics",
            "Dope table, trajectory, and your chance of a hit on a plate or ring, from your own group."),
        new(Shell.Place.Settings, "settings-demo", "Where to get help",
            "The user guide and glossary are on grouplab.org, and Settings is where you report a problem. You can take this tour again here."),
    ];

    private readonly Shell shell;
    private readonly Border spot = new() { IsHitTestVisible = false, Classes = { AppStyles.DemoHalo } };
    // The badge grows with the phone's text size, so its number is never cut off at the largest.
    private readonly Border badge = new() { IsHitTestVisible = false, MinWidth = 26, MinHeight = 26, Padding = new Thickness(6, 1), Classes = { AppStyles.DemoBadge } };
    private readonly TextBlock badgeText = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.DemoBadgeText } };
    private readonly Border card = new() { Classes = { PhoneStyles.Card } };
    // Entry 465 item 6A, as on the desktop: a small diamond in the card's own colours, half behind its edge, pointing at the outline.
    private readonly Border pointer = new()
    {
        Width = 14,
        Height = 14,
        Padding = default,
        CornerRadius = new CornerRadius(2),
        IsHitTestVisible = false,
        IsVisible = false,
        RenderTransform = new RotateTransform(45),
        RenderTransformOrigin = RelativePoint.Center,
        Classes = { PhoneStyles.Card },
    };
    private readonly ScrollViewer cardScroll = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly TextBlock count = Screens.Quiet("");
    private readonly TextBlock title = Screens.Heading("");
    private readonly TextBlock says = Screens.Line("");
    private readonly CheckBox keep = new() { Content = new TextBlock { Text = DemoWords.Keep, TextWrapping = TextWrapping.Wrap }, MinHeight = Screens.Touch };
    private readonly Button next;
    private readonly Button end;
    // Alan, 2026-12-10 (entry 526's DESIGN NEEDED, answers B and B): Next and End the tour side by side where both fit, which saves the
    // smallest phones a line, and on a phone held sideways a slim card, the step's words only with Next as an arrow.
    private readonly SideBySide actions = new();
    private readonly StackPanel tall = new() { Spacing = 10 };
    private readonly Grid slimCard = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
    private readonly StackPanel slimWords = new() { Spacing = 8 };
    private readonly StackPanel slimSide = new() { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
    private bool slim;
    private readonly Border offer = new() { IsVisible = false, Classes = { PhoneStyles.Card } };
    private int at;
    private string? sample;
    private HashSet<ResultView> before = [];
    private string? calibreBefore;
    // Whether a tour is under way; the card's own visibility is not, since the card steps aside while a sheet covers its step (entry 525).
    private bool going;
    // The layer's size the card was last placed for, so a new size brings the step's control into view again (entry 526).
    private Size placedFor;
    // The step, size and card height the page was last asked to make room for, so it is asked once (entry 526).
    private (int Step, Size Size, double Want) roomAsked = (-1, default, 0);

    internal PhoneDemo(Shell shell)
    {
        this.shell = shell;
        spot.Child = new Border { Classes = { AppStyles.DemoSpot } };
        badge.Child = badgeText;
        next = Screens.Primary(DemoWords.Next, () => _ = Next()).Id("demo-next");
        end = Screens.Choice(DemoWords.End, () => End(keep: false)).Id("demo-end");
        AutomationProperties.SetName(next, DemoWords.Next);
        actions.Children.Add(next);
        actions.Children.Add(end);
        tall.Children.AddRange([count, title, says, keep, actions]);
        cardScroll.Content = tall;
        card.Child = cardScroll;
        card.Id("demo-card");
        Layer.Children.Add(spot);
        Layer.Children.Add(badge);
        Layer.Children.Add(pointer);
        Layer.Children.Add(card);
        offer.Child = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Screens.Heading("A guided demo"),
                Screens.Line(DemoWords.OfferSays),
                Screens.Primary(DemoWords.Offer, () =>
                {
                    CloseOffer();
                    _ = Start();
                }).Id("demo-offer-take"),
                Screens.Choice(DemoWords.NotNow, CloseOffer).Id("demo-offer-not-now"),
            },
        };
        offer.Id("demo-offer");
        Layer.Children.Add(offer);
        // The outline follows its control as the screen lays out, scrolls or turns; the rest of the screen stays usable around the card.
        shell.LayoutUpdated += (_, _) => Place();
    }

    /// <summary>The layer over the page area: the outline, the badge and the card. It takes no taps but the card's own.</summary>
    internal Canvas Layer { get; } = new() { IsVisible = false };

    internal bool Running => Layer.IsVisible && going;

    /// <summary>
    /// Entry 525: the step's control is covered by something the person has to deal with first, such as the caliber question, so the
    /// outline, its number, the pointer and the card are all put away until it is gone.
    /// </summary>
    internal bool Aside { get; private set; }

    internal bool OfferShown => Layer.IsVisible && offer.IsVisible;

    internal int At => at;

    /// <summary>The control the step showing outlines, or none when it is not on the screen: what the headless walk checks.</summary>
    internal Control? Spotlit { get; private set; }

    internal CheckBox Keep => keep;

    internal Border Card => card;

    /// <summary>The sample's picture while the demo has it.</summary>
    internal string? SamplePath => sample;

    /// <summary>
    /// Entry 446 section 1: from the start, or from the step a tour was left at, doing the steps before it for the person so the screen is
    /// where that step expects.
    /// </summary>
    internal async Task Start(int from = 0)
    {
        if (Running)
        {
            return;
        }

        Phone.Settings.SaveDemoOffered();
        before = [.. shell.Targets.All];
        // The start of Capture, where Choose a photo is, with any target already open kept open.
        shell.AnotherTarget();
        offer.IsVisible = false;
        keep.IsChecked = false;
        CapturePage.Latest?.PutQuestionAway();
        going = true;
        card.IsVisible = true;
        Layer.IsVisible = true;
        at = 0;
        DiagnosticLog.Info("demo.start", ("from", from + 1));
        for (int i = 0; i < Math.Clamp(from, 0, Steps.Count - 1); i++)
        {
            Show(i);
            if (!await Do(i).ConfigureAwait(true))
            {
                End(keep: false);
                return;
            }

            // Entry 526: a step's action that opens a screen is waited for before the next is done, or Back ran before the list it was to
            // leave had opened, and a tour taken up again at step 7 stayed on the list.
            if (i + 1 < Steps.Count && Steps[i + 1].Place == Steps[i].Place)
            {
                await Ready(i + 1).ConfigureAwait(true);
            }
        }

        Show(Math.Clamp(from, 0, Steps.Count - 1));
    }

    /// <summary>Until step <paramref name="index"/>'s control is on the screen, for at most ten seconds.</summary>
    private async Task Ready(int index)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromSeconds(10) && Running && Find(Steps[index].Control) is null)
        {
            await Task.Delay(100).ConfigureAwait(true);
        }
    }

    /// <summary>Next: the step's own action, for whoever has not done it, then the next step; on the last, the end.</summary>
    internal async Task Next()
    {
        if (!Running)
        {
            return;
        }

        if (at == Steps.Count - 1)
        {
            End(keep: keep.IsChecked == true, finished: true);
            return;
        }

        // Entry 525 section 1.1: a question the person opened is closed first, with what it was going to do dropped, so it does not
        // outlive the step or hold the caliber's field in its sheet.
        CapturePage.Latest?.PutQuestionAway();
        next.IsEnabled = false;
        bool done = await Do(at).ConfigureAwait(true);
        next.IsEnabled = true;
        if (!Running)
        {
            return;
        }

        if (!done)
        {
            End(keep: false);
            return;
        }

        Show(at + 1);
    }

    private async Task<bool> Do(int index)
    {
        var step = Steps[index];
        switch (step.Act)
        {
            case DemoAct.OpenSample:
                return await OpenSample().ConfigureAwait(true);
            case DemoAct.Press:
                if (Find(step.Control) is Button button)
                {
                    button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                }

                return true;
            case DemoAct.Back:
                shell.WayBack()?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                return true;
            default:
                return true;
        }
    }

    private void Show(int index)
    {
        at = index;
        var step = Steps[index];
        Phone.Settings.SaveDemoStep(index);
        if (step.Place == Shell.Place.Settings)
        {
            // Entry 468 section 1: the demo's row is on the General page of Settings.
            shell.ShowSettings(GroupLab.App.SettingsCategory.General);
        }
        else if (shell.Showing != step.Place)
        {
            shell.Show(step.Place);
        }

        string of = DemoWords.Of(index + 1, Steps.Count);
        count.Text = of;
        title.Text = step.Title;
        says.Text = step.Says;
        badgeText.Text = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        bool last = index == Steps.Count - 1;
        keep.IsVisible = last;
        Face();
        // A screen reader hears the step, with its number, as the card's name, and again on Next, which takes the focus.
        AutomationProperties.SetName(card, $"{of}: {step.Title}. {step.Says}");
        AutomationProperties.SetHelpText(next, $"{of}: {step.Title}. {step.Says}");
        DiagnosticLog.Info("demo.step", ("step", index + 1));
        Spotlit = Find(step.Control);
        Reveal(Spotlit);
        cardScroll.Offset = default;
        Place();
        next.Focus();
    }

    /// <summary>
    /// The step's control scrolled into view; a small one with two touch heights of the page above it, so that coming up to it from lower on
    /// the page (Fix holes after the plot, since the tour took the computer's order) leaves it clear of the Capture and Result switch,
    /// which stays at the top of the page, rather than just under it.
    /// </summary>
    private static void Reveal(Control? control)
    {
        if (control is null)
        {
            return;
        }

        if (control.Bounds.Height is > 0 and < 3 * Screens.Touch)
        {
            control.BringIntoView(new Rect(0, -2 * Screens.Touch, control.Bounds.Width, control.Bounds.Height + 2 * Screens.Touch));
        }
        else
        {
            control.BringIntoView();
        }
    }

    /// <summary>The control named on show on the screen, never one of the demo's own.</summary>
    private Control? Find(string id) =>
        shell.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.IsEffectivelyVisible && !Layer.IsVisualAncestorOf(c)
            && AutomationProperties.GetAutomationId(c) == id);

    /// <summary>
    /// Entry 437 section 3's marking around the real control, as on the desktop: an amber outline with a halo and the step's number in a badge
    /// on its top left corner. The card goes below the control where it fits, else above, else into the larger room left, where it scrolls,
    /// so at the largest text size it is all still there and never covers its own outline.
    /// </summary>
    private void Place()
    {
        double width = Layer.Bounds.Width, height = Layer.Bounds.Height;
        if (width < 1 || height < 1)
        {
            return;
        }

        // Entry 526: on a short screen (a phone turned on its side) the card may be wider, so its words take fewer lines.
        double margin = Tokens.Space12, cardWidth = Math.Min(width - 2 * margin, height < 480 ? 640 : 440);
        Slim(height < 480 && width > height);
        if (OfferShown)
        {
            Set(pointer, Visual.IsVisibleProperty, false);
            Set(offer, Layoutable.WidthProperty, cardWidth);
            Set(offer, Canvas.LeftProperty, (width - cardWidth) / 2);
            Set(offer, Canvas.TopProperty, Math.Max(margin, (height - offer.Bounds.Height) / 3));
            return;
        }

        if (!Running)
        {
            return;
        }

        // A control laid out only after its screen was shown is found on a later pass, and brought into view then.
        if (Spotlit is null && Find(Steps[at].Control) is { } found)
        {
            Spotlit = found;
            found.BringIntoView();
        }
        else if (Spotlit is { } shown && new Size(width, height) != placedFor)
        {
            // Entry 526: a phone turned, a Fold opened or closed, or a window resized moves the page under the step's control, which
            // went off the screen; it is brought back into view once for each new size.
            shown.BringIntoView();
        }

        placedFor = new Size(width, height);

        var target = Spotlit is { } c && c.IsEffectivelyVisible && c.Bounds.Width > 1 && c.TranslatePoint(default, Layer) is { } point
            ? new Rect(point, c.Bounds.Size).Intersect(new Rect(0, 0, width, height)) : (Rect?)null;
        if (target is { Width: < 1 } or { Height: < 1 })
        {
            target = null;
        }

        // Entry 525 section 1.2: an outline only round a control the person can see. Where a sheet lies over it, the demo steps aside
        // whole, so the sheet's own fields and buttons are never under the card, and comes back on the same step when the sheet goes.
        Aside = target is { } seen && Covered(seen.Center);
        Set(card, Visual.IsVisibleProperty, !Aside);
        if (Aside)
        {
            Set(spot, Visual.IsVisibleProperty, false);
            Set(badge, Visual.IsVisibleProperty, false);
            Set(pointer, Visual.IsVisibleProperty, false);
            return;
        }

        Set(spot, Visual.IsVisibleProperty, target is not null);
        Set(badge, Visual.IsVisibleProperty, target is not null);
        Rect? outlined = null;
        Set(card, Layoutable.WidthProperty, cardWidth);
        // The words' own height as the last layout found it inside the card's scroll, so nothing is measured here: measuring the card's
        // words again on every pass, against the scroll's own measuring, laid the whole screen out again for ever.
        var frame = card.Padding + card.BorderThickness;
        double want = cardScroll.Extent.Height + frame.Top + frame.Bottom;
        // Entry 526: where the card cannot show whole on this screen at all (the largest text on a small phone), it takes half the
        // screen and scrolls there, and the step's control keeps the other half, rather than a sliver of card lying over it.
        want = Math.Min(want, Math.Max(want <= height - 2 * margin ? want : (height - 2 * margin) / 2, 3 * Screens.Touch));
        double x = (width - cardWidth) / 2, room = height - 2 * margin, y = height - margin - Math.Min(want, room);
        var side = DemoCardSide.Bottom;
        if (target is { } r)
        {
            // Entry 526: kept on the screen, so a control that ends at the screen's edge is not outlined by an edge drawn past it.
            var ring = r.Inflate(4).Intersect(new Rect(0, 0, width, height));
            double below = height - margin - (ring.Bottom + margin), above = ring.Y - 2 * margin, whole = height - 2 * margin;
            double left = ring.X - 2 * margin, right = width - margin - (ring.Right + margin);
            if (want <= below)
            {
                y = ring.Bottom + margin;
                room = below;
                side = DemoCardSide.Below;
            }
            else if (want <= above)
            {
                y = ring.Y - margin - want;
                room = above;
                side = DemoCardSide.Above;
            }
            else if (want <= whole && Math.Max(left, right) >= cardWidth)
            {
                // Entry 526: on a tablet or a phone turned on its side, beside the control, where there is room across and none above or below.
                side = right >= left ? DemoCardSide.Right : DemoCardSide.Left;
                x = side == DemoCardSide.Right ? ring.Right + margin : ring.X - margin - cardWidth;
                y = Math.Clamp(ring.Center.Y - want / 2, margin, height - margin - want);
                room = want;
            }
            else if (want <= whole && InView(ring, want, margin, height, Least) is { } shown)
            {
                // Entry 526: a control too large to leave the card room anywhere (the plot, the list of shots, the picture to share): the card
                // whole on the side with more room, and the outline round the part of the control it leaves in view, so it is never over
                // the outline and never has to scroll its words at the ordinary text size.
                (ring, side) = shown;
                y = side == DemoCardSide.Below ? ring.Bottom + margin : margin;
                room = want;
            }
            else if (want <= whole && Spotlit is { } small && roomAsked != (at, placedFor, Math.Round(want)))
            {
                // Entry 526: a small control in the middle of a short screen, with no room for the whole card above or below it, as Choose a
                // photo on the smallest phones: the page is asked once to scroll the control up far enough for the card to fit under it.
                // Until it has, the card waits where it would otherwise go.
                roomAsked = (at, placedFor, Math.Round(want));
                small.BringIntoView(new Rect(-4, -4, small.Bounds.Width + 8, small.Bounds.Height + 8 + margin + want));
                y = ring.Bottom + margin;
                room = Math.Max(below, 3 * Screens.Touch);
                side = DemoCardSide.Below;
            }
            else if (Math.Min(want, whole - margin - Math.Min(ring.Height, Least)) is var fit && fit >= 3 * Screens.Touch
                && InView(ring, fit, margin, height, Least) is { } kept)
            {
                // Entry 526: the card fits the screen but leaves the control no room (the largest text): it gives up enough height to leave
                // the control three touch heights, or all of a smaller one, and scrolls its words there instead of lying over it.
                (ring, side) = kept;
                y = side == DemoCardSide.Below ? ring.Bottom + margin : margin;
                room = fit;
            }
            else if (below >= above)
            {
                y = ring.Bottom + margin;
                room = Math.Max(below, 3 * Screens.Touch);
                side = DemoCardSide.Below;
            }
            else
            {
                room = Math.Max(above, 3 * Screens.Touch);
                y = Math.Max(margin, ring.Y - margin - Math.Min(want, room));
                side = DemoCardSide.Above;
            }

            outlined = ring;
            Set(spot, Canvas.LeftProperty, ring.X);
            Set(spot, Canvas.TopProperty, ring.Y);
            Set(spot, Layoutable.WidthProperty, ring.Width);
            Set(spot, Layoutable.HeightProperty, ring.Height);
        }

        double tall = Math.Max(3 * Screens.Touch, room);
        double top = Math.Clamp(y, margin, Math.Max(margin, height - margin - Math.Min(want, tall)));
        // Never taller than it was placed for, so a card given less than its words need scrolls rather than running over the outline.
        Set(card, Layoutable.MaxHeightProperty, Math.Min(tall, want + 1));
        Set(card, Canvas.LeftProperty, x);
        Set(card, Canvas.TopProperty, top);

        // Where the card has had to sit over the outline, the step's number moves to a corner of the outline the card leaves clear, and
        // is not shown where it leaves none, so it is never drawn over the card's words (entry 465: the plot grew when its key moved under it).
        if (outlined is { } around)
        {
            double bw = Math.Max(26, badge.Bounds.Width), bh = Math.Max(26, badge.Bounds.Height);
            var over = new Rect(x, top, cardWidth, Math.Min(want, tall));
            var corners = new[] { around.TopLeft, around.BottomLeft, around.TopRight, around.BottomRight }
                .Select(c => new Rect(Math.Clamp(c.X - bw / 2, 0, Math.Max(0, width - bw)), Math.Clamp(c.Y - bh / 2, 0, Math.Max(0, height - bh)), bw, bh));
            var clear = corners.FirstOrDefault(c => !c.Intersects(over));
            Set(badge, Visual.OpacityProperty, clear != default ? 1.0 : 0.0);
            var at = clear != default ? clear : corners.First();
            Set(badge, Canvas.LeftProperty, at.X);
            Set(badge, Canvas.TopProperty, at.Y);
        }

        // The pointer, on the card's edge toward the outline: the top where the card is below it, the bottom where it is above, and none
        // where the card, scrolling at the largest text, has had to sit over part of it.
        var placed = new Rect(x, top, cardWidth, Math.Min(want, tall));
        var tip = outlined is { } part && side != DemoCardSide.Bottom ? DemoCardPlacement.PointerFor(placed, part, side) : null;
        Set(pointer, Visual.IsVisibleProperty, tip is not null);
        if (tip is { } tipAt)
        {
            Set(pointer, Canvas.LeftProperty, tipAt.X - pointer.Width / 2);
            Set(pointer, Canvas.TopProperty, tipAt.Y - pointer.Height / 2);
        }
    }

    /// <summary>
    /// Entry 526: the part of an outline left in view by a card <paramref name="want"/> tall, whole at the bottom of the screen (the card below
    /// what is outlined) or at its top (above it), whichever leaves more of it; none where that is less than three touch heights of it, or
    /// for a control smaller than that, less than the whole of it, so a small control is never outlined in part.
    /// </summary>
    private static (Rect Ring, DemoCardSide Side)? InView(Rect ring, double want, double margin, double height, double least)
    {
        double cardTop = height - margin - want, cardBottom = margin + want;
        var above = new Rect(ring.X, ring.Y, ring.Width, Math.Max(0, Math.Min(ring.Bottom, cardTop - margin) - ring.Y));
        double fromY = Math.Max(ring.Y, cardBottom + margin);
        var below = new Rect(ring.X, fromY, ring.Width, Math.Max(0, ring.Bottom - fromY));
        var (best, side) = above.Height >= below.Height ? (above, DemoCardSide.Below) : (below, DemoCardSide.Above);
        return best.Height >= Math.Min(ring.Height, least) ? (best, side) : null;
    }

    /// <summary>
    /// Alan, 2026-12-10, answer B to entry 526's first question: on a phone held sideways, a third of the usual height, the card is slim: the
    /// step's words beside its count, End the tour and Next as an arrow, with no title and no line of its own for the buttons. The title
    /// is still what a screen reader hears. Upright again, the card is as before.
    /// </summary>
    private void Slim(bool sideways)
    {
        if (sideways == slim)
        {
            return;
        }

        slim = sideways;
        // Every part leaves the shape it was in before it joins the other, since a control has one parent.
        tall.Children.Clear();
        slimWords.Children.Clear();
        slimSide.Children.Clear();
        slimCard.Children.Clear();
        if (slim)
        {
            slimWords.Children.AddRange([says, keep]);
            slimSide.Children.AddRange([count, actions]);
            count.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(slimSide, 1);
            slimCard.Children.AddRange([slimWords, slimSide]);
            actions.Equal = false;
            // End the tour first and the arrow at the right edge, where the thumb is.
            actions.Children.Clear();
            actions.Children.AddRange([end, next]);
            cardScroll.Content = slimCard;
        }
        else
        {
            count.HorizontalAlignment = HorizontalAlignment.Stretch;
            tall.Children.AddRange([count, title, says, keep, actions]);
            actions.Equal = true;
            actions.Children.Clear();
            actions.Children.AddRange([next, end]);
            cardScroll.Content = tall;
        }

        Face();
    }

    /// <summary>Next's face: its word, or on the slim card an arrow, with Finish in words on the last step either way.</summary>
    private void Face()
    {
        bool last = at == Steps.Count - 1;
        string word = last ? DemoWords.Finish : DemoWords.Next;
        AutomationProperties.SetName(next, word);
        next.Content = slim && !last
            ? GroupLab.App.Theme.Icons.Draw(NextArrow, 18)
            : new TextBlock { Text = word, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        next.MinWidth = slim && !last ? 2 * Screens.Touch : 0;
    }

    private const string NextArrow = "M1,7 L12.2,7 L7.6,2.4 L9,1 L16,8 L9,15 L7.6,13.6 L12.2,9 L1,9 Z";

    /// <summary>
    /// How much of a large control has to stay in view beside the card: three touch heights, or two on the slim card, since a phone held
    /// sideways has about 290 points above its tab bar, and a whole page (Targets' sheet made for your optic) leaves no more beside a card.
    /// </summary>
    private double Least => (slim ? 2 : 3) * Screens.Touch;

    /// <summary>Whether the card is the slim one a phone held sideways has, for the tests.</summary>
    internal bool CardSlim => slim;

    /// <summary>Next and End the tour, for the tests: side by side, or one above the other where both cannot fit across.</summary>
    internal SideBySide Actions => actions;

    /// <summary>The card's pointer, for the headless walk.</summary>
    internal Border Pointer => pointer;

    /// <summary>The outline and its numbered badge, for the tests.</summary>
    internal Control Outline => spot;

    internal Border Badge => badge;

    /// <summary>Entry 526: the badge's number, the card's "N of M", and whether the card's words scroll, for the tour audit.</summary>
    internal TextBlock BadgeNumber => badgeText;

    internal string CountShown => count.Text ?? "";

    internal bool CardScrolls => cardScroll.Extent.Height > cardScroll.Viewport.Height + 0.5;

    /// <summary>
    /// Entry 525: whether something drawn after the step's own control paints over a point of its outline (a point in the layer), the demo's
    /// own layer left out, and names it. Worked out from the tree as it is laid out now, not asked of the renderer, whose picture of the
    /// screen is a frame behind while the layout is still settling, which is exactly when this is asked.
    /// </summary>
    private bool Covered(Point inLayer)
    {
        var over = Spotlit is { } control && TopLevel.GetTopLevel(shell) is { } top && Layer.TranslatePoint(inLayer, top) is { } point
            ? Over(top, control, point, [Layer, shell.ToastCard]) : null;
        CoveredBy = over is null ? null : string.Join(" in ", new[] { over }.Concat(over.GetVisualAncestors()).Take(4)
            .Select(v => v.GetType().Name + (AutomationProperties.GetAutomationId(v) is { Length: > 0 } id ? " " + id : "")));
        return over is not null;
    }

    /// <summary>What lies over the step's control while the demo is aside, for the walk's report.</summary>
    internal string? CoveredBy { get; private set; }

    /// <summary>
    /// The first thing, drawn after <paramref name="control"/>, that takes a tap and paints a background at <paramref name="point"/> (in
    /// <paramref name="root"/>): for each of the control's ancestors, the siblings drawn after it, by z-index and then order, are searched.
    /// </summary>
    internal static Visual? Over(Visual root, Visual control, Point point, IReadOnlyCollection<Visual> leaveOut)
    {
        for (Visual at = control; at != root && at.GetVisualParent() is { } parent; at = parent)
        {
            var siblings = parent.GetVisualChildren().Select((v, i) => (v, i)).OrderBy(p => p.v.ZIndex).ThenBy(p => p.i).Select(p => p.v).ToList();
            foreach (var later in siblings.Skip(siblings.IndexOf(at) + 1))
            {
                if (!leaveOut.Contains(later) && Painted(root, later, point, leaveOut) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static Visual? Painted(Visual root, Visual visual, Point point, IReadOnlyCollection<Visual> leaveOut)
    {
        if (!visual.IsVisible || visual.Opacity <= 0 || visual is Avalonia.Input.InputElement { IsHitTestVisible: false }
            || root.TranslatePoint(point, visual) is not { } local)
        {
            return null;
        }

        bool inside = new Rect(visual.Bounds.Size).Contains(local);
        if (visual.ClipToBounds && !inside)
        {
            return null;
        }

        // Topmost first: the last drawn of the children.
        foreach (var child in visual.GetVisualChildren().Select((v, i) => (v, i)).OrderByDescending(p => p.v.ZIndex).ThenByDescending(p => p.i))
        {
            if (!leaveOut.Contains(child.v) && Painted(root, child.v, point, leaveOut) is { } found)
            {
                return found;
            }
        }

        bool paints = visual switch
        {
            Border b => b.Background is not null,
            Panel p => p.Background is not null,
            Avalonia.Controls.Presenters.ContentPresenter c => c.Background is not null,
            Avalonia.Controls.Primitives.TemplatedControl t => t.Background is not null,
            _ => false,
        };
        return inside && paints ? visual : null;
    }

    /// <summary>The person answered a question the demo did not ask, to read their own picture: the demo ends, keeping nothing it made.</summary>
    internal void QuestionAnswered()
    {
        if (Running)
        {
            DiagnosticLog.Info("demo.answered", ("step", at + 1));
            End(keep: false);
        }
    }

    /// <summary>A value set only where it changes, so placing the card never asks for another layout of its own accord.</summary>
    private static void Set(AvaloniaObject on, AvaloniaProperty property, object value)
    {
        object? was = on.GetValue(property);
        if (was is double before && value is double after ? !(Math.Abs(before - after) < 0.5) : !Equals(was, value))
        {
            on.SetValue(property, value);
        }
    }

    /// <summary>
    /// Entry 446 section 1: the sample, made by GroupLab (<see cref="DemoSample"/>, the desktop's sheet), written into the application's own
    /// files and opened as a chosen picture is, never from the camera; then its result, waited for.
    /// </summary>
    private async Task<bool> OpenSample()
    {
        string folder = Path.Combine(PhoneAnalysis.Files, "demo");
        Directory.CreateDirectory(folder);
        sample = Path.Combine(folder, DemoSample.FileName);
        PhoneAnalysis.Library();
        string sheet = Path.Combine(PhoneAnalysis.Files, "targets", DemoSample.SheetFile);
        if (!File.Exists(sheet) || CapturePage.SharedPicture is not { } shared)
        {
            DiagnosticLog.Info("demo.sample", ("ready", false));
            return false;
        }

        if (GroupLab.Core.Gltd.Json.GltdJsonReader.ReadFile(sheet).Definition is not { } definition)
        {
            return false;
        }

        await Task.Run(() =>
        {
            var image = DemoSample.Make(definition);
            using var mat = OpenCvSharp.Mat.FromPixelData(image.Height, image.Width, OpenCvSharp.MatType.CV_8UC1, image.Pixels);
            OpenCvSharp.Cv2.ImWrite(sample, mat);
        }).ConfigureAwait(true);

        // The demo names the caliber, as the desktop's does, so no question stops it; the person's own is put back when the result shows.
        calibreBefore = null;
        if (CapturePage.Latest is { } capture)
        {
            calibreBefore = capture.TypedCalibre;
            capture.TypedCalibre = ".308 Winchester";
        }

        string path = sample;
        shared([new PhotoHandle(null, null, null, new FileInfo(path).Length, ".png", () => Task.FromResult<Stream?>(File.OpenRead(path)))]);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromSeconds(180) && Running)
        {
            if (shell.Targets.All.Any(t => !before.Contains(t)) && Find("result-plot") is not null)
            {
                RestoreCalibre();
                return true;
            }

            // A picture check before the result, where one shows, is answered as the person would to see the result.
            if (shell.GetVisualDescendants().OfType<FeedbackView>().FirstOrDefault() is { } check)
            {
                // Entry 472 section 1: found by its mark, not its words.
                check.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "feedback-use")
                    ?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            }

            await Task.Delay(200).ConfigureAwait(true);
        }

        RestoreCalibre();
        DiagnosticLog.Info("demo.sample", ("ready", false), ("seconds", (int)clock.Elapsed.TotalSeconds));
        return false;
    }

    private void RestoreCalibre()
    {
        if (calibreBefore is not null && CapturePage.Latest is { } capture)
        {
            capture.TypedCalibre = calibreBefore;
        }

        calibreBefore = null;
    }

    /// <summary>
    /// Entry 446 section 3: nothing the demo made is kept unless the person chose to keep it: its target closes with nothing asked, the
    /// sessions it saved and their pictures are removed, and so is the sample.
    /// </summary>
    internal void End(bool keep, bool finished = false)
    {
        if (!Running)
        {
            return;
        }

        Layer.IsVisible = false;
        going = false;
        card.IsVisible = false;
        Aside = false;
        Spotlit = null;
        CapturePage.Latest?.PutQuestionAway();
        RestoreCalibre();
        Phone.Settings.SaveDemoStep(finished ? 0 : at);
        DiagnosticLog.Info("demo.end", ("step", at + 1), ("kept", keep));
        var made = shell.Targets.All.Where(t => !before.Contains(t)).ToList();
        if (keep)
        {
            shell.Show(Shell.Place.Sessions);
            shell.Toast(DemoWords.KeptOnPhone);
            return;
        }

        var store = PhoneAnalysis.Store();
        foreach (var view in made)
        {
            long? id = view.SessionId;
            shell.CloseTarget(view);
            if (id is { } session)
            {
                string? picture = store.Get(session)?.ImagePath;
                store.Delete(session);
                if (picture is not null && Path.GetDirectoryName(picture) is { } folder && folder.StartsWith(PhoneAnalysis.SessionsFolder, StringComparison.Ordinal))
                {
                    try
                    {
                        Directory.Delete(folder, recursive: true);
                    }
                    catch (IOException)
                    {
                        // A picture still held open is left for the next start, which clears the sessions folder of what no session names.
                    }
                }
            }
        }

        try
        {
            if (sample is not null && File.Exists(sample))
            {
                File.Delete(sample);
            }
        }
        catch (IOException)
        {
            // Written over the next time the demo starts.
        }

        sample = null;
        shell.Show(Shell.Place.Capture);
        shell.Toast(DemoWords.Ended);
    }

    /// <summary>Entry 446 section 1: offered once, after the first run's questions, whatever the answer; Settings offers it any time.</summary>
    internal void OfferIfDue()
    {
        if (Phone.Settings.LoadDemoOffered())
        {
            return;
        }

        Phone.Settings.SaveDemoOffered();
        card.IsVisible = spot.IsVisible = badge.IsVisible = false;
        offer.IsVisible = true;
        Layer.IsVisible = true;
        Place();
    }

    private void CloseOffer()
    {
        offer.IsVisible = false;
        if (!going)
        {
            Layer.IsVisible = false;
        }
    }

    /// <summary>Entry 446 section 1: the Settings card, from the start, and from the step a tour was left at when there is one.</summary>
    internal static Control SettingsCard(Shell? shell)
    {
        int left = Phone.Settings.LoadDemoStep();
        var column = new StackPanel { Spacing = 8 };
        column.Children.Add(Screens.Primary(DemoWords.SettingsRow, () => _ = shell?.Demo.Start()).Id("settings-demo"));
        if (left > 0)
        {
            column.Children.Add(Screens.Choice(DemoWords.CarryOn(left + 1, Steps.Count), () => _ = shell?.Demo.Start(left)).Id("settings-demo-carry-on"));
        }

        column.Children.Add(Screens.Dim(DemoWords.SettingsSays));
        return Screens.Card(column);
    }
}

/// <summary>
/// Alan, 2026-12-10, answer B to entry 526's second question: two buttons side by side where both fit at their own widths, Next and End the
/// tour on the tour's card, which saves the smallest phones a line; one above the other where they do not, as at the largest text size.
/// Equal, they share the width in halves; otherwise each keeps its own width, at the right.
/// </summary>
internal sealed class SideBySide : Panel
{
    public double Spacing { get; set; } = 8;

    public bool Equal { get; set; } = true;

    /// <summary>Whether the last layout put them one above the other.</summary>
    public bool Stacked { get; private set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        var shown = Children.Where(c => c.IsVisible).ToList();
        foreach (var child in shown)
        {
            child.Measure(Size.Infinity);
        }

        double widest = shown.Count == 0 ? 0 : shown.Max(c => c.DesiredSize.Width);
        double across = Equal ? shown.Count * widest : shown.Sum(c => c.DesiredSize.Width);
        across += Math.Max(0, shown.Count - 1) * Spacing;
        Stacked = shown.Count > 1 && across > availableSize.Width;
        if (Stacked)
        {
            double height = 0;
            foreach (var child in shown)
            {
                child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
                height += child.DesiredSize.Height;
            }

            return new Size(double.IsInfinity(availableSize.Width) ? widest : availableSize.Width, height + (shown.Count - 1) * Spacing);
        }

        double tallest = shown.Count == 0 ? 0 : shown.Max(c => c.DesiredSize.Height);
        return new Size(Equal && !double.IsInfinity(availableSize.Width) ? availableSize.Width : across, tallest);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var shown = Children.Where(c => c.IsVisible).ToList();
        if (Stacked)
        {
            double y = 0;
            foreach (var child in shown)
            {
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height + Spacing;
            }

            return finalSize;
        }

        double each = shown.Count == 0 ? 0 : (finalSize.Width - (shown.Count - 1) * Spacing) / shown.Count;
        double x = Equal ? 0 : finalSize.Width - shown.Sum(c => c.DesiredSize.Width) - (shown.Count - 1) * Spacing;
        foreach (var child in shown)
        {
            double w = Equal ? each : child.DesiredSize.Width;
            child.Arrange(new Rect(Math.Max(0, x), 0, w, finalSize.Height));
            x += w + Spacing;
        }

        return finalSize;
    }
}
