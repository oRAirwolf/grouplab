using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App.Diagnostics;

namespace GroupLab.Mobile;

/// <summary>
/// The keyboard never covers what is typed, NOTES-FROM-PLANNING.md entry 328 section 1, from Unholy's TestFlight report of nightly 143:
/// "Keyboard covers the fields to enter information and I can't confirm data entry." On Capture's caliber sheet the number pad covered the
/// distance field, the sheet did not move, and the iPhone's decimal pad has no return key, so nothing closed it or confirmed the entry.
/// <para>
/// One place for every screen: while the keyboard is up, the Shell gives up the height it covers, so a sheet pinned to the bottom rises
/// above it and a page scrolls in what is left; the focused field and the button that confirms it are brought into view; a bar sits on
/// the keyboard with Next, to the following field, or Done on the last, which closes it; and a tap outside any field closes it too. The
/// keyboard's top edge is read from the system's input pane in the window's own coordinates, so a window the system has already shrunk
/// for the keyboard gives up nothing more.
/// </para>
/// <para>
/// Entry 350, from a friend's TestFlight reports of build 150 on the Targets screen: the bar was left floating over the screen after the
/// keyboard had gone, and Done did nothing; and the number pad stayed up with no bar, so nothing closed it. Both came from trusting the
/// system's keyboard events to arrive, and in order. So nothing here waits on them any more: a tap outside a field closes the keyboard
/// whenever a field has the focus; Done always takes the focus away, asks the system to end editing, and puts everything back; the bar is
/// shown only while a field has the focus, and takes itself away when none has; and when a field takes the focus with the keyboard
/// already up, the pane's own state raises the bar.
/// </para>
/// </summary>
internal sealed class KeyboardRoom
{
    /// <summary>The bar's height, a thumb's reach as every other control here.</summary>
    internal const double BarHeight = 48;

    private readonly Shell shell;
    // Entry 363, issue 19: Next never takes the focus. A real press on it moved the focus from the field to the button, the bar closed with
    // the keyboard as a field lost the focus, and the click never came: Next did nothing, or closed the keyboard as Done does.
    private readonly Button next = new Button { MinHeight = 40, MinWidth = 88, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Focusable = false, IsTabStop = false }.Id("keyboard-next");
    private readonly Border bar;
    private IInputPane? pane;
    private bool barShown;

    /// <summary>A press outside any field while one was being typed in, waiting for its release (entry 353).</summary>
    private bool pressedOutside;

    /// <summary>
    /// Entry 353: a finger is down. Nothing that moves the page happens until it is up, or the button under it never sees its click: the
    /// focus leaving a field as a button is pressed, and the system saying the keyboard went, both wait for the release.
    /// </summary>
    private bool down;

    /// <summary>The system said the keyboard went while a finger was down; done at the release.</summary>
    private bool closedWhileDown;
    private readonly DispatcherTimer watch = new() { Interval = TimeSpan.FromMilliseconds(400) };

    /// <summary>The field a press is putting the focus into, whose hold is off until that press is released (entry 447 section 3).</summary>
    private TextBox? holdOff;

    /// <summary>The box and every part inside it whose hold <see cref="HoldOffForAFocusingPress"/> turned off (entry 523 section 1).</summary>
    private readonly List<InputElement> heldOff = [];

    /// <summary>
    /// Asks the system itself to put the keyboard away, where taking the focus alone may not: the iOS head sets it to end editing in every
    /// window (entry 350). Null elsewhere.
    /// </summary>
    internal static Action? HideSystemKeyboard { get; set; }

    private KeyboardRoom(Shell shell)
    {
        this.shell = shell;
        next.Classes.Add(PhoneStyles.Primary);
        next.Click += (_, _) => Advance();
        bar = new Border
        {
            Height = BarHeight,
            Padding = new Thickness(12, 4),
            Child = next,
            Classes = { PhoneStyles.Card },
            CornerRadius = new CornerRadius(0),
        }.Id("keyboard-bar");
        shell.AddHandler(InputElement.GotFocusEvent, (_, e) =>
        {
            // Entry 514 section 2: while a field has the focus the watch runs, so a bar taken away while it still has it comes back.
            watch.IsEnabled = true;
            if ((e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<TextBox>().FirstOrDefault() is { } box)
            {
                MenuLetsThePressThrough(box);
            }

            Dispatcher.UIThread.Post(Follow, DispatcherPriority.Background);
        }, RoutingStrategies.Bubble, handledEventsToo: true);
        shell.AddHandler(InputElement.LostFocusEvent, (_, _) => Dispatcher.UIThread.Post(Check, DispatcherPriority.Background), RoutingStrategies.Bubble, handledEventsToo: true);
        watch.Tick += (_, _) => Check();
        shell.AttachedToVisualTree += (_, _) => Listen();
        shell.DetachedFromVisualTree += (_, _) => Forget();
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 523 section 1, the iOS real-tap flake on Targets' keyboard Next (ios app run 44906341195, first
    /// attempt): a press on the distance box that lasted long enough to count as holding it opened the box's own Cut, Copy and Paste menu,
    /// whose layer lies over the whole window and takes the next press only to close the menu. Next, on the keyboard's bar, was under that
    /// layer: a press on it closed the menu and did nothing else, and the focus stayed where it was. A person holding a field to paste and
    /// then pressing Next met the same. The system's own menu on an iPhone or an Android phone closes on a press elsewhere and lets that
    /// press do its job, so this one does too: the press that closes the menu goes on to whatever lies under it. Each menu is changed once,
    /// and says in the log when it opens and on which field.
    /// </summary>
    internal static void MenuLetsThePressThrough(TextBox box)
    {
        if (box.ContextFlyout is PopupFlyoutBase menu && !menu.OverlayDismissEventPassThrough)
        {
            menu.OverlayDismissEventPassThrough = true;
            menu.Opened += (_, _) => DiagnosticLog.Info("keyboard.menu", ("opened", "on a field"),
                ("field", (menu.Target is { } on ? Avalonia.Automation.AutomationProperties.GetAutomationId(on) : null) ?? "unnamed"));
        }
    }

    /// <summary>
    /// Whether a press on the window's light dismiss layer goes on to what lies under it: every pop-up open over the window lets the press
    /// that closes it through (<see cref="MenuLetsThePressThrough"/>), and at least one is open. False where it cannot be told.
    /// </summary>
    internal static bool PressGoesThroughTheMenus(TopLevel top)
    {
        var mine = OpenPopups.Where(p => p.IsOpen && (p.PlacementTarget ?? p.Parent as Visual) is { } at && TopLevel.GetTopLevel(at) == top).ToList();
        return mine.Count > 0 && mine.All(p => !p.IsLightDismissEnabled || p.OverlayDismissEventPassThrough);
    }

    /// <summary>Every pop-up open now, in any window, once <see cref="TrackPopups"/> has run (entry 523 section 1).</summary>
    private static readonly HashSet<Popup> OpenPopups = [];

    private static bool trackingPopups;

    /// <summary>
    /// Starts keeping <see cref="OpenPopups"/>, for the scripted taps' check only (<see cref="PressGoesThroughTheMenus"/>): a scripted run
    /// starts it, never the application. Apple's review of build 258 (1.0.258, 7 December, Guideline 2.1(a)) found GroupLab closing at once
    /// on launch on a real iPhone or iPad, while the simulator's self-test passed; the one change made to every launch in that build was
    /// this class handler on every pop-up's IsOpen, started from the keyboard room's constructor. A real device runs code compiled ahead
    /// of time and the simulator runs the interpreter, so the self-test could not see it. Nothing a person does needs the list.
    /// </summary>
    internal static void TrackPopups()
    {
        if (trackingPopups)
        {
            return;
        }

        trackingPopups = true;
        Popup.IsOpenProperty.Changed.AddClassHandler<Popup>((popup, e) =>
        {
            if (popup.IsOpen)
            {
                OpenPopups.Add(popup);
            }
            else
            {
                OpenPopups.Remove(popup);
            }
        });
    }

    /// <summary>The keyboard handling for a Shell, made once.</summary>
    public static KeyboardRoom For(Shell shell) => new(shell);

    /// <summary>The keyboard's top edge in the window's coordinates while it is up, or null when it is down.</summary>
    internal double? KeyboardTop { get; private set; }

    /// <summary>The bar on the keyboard, for the tests.</summary>
    internal Border Bar => bar;

    /// <summary>What the bar's button says: Next where another field follows, Done on the last.</summary>
    internal string BarWords => next.Content as string ?? "";

    private TopLevel? level;

    private void Listen()
    {
        // Entry 353: the finger is followed at the window, not the Shell, because a pop-up such as the caliber box's list of suggestions
        // sits above the Shell and a press on it never passed through the Shell's handlers.
        level = TopLevel.GetTopLevel(shell);
        level?.AddHandler(InputElement.PointerPressedEvent, OutsidePressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        level?.AddHandler(InputElement.PointerReleasedEvent, OutsideReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        pane = level?.InputPane;
        if (pane is not null)
        {
            pane.StateChanged += PaneChanged;
        }
    }

    private void Forget()
    {
        level?.RemoveHandler(InputElement.PointerPressedEvent, OutsidePressed);
        level?.RemoveHandler(InputElement.PointerReleasedEvent, OutsideReleased);
        level = null;
        if (pane is not null)
        {
            pane.StateChanged -= PaneChanged;
            pane = null;
        }
    }

    private void PaneChanged(object? sender, InputPaneStateEventArgs e) => PaneSaid(e.NewState, e.EndRect);

    /// <summary>
    /// What the system's input pane says, and where the keyboard will end; the tests call this directly. Entry 514 section 2, the iOS
    /// real-tap flake (run 44891904639): seven seconds after the first keyboard came up on Targets, with the field still focused and no
    /// tap from anybody, this room put the keyboard down and took the bar away, and nothing raised it again, so every Next after it found
    /// no bar. A pane that says Open with no rectangle, which UIKit's frame changes can give, was taken for closed. Now an Open with no
    /// rectangle takes the pane's own, or changes nothing.
    /// </summary>
    internal void PaneSaid(InputPaneState state, Rect end)
    {
        if (state == InputPaneState.Open)
        {
            Rect? at = end is { Width: > 0, Height: > 0 } ? end : Pane is { Occluded: { Width: > 0, Height: > 0 } occluded } ? occluded : null;
            if (at is { } rect)
            {
                closedWhileDown = false;
                Opened(rect.Y);
            }
            else
            {
                DiagnosticLog.Info("keyboard.pane", ("said", "open with no rectangle"), ("kept", KeyboardTop is not null));
            }
        }
        else if (down)
        {
            closedWhileDown = true;
        }
        else
        {
            Closed("the system said it closed");
        }
    }

    /// <summary>The system's input pane as it stands: its state and what it covers, or null with none. The tests set it.</summary>
    internal (InputPaneState State, Rect Occluded)? PaneForTests { get; set; }

    private (InputPaneState State, Rect Occluded)? Pane => PaneForTests ?? (pane is null ? null : (pane.State, pane.OccludedRect));

    /// <summary>The keyboard is up with its top edge at <paramref name="top"/> in the window's coordinates; the tests call this directly.</summary>
    internal void Opened(double top)
    {
        var level = TopLevel.GetTopLevel(shell);
        double height = level?.Bounds.Height ?? shell.Bounds.Height;
        double covered = Math.Max(0, height - top);
        KeyboardTop = top;
        // The safe area at the bottom is under the keyboard too, so it is not given up twice; the bar sits on top of what is left.
        double give = covered <= 0 ? 0 : Math.Max(0, covered - shell.Padding.Bottom) + BarHeight;
        shell.Margin = new Thickness(0, 0, 0, give);
        shell.KeyboardUp(covered > 0);
        ShowBar(level, top, covered > 0);
        DiagnosticLog.Info("keyboard.open", ("covered", Math.Round(covered)));
        Dispatcher.UIThread.Post(Follow, DispatcherPriority.Background);
    }

    /// <summary>
    /// The keyboard is down: everything back as it was, whatever this room believed before (entry 350). <paramref name="why"/> goes in
    /// the log, so a bar that went is never again a mystery (entry 514 section 2). While a field keeps the focus the watch stays on, and
    /// raises the bar again if the system says the keyboard is still up.
    /// </summary>
    internal void Closed(string why = "")
    {
        bool was = KeyboardTop is not null || barShown;
        if (!was)
        {
            // Entry 353: nothing was raised, so nothing is put back; the layout is left alone.
            return;
        }

        KeyboardTop = null;
        shell.Margin = default;
        shell.KeyboardUp(false);
        ShowBar(null, 0, false);
        watch.IsEnabled = Typing;
        if (was)
        {
            DiagnosticLog.Info("keyboard.closed", ("why", why), ("focused", Typing));
        }
    }

    /// <summary>Whether a field on this Shell has the focus, which is when the keyboard belongs up.</summary>
    private bool Typing => Focused is { } f && (f is TextBox || f.GetVisualAncestors().Any(v => v is TextBox));

    /// <summary>
    /// Entry 350: the bar and the room given up stay only while a field has the focus and the system has not said the keyboard is down.
    /// </summary>
    internal void Check()
    {
        if (down)
        {
            return;
        }

        if (KeyboardTop is null && !barShown)
        {
            // Entry 514 section 2: a field still has the focus and the system says the keyboard is up, so the bar comes back.
            if (Typing && Pane is { State: InputPaneState.Open, Occluded: { Width: > 0, Height: > 0 } shown })
            {
                DiagnosticLog.Info("keyboard.again");
                Opened(shown.Y);
            }
            else if (!Typing)
            {
                watch.IsEnabled = false;
            }

            return;
        }

        if (!Typing)
        {
            Closed("no field has the focus");
        }
        else if (Pane is { State: InputPaneState.Closed })
        {
            Closed("the system's keyboard is down");
        }
    }

    private void ShowBar(TopLevel? level, double top, bool show)
    {
        var layer = OverlayLayer.GetOverlayLayer(shell);
        if (layer is null)
        {
            if (!show && barShown && bar.GetVisualParent() is Panel holder)
            {
                holder.Children.Remove(bar);
                barShown = false;
            }

            watch.IsEnabled = barShown;
            return;
        }

        if (show && level is not null)
        {
            bar.Width = level.Bounds.Width;
            Canvas.SetLeft(bar, 0);
            Canvas.SetTop(bar, top - BarHeight);
            if (!barShown)
            {
                layer.Children.Add(bar);
                barShown = true;
            }

            Words();
        }
        else if (barShown)
        {
            // Taken from whatever holds it, so a bar is never left behind where the layer has changed (entry 350).
            (bar.GetVisualParent() as Panel ?? layer).Children.Remove(bar);
            barShown = false;
        }

        watch.IsEnabled = barShown;
    }

    private Control? Focused => TopLevel.GetTopLevel(shell)?.FocusManager?.GetFocusedElement() as Control;

    /// <summary>The field after the focused one, where it is a field on the same screen.</summary>
    private static TextBox? Following(Control from)
    {
        var holder = from.GetVisualAncestors().OfType<Control>().FirstOrDefault(v => v is ScrollViewer || (v is Border border && border.Classes.Contains(PhoneStyles.Card)));
        if (holder is null)
        {
            return null;
        }

        // The fields on the same sheet or page in reading order, row by row and left to right in a row; the one after this one. Two
        // fields side by side are one row even where a longer label above one pushes its box a little lower.
        var placed = holder.GetVisualDescendants().OfType<TextBox>()
            .Where(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled && b.TranslatePoint(default, holder) is not null)
            .Select(b => (Box: b, At: b.TranslatePoint(default, holder)!.Value))
            .OrderBy(b => b.At.Y).ToList();
        var rows = new List<List<(TextBox Box, Point At)>>();
        foreach (var each in placed)
        {
            if (rows.Count > 0 && each.At.Y - rows[^1][0].At.Y < rows[^1][0].Box.Bounds.Height)
            {
                rows[^1].Add(each);
            }
            else
            {
                rows.Add([each]);
            }
        }

        var fields = rows.SelectMany(r => r.OrderBy(b => b.At.X)).Select(b => b.Box).ToList();
        int at = fields.IndexOf(from as TextBox ?? from.GetVisualAncestors().OfType<TextBox>().FirstOrDefault()!);
        return at >= 0 && at + 1 < fields.Count ? fields[at + 1] : null;
    }

    private void Words() => next.Content = Focused is { } field && Following(field) is not null ? "Next" : "Done";

    /// <summary>Next to the following field, or Done: the field keeps what was typed and the keyboard closes.</summary>
    internal void Advance()
    {
        if (Focused is { } field && Following(field) is { } box)
        {
            bool moved = box.Focus(NavigationMethod.Tab);
            // Entry 432: on the simulator the first Next after a tap into a field was sometimes delivered and did nothing; each step of it
            // is said in the log (with the press and release below), so the next time shows where it stops.
            DiagnosticLog.Info("keyboard.next", ("to", Avalonia.Automation.AutomationProperties.GetAutomationId(box) ?? box.Name ?? "field"), ("moved", moved));
            return;
        }

        CloseKeyboard();
    }

    /// <summary>Takes the focus off the field, which on iOS and Android puts the keyboard away.</summary>
    internal void CloseKeyboard()
    {
        TopLevel.GetTopLevel(shell)?.FocusManager?.Focus(null);
        HideSystemKeyboard?.Invoke();
        Closed("done, or a tap outside the field");
    }

    private void OutsidePressed(object? sender, PointerPressedEventArgs e)
    {
        down = true;
        HoldOffForAFocusingPress(e);
        // Entry 350: a field with the focus is enough; the keyboard may be up without the system having said so.
        if ((KeyboardTop is null && !barShown && !Typing) || e.Source is not Visual source)
        {
            return;
        }

        if (source == bar || source.GetVisualAncestors().Contains(bar))
        {
            DiagnosticLog.Info("keyboard.bar", ("pointer", "pressed"), ("on", source.GetType().Name));
        }

        // A field, the bar on the keyboard, or anything not on the Shell itself, such as a pop-up's list of suggestions, keeps the keyboard.
        if (source is TextBox || source.GetVisualAncestors().Any(v => v is TextBox) || source == bar || source.GetVisualAncestors().Contains(bar)
            || !source.GetVisualAncestors().Contains(shell))
        {
            return;
        }

        // Entry 353, Fenix's report of build 157: closing here, on the press, gave the keyboard's room back between the finger going down
        // and coming up, so the page moved under it and the button it was on never saw its click: Continue, Done, Take a picture, a
        // suggested caliber. The keyboard is closed once the finger is up and whatever it pressed has done its work.
        pressedOutside = true;
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 447 section 3, the iOS self-test's lost first Next. A press that puts the focus in a field raises the
    /// keyboard, and the first time it comes up the screen's thread is held while it does; the press's release is then handled late, after
    /// the wait that decides a finger is being held has run out, so the field took the tap for a hold: it opened its Cut, Copy and Paste
    /// menu, which closes at the next tap anywhere and takes that tap with it, and the next tap was Next. The press that first puts the focus
    /// in a field is a tap to place the caret and bring up the keyboard, so the field's hold is off while that press is down and comes back
    /// once its release has been handled; a long press on a field that already has the focus opens its menu as before.
    /// <para>
    /// Entry 523 section 1: that was not enough, and the menu still opened over Next in ios app run 44906341195. Whether a held finger is a
    /// hold is asked of the part that has the finger, the box's text presenter that the box hands the press to, never of the box, and the
    /// setting is not passed down from the box to its parts. So it is turned off on the box and on every part inside it.
    /// </para>
    /// </summary>
    private void HoldOffForAFocusingPress(PointerPressedEventArgs e)
    {
        HoldBackOn();
        if (e.Source is Visual source && (source as TextBox ?? source.GetVisualAncestors().OfType<TextBox>().FirstOrDefault()) is { IsFocused: false } field
            && field.GetValue(InputElement.IsHoldingEnabledProperty))
        {
            foreach (var part in new[] { (InputElement)field }.Concat(field.GetVisualDescendants().OfType<InputElement>()))
            {
                if (part.GetValue(InputElement.IsHoldingEnabledProperty))
                {
                    part.SetValue(InputElement.IsHoldingEnabledProperty, false);
                    heldOff.Add(part);
                }
            }

            holdOff = field;
        }
    }

    private void HoldBackOn()
    {
        foreach (var part in heldOff)
        {
            part.ClearValue(InputElement.IsHoldingEnabledProperty);
        }

        heldOff.Clear();
        holdOff = null;
    }

    private void OutsideReleased(object? sender, PointerReleasedEventArgs e)
    {
        // After the release has been handled, so no wait for a hold still running can find the hold back on.
        var off = holdOff;
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(holdOff, off))
            {
                HoldBackOn();
            }
        }, DispatcherPriority.Background);
        if (barShown && e.Source is Visual released && (released == bar || released.GetVisualAncestors().Contains(bar)))
        {
            DiagnosticLog.Info("keyboard.bar", ("pointer", "released"), ("on", released.GetType().Name), ("pressed", next.IsPressed));
        }

        down = false;
        bool close = pressedOutside;
        bool closed = closedWhileDown;
        pressedOutside = closedWhileDown = false;

        // After the click this release raises has been handled: whatever was tapped has done its work before the page moves.
        Dispatcher.UIThread.Post(() =>
        {
            if (close)
            {
                CloseKeyboard();
            }
            else if (closed)
            {
                Closed("the system said it closed while a finger was down");
            }
            else
            {
                Check();
            }
        }, DispatcherPriority.Background);
    }

    /// <summary>
    /// The focused field in view, and on the last field of a sheet or page the button that confirms it with it: the first primary button
    /// after it, so "Continue" or "Keep this distance" is never left under the keyboard.
    /// </summary>
    internal void Follow()
    {
        // Entry 350: the keyboard already up when a field takes the focus, and no event to say so; the pane's own state raises the bar.
        if (KeyboardTop is null && Typing && Pane is { State: InputPaneState.Open, Occluded: { Height: > 0 } shown })
        {
            Opened(shown.Y);
            return;
        }

        if (KeyboardTop is null || Focused is not { } field || field is not TextBox && !field.GetVisualAncestors().Any(v => v is TextBox))
        {
            return;
        }

        if (field is not TextBox)
        {
            field = field.GetVisualAncestors().OfType<TextBox>().First();
        }

        Words();
        var area = new Rect(field.Bounds.Size);
        // With another field after this one, Next is the way on; the confirming button joins the field on the last one, where it is Done.
        if (Following(field) is null && Confirm(field) is { } button && button.TranslatePoint(default, field) is { } at)
        {
            area = area.Union(new Rect(at, button.Bounds.Size));
        }

        field.BringIntoView(area);
    }

    /// <summary>The first primary button that comes after the field on its sheet or page.</summary>
    internal static Button? Confirm(Control field)
    {
        var holder = field.GetVisualAncestors().OfType<Control>().FirstOrDefault(v => v is ScrollViewer || (v is Border border && border.Classes.Contains(PhoneStyles.Card)));
        if (holder is null || field.TranslatePoint(default, holder) is not { } fieldAt)
        {
            return null;
        }

        return holder.GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsEffectivelyVisible && b.Classes.Contains(PhoneStyles.Primary))
            .Select(b => (Button: b, At: b.TranslatePoint(default, holder)))
            .Where(b => b.At is { } p && p.Y > fieldAt.Y)
            .OrderBy(b => b.At!.Value.Y)
            .Select(b => b.Button)
            .FirstOrDefault();
    }
}
