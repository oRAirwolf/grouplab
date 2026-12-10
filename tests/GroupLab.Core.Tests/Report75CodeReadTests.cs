using GroupLab.Cli.Imaging;
using GroupLab.Core.Registration;
using GroupLab.Core.Rendering;
using GroupLab.Core.Tests.Support;
using GroupLab.Core.Trace;

namespace GroupLab.Core.Tests;

/// <summary>
/// Error report 75 (nightly 259 on a Mac): a press of Detect while a sheet was being read started a second reading of its codes beside the
/// first, and OpenCV's code detectors are not safe on two threads at once (entries 400 and 414), so a sheet that reads alone came back with
/// no code read. Two readings started together now take turns, and both still name the sheet.
/// </summary>
public class Report75CodeReadTests
{
    [Fact]
    public async Task TwoReadingsStartedTogetherTakeTurnsAndBothNameTheSheet()
    {
        var definition = BuiltIns.Load("GL-CF25-LTR.gltd.json");
        var render = SceneRasterizer.Rasterize(SceneBuilder.Build(definition).Pages[0], 150);
        var candidates = new[] { definition };
        using var start = new Barrier(2);
        SheetIdentity Read()
        {
            start.SignalAndWait();
            return SheetIdentification.Identify(render, candidates, new OpenCvSharpBackend(), new TraceRecorder());
        }

        var both = await Task.WhenAll(Task.Run(Read), Task.Run(Read)).WaitAsync(TimeSpan.FromMinutes(3));

        Assert.All(both, identity => Assert.Equal(definition.Id, identity.DefinitionId));
        Assert.Equal(1, OpenCvSharpBackend.MostReadsAtOnce);
    }
}
