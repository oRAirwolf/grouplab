using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Gltd.Json;
using GroupLab.Core.Marking;
using GroupLab.Core.Records;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 219 item A4: every session saved on this phone, newest first, from the desktop's own database. A tap opens
/// its result again from the marking as it was saved, against the sheet saved with it.
/// </summary>
public sealed class SessionsPage : UserControl
{
    public SessionsPage()
    {
        Content = List();
    }

    /// <summary>
    /// A result opened here is one of the open targets (several targets open at once, Alan 2026-10-07), shown on this place again when it
    /// is switched to.
    /// </summary>
    private ResultView Opened(ResultView view)
    {
        Shell.Current?.OpenTarget(view, Shell.Place.Sessions);
        return view;
    }

    /// <summary>An open target switched to, shown here as it was left.</summary>
    internal void ShowOpen(ResultView view) => Content = Screens.Detach(view);

    /// <summary>
    /// Back to the list of sessions from a result opened here. An open target may be showing on a Sessions page made since it was opened,
    /// after a switch, so the list goes on the page showing it.
    /// </summary>
    private void ToList()
    {
        var page = TopLevel.GetTopLevel(this) is null && Shell.Current?.PageContent is SessionsPage showing ? showing : this;
        page.Content = page.List();
    }

    private Control List()
    {
        var column = new StackPanel { Spacing = 8 };
        column.Children.Add(Screens.Title("Sessions"));

        // Entry 463 section 2: a session changed on two devices waits here to be chosen between, banner first and its row tagged.
        // Entry 498 section 3: a pooled set changed on two devices waits the same way, its row tagged by the pool's row id.
        IReadOnlyList<(SyncConflict Conflict, SessionRecord? Here, SessionRecord There)> toChoose;
        IReadOnlyList<(SyncConflict Conflict, PoolRecord? Here, PoolRecord There)> poolsToChoose;
        // Entry 506 section 2: a printer with two checks waiting is counted in the same banner, and Choose opens it last.
        int printersToChoose;
        long? firstPrinter;
        try
        {
            toChoose = PhoneSync.ToChoose();
            poolsToChoose = PhoneSync.PoolsToChoose();
            var printers = PhoneSync.PrintersToChoose();
            printersToChoose = printers.Count;
            firstPrinter = printers.Count > 0 ? printers[0].Conflict.Id : null;
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            toChoose = [];
            poolsToChoose = [];
            printersToChoose = 0;
            firstPrinter = null;
        }

        if (toChoose.Count + poolsToChoose.Count + printersToChoose > 0)
        {
            long first = toChoose.Count > 0 ? toChoose[0].Conflict.Id : poolsToChoose.Count > 0 ? poolsToChoose[0].Conflict.Id : firstPrinter!.Value;
            column.Children.Add(new Border
            {
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        Screens.Heading(GroupLab.Core.Sync.SyncScreens.ToChooseBanner(toChoose.Count, poolsToChoose.Count, printersToChoose)),
                        Screens.Primary("Choose", () => PhoneSync.ShowConflict(this, first, ToList)).Id("sessions-sync-choose"),
                    },
                },
                Classes = { PhoneStyles.Card, PhoneStyles.Warn },
            }.Id("sessions-sync-banner"));
        }

        var twoVersions = toChoose.Where(w => w.Here is not null).Select(w => w.Here!.Id)
            .Concat(poolsToChoose.Where(w => w.Here is not null).Select(w => SessionPools.RowId(w.Here!.Id))).ToHashSet();
        var said = Screens.Line("");
        column.Children.Add(Screens.Choice("Open a session file", () => _ = OpenFile(said)).Id("sessions-open-file"));
        column.Children.Add(Screens.Choice("Import shots from a CSV file", () => _ = ImportCsv(said)).Id("sessions-import-csv"));
        column.Children.Add(said);
        IReadOnlyList<SessionSummary> saved;
        try
        {
            // Entry 495 section 2: a saved pool is one row among the sessions, dated by its newest sheet.
            var store = PhoneAnalysis.Store();
            saved = SessionPools.Merged(store.List(), SessionPools.Rows(store, Phone.Settings.LoadUnits()).Select(p => p.Row));
        }
        catch (Microsoft.Data.Sqlite.SqliteException e)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "session.list", e);
            saved = [];
        }

        if (saved.Count == 0)
        {
            column.Children.Add(Screens.Line("Each target you analyze on this phone is kept here, to open again. There are none yet."));
        }

        // Entry 246, look B: the sessions as rows on one card. Entry 295 section 3: each named by what tells it from the others, its load, its
        // date and where needed its time, and beneath it the sheet's name, the shots and the mean radius.
        var units = Phone.Settings.LoadUnits();
        var rows = new StackPanel();
        foreach (var (s, name) in Named(saved))
        {
            string detail = Detail(s, name, units);
            long id = s.Id;
            // Suggestion 80: a press held long enough to open the row's menu does not also open the session when it is let go.
            bool held = false;
            var row = Screens.Row(name.Name, twoVersions.Contains(id) ? GroupLab.Core.Sync.SyncScreens.TwoVersions + " · " + detail : detail,
                () =>
                {
                    if (held)
                    {
                        held = false;
                        return;
                    }

                    Open(id, said);
                }, explain: false);
            row.ContextMenu = RowMenu(id, said);
            row.AddHandler(InputElement.HoldingEvent, (_, e) =>
            {
                if (e.HoldingState == HoldingState.Started)
                {
                    held = true;
                    row.ContextMenu.Open(row);
                    e.Handled = true;
                }
            });
            rows.Children.Add(row);
        }

        if (rows.Children.Count > 0)
        {
            column.Children.Add(new Border { Child = rows, Classes = { PhoneStyles.Card } }.Id("sessions-list"));
        }

        // Entry 511 section 1 (suggestion 56): a session given a name of its own, the computer's Rename.
        if (saved.Count > 0)
        {
            column.Children.Add(Screens.Choice("Rename a session", () => Content = SessionNameCard.Page(() => Content = List())).Id("sessions-rename"));
        }

        // Entry 259 screen 4: two or more sessions compared, one figure at a time.
        if (saved.Count >= 2)
        {
            column.Children.Add(Screens.Choice("Compare loads", () => Content = Choose(saved, [])).Id("sessions-compare-loads"));
        }

        // Suggestion 81 (Alan's yes, 2026-12-11): pooling named where people look for it, the same tick list and Pool the chosen.
        if (saved.Count(s => s.Id > 0) >= 2)
        {
            column.Children.Add(Screens.Choice("Pool sheets", () => Content = PoolList(saved, [], out _)).Id("sessions-pool-sheets"));
        }

        // Suggestion 80 (Alan's yes, 2026-12-10): several deleted at once, ticked, then one question.
        if (saved.Count > 0)
        {
            column.Children.Add(Screens.Choice("Delete several", () => Content = ChooseToDelete(saved, [])).Id("sessions-delete-several"));
            column.Children.Add(Screens.Quiet(HoldWords));
        }

        return Screens.Page(column);
    }

    /// <summary>Suggestion 80: under Delete several, the other way to delete, which nothing on the row shows.</summary>
    internal const string HoldWords = "Or hold a session's row for its menu: Open, or Delete, which asks first.";

    /// <summary>
    /// Suggestion 80 (Alan's yes, 2026-12-10): a row's menu, opened by holding it (or a right click): Open, and Delete, which asks first as the
    /// result page's Delete this session does, naming each pooled set that uses the sheet; a pooled set's Delete keeps its sheets.
    /// </summary>
    private ContextMenu RowMenu(long id, TextBlock said)
    {
        var open = new MenuItem { Header = "Open" }.Id("sessions-row-open");
        open.Click += (_, _) => Open(id, said);
        var delete = new MenuItem { Header = "Delete" }.Id("sessions-row-delete");
        delete.Click += (_, _) => AskDelete([id]);
        return new ContextMenu { ItemsSource = new[] { open, delete } };
    }

    /// <summary>Suggestion 80: the sessions and pooled sets to delete, each a box to tick; Delete the chosen asks first.</summary>
    private Control ChooseToDelete(IReadOnlyList<SessionSummary> saved, List<long> chosen)
    {
        var units = Phone.Settings.LoadUnits();
        var column = new StackPanel { Spacing = 8, Children = { Screens.Title("Delete several"), Screens.Line("Tick the sessions and pooled sets to delete.") } };
        var delete = Screens.Choice("Delete the chosen", () => AskDelete(chosen, () => Content = ChooseToDelete(saved, chosen))).Id("sessions-delete-chosen");
        delete.IsEnabled = chosen.Count > 0;
        var rows = new StackPanel { Spacing = 4 };
        foreach (var (s, name) in Named(saved))
        {
            var box = new CheckBox
            {
                IsChecked = chosen.Contains(s.Id),
                MinHeight = Screens.Touch,
                Content = new StackPanel { Children = { Screens.Line(name.Name), Screens.Quiet(Detail(s, name, units)) } },
            }.Id(string.Create(CultureInfo.InvariantCulture, $"sessions-delete-{s.Id}"));
            box.IsCheckedChanged += (_, _) =>
            {
                SessionPools.Tick(chosen, s.Id, box.IsChecked == true);
                delete.IsEnabled = chosen.Count > 0;
            };
            rows.Children.Add(box);
        }

        column.Children.Add(new Border { Child = rows, Classes = { PhoneStyles.Card } });
        column.Children.Add(delete);
        column.Children.Add(Screens.BackButton("Back to Sessions", () => Content = List()).Id("sessions-delete-back"));
        return Screens.Page(column);
    }

    /// <summary>
    /// Suggestion 80: the question before the rows given are deleted, one or several, with Delete and Keep; Keep goes back to where it was
    /// asked from, the list by default.
    /// </summary>
    private void AskDelete(IReadOnlyList<long> ids, Action? back = null)
    {
        back ??= () => Content = List();
        var store = PhoneAnalysis.Store();
        var units = Phone.Settings.LoadUnits();
        var pools = ids.Select(SessionPools.PoolOf).OfType<long>().ToHashSet();
        var sheets = ids.Where(i => i > 0).ToList();
        string question;
        if (ids.Count == 1)
        {
            question = pools.Count == 1 ? SessionPools.DeletePoolQuestion : PhoneAnalysis.DeleteSessionQuestion(sheets[0], units);
        }
        else
        {
            var names = SessionPools.Rows(store, units).ToDictionary(p => p.Row.Id, p => SessionPools.Called(p.Row));
            var using_ = sheets.Select(i => store.Get(i)).OfType<SessionRecord>().SelectMany(store.PoolsUsing)
                .Where(p => !pools.Contains(p.Id)).DistinctBy(p => p.Id)
                .Select(p => (p, names.TryGetValue(SessionPools.RowId(p.Id), out var n) ? n : SessionPools.RowName(p.Sheets.Count))).ToList();
            question = SessionPools.DeleteChosenQuestion(sheets.Count, pools.Count, using_);
        }

        var column = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Screens.Title(ids.Count == 1 ? "Delete" : "Delete the chosen"),
                Screens.Line(question).Id("sessions-delete-question"),
                Screens.Choice("Delete", () =>
                {
                    foreach (long p in pools)
                    {
                        store.DeletePool(p);
                        DiagnosticLog.Info("sessions.pool.delete", ("pool", p));
                    }

                    foreach (long i in sheets)
                    {
                        PhoneAnalysis.DeleteSession(i);
                    }

                    // A result still open as one of the targets closes with what it showed.
                    if (Shell.Current is { } shell)
                    {
                        foreach (var view in shell.Targets.All.Where(v => v.SessionId is { } open && sheets.Contains(open)).ToList())
                        {
                            shell.CloseTarget(view);
                        }
                    }

                    Content = List();
                }).Id("sessions-delete-yes"),
                Screens.Choice("Keep it", back).Id("sessions-delete-keep"),
            },
        };
        Content = Screens.Page(column);
    }

    /// <summary>The sessions to compare, each a box to tick; Compare once two or more are ticked.</summary>
    private static IEnumerable<(SessionSummary Session, SessionName Name)> Named(IReadOnlyList<SessionSummary> saved)
    {
        var newest = saved.OrderByDescending(s => s.CreatedUtc, StringComparer.Ordinal).ToList();
        // Entry 495: a pool is named a pooled set of N sheets, with its newest sheet's date; a session as entry 295 names it.
        return newest.Zip(SessionNames.For(newest)).Select(x => x.First.Id < 0
            ? (x.First, new SessionName(SessionPools.Called(x.First), x.Second.When, x.First.SheetName.Contains(", ", StringComparison.Ordinal) ? x.First.SheetName[(x.First.SheetName.IndexOf(", ", StringComparison.Ordinal) + 2)..] : "pictures"))
            : x);
    }

    /// <summary>The line beneath a session's name: the date where the name does not already carry it, the sheet, the shots, the mean radius.</summary>
    internal static string Detail(SessionSummary s, SessionName name, UnitSettings units) =>
        string.Join(" · ", new[]
        {
            name.Name.Contains(name.When, StringComparison.Ordinal) ? null : name.When,
            name.Sheet,
            s.ShotCount.ToString(CultureInfo.InvariantCulture) + " shots",
            SessionListing.MeanRadius(s, units) is { } mr ? "mean radius " + mr : null, // GitHub issue 2, point 4: an angle where the distance is known
        }.OfType<string>());

    private Control Choose(IReadOnlyList<SessionSummary> saved, List<long> chosen)
    {
        var units = Phone.Settings.LoadUnits();
        var column = new StackPanel { Spacing = 8, Children = { Screens.Title("Compare loads"), Screens.Line(ChooseWords) } };
        var compare = Screens.Primary("Compare", () =>
        {
            // Entry 495 section 5: a chosen pool is one group beside the sessions.
            var records = SessionPools.Chosen(PhoneAnalysis.Store(), units, chosen);
            Content = new ComparePage(records, units, () => Content = Choose(saved, chosen), () => Content = List());
        }).Id("sessions-compare-chosen");
        compare.IsEnabled = chosen.Count >= 2;
        column.Children.Add(TickList(Named(saved), chosen, units, () => compare.IsEnabled = chosen.Count >= 2));
        column.Children.Add(compare);
        // Report 57's suggestion, Alan's yes to the general case (2026-11-24), on the phone: Pool the chosen takes any sheets, read by the
        // computer's own planner; the pooled group is saved as a pool and opens as one, as a set's does.
        var refused = new Border { Classes = { PhoneStyles.Card, PhoneStyles.Warn }, IsVisible = false };
        column.Children.Add(Screens.Choice("Pool the chosen", () => PoolChosen(saved, chosen, refused, () => Content = Choose(saved, chosen))).Id("sessions-pool-chosen"));
        column.Children.Add(Screens.Quiet(PoolChosenWords));
        column.Children.Add(refused);
        column.Children.Add(Screens.BackButton("Back to Sessions", () => Content = List()).Id("sessions-back"));
        return Screens.Page(column);
    }

    /// <summary>The sessions as boxes to tick, kept in <paramref name="chosen"/> in the order ticked (entry 521).</summary>
    private static Border TickList(IEnumerable<(SessionSummary Session, SessionName Name)> named, List<long> chosen, UnitSettings units, Action changed)
    {
        var rows = new StackPanel { Spacing = 4 };
        foreach (var (s, name) in named)
        {
            var box = new CheckBox
            {
                IsChecked = chosen.Contains(s.Id),
                MinHeight = Screens.Touch,
                Content = new StackPanel { Children = { Screens.Line(name.Name), Screens.Quiet(Detail(s, name, units)) } },
            }.Id(string.Create(CultureInfo.InvariantCulture, $"sessions-choose-{s.Id}"));
            box.IsCheckedChanged += (_, _) =>
            {
                // Entry 521: kept in the order ticked, which Compare loads letters them by and Pool the chosen reads them in.
                SessionPools.Tick(chosen, s.Id, box.IsChecked == true);
                changed();
            };
            rows.Children.Add(box);
        }

        return new Border { Child = rows, Classes = { PhoneStyles.Card } };
    }

    /// <summary>
    /// Suggestion 81 (Alan's yes, 2026-12-11): Sessions' Pool sheets, the saved sheets to tick (a pooled set is not offered, as Pool the
    /// chosen leaves one out) and Pool the chosen as the page's own button. <paramref name="refused"/> is where a refusal is said.
    /// </summary>
    private Control PoolList(IReadOnlyList<SessionSummary> saved, List<long> chosen, out Border refused)
    {
        var units = Phone.Settings.LoadUnits();
        var column = new StackPanel { Spacing = 8, Children = { Screens.Title("Pool sheets"), Screens.Line(PoolSheetsWords) } };
        column.Children.Add(TickList(Named(saved).Where(x => x.Session.Id > 0), chosen, units, () => { }));
        var said = new Border { Classes = { PhoneStyles.Card, PhoneStyles.Warn }, IsVisible = false };
        refused = said;
        column.Children.Add(Screens.Primary("Pool the chosen", () => PoolChosen(saved, chosen, said, () => Content = PoolList(saved, chosen, out _))).Id("sessions-pool-sheets-pool"));
        column.Children.Add(Screens.Quiet(PoolChosenWords));
        column.Children.Add(said);
        column.Children.Add(Screens.BackButton("Back to Sessions", () => Content = List()).Id("sessions-pool-sheets-back"));
        return Screens.Page(column);
    }

    /// <summary>
    /// Suggestion 81: the saved sheets open as targets, handed over by the open targets' Pool these, ticked on Pool sheets in the order they
    /// were opened and pooled at once; a refusal stays on that list with them ticked, to change.
    /// </summary>
    internal void PoolSheets(IReadOnlyList<long> sheets)
    {
        IReadOnlyList<SessionSummary> saved;
        try
        {
            var store = PhoneAnalysis.Store();
            saved = SessionPools.Merged(store.List(), SessionPools.Rows(store, Phone.Settings.LoadUnits()).Select(p => p.Row));
        }
        catch (Microsoft.Data.Sqlite.SqliteException e)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "session.list", e);
            return;
        }

        var chosen = sheets.Where(id => saved.Any(s => s.Id == id)).ToList();
        Content = PoolList(saved, chosen, out var refused);
        PoolChosen(saved, chosen, refused, () => Content = PoolList(saved, chosen, out _));
    }

    /// <summary>Above Sessions' Pool sheets list.</summary>
    internal const string PoolSheetsWords = "Choose the sheets to read as one group, then Pool the chosen. Sheets of one set count by their codes, whichever order you tick them in.";

    /// <summary>Entry 521: the phone's Compare loads asks for the sessions in the order they are to be lettered.</summary>
    internal const string ChooseWords = "Choose two or more sessions, in the order you want them lettered A, B, C.";

    /// <summary>Under Pool the chosen on the phone, as beside it on the computer.</summary>
    internal const string PoolChosenWords = "Pool the chosen reads two or more sheets as one group, each shot about its own bull; the sheets of a set count by their codes.";

    /// <summary>
    /// The sessions ticked pooled (pooled sets ticked are left out, as on the computer): a refusal said in amber under the button, a loose sheet
    /// that could stand in for several of a set's sheets asked about one at a time, and otherwise the pool saved and opened.
    /// </summary>
    private void PoolChosen(IReadOnlyList<SessionSummary> saved, List<long> chosen, Border refused, Action back)
    {
        var store = PhoneAnalysis.Store();
        // Entry 521: in the order ticked, as Pool the chosen says.
        var records = chosen.Where(id => id > 0 && saved.Any(s => s.Id == id)).Select(id => store.Get(id)).OfType<SessionRecord>().ToList();
        var plan = ChosenPools.Plan(records);
        DiagnosticLog.Info("sessions.pool.chosen", ("sheets", records.Count), ("kind", plan.Kind.ToString()));
        switch (plan.Kind)
        {
            case ChosenPoolKind.Refused:
                refused.Child = Screens.Line(plan.Words!).Id("sessions-pool-refused");
                refused.IsVisible = true;
                return;
            case ChosenPoolKind.StandIn:
                PlaceStandIns(plan, new int?[records.Count], 0, back);
                return;
            default:
                OpenChosenPool(plan, plan.Kind == ChosenPoolKind.Mixed ? SessionPools.Choices(pictures: true) : SessionPools.Choices(pictures: false));
                return;
        }
    }

    /// <summary>Entry 512 on the phone: each loose sheet given its place, asking which where several of the set's sheets are missing.</summary>
    private void PlaceStandIns(ChosenPlan plan, int?[] numbers, int j, Action back)
    {
        var standIn = plan.StandIn!;
        if (j == standIn.Loose.Count)
        {
            OpenChosenPool(plan, SessionPools.Choices(pictures: false, numbers));
            return;
        }

        int at = standIn.Loose[j];
        var free = standIn.Places.Where(k => !numbers.Contains(k)).ToList();
        if (free.Count == 1)
        {
            numbers[at] = free[0];
            PlaceStandIns(plan, numbers, j + 1, back);
            return;
        }

        string name = SessionNames.For(plan.Records)[at].Name;
        var column = new StackPanel { Spacing = 8, Children = { Screens.Title(PoolRefusal.WhichSheetTitle), Screens.Line(PoolRefusal.WhichSheetWhy(name, standIn.Set.Name)) } };
        foreach (int k in free)
        {
            column.Children.Add(Screens.Choice(PoolRefusal.SheetChoice(k), () =>
            {
                numbers[at] = k;
                DiagnosticLog.Info("sessions.pool.stand-in", ("place", k + 1), ("asked", true));
                PlaceStandIns(plan, numbers, j + 1, back);
            }).Id($"sessions-pool-sheet-{k + 1}"));
        }

        column.Children.Add(Screens.BackButton("Back to the sessions chosen", back).Id("sessions-pool-which-back"));
        Content = Screens.Page(column);
    }

    /// <summary>The chosen sheets saved as a pool and opened from it, as a saved pool's row opens.</summary>
    private void OpenChosenPool(ChosenPlan plan, string choices)
    {
        if (PhonePools.Save([.. plan.Records.Select(r => r.Id)], choices, null) is not { } pool)
        {
            return;
        }

        var (result, _) = PhonePools.Open(pool.Id);
        if (result is not null)
        {
            Content = Opened(new ResultView(result, new ShotSetup(result.State.Calibre, result.State.ShotDistanceInches), Phone.Settings.LoadUnits(), ToList));
        }
    }

    /// <summary>Entry 219 item A5: a session file from the phone's files, a share, email or USB, opened as a session of its own.</summary>
    private async Task OpenFile(TextBlock said)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage)
        {
            return;
        }

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Open a GroupLab session file", AllowMultiple = false });
        if (files.Count == 0)
        {
            return;
        }

        await using var from = await files[0].OpenReadAsync();
        using var copy = new MemoryStream();
        await from.CopyToAsync(copy);
        copy.Position = 0;
        var units = Phone.Settings.LoadUnits();
        // Entry 495: a pooled set's file has the same ending; it brings its sheets in and opens the pool.
        if (PoolPackage.IsPool(copy))
        {
            var (pool, poolSaid) = PhonePools.OpenFile(copy);
            said.Text = poolSaid ?? "";
            if (pool is not null)
            {
                Content = Opened(new ResultView(pool, new ShotSetup(pool.State.Calibre, pool.State.ShotDistanceInches), units, ToList));
            }

            return;
        }

        var (result, why) = SessionFiles.Open(copy, units);
        if (result is null)
        {
            said.Text = why ?? "";
            return;
        }

        Content = Opened(new ResultView(result, new ShotSetup(result.State.Calibre, result.State.ShotDistanceInches), units, ToList));
    }

    /// <summary>Entry 278 section 2: shots from any program's CSV, through GroupLab's guesses at what each column is.</summary>
    private async Task ImportCsv(TextBlock said)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage)
        {
            return;
        }

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Import shots from one or more CSV files", AllowMultiple = true });
        if (files.Count == 0)
        {
            return;
        }

        // Entry 374 section 4: several files with the same columns are put together as one group, as on the computer.
        var read = new List<(string Name, CsvTable Table)>();
        foreach (var file in files)
        {
            try
            {
                await using var from = await file.OpenReadAsync();
                using var reader = new StreamReader(from);
                read.Add((file.Name, ShotCsv.Read(await reader.ReadToEndAsync())));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
            {
                ProblemSheet.Stop(said, said, "That file could not be read", $"{file.Name} could not be read as CSV: " + e.Message);
                return;
            }
        }

        var (table, refused) = ShotCsv.Pool(read);
        if (table is null)
        {
            ProblemSheet.Stop(said, said, "The files could not be put together", refused!);
            return;
        }

        string name = read.Count == 1 ? read[0].Name : $"{read.Count} files put together";
        var units = Phone.Settings.LoadUnits();
        Content = new CsvImportPage(table, name, () => Content = List(),
            result => Content = Opened(new ResultView(result, new ShotSetup(null, result.State.ShotDistanceInches), units, ToList)));
    }

    private void Open(long id, TextBlock? said = null)
    {
        // Entry 495: a pool's row opens the pooled group from its sheets as they are now.
        if (SessionPools.PoolOf(id) is { } poolId)
        {
            var (pool, poolSaid) = PhonePools.Open(poolId);
            if (pool is null)
            {
                if (said is not null)
                {
                    said.Text = poolSaid;
                }

                return;
            }

            Content = Opened(new ResultView(pool, new ShotSetup(pool.State.Calibre, pool.State.ShotDistanceInches), Phone.Settings.LoadUnits(), ToList));
            return;
        }

        // A session already open is switched to, as it was left, rather than opened twice, where two copies would save over each other.
        if (Shell.Current is { } shell && ReferenceEquals(shell.PageContent, this) && shell.Targets.Find(id) is { } open)
        {
            shell.SwitchTo(open);
            return;
        }

        if (PhoneAnalysis.Store().Get(id) is not { } record)
        {
            return;
        }

        MarkingState state;
        try
        {
            (state, _) = MarkingFile.Read(record.MarkingJson);
        }
        catch (MarkingFileException e)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "session.open", e);
            return;
        }

        // Entry 383: a marking holds its photo's file name only; the photo itself is where this device's record says.
        state = state with { ImagePath = record.ImagePath ?? state.ImagePath };
        var definition = record.DefinitionJson is { } json ? GltdJsonReader.Read(System.Text.Encoding.UTF8.GetBytes(json)).Definition : null;
        DiagnosticLog.Info("session.open", ("session", id.ToString(CultureInfo.InvariantCulture)));
        Content = Opened(new ResultView(new PhoneResult(state, definition, null, id), new ShotSetup(state.Calibre, state.ShotDistanceInches), Phone.Settings.LoadUnits(), ToList));
    }
}
