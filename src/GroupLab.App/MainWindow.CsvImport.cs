using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Core.Marking;

namespace GroupLab.App;

/// <summary>
/// Shot coordinates in and out as CSV, NOTES-FROM-PLANNING.md entry 169 section 8. The first outside user could not see what the JSON
/// export was for in any other program; a spreadsheet reads CSV. Import takes any program's CSV through one mapping step, which column is
/// across, which is up and down, and what unit, so no format is named or assumed.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly (string Name, CoordinateUnit Unit)[] ImportUnits =
    [
        ("inches", CoordinateUnit.Inch), ("millimeters", CoordinateUnit.Millimetre), ("centimeters", CoordinateUnit.Centimetre), ("MOA", CoordinateUnit.Moa), ("mil", CoordinateUnit.Mil),
    ];

    /// <summary>Writes the shots as CSV, one row per shot, for spreadsheets and other tools.</summary>
    private async Task WriteCsv(string path)
    {
        await File.WriteAllTextAsync(path, ShotCsv.Write(session.State, plotDefinition?.Name));
        status.Text = "Exported the shot coordinates to " + path;
        DiagnosticLog.Info("file.save", [.. DiagnosticLog.File(path), ("kind", "csv"), ("shots", session.State.Shots.Count)]);
    }

    private async Task ImportCsvDialog()
    {
        DiagnosticLog.Info("dialog.open", ("dialog", "import-csv"));
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import shot coordinates from one or more CSV files",
            AllowMultiple = true,
            FileTypeFilter = [new FilePickerFileType("CSV") { Patterns = ["*.csv", "*.txt"] }, FilePickerFileTypes.All],
        });
        var paths = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count == 0)
        {
            return;
        }

        // Entry 374 section 4: several files with the same columns are put together as one group, shots from many sheets in one analysis.
        var read = new List<(string Name, CsvTable Table)>();
        foreach (string path in paths)
        {
            try
            {
                read.Add((Path.GetFileName(path), ShotCsv.Read(await File.ReadAllTextAsync(path))));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
            {
                Failed("The file could not be read", $"{Path.GetFileName(path)} could not be read as CSV: " + e.Message);
                return;
            }
        }

        var (table, refused) = ShotCsv.Pool(read);
        if (table is null)
        {
            Failed("The files could not be put together", refused!);
            return;
        }

        await ShowMapping(table, read.Count == 1 ? read[0].Name : $"{read.Count} files put together");
    }

    /// <summary>
    /// The mapping step: which column is across, which is up and down, the unit, which way is up, where the numbers are measured from, and
    /// the distance for an angle. Every choice starts from GroupLab's guess (entry 278 section 2, the phone's CSV B), and one it could not
    /// guess starts empty and says so.
    /// </summary>
    internal async Task ShowMapping(CsvTable table, string name)
    {
        var guess = CsvGuess.For(table, name);
        var columns = table.Headers.Select((h, i) => string.IsNullOrWhiteSpace(h) ? $"column {i + 1}" : h).ToList();
        var across = new ComboBox { ItemsSource = columns, SelectedIndex = guess.Across.Value ?? -1, MinWidth = 220 };
        var upDown = new ComboBox { ItemsSource = columns, SelectedIndex = guess.UpDown.Value ?? -1, MinWidth = 220 };
        var unit = new ComboBox { ItemsSource = ImportUnits.Select(u => u.Name).ToList(), SelectedIndex = guess.Unit.Value is { } u ? Array.FindIndex(ImportUnits, x => x.Unit == u) : -1, MinWidth = 220 };
        var upPositive = new CheckBox { Content = Wrapped("A larger number is higher on the target"), IsChecked = guess.UpIsPositive.Value ?? true };
        var origin = new ComboBox { ItemsSource = new[] { "the point of aim", "the group's own center" }, SelectedIndex = guess.FromGroupCentre.Value is { } c ? (c ? 1 : 0) : -1, MinWidth = 220 };
        var distance = new TextBox { Text = session.State.ShotDistanceInches is { } d ? (d / 36).ToString("0.#", CultureInfo.InvariantCulture) : "", PlaceholderText = "yards", Width = 100 };
        var problem = new TextBlock { TextWrapping = TextWrapping.Wrap, Classes = { AppStyles.Alert } };
        var dialog = new Window
        {
            Title = "Import shot coordinates",
            Width = 520,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var body = new StackPanel { Margin = Tokens.SectionPadding, Spacing = Tokens.Space8 };
        body.Children.Add(new TextBlock { Text = $"{name}: {table.Rows.Count} rows. Which columns hold the shots?", TextWrapping = TextWrapping.Wrap });
        body.Children.Add(Note("GroupLab's guesses, to check: " + string.Join(" ", guess.Lines)));
        // Entry 447 section 2: each choice is named by the words beside it, as a screen reader reads it.
        TextBlock Label(string words, Control named)
        {
            var label = new TextBlock { Text = words, Width = 110, VerticalAlignment = VerticalAlignment.Center };
            Avalonia.Automation.AutomationProperties.SetLabeledBy(named, label);
            return label;
        }

        body.Children.Add(Row(Label("Across", across), across));
        body.Children.Add(Row(Label("Up and down", upDown), upDown));
        body.Children.Add(Row(Label("Unit", unit), unit));
        body.Children.Add(upPositive);
        body.Children.Add(Row(Label("Measured from", origin), origin));
        Avalonia.Automation.AutomationProperties.SetName(distance, "Shot at, in yards, needed for mil or MOA");
        body.Children.Add(Row(new TextBlock { Text = "Shot at", Width = 110, VerticalAlignment = VerticalAlignment.Center }, distance, new TextBlock { Text = "yards, needed for mil or MOA", VerticalAlignment = VerticalAlignment.Center, Classes = { AppStyles.Secondary } }));
        // Suggestion 83: the shot distances set most recently, in yards as this box is; a click fills it.
        var recentYards = new WrapPanel { ItemSpacing = Tokens.Space8, LineSpacing = 4, Margin = new Thickness(110, 0, 0, 0) };
        foreach (double inches in settingsStore.LoadRecentDistances())
        {
            string yardsText = (inches / 36).ToString("0.#", CultureInfo.InvariantCulture);
            recentYards.Children.Add(Button(yardsText + " yd", () => distance.Text = yardsText));
        }

        if (recentYards.Children.Count > 0)
        {
            body.Children.Add(recentYards);
        }
        body.Children.Add(Note("Each row is one shot. Rows without two numbers, such as a total line, are left out and counted."));
        body.Children.Add(problem);
        body.Children.Add(Row(
            Button("Import", () =>
            {
                double? yards = double.TryParse(distance.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double y) && y > 0 ? y : null;
                settingsStore.RememberDistance(yards * 36); // suggestion 83
                if (unit.SelectedIndex < 0 || origin.SelectedIndex < 0)
                {
                    problem.Text = unit.SelectedIndex < 0 ? "Choose the unit the numbers are in." : "Choose where the numbers are measured from.";
                    return;
                }

                if (ImportShots(table, across.SelectedIndex, upDown.SelectedIndex, ImportUnits[unit.SelectedIndex].Unit, upPositive.IsChecked == true, yards * 36, origin.SelectedIndex == 1) is { } refused)
                {
                    problem.Text = refused;
                    return;
                }

                dialog.Close();
            }),
            Button("Cancel", dialog.Close)));
        dialog.Content = new ScrollViewer { Content = body };
        await dialog.ShowDialog(this);
    }

    /// <summary>
    /// Makes a marking from a mapped table and shows its analysis, asking first where the current sheet has unsaved work. Returns why nothing
    /// was imported, or null.
    /// </summary>
    internal string? ImportShots(CsvTable table, int across, int upDown, CoordinateUnit unit, bool upIsPositive, double? distanceInches, bool fromGroupCentre = false)
    {
        if (across < 0 || upDown < 0 || across == upDown)
        {
            return "Choose two different columns, one across and one up and down.";
        }

        IReadOnlyList<Core.Imaging.PointD> offsets;
        int skipped;
        try
        {
            (offsets, skipped) = ShotCsv.Shots(table, across, upDown, unit, upIsPositive, distanceInches);
        }
        catch (ArgumentException e)
        {
            return e.Message;
        }

        if (offsets.Count == 0)
        {
            return "No row has a number in both of those columns.";
        }

        Leaving(() =>
        {
            ClearSheet(ShotCsv.Marking(offsets, distanceInches, fromGroupCentre));
            DiagnosticLog.Info("file.import", ("kind", "csv"), ("shots", offsets.Count), ("skipped", skipped));
            Analyse();
            status.Text = string.Create(CultureInfo.InvariantCulture, $"Imported {offsets.Count} shots") + (skipped > 0 ? string.Create(CultureInfo.InvariantCulture, $", leaving out {skipped} rows without two numbers") : "") + ". There is no image, so the figures are the whole of it" + (fromGroupCentre ? "; measured from the group's center, they say nothing about where it landed from the aim." : ".")
                // Question 34 (entry 386 section 5): rows from several sheets, measured each from its own center first.
                + (Core.Statistics.PooledSpread.OfTable(table, across, upDown, offsets) is { } pooled ? " " + pooled.Words() : "");
        });
        return null;
    }
}
