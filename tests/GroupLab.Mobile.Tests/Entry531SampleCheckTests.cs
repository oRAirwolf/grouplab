using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GroupLab.Mobile;

namespace GroupLab.Mobile.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 531, request 129: the sample read on a person's own iPad over the cable (<see cref="SampleCheck"/>) finds the
/// holes the computer finds, each at its own bull, and leaves nothing behind: no session, no picture, no setting changed.
/// </summary>
public class Entry531SampleCheckTests
{
    [AvaloniaFact]
    public void TheSampleReadsRightAndNothingIsKept()
    {
        if (Phone.Platform is null)
        {
            Phone.Start(new TestPhone(), Avalonia.Application.Current!, () => "US", null);
        }

        int sessions = PhoneAnalysis.Store().List().Count;
        string[] Files() => [.. new[] { PhoneAnalysis.SessionsFolder, Phone.Platform!.CacheFolder }.Where(Directory.Exists)
            .SelectMany(f => Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories)).Order()];
        var before = Files();

        var found = SampleCheck.Run();

        Assert.True(found.Passed, $"{found.Holes} holes at {found.Bulls} of {found.Expected} bulls, {found.Failure}");
        Assert.Equal(sessions, PhoneAnalysis.Store().List().Count);
        Assert.Equal(before, Files());
    }
}
