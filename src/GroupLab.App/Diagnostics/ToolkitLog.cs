using Avalonia.Logging;

namespace GroupLab.App.Diagnostics;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 537 section 1: what the drawing toolkit reports as an error goes into GroupLab's own log. Without a sink a
/// phone threw those reports away, so a picture whose drawing stopped half way left nothing in the log to say so. Errors only, and each one
/// once a run, because a fault in drawing comes back with every frame.
/// </summary>
public sealed class ToolkitLog : ILogSink
{
    private const int Most = 50;
    private readonly HashSet<string> said = [];

    public static void Install() => Logger.Sink = new ToolkitLog();

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Error;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (!IsEnabled(level, area))
        {
            return;
        }

        var exception = propertyValues?.OfType<Exception>().FirstOrDefault();
        lock (said)
        {
            if (said.Count >= Most || !said.Add($"{area}|{messageTemplate}|{exception?.GetType().FullName}|{exception?.Message}"))
            {
                return;
            }
        }

        // The template, never the values filled in: a value can be anything a person typed.
        (string, object?)[] fields = [("area", area), ("what", messageTemplate), ("source", source?.GetType().Name)];
        if (exception is null)
        {
            DiagnosticLog.Warn("toolkit.error", fields);
        }
        else
        {
            DiagnosticLog.Exception(LogLevel.Warn, "toolkit.error", exception, fields);
        }
    }
}
