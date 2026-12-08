using System.Text.RegularExpressions;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// Request 126: Apple's App Review and TestFlight's review both turned down build 258 (1.0.258, 7 December) for closing at once on launch
/// on a real iPhone or iPad, Guideline 2.1(a), while the simulator's self-test passed. The one change to every launch in that build was the
/// scripted taps' pop-up tracker (<see cref="KeyboardRoom.TrackPopups"/>), started from the keyboard room's constructor. It is now started
/// only by a scripted run, and this holds it there: nothing the application runs for a person starts it.
/// </summary>
public sealed class Request126LaunchTests
{
    [Fact]
    public void OnlyAScriptedRunStartsThePopUpTracker()
    {
        var folder = Path.Combine(Repo.Root, "mobile", "GroupLab.Mobile");
        var callers = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"(?<!void )\bTrackPopups\(\)"))
            .Select(f => Path.GetRelativePath(folder, f).Replace(Path.DirectorySeparatorChar, '/'))
            .ToList();
        Assert.Equal(["Dev/Scenario.cs"], callers);
    }
}
