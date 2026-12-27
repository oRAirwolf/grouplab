using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using GroupLab.Core.Marking;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 259 screen 2, "tap the bulls on the sheet, A" (Alan's choice): the sheet's own layout, row by row, every bull a
/// numbered tap target of at least 44 px. Entry 407 section 2 (concept 1A, Alan's pick) makes it the phone's half of the Groups section, the
/// same two parts as the desktop's, cards full width:
/// <list type="number">
/// <item>"How did you shoot this sheet?", three answers. Under them the bulls left blank, found by GroupLab, and tapping a bull on the sheet
/// corrects them; with "Some bulls took two or more" a tap marks a bull that took two or more instead.</item>
/// <item>"Loads on this sheet", four buttons: one load, one a row, one a column, or bulls picked on the sheet with a load set on them.</item>
/// </list>
/// Issues 95 and 96 (Alan's yes, 2026-12-24): the result's "More than one load on this sheet?" opens the page at its second part, and "Add a
/// load" there keeps a new load without leaving the page.
/// Entry 532 section 3: "Set bulls aside as sighters" makes a tap set a bull aside, or count it again; a plain first look, its design to come.
/// A line under both reads back what GroupLab will make of it. The rules are the desktop's (<see cref="SheetReading"/>), so each shot is
/// measured from its own bull the same way on both. Every change is made at once and measured again when the page closes.
/// </summary>
internal sealed class BullsPage : UserControl
{
    /// <summary>What a tap on a bull of the sheet does.</summary>
    internal enum Taps
    {
        FiredAt,
        TookTwo,
        ForALoad,
        Sighter,
    }

    private readonly MarkingSession session;
    private readonly IReadOnlyList<BullAim> bulls;
    private readonly Button sighters = Screens.Choice("Set bulls aside as sighters", () => { }).Id("bulls-sighters");
    private readonly TextBlock sightersSay = Screens.Line("").Id("bulls-sighters-say");
    private readonly IReadOnlyList<IReadOnlyList<int>> rows;
    private readonly HashSet<int> picked = [];
    private readonly StackPanel sheet = new() { Spacing = 8 };
    private readonly StackPanel patterns = new() { Spacing = 8 };
    private readonly StackPanel loads = new() { Spacing = 8 };
    private readonly TextBlock unused = Screens.Line("").Id("bulls-unused");
    private readonly TextBlock mode = Screens.Dim("");
    private readonly TextBlock readBack = Screens.Line("").Id("bulls-read-back");
    private IReadOnlyList<string> loadNames;
    private Taps taps = Taps.FiredAt;

    /// <summary>"Some bulls took two or more" is the answer, whether or not a bull has been tapped yet (error report 100).</summary>
    private bool tookMore;
    private LoadLayout layout;

    /// <param name="atLoads">Open scrolled to Loads on this sheet, from the result's "More than one load on this sheet?".</param>
    public BullsPage(MarkingSession session, Action changed, Action back, bool atLoads = false)
    {
        this.session = session;
        bulls = [.. session.State.Bulls.Where(b => b.Scoring || b.SetAside)];
        rows = AimedBulls.Printed(bulls);
        sighters.Click += (_, _) => PickSighters();
        layout = SheetReading.LayoutOf(session.State);
        tookMore = SheetReading.PatternOf(session.State.Rule) == ShotPattern.SomeTookMore;
        taps = tookMore ? Taps.TookTwo : Taps.FiredAt;
        loadNames = ["No load", .. LoadNames()];
        var opened = session.State;
        var loadsHeading = Screens.Heading("Loads on this sheet").Id("bulls-loads");

        var column = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Screens.Title("How did you shoot this sheet?"),
                patterns,
                Screens.Card(sheet),
                mode,
                unused,
                sighters,
                sightersSay,
                loadsHeading,
                loads,
                Screens.Choice("Add a load", AddLoad).Id("bulls-add-load"),
                readBack,
            },
        };
        var done = Screens.Primary("Done", () =>
        {
            // Entry 472 section 1: Android's back presses Done, so a visit that changed nothing saves nothing.
            if (!ReferenceEquals(opened, session.State))
            {
                changed();
            }

            back();
        }).Id("bulls-done").LeavesPage();
        // Suggestion 79: Done stays at the bottom of the screen, never scrolled to.
        var page = Screens.Page(column);
        Content = Screens.Pinned(page, done);
        Draw();
        if (atLoads && page is ScrollViewer scroller)
        {
            // Once, when the page has its first layout: the part asked for at the top of the screen.
            void Land(object? sender, EventArgs e)
            {
                if (scroller.Viewport.Height <= 0 || loadsHeading.TranslatePoint(default, column) is not { } at)
                {
                    return;
                }

                scroller.LayoutUpdated -= Land;
                scroller.Offset = new Vector(0, at.Y);
            }

            scroller.LayoutUpdated += Land;
        }
    }

    /// <summary>
    /// Issues 95 and 96: a load's name asked on a sheet over the page, kept in the records and offered in the lists at once. Only the name,
    /// which is all a split sheet needs; the rest is filled in under Ballistics. A name already taken is refused as Ballistics refuses it.
    /// </summary>
    private void AddLoad()
    {
        if (Content is not Control behind)
        {
            return;
        }

        var name = new TextBox { MinHeight = Screens.Touch, HorizontalAlignment = HorizontalAlignment.Stretch }.Id("bulls-new-load");
        AutomationProperties.SetName(name, "The load's name");
        var why = Screens.Line("");
        why.IsVisible = false;
        void Back() => ProblemSheet.PutBack(this, behind);
        void Keep()
        {
            try
            {
                var store = PhoneAnalysis.Store();
                var book = store.LoadBook();
                if (EquipmentForm.WhyNotSaveable(book, EquipmentKind.Load, name.Text) is { } refused)
                {
                    why.Text = refused;
                    why.IsVisible = true;
                    return;
                }

                store.SaveBook(book.With(new Load(name.Text!.Trim(), null)));
                GroupLab.App.Diagnostics.DiagnosticLog.Info("bulls.add-load", ("loads", book.Loads.Count + 1));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException)
            {
                why.Text = "The load could not be kept: " + ex.Message;
                why.IsVisible = true;
                return;
            }

            loadNames = ["No load", .. LoadNames()];
            Back();
            Draw();
        }

        var body = new StackPanel { Spacing = 8, Children = { Screens.Dim("Its name is enough here. Its velocity, bullet and the rest go under Ballistics."), name, why } };
        Content = null;
        Content = ProblemSheet.Over(behind, "Add a load", body,
            [ProblemSheet.Choice("Keep this load", Keep, primary: true).Id("bulls-add-load-keep"), ProblemSheet.Choice("Cancel", Back).Id("bulls-add-load-cancel")], Back);
    }

    /// <summary>The loads in the record book, the same list the desktop offers.</summary>
    private static IEnumerable<string> LoadNames()
    {
        try
        {
            return PhoneAnalysis.Store().LoadBook().Loads.Select(l => l.Name);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException)
        {
            return [];
        }
    }

    /// <summary>For the tests: the marking this page changes.</summary>
    internal MarkingSession Session => session;

    /// <summary>For the tests: the answer, the line under the sheet and the read-back.</summary>
    internal ShotPattern Pattern => SheetReading.Shown(session.State.Rule, tookMore);

    internal string UnusedText => unused.Text ?? "";

    internal string ReadBackText => readBack.Text ?? "";

    /// <summary>For the tests: answers "How did you shoot this sheet?" as a tap on its card does.</summary>
    internal void Choose(ShotPattern pattern)
    {
        session.SetAssignmentRule(SheetReading.Choose(session.State, pattern));
        tookMore = pattern == ShotPattern.SomeTookMore;
        taps = tookMore ? Taps.TookTwo : Taps.FiredAt;
        Draw();
    }

    /// <summary>For the tests: a tap on a bull of the sheet.</summary>
    internal void Tap(int bull)
    {
        switch (taps)
        {
            case Taps.TookTwo when !IsAside(bull):
                session.SetAssignmentRule(SheetReading.TapDoubled(session.State, bull));
                break;
            case Taps.ForALoad when !IsAside(bull):
                if (!picked.Remove(bull))
                {
                    picked.Add(bull);
                }

                break;
            case Taps.Sighter:
                bool aside = !IsAside(bull);
                session.SetAsSighters([bull], aside);
                picked.Remove(bull);
                GroupLab.App.Diagnostics.DiagnosticLog.Info("bulls.sighter", ("aside", aside), ("now", session.State.Bulls.Count(b => b.SetAside)));
                break;
            case var _ when IsAside(bull):
                // A sighter is not one of the bulls fired at for the group, nor one for a load; the button above counts it again.
                break;
            default:
                session.SetAssignmentRule(SheetReading.TapFiredAt(session.State, bull));
                break;
        }

        Draw();
    }

    private bool IsAside(int bull) => session.State.Bulls.Any(b => b.Index == bull && b.SetAside);

    /// <summary>Turns tapping bulls aside as sighters on, and off again to what a tap did before.</summary>
    internal void PickSighters()
    {
        taps = taps != Taps.Sighter ? Taps.Sighter
            : layout == LoadLayout.PickBulls ? Taps.ForALoad
            : Pattern == ShotPattern.SomeTookMore ? Taps.TookTwo : Taps.FiredAt;
        Draw();
    }

    /// <summary>For the tests: the line naming the bulls set aside.</summary>
    internal string SightersText => sightersSay.Text ?? "";

    /// <summary>For the tests: chooses how the loads are laid out.</summary>
    internal void Lay(LoadLayout chosen)
    {
        layout = chosen;
        taps = chosen == LoadLayout.PickBulls ? Taps.ForALoad : Pattern == ShotPattern.SomeTookMore ? Taps.TookTwo : Taps.FiredAt;
        Draw();
    }

    /// <summary>For the tests: puts a load on a group of bulls, as its list does.</summary>
    internal void SetLoad(IReadOnlyList<int> group, string? load)
    {
        SheetReading.SetLoad(session, group, load);
        Draw();
    }

    private void Draw()
    {
        var state = session.State;
        var pattern = Pattern;
        patterns.Children.Clear();
        foreach (var (p, words, line) in SheetReading.Patterns)
        {
            var radio = Screens.Radio("shot-pattern", words, p == pattern);
            radio.HorizontalAlignment = HorizontalAlignment.Stretch;
            var chosen = p;
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked == true && chosen != Pattern)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Post(() => Choose(chosen));
                }
            };
            patterns.Children.Add(Screens.Card(radio, Screens.Dim(line)));
        }

        var fired = SheetReading.FiredAt(state.Rule, state.Bulls);
        var unusedNow = SheetReading.Unused(state).ToHashSet();
        var doubled = SheetReading.Doubled(state.Rule);
        sheet.Children.Clear();
        foreach (var row in rows)
        {
            var line = new UniformGrid { Rows = 1, Columns = rows.Max(r => r.Count), HorizontalAlignment = HorizontalAlignment.Stretch };
            foreach (int index in row)
            {
                var bull = bulls.First(b => b.Index == index);
                bool aside = IsAside(index);
                bool on = taps switch
                {
                    Taps.Sighter => aside,
                    _ when aside => false,
                    Taps.TookTwo => doubled.Contains(index),
                    Taps.ForALoad => picked.Contains(index),
                    _ => fired?.Contains(index) ?? !unusedNow.Contains(index),
                };
                string? load = state.Subgroups?.For(index);
                var button = new Button
                {
                    Content = aside ? "S " + bull.Label : doubled.Contains(index) ? bull.Label + " 2+" : bull.Label,
                    MinWidth = 44,

                    // Entry 461 section 2.1: 48 tall to touch, as every phone button is (Screens.Touch); the gap above and below is 1 where it
                    // was 3, so each row of bulls keeps the 50 it had.
                    MinHeight = Screens.Touch,
                    Margin = new Thickness(3, 1),

                    // Entry 342, the phone sweep: at 320 wide the button's own padding left a bull's number 11 points, and "10" to "25" were cut.
                    Padding = new Thickness(2),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                };
                if (on)
                {
                    button.Classes.Add(GroupLab.App.Theme.AppStyles.Chosen);
                }

                string what = taps switch
                {
                    _ when aside => "sighter, not counted",
                    Taps.Sighter => "counted",
                    Taps.TookTwo => doubled.Contains(index) ? "took two or more" : "took one",
                    Taps.ForALoad => on ? "picked" : "not picked",
                    _ => on ? "fired at" : "unused",
                };
                AutomationProperties.SetName(button, $"Bull {bull.Label}, {what}" + (load is null ? "" : ", " + load));
                button.Click += (_, _) => Tap(index);
                line.Children.Add(button);
            }

            sheet.Children.Add(line);
        }

        mode.Text = taps switch
        {
            Taps.TookTwo => "Tap each bull that took two or more shots; tap it again for one. " + SheetReading.ThreeOrMore,
            Taps.ForALoad => "Tap the bulls to pick them, then choose their load below.",
            Taps.Sighter => "Tap each bull you used for sighters; tap it again to count it. S marks one set aside.",
            _ => pattern == ShotPattern.Nearest ? "" : "Tap a bull to say you fired at it, or to take it out.",
        };
        mode.IsVisible = mode.Text.Length > 0;
        unused.Text = SheetReading.UnusedLine(state);
        sighters.Content = new TextBlock { Text = taps == Taps.Sighter ? "Done with the sighters" : "Set bulls aside as sighters", TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        sightersSay.Text = SheetReading.SightersLine(state);
        sightersSay.IsVisible = sightersSay.Text.Length > 0;
        DrawLoads(state);
        readBack.Text = SheetReading.ReadBack(state);
    }

    private void DrawLoads(MarkingState state)
    {
        loads.Children.Clear();
        var buttons = new WrapPanel();
        foreach (var (l, words) in SheetReading.Layouts)
        {
            var button = new Button { Content = words, MinHeight = Screens.Touch, Margin = new Thickness(0, 0, 6, 6) };
            if (l == layout)
            {
                button.Classes.Add(GroupLab.App.Theme.AppStyles.Chosen);
            }

            var chosen = l;
            button.Click += (_, _) => Lay(chosen);
            buttons.Children.Add(button);
        }

        loads.Children.Add(buttons);
        var map = state.Subgroups;
        string? Shared(IReadOnlyList<int> group) => group.Select(b => map?.For(b)).Distinct().Count() == 1 ? map?.For(group[0]) : null;
        switch (layout)
        {
            case LoadLayout.OneLoad:
                int[] every = [.. state.Bulls.Where(b => b.Scoring).Select(b => b.Index)];
                if (every.Length > 0)
                {
                    loads.Children.Add(List("Every bull", every, Shared(every)));
                }

                break;
            case LoadLayout.OneARow:
            case LoadLayout.OneAColumn:
                foreach (var (number, line) in SheetReading.Lines(state.Bulls, layout == LoadLayout.OneARow))
                {
                    string name = string.Create(CultureInfo.CurrentCulture, $"{(layout == LoadLayout.OneARow ? "Row" : "Column")} {number}");
                    loads.Children.Add(List(name, line, Shared(line)));
                }

                break;
            default:
                loads.Children.Add(Screens.Line(picked.Count == 0 ? "No bulls picked. Tap them on the sheet above." : string.Create(CultureInfo.CurrentCulture, $"{picked.Count} bulls picked.")));
                if (picked.Count > 0)
                {
                    loads.Children.Add(List("The picked bulls", [.. picked], Shared([.. picked])));
                }

                break;
        }

        if (loadNames.Count == 1)
        {
            loads.Children.Add(Screens.Dim("No loads are in your records yet. Add each one here, and it is offered in the lists above."));
        }
    }

    /// <summary>A group's name and its load, full width; choosing a load puts it on every bull of the group.</summary>
    private Control List(string name, IReadOnlyList<int> group, string? load)
    {
        var list = new ComboBox
        {
            ItemsSource = loadNames,
            SelectedIndex = Math.Max(0, loadNames.ToList().IndexOf(load ?? "No load")),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinHeight = Screens.Touch,
        };
        AutomationProperties.SetName(list, "Load for " + name.ToLowerInvariant());
        list.SelectionChanged += (_, _) =>
        {
            string? chosen = list.SelectedIndex > 0 ? list.SelectedItem as string : null;
            if (chosen != load)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => SetLoad(group, chosen));
            }
        };
        return new StackPanel { Spacing = 4, Children = { Screens.Line(name), list } };
    }
}
