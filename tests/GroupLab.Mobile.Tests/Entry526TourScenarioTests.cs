using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.Mobile.Dev;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 526 section 2.2: the scenario the Android emulator and the iPhone simulator run for the weekly tour audit
/// (scripts/scenarios/phone-tour.json) run here first, headlessly. Its first run on the emulator pictured nothing, because the demo step read
/// "screenshotEach": true as a word or a number and found neither (run 48600875956); this holds every step pictured, by its number.
/// </summary>
public class Entry526TourScenarioTests
{
    [AvaloniaFact]
    public async Task TheTourScenarioPicturesEveryStep()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        Scenario.AnswerFirstRun(Phone.Settings);
        Directory.CreateDirectory(Scenario.Folder);
        var shell = new Shell();
        var window = new Window { Width = 402, Height = 874, Content = shell };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var results = await Scenario.Run(File.ReadAllText(Repo.PathTo("scripts", "scenarios", "phone-tour.json")));
            var failed = results["steps"]!.AsArray().Where(s => !s!["ok"]!.GetValue<bool>()).Select(s => $"{s!["step"]} {s["do"]}: {s["detail"]}").ToList();
            Assert.True(failed.Count == 0, string.Join(Environment.NewLine, failed));
            var pictured = Enumerable.Range(1, PhoneDemo.Steps.Count).Where(i => File.Exists(Path.Combine(Scenario.Results, $"tour-{i:00}.png"))).Count();
            Assert.Equal(PhoneDemo.Steps.Count, pictured);
        }
        finally
        {
            shell.Demo.End(keep: false);
            window.Close();
        }
    }
}
