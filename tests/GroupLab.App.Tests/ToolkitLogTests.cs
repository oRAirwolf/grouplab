using Avalonia.Logging;
using GroupLab.App.Diagnostics;

namespace GroupLab.App.Tests;

/// <summary>Entry 537 section 1: the drawing toolkit's own errors reach GroupLab's log, once each, without anything a person typed.</summary>
public class ToolkitLogTests
{
    [Fact]
    public void AnErrorIsWrittenOnceAndNothingLessThanAnErrorIs()
    {
        string root = Path.Combine(Path.GetTempPath(), $"grouplab-toolkit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var was = DiagnosticLog.Current;
        try
        {
            using (var log = new DiagnosticLog(root, false))
            {
                DiagnosticLog.Current = log;
                var sink = new ToolkitLog();
                Assert.False(sink.IsEnabled(LogEventLevel.Warning, "Visual"));
                sink.Log(LogEventLevel.Warning, "Visual", this, "only a warning");
                for (int frame = 0; frame < 3; frame++)
                {
                    sink.Log(LogEventLevel.Error, "Visual", this, "Could not draw {Text}: {Exception}", "my secret name", new InvalidOperationException("no glyphs"));
                }
            }

            string said = string.Concat(Directory.GetFiles(root, "*.log").Select(File.ReadAllText));
            Assert.Single(said.Split('\n'), l => l.Contains("toolkit.error", StringComparison.Ordinal));
            Assert.Contains("no glyphs", said, StringComparison.Ordinal);
            Assert.DoesNotContain("my secret name", said, StringComparison.Ordinal);
            Assert.DoesNotContain("only a warning", said, StringComparison.Ordinal);
        }
        finally
        {
            DiagnosticLog.Current = was;
            GroupLab.Tests.Support.Temp.Delete(root);
        }
    }
}
