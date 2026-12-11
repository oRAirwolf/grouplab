using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Mobile.Dev;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Alan's answers of 2026-12-10 to entry 526's three DESIGN NEEDED questions about the guided demo: on a phone held sideways a slim card,
/// the step's words only with Next as an arrow (B); on the smallest phones Next and End the tour side by side (B); and the computer's and
/// the phone's tours brought to the same steps where the screens allow (C). The audit in <see cref="Entry526PhoneTourTests"/> checks
/// every step at every size; these hold the answers themselves.
/// </summary>
public class Entry526AnswersTests
{
    private static (Window Window, Shell Shell) Shown(double width, double height)
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        Scenario.AnswerFirstRun(Phone.Settings);
        Phone.Settings.SaveDemoStep(0);
        var shell = new Shell();
        var window = new Window { Width = width, Height = height, Content = shell };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, shell);
    }

    private static void Settle(Window window)
    {
        for (int i = 0; i < 4; i++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void Ending(Window window, Shell shell, int before)
    {
        if (shell.Demo.Running)
        {
            shell.Demo.End(keep: false);
        }

        foreach (var s in PhoneAnalysis.Store().List().OrderByDescending(s => s.Id).Take(PhoneAnalysis.Store().List().Count - before).ToList())
        {
            PhoneAnalysis.Store().Delete(s.Id);
        }

        Phone.Settings.SaveDemoStep(0);
        window.Close();
    }

    [AvaloniaFact]
    public async Task OnTheSmallestPhoneNextAndEndTheTourSitSideBySide()
    {
        var (window, shell) = Shown(360, 640);
        int before = PhoneAnalysis.Store().List().Count;
        try
        {
            await shell.Demo.Start();
            Settle(window);
            Assert.False(shell.Demo.CardSlim);
            Assert.False(shell.Demo.Actions.Stacked, "Next and End the tour fit across a 360 point phone");
            var next = shell.Demo.Actions.Children[0];
            var end = shell.Demo.Actions.Children[1];
            Assert.Equal("demo-next", AutomationProperties.GetAutomationId(next));
            Assert.Equal(next.Bounds.Y, end.Bounds.Y);
            Assert.True(next.Bounds.Right <= end.Bounds.X, "Next is left of End the tour");
        }
        finally
        {
            Ending(window, shell, before);
        }
    }

    [AvaloniaFact]
    public async Task OnAPhoneHeldSidewaysTheCardIsSlimWithNextAsAnArrow()
    {
        var (window, shell) = Shown(640, 360);
        int before = PhoneAnalysis.Store().List().Count;
        try
        {
            await shell.Demo.Start();
            Settle(window);
            Assert.True(shell.Demo.CardSlim);
            var next = shell.Demo.Actions.Children.Single(c => AutomationProperties.GetAutomationId(c) == "demo-next");
            Assert.IsType<PathIcon>(((Button)next).Content);
            Assert.Equal(DemoWords.Next, AutomationProperties.GetName(next));
            // The words only: no title on the card, though a screen reader still hears it as the card's name.
            Assert.DoesNotContain(shell.Demo.Card.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == PhoneDemo.Steps[0].Title && t.IsEffectivelyVisible);
            Assert.Contains(PhoneDemo.Steps[0].Title, AutomationProperties.GetName(shell.Demo.Card), StringComparison.Ordinal);
            Assert.Equal(DemoWords.Of(1, PhoneDemo.Steps.Count), shell.Demo.CountShown);
            // End the tour, then the arrow at the right edge.
            Assert.Equal("demo-end", AutomationProperties.GetAutomationId(shell.Demo.Actions.Children[0]));

            // Turned upright again, the card is as it always was.
            window.Width = 360;
            window.Height = 640;
            Settle(window);
            Assert.False(shell.Demo.CardSlim);
            Assert.IsType<TextBlock>(((Button)next).Content);
            Assert.Equal("demo-next", AutomationProperties.GetAutomationId(shell.Demo.Actions.Children[0]));
        }
        finally
        {
            Ending(window, shell, before);
        }
    }

    /// <summary>
    /// Answer C: the steps both platforms have come in the same order on both, with the same title where they show the same thing; the
    /// phone's Shots and Each shot are one step, as the computer's is; a step only one platform needs stays.
    /// </summary>
    [Fact]
    public void BothToursTakeTheSameStepsInTheSameOrder()
    {
        string[] shared = ["A sample sheet", "GroupLab reads it by itself", "The group, and its figures", "Each shot", "Sessions", "Ballistics", "Where to get help"];
        var phone = PhoneDemo.Steps.Select(s => s.Title).ToList();
        // The computer's tour, read from its list, since the phone's tests do not build the computer's window.
        string list = File.ReadAllText(Repo.PathTo("src", "GroupLab.App", "MainWindow.Demo.cs"));
        var computer = System.Text.RegularExpressions.Regex.Matches(list, @"new\(Destination\.\w+, ""[^""]*"", ""(?<title>[^""]+)""")
            .Select(m => m.Groups["title"].Value).ToList();
        Assert.Equal(13, computer.Count);
        Assert.Equal(shared, phone.Where(t => shared.Contains(t)));
        Assert.Equal(shared.Where(t => t != "Sessions"), computer.Where(t => shared.Contains(t)));
        Assert.Contains("Sessions and the report", computer);

        // The same place in each tour for the steps that differ only in what the screen offers.
        Assert.True(phone.IndexOf("Fix a hole") < phone.IndexOf("The group, and its figures"));
        Assert.True(computer.IndexOf("The review queue") < computer.IndexOf("The group, and its figures"));
        Assert.True(phone.IndexOf("Targets") < phone.IndexOf("Ballistics"));
        Assert.True(computer.IndexOf("Print a sheet") < computer.IndexOf("Ballistics"));
        Assert.True(phone.IndexOf("Each shot") < phone.IndexOf("Zero from this group"));
        Assert.True(computer.IndexOf("Each shot") < computer.IndexOf("The zero correction"));
        Assert.DoesNotContain("Shots", phone);
        Assert.Equal(DemoAct.None, PhoneDemo.Steps.Single(s => s.Title == "Each shot").Act);
    }
}
