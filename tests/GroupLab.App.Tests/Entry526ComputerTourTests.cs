using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.App.Theme;
using GroupLab.Tests.Support;

namespace GroupLab.App.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 526: the computer's guided demo walked step by step at the window sizes, display scales, text sizes and
/// looks in tests/tour-matrix.json, every step held to <see cref="TourAudit"/>'s checks. Every push runs the handful marked ci; the weekly
/// tour-audit workflow runs every line on Windows, macOS and Linux, with a picture of every step.
/// </summary>
public class Entry526ComputerTourTests
{
    public static TheoryData<string> Combos()
    {
        var data = new TheoryData<string>();
        foreach (var combo in TourAudit.Combos("computer"))
        {
            data.Add(combo.Name);
        }

        return data;
    }

    private static void Wait(Task task)
    {
        var until = DateTime.UtcNow.AddMinutes(1);
        while (!task.IsCompleted && DateTime.UtcNow < until)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Thread.Sleep(5);
        }

        Dispatcher.UIThread.RunJobs();
        Assert.True(task.IsCompleted, "the demo did not finish its step within a minute");
        task.GetAwaiter().GetResult();
    }

    private static void Settle(MainWindow window)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        do
        {
            for (int pass = 0; pass < 3; pass++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                window.UpdateLayout();
            }
        }
        while (window.DemoSpotlit is null && DateTime.UtcNow < until && SleepABit());
    }

    private static bool SleepABit()
    {
        Thread.Sleep(20);
        return true;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Combos))]
    public void EveryStepShowsAsItShould(string name)
    {
        var combo = TourAudit.Combos("computer", all: true).Single(c => c.Name == name);
        var found = Walk(combo);
        var failing = TourAudit.Failures(found, combo);
        Assert.True(failing.Count == 0, string.Join(Environment.NewLine, failing));
    }

    /// <summary>
    /// Entry 526 section 1.3 i: every capitalized name inside a step's words is declared in <see cref="TourAudit.Names"/>, as on that step's
    /// screen (and so checked there at every combination) or as elsewhere on purpose, so a new name in the words is checked from the start.
    /// </summary>
    [Fact]
    public void EveryNameATourStepSaysIsDeclared()
    {
        var names = TourAudit.Names["computer"];
        var undeclared = new List<string>();
        foreach (var step in MainWindow.DemoSteps)
        {
            var declared = names.TryGetValue(step.Title, out var both) ? both.Here.Concat(both.Elsewhere).ToList() : [];
            foreach (var word in TourAudit.CapitalsInside(step.Says))
            {
                if (!TourAudit.NotNames.Contains(word) && !declared.Any(n => n.Split(' ').Contains(word)))
                {
                    undeclared.Add($"\"{step.Title}\": \"{word}\"");
                }
            }
        }

        Assert.True(undeclared.Count == 0, "names in the tour's words not declared in TourAudit.Names: " + string.Join(", ", undeclared));
    }

    internal static List<string> Walk(TourCombo combo)
    {
        string folder = Temp.Folder("tour-audit");
        var store = new AppSettingsStore(Path.Combine(folder, "settings.json"));
        store.SaveTextSize(combo.Largest ? TextSizeChoice.Largest : TextSizeChoice.Normal);
        var window = new MainWindow(store)
        {
            Width = combo.Width,
            Height = combo.Height,
            RequestedThemeVariant = combo.Dark ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        var found = new List<string>();
        int count = MainWindow.DemoSteps.Count, first = Math.Max(0, combo.From - 1);
        try
        {
            window.Show();
            window.SetRenderScaling(combo.Scale);
            Dispatcher.UIThread.RunJobs();
            Wait(window.StartDemo(first));
            for (int i = first; i < count; i++)
            {
                if (combo.Change is { } change && change.AtStep == i + 1)
                {
                    window.Width = change.Width;
                    window.Height = change.Height;
                    window.SetRenderScaling(change.Scale);
                }

                Settle(window);
                if (!window.DemoRunning || window.DemoAt != i)
                {
                    found.Add($"computer, {combo.Name}, step {i + 1}: the tour is not on this step (running {window.DemoRunning}, at step {window.DemoAt + 1})");
                    break;
                }

                found.AddRange(TourAudit.Check(View(window, i, count, combo), "computer", combo));
                TourAudit.Picture(window, "computer", combo, i);
                Wait(window.DemoNext());
            }

            if (found.Count == 0 && window.DemoRunning)
            {
                found.Add($"computer, {combo.Name}: the tour did not end after its last step");
            }
        }
        finally
        {
            window.Close();
            TextSize.Choose(TextSizeChoice.Normal);
            Temp.Delete(folder);
        }

        TourAudit.Record("computer", combo, found, count - first);
        return found;
    }

    private static TourStepView View(MainWindow window, int index, int count, TourCombo combo)
    {
        var layer = window.DemoLayer;
        Rect? In(Control c) => c.TranslatePoint(default, layer) is { } at ? new Rect(at, c.Bounds.Size) : null;
        Rect? Placed(Control c) => c.IsVisible && !double.IsNaN(Canvas.GetLeft(c)) ? new Rect(Canvas.GetLeft(c), Canvas.GetTop(c), c.Bounds.Width, c.Bounds.Height) : null;
        var number = window.DemoBadgeNumber;
        var step = MainWindow.DemoSteps[index];
        var pointer = window.DemoPointer;
        return new TourStepView
        {
            Index = index,
            Count = count,
            Title = step.Title,
            Says = step.Says,
            CountShown = window.DemoCountShown,
            CountExpected = DemoWords.Of(index + 1, count),
            Screen = new Rect(layer.Bounds.Size),
            Control = window.DemoSpotlit is { } spot ? In(spot) : null,
            Viewport = window.DemoSpotlit is { } inside && Avalonia.VisualTree.VisualExtensions.GetVisualAncestors(inside).OfType<ScrollViewer>().FirstOrDefault() is { } scroller ? In(scroller) : null,
            Outline = Placed(window.DemoOutline),
            Card = Placed(window.DemoCard) ?? default,
            CardScrolls = false,
            Badge = window.DemoBadge.IsVisible && window.DemoBadge.Opacity > 0 ? Placed(window.DemoBadge) : null,
            BadgeTextFits = number.TextLayout.WidthIncludingTrailingWhitespace <= number.Bounds.Width + 0.5 && number.TextLayout.Height <= number.Bounds.Height + 0.5,
            PointerTip = pointer.IsVisible ? new Point(Canvas.GetLeft(pointer) + pointer.Width / 2, Canvas.GetTop(pointer) + pointer.Height / 2) : null,
            Largest = combo.Largest,
            WordsOnScreen = TourAudit.WordsOn(window, layer),
            CardLayout = LayoutAudit.Findings(window, window.DemoCard),
        };
    }
}
