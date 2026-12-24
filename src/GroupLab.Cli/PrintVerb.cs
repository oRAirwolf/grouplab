using GroupLab.Cli.Printing;
using GroupLab.Core.Gltd.Json;
using GroupLab.Core.Gltd.Model;
using GroupLab.Core.Printing.Labels;
using GroupLab.Core.Printing;
using GroupLab.Core.Rendering;

namespace GroupLab.Cli;

/// <summary>
/// NOTES-FROM-PLANNING.md entry 531 section 2: <c>grouplab print</c>, a sheet sent at its true size with no window and no dialog, so the person
/// only puts paper in. It prints to the one printer named, in full, and to nothing else; with no printer named it prints nothing. The M834
/// takes the same bytes the application sends it (<see cref="M834Print"/>).
/// </summary>
internal static class PrintVerb
{
    internal const string Usage = "print <file.gltd.json> --printer \"<name>\" [--output <file>] | --m834 roll|fanfold   [--bulls black|red|blue] [--dry-run]";

    internal static int Run(string[] rest, TextWriter output, TextWriter error)
    {
        string? input = null, printer = null, file = null;
        PaperForm? m834 = null;
        bool dry = false;
        var options = new RenderOptions(PrintNote: SceneBuilder.ActualSizeNote);
        for (int i = 0; i < rest.Length; i++)
        {
            switch (rest[i])
            {
                case "--printer" when i + 1 < rest.Length:
                    printer = rest[++i];
                    break;
                case "--output" when i + 1 < rest.Length:
                    file = rest[++i];
                    break;
                case "--m834" when i + 1 < rest.Length && Enum.TryParse<PaperForm>(rest[i + 1], ignoreCase: true, out var paper):
                    m834 = paper;
                    i++;
                    break;
                case "--bulls" when i + 1 < rest.Length && Enum.TryParse<BullColour>(rest[i + 1], ignoreCase: true, out var colour):
                    options = options with { BullColour = colour };
                    i++;
                    break;
                case "--dry-run":
                    dry = true;
                    break;
                default:
                    if (input is not null || rest[i].StartsWith("--", StringComparison.Ordinal))
                    {
                        error.WriteLine($"print: unknown option {rest[i]}\ngrouplab {Usage}");
                        return 2;
                    }

                    input = rest[i];
                    break;
            }
        }

        if (input is null || (printer is null) == (m834 is null))
        {
            error.WriteLine($"print: name one sheet and one printer\ngrouplab {Usage}");
            return 2;
        }

        if (GltdJsonReader.ReadFile(input).Definition is not { } definition || SceneBuilder.Build(definition, options) is not { Pages.Count: > 0 } scenes)
        {
            error.WriteLine($"print: {input} is not a sheet GroupLab can draw");
            return 1;
        }

        string where = printer ?? "the Phomemo M834";
        if (dry)
        {
            output.WriteLine($"Would print {scenes.Pages.Count} page(s) of {definition.Name} on {where}.");
            return 0;
        }

        if (!OperatingSystem.IsWindows())
        {
            error.WriteLine("print: only from Windows");
            return 1;
        }

        if (m834 is { } form)
        {
            return OnM834([.. scenes.Pages.Select(p => M834Print.Encode(p, form))], output, error).GetAwaiter().GetResult();
        }

        var outcome = WindowsPrinter.PrintTo(printer!, scenes.Pages, definition.Name, file);
        output.WriteLine($"{outcome.Kind}: {definition.Name} on {where}. {outcome.Message}".TrimEnd());
        return outcome.Kind == PrintOutcomeKind.Sent ? 0 : 1;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static async Task<int> OnM834(IReadOnlyList<byte[]> pages, TextWriter output, TextWriter error)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        var (link, why) = await WindowsSerialPrinter.OpenAsync(M834Print.NameHint, _ => { }, limit.Token).ConfigureAwait(false);
        if (link is null)
        {
            error.WriteLine($"print: {why}");
            return 1;
        }

        await using (link.ConfigureAwait(false))
        {
            bool finished = await M834Print.SendAsync(link, pages, at => output.WriteLine(M834Print.Saying(at)), Task.Delay, limit.Token).ConfigureAwait(false);
            output.WriteLine(M834Print.Done(pages.Count, finished, "keep what this printed"));
            return finished ? 0 : 1;
        }
    }
}
