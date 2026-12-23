using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Marking;
using GroupLab.Core.Statistics;
using GroupLab.Core.Updates;
using GroupLab.Core.Reporting;

namespace GroupLab.App;

/// <summary>
/// The application's remembered settings, NOTES-FROM-PLANNING.md entry 25 section 1: the unit choice, defaulted from the system's region
/// on first run and remembered once made, in a small JSON file of its own. Nothing in a marking depends on it.
/// </summary>
public sealed class AppSettingsStore(string path)
{
    /// <summary>The settings file in the user's application data folder.</summary>
    public static AppSettingsStore Default { get; } = new(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GroupLab", "settings.json"));

    public string Path { get; } = path;

    /// <summary>
    /// The database beside the settings, NOTES-FROM-PLANNING.md entry 112 section 1: <c>grouplab.db</c> beside <c>settings.json</c>, and for a
    /// settings file of any other name, that name with <c>.db</c>, so each test's settings have a database of their own.
    /// </summary>
    public string DatabasePath => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path) ?? ".",
        System.IO.Path.GetFileNameWithoutExtension(Path) == "settings" ? "grouplab.db" : System.IO.Path.GetFileNameWithoutExtension(Path) + ".db");

    /// <summary>The record book from before the database, <c>records.json</c> beside <c>settings.json</c>, named after any other settings file likewise.</summary>
    public string RecordsPath => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path) ?? ".",
        System.IO.Path.GetFileNameWithoutExtension(Path) == "settings" ? "records.json" : System.IO.Path.GetFileNameWithoutExtension(Path) + ".records.json");

    /// <summary>
    /// The person's own sheets, NOTES-FROM-PLANNING.md entry 112 section 3: a <c>sheets</c> folder beside <c>settings.json</c>, and for a settings
    /// file of any other name, that name with <c>.sheets</c>.
    /// </summary>
    public string SheetsFolder => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path) ?? ".",
        System.IO.Path.GetFileNameWithoutExtension(Path) == "settings" ? "sheets" : System.IO.Path.GetFileNameWithoutExtension(Path) + ".sheets");

    /// <summary>The remembered units, or on first run the default for the system's region.</summary>
    /// <summary>
    /// Entry 232: where the region comes from when .NET cannot say. The phone runs with invariant globalization, so its region reads as
    /// none and a US phone started in metric; the Android application sets this to the phone's own locale.
    /// </summary>
    public static Func<string?>? RegionSource { get; set; }

    public UnitSettings LoadUnits()
    {
        try
        {
            if (File.Exists(Path) && JsonNode.Parse(File.ReadAllText(Path)) is JsonObject file
                && Enum.TryParse((string?)file["linear"], out LinearUnit linear) && Enum.IsDefined(linear)
                && Enum.TryParse((string?)file["angular"], out AngularUnit angular) && UnitSettings.AngularChoices.Contains(angular)
                && Enum.TryParse((string?)file["distance"], out DistanceUnit distance) && Enum.IsDefined(distance))
            {
                return new UnitSettings(linear, angular, distance);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // An unreadable settings file is the same as none: fall back to the region's default, and say so in the log (entry 41 section 3).
            DiagnosticLog.Exception(LogLevel.Warn, "settings.read", ex, ("setting", "units"), ("fallback", "the region's default"));
        }

        return UnitSettings.ForRegion(Region());
    }

    /// <summary>The system's region as two letters, from <see cref="RegionSource"/> where it is set and .NET otherwise, or null when neither knows.</summary>
    public static string? Region()
    {
        string? region = RegionSource?.Invoke();
        try
        {
            region ??= RegionInfo.CurrentRegion.TwoLetterISORegionName;
        }
        catch (ArgumentException ex)
        {
            // No region is known, so the defaults are metric and A4.
            DiagnosticLog.Exception(LogLevel.Warn, "settings.region", ex, ("fallback", "metric"));
        }

        return region;
    }

    /// <summary>
    /// Entry 246: the countries that print on Letter rather than A4, for a first choice of paper. The phone's Targets screen offered A4 to a
    /// US phone, because it asked .NET for the region, which the phone's invariant globalization leaves empty.
    /// </summary>
    public static bool LetterRegion(string? region) =>
        region is not null && new[] { "US", "CA", "MX", "PH", "CL", "CO", "VE", "PR", "GT", "CR", "DO", "PA", "SV", "NI", "BO" }.Contains(region.ToUpperInvariant());

    /// <summary>Remembers the units. Returns false if the file could not be written, in which case the choice lasts until the application closes.</summary>
    public bool SaveUnits(UnitSettings units)
    {
        ArgumentNullException.ThrowIfNull(units);
        return Save(file =>
        {
            file["linear"] = units.Linear.ToString();
            file["angular"] = units.Angular.ToString();
            file["distance"] = units.Distance.ToString();
        });
    }

    /// <summary>
    /// Entry 294 section 1: the first run's "Is your scope in mil or MOA?", or <see cref="ScopeAnswer.Unset"/> until it is answered. It is
    /// asked of an existing install too, once, because the angle it has was guessed from the region.
    /// </summary>
    public ScopeAnswer LoadScopeAnswer() =>
        Read(file => Enum.TryParse((string?)file["scope"], out ScopeAnswer answer) && Enum.IsDefined(answer) ? answer : ScopeAnswer.Unset);

    /// <summary>
    /// Keeps the first run's answer: mil or MOA becomes the scope unit in Settings; "Both" keeps the unit Settings has and remembers that each
    /// rifle decides for itself. The length chosen beside it, inches or millimeters, becomes the length unit, with yards or meters beside it.
    /// </summary>
    public bool SaveScopeAnswer(ScopeAnswer answer, LinearUnit? length = null)
    {
        var units = LoadUnits();
        units = answer switch
        {
            ScopeAnswer.Mil => units with { Angular = AngularUnit.Mrad },
            ScopeAnswer.Moa => units with { Angular = AngularUnit.Moa },
            _ => units,
        };
        if (length is { } chosen)
        {
            units = units with { Linear = chosen, Distance = chosen == LinearUnit.Inch ? DistanceUnit.Yard : DistanceUnit.Metre };
        }

        return SaveUnits(units) && Save(file => file["scope"] = answer.ToString());
    }

    /// <summary>The length the first run offers first beside the scope question: inches where the region measures in inches, millimeters elsewhere.</summary>
    public static LinearUnit LengthForRegion(string? region) => UnitSettings.ForRegion(region).Linear == LinearUnit.Inch ? LinearUnit.Inch : LinearUnit.Millimetre;

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 189 section 3: a group's size is shown first as an angle where the distance is known, and this puts the
    /// size on the paper first instead, for a shooter who only ever shoots one distance. Off unless chosen.
    /// </summary>
    public bool LoadSizeOnPaperFirst() => Read(file => (bool?)file["sizeOnPaperFirst"]) ?? false;

    public bool SaveSizeOnPaperFirst(bool first) => Save(file => file["sizeOnPaperFirst"] = first);

    /// <summary>Entry 204 section 1.4: the composite plot's toggles, remembered; <see cref="PlotMarks.Default"/> until one is changed.</summary>
    public PlotMarks LoadPlotMarks() => Read(file => file["plotMarks"] is JsonObject o
        ? new PlotMarks((bool?)o["cep50"] ?? true, (bool?)o["cep90"] ?? true, (bool?)o["cep95"] ?? false, (bool?)o["spread"] ?? true,
            (bool?)o["cep99"] ?? false, (double?)o["cepPercent"] is { } p and >= PlotMarks.LeastPercent and <= PlotMarks.MostPercent ? p : null,
            (bool?)o["velocityBand"] ?? true, (bool?)o["hideLeftOut"] ?? false)
        : null) ?? PlotMarks.Default;

    /// <summary>Entry 210 section 2.1: whether the composite plot shows the whole target rather than the group; the group until chosen.</summary>
    public bool LoadPlotWholeTarget() => Read(file => (bool?)file["plotWholeTarget"]) ?? false;

    public bool SavePlotWholeTarget(bool whole) => Save(file => file["plotWholeTarget"] = whole);

    public bool SavePlotMarks(PlotMarks shown) => Save(file => file["plotMarks"] = new JsonObject
    {
        ["cep50"] = shown.Cep50,
        ["cep90"] = shown.Cep90,
        ["cep95"] = shown.Cep95,
        ["spread"] = shown.Spread,
        ["cep99"] = shown.Cep99,
        ["cepPercent"] = shown.CustomPercent,
        ["velocityBand"] = shown.VelocityBand,
        ["hideLeftOut"] = shown.HideLeftOut,
    });

    /// <summary>The remembered theme, NOTES-FROM-PLANNING.md entry 42 section 2: dark, light, or following the system, which is the default.</summary>
    public ThemeChoice LoadTheme()
    {
        try
        {
            if (File.Exists(Path) && JsonNode.Parse(File.ReadAllText(Path)) is JsonObject file
                && Enum.TryParse((string?)file["theme"], out ThemeChoice theme) && Enum.IsDefined(theme))
            {
                return theme;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // An unreadable settings file is the same as none: follow the system.
            DiagnosticLog.Exception(LogLevel.Warn, "settings.read", ex, ("setting", "theme"), ("fallback", "follow system"));
        }

        return ThemeChoice.System;
    }

    /// <summary>Remembers the theme. Returns false if the file could not be written, in which case the choice lasts until the application closes.</summary>
    public bool SaveTheme(ThemeChoice theme) => Save(file => file["theme"] = theme.ToString());

    /// <summary>Whether DEBUG lines are logged, NOTES-FROM-PLANNING.md entry 41 section 3. Off unless chosen.</summary>
    /// <summary>Entry 468 section 2.2: the distance a new target starts with, or null for the last one used (today's behaviour).</summary>
    public double? LoadNewTargetDistance() => Read(file => file["newTargetDistance"]?.GetValueKind() == JsonValueKind.Number ? (double?)file["newTargetDistance"]!.GetValue<double>() : null);

    public bool SaveNewTargetDistance(double? inches) => Save(file =>
    {
        if (inches is { } fixedInches && fixedInches > 0)
        {
            file["newTargetDistance"] = fixedInches;
        }
        else
        {
            file.Remove("newTargetDistance");
        }
    });

    /// <summary>Entry 468 section 2.2: what a new target's rounds fired start as on the computer; asked for, as today, unless chosen.</summary>
    public RoundsStart LoadNewTargetRounds() => Read<RoundsStart?>(file => Enum.TryParse((string?)file["newTargetRounds"], out RoundsStart rounds) && Enum.IsDefined(rounds) ? rounds : null)
        ?? RoundsStart.Ask;

    public bool SaveNewTargetRounds(RoundsStart rounds) => Save(file => file["newTargetRounds"] = rounds.ToString());

    /// <summary>Entry 468 section 2.2: whether a new target is given the last rifle and load used; none, as today, unless chosen.</summary>
    public bool LoadNewTargetEquipment() => Read(file => (string?)file["newTargetEquipment"] == "LastUsed");

    public bool SaveNewTargetEquipment(bool lastUsed) => Save(file => file["newTargetEquipment"] = lastUsed ? "LastUsed" : "None");

    /// <summary>Entry 468 section 2.2: Letter or A4 for the sheets GroupLab prints and designs, or null for the region's own.</summary>
    public bool? LoadPaperLetter() => Read(file => (string?)file["paper"] switch { "Letter" => (bool?)true, "A4" => false, _ => null });

    public bool SavePaperLetter(bool letter) => Save(file => file["paper"] = letter ? "Letter" : "A4");

    /// <summary>The paper back to the region's own, as "Put this page back as it came" does.</summary>
    public bool ForgetPaper() => Save(file => file.Remove("paper"));

    /// <summary>The paper chosen in the settings showing, set by the computer's window and the phone at their start.</summary>
    public static Func<bool?>? PaperSource { get; set; }

    /// <summary>Entry 468 section 2.2: whether GroupLab's sheets are Letter: the paper chosen in Settings, else the region's (entry 246).</summary>
    public static bool LetterPaper() => PaperSource?.Invoke() ?? LetterRegion(Region());

    /// <summary>
    /// Entry 468 section 2.3: whether the camera starts in Manual. Until it is chosen the camera starts as it was last left, as it always
    /// has, which is Guided on a new install.
    /// </summary>
    public bool LoadCameraStartsManual() => Read(file => (string?)file["cameraStarts"] switch
    {
        "Manual" => true,
        "Guided" => false,
        _ => file["captureManual"]?.GetValueKind() == JsonValueKind.True,
    });

    public bool SaveCameraStartsManual(bool manual) => Save(file => file["cameraStarts"] = manual ? "Manual" : "Guided");

    /// <summary>Entry 468 section 2.3: a sound when the camera takes the picture; on unless turned off, and always where the phone requires it.</summary>
    public bool LoadShutterSound() => Read(file => (bool?)file["shutterSound"]) ?? true;

    /// <summary>Entry 499 section 2: whether a new impact snaps to the hole near it; on unless turned off.</summary>
    public bool LoadSnapToHoles() => Read(file => (bool?)file["snapToHoles"]) ?? true;

    public bool SaveSnapToHoles(bool on) => Save(file => file["snapToHoles"] = on);

    public bool SaveShutterSound(bool on) => Save(file => file["shutterSound"] = on);

    /// <summary>Entry 468 section 2.4: whether the analysis opens with every figure, the folded ones open too; the main figures, as today, unless chosen.</summary>
    public bool LoadEveryFigure() => Read(file => (string?)file["analysisOpens"] == "Every");

    public bool SaveEveryFigure(bool every) => Save(file => file["analysisOpens"] = every ? "Every" : "Main");

    /// <summary>Entry 468 section 2.6: the computer's text size; Normal, today's fixed sizes, unless chosen.</summary>
    public TextSizeChoice LoadTextSize() => Read<TextSizeChoice?>(file => Enum.TryParse((string?)file["textSize"], out TextSizeChoice size) && Enum.IsDefined(size) ? size : null)
        ?? TextSizeChoice.Normal;

    public bool SaveTextSize(TextSizeChoice size) => Save(file => file["textSize"] = size.ToString());

    /// <summary>Entry 468 section 2.6: Reduce motion, following the system unless chosen.</summary>
    public MotionChoice LoadReduceMotion() => Read<MotionChoice?>(file => Enum.TryParse((string?)file["reduceMotion"], out MotionChoice motion) && Enum.IsDefined(motion) ? motion : null)
        ?? MotionChoice.System;

    public bool SaveReduceMotion(MotionChoice motion) => Save(file => file["reduceMotion"] = motion.ToString());

    /// <summary>Entry 468 section 2.1: whether a daily copy of the records is made; on unless turned off, for new and existing installs alike.</summary>
    public bool LoadDailyCopies() => Read(file => (bool?)file["dailyCopies"]) ?? true;

    public bool SaveDailyCopies(bool on) => Save(file => file["dailyCopies"] = on);

    /// <summary>Entry 468 section 1: the Settings category shown last, so Settings opens where it was left.</summary>
    public SettingsCategory LoadSettingsPage() => Read<SettingsCategory?>(file => Enum.TryParse((string?)file["settingsPage"], out SettingsCategory page) && Enum.IsDefined(page) ? page : null)
        ?? SettingsCategory.General;

    public bool SaveSettingsPage(SettingsCategory page) => Save(file => file["settingsPage"] = page.ToString());

    public bool LoadVerbose() => Read(file => file["verboseLogging"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveVerbose(bool verbose) => Save(file => file["verboseLogging"] = verbose);

    /// <summary>
    /// Whether the statistics panel's further figures are open, DESIGN.md section 19: reference material lives one click away in a panel
    /// that remembers it was opened (NOTES-FROM-PLANNING.md entry 73 section 7). Closed unless a person opened it.
    /// </summary>
    public bool LoadMoreFigures() => Read(file => file["moreFiguresOpen"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveMoreFigures(bool open) => Save(file => file["moreFiguresOpen"] = open);

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 1.1: whether the lines from each bull to its holes are drawn. On unless a person turned
    /// "Lines to bulls" off, on the desktop and the phone alike.
    /// </summary>
    public bool LoadLinesToBulls() => Read(file => (bool?)file["linesToBulls"]) ?? true;

    public bool SaveLinesToBulls(bool on) => Save(file => file["linesToBulls"] = on);

    /// <summary>
    /// Whether sighters are analysed, NOTES-FROM-PLANNING.md entry 105 section 8: off unless a person turns it on. Off, they are found and
    /// matched and then set aside; on, they are a group of their own with their own zero readout and review items.
    /// </summary>
    public bool LoadAnalyseSighters() => Read(file => file["analyseSighters"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveAnalyseSighters(bool on) => Save(file => file["analyseSighters"] = on);

    /// <summary>
    /// Whether the work bar, the stage timeline, is shown, entry 105 section 6. Hidden unless a person showed it: a failed stage is still a
    /// prominent error without it, and Show work lights when a stage has failed or degraded.
    /// </summary>
    public bool LoadShowWork() => Read(file => file["showWork"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveShowWork(bool shown) => Save(file => file["showWork"] = shown);

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 439 section 1: the guided demo is offered on the first run once, whatever the answer, and a tour left
    /// part of the way through can start again where it was left.
    /// </summary>
    public bool LoadDemoOffered() => Read(file => file["demoOffered"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveDemoOffered() => Save(file => file["demoOffered"] = true);

    public int LoadDemoStep() => Read(file => file["demoStep"]?.GetValueKind() == JsonValueKind.Number ? file["demoStep"]!.GetValue<int>() : 0);

    public bool SaveDemoStep(int step) => Save(file => file["demoStep"] = step);

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 314 section 1: what the caliber box offers, Calibers, Cartridges or Both; Both until one is chosen. One
    /// setting on the desktop, Android and iOS.
    /// </summary>
    public GroupLab.Core.Marking.CaliberList LoadCaliberList() =>
        Read<GroupLab.Core.Marking.CaliberList?>(file => file["caliberList"]?.GetValueKind() == JsonValueKind.String
            && Enum.TryParse((string?)file["caliberList"], out GroupLab.Core.Marking.CaliberList list) && Enum.IsDefined(list) ? list : null)
        ?? GroupLab.Core.Marking.CaliberList.Both;

    public bool SaveCaliberList(GroupLab.Core.Marking.CaliberList list) => Save(file => file["caliberList"] = list.ToString());

    /// <summary>What the setting is called on every platform, and the one line under it.</summary>
    public const string CaliberListLabel = "Caliber box shows";

    public const string CaliberListSays = "Calibers are bullet diameters, such as .308 (7.62 mm, .30). Cartridges are names, such as 6.5 Creedmoor, each with its diameter. Both shows calibers first, then cartridges as you type.";

    /// <summary>NOTES-FROM-PLANNING.md entry 260: the phone's capture mode as last chosen, Manual or Guided; Guided until one is chosen.</summary>
    public bool LoadCaptureManual() => Read(file => file["captureManual"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveCaptureManual(bool manual) => Save(file => file["captureManual"] = manual);

    /// <summary>Entry 260: the capture screen's torch as last chosen: 0 Auto (the default), 1 On, 2 Off.</summary>
    public int LoadCaptureTorch() => Read(file => file["captureTorch"]?.GetValueKind() == JsonValueKind.Number ? Math.Clamp(file["captureTorch"]!.GetValue<int>(), 0, 2) : 0);

    public bool SaveCaptureTorch(int torch) => Save(file => file["captureTorch"] = torch);

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 291 section 7.5: whether GroupLab Dev keeps every picture of a sitting on the phone; on until turned off.
    /// The Play build never keeps them, whatever this says. Entry 311 section 3 item 2: the iPhone and iPad application has the same switch,
    /// off until turned on (<paramref name="unset"/> false), so nobody's pictures pile up unasked.
    /// </summary>
    public bool LoadKeepSitting(bool unset = true) =>
        Read<bool?>(file => file["keepSitting"] is { } kept ? kept.GetValueKind() != JsonValueKind.False : unset) ?? unset;

    public bool SaveKeepSitting(bool keep) => Save(file => file["keepSitting"] = keep);

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 315 section 4: whether the phone draws its diagnostics over the camera and the reading screen; off until
    /// turned on, in every build.
    /// </summary>
    public bool LoadShowDiagnostics() => Read(file => file["showDiagnostics"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveShowDiagnostics(bool shown) => Save(file => file["showDiagnostics"] = shown);

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 271: every printer profile saved, by name. A profile measured again under the same name replaces the old.
    /// </summary>
    public IReadOnlyList<PrinterProfile> LoadPrinters() => Read(file => file["printers"] is JsonArray all
        ? all.Select(PrinterProfile.FromJson).OfType<PrinterProfile>().ToList()
        : null) ?? [];

    /// <summary>The profile photographs are corrected with: the one chosen, which is the last one saved unless another was chosen since.</summary>
    public PrinterProfile? LoadChosenPrinter() => Read(file => file["printer"]?.GetValueKind() == JsonValueKind.String ? (string?)file["printer"] : null) is { } name
        ? LoadPrinters().FirstOrDefault(p => p.Name == name)
        : null;

    /// <summary>Saves a profile and makes it the one chosen.</summary>
    public bool SavePrinter(PrinterProfile printer) => Save(file =>
    {
        var kept = file["printers"] is JsonArray all ? all.Select(PrinterProfile.FromJson).OfType<PrinterProfile>().Where(p => p.Name != printer.Name).ToList() : [];
        kept.Add(printer);
        file["printers"] = new JsonArray([.. kept.Select(p => (JsonNode)p.ToJson())]);
        file["printer"] = printer.Name;
    });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 365 section C: the target boards measured, each with its four stickers, kept with the rest of the
    /// settings so they travel with them. A board measured again under the same name replaces the old.
    /// </summary>
    public IReadOnlyList<GroupLab.Core.ScaleMarkers.ScaleBoard> LoadBoards() => Read(file => file["boards"] is JsonArray all
        ? all.Select(GroupLab.Core.ScaleMarkers.ScaleBoard.FromJson).OfType<GroupLab.Core.ScaleMarkers.ScaleBoard>().ToList()
        : null) ?? [];

    public bool SaveBoard(GroupLab.Core.ScaleMarkers.ScaleBoard board) => Save(file =>
    {
        var kept = LoadBoardsFrom(file).Where(b => b.Name != board.Name).ToList();
        kept.Add(board);
        file["boards"] = new JsonArray([.. kept.Select(b => (JsonNode)b.ToJson())]);
    });

    public bool ForgetBoard(string name) => Save(file => file["boards"] = new JsonArray([.. LoadBoardsFrom(file).Where(b => b.Name != name).Select(b => (JsonNode)b.ToJson())]));

    private static List<GroupLab.Core.ScaleMarkers.ScaleBoard> LoadBoardsFrom(JsonObject file) => file["boards"] is JsonArray all
        ? [.. all.Select(GroupLab.Core.ScaleMarkers.ScaleBoard.FromJson).OfType<GroupLab.Core.ScaleMarkers.ScaleBoard>()]
        : [];

    /// <summary>
    /// Entry 372: the scale label size loaded in the label printer, remembered so it is never asked for again (Alan: "it is a pain to swap
    /// labels on the printer"), 70 by 80 mm until changed; and the next label's serial, so every label has its own codes.
    /// </summary>
    /// <para>
    /// Entry 386 section 3: once a label printer's check is saved, the size lives in that printer's profile (<see cref="PrinterProfile.LabelSize"/>),
    /// the newest such profile; the settings' own value is only for a printer not checked yet.
    /// </para>
    public (int Width, int Height) LoadLabelSize() => LoadPrinters().LastOrDefault(p => p.LabelSize is not null)?.LabelSize
        ?? Read(file => file["labelSize"] is JsonArray a && a.Count == 2 ? ((int)a[0]!, (int)a[1]!) : ((int, int)?)null) ?? (70, 80);

    /// <summary>The size changed: kept in the label printer's profile where there is one, and in the settings either way.</summary>
    public bool SaveLabelSize(int width, int height) => Save(file =>
    {
        file["labelSize"] = new JsonArray(width, height);
        if (file["printers"] is JsonArray all && all.Select(PrinterProfile.FromJson).LastOrDefault(p => p?.LabelSize is not null) is { } label)
        {
            var kept = all.Select(PrinterProfile.FromJson).OfType<PrinterProfile>().Select(p => p.Name == label.Name ? p with { LabelSize = (width, height) } : p);
            file["printers"] = new JsonArray([.. kept.Select(p => (JsonNode)p.ToJson())]);
        }
    });

    /// <summary>
    /// Entry 382: whether the M834 has a roll or fanfold paper in it, chosen once on the print screen and remembered; a roll until changed,
    /// since that is what Alan prints on.
    /// </summary>
    public GroupLab.Core.Printing.Labels.PaperForm LoadM834Paper() =>
        Read(file => (string?)file["m834Paper"] == "fanfold" ? GroupLab.Core.Printing.Labels.PaperForm.Fanfold : (GroupLab.Core.Printing.Labels.PaperForm?)null) ?? GroupLab.Core.Printing.Labels.PaperForm.Roll;

    public bool SaveM834Paper(GroupLab.Core.Printing.Labels.PaperForm paper) =>
        Save(file => file["m834Paper"] = paper == GroupLab.Core.Printing.Labels.PaperForm.Fanfold ? "fanfold" : "roll");

    public int LoadLabelSerial() => Read(file => (int?)file["labelSerial"]) ?? 1;

    public bool SaveLabelSerial(int next) => Save(file => file["labelSerial"] = next);

    /// <summary>Entry 273: whether the printer check has been offered, at first run or after the first print; it is offered once.</summary>
    public bool LoadPrinterOffered() => Read(file => file["printerOffered"]?.GetValueKind() == JsonValueKind.True);

    public bool SavePrinterOffered() => Save(file => file["printerOffered"] = true);

    /// <summary>
    /// Entry 505 section 1: the iOS version on which the person accepted that a version below iOS 26 has no support and no guarantee, or
    /// null where nobody has; the warning is shown again only when the device's version is no longer this one.
    /// </summary>
    public string? LoadUnsupportedOsAccepted() => Read(file => (string?)file["unsupportedOsAccepted"]);

    public bool SaveUnsupportedOsAccepted(string version) => Save(file => file["unsupportedOsAccepted"] = version);

    /// <summary>
    /// Entry 281 section 2, Alan's choice: how a target is saved. False, the default, is A: by itself as soon as it is changed or accepted.
    /// True is B: with a Save button, and a question before an unsaved target is left or closed.
    /// </summary>
    public bool LoadSaveByHand() => Read(file => file["saveByHand"]?.GetValueKind() == JsonValueKind.True);

    /// <summary>Entry 424 section 2: what the zero correction says of an axis inside the scatter; leave it, and why, unless chosen otherwise.</summary>
    public GroupLab.Core.Marking.InsideScatter LoadInsideScatter() =>
        Read(file => (string?)file["insideScatter"] == nameof(GroupLab.Core.Marking.InsideScatter.ClicksAnyway)
            ? GroupLab.Core.Marking.InsideScatter.ClicksAnyway
            : GroupLab.Core.Marking.InsideScatter.LeaveIt);

    public bool SaveInsideScatter(GroupLab.Core.Marking.InsideScatter rule) => Save(file => file["insideScatter"] = rule.ToString());

    public bool SaveSaveByHand(bool byHand) => Save(file => file["saveByHand"] = byHand);

    /// <summary>Entry 280 section 1: the unit a figure was last switched to by a tap, by its key, or null where it never was.</summary>
    public string? LoadFigureUnit(string key) => Read(file => file["figureUnits"] is JsonObject all ? (string?)all[key] : null);

    public bool SaveFigureUnit(string key, string symbol) => Save(file =>
    {
        var all = file["figureUnits"] as JsonObject ?? [];
        all[key] = symbol;
        file["figureUnits"] = all;
    });

    /// <summary>
    /// Entry 340 section 2: the person's last answer to "Which target is this?" for a family of store-bought targets, a product's identifier,
    /// offered first the next time; null where the family was never asked about.
    /// </summary>
    public string? LoadFamilyAnswer(string family) => Read(file => file["familyAnswers"] is JsonObject all ? (string?)all[family] : null);

    public bool SaveFamilyAnswer(string family, string product) => Save(file =>
    {
        var all = file["familyAnswers"] as JsonObject ?? [];
        all[family] = product;
        file["familyAnswers"] = all;
    });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 356 section 7: the pictures the person said are not GroupLab sheets, by the SHA-256 of the file, so the
    /// same picture opened again goes straight to "Which target is this?". Only the hashes are kept, the last <see cref="NotGroupLabKept"/>.
    /// </summary>
    public bool LoadNotGroupLab(string pictureHash) => Read(file => file["notGroupLab"] is JsonArray all && all.Any(h => (string?)h == pictureHash));

    /// <summary>How many times "not a GroupLab sheet" has been chosen on a picture GroupLab took for one: the count that tunes the test.</summary>
    public int LoadNotGroupLabCount() => Read(file => file["notGroupLabCount"]?.GetValueKind() == JsonValueKind.Number ? file["notGroupLabCount"]!.GetValue<int>() : 0);

    /// <summary>Remembers a picture as not a GroupLab sheet, and counts the choice. No picture is kept or sent.</summary>
    public bool SaveNotGroupLab(string pictureHash) => Save(file =>
    {
        var all = file["notGroupLab"] as JsonArray ?? [];
        if (!all.Any(h => (string?)h == pictureHash))
        {
            all.Add(pictureHash);
        }

        while (all.Count > NotGroupLabKept)
        {
            all.RemoveAt(0);
        }

        file["notGroupLab"] = all;
        file["notGroupLabCount"] = (file["notGroupLabCount"]?.GetValueKind() == JsonValueKind.Number ? file["notGroupLabCount"]!.GetValue<int>() : 0) + 1;
    });

    /// <summary>The most pictures remembered as not GroupLab sheets.</summary>
    public const int NotGroupLabKept = 200;

    /// <summary>Entry 273: whether a number has ever been tapped to switch units; the one-time hint shows until one has.</summary>
    public bool LoadUnitTapped() => Read(file => file["unitTapped"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveUnitTapped() => Save(file => file["unitTapped"] = true);

    /// <summary>Entry 273: whether photographs are corrected at all; on until turned off under Printers.</summary>
    public bool LoadPrinterCorrection() => Read(file => file["printerCorrection"]?.GetValueKind() != JsonValueKind.False);

    public bool SavePrinterCorrection(bool on) => Save(file => file["printerCorrection"] = on);

    /// <summary>The profile photographs are corrected with now: the one chosen, unless correction is turned off.</summary>
    public PrinterProfile? PrinterForPhotos() => LoadPrinterCorrection() ? LoadChosenPrinter() : null;

    /// <summary>
    /// Entry 358 section 3: the profile a photograph of a sheet on this paper is corrected with, a thermal printer's check belonging to its
    /// paper (<see cref="PrinterProfile.For"/>), unless correction is turned off.
    /// </summary>
    public PrinterProfile? PrinterForPhotos(GroupLab.Core.Gltd.Model.PageSize paper) =>
        LoadPrinterCorrection() ? PrinterProfile.For(paper, LoadPrinters(), LoadChosenPrinter()) : null;

    /// <summary>Deletes a saved profile; the chosen one, deleted, leaves none chosen.</summary>
    public bool DeletePrinter(string name) => Save(file =>
    {
        var kept = file["printers"] is JsonArray all ? all.Select(PrinterProfile.FromJson).OfType<PrinterProfile>().Where(p => p.Name != name).ToList() : [];
        file["printers"] = new JsonArray([.. kept.Select(p => (JsonNode)p.ToJson())]);
        if ((string?)file["printer"] == name)
        {
            file["printer"] = null;
        }
    });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 291 section 5.2: the person says a printer was calibrated, serviced or set differently on
    /// <paramref name="on"/>. Its check is kept, because the sheets printed before still print at the size it measured, and marked, so every
    /// result it corrects says so and offers another check.
    /// </summary>
    public bool MarkPrinterChanged(string name, DateOnly on) => Save(file =>
    {
        var all = file["printers"] is JsonArray saved ? saved.Select(PrinterProfile.FromJson).OfType<PrinterProfile>().ToList() : [];
        file["printers"] = new JsonArray([.. all.Select(p => (JsonNode)(p.Name == name ? p.Changed(on) : p).ToJson())]);
    });

    /// <summary>Chooses a saved profile by name, or none, which leaves photographs in the sheet's own inches.</summary>
    public bool ChoosePrinter(string? name) => Save(file => file["printer"] = name);

    /// <summary>
    /// Whether one "why" disclosure is open, NOTES-FROM-PLANNING.md entry 109 section 1: the reasoning behind a figure or a judgement sits one
    /// click away on the item it explains, and each remembers it was opened, as the More figures panel does.
    /// </summary>
    public bool LoadWhyOpen(string item) => Read(file => file["whyOpen"]?[item]?.GetValueKind() == JsonValueKind.True);

    public bool SaveWhyOpen(string item, bool open) => Save(file =>
    {
        if (file["whyOpen"] is not JsonObject opened)
        {
            file["whyOpen"] = opened = new JsonObject();
        }

        opened[item] = open;
    });

    /// <summary>Entry 307: the whole settings file, for an export to pick the settings that travel between devices from.</summary>
    public JsonObject LoadAll() => Read(file => (JsonObject)file.DeepClone()) ?? [];

    /// <summary>
    /// Entry 307: what an import adds to the settings: printers appended, each sheet's bull color set, and any other setting set, each only
    /// where the import's plan found it missing here, so nothing already here changes.
    /// </summary>
    public bool MergeImported(JsonObject adding) => Save(file =>
    {
        foreach (var (key, value) in adding)
        {
            if (value is null)
            {
                continue;
            }

            if (key == "printers" && value is JsonArray printers)
            {
                var all = file["printers"] as JsonArray ?? [];
                foreach (var printer in printers)
                {
                    all.Add(printer?.DeepClone());
                }

                file["printers"] = all;
            }
            else if (key == "bullColours" && value is JsonObject colours)
            {
                var all = file["bullColours"] as JsonObject ?? [];
                foreach (var (sheet, colour) in colours)
                {
                    all[sheet] = colour?.DeepClone();
                }

                file["bullColours"] = all;
            }
            else if (file[key] is null)
            {
                file[key] = value.DeepClone();
            }
        }
    });

    /// <summary>Entry 297: the color a sheet's bulls print in, remembered per sheet by its file; black where none was chosen.</summary>
    public GroupLab.Core.Rendering.BullColour LoadBullColour(string sheet) =>
        GroupLab.Core.Rendering.BullColours.Parse(Read(file => file["bullColours"]?[sheet]?.GetValueKind() == JsonValueKind.String ? (string?)file["bullColours"]![sheet] : null));

    public bool SaveBullColour(string sheet, GroupLab.Core.Rendering.BullColour colour) => Save(file =>
    {
        if (file["bullColours"] is not JsonObject colours)
        {
            file["bullColours"] = colours = new JsonObject();
        }

        colours[sheet] = GroupLab.Core.Rendering.BullColours.Name(colour);
    });

    /// <summary>A side column's width as a person dragged it, entry 105 section 1, or null where it was never dragged.</summary>
    public double? LoadColumnWidth(string column) => Read(file => file["columnWidths"]?[column]?.GetValueKind() == JsonValueKind.Number ? (double?)file["columnWidths"]![column]!.GetValue<double>() : null);

    public bool SaveColumnWidth(string column, double width) => Save(file =>
    {
        if (file["columnWidths"] is not JsonObject widths)
        {
            file["columnWidths"] = widths = new JsonObject();
        }

        widths[column] = Math.Round(width);
    });

    /// <summary>
    /// Entry 298: a pane's share of its split, 0 to 1, as a person dragged it, or null where it was never dragged. Kept as a share rather than
    /// pixels where the two panes are peers, so a window made wider or narrower keeps the same proportion.
    /// </summary>
    public double? LoadPaneShare(string split) => Read(file => file["paneShares"]?[split]?.GetValueKind() == JsonValueKind.Number ? (double?)file["paneShares"]![split]!.GetValue<double>() : null);

    public bool SavePaneShare(string split, double share) => Save(file =>
    {
        if (file["paneShares"] is not JsonObject shares)
        {
            file["paneShares"] = shares = new JsonObject();
        }

        shares[split] = Math.Round(Math.Clamp(share, 0, 1), 4);
    });

    /// <summary>Entry 298 section 3, Settings' Reset layout: every dragged column width and pane share forgotten at once.</summary>
    public bool ResetLayout() => Save(file =>
    {
        file.Remove("columnWidths");
        file.Remove("paneShares");
    });

    /// <summary>
    /// Where a crash report is sent, entry 41 section 7. Empty unless configured, so a fork of GroupLab never posts to anybody's server and
    /// the Send button stays hidden; saving a report to disk works either way.
    /// </summary>

    /// <summary>
    /// What a person has decided about updating, entry 119 sections 4.2 and 4.5, now kept in the settings file rather than in memory: an
    /// update that closes the application would otherwise forget the train and the skipped version at the moment it matters most.
    /// </summary>
    public UpdatePreferences LoadUpdatePreferences(UpdateTrain fallback) => Read(file =>
    {
        var updates = file["updates"] as JsonObject;
        var train = Enum.TryParse((string?)updates?["train"], out UpdateTrain chosen) && Enum.IsDefined(chosen) ? chosen : fallback;
        var interval = Enum.TryParse((string?)updates?["interval"], out UpdateCheckInterval often) && Enum.IsDefined(often) ? often : UpdateCheckInterval.EveryLaunch;
        var last = DateTimeOffset.TryParse((string?)updates?["lastCheckUtc"], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var when) ? when : (DateTimeOffset?)null;
        return new UpdatePreferences(train, interval, (string?)updates?["skipped"], last);
    }) ?? UpdatePreferences.Default(fallback);

    public bool SaveUpdatePreferences(UpdatePreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        return Save(file =>
        {
            if (file["updates"] is not JsonObject updates)
            {
                file["updates"] = updates = new JsonObject();
            }

            updates["train"] = preferences.Train.ToString();
            updates["interval"] = preferences.Interval.ToString();
            updates["skipped"] = preferences.SkippedVersion;
            updates["lastCheckUtc"] = preferences.LastCheckUtc?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        });
    }

    /// <summary>
    /// Which units the analysis page is showing, entry 131 section 3.2: "imperial", "metric", or null to follow the Settings units.
    /// <para>
    /// It is a view of the figures and never touches what is stored. A marking holds inches because that is what it was measured in, and a
    /// person switching the page to centimetres is asking to read it differently, not to change it. Keeping the two apart is what lets the
    /// same session be read either way by two people.
    /// </para>
    /// </summary>
    public string? LoadAnalysisUnits() => Read(file => (string?)file["analysisUnits"]);

    public bool SaveAnalysisUnits(string? which) => Save(file => file["analysisUnits"] = which);

    /// <summary>
    /// What the last update check found, entry 119 section 6.2, in the words the settings page showed at the time. It sits beside the time
    /// of that check in <see cref="LoadUpdatePreferences"/>, so the page can say what happened last time on a fresh launch rather than
    /// holding an empty line open until somebody presses Check now.
    /// </summary>
    public string? LoadLastUpdateResult() => Read(file => (string?)(file["updates"]?["lastResult"]));

    public bool SaveLastUpdateResult(string? said) => Save(file =>
    {
        if (file["updates"] is not JsonObject updates)
        {
            file["updates"] = updates = new JsonObject();
        }

        updates["lastResult"] = said;
    });

    /// <summary>
    /// What one version leaves for the next across an update, entry 123 sections 2.3 and 2.4: the version it was, and the screen the person
    /// was on. The new version says one line about it, goes back to that screen, and clears it, so it is said once and never again.
    /// </summary>
    public (string From, string Screen, DateTimeOffset? At)? LoadHandover() => Read(file =>
        file["afterUpdate"] is JsonObject after && (string?)after["from"] is { Length: > 0 } from
            ? ((string From, string Screen, DateTimeOffset? At)?)(
                from,
#if GROUPLAB_MOBILE
                // The phones compile this file without the main window, and has no update handover to return from.
                (string?)after["screen"] ?? "",
#else
                (string?)after["screen"] ?? nameof(Destination.Analyse),
#endif
                DateTimeOffset.TryParse((string?)after["at"], System.Globalization.CultureInfo.InvariantCulture, out var at) ? at : null)
            : null);

    /// <summary>
    /// What one version leaves for the next, with the moment the installer was started. The moment is what lets the new version tell a
    /// relaunch that happened on its own from one a person had to do by hand minutes later, which is the fault Alan found: the installer
    /// brought GroupLab back before it had finished writing its files, the new process died, and nothing said so.
    /// </summary>
    public bool SaveHandover(string from, string screen) => Save(file =>
        file["afterUpdate"] = new JsonObject
        {
            ["from"] = from,
            ["screen"] = screen,
            ["at"] = DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        });

    /// <summary>Forgets the handover, which the new version does as soon as it has said its line.</summary>
    public bool ClearHandover() => Save(file => file.Remove("afterUpdate"));

    /// <summary>Reads one setting, or null when the file is missing or unreadable.</summary>
    /// <summary>
    /// Sending targets, NOTES-FROM-PLANNING.md entry 165: the choice, Unset until the person makes one, and the consent level, none until
    /// they choose one. The first run screen and Settings read and write this one setting, so they cannot disagree.
    /// </summary>
    public (GroupLab.Core.Publication.SendingChoice Choice, GroupLab.Core.Publication.ConsentLevel? Level) LoadSending() => Read(file =>
        (Enum.TryParse<GroupLab.Core.Publication.SendingChoice>((string?)file["sending"]?["choice"], out var choice) ? choice : GroupLab.Core.Publication.SendingChoice.Unset,
         Enum.TryParse<GroupLab.Core.Publication.ConsentLevel>((string?)file["sending"]?["level"], out var level) ? level : (GroupLab.Core.Publication.ConsentLevel?)null));

    public bool SaveSending(GroupLab.Core.Publication.SendingChoice choice, GroupLab.Core.Publication.ConsentLevel? level) => Save(file =>
    {
        var sending = file["sending"] as JsonObject ?? [];
        sending["choice"] = choice.ToString();
        sending["level"] = level?.ToString();
        file["sending"] = sending;
    });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 357 section 1: whether somebody who chose "Send every target automatically" before "Send everything I
    /// open" existed has yet to be asked about it, once. Their choice stays finished targets only until they answer: nobody is moved silently.
    /// </summary>
    public bool EverythingQuestionDue() => Read(file =>
        (string?)file["sending"]?["choice"] == nameof(GroupLab.Core.Publication.SendingChoice.Always) && file["sending"]?["everythingAsked"]?.GetValueKind() != JsonValueKind.True);

    /// <summary>Records that the question has been answered, whatever the answer.</summary>
    public bool SaveEverythingAsked() => Save(file => Sending(file)["everythingAsked"] = true);

    /// <summary>Entry 357 section 1: whether, on a phone, "Send everything I open" may use mobile data. Off until the person turns it on.</summary>
    public bool LoadMobileData() => Read(file => file["sending"]?["mobileData"]?.GetValueKind() == JsonValueKind.True);

    public bool SaveMobileData(bool allowed) => Save(file => Sending(file)["mobileData"] = allowed);

    /// <summary>
    /// The salt the picture code is made with, random and made the first time it is needed, so two versions of one picture share a code
    /// and the code says nothing about the picture to anyone else.
    /// </summary>
    public string LoadPictureSalt()
    {
        if (Read(file => (string?)file["sending"]?["salt"]) is { Length: 32 } kept)
        {
            return kept;
        }

        string made = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
        Save(file => Sending(file)["salt"] = made);
        return made;
    }

    /// <summary>The reference the project gave the first version of a picture sent under "Send everything I open", by its picture code.</summary>
    public string? LoadPictureReference(string code) => Read(file => (string?)file["sending"]?["pictures"]?[code]);

    /// <summary>Keeps a picture's first reference, the newest <see cref="PicturesKept"/>; a later version never replaces the first.</summary>
    public bool SavePictureReference(string code, string reference) => Save(file =>
    {
        var pictures = Sending(file)["pictures"] as JsonObject ?? [];
        if (pictures.ContainsKey(code))
        {
            return;
        }

        pictures[code] = reference;
        while (pictures.Count > PicturesKept)
        {
            pictures.Remove(pictures.First().Key);
        }

        Sending(file)["pictures"] = pictures;
    });

    public const int PicturesKept = 200;

    private static JsonObject Sending(JsonObject file)
    {
        if (file["sending"] is not JsonObject sending)
        {
            sending = [];
            file["sending"] = sending;
        }

        return sending;
    }

    /// <summary>NOTES-FROM-PLANNING.md entry 194 section 2.1: whether error reports go by themselves. Unset until the person chooses, which is asking.</summary>
    public GroupLab.App.Diagnostics.ErrorReportChoice LoadErrorChoice() =>
        Read(file => Enum.TryParse<GroupLab.App.Diagnostics.ErrorReportChoice>((string?)file["errorReports"]?["choice"], out var choice) ? choice : GroupLab.App.Diagnostics.ErrorReportChoice.Unset);

    /// <param name="fullLogWording">
    /// Entry 357 section 2: the choice was made under the wording that says a report carries the log, so an automatic choice may send it.
    /// </param>
    public bool SaveErrorChoice(GroupLab.App.Diagnostics.ErrorReportChoice choice, bool fullLogWording = false) => Save(file =>
    {
        var errors = file["errorReports"] as JsonObject ?? [];
        errors["choice"] = choice.ToString();
        if (fullLogWording)
        {
            errors["wording"] = GroupLab.App.Diagnostics.ErrorReports.FullLogWording;
        }

        file["errorReports"] = errors;
    });

    /// <summary>The wording the error report choice was made under: 1, the thinner one, unless it was made under entry 357's.</summary>
    public int LoadErrorWording() => Read(file => file["errorReports"]?["wording"]?.GetValueKind() == JsonValueKind.Number ? (int)file["errorReports"]!["wording"]! : 1);

    /// <summary>
    /// Entry 357 section 2: somebody who chose automatic reports under the thinner wording is asked once more under the new one before
    /// anything larger goes; until they answer, their reports hold what they held.
    /// </summary>
    public bool ErrorWordingDue() => LoadErrorChoice() == GroupLab.App.Diagnostics.ErrorReportChoice.Always && LoadErrorWording() < GroupLab.App.Diagnostics.ErrorReports.FullLogWording;

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 219 item A4: the caliber as the person typed it and the distance in inches, from the last target the
    /// phone analyzed, offered again for the next, since most sessions shoot one rifle at one distance.
    /// </summary>
    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 407 section 6: whether the paper and backing carry to the next sheet (on unless turned off), and the last
    /// ones chosen. Desktop and phone alike.
    /// </summary>
    public (bool Remember, string? Paper, string? Backing) LoadMaterial() => Read<(bool, string?, string?)?>(file => (
        (bool?)file["materialRemember"] ?? true,
        TargetMaterial.Paper((string?)file["materialPaper"]),
        TargetMaterial.Backing((string?)file["materialBacking"]))) ?? (true, null, null);

    public bool SaveMaterial(bool remember, string? paper, string? backing) => Save(file =>
    {
        file["materialRemember"] = remember;
        file["materialPaper"] = paper;
        file["materialBacking"] = backing;
    });

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 416 section 4: whether the conditions on the day carry to the next sheet (on unless turned off), the day
    /// they were entered on, as this device's calendar day, and the conditions. Desktop and phone alike.
    /// </summary>
    /// <summary>
    /// Entry 463: this device's synchronization, its folder, its name as the others see it, whether originals travel, its last run, and what
    /// its last tidying of old change files did (entry 464). It is
    /// this device's own, so it is never among the settings synchronization carries. A device never named is named from the machine.
    /// </summary>
    public GroupLab.Core.Sync.SyncSetup LoadSync(string defaultName) => Read(file =>
    {
        var sync = file["sync"] as JsonObject;
        return new GroupLab.Core.Sync.SyncSetup(
            (string?)sync?["folder"],
            (string?)sync?["deviceName"] is { Length: > 0 } name ? name : defaultName,
            (bool?)sync?["originals"] ?? false,
            (string?)sync?["lastUtc"],
            (int?)sync?["lastIn"] ?? 0,
            (int?)sync?["lastOut"] ?? 0,
            (string?)sync?["tidiedUtc"],
            (int?)sync?["tidiedFiles"] ?? 0,
            (long?)sync?["tidiedBytes"] ?? 0,
            (long?)sync?["freedBytes"] ?? 0);
    }) ?? new GroupLab.Core.Sync.SyncSetup(null, defaultName);

    /// <summary>Entry 501: the Mac App Store copy's security-scoped bookmark of the sync folder, or null.</summary>
    public string? LoadSyncBookmark() => Read(file => (string?)file["syncBookmark"]);

    public bool SaveSyncBookmark(string? bookmark) => Save(file =>
    {
        if (bookmark is null)
        {
            file.Remove("syncBookmark");
        }
        else
        {
            file["syncBookmark"] = bookmark;
        }
    });

    public bool SaveSync(GroupLab.Core.Sync.SyncSetup setup) => Save(file =>
    {
        ArgumentNullException.ThrowIfNull(setup);
        file["sync"] = new JsonObject
        {
            ["folder"] = setup.Folder,
            ["deviceName"] = setup.DeviceName,
            ["originals"] = setup.Originals,
            ["lastUtc"] = setup.LastUtc,
            ["lastIn"] = setup.LastIn,
            ["lastOut"] = setup.LastOut,
            ["tidiedUtc"] = setup.TidiedUtc,
            ["tidiedFiles"] = setup.TidiedFiles,
            ["tidiedBytes"] = setup.TidiedBytes,
            ["freedBytes"] = setup.FreedBytes,
        };
    });

    public (bool Remember, string? Day, SessionConditions? Conditions) LoadConditionsMemory() => Read<(bool, string?, SessionConditions?)?>(file =>
    {
        var day = file["conditionsMemory"] as JsonObject;
        double? Number(string key) => day?[key]?.GetValueKind() == JsonValueKind.Number ? day[key]!.GetValue<double>() : null;
        var conditions = day is null ? null : new SessionConditions(Number("temperatureF"), Number("altitudeFt"), Number("pressureInHg"), Number("humidityPct"), Number("angleDegrees"));
        return ((bool?)file["conditionsRemember"] ?? true, (string?)day?["day"], conditions is { IsEmpty: false } ? conditions : null);
    }) ?? (true, null, null);

    public bool SaveConditionsMemory(bool remember, string? day, SessionConditions? conditions) => Save(file =>
    {
        file["conditionsRemember"] = remember;
        file["conditionsMemory"] = remember && day is not null && conditions is { IsEmpty: false } c
            ? new JsonObject
            {
                ["day"] = day,
                ["temperatureF"] = c.TemperatureF,
                ["altitudeFt"] = c.AltitudeFt,
                ["pressureInHg"] = c.PressureInHg,
                ["humidityPct"] = c.HumidityPct,
                ["angleDegrees"] = c.AngleDegrees,
            }
            : null;
    });

    /// <summary>
    /// Entry 416 section 4: the conditions a new sheet starts with, the last sheet's where they were remembered on this same calendar day,
    /// marked as carried; null on another day, with nothing remembered, or with Remember turned off.
    /// </summary>
    public SessionConditions? ConditionsForNewSheet(DateOnly today)
    {
        var (remember, day, conditions) = LoadConditionsMemory();
        return remember && conditions is not null && day == today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            ? conditions with { FromLastSheet = true }
            : null;
    }

    public (string? Calibre, double? DistanceInches) LoadShotSetup() => Read(file =>
        ((string?)file["shotSetup"]?["caliber"], file["shotSetup"]?["distanceInches"]?.GetValueKind() == JsonValueKind.Number ? (double?)file["shotSetup"]!["distanceInches"]!.GetValue<double>() : null));

    public bool SaveShotSetup(string? calibre, double? distanceInches) => Save(file =>
    {
        file["shotSetup"] = new JsonObject
        {
            ["caliber"] = string.IsNullOrWhiteSpace(calibre) ? null : calibre.Trim(),
            ["distanceInches"] = distanceInches,
        };

        // Entry 376 item B3: the calibers used most recently, newest first, offered as one-tap choices and never filled in for the person.
        KeepCalibre(file, calibre);
        KeepDistance(file, distanceInches);
    });

    /// <summary>How many recent calibers are kept to offer (entry 376 item B3).</summary>
    public const int RecentCalibres = 4;

    /// <summary>How many recent shot distances are kept to offer (suggestion 83).</summary>
    public const int RecentDistances = 4;

    /// <summary>
    /// Suggestion 83 (Alan's yes, 2026-12-12): a caliber set anywhere it is typed, on the computer as on the phone, joins the recent ones
    /// offered; nothing is filled in by it.
    /// </summary>
    public bool RememberCalibre(string? calibre) => Save(file => KeepCalibre(file, calibre));

    /// <summary>Suggestion 83: a shot distance set anywhere it is typed joins the recent ones offered, in inches.</summary>
    public bool RememberDistance(double? inches) => Save(file => KeepDistance(file, inches));

    /// <summary>The shot distances used most recently, newest first, in inches (suggestion 83).</summary>
    public IReadOnlyList<double> LoadRecentDistances() => Read(file =>
        (IReadOnlyList<double>)[.. (file["recentDistances"] as JsonArray ?? []).Where(n => n?.GetValueKind() == JsonValueKind.Number).Select(n => n!.GetValue<double>()).Where(d => d > 0)]) ?? [];

    private static void KeepCalibre(JsonObject file, string? calibre)
    {
        if (string.IsNullOrWhiteSpace(calibre))
        {
            return;
        }

        var recent = new JsonArray();
        foreach (string? earlier in new[] { calibre.Trim() }.Concat((file["recentCalibres"] as JsonArray ?? []).Select(n => (string?)n))
            .Where(c => !string.IsNullOrWhiteSpace(c)).DistinctBy(c => c!.ToUpperInvariant()).Take(RecentCalibres))
        {
            recent.Add(earlier);
        }

        file["recentCalibres"] = recent;
    }

    /// <summary>A distance within a hundredth of an inch of one kept already is the same distance, moved to the front.</summary>
    private static void KeepDistance(JsonObject file, double? inches)
    {
        if (inches is not { } used || used <= 0 || !double.IsFinite(used))
        {
            return;
        }

        var kept = new List<double> { Math.Round(used, 3) };
        foreach (var n in file["recentDistances"] as JsonArray ?? [])
        {
            if (n?.GetValueKind() == JsonValueKind.Number && n.GetValue<double>() is var d && d > 0 && kept.All(k => Math.Abs(k - d) > 0.01) && kept.Count < RecentDistances)
            {
                kept.Add(d);
            }
        }

        var recent = new JsonArray();
        foreach (double d in kept)
        {
            recent.Add(d);
        }

        file["recentDistances"] = recent;
    }

    /// <summary>The calibers used most recently, newest first (entry 376 item B3).</summary>
    public IReadOnlyList<string> LoadRecentCalibres() => Read(file =>
        (IReadOnlyList<string>)[.. (file["recentCalibres"] as JsonArray ?? []).Select(n => (string?)n).OfType<string>()]) ?? [];

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 208: whether the hardware survey may send. Unset until the person answers. Entry 241 section 2.5: a yes
    /// given to an earlier wording of what is sent reads as unset, so the question is asked again and nothing goes until it is answered.
    /// </summary>
    public GroupLab.Core.Survey.SurveyChoice LoadSurveyChoice() => Read(file =>
    {
        var choice = Enum.TryParse<GroupLab.Core.Survey.SurveyChoice>((string?)file["survey"]?["choice"], out var kept) ? kept : GroupLab.Core.Survey.SurveyChoice.Unset;
        return choice == GroupLab.Core.Survey.SurveyChoice.Yes && ((int?)file["survey"]?["wording"] ?? 1) < GroupLab.Core.Survey.SurveyReport.WordingVersion
            ? GroupLab.Core.Survey.SurveyChoice.Unset
            : choice;
    });

    /// <summary>Whether the person said yes to an earlier wording of what the survey sends, and so is being asked again, entry 241.</summary>
    public bool SurveyWordingChanged() => Read(file =>
        (string?)file["survey"]?["choice"] == nameof(GroupLab.Core.Survey.SurveyChoice.Yes)
        && ((int?)file["survey"]?["wording"] ?? 1) < GroupLab.Core.Survey.SurveyReport.WordingVersion);

    public bool SaveSurveyChoice(GroupLab.Core.Survey.SurveyChoice choice) => Save(file =>
    {
        Survey(file)["choice"] = choice.ToString();
        Survey(file)["wording"] = GroupLab.Core.Survey.SurveyReport.WordingVersion;
    });

    /// <summary>
    /// docs/SURVEY.md section 2: the random number that stands for this copy of GroupLab, made the first time it is needed and kept until
    /// the person replaces it. Nothing about the machine goes into it.
    /// </summary>
    public string LoadInstallation()
    {
        if (Read(file => (string?)file["survey"]?["installation"]) is { Length: 32 } kept)
        {
            return kept;
        }

        string made = GroupLab.Core.Survey.SurveyReport.NewInstallation();
        Save(file => Survey(file)["installation"] = made);
        return made;
    }

    /// <summary>A new installation number in place of the old one, from Settings.</summary>
    public string ReplaceInstallation()
    {
        string made = GroupLab.Core.Survey.SurveyReport.NewInstallation();
        Save(file => Survey(file)["installation"] = made);
        return made;
    }

    /// <summary>When the last survey report went, or null.</summary>
    public DateTimeOffset? LoadSurveySent() =>
        Read(file => DateTimeOffset.TryParse((string?)file["survey"]?["sent"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) ? at : (DateTimeOffset?)null);

    public bool SaveSurveySent(DateTimeOffset at) => Save(file => Survey(file)["sent"] = at.ToString("o", CultureInfo.InvariantCulture));

    /// <summary>The last benchmark run on this machine, and whether it has gone with a report yet.</summary>
    public (GroupLab.Core.Survey.BenchmarkResult Result, bool Sent)? LoadBenchmark() => Read(file =>
    {
        if (file["survey"]?["benchmark"] is not JsonObject b)
        {
            return ((GroupLab.Core.Survey.BenchmarkResult, bool)?)null;
        }

        var stages = (b["stages"] as JsonArray ?? []).OfType<JsonObject>()
            .Select(s => new GroupLab.Core.Survey.StageTime((string?)s["stage"] ?? "", (long?)s["milliseconds"] ?? 0)).ToList();
        var result = new GroupLab.Core.Survey.BenchmarkResult((string?)b["workload"] ?? "", (int?)b["width"] ?? 0, (int?)b["height"] ?? 0,
            (long?)b["totalMilliseconds"] ?? 0, stages, (long?)b["peakMegabytes"] ?? 0, (int?)b["holesPlaced"] ?? 0, (int?)b["holesFound"] ?? 0);
        return (result, (bool?)b["sent"] ?? false);
    });

    /// <summary>
    /// Keeps the benchmark's result. <paramref name="ranAt"/> is when it ran, entry 227 section 2, for Settings to say; marking a kept result
    /// sent passes none and keeps the time it already has.
    /// </summary>
    /// <remarks>
    /// Entry 241 section 1: a new run, one with <paramref name="ranAt"/>, is also added to the history Settings shows, with the version that
    /// ran it and whether it is to go with a report; <paramref name="toSend"/> is false for a run made while the survey is off, which is
    /// shown here and never sent.
    /// </remarks>
    public bool SaveBenchmark(GroupLab.Core.Survey.BenchmarkResult result, bool sent, DateTimeOffset? ranAt = null, bool toSend = true) => Save(file =>
    {
        string? kept = ranAt?.ToString("o", CultureInfo.InvariantCulture) ?? (string?)(Survey(file)["benchmark"] as JsonObject)?["ranAt"];
        var last = RunNode(result, sent);
        last["ranAt"] = kept;
        Survey(file)["benchmark"] = last;
        if (ranAt is { } at)
        {
            var runs = Survey(file)["runs"] as JsonArray ?? [];
            var run = RunNode(result, sent);
            run["ranAt"] = at.ToString("o", CultureInfo.InvariantCulture);
            run["version"] = AppInfo.Version;
            run["toSend"] = toSend;
            runs.Add(run);

            // The oldest that has gone, or was never to go, makes room first; a run still waiting is kept.
            while (runs.Count > MostRuns && runs.OfType<JsonObject>().FirstOrDefault(r => (bool?)r["sent"] == true || (bool?)r["toSend"] == false) is { } done)
            {
                runs.Remove(done);
            }

            Survey(file)["runs"] = runs;
        }
    });

    /// <summary>How many benchmark runs Settings keeps and shows.</summary>
    public const int MostRuns = 30;

    /// <summary>
    /// Every benchmark run kept here, oldest first, entry 241 section 1: when it ran, the version that ran it, the result, whether it has gone
    /// with a report and whether it is to go at all. A result kept before the history existed is its one run, its version not known.
    /// </summary>
    public IReadOnlyList<BenchmarkRunRecord> LoadBenchmarkRuns() => Read(file =>
    {
        if (file["survey"]?["runs"] is JsonArray runs)
        {
            return (IReadOnlyList<BenchmarkRunRecord>)[.. runs.OfType<JsonObject>().Select(r => new BenchmarkRunRecord(
                When((string?)r["ranAt"]), (string?)r["version"], ResultOf(r), (bool?)r["sent"] ?? false, (bool?)r["toSend"] ?? true))];
        }

        return file["survey"]?["benchmark"] is JsonObject b
            ? [new BenchmarkRunRecord(When((string?)b["ranAt"]), null, ResultOf(b), (bool?)b["sent"] ?? false, true)]
            : null;
    }) ?? [];

    /// <summary>Marks the runs that went with a report, by when they ran.</summary>
    public bool MarkBenchmarkRunsSent(IReadOnlyCollection<DateTimeOffset> ranAt) => Save(file =>
    {
        var went = ranAt.Select(a => a.ToString("o", CultureInfo.InvariantCulture)).ToHashSet(StringComparer.Ordinal);
        foreach (var run in (Survey(file)["runs"] as JsonArray ?? []).OfType<JsonObject>().Where(r => went.Contains((string?)r["ranAt"] ?? "")))
        {
            run["sent"] = true;
        }
    });

    private static DateTimeOffset? When(string? at) =>
        DateTimeOffset.TryParse(at, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var when) ? when : null;

    private static JsonObject RunNode(GroupLab.Core.Survey.BenchmarkResult result, bool sent) => new()
    {
        ["workload"] = result.Workload,
        ["width"] = result.Width,
        ["height"] = result.Height,
        ["totalMilliseconds"] = result.TotalMilliseconds,
        ["stages"] = new JsonArray([.. result.Stages.Select(s => (JsonNode)new JsonObject { ["stage"] = s.Stage, ["milliseconds"] = s.Milliseconds })]),
        ["peakMegabytes"] = result.PeakMegabytes,
        ["holesPlaced"] = result.HolesPlaced,
        ["holesFound"] = result.HolesFound,
        ["sent"] = sent,
    };

    private static GroupLab.Core.Survey.BenchmarkResult ResultOf(JsonObject b) => new(
        (string?)b["workload"] ?? "", (int?)b["width"] ?? 0, (int?)b["height"] ?? 0, (long?)b["totalMilliseconds"] ?? 0,
        [.. (b["stages"] as JsonArray ?? []).OfType<JsonObject>().Select(s => new GroupLab.Core.Survey.StageTime((string?)s["stage"] ?? "", (long?)s["milliseconds"] ?? 0))],
        (long?)b["peakMegabytes"] ?? 0, (int?)b["holesPlaced"] ?? 0, (int?)b["holesFound"] ?? 0);

    /// <summary>Entry 228 section 1.4: the bull templates kept for commercial targets, by name.</summary>
    public IReadOnlyList<BullTemplate> LoadBullTemplates() => Read(file => file["bullTemplates"] is JsonArray all
        ? [.. all.OfType<JsonObject>().Select(t => new BullTemplate((string?)t["name"] ?? "", [.. (t["bulls"] as JsonArray ?? []).OfType<JsonArray>().Select(p => new GroupLab.Core.Imaging.PointD((double)p[0]!, (double)p[1]!))]))]
        : (IReadOnlyList<BullTemplate>?)null) ?? [];

    /// <summary>Keeps a template, replacing one of the same name.</summary>
    public bool SaveBullTemplate(BullTemplate template) => Save(file =>
    {
        var all = file["bullTemplates"] as JsonArray ?? [];
        foreach (var same in all.OfType<JsonObject>().Where(t => (string?)t["name"] == template.Name).ToList())
        {
            all.Remove(same);
        }

        all.Add(new JsonObject { ["name"] = template.Name, ["bulls"] = new JsonArray([.. template.BullsInches.Select(p => (JsonNode)new JsonArray(p.X, p.Y))]) });
        file["bullTemplates"] = all;
    });

    /// <summary>When the kept benchmark ran, or null when none has or it was kept before entry 227 recorded the time.</summary>
    public DateTimeOffset? LoadBenchmarkRanAt() => Read(file =>
        (string?)(file["survey"]?["benchmark"] as JsonObject)?["ranAt"] is { } at
            && DateTimeOffset.TryParse(at, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var when) ? when : (DateTimeOffset?)null);

    private static JsonObject Survey(JsonObject file)
    {
        if (file["survey"] is not JsonObject survey)
        {
            survey = [];
            file["survey"] = survey;
        }

        return survey;
    }

    /// <summary>How many error reports went today, for the day's cap, and in all, for Settings.</summary>
    public (int Today, int InAll) LoadErrorsSent(DateTime now) => Read(file =>
        file["errorReports"] is JsonObject errors
            ? ((string?)errors["day"] == GroupLab.App.Diagnostics.ErrorReports.Today(now) ? (int?)errors["today"] ?? 0 : 0, (int?)errors["inAll"] ?? 0)
            : (0, 0));

    public bool AddErrorsSent(int count, DateTime now) => Save(file =>
    {
        var errors = file["errorReports"] as JsonObject ?? [];
        string day = GroupLab.App.Diagnostics.ErrorReports.Today(now);
        int today = (string?)errors["day"] == day ? (int?)errors["today"] ?? 0 : 0;
        errors["day"] = day;
        errors["today"] = today + count;
        errors["inAll"] = ((int?)errors["inAll"] ?? 0) + count;
        file["errorReports"] = errors;
    });

    /// <summary>The references of the targets sent from this computer, so a person can ask for one to be removed.</summary>
    public IReadOnlyList<string> LoadSent() => Read(file => file["sending"]?["sent"] is JsonArray sent ? (IReadOnlyList<string>)[.. sent.Select(s => (string?)s).OfType<string>()] : null) ?? [];

    public bool AddSent(string reference) => Save(file =>
    {
        var sending = file["sending"] as JsonObject ?? [];
        var sent = sending["sent"] as JsonArray ?? [];
        sent.Add(reference);
        sending["sent"] = sent;
        file["sending"] = sending;
    });

    /// <summary>
    /// The targets whose "which bulls did you fire at" hint was answered or put away, NOTES-FROM-PLANNING.md entry 187 section 6: once is
    /// enough for a target. The newest 200 are kept.
    /// </summary>
    public bool AimHintPutAway(string target) => Read(file => file["aimHintPutAway"] is JsonArray put && put.Any(p => (string?)p == target));

    public bool PutAwayAimHint(string target) => Save(file =>
    {
        var put = file["aimHintPutAway"] as JsonArray ?? [];
        if (!put.Any(p => (string?)p == target))
        {
            put.Add(target);
        }

        while (put.Count > 200)
        {
            put.RemoveAt(0);
        }

        file["aimHintPutAway"] = put;
    });

    private T? Read<T>(Func<JsonObject, T?> get)
    {
        try
        {
            return File.Exists(Path) && JsonNode.Parse(File.ReadAllText(Path)) is JsonObject file ? get(file) : default;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "settings.read", ex);
            return default;
        }
    }

    /// <summary>Writes one setting into the file, keeping every other setting already in it.</summary>
    private bool Save(Action<JsonObject> set)
    {
        try
        {
            JsonObject file;
            try
            {
                file = File.Exists(Path) && JsonNode.Parse(File.ReadAllText(Path)) is JsonObject existing ? existing : new JsonObject();
            }
            catch (JsonException ex)
            {
                DiagnosticLog.Exception(LogLevel.Warn, "settings.read", ex, ("fallback", "a new settings file"));
                file = new JsonObject();
            }

            set(file);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, file.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "settings.write", ex);
            return false;
        }
    }
}

/// <summary>The first run's answer to "Is your scope in mil or MOA?", entry 294 section 1.</summary>
public enum ScopeAnswer
{
    /// <summary>Not answered yet: the first run asks.</summary>
    Unset,

    Mil,

    Moa,

    /// <summary>"Both, I have rifles of each": each rifle's own unit decides, and a session with no rifle asks which.</summary>
    Both,
}

/// <summary>The theme the window uses, NOTES-FROM-PLANNING.md entry 42 section 2. High contrast is DESIGN.md section 19's fourth theme, and later work.</summary>
/// <summary>Entry 468 section 2.6: the computer's text size, applied through the type scale's tokens everywhere.</summary>
public enum TextSizeChoice
{
    Normal,
    Larger,
    Largest,
}

/// <summary>Entry 468 section 2.6: Reduce motion, as the system asks, or on, or off.</summary>
public enum MotionChoice
{
    System,
    On,
    Off,
}

/// <summary>Entry 468 section 2.2: what a new target's rounds fired start as on the computer.</summary>
public enum RoundsStart
{
    /// <summary>Asked for, marked until it is answered: today's behaviour.</summary>
    Ask,

    /// <summary>One for each of the sheet's bulls, once they are found.</summary>
    OneABull,

    /// <summary>Not known, so nothing is asked.</summary>
    NotKnown,
}

public enum ThemeChoice
{
    /// <summary>Dark or light as the operating system is set.</summary>
    System,

    Dark,

    Light,

    /// <summary>NOTES-FROM-PLANNING.md entry 93 section 3's fourth theme, derived from the dark tokens at WCAG's AAA ratio.</summary>
    HighContrast,
}

/// <summary>One benchmark run as Settings keeps it, NOTES-FROM-PLANNING.md entry 241 section 1.</summary>
public sealed record BenchmarkRunRecord(DateTimeOffset? RanAt, string? Version, GroupLab.Core.Survey.BenchmarkResult Result, bool Sent, bool ToSend);
