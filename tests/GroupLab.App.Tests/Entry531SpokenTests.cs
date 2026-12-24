using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace GroupLab.App.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 531, request 105: what NVDA was heard to say on a first start (scripts/nvda-speech.py). Tab walked every button
/// of the window behind the first run's questions, and the picture said nothing.
/// </summary>
public class Entry531SpokenTests
{
    [AvaloniaFact]
    public void TheFirstRunsQuestionIsReadFirstAndTabStaysInIt()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        try
        {
            window.AskScope = true;
            window.ShowFirstRunIfDue();
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.FirstRunShown);
            var question = Assert.IsType<TextBlock>(window.FocusManager!.GetFocusedElement());
            Assert.Matches(@"^Question 1 of \d\. " + System.Text.RegularExpressions.Regex.Escape(question.Text!) + "$", AutomationProperties.GetName(question)!);
            var layer = window.FirstRunLayer;
            for (int i = 0; i < 30; i++)
            {
                window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                var on = Assert.IsAssignableFrom<Control>(window.FocusManager!.GetFocusedElement());
                Assert.True(layer.IsVisualAncestorOf(on), $"Tab {i + 1} left the questions for {on.GetType().Name} {AutomationProperties.GetName(on)}");
            }
        }
        finally
        {
            window.Close();
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void ThePictureIsToldToAScreenReader()
    {
        var peer = ControlAutomationPeer.CreatePeerForElement(new MarkingCanvas());
        Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
        Assert.True(peer.IsControlElement() && peer.IsContentElement());
        Assert.StartsWith("The picture.", peer.GetName(), StringComparison.Ordinal);
    }
}
