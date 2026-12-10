#if GROUPLAB_DEV
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.App.Diagnostics;

namespace GroupLab.Mobile.Dev;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 315 section 2: scripted runs without anybody's hands, in GroupLab Dev only. The public application is built
/// without this file (entry 315's amendment, section 1: compiled out, not hidden), and a test holds that none of its types is in it.
///
/// A scenario is a JSON file in the application's files, <c>scenario/scenario.json</c> (Documents on iOS, which a USB tool or the simulator
/// can write; the files folder on Android, over adb), or named by the launch argument <c>--scenario name.json</c> on iOS and the extra
/// <c>org.grouplab.test.scenario</c> on Android. It runs once: the file is renamed when it is read. Its steps are done in order, and what each
/// did, how long it took and the memory held go to <c>scenario/results/results.json</c> with the screenshots and trees it asked for and the
/// log, for a developer's script to copy off:
/// <code>
/// { "name": "read the sample", "steps": [
///   { "do": "open", "place": "capture" },
///   { "do": "picture", "file": "sample.jpg" },
///   { "do": "wait", "screen": "ResultView", "seconds": 180 },
///   { "do": "screenshot", "name": "result" },
///   { "do": "press", "name": "Fix holes" },
///   { "do": "tree", "name": "fix-holes" },
///   { "do": "open", "place": "sessions" } ] }
/// </code>
/// Steps: <c>open</c> a place along the bottom; <c>back</c>, as Android's back does; <c>picture</c>, a file in the scenario folder (or the
/// files folder itself, Documents on iOS) read as a chosen photograph; <c>read</c>, the same and then a wait for the result;
/// <c>wait</c> until a screen (a control's type) or some text is showing; <c>press</c> a button by its automation id, its automation name
/// or its words; <c>type</c> into a field named by its automation id, its automation name or its placeholder; <c>choose</c> an
/// <c>"item"</c> in a list, or turn a check box, switch or choice named <c>"name"</c> on (or off, with <c>"on": false</c>); <c>scroll</c> a
/// named control into view, or the page <c>"by"</c> so many points or <c>"to"</c> its top or bottom; <c>setting</c>, one value in the
/// settings file by its key; <c>reset</c>, the settings and the sessions taken away and every page made again, as a first run;
/// <c>screenshot</c>; <c>tree</c>, the visible controls with their ids, names, words, places and whether each is enabled; <c>sleep</c>;
/// <c>log</c>, the newest lines of the log; <c>replay</c>, a camera clip or a picture played through the capture screen in place of the
/// camera, and <c>record</c>, the camera's last seconds kept as clips (<see cref="CameraReplay"/>); <c>hold</c>, a wait while a script
/// outside taps the control named <c>"tap"</c> with a real touch, and <c>expect</c>, what that tap should have done (entry 353, see
/// <see cref="Hold"/>); <c>audit</c>, a wait while a script outside reads the screen as a screen reader would (entry 461, see
/// <see cref="Audit"/>); <c>close</c>, the system's own sheet over the screen, such as the photo picker, closed as its Cancel would, or
/// else the camera; <c>zoom</c>, the result's picture of the sheet put at the top of the page and enlarged <c>"by"</c> so many times about
/// its middle, or with <c>"until": "tags"</c> a little at a time until the holes' tags show (entry 508 section 4). A step it does not know
/// fails and says so. Before the
/// application starts, the first run's questions are answered unless the scenario has <c>"firstRun": "ask"</c>, and <c>"caliber"</c> with
/// <c>"distanceInches"</c> are saved as the Capture screen's setup. <c>"stopOnFailure": false</c> carries on past a step that failed.
/// </summary>
internal static class Scenario
{
    /// <summary>The scenario folder in the application's own files.</summary>
    internal static string Folder => Path.Combine(files ?? Phone.Platform.FilesFolder, "scenario");

    /// <summary>The application's files, known before the phone starts; the platform's once it has.</summary>
    private static string? files;

    /// <summary>Told the results folder when a run started by <see cref="StartIfPrepared"/> has written its results (entry 318 section 3).</summary>
    internal static event Action<string>? Finished;

    /// <summary>A scenario read before the application started, waiting for the screens.</summary>
    private static string? pending;

    /// <summary>Whether the scenario wants the first run's questions answered, which is all but a scenario saying "firstRun": "ask".</summary>
    private static bool answerFirst;

    /// <summary>Where a run's results, screenshots and log are written; emptied when a run starts.</summary>
    internal static string Results => Path.Combine(Folder, "results");

    /// <summary>The file a scenario waits in when nothing names another.</summary>
    internal const string Waiting = "scenario.json";

    /// <summary>
    /// The scenario to run: the one named (a file name in the scenario folder, nothing with a folder in it), or the waiting
    /// <c>scenario.json</c>; null where there is neither.
    /// </summary>
    internal static string? Requested(string? named)
    {
        if (named is { Length: > 0 })
        {
            if (named.Contains('/') || named.Contains('\\') || named.Contains("..", StringComparison.Ordinal))
            {
                DiagnosticLog.Info("scenario.refused", ("why", "a folder in the name"));
                return null;
            }

            string path = Path.Combine(Folder, named);
            return File.Exists(path) ? path : null;
        }

        string waiting = Path.Combine(Folder, Waiting);
        return File.Exists(waiting) ? waiting : null;
    }

    /// <summary>
    /// Before the application starts (the heads call this first): the scenario asked for, if any, read once, and the first run's questions
    /// answered as the simulator's self-test answers them (nothing sent, mil or MOA as MOA with inches), so they do not stand in front of
    /// the screens, unless the scenario says <c>"firstRun": "ask"</c>. A question already answered is left as it is. True where one waits.
    /// </summary>
    internal static bool Prepare(string filesFolder, string? named)
    {
        files = filesFolder;
        if (Requested(named) is not { } path)
        {
            return false;
        }

        try
        {
            pending = File.ReadAllText(path);
            // Run once: renamed, so the next start does not run it again.
            File.Move(path, path + ".ran", overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "scenario.read", e);
            return false;
        }

        var store = new GroupLab.App.AppSettingsStore(Path.Combine(filesFolder, "settings.json"));
        JsonObject? root = null;
        try
        {
            root = JsonNode.Parse(pending) as JsonObject;
        }
        catch (JsonException)
        {
            // Said in the results when it runs.
        }

        answerFirst = root?["firstRun"]?.GetValueKind() != JsonValueKind.String || root["firstRun"]!.GetValue<string>() != "ask";
        if (answerFirst)
        {
            AnswerFirstRun(store);
        }

        // The caliber and distance a picture is read with, as the Capture screen's row would have them, so nothing asks for them.
        if (root?["caliber"]?.GetValueKind() == JsonValueKind.String)
        {
            double? distance = root["distanceInches"]?.GetValueKind() == JsonValueKind.Number ? root["distanceInches"]!.GetValue<double>() : null;
            store.SaveShotSetup(root["caliber"]!.GetValue<string>(), distance);
            scriptedCalibre = root["caliber"]!.GetValue<string>();
        }

        return true;
    }

    /// <summary>The caliber the scenario names for its whole run, typed for each picture as a person would (entry 376 item B3).</summary>
    private static string? scriptedCalibre;

    /// <summary>The first run's questions answered where they are still open: nothing sent, and the scope in MOA with inches.</summary>
    internal static void AnswerFirstRun(GroupLab.App.AppSettingsStore store)
    {
        // Entry 505 section 1: a scripted run on a device below iOS 26 accepts the warning as a person would, on this version.
        if (Phone.Platform?.IosVersion is { } ios && UnsupportedIos.Below(ios))
        {
            store.SaveUnsupportedOsAccepted(ios.Trim());
        }

        if (store.LoadSending().Choice == GroupLab.Core.Publication.SendingChoice.Unset)
        {
            store.SaveSending(GroupLab.Core.Publication.SendingChoice.Never, null);
        }

        if (store.LoadErrorChoice() == ErrorReportChoice.Unset)
        {
            store.SaveErrorChoice(ErrorReportChoice.Never);
        }

        // Entry 357's two follow-up questions, asked of an answer already given, are due now the phones' senders are on (entry 379); a
        // run that finds an earlier "Always" answers them too, or the first run's screen stands where Capture should be.
        if (store.ErrorWordingDue())
        {
            store.SaveErrorChoice(store.LoadErrorChoice(), fullLogWording: true);
        }

        if (store.EverythingQuestionDue())
        {
            store.SaveEverythingAsked();
        }

        if (store.LoadSurveyChoice() == GroupLab.Core.Survey.SurveyChoice.Unset)
        {
            store.SaveSurveyChoice(GroupLab.Core.Survey.SurveyChoice.No);
        }

        if (store.LoadScopeAnswer() == GroupLab.App.ScopeAnswer.Unset)
        {
            store.SaveScopeAnswer(GroupLab.App.ScopeAnswer.Moa, GroupLab.Core.Marking.LinearUnit.Inch);
        }
    }

    /// <summary>Runs the scenario <see cref="Prepare"/> read, once the screens are up.</summary>
    internal static void StartIfPrepared()
    {
        if (pending is not { } text)
        {
            return;
        }

        pending = null;
        files = null;
        _ = Task.Run(async () =>
        {
            // The first screen is built a moment after the application starts.
            await Task.Delay(TimeSpan.FromSeconds(2));

            // Entry 352: on Android the application can have read its settings before the scenario answered the first run's questions on
            // disk, and the first Android emulator sweep (run 37008821160) found every screen covered by "Before you start". The settings
            // the application holds are answered too, and the screens built again.
            if (answerFirst)
            {
                await OnUi(() =>
                {
                    AnswerFirstRun(Phone.Settings);
                    Shell.Current?.Restart();
                    return true;
                });
                await Task.Delay(TimeSpan.FromSeconds(1));
            }

            await Run(text);
            Finished?.Invoke(Results);
        });
    }

    /// <summary>One step as written in the file.</summary>
    internal sealed record Step(string Do, JsonObject Fields)
    {
        public string? Text(string name) => Fields[name]?.GetValueKind() == JsonValueKind.String ? Fields[name]!.GetValue<string>() : null;

        public double Number(string name, double otherwise) =>
            Fields[name]?.GetValueKind() == JsonValueKind.Number ? Fields[name]!.GetValue<double>() : otherwise;

        /// <summary>A yes or no field, written as true or false; anything else is <paramref name="otherwise"/>.</summary>
        public bool Flag(string name, bool otherwise = false) => Fields[name]?.GetValueKind() switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => otherwise,
        };
    }

    /// <summary>A scenario's name and steps, from its JSON; a sentence where it cannot be read.</summary>
    internal static (string Name, IReadOnlyList<Step> Steps, bool StopOnFailure)? Parse(string json, out string? why)
    {
        why = null;
        try
        {
            if (JsonNode.Parse(json) is not JsonObject root || root["steps"] is not JsonArray steps)
            {
                why = "a scenario is an object with a list of steps";
                return null;
            }

            var parsed = new List<Step>();
            foreach (var node in steps)
            {
                if (node is not JsonObject step || step["do"]?.GetValueKind() != JsonValueKind.String)
                {
                    why = "every step is an object with \"do\"";
                    return null;
                }

                parsed.Add(new Step(step["do"]!.GetValue<string>().ToLowerInvariant(), step));
            }

            string name = root["name"]?.GetValueKind() == JsonValueKind.String ? root["name"]!.GetValue<string>() : "scenario";
            bool stop = root["stopOnFailure"]?.GetValueKind() != JsonValueKind.False;
            return (name, parsed, stop);
        }
        catch (JsonException e)
        {
            why = "not JSON: " + e.Message;
            return null;
        }
    }

    /// <summary>Runs a scenario's steps and writes what each did. Returns the results' JSON.</summary>
    internal static async Task<JsonObject> Run(string json)
    {
        // Request 126: the open pop-ups the tap check asks about are kept only in a scripted run, never from the application's launch.
        KeyboardRoom.TrackPopups();
        Directory.CreateDirectory(Folder);
        if (Directory.Exists(Results))
        {
            Directory.Delete(Results, recursive: true);
        }

        Directory.CreateDirectory(Results);
        await File.WriteAllTextAsync(Path.Combine(Results, "status"), "running");
        var results = new JsonObject { ["started"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) };
        var done = new JsonArray();
        results["steps"] = done;
        bool ok = true;
        try
        {
            // Entry 376 item B3: the run's caliber, typed for each picture; read here too, for a scenario run inside a test.
            if ((JsonNode.Parse(json) as JsonObject)?["caliber"] is JsonValue named && named.TryGetValue(out string? given))
            {
                scriptedCalibre = given;
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // Parse below says what is wrong with it.
        }

        if (Parse(json, out string? why) is not { } scenario)
        {
            results["error"] = why;
            ok = false;
        }
        else
        {
            results["name"] = scenario.Name;
            DiagnosticLog.Info("scenario.start", ("steps", scenario.Steps.Count));
            await OnUi(() => Presses(true));
            for (int i = 0; i < scenario.Steps.Count; i++)
            {
                var step = scenario.Steps[i];
                var clock = Stopwatch.StartNew();
                string detail;
                bool passed;
                try
                {
                    (passed, detail) = await Do(step);
                }
                catch (Exception e)
                {
                    (passed, detail) = (false, e.GetType().Name + ": " + e.Message);
                }

                done.Add(new JsonObject
                {
                    ["step"] = i + 1,
                    ["do"] = step.Do,
                    ["ok"] = passed,
                    ["ms"] = clock.ElapsedMilliseconds,
                    ["detail"] = detail,
                    ["memoryMb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 1),
                });
                DiagnosticLog.Info("scenario.step", ("n", i + 1), ("do", step.Do), ("ok", passed), ("ms", clock.ElapsedMilliseconds));
                ok &= passed;
                if (!passed && scenario.StopOnFailure)
                {
                    break;
                }
            }
        }

        results["ok"] = ok;
        results["finished"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        await OnUi(() => Presses(false));
        DiagnosticLog.Info("scenario.done", ("ok", ok));
        CopyLog(Path.Combine(Results, "log.txt"), lines: null);
        await File.WriteAllTextAsync(Path.Combine(Results, "results.json"), results.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        await File.WriteAllTextAsync(Path.Combine(Results, "status"), "done");
        return results;
    }

    private static TopLevel? listening;

    private static IDisposable? popups;

    /// <summary>
    /// Entry 447 section 3: while a scenario runs, every press and release the window receives is logged with where it landed and what it
    /// landed on. The simulator's Real taps lost a tap twice where GroupLab's own test said it would reach its button; whether the touch
    /// reached Avalonia at all, or reached something else, is what separates a fault in the application from one before it.
    /// </summary>
    private static bool Presses(bool on)
    {
        if (listening is { } before)
        {
            before.RemoveHandler(InputElement.PointerPressedEvent, Pressed);
            before.RemoveHandler(InputElement.PointerReleasedEvent, Released);
            before.RemoveHandler(InputElement.TappedEvent, Gesture);
            before.RemoveHandler(InputElement.HoldingEvent, Gesture);
            listening = null;
        }

        popups?.Dispose();
        popups = null;
        Watch(null);
        if (on && Shell.Current is { } shell && TopLevel.GetTopLevel(shell) is { } top)
        {
            Watch(top);
            top.AddHandler(InputElement.PointerPressedEvent, Pressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            top.AddHandler(InputElement.PointerReleasedEvent, Released, RoutingStrategies.Tunnel, handledEventsToo: true);
            top.AddHandler(InputElement.TappedEvent, Gesture, RoutingStrategies.Bubble, handledEventsToo: true);
            top.AddHandler(InputElement.HoldingEvent, Gesture, RoutingStrategies.Bubble, handledEventsToo: true);
            listening = top;
            // Entry 447 section 3: a popup that lays a dismissing layer over the window took the simulator's first Next even with a field's
            // hold off, so every popup that opens or closes is said too, with what it holds and what it belongs to.
            popups = Avalonia.Controls.Primitives.Popup.IsOpenProperty.Changed.AddClassHandler<Avalonia.Controls.Primitives.Popup>((popup, change) =>
            {
                var owner = popup.PlacementTarget ?? popup.Parent as Control;
                DiagnosticLog.Info("scenario.popup", ("open", (object)popup.IsOpen), ("holds", popup.Child?.GetType().Name),
                    ("owner", owner?.GetType().Name), ("id", owner is null ? null : AutomationProperties.GetAutomationId(owner)), ("dismiss", popup.IsLightDismissEnabled));
            });
        }

        return on;
    }

    private static Timer? beat;

    private static TopLevel? watched;

    private static readonly Stopwatch Since = Stopwatch.StartNew();

    private static int layouts;

    private static bool stalled;

    /// <summary>
    /// Entry 447 section 3: run 39243232233's log was silent for 35 seconds with the keyboard up before a tap that then never released, so
    /// while a scenario runs the UI thread is asked to answer four times a second at the highest priority, and an answer that took more than
    /// a second is logged with how long it took and how many layout passes ran meanwhile: a stall, and whether it was a layout loop.
    /// </summary>
    /// <summary>Starts or stops the stall watch and the frame count as a scenario does, for the headless tests.</summary>
    internal static void Watching(TopLevel? top) => Watch(top);

    private static void Watch(TopLevel? top)
    {
        generation++;
        beat?.Dispose();
        beat = null;
        if (watched is { } before)
        {
            before.LayoutUpdated -= Laid;
            watched = null;
        }

        if (top is null)
        {
            return;
        }

        watched = top;
        top.LayoutUpdated += Laid;
        int mine = ++generation;
        top.RequestAnimationFrame(_ => Frame(mine));
        beat = new Timer(_ =>
        {
            long asked = Since.ElapsedMilliseconds;
            int passes = Volatile.Read(ref layouts);
            Dispatcher.UIThread.Post(() =>
            {
                long gap = Since.ElapsedMilliseconds - asked;
                if (gap > 1000 && !stalled)
                {
                    stalled = true;
                    DiagnosticLog.Info("scenario.stall", ("ms", gap), ("layouts", Volatile.Read(ref layouts) - passes));
                }
                else if (gap < 300)
                {
                    stalled = false;
                }
            }, DispatcherPriority.Send);
        }, null, 250, 250);
    }

    private static void Laid(object? sender, EventArgs e) => Interlocked.Increment(ref layouts);

    private static int frames;

    private static int generation;

    /// <summary>How many frames have been drawn while a scenario runs; a test replaces it to stand for a screen that has stopped drawing.</summary>
    internal static Func<int> FramesDrawn { get; set; } = CountedFrames;

    /// <summary>The frames counted while a scenario runs.</summary>
    internal static int CountedFrames() => Volatile.Read(ref frames);

    /// <summary>Entry 447 section 3: every frame the window's render loop ticks while a scenario runs is counted, to see whether drawing stopped.</summary>
    private static void Frame(int mine)
    {
        if (mine != generation || watched is not { } top)
        {
            return;
        }

        Interlocked.Increment(ref frames);
        top.RequestAnimationFrame(_ => Frame(mine));
    }

    private static void Gesture(object? sender, RoutedEventArgs e)
    {
        var on = e.Source as Control;
        DiagnosticLog.Info("scenario.gesture", ("what", e.RoutedEvent?.Name), ("state", (e as HoldingRoutedEventArgs)?.HoldingState.ToString()), ("on", on?.GetType().Name),
            ("id", on is null ? null : AutomationProperties.GetAutomationId(on) ?? on.GetVisualAncestors().OfType<Control>().Select(AutomationProperties.GetAutomationId).FirstOrDefault(i => i is not null)));
    }

    private static void Pressed(object? sender, PointerPressedEventArgs e) => Said("pressed", e, sender);

    private static void Released(object? sender, PointerReleasedEventArgs e) => Said("released", e, sender);

    private static void Said(string what, PointerEventArgs e, object? sender)
    {
        var at = sender is Visual top ? e.GetPosition(top) : default;
        var on = e.Source as Control;
        DiagnosticLog.Info("scenario.pointer", ("what", what), ("x", Math.Round(at.X)), ("y", Math.Round(at.Y)), ("on", on?.GetType().Name),
            ("id", on is null ? null : AutomationProperties.GetAutomationId(on) ?? on.GetVisualAncestors().OfType<Control>().Select(AutomationProperties.GetAutomationId).FirstOrDefault(i => i is not null)));
    }

    internal static async Task<(bool, string)> Do(Step step)
    {
        switch (step.Do)
        {
            case "open":
                if (!Enum.TryParse(step.Text("place"), ignoreCase: true, out Shell.Place place) || !Enum.IsDefined(place))
                {
                    return (false, "no place named " + (step.Text("place") ?? "nothing") + "; the places are " + string.Join(", ", Enum.GetNames<Shell.Place>()));
                }

                return await OnUi(() =>
                {
                    Shell.Current?.Show(place);
                    return (Shell.Current is not null, place.ToString());
                });
            case "back":
                return await OnUi(() => (Shell.Current?.Back() == true, Shell.Current?.Showing.ToString() ?? ""));
            case "picture":
                return await Picture(step.Text("file"));
            case "pick":
                return await Pick(step.Text("file"), TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 180), 1, 1800)));
            case "read":
                // The picture read as a chosen one, and then the result, or the question a smaller copy asks, waited for.
                var (given, which) = await Picture(step.Text("file"));
                if (!given)
                {
                    return (false, which);
                }

                return await Wait("ResultView", "A smaller copy", TimeSpan.FromSeconds(step.Number("seconds", 180)));
            case "wait":
                return await Wait(step.Text("screen"), step.Text("text"), TimeSpan.FromSeconds(step.Number("seconds", 60)));
            case "press":
                return await OnUi(() => Press(step.Text("name")));
            case "type":
                return await OnUi(() => Type(step.Text("name"), step.Text("text") ?? ""));
            case "choose":
                return await OnUi(() => Choose(WithLoads(step.Text("name")), step.Text("item"), step.Fields["on"]?.GetValueKind() != JsonValueKind.False));
            case "scroll":
                return await OnUi(() => Scroll(step.Text("name"), step.Text("to"), step.Number("by", 0)));
            case "setting":
                return await OnUi(() => Setting(step.Text("name"), step.Fields["value"]));
            case "reset":
                return await OnUi(() => Reset(step.Text("firstRun") != "ask"));
            case "screenshot":
                return await OnUi(() => Screenshot(Name(step.Text("name"), "screen")));
            case "tree":
                return await OnUi(() => Tree(Name(step.Text("name"), "tree")));
            case "sleep":
                await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 1), 0, 600)));
                return (true, "");
            case "replay":
                return await CameraReplay.Step(step);
            case "record":
                return await OnUi(() => CameraReplay.RecordStep(step));
            case "hold":
                return await Hold(step.Text("tap"), Name(step.Text("name"), "hold"), TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 120), 1, 1800)));
            case "audit":
                return await Audit(Name(step.Text("name"), "audit"), TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 120), 1, 1800)));
            case "expect":
                return await Expect(step, TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 5), 0, 600)));
            case "close":
                return await Close(TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 15), 1, 120)));
            case "demo":
                return await Demo(TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 20), 1, 600)), (int)step.Number("screenshotAt", 0), Name(step.Text("name"), "demo"),
                    step.Flag("screenshotEach"));
            case "second-load":
                return await OnUi(SecondLoad);
            case "sync-sample":
                return await SyncSample(step.Text("text") != "off");
            case "zoom":
                return await Zoom(step.Number("by", 0), step.Text("until"), TimeSpan.FromSeconds(Math.Clamp(step.Number("seconds", 20), 1, 120)));
            case "log":
                int lines = (int)Math.Clamp(step.Number("lines", 200), 1, 100_000);
                string file = Path.Combine(Results, Name(step.Text("name"), "log") + ".txt");
                return (CopyLog(file, lines), Path.GetFileName(file));
            default:
                return (false, $"\"{step.Do}\" is not a step this build knows");
        }
    }

    /// <summary>
    /// Entry 473 section 2: the Sync page as a person sees it with a folder chosen and another device in it, for the walk's picture, in a
    /// folder in GroupLab's own storage (<see cref="PhoneSync.Sample"/>), its setup kept in memory so the phone's settings never change. "off" puts it away.
    /// </summary>
    /// <summary>The two sessions <see cref="SecondLoad"/> made into two loads, the first and the second.</summary>
    private static readonly List<long> loads = [];

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 523 section 2: Compare loads pictured on the phone the way the desktop's picture is made
    /// (Entry109Tests): the newest session, of GroupLab's own generated sample sheet, becomes the first load, and a copy of it a week
    /// before becomes the second, so two loads stand in Sessions. A later step's name may say <c>{first}</c> or <c>{second}</c> for
    /// their ids, as in <c>sessions-choose-{first}</c>.
    /// </summary>
    private static (bool, string) SecondLoad()
    {
        var store = PhoneAnalysis.Store();
        var newest = store.List().Where(s => s.Id > 0).OrderByDescending(s => s.CreatedUtc, StringComparer.Ordinal).FirstOrDefault();
        if (newest is null || store.Get(newest.Id) is not { } record)
        {
            return (false, "no session to make a second load from");
        }

        store.Save(record with { Load = "First load" });
        var weekBefore = DateTime.UtcNow.Date.AddDays(-7);
        long copy = store.Save(record with
        {
            Id = 0, CreatedUtc = weekBefore.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            ShotDate = weekBefore.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Load = "Second load",
        });
        loads.Clear();
        loads.AddRange([newest.Id, copy]);
        return (true, $"session {newest.Id} is the first load and session {copy}, a week before, the second");
    }

    /// <summary>A step's name with <c>{first}</c> and <c>{second}</c> standing for <see cref="SecondLoad"/>'s two sessions.</summary>
    internal static string? WithLoads(string? name) => name is null || loads.Count < 2 ? name
        : name.Replace("{first}", loads[0].ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{second}", loads[1].ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    private static async Task<(bool, string)> SyncSample(bool on)
    {
        if (!on)
        {
            await OnUi(() =>
            {
                PhoneSync.EndSample();
                return true;
            });
            return (true, "off");
        }

        string root = Path.Combine(Folder, "sync-sample");
        var folder = new GroupLab.Core.Sync.DirectorySyncFolder(root);
        Directory.CreateDirectory(root);
        string when = DateTime.UtcNow.AddMinutes(-12).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);
        var device = new JsonObject
        {
            ["format"] = GroupLab.Core.Sync.SyncEngine.Format, ["version"] = GroupLab.Core.Sync.SyncEngine.Version, ["device"] = "sample-computer",
            ["name"] = "Workshop computer", ["lastWrittenUtc"] = when,
        };
        folder.Write($"{GroupLab.Core.Sync.SyncEngine.Root}/devices/sample-computer.json", System.Text.Encoding.UTF8.GetBytes(device.ToJsonString()));
        await OnUi(() =>
        {
            PhoneSync.Sample = folder;
            PhoneSync.Save(GroupLab.Core.Sync.SyncScreens.InFolder(PhoneSync.Setup with { DeviceName = "My phone" }, "GroupLab sync"));
            return true;
        });
        await await OnUi(PhoneSync.Now);
        return (PhoneSync.Others.Count > 0, $"{PhoneSync.Others.Count} other device(s) in the sample folder");
    }

    /// <summary>A file name made safe: letters, digits, dashes and dots only.</summary>
    internal static string Name(string? asked, string otherwise)
    {
        string name = new((asked ?? "").Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.').ToArray());
        return name.Trim('.') is { Length: > 0 } safe ? safe : otherwise;
    }

    internal static Task<T> OnUi<T>(Func<T> function) => Dispatcher.UIThread.InvokeAsync(function).GetTask();

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 446 section 4: the guided demo walked from its first step to its end by Next, failing on a step whose
    /// control is not on its screen within <paramref name="most"/>, and on anything the demo leaves behind: a session, its target or the sample.
    /// Where <paramref name="shotAt"/> names a step, the screen is pictured there, card and all, as <paramref name="shotName"/>; with
    /// <paramref name="every"/>, every step is, as <paramref name="shotName"/>-01 onwards, for the weekly tour audit (entry 526).
    /// </summary>
    private static async Task<(bool, string)> Demo(TimeSpan most, int shotAt, string shotName, bool every = false)
    {
        if (Shell.Current is not { } shell)
        {
            return (false, "no screen to run the demo on");
        }

        int sessions = await OnUi(() => PhoneAnalysis.Store().List().Count);
        int targets = await OnUi(() => shell.Targets.Count);
        await Dispatcher.UIThread.InvokeAsync(() => shell.Demo.Start());
        var missing = new List<string>();
        for (int i = 0; i < PhoneDemo.Steps.Count; i++)
        {
            var clock = Stopwatch.StartNew();
            bool found = false;
            while (clock.Elapsed < most && !(found = await OnUi(() => shell.Demo.Running && shell.Demo.Spotlit is not null && !shell.Demo.Aside)))
            {
                await Task.Delay(250);
            }

            if (!found || await OnUi(() => shell.Demo.At) != i)
            {
                missing.Add($"{i + 1} {PhoneDemo.Steps[i].Control}" + (await OnUi(() => shell.Demo.CoveredBy) is { } over ? $" (covered by {over})" : ""));
            }

            if (i + 1 == shotAt || every)
            {
                await Task.Delay(500);
                await OnUi(() => Screenshot(every ? $"{shotName}-{i + 1:00}" : shotName));
            }

            DiagnosticLog.Info("scenario.demo", ("step", i + 1), ("found", found));
            await Dispatcher.UIThread.InvokeAsync(() => shell.Demo.Next());
        }

        var (left, sample) = await OnUi(() => (PhoneAnalysis.Store().List().Count - sessions + shell.Targets.Count - targets, shell.Demo.SamplePath));
        bool ended = !await OnUi(() => shell.Demo.Running);
        string said = (missing.Count == 0 ? "every step's control found" : "not found: " + string.Join(", ", missing))
            + (ended ? "" : "; still running") + (left == 0 && sample is null ? "; nothing left behind" : $"; {left} left behind");
        return (missing.Count == 0 && ended && left == 0 && sample is null, said);
    }

    /// <summary>What is on screen now, laid out first so a page just opened is there to be found.</summary>
    private static IEnumerable<Visual> Showing()
    {
        if (Shell.Current is not { } shell)
        {
            return [];
        }

        shell.UpdateLayout();
        var showing = shell.GetVisualDescendants().Where(v => v.IsEffectivelyVisible).ToList();
        // Entry 363, issue 19: the keyboard's bar lives in the overlay above the shell, and its Next is a tap like any other.
        if (shell.Keyboard.Bar is { } bar && bar.GetVisualParent() is not null && bar.IsEffectivelyVisible)
        {
            showing.Add(bar);
            showing.AddRange(bar.GetVisualDescendants().Where(v => v.IsEffectivelyVisible));
        }

        return showing;
    }

    /// <summary>A picture in the scenario folder, or in the files folder itself, read as a photograph chosen on the Capture screen.</summary>
    /// <summary>
    /// Entry 388 section 1: a photo handed to the screen showing that asks for one, as if the person had chosen it, so a scenario reaches
    /// the steps after it on the emulator, where nobody is there to choose: Add a store-bought target, whose photo's own work is waited for.
    /// </summary>
    private static async Task<(bool, string)> Pick(string? file, TimeSpan most)
    {
        if (file is not { Length: > 0 } || Name(file, "") != file || Path.Combine(Folder, file) is not { } path || !File.Exists(path))
        {
            return (false, "pick needs a \"file\" in the scenario folder");
        }

        var work = await OnUi(() => Showing().OfType<FingerprintPage>().FirstOrDefault()?.UsePhoto(path));
        if (work is null)
        {
            return (false, "no screen showing asks for a photo");
        }

        if (await Task.WhenAny(work, Task.Delay(most)) != work)
        {
            return (false, $"the photo's work did not finish in {most.TotalSeconds:0} s");
        }

        // The work ends by posting its result to the screen; a call queued after it runs once the screen has it. The emulator's run
        // 37755482923 pressed Next before then, and the page said to take or choose a photo first.
        await OnUi(() => true);
        await OnUi(() => true);
        return (true, file);
    }

    private static async Task<(bool, string)> Picture(string? file)
    {
        if (file is not { Length: > 0 } || Name(file, "") != file)
        {
            return (false, "a picture is a file name in the scenario folder or the files folder");
        }

        string path = Path.Combine(Folder, file);
        if (!File.Exists(path))
        {
            path = Path.Combine(Phone.Platform.FilesFolder, file);
        }

        if (!File.Exists(path))
        {
            return (false, file + " is not in the scenario folder or the files folder");
        }

        var handle = new PhotoHandle(null, null, null, new FileInfo(path).Length, Path.GetExtension(path).ToLowerInvariant(),
            () => Task.FromResult<Stream?>(File.OpenRead(path)));
        return await OnUi(() =>
        {
            Shell.Current?.Show(Shell.Place.Capture);
            if (CapturePage.SharedPicture is not { } shared)
            {
                return (false, "the Capture screen is not there to take it");
            }

            // Entry 376 item B3: a person types the caliber for every target; a scenario names one for the whole run, typed here for it.
            if (CapturePage.Latest is { TypedCalibre.Length: 0 } capture && scriptedCalibre is { Length: > 0 } calibre)
            {
                capture.TypedCalibre = calibre;
            }

            shared([handle]);
            return (true, file);
        });
    }

    private static async Task<(bool, string)> Wait(string? screen, string? text, TimeSpan most)
    {
        if (screen is null && text is null)
        {
            return (false, "wait for a \"screen\" or some \"text\"");
        }

        // Several may be given, separated by |: the first that shows ends the wait, and is said. An hour at most.
        most = TimeSpan.FromSeconds(Math.Clamp(most.TotalSeconds, 0, 3600));
        string[] screens = screen?.Split('|') ?? [];
        string[] texts = text?.Split('|') ?? [];
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < most)
        {
            string? found = await OnUi(() => Showing().Select(v => screens.FirstOrDefault(s => v.GetType().Name == s)
                ?? (v is TextBlock { Text: { } words } ? texts.FirstOrDefault(t => words.Contains(t, StringComparison.Ordinal)) : null))
                .FirstOrDefault(f => f is not null));
            if (found is not null)
            {
                return (true, $"{found} after {clock.Elapsed.TotalSeconds:0.0} s");
            }

            await Task.Delay(250);
        }

        return (false, $"not showing after {most.TotalSeconds:0} s");
    }

    /// <summary>The words a control shows: its own text, or the text of the first words inside it.</summary>
    private static string? Words(Visual visual) => visual switch
    {
        TextBlock block => block.Text,
        ContentControl { Content: string words } => words,
        ContentControl { Content: TextBlock block } => block.Text,
        ContentControl { Content: Visual inside } => inside.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text,
        TextBox box => box.Text,
        _ => null,
    };

    /// <summary>Whether a control answers to a name given it for scripts: its automation id or its automation name.</summary>
    private static bool Named(Control control, string? name) =>
        name is not null && (AutomationProperties.GetAutomationId(control) == name || AutomationProperties.GetName(control) == name);

    /// <summary>The first of <paramref name="controls"/> named <paramref name="name"/>, or else the first whose words are it.</summary>
    private static T? Find<T>(IEnumerable<T> controls, string name) where T : Control
    {
        var all = controls.ToList();
        return all.FirstOrDefault(c => Named(c, name)) ?? all.FirstOrDefault(c => Words(c) == name);
    }

    internal static (bool, string) Press(string? name)
    {
        if (name is null)
        {
            return (false, "press needs a \"name\"");
        }

        // Several may be given, separated by |: the first found is pressed, and is said.
        var buttons = Showing().OfType<Button>().ToList();
        foreach (string each in name.Split('|'))
        {
            var button = Find(buttons, each);
            if (button is null)
            {
                continue;
            }

            if (!button.IsEffectivelyEnabled)
            {
                return (false, each + " is not enabled");
            }

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return (true, each);
        }

        return (false, "no button named " + name);
    }

    private static (bool, string) Type(string? name, string text)
    {
        // A box that suggests as it is typed in (the caliber) takes the words itself; the field inside it is not what is named.
        var showing = Showing().OfType<Control>().ToList();
        if (showing.OfType<AutoCompleteBox>().FirstOrDefault(b => Named(b, name) || b.PlaceholderText == name) is { } suggesting)
        {
            suggesting.Text = text;
            return (true, name ?? "");
        }

        var box = showing.OfType<TextBox>().FirstOrDefault(b => Named(b, name) || b.PlaceholderText == name);
        if (box is null)
        {
            return (false, "no field named " + name);
        }

        box.Text = text;
        return (true, name ?? "");
    }

    /// <summary>An item chosen in a list named <paramref name="name"/>, or a check box, switch or choice so named turned on or off.</summary>
    private static (bool, string) Choose(string? name, string? item, bool on)
    {
        if (name is null)
        {
            return (false, "choose needs a \"name\"");
        }

        var showing = Showing().OfType<Control>().ToList();
        if (showing.OfType<Avalonia.Controls.Primitives.SelectingItemsControl>().FirstOrDefault(l => Named(l, name)) is { } list)
        {
            if (item is null)
            {
                return (false, "choosing in a list needs an \"item\"");
            }

            int index = 0;
            foreach (object? each in list.Items)
            {
                if ((each is Visual visual ? Words(visual) : each?.ToString()) == item)
                {
                    if (!list.IsEffectivelyEnabled)
                    {
                        return (false, name + " is not enabled");
                    }

                    list.SelectedIndex = index;
                    return (true, item);
                }

                index++;
            }

            return (false, $"{name} has no item {item}");
        }

        if (Find(showing.OfType<Avalonia.Controls.Primitives.ToggleButton>(), name) is not { } toggle)
        {
            return (false, "no list, check box or choice named " + name);
        }

        if (!toggle.IsEffectivelyEnabled)
        {
            return (false, name + " is not enabled");
        }

        // A choice among several is chosen, never unchosen: another is chosen instead.
        toggle.IsChecked = toggle is RadioButton || on;
        return (true, $"{name} {(toggle.IsChecked == true ? "on" : "off")}");
    }

    /// <summary>A named control scrolled into view, or the innermost page that scrolls moved by some points or to its top or bottom.</summary>
    private static (bool, string) Scroll(string? name, string? to, double by)
    {
        var showing = Showing().OfType<Control>().ToList();
        if (name is not null)
        {
            if (Find(showing, name) is not { } control)
            {
                return (false, "no control named " + name);
            }

            // Entry 388 section 1: "to": "top" puts the control at the top of what scrolls, so a picture of one card starts at its heading.
            if (to == "top" && control.FindAncestorOfType<ScrollViewer>() is { Content: Visual content } holder
                && control.TranslatePoint(default, content) is { } at)
            {
                double end = Math.Max(0, holder.Extent.Height - holder.Viewport.Height);
                holder.Offset = new Vector(holder.Offset.X, Math.Clamp(at.Y, 0, end));
                return (true, name);
            }

            control.BringIntoView();
            return (true, name);
        }

        var viewer = showing.OfType<ScrollViewer>().LastOrDefault(v => v.Extent.Height > v.Viewport.Height);
        if (viewer is null)
        {
            return (false, "nothing showing scrolls");
        }

        switch (to)
        {
            case "top":
                viewer.ScrollToHome();
                break;
            case "bottom":
                viewer.ScrollToEnd();
                break;
            case null:
                double most = Math.Max(0, viewer.Extent.Height - viewer.Viewport.Height);
                viewer.Offset = new Vector(viewer.Offset.X, Math.Clamp(viewer.Offset.Y + by, 0, most));
                break;
            default:
                return (false, "scroll \"to\" is top or bottom");
        }

        viewer.UpdateLayout();
        return (true, string.Create(CultureInfo.InvariantCulture, $"at {viewer.Offset.Y:0} of {Math.Max(0, viewer.Extent.Height - viewer.Viewport.Height):0}"));
    }

    /// <summary>
    /// One value in the settings file set by its key, as the settings store would write it, or taken away by a null; the place showing is
    /// made again, so a screen opened afterwards reads it.
    /// </summary>
    private static (bool, string) Setting(string? key, JsonNode? value)
    {
        if (key is not { Length: > 0 })
        {
            return (false, "setting needs a \"name\", the key in the settings file");
        }

        string path = Phone.Settings.Path;
        JsonObject file;
        try
        {
            file = File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject existing ? existing : [];
        }
        catch (JsonException e)
        {
            return (false, "the settings file is not JSON: " + e.Message);
        }

        if (value is null)
        {
            file.Remove(key);
        }
        else
        {
            file[key] = value.DeepClone();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, file.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        Shell.Units();
        if (Shell.Current is { } shell && shell.Showing != Shell.Place.Capture)
        {
            shell.Show(shell.Showing);
        }

        DiagnosticLog.Info("scenario.setting", ("key", key));
        return (true, key);
    }

    /// <summary>
    /// What a person's use leaves behind, taken away for a run that starts as a first run: the settings and the sessions with their pictures
    /// and own sheets. The built-in sheets, the scenario folder, the bridge's key and a sitting's kept pictures stay.
    /// </summary>
    internal static readonly string[] ResetTakes = ["settings.json", "sessions.db", "sessions.db-wal", "sessions.db-shm", "sessions.db-journal", "records.json", "sessions", "own-sheets"];

    private static (bool, string) Reset(bool answerFirstRun)
    {
        var kept = new List<string>();
        foreach (string name in ResetTakes)
        {
            string path = Path.Combine(Phone.Platform.FilesFolder, name);
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                kept.Add(name);
            }
        }

        if (answerFirstRun)
        {
            AnswerFirstRun(Phone.Settings);
        }

        Shell.Current?.Restart();
        DiagnosticLog.Info("scenario.reset", ("kept", kept.Count));
        return kept.Count == 0 ? (true, answerFirstRun ? "a first run, its questions answered" : "a first run") : (false, "could not take away " + string.Join(", ", kept));
    }

    private static (bool, string) Screenshot(string name)
    {
        if (Shell.Current is not { } shell || TopLevel.GetTopLevel(shell) is not { } top)
        {
            return (false, "there is no screen to photograph");
        }

        double scale = top.RenderScaling;
        var size = new PixelSize(Math.Max(1, (int)(top.Bounds.Width * scale)), Math.Max(1, (int)(top.Bounds.Height * scale)));
        using var bitmap = new RenderTargetBitmap(size, new Vector(96 * scale, 96 * scale));
        bitmap.Render(top);
        string file = Path.Combine(Results, name + ".png");
        using (var stream = File.Create(file))
        {
            bitmap.Save(stream, PngBitmapEncoderOptions.Default);
        }

        // Entry 388 section 2: every screenshot carries its layout's faults beside it, so a sweep at any size and theme is a quality sweep.
        File.WriteAllText(Path.Combine(Results, name + ".quality.json"), Quality(top, name).ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return (true, Path.GetFileName(file));
    }

    /// <summary>The smallest a control a finger presses may be, either way, in device-independent pixels (entry 388 section 2).</summary>
    internal const double SmallestTouch = 44;

    /// <summary>
    /// Entry 388 section 2, the quality sweep: what is wrong with the layout showing, as the screen's own controls measure it. Four faults:
    /// a control a finger presses under <see cref="SmallestTouch"/> either way ("small", leaving out a scroll bar's arrows); words cut short, by trimming or by a box too
    /// narrow or too short for them ("cut"); anything reaching past the side of the window, where nothing scrolls sideways ("off"); and two
    /// pieces of text drawn over each other ("overlap"). scripts/phone-quality.py gathers them across sizes and themes.
    /// </summary>
    internal static JsonObject Quality(TopLevel top, string name)
    {
        var findings = new JsonArray();
        double wide = top.Bounds.Width, high = top.Bounds.Height;
        Rect Box(Visual v) => v.TransformToVisual(top) is { } to ? new Rect(v.Bounds.Size).TransformToAABB(to) : default;

        // What can be seen of a control: its box cut by every ancestor that clips, so text scrolled under the tab bar, outside its scroll
        // viewer's view, is not text over text. The first emulator sweep (37755482923) reported thirty of those.
        Rect Seen(Visual v) => v.GetVisualAncestors().Where(a => a.ClipToBounds).Aggregate(Box(v), (box, a) => box.Intersect(Box(a)));

        // Drawn at all: a switch keeps its On and Off words both in the tree and hides one by its opacity.
        bool Drawn(Visual v) => v.Opacity * v.GetVisualAncestors().Aggregate(1.0, (o, a) => o * a.Opacity) > 0.01;
        bool OnTop(Visual v) => Shell.Current?.Demo.Layer.IsVisualAncestorOf(v) == true;
        bool SideScrolls(Visual v) => v.GetVisualAncestors().OfType<ScrollViewer>().Any(s => s.Extent.Width > s.Viewport.Width + 1);
        void Add(string kind, Control c, Rect box, string? detail = null) => findings.Add(new JsonObject
        {
            ["kind"] = kind,
            ["type"] = c.GetType().Name,
            ["id"] = AutomationProperties.GetAutomationId(c),
            ["text"] = Words(c) is { } w ? (w.Length > 80 ? w[..80] : w) : null,
            ["x"] = Math.Round(box.X),
            ["y"] = Math.Round(box.Y),
            ["width"] = Math.Round(box.Width, 1),
            ["height"] = Math.Round(box.Height, 1),
            ["detail"] = detail,
        });

        var showing = Showing().OfType<Control>().Where(c => c.Bounds.Width > 0 && c.Bounds.Height > 0).ToList();
        var texts = new List<(TextBlock Text, Rect Box)>();
        foreach (var c in showing)
        {
            var box = Box(c);
            bool inView = box.Bottom > 0 && box.Y < high;
            if (c is Button or Avalonia.Controls.Primitives.ToggleButton or TextBox or ComboBox or Slider
                && c.IsEffectivelyEnabled && inView && (box.Width < SmallestTouch - 0.5 || box.Height < SmallestTouch - 0.5)
                && c.GetVisualAncestors().OfType<Button>().FirstOrDefault() is null
                && c.GetVisualAncestors().OfType<Avalonia.Controls.Primitives.ScrollBar>().FirstOrDefault() is null)
            {
                Add("small", c, box);
            }

            if (c is TextBlock { Text.Length: > 0 } text)
            {
                var layout = text.TextLayout;
                bool trimmed = layout.TextLines.Any(l => l.HasCollapsed);
                bool narrow = layout.WidthIncludingTrailingWhitespace > text.Bounds.Width + 1 && text.TextWrapping == Avalonia.Media.TextWrapping.NoWrap;
                bool short_ = layout.Height > text.Bounds.Height + 1;
                if (inView && (trimmed || narrow || short_))
                {
                    Add("cut", c, box, trimmed ? "trimmed" : narrow ? "wider than its box" : "taller than its box");
                }

                if (inView && Drawn(text) && Seen(text) is { Width: > 0, Height: > 0 } seen)
                {
                    texts.Add((text, seen));
                }
            }

            if ((c is TextBlock or Button or TextBox or Image) && (box.X < -1 || box.Right > wide + 1) && !SideScrolls(c))
            {
                Add("off", c, box, box.X < -1 ? "past the left side" : "past the right side");
            }
        }

        for (int i = 0; i < texts.Count; i++)
        {
            for (int j = i + 1; j < texts.Count; j++)
            {
                var (a, boxA) = texts[i];
                var (b, boxB) = texts[j];
                var both = boxA.Intersect(boxB);
                // Entry 446: the guided demo's card is drawn over the page on purpose, as a sheet is, so its words over the page's are not a fault.
                if (both.Width > 2 && both.Height > 2 && !a.IsVisualAncestorOf(b) && !b.IsVisualAncestorOf(a) && OnTop(a) == OnTop(b))
                {
                    Add("overlap", a, boxA, "over " + (b.Text is { Length: > 40 } t ? t[..40] : b.Text));
                }
            }
        }

        // Entry 411 section 2.4: the middle size of the text the frame shows, so the largest-text pass can be held to larger text than the
        // plain one (scripts/phone-sweep-check.py --larger).
        var sizes = texts.Select(t => t.Text.FontSize).Order().ToList();
        return new JsonObject
        {
            ["screen"] = name,
            ["width"] = Math.Round(wide),
            ["height"] = Math.Round(high),
            ["dark"] = top.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark,
            ["text"] = sizes.Count == 0 ? null : Math.Round(sizes[sizes.Count / 2], 2),
            // Entry 413 section 2.2: how the bar along the bottom is drawn, where it shows: "names" or "icons" (Alan chose B, icons alone at
            // text sizes where a name would not fit).
            ["bar"] = top.GetVisualDescendants().OfType<NavBar>().FirstOrDefault(b => b.IsEffectivelyVisible) is { } bar ? (bar.IconsOnly ? "icons" : "names") : null,
            ["findings"] = findings,
        };
    }

    /// <summary>
    /// Entry 353: where the application's view sits on the screen, in the units a tool that taps the screen works in, and whether those
    /// units are the screen's pixels. The Android head sets it, because <c>adb shell input</c> taps in pixels from the screen's corner;
    /// left unset, the view fills the screen from its corner and Avalonia's units are the screen's own, as on iOS, whose taps are in points.
    /// </summary>
    internal static Func<(double X, double Y, bool Pixels)>? ScreenPlace { get; set; }

    /// <summary>
    /// Entry 353: whether the system's own sheet is up over GroupLab Dev, the photo picker above all, which GroupLab does not draw and a
    /// tap cannot be aimed at. The iOS head sets it; null where the system's pickers are activities of their own, as on Android.
    /// </summary>
    internal static Func<bool>? SystemSheetUp { get; set; }

    /// <summary>Closes the system's own sheet as its Cancel would; true where one was up. The iOS head sets it.</summary>
    internal static Func<bool>? CloseSystemSheet { get; set; }

    /// <summary>
    /// Entry 353: whatever the last tap opened over the Capture screen, closed: the system's sheet where one is up, or else the camera,
    /// and then made sure of. The second run on the simulator (37089660899) left the photo picker that Take a picture opens there, having
    /// no camera, over the screen, and every tap after it chose pictures in the picker instead of pressing GroupLab's buttons. The third
    /// (37091489314) closed once, found nothing, and said so, while the picker was still on its way: the camera's place asks for it a
    /// moment after it shows. So this keeps closing whatever appears until nothing has been up for <see cref="Quiet"/>, and fails, saying
    /// so, where a system sheet is still up when <paramref name="most"/> has passed.
    /// Entry 432: a picker asked for and not yet on screen is on its way, not left open. On a slow simulator the camera's place asked for
    /// it 2.8 s after it showed (run 38513312105), past the quiet time, and this failed in the moment between the asking and the picker
    /// appearing; so such a picker is waited for, and closed, within <paramref name="most"/>, and only one still unseen then is a failure.
    /// </summary>
    /// <summary>
    /// Entry 508 section 4: the result's picture of the sheet zoomed, for the walk's picture of the holes' tags. The picture is put at the top
    /// of the page first, so the screenshot shows it. "by" enlarges it that many times at once (a number under 1 makes it smaller, and fitted
    /// again at the least); "until": "tags" enlarges it by a quarter at a time, letting each be drawn, until the tags show, and fails if
    /// they never do by the most it zooms or the time given.
    /// </summary>
    private static async Task<(bool, string)> Zoom(double by, string? until, TimeSpan most)
    {
        var picture = await OnUi(() =>
        {
            var found = Showing().OfType<ResultView.SheetPicture>().FirstOrDefault();
            if (found?.FindAncestorOfType<ScrollViewer>() is { Content: Visual content } holder && found.TranslatePoint(default, content) is { } at)
            {
                holder.Offset = new Vector(holder.Offset.X, Math.Clamp(at.Y, 0, Math.Max(0, holder.Extent.Height - holder.Viewport.Height)));
            }

            if (found is not null && by > 0)
            {
                found.ZoomBy(by);
            }

            return found;
        });
        if (picture is null)
        {
            return (false, "no picture of a sheet is showing");
        }

        if (until == "tags")
        {
            var stop = Stopwatch.StartNew();
            while (true)
            {
                await Task.Delay(300);
                var (shown, zoom) = await OnUi(() => (picture.TagsShown, picture.Zoom));
                if (shown)
                {
                    break;
                }

                if (zoom >= ResultView.SheetPicture.MostZoom - 1e-9 || stop.Elapsed > most)
                {
                    return (false, string.Create(CultureInfo.InvariantCulture, $"no tags by {zoom:0.##} times"));
                }

                await OnUi(() =>
                {
                    picture.ZoomBy(1.25);
                    return true;
                });
            }
        }

        double now = await OnUi(() => picture.Zoom);
        return (true, string.Create(CultureInfo.InvariantCulture, $"{now:0.##} times"));
    }

    private static async Task<(bool, string)> Close(TimeSpan most)
    {
        var closed = new List<string>();
        var clock = Stopwatch.StartNew();
        var quiet = Stopwatch.StartNew();
        while (clock.Elapsed < most)
        {
            string? what = await OnUi(CloseOne);
            if (what is not null)
            {
                closed.Add(what);
                quiet.Restart();
            }
            else if (quiet.Elapsed >= Quiet && !await OnUi(() => SystemSheetUp?.Invoke() == true) && PickerLeftOpen() is null)
            {
                return (true, (closed.Count == 0 ? "nothing was open" : "closed " + string.Join(", then ", closed))
                    + $"; nothing up for {Quiet.TotalSeconds:0.#} s");
            }

            await Task.Delay(200);
        }

        bool sheet = await OnUi(() => SystemSheetUp?.Invoke() == true);
        string said = closed.Count == 0 ? "nothing closed" : "closed " + string.Join(", then ", closed);
        if (!sheet && PickerLeftOpen() is { } open)
        {
            return (false, $"{open} after {most.TotalSeconds:0} s ({said})");
        }

        return sheet ? (false, $"a system sheet is still up after {most.TotalSeconds:0} s ({said})") : (true, said);
    }

    /// <summary>
    /// A check that does not trust the look for a system sheet: every photo picker opened since the last hold (the log's <c>ios.pick</c>)
    /// must have answered (<c>phone.pick</c>) or been closed by the scenario (<c>scenario.sheet</c>). Where one has done neither, the look
    /// did not see it, and the taps after it would land in it; said here, where it happened, rather than as every later step failing.
    /// </summary>
    private static string? PickerLeftOpen()
    {
        string since = string.Join('\n', (LogLines(null) ?? "").Split('\n').Skip(logMark));
        int opened = System.Text.RegularExpressions.Regex.Count(since, @"\bios\.pick\s");
        int ended = System.Text.RegularExpressions.Regex.Count(since, @"\b(phone\.pick|scenario\.sheet)\s");
        return opened > ended
            ? $"the photo picker was opened {opened} time(s) since the last hold and answered or closed {ended}: it is still over the screen, and the look for a system sheet does not see it"
            : null;
    }

    /// <summary>How long nothing may be open before <c>close</c> is sure the screen is GroupLab's own again.</summary>
    internal static TimeSpan Quiet { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>One thing over the Capture screen closed, and which; null where nothing was.</summary>
    private static string? CloseOne()
    {
        if (CloseSystemSheet?.Invoke() == true)
        {
            return "the system's sheet";
        }

        // The Shell's own back, which closes the camera on Capture and does nothing else there.
        return Shell.Current is { Showing: Shell.Place.Capture } shell && shell.Back() ? "the camera" : null;
    }

    /// <summary>A rectangle in the window's coordinates as it lies on the screen, in the units a tap is given in.</summary>
    internal static Rect OnScreen(TopLevel top, Rect box)
    {
        var (x, y, pixels) = ScreenPlace?.Invoke() ?? (0, 0, false);
        double scale = pixels ? top.RenderScaling : 1;
        return new Rect(x + box.X * scale, y + box.Y * scale, box.Width * scale, box.Height * scale);
    }

    private static JsonObject Place(Rect box) => new()
    {
        ["x"] = Math.Round(box.X, 1),
        ["y"] = Math.Round(box.Y, 1),
        ["width"] = Math.Round(box.Width, 1),
        ["height"] = Math.Round(box.Height, 1),
    };

    /// <summary>
    /// The controls showing, each with its type, automation name, words, place in the window and on the screen (<see cref="ScreenPlace"/>),
    /// and whether it can be used.
    /// </summary>
    internal static JsonArray Elements()
    {
        var all = new JsonArray();
        if (Shell.Current is not { } shell || TopLevel.GetTopLevel(shell) is not { } top)
        {
            return all;
        }

        foreach (var visual in Showing().OfType<Control>())
        {
            string? name = AutomationProperties.GetName(visual);
            string? words = visual is Panel or Border or Avalonia.Controls.Presenters.ContentPresenter ? null : Words(visual);
            if (name is null && words is null && AutomationProperties.GetAutomationId(visual) is null
                && visual is not (Button or TextBox or Avalonia.Controls.Primitives.ToggleButton or Avalonia.Controls.Primitives.SelectingItemsControl))
            {
                continue;
            }

            var box = visual.TransformToVisual(top) is { } to ? new Rect(visual.Bounds.Size).TransformToAABB(to) : default;
            all.Add(new JsonObject
            {
                ["type"] = visual.GetType().Name,
                ["id"] = AutomationProperties.GetAutomationId(visual),
                ["name"] = name,
                ["text"] = words,
                ["x"] = Math.Round(box.X),
                ["y"] = Math.Round(box.Y),
                ["width"] = Math.Round(box.Width),
                ["height"] = Math.Round(box.Height),
                ["screen"] = Place(OnScreen(top, box)),
                ["enabled"] = visual.IsEffectivelyEnabled,
            });
        }

        return all;
    }

    /// <summary>The file a <c>hold</c> step writes for the script that taps, and takes away once the tap is done.</summary>
    internal const string HoldFile = "hold.json";

    /// <summary>What the script that taps writes before it takes the hold away: <c>{"ok": true, "detail": "..."}</c>.</summary>
    internal const string TappedFile = "tapped.json";

    /// <summary>The file an <c>audit</c> step writes for the script that reads the screen, and the script's answer (entry 461).</summary>
    internal const string AuditFile = "audit.json";

    internal const string AuditedFile = "audited.json";

    /// <summary>How many lines the log had when the last hold began; <c>expect</c>'s <c>"log"</c> looks only at the lines after it.</summary>
    private static int logMark;

    /// <summary>
    /// Entry 353, Fenix's report of TestFlight build 157: every button did nothing on an iPhone while a field had the focus, and the sweep
    /// passed, because it presses buttons by raising their click and a finger's press never went through the screen's input at all. A
    /// <c>hold</c> stops the scenario and writes <see cref="HoldFile"/> into the results: the control to tap (<c>"tap"</c>, an automation
    /// id), every control showing with its place on the screen (<see cref="Elements"/>), the view's own place, the top of whatever covers
    /// the bottom of the screen while the keyboard is up, and whether a press at the middle of the control would reach it. A script outside
    /// (scripts/touch-test.py) taps there with the platform's own touch, an XCUITest runner on the simulator and adb on Android, writes
    /// <see cref="TappedFile"/>, and takes the hold away; the scenario then goes on, and an <c>expect</c> step says whether the tap did its
    /// job. The hold is kept as <c>name.json</c> beside the results.
    /// </summary>
    private static async Task<(bool, string)> Hold(string? tap, string name, TimeSpan most)
    {
        if (tap is not { Length: > 0 })
        {
            return (false, "hold needs a \"tap\", the automation id of the control to tap");
        }

        int mark = LogLines(null)?.Split('\n').Length ?? 0;
        string? field = await OnUi(FocusedField);
        var (ok, detail) = await HoldOnce(tap, name, most);
        if (!OnTheKeyboardBar(tap) || field is null || !KeyboardWentByItself((LogLines(null) ?? "").Split('\n').Skip(mark)))
        {
            return (ok, detail);
        }

        // Entry 523 section 1, ios app run 45549873792: the simulator's screen thread stood still for six seconds after the first keyboard
        // on Targets, and then the system put the keyboard away by itself with the distance field still focused, before the press on Next;
        // the press found no bar and landed on the page. GroupLab did not close it and cannot keep it up. A person whose keyboard went would
        // tap the field again, so the scenario does that, with a real press, waits for the keyboard, and presses the bar again; a field that
        // does not bring its keyboard back is a failure like any other.
        DiagnosticLog.Info("scenario.keyboard-gone", ("tap", tap), ("field", field));
        var (again, why) = await HoldOnce(field, name + "-field-again", most);
        if (!again)
        {
            return (false, $"{tap}: the system put the keyboard away by itself before the press, and tapping {field} again failed: {why}");
        }

        var clock = Stopwatch.StartNew();
        while (await OnUi(() => Shell.Current?.Keyboard.KeyboardTop) is null && clock.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(200);
        }

        var (pressed, said) = await HoldOnce(tap, name + "-again", most);
        return (pressed, $"{said} (the system put the keyboard away by itself before the first press; {field} was tapped again)");
    }

    /// <summary>The automation id of the field with the focus, or null where none has it or it has no id.</summary>
    private static string? FocusedField() =>
        Shell.Current is { } shell && TopLevel.GetTopLevel(shell)?.FocusManager?.GetFocusedElement() is Visual focused
        && focused.GetSelfAndVisualAncestors().OfType<TextBox>().FirstOrDefault() is { } box
            ? AutomationProperties.GetAutomationId(box) is { Length: > 0 } id ? id : null
            : null;

    private static bool OnTheKeyboardBar(string tap) => tap.StartsWith("keyboard-", StringComparison.Ordinal);

    /// <summary>
    /// Entry 523 section 1: the log since a hold began says the system closed the keyboard while a field kept the focus, before any press
    /// reached the keyboard's bar. A press on Next closes and opens the keyboard too, but only after the bar has said it was pressed.
    /// </summary>
    internal static bool KeyboardWentByItself(IEnumerable<string> since)
    {
        foreach (string line in since)
        {
            if (line.Contains("keyboard.bar", StringComparison.Ordinal) && line.Contains("pointer=pressed", StringComparison.Ordinal))
            {
                return false;
            }

            if (line.Contains("keyboard.closed", StringComparison.Ordinal) && line.Contains("the system said it closed", StringComparison.Ordinal)
                && line.Contains("focused=True", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<(bool, string)> HoldOnce(string tap, string name, TimeSpan most)
    {
        string hold = Path.Combine(Results, HoldFile);
        string tapped = Path.Combine(Results, TappedFile);
        File.Delete(tapped);
        var said = await Settled(tap);
        logMark = LogLines(null)?.Split('\n').Length ?? 0;
        string text = said.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(Results, name + ".json"), text);
        // Written whole and then renamed, so the script never reads half of it.
        await File.WriteAllTextAsync(hold + ".part", text);
        File.Move(hold + ".part", hold, overwrite: true);
        DiagnosticLog.Info("scenario.hold", ("tap", tap));

        var clock = Stopwatch.StartNew();
        while (File.Exists(hold) && clock.Elapsed < most)
        {
            await Task.Delay(100);
        }

        if (File.Exists(hold))
        {
            File.Delete(hold);
            return (false, $"nothing tapped {tap} in {most.TotalSeconds:0} s");
        }

        if (!File.Exists(tapped))
        {
            return (false, $"the script took the hold for {tap} away without saying what it did");
        }

        try
        {
            var answer = JsonNode.Parse(await File.ReadAllTextAsync(tapped)) as JsonObject;
            bool ok = answer?["ok"]?.GetValueKind() == JsonValueKind.True;
            string detail = answer?["detail"]?.GetValueKind() == JsonValueKind.String ? answer["detail"]!.GetValue<string>() : "";
            return (ok, $"{tap}: {detail}");
        }
        catch (JsonException e)
        {
            return (false, $"{tap}: what the script wrote is not JSON: {e.Message}");
        }
        finally
        {
            File.Delete(tapped);
        }
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 461 section 2.1: an <c>audit</c> stops the scenario on a screen and writes <see cref="AuditFile"/>, the
    /// screen's name and what <see cref="HoldFor"/> says about every control showing, its place, the view's place and its units. A script
    /// outside (scripts/screen-reader-audit.py) reads the same screen with the platform's own tooling, the accessibility node tree over
    /// adb on Android and XCTest's accessibility audit on the simulator, keeps what it found beside its own results, writes
    /// <see cref="AuditedFile"/> and takes the audit file away; the scenario then goes on. The script judges, not this: the step fails
    /// only when nothing answered.
    /// </summary>
    private static async Task<(bool, string)> Audit(string name, TimeSpan most)
    {
        string audit = Path.Combine(Results, AuditFile);
        string audited = Path.Combine(Results, AuditedFile);
        File.Delete(audited);
        var said = await OnUi(() => Look(string.Empty));
        said.Remove("tap");
        said["name"] = name;
        string text = said.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(Results, name + ".audit.json"), text);
        await File.WriteAllTextAsync(audit + ".part", text);
        File.Move(audit + ".part", audit, overwrite: true);
        DiagnosticLog.Info("scenario.audit", ("screen", name));

        var clock = Stopwatch.StartNew();
        while (File.Exists(audit) && clock.Elapsed < most)
        {
            await Task.Delay(100);
        }

        if (File.Exists(audit))
        {
            File.Delete(audit);
            return (false, $"nothing read {name} in {most.TotalSeconds:0} s");
        }

        try
        {
            var answer = File.Exists(audited) ? JsonNode.Parse(await File.ReadAllTextAsync(audited)) as JsonObject : null;
            string detail = answer?["detail"]?.GetValueKind() == JsonValueKind.String ? answer["detail"]!.GetValue<string>() : "no answer";
            return (answer is not null, $"{name}: {detail}");
        }
        catch (JsonException e)
        {
            return (false, $"{name}: what the script wrote is not JSON: {e.Message}");
        }
        finally
        {
            File.Delete(audited);
        }
    }

    /// <summary>How a hold looks at the screen: <see cref="HoldFor"/>, which a test replaces to give a first look that is behind.</summary>
    internal static Func<string, JsonObject> Look { get; set; } = HoldFor;

    /// <summary>The longest a hold waits for the control to be drawn where it lies (<see cref="Settled"/>).</summary>
    internal static TimeSpan MostSettling { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>The longest a hold waits through a pause in which nothing is drawn at all (<see cref="Settled"/>).</summary>
    internal static TimeSpan MostWithoutDrawing { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Entry 353, the first run on the simulator (run 37087711129): the hold for Continue, worked out 0.4 s after the keyboard raised the
    /// caliber question and while the screenshot before it held the screen's thread, found the page under Continue's middle and refused
    /// to tap. The places come from a layout run there and then, but what a press reaches is found in what was last drawn, and the
    /// question had not yet been drawn in its new place. A person taps what is drawn, and the press is judged against the same drawing,
    /// so a person never meets this; the test did, by looking before the screen had caught up. So a hold looks again a fifth of a second
    /// later until the control has stayed in one place and a press at its middle reaches it, <see cref="MostSettling"/> at most, and says
    /// how long that took. One that never settles is said as before, and is then the application's fault, not the test's.
    /// </summary>
    private static async Task<JsonObject> Settled(string tap)
    {
        var clock = Stopwatch.StartNew();
        var said = await OnUi(() => Look(tap));
        int looks = 1;

        // Entry 447 section 3: the simulator draws nothing for two to six seconds after its first keyboard, while the screen's thread
        // answers at once (run 39292731869: 131 frames from the keyboard opening until 2.3 s later), and a press is judged against the last
        // drawing, so the keyboard bar's Next was unreachable until drawing resumed and the hold gave up first. Only time in which frames
        // were drawn counts toward settling; a pause in drawing is waited out up to MostWithoutDrawing and said, so it is never taken for a
        // control covered by something.
        var drawing = TimeSpan.Zero;
        var paused = TimeSpan.Zero;
        int drawn = FramesDrawn();
        while (drawing < MostSettling && paused < MostWithoutDrawing)
        {
            var lap = Stopwatch.StartNew();
            await Task.Delay(200);
            int counted = FramesDrawn();
            if (counted != drawn || watched is null)
            {
                drawing += lap.Elapsed;
            }
            else
            {
                paused += lap.Elapsed;
            }

            drawn = counted;
            var again = await OnUi(() => Look(tap));
            looks++;
            bool still = Where(again, tap) is { } now && now == Where(said, tap);
            said = again;
            if (still && said["reached"]?.GetValueKind() == JsonValueKind.True)
            {
                break;
            }
        }

        said["settledMs"] = clock.ElapsedMilliseconds;
        said["notDrawnMs"] = (long)paused.TotalMilliseconds;
        said["looks"] = looks;
        return said;
    }

    /// <summary>The place on the screen a hold gives the control it names, as text to compare; null where it is not showing.</summary>
    private static string? Where(JsonObject said, string tap) =>
        said["controls"]?.AsArray().OfType<JsonObject>().FirstOrDefault(c => c["id"]?.GetValue<string>() == tap)?["screen"]?.ToJsonString();

    /// <summary>A visual as the last drawing has it: shown or not, its opacity, where it sits in its holder and its size, beside its layout.</summary>
    private static JsonNode Drawn(Visual visual)
    {
        var drawn = Avalonia.Rendering.Composition.ElementComposition.GetElementVisual(visual);
        return new JsonObject
        {
            ["type"] = visual.GetType().Name,
            ["layout"] = $"{visual.Bounds.X:0},{visual.Bounds.Y:0} {visual.Bounds.Width:0}x{visual.Bounds.Height:0}",
            ["drawn"] = drawn is null ? null : $"{drawn.Offset.X:0},{drawn.Offset.Y:0} {drawn.Size.X:0}x{drawn.Size.Y:0}",
            ["shown"] = drawn?.Visible,
            ["opacity"] = drawn is null ? null : Math.Round(drawn.Opacity, 2),
        };
    }

    /// <summary>One holder as a hit test sees it: its place, whether it takes input, is enabled and shown, clips, its layer and transform.</summary>
    internal static string Holder(Visual v) => string.Create(CultureInfo.InvariantCulture,
        $"{v.GetType().Name} {v.Bounds.X:0},{v.Bounds.Y:0} {v.Bounds.Width:0}x{v.Bounds.Height:0} hit={(v as InputElement)?.IsHitTestVisible} on={(v as InputElement)?.IsEffectivelyEnabled} seen={v.IsEffectivelyVisible} clip={v.ClipToBounds} z={v.ZIndex} turned={v.RenderTransform is not null} drawn={Drew(v)}");

    private static string Drew(Visual v) => Avalonia.Rendering.Composition.ElementComposition.GetElementVisual(v) is { } d
        ? string.Create(CultureInfo.InvariantCulture, $"{d.Offset.X:0},{d.Offset.Y:0}/{d.Size.X:0}x{d.Size.Y:0}/{(d.Visible ? "shown" : "hidden")}/{(d.ClipToBounds ? "clips" : "open")}/{d.Opacity:0.##}")
        : "none";

    /// <summary>What a hold says to the script that taps: see <see cref="Hold"/>.</summary>
    internal static JsonObject HoldFor(string tap)
    {
        var said = new JsonObject { ["tap"] = tap };
        if (Shell.Current is not { } shell || TopLevel.GetTopLevel(shell) is not { } top)
        {
            said["controls"] = new JsonArray();
            return said;
        }

        var controls = Elements();
        var (_, _, pixels) = ScreenPlace?.Invoke() ?? (0, 0, false);
        said["units"] = pixels ? "pixels" : "points";
        said["view"] = Place(OnScreen(top, new Rect(top.Bounds.Size)));
        // The keyboard is the system's, outside what Avalonia can find under a point, so its top is said; the bar on it is Avalonia's own,
        // and covers the page, but not itself: a tap on the bar's Next (issue 19) is measured against the keyboard alone.
        bool onBar = Showing().OfType<Control>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == tap) is { } aimed
            && aimed.GetVisualAncestors().OfType<Avalonia.Controls.Primitives.OverlayLayer>().Any();
        double? covered = shell.Keyboard.KeyboardTop is { } keyboardTop ? keyboardTop - (onBar ? 0 : KeyboardRoom.BarHeight) : null;
        said["coveredFrom"] = covered is { } from ? Math.Round(OnScreen(top, new Rect(0, from, 0, 0)).Y, 1) : null;

        // Whether a press at the middle of the control reaches it, or something lies over it there.
        var target = Showing().OfType<Control>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == tap);
        if (target?.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), top) is { } middle)
        {
            // A control in the overlay, as the keyboard's bar is, is hit tested there: the window's own test reaches the page beneath it.
            var overlay = target.GetVisualAncestors().OfType<Avalonia.Controls.Primitives.OverlayLayer>().FirstOrDefault();
            var under = overlay is not null && target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), overlay) is { } inLayer
                ? overlay.InputHitTest(inLayer) as Visual
                : top.InputHitTest(middle) as Visual;
            bool reached = under is not null && (under == target || target.IsVisualAncestorOf(under));
            // Entry 447 section 3: an open menu lays a layer over the whole window that takes the next tap to close it; a tap is not said to
            // reach its control while one is up, whatever lies under it. Entry 523 section 1: unless every menu open lets the press that
            // closes it go on to what lies under it, as a field's Cut, Copy and Paste menu does; then the press reaches the control.
            if (reached && top.InputHitTest(middle) is Visual first && first.GetType().Name == "LightDismissOverlayLayer"
                && !KeyboardRoom.PressGoesThroughTheMenus(top))
            {
                reached = false;
                under = first;
            }
            said["reached"] = reached && (covered is null || middle.Y < covered);
            said["under"] = under?.GetType().Name;
            if (!reached)
            {
                // Entry 447 section 3: the iOS self-test twice lost the first press on the keyboard bar's Next while the bar was laid out in its
                // place; once a press there reached nothing for five seconds. What a press reaches is judged against what was last drawn, so
                // where the control is not reached, what the drawing holds for it and its holders is said, beside what the window's own test finds.
                said["drawn"] = new JsonArray([.. new[] { target }.Concat(target.GetVisualAncestors().Take(4)).Select(Drawn)]);
                said["windowUnder"] = (top.InputHitTest(middle) as Visual)?.GetType().Name;
                // Entry 447 section 3: in every run the bar's Next went unreached for three to six seconds after the first keyboard, and only
                // the first; the drawing had it in place and even the overlay's own test found nothing there. So what decides a hit test is
                // said for the control and every holder up to the window, one field each, and every visual at the point, unfiltered.
                var chain = new[] { target }.Concat(target.GetVisualAncestors()).ToList();
                var fields = new List<(string Key, object? Value)> { ("tap", tap), ("under", under?.GetType().Name) };
                fields.AddRange(chain.Select((v, i) => ("h" + i.ToString(CultureInfo.InvariantCulture), (object?)Holder(v))));
                fields.Add(("at", string.Join(",", top.GetVisualsAt(middle).Select(v => v.GetType().Name).Take(16))));
                fields.Add(("frames", Volatile.Read(ref frames)));
                DiagnosticLog.Info("scenario.unreached", [.. fields]);
            }
        }

        said["controls"] = controls;
        return said;
    }

    /// <summary>
    /// Entry 353: what a tap should have done, looked at until it is so or <paramref name="most"/> has passed. A control <c>"name"</c>d
    /// (automation id, automation name or words) is <c>"showing"</c> or not, and says <c>"text"</c>; the keyboard is up or not
    /// (<c>"keyboard"</c>); the camera, or the line asking for it, is on the Capture screen or not (<c>"camera"</c>; where the device has no
    /// camera, as the iOS Simulator, the photo picker it opens instead counts: the log says <c>camera.none</c> and the system's sheet is
    /// up); a line in the log since
    /// the last hold holds one of <c>"log"</c>'s words, several separated by |; the control <c>"focused"</c> names has the focus
    /// (entry 363, issue 19: where the keyboard bar's Next goes). All that is given must be so at once.
    /// </summary>
    private static async Task<(bool, string)> Expect(Step step, TimeSpan most)
    {
        string? name = step.Text("name");
        string? text = step.Text("text");
        string? log = step.Text("log");
        bool? showing = Flag(step, "showing");
        bool? keyboard = Flag(step, "keyboard");
        bool? camera = Flag(step, "camera");
        string? focused = step.Text("focused");
        if (name is null && keyboard is null && camera is null && log is null && focused is null)
        {
            return (false, "expect needs a \"name\", \"keyboard\", \"camera\", \"focused\" or \"log\"");
        }

        var clock = Stopwatch.StartNew();
        string why;
        while (true)
        {
            string since = string.Join('\n', (LogLines(null) ?? "").Split('\n').Skip(logMark));
            why = await OnUi(() => Unmet(name, text, showing, keyboard, camera, since) ?? NotFocused(focused)) ?? "";
            if (why.Length == 0 && log is not null)
            {
                why = log.Split('|').Any(l => since.Contains(l, StringComparison.Ordinal)) ? "" : $"no line in the log with {log} since the last hold";
            }

            if (why.Length == 0)
            {
                return (true, $"as expected after {clock.Elapsed.TotalSeconds:0.0} s");
            }

            if (clock.Elapsed >= most)
            {
                return (false, why);
            }

            await Task.Delay(200);
        }
    }

    private static bool? Flag(Step step, string name) => step.Fields[name]?.GetValueKind() switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };

    /// <summary>Why the control named does not have the focus, in words; null where it does, or where nothing was named.</summary>
    private static string? NotFocused(string? focused)
    {
        if (focused is null)
        {
            return null;
        }

        var control = Find(Showing().OfType<Control>().ToList(), focused);
        var holder = Shell.Current is { } shell ? TopLevel.GetTopLevel(shell)?.FocusManager?.GetFocusedElement() as Control : null;
        if (control is null)
        {
            return focused + " is not showing";
        }

        return holder is not null && (ReferenceEquals(holder, control) || holder.GetVisualAncestors().Contains(control)) ? null
            : $"{focused} does not have the focus; {(holder is null ? "nothing" : AutomationProperties.GetAutomationId(holder) ?? holder.GetType().Name)} has it";
    }

    /// <summary>The first of what was expected that is not so, in words; null where all of it is.</summary>
    private static string? Unmet(string? name, string? text, bool? showing, bool? keyboard, bool? camera, string since)
    {
        var controls = Showing().OfType<Control>().ToList();
        if (name is not null)
        {
            var control = Find(controls, name);
            if (showing == false)
            {
                if (control is not null)
                {
                    return name + " is still showing";
                }
            }
            else if (control is null)
            {
                return name + " is not showing";
            }
            else if (text is not null && Words(control) != text)
            {
                return $"{name} says \"{Words(control)}\", not \"{text}\"";
            }
        }

        if (keyboard is { } up && (Shell.Current?.Keyboard.KeyboardTop is not null) != up)
        {
            return up ? "the keyboard is not up" : "the keyboard is still up";
        }

        if (camera is { } wanted)
        {
            bool open = controls.OfType<CapturePage>().Any(p => Phone.Platform.IsCamera(p.Content))
                || controls.OfType<TextBlock>().Any(t => t.Text == CapturePage.CameraWords)
                || (since.Contains("camera.none", StringComparison.Ordinal) && SystemSheetUp?.Invoke() == true);
            if (open != wanted)
            {
                return wanted ? "neither the camera, the line asking for it, nor the picker that stands in for it is showing" : "the camera is still showing";
            }
        }

        return null;
    }

    private static (bool, string) Tree(string name)
    {
        var tree = Elements();
        string file = Path.Combine(Results, name + ".json");
        File.WriteAllText(file, tree.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return (tree.Count > 0, $"{Path.GetFileName(file)}, {tree.Count} controls");
    }

    /// <summary>The newest lines of this run's log, or all of it, copied beside the results.</summary>
    private static bool CopyLog(string to, int? lines)
    {
        if (LogLines(lines) is not { } text)
        {
            return false;
        }

        File.WriteAllText(to, text);
        return true;
    }

    /// <summary>The newest lines of this run's log, or all of it; null where there is no log.</summary>
    internal static string? LogLines(int? lines)
    {
        DiagnosticLog.Current.Flush();
        if (DiagnosticLog.Current.FilePath is not { } log || !File.Exists(log))
        {
            return null;
        }

        using var read = new StreamReader(new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        var all = read.ReadToEnd().Split('\n');
        return string.Join('\n', lines is { } n ? all.TakeLast(n) : all);
    }
}
#endif
