using System.Diagnostics;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Detection;
using GroupLab.Core.Marking;
using LogLevel = GroupLab.App.Diagnostics.LogLevel;

namespace GroupLab.Mobile;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 531 section 2, request 129: the guided demo's sample read on a real device by the build people install, asked
/// for over the cable (scripts/ipad-check.py) and never by anything on screen. It keeps nothing: no session, no setting changed, and its
/// picture is deleted, so it is safe on a person's own iPad, where the self-test is not. What it found is one line in GroupLab's log.
/// </summary>
internal static class SampleCheck
{
    /// <summary>The launch argument that asks for it.</summary>
    internal const string Argument = "--check-sample";

    /// <summary>
    /// The holes found on the sample's 25, by the computer and the phone alike (measured 2026-12-24): the one at bull 23 is drawn as a pale
    /// hole over a white backing with hardly an edge, and is missed. A device has to find what the computer finds, no more and no fewer.
    /// </summary>
    internal const int Found = 24;

    /// <summary>What the check found: a pass is <see cref="Found"/> holes, each at a bull of its own.</summary>
    internal sealed record Outcome(bool Passed, int Holes, int Bulls, int Expected, string? Failure, long Milliseconds);

    internal static Outcome Run()
    {
        var clock = Stopwatch.StartNew();
        Outcome outcome;
        string sample = Path.Combine(Phone.Platform.CacheFolder, "check-" + DemoSample.FileName);
        WorkingImage? working = null;
        try
        {
            PhoneAnalysis.Library();
            var definition = GroupLab.Core.Gltd.Json.GltdJsonReader.ReadFile(Path.Combine(PhoneAnalysis.Files, "targets", DemoSample.SheetFile)).Definition
                ?? throw new InvalidDataException("the sample's sheet could not be read");
            var image = DemoSample.Make(definition);
            using (var mat = OpenCvSharp.Mat.FromPixelData(image.Height, image.Width, OpenCvSharp.MatType.CV_8UC1, image.Pixels))
            {
                OpenCvSharp.Cv2.ImWrite(sample, mat);
            }

            clock.Restart();
            working = PhoneAnalysis.Prepare(sample) ?? throw new InvalidDataException("the sample could not be opened");
            var result = PhoneAnalysis.Detect(working, null, new ShotSetup(Calibre.Parse(".308 Winchester", out _), null), UnitSettings.Imperial,
                null, CancellationToken.None, save: false);
            var shots = result.State.Shots.Where(s => s.IsShot).ToList();
            int bulls = shots.Where(s => s.Bull is not null).Select(s => s.Bull).Distinct().Count();
            outcome = new Outcome(result.Failure is null && shots.Count == Found && bulls == Found, shots.Count, bulls, Found, result.Failure, clock.ElapsedMilliseconds);
        }
        catch (Exception e)
        {
            DiagnosticLog.Exception(LogLevel.Warn, "check.sample", e);
            outcome = new Outcome(false, 0, 0, Found, e.GetType().Name, clock.ElapsedMilliseconds);
        }
        finally
        {
            PhoneAnalysis.Discard(working);
            File.Delete(sample);
        }

        DiagnosticLog.Info("check.sample", ("passed", outcome.Passed), ("holes", outcome.Holes), ("bulls", outcome.Bulls), ("expected", outcome.Expected),
            ("failure", outcome.Failure), ("ms", outcome.Milliseconds));
        return outcome;
    }
}
