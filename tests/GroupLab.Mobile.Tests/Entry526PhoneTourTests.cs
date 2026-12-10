using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.Mobile.Dev;
using GroupLab.Tests.Support;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 526: the phone's guided demo walked step by step at the sizes, scales, text sizes and looks in
/// tests/tour-matrix.json, every step held to <see cref="TourAudit"/>'s checks. Every push runs the handful marked ci; the weekly
/// tour-audit workflow runs every line, with a picture of every step.
/// </summary>
public class Entry526PhoneTourTests
{
    public static TheoryData<string> Combos()
    {
        var data = new TheoryData<string>();
        foreach (var combo in TourAudit.Combos("phone"))
        {
            data.Add(combo.Name);
        }

        return data;
    }

    private static async Task Until(Func<bool> done, int seconds = 20)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!done() && clock.Elapsed < TimeSpan.FromSeconds(seconds))
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(50);
        }
    }

    private static async Task Settle(Shell shell)
    {
        var card = shell.Demo.Card;
        await Until(() => shell.Demo.Spotlit is not null && (shell.Demo.Aside || (!double.IsNaN(Canvas.GetLeft(card)) && card.Bounds.Width > 0)));
        for (int pass = 0; pass < 4; pass++)
        {
            await Task.Delay(60);
            Dispatcher.UIThread.RunJobs();
            shell.UpdateLayout();
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Combos))]
    public async Task EveryStepShowsAsItShould(string name)
    {
        var combo = TourAudit.Combos("phone", all: true).Single(c => c.Name == name);
        var found = await Walk(combo);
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
        var names = TourAudit.Names["phone"];
        var undeclared = new List<string>();
        foreach (var step in PhoneDemo.Steps)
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

    internal static async Task<List<string>> Walk(TourCombo combo)
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        Scenario.AnswerFirstRun(Phone.Settings);
        Phone.Settings.SaveDemoStep(0);
        // The note along the top asking to send an error report is not the tour's: records an earlier test process left behind would
        // raise it over a step's control, so the walk is taken with reports never asked about, and the person's choice put back after.
        var errors = Phone.Settings.LoadErrorChoice();
        Phone.Settings.SaveErrorChoice(GroupLab.App.Diagnostics.ErrorReportChoice.Never);
        // The phone's own colors follow the application's look, as the system's dark mode sets it, not a window's (PhoneStyles).
        var app = Application.Current!;
        var look = app.RequestedThemeVariant;
        app.RequestedThemeVariant = combo.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
        Dispatcher.UIThread.RunJobs();
        var shell = new Shell();
        var window = new Window
        {
            Width = combo.Width,
            Height = combo.Height,
            RequestedThemeVariant = combo.Dark ? ThemeVariant.Dark : ThemeVariant.Light,
            Content = shell,
        };
        if (combo.Largest)
        {
            AndroidText.LargestUntilClosed(window);
        }

        window.Show();
        window.SetRenderScaling(combo.Scale);
        Dispatcher.UIThread.RunJobs();
        var found = new List<string>();
        int count = PhoneDemo.Steps.Count, first = Math.Max(0, combo.From - 1);
        try
        {
            await shell.Demo.Start(first);
            for (int i = first; i < count; i++)
            {
                if (combo.Change is { } change && change.AtStep == i + 1)
                {
                    window.Width = change.Width;
                    window.Height = change.Height;
                    window.SetRenderScaling(change.Scale);
                }

                await Settle(shell);
                if (!shell.Demo.Running || shell.Demo.At != i)
                {
                    found.Add($"phone, {combo.Name}, step {i + 1}: the tour is not on this step (running {shell.Demo.Running}, at step {shell.Demo.At + 1})");
                    break;
                }

                found.AddRange(TourAudit.Check(View(shell, window, i, count, combo), "phone", combo));
                TourAudit.Picture(window, "phone", combo, i);
                await shell.Demo.Next();
            }

            if (found.Count == 0 && shell.Demo.Running)
            {
                found.Add($"phone, {combo.Name}: the tour did not end after its last step");
            }
        }
        finally
        {
            shell.Demo.End(keep: false);
            window.Close();
            Phone.Settings.SaveErrorChoice(errors);
            app.RequestedThemeVariant = look;
            Dispatcher.UIThread.RunJobs();
        }

        TourAudit.Record("phone", combo, found, count - first);
        return found;
    }

    private static TourStepView View(Shell shell, Window window, int index, int count, TourCombo combo)
    {
        var demo = shell.Demo;
        var layer = demo.Layer;
        Rect? In(Control c) => c.TranslatePoint(default, layer) is { } at ? new Rect(at, c.Bounds.Size) : null;
        Rect? Placed(Control c) => c.IsVisible && !double.IsNaN(Canvas.GetLeft(c)) ? new Rect(Canvas.GetLeft(c), Canvas.GetTop(c), c.Bounds.Width, c.Bounds.Height) : null;
        var number = demo.BadgeNumber;
        var step = PhoneDemo.Steps[index];
        return new TourStepView
        {
            Index = index,
            Count = count,
            Title = step.Title,
            Says = step.Says,
            CountShown = demo.CountShown,
            CountExpected = $"{index + 1} of {count}",
            Screen = new Rect(layer.Bounds.Size),
            Control = demo.Spotlit is { } spot ? In(spot) : null,
            Viewport = demo.Spotlit?.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault() is { } scroller ? In(scroller) : null,
            Outline = Placed(demo.Outline),
            CoveredBy = demo.Aside ? demo.CoveredBy ?? "something" : null,
            Card = Placed(demo.Card) ?? default,
            CardScrolls = demo.CardScrolls,
            Badge = demo.Badge.IsVisible && demo.Badge.Opacity > 0 ? Placed(demo.Badge) : null,
            BadgeTextFits = number.TextLayout.WidthIncludingTrailingWhitespace <= number.Bounds.Width + 0.5 && number.TextLayout.Height <= number.Bounds.Height + 0.5,
            PointerTip = demo.Pointer.IsVisible ? new Point(Canvas.GetLeft(demo.Pointer) + demo.Pointer.Width / 2, Canvas.GetTop(demo.Pointer) + demo.Pointer.Height / 2) : null,
            Largest = combo.Largest,
            WordsOnScreen = TourAudit.WordsOn(shell, layer),
            CardLayout = demo.Card.IsVisible ? LayoutAudit.Findings(window, demo.Card) : [],
        };
    }
}
