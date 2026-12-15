using System.Text.RegularExpressions;
using GroupLab.Core.Tests.Support;

namespace GroupLab.Core.Tests;

/// <summary>
/// Alan's queue of 2026-12-11, item 1, after request 126: Apple turned 1.0.258 down for closing on launch on a real iPhone and iPad while
/// the simulator's self-test passed. The simulator app is now built as a device builds it (GroupLabDeviceLike: the device's registrar and
/// LLVM), the simulator's checks run that build, and the nightly starts it twice before anything is built for a device, signed or sent, so a
/// build that closes on launch stops there. These hold the three in place.
/// </summary>
public class IosLaunchCheckTests
{
    private static string Text(params string[] parts) => File.ReadAllText(Repo.PathTo(parts)).ReplaceLineEndings("\n");

    [Fact]
    public void TheNightlyStartsTheDeviceLikeBuildBeforeAnythingIsBuiltForADeviceOrSent()
    {
        string nightly = Text(".github", "workflows", "nightly.yml");
        int ios = nightly.IndexOf("\n  ios:\n", StringComparison.Ordinal);
        int next = nightly.IndexOf("\n  ios-dev:\n", StringComparison.Ordinal);
        Assert.True(ios > 0 && next > ios, "the nightly has its ios job before ios-dev");
        string job = nightly[ios..next];
        int check = job.IndexOf("run: sh ios/launch-like-device.sh", StringComparison.Ordinal);
        int device = job.IndexOf("- name: Build for a device\n", StringComparison.Ordinal);
        int send = job.IndexOf("- name: Sign and send to TestFlight", StringComparison.Ordinal);
        Assert.True(check > 0, "the nightly's iOS job runs the launch check");
        Assert.True(device > check && send > check, "the launch check comes before the device build and before anything is sent");
        // A failed check must stop the job: nothing between it and the device build may let a failure through.
        string between = job[check..device];
        Assert.DoesNotContain("continue-on-error", between, StringComparison.Ordinal);
    }

    [Fact]
    public void EverySimulatorBuildOfTheAppIsBuiltAsADeviceBuildsIt()
    {
        string workflow = Text(".github", "workflows", "ios-app.yml");
        var builds = Regex.Matches(workflow, @"dotnet build ios/GroupLab\.iOS [^\n]*-r iossimulator-arm64[^\n]*").Select(m => m.Value).ToList();
        Assert.True(builds.Count >= 2, "ios-app.yml builds GroupLab and GroupLab Dev for the simulator");
        // Device-like unless a run asks otherwise, to compare with the old simulator build (device_like, on by default).
        Assert.All(builds, b => Assert.Contains("-p:GroupLabDeviceLike=${{ inputs.device_like == false && 'false' || 'true' }}", b, StringComparison.Ordinal));
        Assert.Contains("device_like:", workflow, StringComparison.Ordinal);
        Assert.Matches(@"device_like:\n[^\n]*\n[^\n]*\n\s*default: true", workflow);
        Assert.Contains("run: sh ios/launch-like-device.sh", workflow, StringComparison.Ordinal);
        Assert.Contains("-p:GroupLabDeviceLike=true", Text("ios", "launch-like-device.sh"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheDeviceLikeBuildHasTheDevicesRegistrarAndLlvm()
    {
        string app = Text("ios", "GroupLab.iOS", "GroupLab.iOS.csproj");
        Assert.Matches(@"<Registrar Condition=""'\$\(GroupLabDeviceLike\)' == 'true' and \$\(RuntimeIdentifier\.StartsWith\('iossimulator'\)\)"">managed-static</Registrar>", app);
        Assert.Matches(@"<MtouchUseLlvm Condition=""'\$\(GroupLabDeviceLike\)' == 'true' and '\$\(GroupLabAppleLlvm\)' == 'true'[^""]*iossimulator[^""]*"">true</MtouchUseLlvm>", app);
        Assert.Contains("managed-static</Registrar>", Text("ios", "GroupLab.Share", "GroupLab.Share.csproj"), StringComparison.Ordinal);
        // Linking Mono in on the simulator left its hot reload part wanted as a library, and the app could not start (ios-app 48788088511).
        Assert.DoesNotContain("_LibMonoLinkMode", app, StringComparison.Ordinal);
    }

    /// <summary>
    /// Alan's queue of 2026-12-13 item 3: staying open is not all a phone asks. The check also fails a start that drew nothing while it
    /// stayed open, and one where the app wrote a crash record of its own and carried on; a first frame later than a phone allows (its
    /// system closes an app that shows nothing for about 20 seconds) is a warning, because the shared runner's own speed varies tenfold.
    /// The phone logs its first frame for it.
    /// </summary>
    [Fact]
    public void EachStartMustDrawItsFirstFrameAndRecordNoErrorOfItsOwn()
    {
        string check = Text("ios", "launch-like-device.sh");
        Assert.Contains("GROUPLAB_SHOWN_SECONDS:-20", check, StringComparison.Ordinal);
        Assert.Contains("drew nothing (no app.shown in its log)", check, StringComparison.Ordinal);
        Assert.Contains("\" app.shown\"", check, StringComparison.Ordinal);
        Assert.Contains("crash-*.json", check, StringComparison.Ordinal);
        Assert.Contains("failed=\"$failed $start-log\"", check, StringComparison.Ordinal);
        Assert.Contains("get_app_container \"$udid\" org.grouplab.app data", check, StringComparison.Ordinal);
        Assert.Contains("DiagnosticLog.Info(\"app.shown\"", Text("mobile", "GroupLab.Mobile", "Shell.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Alan's queue of 2026-12-14, item 5: the simulator's checks catch a crash that only compiled code has only if the simulator's build
    /// compiles the same code ahead of time as the device's. The nightly compares the two before anything is signed, ios-app compares them
    /// in its device job, and a run that compiles GroupLab's own code ahead of time (compile_all) builds the device and the launch check
    /// that way too.
    /// </summary>
    [Fact]
    public void TheSimulatorsChecksRunTheCodeTheDeviceCompiles()
    {
        string nightly = Text(".github", "workflows", "nightly.yml");
        int ios = nightly.IndexOf("\n  ios:\n", StringComparison.Ordinal);
        string job = nightly[ios..nightly.IndexOf("\n  ios-dev:\n", StringComparison.Ordinal)];
        int device = job.IndexOf("- name: Build for a device\n", StringComparison.Ordinal);
        int same = job.IndexOf("run: sh ios/same-compiled.sh", StringComparison.Ordinal);
        int send = job.IndexOf("- name: Sign and send to TestFlight", StringComparison.Ordinal);
        Assert.True(device > 0 && same > device && send > same, "the nightly compares what was compiled after the device build and before anything is signed");
        Assert.DoesNotContain("continue-on-error", job[device..send], StringComparison.Ordinal);

        string workflow = Text(".github", "workflows", "ios-app.yml");
        int check = workflow.IndexOf("run: sh ios/launch-like-device.sh", StringComparison.Ordinal);
        Assert.True(workflow.IndexOf("run: sh ios/same-compiled.sh", StringComparison.Ordinal) > check, "ios-app compares after the launch check's build");
        const string all = "${{ inputs.compile_all == false && 'false' || 'true' }}";
        Assert.Contains("GROUPLAB_COMPILE_ALL: " + all, workflow, StringComparison.Ordinal);
        Assert.Contains("-r ios-arm64 -p:GroupLabCompileAll=" + all, workflow, StringComparison.Ordinal);
        Assert.Contains("-p:GroupLabCompileAll=\"$compile_all\"", Text("ios", "launch-like-device.sh"), StringComparison.Ordinal);

        // The device's code compiled for the simulator too: a name only the device compiled fails the run.
        string script = Text("ios", "same-compiled.sh");
        Assert.Contains("comm -23 \"$out/device.txt\" \"$out/simulator.txt\"", script, StringComparison.Ordinal);
        Assert.Contains("exit 1", script[script.IndexOf("if [ -n \"$only_device\" ]", StringComparison.Ordinal)..], StringComparison.Ordinal);
    }
}
