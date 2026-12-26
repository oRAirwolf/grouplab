namespace GroupLab.App.Diagnostics;

/// <summary>
/// How the system says one earlier run ended (error report 99): Android keeps it for each run from version 11. Only the reason's word and its
/// number are kept, never the system's own description, which is free text. <see cref="Status"/> is the exit code, or the signal's number where
/// a signal ended the run.
/// </summary>
public sealed record RunEnd(int Pid, DateTime Utc, string Reason, int Status)
{
    /// <summary>The word for the number Android's ApplicationExitInfo gives; a number it adds later is kept as the number.</summary>
    public static string Word(int reason) => reason switch
    {
        0 => "unknown",
        1 => "exit-self",
        2 => "signaled",
        3 => "low-memory",
        4 => "crash",
        5 => "crash-native",
        6 => "not-responding",
        7 => "initialization-failure",
        8 => "permission-change",
        9 => "excessive-resource-usage",
        10 => "user-requested",
        11 => "user-stopped",
        12 => "dependency-died",
        13 => "other",
        14 => "freezer",
        15 => "package-state-change",
        16 => "package-updated",
        _ => "reason-" + reason.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };
}
