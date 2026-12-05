using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Updates;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Error report 70 (Discord, nightly 255 on Android): the version in About and the reference a sent report gives could not be selected or
/// copied on the phone, so a tester typed them by hand from a screenshot. Each now has a Copy button that puts the words on the clipboard.
/// </summary>
public class Report70PhoneCopyTests
{
    private static T? ById<T>(Control root, string id) where T : Control =>
        root.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => AutomationProperties.GetAutomationId(c) == id);

    [AvaloniaFact]
    public void TheVersionInAboutHasACopyAndTheReferenceHasOneOnceThereIsOne()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        var before = TheOutsideWorld.Current;
        var recorder = new RecordedOutsideWorld();
        TheOutsideWorld.Current = recorder;
        var view = new SettingsView(Phone.Settings);
        var window = new Window { Content = view };
        window.Show();
        try
        {
            var copy = ById<Button>(view, "settings-copy-version")!;
            Assert.Equal(Screens.CopyWords, (copy.Content as TextBlock)?.Text);
            copy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(("copy", SettingsView.VersionWords), recorder.Asked);
            Assert.StartsWith("GroupLab ", SettingsView.VersionWords, StringComparison.Ordinal);
            Assert.Contains(AppInfo.ShortVersion, SettingsView.VersionWords, StringComparison.Ordinal);
            Assert.Equal(Screens.CopiedWords, (copy.Content as TextBlock)?.Text);

            // Before anything is sent there is no reference, so its Copy is not shown.
            if (ById<Button>(view, "settings-copy-reference") is { } reference)
            {
                Assert.False(reference.IsVisible);
            }
        }
        finally
        {
            TheOutsideWorld.Current = before;
            window.Close();
        }

        Assert.Equal("2026-12-05_c51288b4", ErrorReports.ReferenceIn("Sent to GroupLab, reference 2026-12-05_c51288b4. Thank you; quote the reference if you write about it."));
        Assert.Equal("2026-12-05_c51288b4", ErrorReports.ReferenceIn("The logs went (reference 2026-12-05_c51288b4), but the note did not. Try again later, or use Share diagnostics."));
        Assert.Null(ErrorReports.ReferenceIn("The diagnostics could not be put together on this device; the log says why."));
        Assert.Null(ErrorReports.ReferenceIn(null));
    }
}
