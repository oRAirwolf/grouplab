using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GroupLab.Mobile.Dev;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 523 section 1, the iOS real-tap flake on Targets' keyboard Next. In ios app run 44906341195 the press that
/// put the focus in the distance box was taken for a hold, because entry 447 turned holding off on the box while Avalonia asks the part
/// that has the finger; the box's Cut, Copy and Paste menu opened, and its layer took every press on Next only to close itself. In run
/// 45549873792 the system put the keyboard away by itself, with the box still focused, after the simulator's screen thread stood still
/// for six seconds; the scenario now taps the box again as a person would.
/// </summary>
public class Entry523KeyboardTests
{
    private const double Height = 874;
    private const double Top = Height - 336;

    private static void Settle()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Shell Shell, Window Window, TextBox Box) OnTargets()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        Scenario.AnswerFirstRun(Phone.Settings);
        var shell = new Shell();
        var window = new Window { Width = 402, Height = Height, Content = shell };
        window.Show();
        Settle();
        shell.Show(Shell.Place.Targets);
        Settle();
        var box = shell.GetVisualDescendants().OfType<TextBox>().Single(b => AutomationProperties.GetAutomationId(b) == "targets-distance");
        return (shell, window, box);
    }

    private static Point Middle(Window window, Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static string? Focused(Shell shell) =>
        TopLevel.GetTopLevel(shell)!.FocusManager!.GetFocusedElement() is Control c ? AutomationProperties.GetAutomationId(c) : null;

    /// <summary>Opens the box's own menu with the box focused and the keyboard's bar up, as the run's screen stood.</summary>
    private static void MenuOpenOverTheBar(Shell shell, TextBox box)
    {
        box.Focus();
        shell.Keyboard.Opened(Top);
        Settle();
        box.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent, Source = box });
        Settle();
        // Opening the menu may take the focus; in the run it stayed in the box with the keyboard up.
        box.Focus();
        shell.Keyboard.Opened(Top);
        Settle();
        Assert.True(box.ContextFlyout!.IsOpen);
        Assert.NotNull(shell.Keyboard.Bar.GetVisualParent());
    }

    [AvaloniaFact]
    public void ThePressThatFocusesABoxTurnsHoldingOffOnEveryPartOfIt()
    {
        var (_, window, box) = OnTargets();
        try
        {
            var at = Middle(window, box);
            var under = window.InputHitTest(at) as InputElement;
            Assert.NotNull(under);
            Assert.NotSame(box, under);
            window.MouseDown(at, MouseButton.Left);
            var parts = new[] { (InputElement)box }.Concat(box.GetVisualDescendants().OfType<InputElement>()).ToList();
            Assert.All(parts, p => Assert.False(p.GetValue(InputElement.IsHoldingEnabledProperty), $"{p.GetType().Name} can still take a hold"));
            window.MouseUp(at, MouseButton.Left);
            Settle();
            Assert.All(parts, p => Assert.True(p.GetValue(InputElement.IsHoldingEnabledProperty), $"{p.GetType().Name} did not get its hold back"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void NextWorksInOnePressWithTheBoxsMenuOpen()
    {
        var (shell, window, box) = OnTargets();
        try
        {
            MenuOpenOverTheBar(shell, box);
            var bar = shell.Keyboard.Bar;
            var at = bar.TranslatePoint(new Point(bar.Bounds.Width - 56, bar.Bounds.Height / 2), window)!.Value;
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            Settle();
            Assert.False(box.ContextFlyout!.IsOpen);
            Assert.Equal("targets-magnification", Focused(shell));
        }
        finally
        {
            box.ContextFlyout?.Hide();
            window.Close();
        }
    }

    /// <summary>
    /// The scripted taps' check calls a control covered while a menu's layer lies over it (entry 447), unless every menu open lets its
    /// closing press through; the box's own menu does, a menu that takes the press does not.
    /// </summary>
    [AvaloniaFact]
    public void TheTapCheckKnowsWhichMenusLetThePressThrough()
    {
        KeyboardRoom.TrackPopups();
        var (shell, window, box) = OnTargets();
        var top = TopLevel.GetTopLevel(shell)!;
        try
        {
            Assert.False(KeyboardRoom.PressGoesThroughTheMenus(top), "no menu is open");
            MenuOpenOverTheBar(shell, box);
            Assert.True(KeyboardRoom.PressGoesThroughTheMenus(top));
            box.ContextFlyout!.Hide();
            Settle();
            Assert.False(KeyboardRoom.PressGoesThroughTheMenus(top));
            box.ContextFlyout = new MenuFlyout { Items = { new MenuItem { Header = "Paste" } } };
            box.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent, Source = box });
            Settle();
            Assert.True(box.ContextFlyout.IsOpen);
            Assert.False(KeyboardRoom.PressGoesThroughTheMenus(top), "a menu that takes its closing press was said to let it through");
        }
        finally
        {
            box.ContextFlyout?.Hide();
            window.Close();
        }
    }

    [Fact]
    public void AKeyboardTheSystemPutAwayByItselfIsToldFromOnePressedAway()
    {
        // ios app run 45549873792, in its order: the system closed the keyboard with the box focused, and no press reached the bar.
        string[] byItself =
        [
            "05:22:03.178Z  INFO   scenario.stall ms=6348 layouts=2",
            "05:22:03.969Z  INFO   keyboard.closed why=\"the system said it closed\" focused=True",
            "05:22:07.307Z  INFO   scenario.pointer what=pressed x=381 y=614 on=Border id=targets-optic",
        ];
        Assert.True(Scenario.KeyboardWentByItself(byItself));

        // Run 47534126060: Next pressed, and the keyboard closes and opens as the focus moves; that is the press's doing.
        string[] pressed =
        [
            "15:28:09.763Z  INFO   keyboard.bar   pointer=pressed on=AccessText",
            "15:28:09.913Z  INFO   keyboard.bar   pointer=released on=AccessText pressed=True",
            "15:28:10.042Z  INFO   keyboard.closed why=\"the system said it closed\" focused=True",
        ];
        Assert.False(Scenario.KeyboardWentByItself(pressed));
        Assert.False(Scenario.KeyboardWentByItself(["keyboard.closed why=\"no field has the focus\" focused=False"]));
    }
}
