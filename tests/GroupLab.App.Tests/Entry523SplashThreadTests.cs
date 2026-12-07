using System.Reflection;
using Avalonia;

namespace GroupLab.App.Tests;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 523 section 3: Entry507SplashTests failed on Alan's computer and passed in CI. The splash kept two brushes
/// in static fields, and a changeable brush belongs to the thread that made it, which is whichever thread first touches the class. The
/// version line's and the shot count's tests run on ordinary test threads; where one of them ran first, the brushes were made there, and
/// the splash tests that draw on the screen's thread afterwards failed on a call from the wrong thread. Which test touches the class first
/// is the runner's choice, so CI never met it and a run here did now and then (a whole run on 2026-12-07 passed without the fix). Nothing
/// the splash keeps for every window may belong to one thread.
/// </summary>
public class Entry523SplashThreadTests
{
    [Fact]
    public void TheSplashKeepsNothingThatBelongsToAThread()
    {
        var held = typeof(StartupSplash).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(f => !f.IsLiteral)
            .Select(f => (f.Name, Value: f.GetValue(null)))
            .Where(f => f.Value is AvaloniaObject)
            .Select(f => f.Name)
            .ToList();
        Assert.True(held.Count == 0, "the splash keeps objects of one thread in static fields: " + string.Join(", ", held));
    }
}
