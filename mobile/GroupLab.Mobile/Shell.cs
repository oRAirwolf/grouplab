using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input.TextInput;
using Avalonia.Layout;
using Avalonia.Media;
using Button = Avalonia.Controls.Button;
using GroupLab.App;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Publication;
using RadioButton = Avalonia.Controls.RadioButton;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 219 item A3: the application's frame. Three places along the bottom, where a thumb reaches them on a phone
/// and on the Fold 7 either way up: Capture, Sessions, Targets (entry 243 section 3.4) and Settings. The first run questions come before any of them, until each open one
/// is answered. Back from Sessions or Settings returns to Capture; Back from Capture leaves, as Android expects.
/// </summary>
public sealed class Shell : UserControl
{
    /// <summary>The places, in the order they sit along the bottom.</summary>
    internal enum Place
    {
        Capture,
        Sessions,

        // Entry 259 screen 5: Ballistics is its own place, between Sessions and Targets.
        Ballistics,
        Targets,
        Settings,
    }

    /// <summary>Whether the project takes targets from the application: the build's limits.json, as on the desktop.</summary>
    internal static bool TargetsOpen => ReceiverTerms.Current.AppOpen;

    /// <summary>Whether the project takes error reports: the build's limits.json, as on the desktop.</summary>
    internal static bool ErrorsOpen => ReceiverTerms.Current.ErrorReportsOpen;

    /// <summary>Whether the project takes hardware survey reports: the build's limits.json, as on the desktop.</summary>
    internal static bool SurveyOpen => ReceiverTerms.Current.SurveyOpen;

    private readonly ContentControl page = new();
    private readonly Dictionary<Place, Button> tabs = [];
    private readonly NavBar bar = new();
    /// <summary>
    /// The page above and the bar along the bottom beneath it. Entry 447 section 2: the page comes first among the frame's children, so
    /// TalkBack and VoiceOver read a screen before the five places, as they do in the phone's own applications.
    /// </summary>
    private readonly Grid frame = new() { RowDefinitions = new RowDefinitions("*,Auto") };

    /// <summary>Entry 273: the note that says what a tap on a number switched, at the bottom, for a few seconds.</summary>
    private readonly TextBlock toastWords = new() { TextWrapping = TextWrapping.Wrap };

    private readonly Border toast;

    /// <summary>The passing note at the bottom, which the guided demo does not count as covering its step (entry 526).</summary>
    internal Control ToastCard => toast;


    /// <summary>A note that stays until it is closed, along the top: an update downloaded, or the one just installed (entry 288).</summary>
    private readonly Border notice = new() { IsVisible = false, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(16, 12, 16, 0), Classes = { PhoneStyles.Card } };

    /// <summary>Entry 273: the units changed by a tap on a number; every page showing figures shows them again.</summary>
    internal static event Action? UnitsChanged;

    /// <summary>Entry 294: Settings changed a unit, so every open screen shows its figures again.</summary>
    internal static void Units() => UnitsChanged?.Invoke();

    /// <summary>Entry 446: the guided demo on the phone's own screens.</summary>
    internal PhoneDemo Demo { get; }

    /// <summary>The capture page is kept, so going to Settings and back does not lose a result on screen.</summary>
    private CapturePage? capture;

    internal Place Showing { get; private set; } = Place.Capture;

    /// <summary>The one shell, for the capture screen to hide the bar along the bottom while the camera fills the screen (entry 260).</summary>
    internal static Shell? Current { get; private set; }

    private readonly Border nav;

    /// <summary>
    /// Entry 290 section 6: on iOS the bar along the bottom reaches the screen's bottom edge, under the home indicator, as every iPhone
    /// application's does; the page's own color was left in a strip beneath it. The iOS head sets this before the Shell is made. Android
    /// keeps its bar above the gesture strip, as it was.
    /// </summary>
    internal static bool BarToBottomEdge { get; set; }

    /// <summary>
    /// Entry 290 section 6: on iOS a page that changes its layout on a wide screen reads the whole screen's width, as iOS's own size classes
    /// do, not the width left inside the safe area. An iPhone on its side pads 62 points each side for the camera's island, which left a Pro
    /// Max 832 wide inside, just under <see cref="ResultView.ExpandedWidth"/>, where an Android phone of its size shows the result's sheet and
    /// numbers side by side. The iOS head sets this; Android keeps the width inside its insets, as it was.
    /// </summary>
    internal static bool WideByScreen { get; set; }

    /// <summary>The width a page's wide layout is judged by: its own, and on iOS the safe area beside it as well.</summary>
    internal static double Across(double width) =>
        width + (WideByScreen && Current is { } shell ? shell.Padding.Left + shell.Padding.Right : 0);

    public Shell()
    {
        Current = this;
        // Alan's queue of 2026-12-13 item 3: the first frame drawn is logged once, so the iPhone's launch check can see how long a start took
        // to show anything (a phone's system closes an app that shows nothing for about 20 seconds, which a simulator never does).
        AttachedToVisualTree += FirstFrame;
        // Error report 70: a phone cannot select a line of text, so what a person may need to quote has a Copy beside it, which writes here.
        GroupLab.Core.Updates.TheOutsideWorld.WritesTheClipboard ??= Screens.WriteClipboard;
        Keyboard = KeyboardRoom.For(this);
        foreach (var place in Enum.GetValues<Place>())
        {
            // Entry 246, look B: each place an icon over its name; the current one's icon sits in an amber pill. Entry 413: at text sizes
            // where a name would not fit its fifth of the bar, the icons alone, larger (NavBar).
            var icon = GroupLab.App.Theme.Icons.Draw(Icon(place), NavBar.NamedIcon);
            var name = new TextBlock { Text = place.ToString(), HorizontalAlignment = HorizontalAlignment.Center, Classes = { PhoneStyles.NavLabel } }; // one line on purpose: a tab's one-word name
            var tab = new Button
            {
                Content = new StackPanel
                {
                    Spacing = 2,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Children = { new Border { Child = icon, Classes = { PhoneStyles.NavPill } }, name },
                },
                MinHeight = 56,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Classes = { PhoneStyles.NavItem },
            };
            tab.Id("tab-" + place.ToString().ToLowerInvariant());
            tab.Click += (_, _) => Show(place);
            tabs[place] = tab;
            bar.Add(tab, icon, name);
        }

        nav = new Border { Child = bar, Classes = { PhoneStyles.Nav } };
        Grid.SetRow(nav, 1);
        toast = new Border
        {
            Child = toastWords,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(16, 0, 16, 20),
            Classes = { PhoneStyles.Card },
        };
        // Entry 446: the guided demo's outline and card, over the page and under nothing.
        Demo = new PhoneDemo(this);
        frame.Children.Add(new Grid { Children = { page, toast, notice, Demo.Layer } });
        frame.Children.Add(nav);

        // Entry 273: tap a number to switch units, the same setting everywhere, remembered.
        UnitTap.Current = () => Phone.Settings.LoadUnits();
        // Entry 280 section 1: a tap switches the number tapped and is remembered for its figure.
        UnitTap.Remembered = key => Phone.Settings.LoadFigureUnit(key);
        UnitTap.Tapped = (key, symbol, kind) =>
        {
            if (key is not null)
            {
                Phone.Settings.SaveFigureUnit(key, symbol);
            }

            Phone.Settings.SaveUnitTapped();
            DiagnosticLog.Info("units.tap", ("kind", kind.ToString()), ("to", symbol), ("remembered", key is not null));
            Toast((key is null ? "This number" : key[..key.LastIndexOf('|')]) + " now in " + symbol + (key is null ? "" : " · remembered"));
        };
        UnitTap.Apply = (units, kind) =>
        {
            Phone.Settings.SaveUnits(units);
            Phone.Settings.SaveUnitTapped();
            DiagnosticLog.Info("units.tap", ("kind", kind.ToString()), ("linear", units.Linear.ToString()), ("angular", units.Angular.ToString()), ("distance", units.Distance.ToString()));
            UnitsChanged?.Invoke();
            Toast(GroupLab.Core.Marking.UnitSwitch.Said(units, kind) + " · remembered");
        };
        AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.BackRequested += (_, e) => e.Handled = Back();
            }
        };

        Begin();
    }

    /// <summary>
    /// Entry 505 section 1: on an iOS version below 26, the warning first, until it is accepted on this version; then the first run's
    /// questions where they are still open, and then Capture.
    /// </summary>
    private void Begin()
    {
        string? ios = Phone.Platform.IosVersion;
        if (UnsupportedIos.Due(ios, Phone.Settings.LoadUnsupportedOsAccepted()))
        {
            Content = new UnsupportedIosView(ios!, () =>
            {
                Phone.Settings.SaveUnsupportedOsAccepted(ios!.Trim());
                Questions();
            });
            return;
        }

        Questions();
    }

    /// <summary>The first run's questions where they are still open, and then Capture.</summary>
    private void Questions()
    {
        if (FirstRunView.Due(Phone.Settings))
        {
            Content = new FirstRunView(Phone.Settings, () =>
            {
                Content = frame;
                Show(Place.Capture);
                Demo.OfferIfDue();
            });
        }
        else
        {
            Content = frame;
            Show(Place.Capture);
        }
    }

    /// <summary>
    /// Entry 315 section 1: every page made again from the settings as they are now, as at a start, with the camera closed; GroupLab Dev's
    /// reset to a clean state uses it after taking away the settings and the sessions.
    /// </summary>
    internal void Restart()
    {
        Demo.End(keep: false);
        capture?.CloseCamera();
        capture = null;
        Targets.Clear();
        WorkInProgress.HiddenUnsaved = 0;
        BackOverride = null;
        Begin();
    }

    /// <summary>
    /// Entry 236: a new window (an Android activity) takes the one application view from the window that held it, so what the person was
    /// doing moves with it. Crash reports 9 and 10: the old window still held layout queued for the view's pieces, some queued by the
    /// letting go itself as their styles came off, and when it ran after the move it found them in the new window and stopped with
    /// "InvalidateArrange on wrong LayoutManager". The old window runs that queue once the view is out of it, which drops every piece no
    /// longer its own, before any other window can take the view.
    /// </summary>
    internal static void LetGo(Control view)
    {
        var before = TopLevel.GetTopLevel(view);
        switch (view.Parent)
        {
            case Avalonia.Controls.Presenters.ContentPresenter presenter:
                presenter.Content = null;
                break;
            case ContentControl holder:
                holder.Content = null;
                break;
        }

        before?.UpdateLayout();
    }

    /// <summary>
    /// Concept A, several targets open at once (Alan, 2026-10-07): every target opened on Capture or from Sessions, each keeping its own
    /// screen and its unsaved marks until it is closed. The name at the top of a target's screen opens the list (<see cref="OpenTargetsSheet"/>).
    /// </summary>
    internal OpenTargets<ResultView> Targets { get; } = new();

    /// <summary>A target opened in <paramref name="home"/>, the place it is shown in when it is switched to.</summary>
    internal void OpenTarget(ResultView view, Place home)
    {
        bool known = Targets.Contains(view);
        view.Home = home;
        foreach (var closed in Targets.Opened(view))
        {
            capture?.Closed(closed);
            Toast(OpenTargetWords.MadeRoom(closed));
        }

        if (!known)
        {
            // A target's marks change only while it is on screen, so they are counted again each time it leaves the screen.
            view.DetachedFromVisualTree += (_, _) => Recount();
        }

        Recount();
        DiagnosticLog.Info("targets.open", ("open", Targets.Count), ("place", home.ToString()));
    }

    /// <summary>An open target shown, in the place it was opened in, as it was left.</summary>
    internal void SwitchTo(ResultView view)
    {
        if (!Targets.SwitchTo(view))
        {
            return;
        }

        var from = Showing;
        Show(view.Home);
        switchedFrom = from == view.Home ? null : from;
        switch (page.Content)
        {
            case CapturePage onCapture:
                onCapture.ShowOpen(view);
                break;
            case SessionsPage onSessions:
                onSessions.ShowOpen(view);
                break;
        }

        Recount();
        DiagnosticLog.Info("targets.switch", ("open", Targets.Count));
    }

    /// <summary>
    /// A target closed, after asking where it had marks not saved. Where it was the one on screen, the next open one is shown, or the start
    /// of its place where none is left.
    /// </summary>
    internal void CloseTarget(ResultView view)
    {
        bool showing = ReferenceEquals(Targets.Current, view);
        bool unsaved = OpenTargetWords.AsksBeforeClosing(view);
        var next = Targets.Close(view);
        capture?.Closed(view);
        Recount();
        DiagnosticLog.Info("targets.close", ("open", Targets.Count), ("unsaved", unsaved));
        if (!showing)
        {
            return;
        }

        if (next is not null)
        {
            SwitchTo(next);
        }
        else if (view.Home == Place.Capture)
        {
            AnotherTarget();
        }
        else
        {
            Show(view.Home);
        }
    }

    /// <summary>The start of Capture, for another target, with those open kept.</summary>
    internal void AnotherTarget()
    {
        Show(Place.Capture);
        capture?.ShowStart();
    }

    /// <summary>The open targets with marks not saved, for the updater, which never installs over them (entry 288).</summary>
    private void Recount() => WorkInProgress.HiddenUnsaved = Targets.Unsaved;

    /// <summary>Entry 259 screen 5: Ballistics with a result's group carried in, for its hit chance.</summary>
    internal void ShowBallistics(GroupLab.Core.Marking.MarkingState state, bool zeroOffset = false, string? open = null)
    {
        Show(Place.Ballistics);
        page.Content = new BallisticsPage(state, zeroOffset, open);
    }

    /// <summary>
    /// Entry 482 section 2 (question 112, 2A): Settings' "Rifles and loads" row opens Ballistics at the rifle form, with "‹ Settings" back
    /// to the Settings list. A link, not a page: Ballistics stays the one place rifles, barrels and loads are added, renamed and deleted.
    /// </summary>
    internal void ShowRiflesAndLoads()
    {
        Show(Place.Ballistics);
        page.Content = new BallisticsPage(openForm: "rifle", backToSettings: () => Show(Place.Settings));
    }

    /// <summary>Entry 463: the Sync page under Settings, and back to Settings.</summary>
    internal void ShowSync()
    {
        Show(Place.Settings);
        page.Content = new SyncPage(() => ShowSettings(GroupLab.App.SettingsCategory.Data));
    }

    /// <summary>Entry 468 section 1: Settings open at <paramref name="category"/>'s page, as coming back from a page under it does.</summary>
    internal void ShowSettings(GroupLab.App.SettingsCategory category) => Show(Place.Settings, category);

    /// <summary>Entry 273: the printer check, under Settings, and back to Settings when it is done or skipped.</summary>
    internal void ShowPrinterCheck(string? name = null)
    {
        Show(Place.Settings);
        page.Content = new PrinterCheckPage(() => ShowSettings(GroupLab.App.SettingsCategory.Printers), string.IsNullOrEmpty(name) ? (name is null ? null : PrinterProfileNewName()) : name);
    }

    /// <summary>A name for another printer: "My printer" where none has it, else "Printer 2" and on.</summary>
    private static string PrinterProfileNewName()
    {
        var taken = Phone.Settings.LoadPrinters().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        return taken.Contains(GroupLab.Core.Marking.PrinterProfile.DefaultName)
            ? Enumerable.Range(2, 99).Select(n => $"Printer {n}").First(n => !taken.Contains(n))
            : GroupLab.Core.Marking.PrinterProfile.DefaultName;
    }

    /// <summary>The note at the bottom, for three seconds.</summary>
    internal void Toast(string words)
    {
        toastWords.Text = words;
        toast.IsVisible = true;
        Avalonia.Threading.DispatcherTimer.RunOnce(() =>
        {
            if (toastWords.Text == words)
            {
                toast.IsVisible = false;
            }
        }, TimeSpan.FromSeconds(3));
    }

    /// <summary>
    /// A note along the top that stays until it is closed or acted on, entry 288: "Updated to nightly N" with a way to its notes, or an
    /// update downloaded and waiting. One at a time; a new one replaces the last. Entry 374 section 4: a note that asks nothing of the person,
    /// such as "Updated to nightly N", closes itself after <paramref name="hideAfter"/>.
    /// </summary>
    internal void Notice(string words, string? action = null, Action? acted = null, TimeSpan? hideAfter = null)
    {
        var column = new StackPanel { Spacing = 8, Children = { Screens.Line(words) } };
        var buttons = new WrapPanel();
        if (action is not null && acted is not null)
        {
            buttons.Children.Add(Screens.Primary(action, () =>
            {
                notice.IsVisible = false;
                acted();
            }));
        }

        buttons.Children.Add(Screens.Choice("Close", () => notice.IsVisible = false));
        column.Children.Add(buttons);
        notice.Child = column;
        notice.IsVisible = true;
        if (hideAfter is { } after)
        {
            Avalonia.Threading.DispatcherTimer.RunOnce(() =>
            {
                if (notice.Child == column)
                {
                    notice.IsVisible = false;
                }
            }, after);
        }
    }

    /// <summary>
    /// The black idle screen over everything (entry 268), for a head with no native one: iOS (entry 290 section 2 item 6). Close gives the
    /// screen back as it was.
    /// </summary>
    internal void ShowIdle()
    {
        var before = Content;

        // The window behind the safe area too (the status bar's and the home indicator's strips on iOS), black while it shows. The Shell
        // itself carries the safe area as its padding and paints it with its own background, which the iOS self-test found left light
        // there (entry 290 section 2 item 6), so the Shell's background is made black as well as the window's.
        var top = TopLevel.GetTopLevel(this);
        var behind = top?.Background;
        var own = Background;
        bool ownSet = IsSet(BackgroundProperty);
        if (top is not null)
        {
            top.Background = Avalonia.Media.Brushes.Black;
        }

        Background = Avalonia.Media.Brushes.Black;

        Content = new IdleScreen(() =>
        {
            Content = before;
            if (ownSet)
            {
                Background = own;
            }
            else
            {
                ClearValue(BackgroundProperty);
            }

            if (top is not null)
            {
                top.Background = behind;
            }
        });
        DiagnosticLog.Info("app.idle", ("shown", true));
    }

    private static bool shown;

    private void FirstFrame(object? sender, VisualTreeAttachmentEventArgs e)
    {
        AttachedToVisualTree -= FirstFrame;
        if (shown || TopLevel.GetTopLevel(this) is not { } top)
        {
            return;
        }

        top.RequestAnimationFrame(_ =>
        {
            if (!shown)
            {
                shown = true;
                DiagnosticLog.Info("app.shown", ("place", Showing.ToString().ToLowerInvariant()));
            }
        });
    }

    /// <summary>
    /// The system gives the Shell the safe area as its padding. Where <see cref="BarToBottomEdge"/> is set, the bar reaches down through the
    /// bottom of that padding, its buttons kept where they were and its own surface filling the strip behind the home indicator; and, entry
    /// 290 section 6, through the sides too, which an iPhone on its side pads for the camera's island and the home indicator: the bar
    /// stopped short of both edges there, with the page's color beside it.
    /// </summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (BarToBottomEdge && change.Property == PaddingProperty && nav is not null)
        {
            var safe = Padding;
            nav.Margin = new Thickness(-safe.Left, 0, -safe.Right, -safe.Bottom);
            nav.Padding = new Thickness(safe.Left, GroupLab.App.Theme.Tokens.Space4, safe.Right, GroupLab.App.Theme.Tokens.Space8 + safe.Bottom);
        }
    }

    /// <summary>Hides the bar along the bottom, or shows it again.</summary>
    internal void Immersive(bool on)
    {
        immersive = on;
        nav.IsVisible = !on && !keyboardUp;
    }

    private bool immersive, keyboardUp;

    /// <summary>Entry 328 section 1: what keeps every field and its confirming button above the keyboard.</summary>
    internal KeyboardRoom Keyboard { get; }

    /// <summary>Whether the places along the bottom are showing, a way back from any page (entry 342's phone sweep).</summary>
    internal bool NavShowing => nav.IsEffectivelyVisible;

    /// <summary>What the page area holds, for the phone sweep.</summary>
    internal object? PageContent => page.Content;

    /// <summary>The bar along the bottom is put away while the keyboard is up, so the room it leaves goes to what is being typed.</summary>
    internal void KeyboardUp(bool up)
    {
        keyboardUp = up;
        nav.IsVisible = !immersive && !up;
        KeyboardChanged?.Invoke(up);
    }

    /// <summary>The keyboard up or down, for a page that puts something away while it is up (suggestion 83).</summary>
    internal static event Action<bool>? KeyboardChanged;

    internal void Show(Place place) => Show(place, null);

    /// <summary>Shows <paramref name="place"/>; Settings at <paramref name="settingsPage"/>'s page where one is given, built once (entry 468).</summary>
    private void Show(Place place, GroupLab.App.SettingsCategory? settingsPage)
    {
        switchedFrom = null;
        Immersive(false);
        Showing = place;
        foreach (var (each, tab) in tabs)
        {
            tab.Classes.Set(PhoneStyles.On, each == place);
        }

        DiagnosticLog.Info("ui.place", ("place", place.ToString()));
        page.Content = place switch
        {
            Place.Settings => new SettingsView(Phone.Settings, settingsPage),
            Place.Sessions => new SessionsPage(),
            Place.Targets => new TargetsPage(),
            Place.Ballistics => new BallisticsPage(),
            _ => capture ??= new CapturePage(),
        };
    }

    /// <summary>Any page in the page area, for the tests that hold every screen with a field to the keyboard (entry 328).</summary>
    internal void ShowInPage(Control content) => page.Content = content;

    /// <summary>The desktop's icon for each place: the aim for Capture, the records for Sessions, the printer for Targets, the gear for Settings.</summary>
    private static string Icon(Place place) => place switch
    {
        Place.Capture => GroupLab.App.Theme.Icons.Aim,
        Place.Sessions => GroupLab.App.Theme.Icons.Records,
        Place.Targets => GroupLab.App.Theme.Icons.Print,
        Place.Ballistics => GroupLab.App.Theme.Icons.Ballistics,
        _ => GroupLab.App.Theme.Icons.Settings,
    };

    /// <summary>
    /// A page that must answer Back itself, entry 291 section 2.2: Fix holes asks whether to keep the changes rather than lose them. True
    /// where it did.
    /// </summary>
    internal static Func<bool>? BackOverride { get; set; }

    /// <summary>
    /// The button Android's back presses on the screen now, entry 376 item B1: a sheet's × where one is open, else the page's own Back,
    /// the last one showing where pages are nested; null where neither is on screen.
    /// </summary>
    /// <summary>
    /// Entry 472 section 1: the place a switch to an open target left, where the target lives in another, so back from that target returns
    /// to where the person was rather than to the start of the target's own place. Any other move between places forgets it.
    /// </summary>
    private Place? switchedFrom;

    internal Button? WayBack()
    {
        var shown = Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(this).OfType<Button>().Where(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled).ToList();
        return shown.LastOrDefault(b => b.Classes.Contains(PhoneStyles.SheetDismiss)) ?? shown.LastOrDefault(b => b.Classes.Contains(PhoneStyles.PageBack));
    }

    /// <summary>Back returns to Capture from anywhere else, and is left to Android on Capture itself.</summary>
    internal bool Back()
    {
        // Entry 446 section 1: the phone's Back ends the guided demo, as its close button does, and closes its offer.
        if (Demo.Running)
        {
            Demo.End(keep: false);
            return true;
        }

        if (Demo.OfferShown)
        {
            Demo.Layer.IsVisible = false;
            return true;
        }

        if (BackOverride is { } page && page())
        {
            return true;
        }

        // Entry 260: on the camera, Android's back closes it rather than leaving the application.
        if (Content == frame && Showing == Place.Capture && capture?.CloseCamera() == true)
        {
            return true;
        }

        // Entry 376 item B1, Alan: back returns to the previous screen wherever you are, and never closes the application from an inner
        // screen. A sheet over the page closes first, by its ×; then the page's own way back, the button every inner page has.
        if (WayBack() is { } way)
        {
            if (switchedFrom is { } from && Avalonia.Automation.AutomationProperties.GetAutomationId(way) == "result-another-target")
            {
                Show(from);
                return true;
            }

            way.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            return true;
        }

        // Entry 472 section 1: the picture's check before a result has no way back of its own; back goes to Capture's start, the reading
        // kept in Sessions as it already is, rather than closing GroupLab.
        if (Content == frame && Showing == Place.Capture && capture?.LeaveCheck() == true)
        {
            return true;
        }

        if (Content != frame || Showing == Place.Capture)
        {
            return false;
        }

        Show(Place.Capture);
        return true;
    }
}

/// <summary>The small pieces every screen here is built from: a heading, a line that wraps, and a button a thumb can hit.</summary>
internal static class Screens
{
    public const double Touch = 48;

    /// <summary>A page's own name, at the top of it, as look B has it (entry 246): the desktop's lead size.</summary>
    public static TextBlock Title(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.Title } };

    /// <summary>A section's heading, at the desktop's value size.</summary>
    public static TextBlock Heading(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.Heading } };

    public static TextBlock Line(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };

    /// <summary>Words that explain rather than say: smaller and dim.</summary>
    // Entry 258: a secondary line that names a glossary word explains it when tapped, as on the desktop.
    public static TextBlock Dim(string text) => PhoneTerms.Explain(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.Dim } });

    /// <summary>
    /// A dim line of names, a session's sheet and date, that is never explained: entry 295 found "Load" in "GroupLab 5x5 Load Development
    /// with Load Block, Letter" underlining a whole line of names as though it explained a word.
    /// </summary>
    public static TextBlock Quiet(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.Dim } };

    /// <summary>
    /// Entry 315 section 1: a control's automation id, a name that stays when its words change, so a developer's script and a test find it
    /// by the same name on Android and iOS. <c>AutomationIdTests</c> holds the ones that matter to it.
    /// </summary>
    public static T Id<T>(this T control, string id) where T : Control
    {
        Avalonia.Automation.AutomationProperties.SetAutomationId(control, id);
        return control;
    }

    public static Button Choice(string words, Action chosen) => Pill(words, chosen, primary: false);

    internal static async Task<bool> WriteClipboard(string text, CancellationToken token)
    {
        if (Shell.Current is not { } shell || TopLevel.GetTopLevel(shell)?.Clipboard is not { } board)
        {
            return false;
        }

        await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(board, text).ConfigureAwait(true);
        return true;
    }

    /// <summary>
    /// Error report 70: a Copy button for text a person may need to quote, such as the version or a report's reference, which a phone cannot
    /// select; it says Copied once the text is on the clipboard, and does nothing while there is nothing to copy.
    /// </summary>
    public static Button Copy(Func<string?> text)
    {
        var button = Choice(CopyWords, () => { });
        button.Click += async (_, _) =>
        {
            if (text() is { Length: > 0 } words && await GroupLab.Core.Updates.TheOutsideWorld.Current.WriteClipboardTextAsync(words, CancellationToken.None).ConfigureAwait(true))
            {
                ((TextBlock)button.Content!).Text = CopiedWords;
            }
        };
        return button;
    }

    public const string CopyWords = "Copy";

    public const string CopiedWords = "Copied";

    /// <summary>The one thing a screen is for, in amber, as the desktop's primary action is.</summary>
    public static Button Primary(string words, Action chosen) => Pill(words, chosen, primary: true);

    /// <summary>
    /// A page's own way back, which Android's back presses (entry 376 item B1). Entry 470: said here, never guessed from the words, because
    /// "Back up now" began with "Back" and the back gesture on Sync and your data made a copy of the records instead of leaving.
    /// </summary>
    public static Button BackButton(string words, Action chosen)
    {
        var button = Pill(words, chosen, primary: false);
        button.Classes.Add(PhoneStyles.PageBack);
        return button;
    }

    /// <summary>
    /// Entry 472 section 1: a page's only way out that is not worded as Back, a Done, a Cancel or a Skip for now that leaves and saves
    /// nothing more than the page already has, said here as the way Android's back presses. Without it the back gesture on such a page
    /// found no way back and closed GroupLab from an inner screen, or went past the page it came from.
    /// </summary>
    public static Button LeavesPage(this Button button)
    {
        button.Classes.Add(PhoneStyles.PageBack);
        return button;
    }

    private static Button Pill(string words, Action chosen, bool primary)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        if (primary)
        {
            button.Classes.Add(PhoneStyles.Primary);
        }

        button.Click += (_, _) => chosen();
        return button;
    }

    /// <summary>
    /// A row of a list on a card: what it is, a dim line beneath, and a chevron that says it opens; <paramref name="trailing"/>, where
    /// given, is a word or two before the chevron saying where it goes, such as "Open Ballistics" (entry 482 section 2).
    /// </summary>
    public static Button Row(string words, string? detail, Action chosen, bool explain = true, string? trailing = null)
    {
        var text = new StackPanel { Spacing = 2, Children = { Line(words) } };
        if (detail is not null)
        {
            text.Children.Add(explain ? Dim(detail) : Quiet(detail));
        }

        var chevron = new TextBlock { Text = "›", VerticalAlignment = VerticalAlignment.Center, Classes = { PhoneStyles.Heading } };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8, Children = { text, chevron } };
        Grid.SetColumn(chevron, 2);
        if (trailing is not null)
        {
            // Wraps rather than squeezing the row's own words at the largest text, so it is kept to at most a third of the row.
            var where = new TextBlock { Text = trailing, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Classes = { PhoneStyles.Dim } };
            grid.ColumnDefinitions = new ColumnDefinitions("2*,*,Auto");
            Grid.SetColumn(where, 1);
            grid.Children.Add(where);
        }

        var button = new Button
        {
            Content = grid,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Classes = { PhoneStyles.Row },
        };

        // Entry 342, the phone sweep: a row's button was announced "Avalonia.Controls.Grid", its content's type, to a screen reader.
        Avalonia.Automation.AutomationProperties.SetName(button, detail is null ? words : words + ", " + detail);
        button.Click += (_, _) => chosen();
        return button;
    }

    /// <summary>One choice among several, as a card of its own that turns amber when chosen.</summary>
    public static RadioButton Radio(string group, string words, bool chosen) =>
        new() { GroupName = group, Content = new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap }, IsChecked = chosen, Classes = { PhoneStyles.Choice } };

    /// <summary>Related things on one panel.</summary>
    public static Border Card(params Control[] children)
    {
        var inside = new StackPanel { Spacing = 8 };
        foreach (var child in children)
        {
            inside.Children.Add(child);
        }

        return new Border { Child = inside, Classes = { PhoneStyles.Card } };
    }

    /// <summary>Figures as tiles, two to a row: a label, the value in the desktop's figure face, and what it is in; one may be the headline.</summary>
    public static Control Tiles(IEnumerable<(string Label, string Value, string Under, bool Headline)> figures)
    {
        var grid = new Avalonia.Controls.Primitives.UniformGrid { Columns = 2 };
        foreach (var (label, value, under, headline) in figures)
        {
            // A figure's number on one line, and a figure withheld in words ("not quoted below 5 shots") wrapped. Entry 411: at the system's
            // largest text sizes a number and its unit no longer fit half a small phone, so the unit goes under the number rather than past
            // the tile's edge; a number never breaks, since it has no space to break at.
            var number = UnitTap.Attach(new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.TileValue } }, label);
            var tile = new Border
            {
                Margin = new Thickness(4),
                Child = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.TileLabel } },
                        number,
                        UnitTap.Attach(new TextBlock { Text = under, TextWrapping = TextWrapping.Wrap, Classes = { PhoneStyles.TileLabel } }, label),
                    },
                },
                Classes = { PhoneStyles.Tile },
            };
            // Entry 376 item B5: a tap anywhere in the tile switches its number's units.
            UnitTap.Widen(tile, number, label);
            if (headline)
            {
                tile.Classes.Add(PhoneStyles.TileHeadline);
            }

            grid.Children.Add(tile);
        }

        return grid;
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 243 section 3.2: a long analysis says what it is doing, a step at a time, and can be canceled. Returns the
    /// page, the line to update and the button, so the caller wires the cancel.
    /// </summary>
    public static (Control Page, TextBlock Line, Button Cancel) Progress(string heading)
    {
        var line = Line(GroupLab.Core.Trace.StageWords.Starting);
        var bar = new Avalonia.Controls.ProgressBar { IsIndeterminate = true, MinHeight = 6 };
        var cancel = new Button { Content = new TextBlock { Text = "Cancel" }, HorizontalAlignment = HorizontalAlignment.Left };
        return (Page(new StackPanel { Spacing = 12, Children = { Title(heading), Card(bar, line), cancel } }), line, cancel);
    }

    /// <summary>
    /// Whether the number pad a numeric field opens has a minus sign. Android's does; the iOS decimal pad does not, so the iOS head sets
    /// this false and a field that may be below zero, such as the air's temperature, keeps the full keyboard there.
    /// </summary>
    internal static bool NumberPadHasMinus { get; set; } = true;

    /// <summary>
    /// Entry 312 section 4: a field that takes a number opens the number pad with a decimal point, the iOS decimal pad and Android's number
    /// keyboard with a decimal, not the full keyboard. <paramref name="signed"/> marks a field that may be below zero.
    /// </summary>
    public static TextBox Numeric(TextBox box, bool signed = false)
    {
        if (!signed || NumberPadHasMinus)
        {
            TextInputOptions.SetContentType(box, TextInputContentType.Number);
        }

        return box;
    }

    /// <summary>
    /// A number typed in a numeric field: in the phone's own form first, since the decimal pad gives a comma where the language uses one,
    /// then with a point, as the fields are filled.
    /// </summary>
    public static double? Read(string? text)
    {
        string t = (text ?? "").Trim();
        return double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out double v)
            || double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : null;
    }

    /// <summary>
    /// A control a page keeps between rebuilds, taken from wherever it was: a control has one parent, and adding it to a new panel while
    /// the old one still holds it throws (the build 134 report from Shots Needed to Zero, calculated twice).
    /// </summary>
    public static T Detach<T>(T control)
        where T : Control
    {
        switch (control.Parent)
        {
            case Panel panel:
                panel.Children.Remove(control);
                break;
            case ContentControl holder:
                holder.Content = null;
                break;
            case Decorator decorator:
                decorator.Child = null;
                break;
        }

        return control;
    }

    /// <summary>
    /// Suggestion 79 (Alan's yes, 2026-12-10): a page whose finishing buttons stay at the bottom of the screen, under a thin line, while
    /// the rest scrolls above them, so Done is never below the fold. Used on pages where nothing is typed, so the bar never sits on the
    /// keyboard.
    /// </summary>
    public static Control Pinned(Control scrolling, Control foot)
    {
        var bar = new Border { Child = foot, Padding = new Thickness(16, 10, 16, 12), BorderThickness = new Thickness(0, 1, 0, 0) }.Id("pinned-foot");
        void Paint()
        {
            var palette = GroupLab.App.Theme.Tokens.For(bar.ActualThemeVariant);
            bar.BorderBrush = new SolidColorBrush(palette.Line);
            bar.Background = new SolidColorBrush(palette.Bg);
        }

        bar.AttachedToVisualTree += (_, _) => Paint();
        bar.ActualThemeVariantChanged += (_, _) => Paint();
        var dock = new DockPanel();
        DockPanel.SetDock(bar, Dock.Bottom);
        dock.Children.Add(bar);
        dock.Children.Add(scrolling);
        return dock;
    }

    /// <summary>A page of words: a title and a paragraph, scrolled when it does not fit.</summary>
    public static Control Words(string heading, string words) => Page(new StackPanel { Spacing = 12, Children = { Title(heading), Line(words) } });

    /// <summary>
    /// Any page's column: a margin, the whole width of the screen, and scrolled. Entry 376 item B2, Alan on the tablet: content sat in a
    /// narrow column in the middle and should use the whole width; it was held to 640 wide.
    /// </summary>
    public static Control Page(Control column)
    {
        column.Margin = new Thickness(16);
        column.HorizontalAlignment = HorizontalAlignment.Stretch;
        return new ScrollViewer { Content = column, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }
}
