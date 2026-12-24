using GroupLab.Core.Tests.Support;

namespace GroupLab.Core.Tests;

/// <summary>
/// Error report 97, 2026-12-24: Export all my data failed on Android, because the trimmed build had lost the immutable lists' factory methods,
/// which JSON finds by name. The iPhone had been given the fix in entry 307 and Android had not, so both projects are held to it here.
/// </summary>
public class Report97Tests
{
    [Theory]
    [InlineData("android", "GroupLab.Android", "<TrimmerRootAssembly Include=\"System.Collections.Immutable\" RootMode=\"All\" />")]
    [InlineData("ios", "GroupLab.iOS", "<TrimmerRootAssembly Include=\"System.Collections.Immutable\" />")]
    public void ThePhonesKeepWhatTheDataFileIsWrittenWith(string folder, string project, string line) =>
        Assert.Contains(line, File.ReadAllText(Repo.PathTo(folder, project, project + ".csproj")), StringComparison.Ordinal);

    [Fact]
    public void TheWalkOnTheEmulatorExportsTheData()
    {
        string walk = File.ReadAllText(Repo.PathTo("scripts", "scenarios", "phone-sweep.json"));
        int press = walk.IndexOf("\"name\": \"Export all my data\"", StringComparison.Ordinal);
        Assert.True(press > 0 && walk.IndexOf("\"log\": \"data.export\"", press, StringComparison.Ordinal) > press);
    }
}
