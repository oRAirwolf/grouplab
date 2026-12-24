using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Marking;
using GroupLab.Core.Publication;
using GroupLab.Core.Updates;
using OpenCvSharp;

namespace GroupLab.App;

/// <summary>
/// Sending a target to the project, NOTES-FROM-PLANNING.md entry 165. It is asked, never assumed: after Accept and analyze a short panel at
/// the foot of the figures offers to send the image, what GroupLab found, what the person corrected and the session's log; Settings has the
/// standing choice and the consent level; and the first time GroupLab opens after the receiver does, one screen asks once. Nothing is shown
/// and nothing is sent while the receiver is closed, <see cref="ReceiverTerms.AppOpen"/>. A package that cannot go now is kept and tried
/// again on the next start for seven days, and the person is told once, quietly.
/// </summary>
public sealed partial class MainWindow
{
    private readonly Border sendPanel = new() { IsVisible = false, Padding = new Thickness(Tokens.Space12), Classes = { AppStyles.JudgementCard } };
    private readonly TextBlock sentLine = new() { TextWrapping = TextWrapping.Wrap, IsVisible = false, Classes = { AppStyles.Secondary } };
    private readonly Border firstRun = new() { IsVisible = false };
    private readonly StackPanel sendingSettings = new() { Spacing = Tokens.Space8 };

    /// <summary>The image the question was answered for, so Not this time is final for that target.</summary>
    private string? sendAnsweredFor;

    /// <summary>The level chosen in the question, where Settings has none yet.</summary>
    private ConsentLevel? questionLevel;

    private Avalonia.Controls.Button? sendButton;

    /// <summary>What a new window takes for the receiver being open where it is not the build's limits.json: the test run sets it off.</summary>
    internal static bool? ReceiverOpenByDefault { get; set; }

    /// <summary>Whether the receiver is open: the build's limits.json, which the tests can override.</summary>
    internal bool ReceiverOpen { get; set; } = ReceiverOpenByDefault ?? ReceiverTerms.Current.AppOpen;

    /// <summary>What a new window takes for asking the scope question: the test run sets it off, as it does the others.</summary>
    internal static bool? AskScopeByDefault { get; set; }

    /// <summary>Whether the first run asks "Is your scope in mil or MOA?" while it is unanswered, entry 294 section 1; always, outside the tests.</summary>
    internal bool AskScope { get; set; } = AskScopeByDefault ?? true;

    private string PendingFolder => Path.Combine(Path.GetDirectoryName(settingsStore.Path) ?? ".",
        Path.GetFileNameWithoutExtension(settingsStore.Path) == "settings" ? "pending-targets" : Path.GetFileNameWithoutExtension(settingsStore.Path) + ".pending-targets");

    private TargetSender Sender => new(TheOutsideWorld.Current, PendingFolder) { Sent = RememberPicture };

    /// <summary>
    /// After Accept and analyze: sends without a question where the choice is Always, and otherwise shows the question at the foot of the
    /// figures, never over them. It never blocks or delays the analysis.
    /// </summary>
    private void OfferToSend()
    {
        sendPanel.IsVisible = false;
        if (!ReceiverOpen || session.State.ImagePath is not { } image || !File.Exists(image) || sendAnsweredFor == image)
        {
            return;
        }

        var (choice, level) = settingsStore.LoadSending();
        if (choice == SendingChoice.Never)
        {
            return;
        }

        if (choice == SendingChoice.Everything && SendingEverything && level is { } every)
        {
            // Entry 357 section 1: the finished version goes at once, linked to any earlier one, and leaving sends nothing more.
            sendAnsweredFor = image;
            if (doNotSend != image)
            {
                acceptedSentFor = image;
                _ = SendThisTargetAsync(every, "accepted");
            }

            return;
        }

        if (choice == SendingChoice.Always && level is { } chosen)
        {
            sendAnsweredFor = image;
            _ = SendThisTargetAsync(chosen);
            return;
        }

        ShowQuestion(level);
    }

    private void ShowQuestion(ConsentLevel? level)
    {
        questionLevel = level;
        var terms = ReceiverTerms.Current;
        var body = new StackPanel { Spacing = Tokens.Space8 };
        body.Children.Add(new TextBlock { Text = "Help improve GroupLab's detection?", Classes = { AppStyles.Label } });
        body.Children.Add(Line("Send this target to the project: the image, what GroupLab found, what you corrected, and the log from this session. Nothing goes until you press Send."));
        var what = new StackPanel { Spacing = Tokens.Space4, IsVisible = false };
        foreach (string line in TargetPackages.WhatIsSent)
        {
            what.Children.Add(Line("• " + line));
        }

        var size = Line("");
        what.Children.Add(size);
        var consentWords = Line("");
        what.Children.Add(consentWords);
        var send = sendButton = Button("Send", () =>
        {
            if (questionLevel is { } chosen)
            {
                sendAnsweredFor = session.State.ImagePath;
                sendPanel.IsVisible = false;
                _ = SendThisTargetAsync(chosen);
            }
        });
        send.IsEnabled = level is not null;
        if (level is null)
        {
            // Entry 165 section 2: the person picks a level when they say yes, and nothing is chosen for them.
            var testing = new RadioButton { GroupName = "sendLevel", Content = Wrapped("Testing only: used to improve detection and never published.") };
            var publishable = new RadioButton { GroupName = "sendLevel", Content = Wrapped("May also be published in GroupLab's public test data and research.") };
            testing.IsCheckedChanged += (_, _) => Chosen(ConsentLevel.Testing, testing.IsChecked == true);
            publishable.IsCheckedChanged += (_, _) => Chosen(ConsentLevel.Publishable, publishable.IsChecked == true);
            body.Children.Add(testing);
            body.Children.Add(publishable);

            void Chosen(ConsentLevel chosen, bool on)
            {
                if (on)
                {
                    questionLevel = chosen;
                    send.IsEnabled = true;
                    consentWords.Text = "You agree to: " + terms.Text(chosen);
                }
            }
        }
        else
        {
            consentWords.Text = "You agree to: " + terms.Text(level.Value);
        }

        body.Children.Add(what);
        body.Children.Add(Row(Button("What gets sent", () =>
        {
            what.IsVisible = !what.IsVisible;
            size.Text = PackageFor(questionLevel ?? ConsentLevel.Testing) is { } package
                ? string.Create(CultureInfo.InvariantCulture, $"About {Math.Max(0.1, package.Bytes / 1048576.0):0.0} MB, the image as {package.ImageName}.")
                : "The image could not be read to send.";
        }), send, Button("Not this time", () =>
        {
            // Section 1 item 4: final for this target; the question does not come back for it.
            sendAnsweredFor = session.State.ImagePath;
            sendPanel.IsVisible = false;
            DiagnosticLog.Info("send.declined");
        })));
        sendPanel.Child = body;
        sendPanel.IsVisible = true;
    }

    /// <summary>
    /// The package for this target, or null where its image cannot be read or cannot go without loss. Entry 357: with
    /// <paramref name="sentState"/>, while the switch is on, it carries the submission block, the state the picture was in and how far it got.
    /// </summary>
    private TargetPackage? PackageFor(ConsentLevel level, string? sentState = null)
    {
        var state = session.State;
        if (state.ImagePath is not { } path || !File.Exists(path) || path == cardNotBlanked || HasCard(path))
        {
            return null;
        }

        var terms = ReceiverTerms.Current;
        byte[] file = File.ReadAllBytes(path);
        var (image, name, refusal) = TargetPackages.PrepareImage(file, "target" + Path.GetExtension(path), terms.MaxImageBytes, LosslessPng);
        if (image is null)
        {
            sentLine.Text = "Not sent: " + refusal + ".";
            sentLine.IsVisible = true;
            return null;
        }

        var analysis = GroupAnalysis.Analyse(state);
        var all = analysis.Counted; // entry 278 section 5c: the figures shown, without the shots left out
        var told = new JsonObject
        {
            ["calibreTyped"] = calibreBox.Text,
            ["calibreResolved"] = state.Calibre?.Name,
            ["calibreInches"] = state.Calibre?.DiameterInches,
            ["distanceInches"] = state.ShotDistanceInches,
            ["roundsFired"] = state.ExpectedShots,
            ["paper"] = state.Paper,
            ["backing"] = state.Backing,
        };
        var figures = new JsonObject
        {
            ["shots"] = all?.Shots,
            ["meanRadiusInches"] = all?.MeanRadius?.Value,
            ["sigmaInches"] = all?.Sigma?.Value,
            ["extremeSpreadInches"] = all?.ExtremeSpread?.Value,
            ["scale"] = state.Scale?.Description,
            ["registration"] = state.RegistrationSummary,
            ["printScale"] = (state.Scale as SheetReference)?.PrintScale,
            ["capture"] = System.Text.Json.JsonSerializer.SerializeToNode(MarkingFile.CaptureDocument(state.Capture)),
        };
        var environment = new JsonObject { ["text"] = ReportPackage.EnvironmentText(RenderScaling) };
        // What detection left, the state Discard edits returns to, before any person changed a mark.
        IReadOnlyList<MarkedShot> detected = detectedState is { } left ? [.. left.Shots] : [];
        var submission = sentState is not null && SharingSwitches.EverythingOpen ? Submission(file, sentState) : null;
        return TargetPackages.Build(image, name, detected, [.. state.Shots], told, figures, environment, SessionLog(), level, terms, submission,
            TargetPackages.HowSent(settingsStore.LoadSending().Choice));
    }

    /// <summary>This session's log, as the diagnostics already write it, with anything that looks like a path taken out, the last 1.5 MB.</summary>
    private static string SessionLog()
    {
        if (DiagnosticLog.Current.FilePath is not { } file || !File.Exists(file))
        {
            return "";
        }

        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            string text = DiagnosticLog.Scrub(reader.ReadToEnd());
            const int most = 1536 * 1024;
            return text.Length > most ? text[^most..] : text;
        }
        catch (IOException)
        {
            return "";
        }
    }

    /// <summary>Any image OpenCV reads, written again as PNG without loss and with no metadata at all.</summary>
    private static byte[]? LosslessPng(byte[] file)
    {
        using var mat = Cv2.ImDecode(file, ImreadModes.Unchanged | ImreadModes.IgnoreOrientation);
        return mat.Empty() ? null : mat.ImEncode(".png");
    }

    /// <summary>Sends this target, or keeps it to try again, and says what happened in one quiet line.</summary>
    private async Task SendThisTargetAsync(ConsentLevel level, string? state = null)
    {
        if (PackageFor(level, state) is not { } package)
        {
            return;
        }

        var outcome = await Sender.SendAsync(package, ReceiverTerms.Current.AppReceiver, CancellationToken.None);
        if (outcome.Result == SendResult.Sent && outcome.Reference is { } reference)
        {
            settingsStore.AddSent(reference);
        }

        sentLine.Text = outcome.Message;
        sentLine.IsVisible = true;
        if (outcome.Result == SendResult.Refused)
        {
            // Entry 356 section 3: a send that failed for good is a failure, in the middle; one kept to try again is information.
            Failed("The target was not sent", outcome.Message);
        }
        else
        {
            toaster.Say(outcome.Message);
        }
        FillSendingSettings();
    }

    /// <summary>On start: whatever is waiting is tried again, and what has waited seven days is let go, with a line in the log.</summary>
    internal async Task RetryPendingAsync()
    {
        if (!ReceiverOpen)
        {
            return;
        }

        foreach (var outcome in await Sender.RetryAsync(ReceiverTerms.Current.AppReceiver, DateTime.UtcNow, CancellationToken.None))
        {
            if (outcome.Result == SendResult.Sent && outcome.Reference is { } reference)
            {
                settingsStore.AddSent(reference);
            }
        }

        FillSendingSettings();
    }

    /// <summary>
    /// Entry 165 section 1.1: the first run question, once, and only while the receiver is open. Nothing is preselected; the person chooses
    /// Send every target automatically, Ask me each time or Never, and a level where they send at all.
    /// </summary>
    private Border BuildFirstRun()
    {
        firstRun.Background = new SolidColorBrush(Tokens.Scrim);
        // Entry 531, request 105: heard with NVDA, Tab walked the whole window behind the questions, which nobody can press there.
        Avalonia.Input.KeyboardNavigation.SetTabNavigation(firstRun, Avalonia.Input.KeyboardNavigationMode.Cycle);
        return firstRun;
    }

    internal void ShowFirstRunIfDue()
    {
        // Entry 194 section 2.1: the error report question sits beside this one, each shown only while its receiver is open and it has
        // not been answered. The screen closes when every question on it has been.
        // Entry 357 section 1: somebody who chose every target automatically is asked once about everything they open, as a question.
        bool everythingDue = ReceiverOpen && SharingSwitches.EverythingOpen && settingsStore.EverythingQuestionDue();
        bool targetsDue = ReceiverOpen && settingsStore.LoadSending().Choice == SendingChoice.Unset || everythingDue;
        bool errorsDue = ErrorsOpen && (settingsStore.LoadErrorChoice() == GroupLab.App.Diagnostics.ErrorReportChoice.Unset
            || SharingSwitches.FullLogOpen && settingsStore.ErrorWordingDue());
        // Entry 208: the survey is the third question on the same screen. Somebody who answered the other two before sees the screen once
        // more, with only the survey to answer and a line saying their earlier answers are kept.
        bool surveyDue = SurveyOpen && settingsStore.LoadSurveyChoice() == GroupLab.Core.Survey.SurveyChoice.Unset;
        // Entry 294 section 1: the scope question comes first, and is asked of an existing install once, since its angle was a region's guess.
        bool scopeDue = AskScope && settingsStore.LoadScopeAnswer() == ScopeAnswer.Unset;
        if (!targetsDue && !errorsDue && !surveyDue && !scopeDue)
        {
            return;
        }

        var terms = ReceiverTerms.Current;
        // Entry 465 item 5A: one question at a time, in this order, each a step of its own with the step bar above it and Back, Skip for
        // now and Next below it, so every step fits a 720 high window with its buttons in view. Only the step showing is visible.
        var outer = new StackPanel { Spacing = Tokens.Space24 };
        var card = new StackPanel { Spacing = Tokens.Space8, IsVisible = false };
        var errors = new StackPanel { Spacing = Tokens.Space8, IsVisible = false };
        var survey = new StackPanel { Spacing = Tokens.Space8, IsVisible = false };
        var scope = new StackPanel { Spacing = Tokens.Space8, IsVisible = false };
        outer.Children.Add(scope);
        outer.Children.Add(card);
        outer.Children.Add(errors);
        outer.Children.Add(survey);
        var asked = new List<StackPanel>();
        foreach (var (part, due) in new[] { (scope, scopeDue), (card, targetsDue), (errors, errorsDue), (survey, surveyDue) })
        {
            if (due)
            {
                asked.Add(part);
            }
        }

        var flow = new FirstRunSteps(asked.Count);
        var body = new ScrollViewer { Content = outer, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        var of = new TextBlock { Classes = { AppStyles.Faint } };
        var bar = new Avalonia.Controls.Primitives.UniformGrid { Columns = asked.Count, Rows = 1, Margin = new Thickness(0, Tokens.Space4, 0, 0) };
        var back = new Button { Content = FirstRunSteps.Back, Margin = new Thickness(2), Classes = { AppStyles.Secondary } };
        var skip = new Button { Content = FirstRunSteps.Skip, Margin = new Thickness(2), Classes = { AppStyles.Secondary } };
        var next = new Button { Content = FirstRunSteps.Next, Margin = new Thickness(2), Classes = { AppStyles.Primary } };

        // Entry 273: the printer card is offered once, under the last question, and never holds the screen open.
        bool printerGone = false;
        StackPanel? printer = null;
        printer = FirstRunPrinterCard(() =>
        {
            printerGone = true;
            printer!.IsVisible = false;
        });
        if (printer is not null)
        {
            outer.Children.Add(printer);
        }

        void ShowStep()
        {
            if (flow.Finished)
            {
                firstRun.IsVisible = false;
                // Entry 439 section 1.1: after the first run's questions, the guided demo is offered, once.
                OfferDemoIfDue();
                return;
            }

            for (int i = 0; i < asked.Count; i++)
            {
                asked[i].IsVisible = i == flow.At;
            }

            if (printer is not null)
            {
                printer.IsVisible = flow.IsLast && !printerGone;
            }

            of.Text = flow.Of;
            var palette = Tokens.For(ActualThemeVariant);
            bar.Children.Clear();
            for (int i = 0; i < flow.Count; i++)
            {
                var segment = new Border
                {
                    Height = 4,
                    Margin = new Thickness(2, 0),
                    CornerRadius = new CornerRadius(2),
                    Background = new SolidColorBrush(i == flow.At ? palette.Amber : flow.Answered(i) ? palette.Teal : palette.Line2),
                };
                Avalonia.Automation.AutomationProperties.SetName(segment, flow.BarName(i));
                bar.Children.Add(segment);
            }

            back.IsEnabled = flow.CanBack;
            skip.IsEnabled = flow.CanSkip;
            next.IsEnabled = flow.CanNext;
            body.Offset = default;
            // Entry 531: the question itself takes the focus, so a screen reader reads it first and the next Tab is its first answer. It is
            // no stop of its own, and shows no ring.
            if (asked[flow.At].Children.OfType<TextBlock>().FirstOrDefault() is { } question)
            {
                question.Focusable = true;
                question.IsTabStop = false;
                Avalonia.Automation.AutomationProperties.SetName(question, $"{flow.Of}. {question.Text}");
                Avalonia.Threading.Dispatcher.UIThread.Post(() => question.Focus());
            }
        }

        void Answered()
        {
            flow.Answer();
            ShowStep();
        }

        back.Click += (_, _) =>
        {
            flow.MoveBack();
            ShowStep();
        };
        skip.Click += (_, _) =>
        {
            // Nothing is recorded for a skipped question: its setting stays unset, and it is asked again at the next start.
            DiagnosticLog.Info("first-run.skipped", ("question", flow.At + 1));
            flow.SkipForNow();
            ShowStep();
        };
        next.Click += (_, _) =>
        {
            flow.MoveNext();
            ShowStep();
        };

        FillFirstRunScope(scope, Answered);
        FillFirstRunErrors(errors, Answered);
        FillFirstRunSurvey(survey, Answered, earlierKept: !targetsDue && !errorsDue);
        card.Children.Add(new TextBlock { Text = everythingDue ? SharingWords.EverythingQuestion : SharingWords.TargetsQuestion, Classes = { AppStyles.Title } });
        if (everythingDue)
        {
            card.Children.Add(Line(SharingWords.EverythingQuestionSays));
        }

        card.Children.Add(Line(SharingWords.TargetsIntroNow));
        foreach (string line in SharingWords.TargetsWhatIsSentNow)
        {
            card.Children.Add(Line("• " + line));
        }

        var testing = new RadioButton { GroupName = "firstRunLevel", Content = Wrapped(SharingWords.TestingOnly + terms.TestingText) };
        var publishable = new RadioButton { GroupName = "firstRunLevel", Content = Wrapped(SharingWords.MayBePublished + terms.PublishableText) };
        foreach (var radio in new[] { testing, publishable })
        {
            radio.Classes.Add(AppStyles.Secondary);
            card.Children.Add(radio);
        }

        var why = Line("");
        card.Children.Add(why);
        void Choose(SendingChoice choice)
        {
            // Entry 357: nothing is chosen for the person, and somebody answering the one-time question keeps the level they chose before.
            ConsentLevel? level = testing.IsChecked == true ? ConsentLevel.Testing : publishable.IsChecked == true ? ConsentLevel.Publishable
                : everythingDue ? settingsStore.LoadSending().Level : null;
            if (choice is SendingChoice.Always or SendingChoice.Everything && level is null)
            {
                why.Text = SharingWords.LevelFirst;
                return;
            }

            settingsStore.SaveSending(choice, level);
            if (everythingDue || SharingSwitches.EverythingOpen)
            {
                settingsStore.SaveEverythingAsked();
            }

            DiagnosticLog.Info("send.first-run", ("choice", choice.ToString()), ("level", level?.ToString()));
            card.IsVisible = false;
            Answered();
            FillSendingSettings();
        }

        card.Children.Add(Row([.. SharingWords.TargetChoices.Select(c => (Control)Button(c.Words, () => Choose(c.Choice)))]));
        card.Children.Add(Line(SharingWords.TargetsLater));
        var foot = new DockPanel { LastChildFill = false, Margin = new Thickness(0, Tokens.Space12, 0, 0) };
        var onward = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Tokens.Space8, Children = { skip, next } };
        DockPanel.SetDock(back, Dock.Left);
        DockPanel.SetDock(onward, Dock.Right);
        foot.Children.Add(back);
        foot.Children.Add(onward);
        var head = new StackPanel { Spacing = Tokens.Space4, Margin = new Thickness(0, 0, 0, Tokens.Space12), Children = { of, bar } };
        var steps = new DockPanel { MaxWidth = 740, Margin = new Thickness(Tokens.Space24, Tokens.Space16) };
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(foot, Dock.Bottom);
        steps.Children.Add(head);
        steps.Children.Add(foot);
        steps.Children.Add(body);
        var frame = new Border
        {
            Child = steps,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(Tokens.Space12),
            Classes = { AppStyles.Side },
        };
        // The step never grows past the window, so Back, Skip for now and Next stay in view; only a step's own words would scroll.
        void Fit(double height) => frame.MaxHeight = Math.Max(240, height - 2 * Tokens.Space12);
        firstRun.SizeChanged += (_, e) => Fit(e.NewSize.Height);
        Fit(firstRun.Bounds.Height > 0 ? firstRun.Bounds.Height : Bounds.Height);
        firstRun.Child = frame;
        ShowStep();
        firstRun.IsVisible = true;
    }

    /// <summary>
    /// Entry 294 section 1: "Is your scope in mil or MOA?", with "Both, I have rifles of each", and the length beside it, inches or
    /// millimeters. Nothing about the angle is guessed: the person answers. Nothing is chosen for the person either (entry 203 section 3):
    /// a length left unchosen is the region's, inches where it measures in inches and millimeters elsewhere.
    /// </summary>
    private void FillFirstRunScope(StackPanel part, Action answered)
    {
        part.Children.Add(new TextBlock { Text = UnitSettings.ScopeQuestion, Classes = { AppStyles.Title } });
        part.Children.Add(Line(UnitSettings.ScopeQuestionSays));
        var inInches = new RadioButton { GroupName = "firstRunLength", Content = Wrapped("Sizes in inches") };
        var inMillimeters = new RadioButton { GroupName = "firstRunLength", Content = Wrapped("Sizes in millimeters") };
        part.Children.Add(Row(inInches, inMillimeters));
        void Choose(ScopeAnswer answer)
        {
            var length = inMillimeters.IsChecked == true ? LinearUnit.Millimetre
                : inInches.IsChecked == true ? LinearUnit.Inch : AppSettingsStore.LengthForRegion(AppSettingsStore.Region());
            settingsStore.SaveScopeAnswer(answer, length);
            units = settingsStore.LoadUnits();
            DiagnosticLog.Info("scope.first-run", ("answer", answer.ToString()), ("linear", units.Linear.ToString()));
            ShowUnits();
            RelabelBallistics();
            Refresh();
            part.IsVisible = false;
            answered();
        }

        part.Children.Add(Row(Button("Mil", () => Choose(ScopeAnswer.Mil)), Button("MOA", () => Choose(ScopeAnswer.Moa)), Button(UnitSettings.ScopeBoth, () => Choose(ScopeAnswer.Both))));
        part.Children.Add(Line("You can change either in Settings, under Units, and give each rifle its own scope unit and click."));
    }

    /// <summary>Entry 165 section 9: Settings' own Sending targets section, reading and writing the same setting as the first run screen.</summary>
    private void BuildSendingSettings(StackPanel column)
    {
        column.Children.Add(FieldLabel("Sending targets"));
        column.Children.Add(sendingSettings);
        FillSendingSettings();
    }

    internal void FillSendingSettings()
    {
        sendingSettings.Children.Clear();
        if (!ReceiverOpen)
        {
            sendingSettings.Children.Add(Line(SharingWords.TargetsClosed));
            return;
        }

        var (choice, level) = settingsStore.LoadSending();
        var terms = ReceiverTerms.Current;
        var choices = new StackPanel { Spacing = Tokens.Space4 };
        // Entry 357 section 1: the question, where it is still due, above the choices; choosing any of them answers it.
        if (SharingSwitches.EverythingOpen && settingsStore.EverythingQuestionDue())
        {
            sendingSettings.Children.Add(new TextBlock { Text = SharingWords.EverythingQuestion, Classes = { AppStyles.Label } });
            sendingSettings.Children.Add(Line(SharingWords.EverythingQuestionSays));
            sendingSettings.Children.Add(Button("Keep finished targets only", () =>
            {
                settingsStore.SaveEverythingAsked();
                DiagnosticLog.Info("send.everything-asked", ("choice", nameof(SendingChoice.Always)));
                FillSendingSettings();
            }));
        }

        foreach (var (value, words) in SharingWords.TargetChoices)
        {
            var radio = new RadioButton { GroupName = "sendingChoice", Content = Wrapped(words), IsChecked = choice == value };
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked == true && settingsStore.LoadSending().Choice != value)
                {
                    settingsStore.SaveSending(value, settingsStore.LoadSending().Level);
                    DiagnosticLog.Info("send.choice", ("choice", value.ToString()));
                    if (SharingSwitches.EverythingOpen)
                    {
                        settingsStore.SaveEverythingAsked();
                        FillSendingSettings();
                    }
                }
            };
            choices.Children.Add(radio);
        }

        sendingSettings.Children.Add(choices);
        if (choice == SendingChoice.Everything && SharingSwitches.EverythingOpen)
        {
            sendingSettings.Children.Add(Line(SharingWords.EverythingSays));
        }

        sendingSettings.Children.Add(Line(SharingWords.TargetsShortNow));
        sendingSettings.Children.Add(FieldLabel(SharingWords.LevelHeading));
        var levels = new StackPanel { Spacing = Tokens.Space4 };
        // Entry 299: the level's name on the choice, and the receiver's description of each under "More".
        var more = new List<Control> { Line(SharingWords.TargetsIntroNow) };
        foreach (var (value, words) in SharingWords.Levels(terms))
        {
            more.Add(Line(words));
            var radio = new RadioButton { GroupName = "sendingLevel", Content = Wrapped(SharingWords.LevelName(value)), IsChecked = level == value };
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked == true && settingsStore.LoadSending().Level != value)
                {
                    // A change applies to targets sent from now on and never re-labels one already sent.
                    settingsStore.SaveSending(settingsStore.LoadSending().Choice, value);
                }
            };
            levels.Children.Add(radio);
        }

        sendingSettings.Children.Add(levels);
        more.Add(FieldLabel("What is sent"));
        foreach (string line in SharingWords.TargetsWhatIsSentNow)
        {
            more.Add(Line("• " + line));
        }

        var sent = settingsStore.LoadSent();
        more.Add(Line(sent.Count == 0
            ? "No targets have been sent from this computer."
            : string.Create(CultureInfo.InvariantCulture, $"{sent.Count} target{(sent.Count == 1 ? " has" : "s have")} been sent from this computer: {string.Join(", ", sent)}. To have one removed, write to {SupportLink.Email} with its reference.")));

        var pending = Sender.Pending();
        if (pending.Count > 0)
        {
            sendingSettings.Children.Add(Line(string.Create(CultureInfo.InvariantCulture, $"{pending.Count} target{(pending.Count == 1 ? " is" : "s are")} waiting to be sent, and will be tried again at the next start.")));
            sendingSettings.Children.Add(Row(Button("Send them now", () => _ = RetryPendingAsync()), Button("Discard them", () =>
            {
                foreach (var waiting in Sender.Pending())
                {
                    Sender.Discard(waiting);
                }

                DiagnosticLog.Info("send.discarded", ("count", pending.Count));
                FillSendingSettings();
            })));
        }

        sendingSettings.Children.Add(MoreFold.Make(settingsStore, "sending", more));
    }

    /// <summary>What the question panel and the line under it say, for the headless tests.</summary>
    internal IEnumerable<string> SendText => sendPanel.IsVisible
        ? sendPanel.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Append(sentLine.Text ?? "")
        : [sentLine.Text ?? ""];

    internal bool QuestionShown => sendPanel.IsVisible;

    /// <summary>Whether the question's Send can be pressed: never before a level is chosen.</summary>
    internal bool SendEnabled => sendButton?.IsEnabled == true;

    internal bool FirstRunShown => firstRun.IsVisible;

    /// <summary>The layer the first run's questions are on, for the headless tests.</summary>
    internal Control FirstRunLayer => firstRun;

    /// <summary>Presses a button on the question or the first run screen by its words, as a person would, for the headless tests.</summary>
    internal void PressSend(string words)
    {
        Control root = firstRun.IsVisible ? firstRun : sendPanel;
        foreach (var radio in root.GetLogicalDescendants().OfType<RadioButton>().Where(r => WordsOf(r).StartsWith(words, StringComparison.Ordinal)))
        {
            radio.IsChecked = true;
            return;
        }

        // Only a button a person could see: the first run screen can hold two questions with the same answer words.
        var button = root.GetLogicalDescendants().OfType<Avalonia.Controls.Button>().First(b => b.Content as string == words
            && b.GetLogicalAncestors().OfType<Control>().All(a => a.IsVisible) && b.IsVisible);
        button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
    }

    // A radio's words are a text block in its content (entry 203), so the text blocks are every word the section shows.
    internal IEnumerable<string> SendingSettingsText => sendingSettings.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    /// <summary>The first run card, the question after Accept and analyze, and Settings, for the tests that no text in them is cut.</summary>
    internal Control FirstRunCard => firstRun;

    internal Control SendPanel => sendPanel;

    internal Control SettingsBody => settingsBody;

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 203: a radio button or check box given a plain string shows it on one line, and on nightly 102 both
    /// consent choices on the first run screen ran off the card mid sentence. Words that can be long go in a text block that wraps.
    /// </summary>
    internal static TextBlock Wrapped(string words) => new() { Text = words, TextWrapping = TextWrapping.Wrap };

    /// <summary>The words a button, radio or check box shows, whether its content is a string or a wrapping text block.</summary>
    internal static string WordsOf(ContentControl control) => control.Content switch
    {
        string words => words,
        TextBlock block => block.Text ?? "",
        _ => "",
    };
}
