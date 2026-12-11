using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GroupLab.App.Diagnostics;
using GroupLab.App.Theme;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Updates;

using GroupLab.Core.Marking;

namespace GroupLab.App;

/// <summary>
/// Opening an image by dropping it on the window or pasting it, NOTES-FROM-PLANNING.md entry 137.
/// <para>
/// <b>Both are the same act as Open</b>, and go through the same call, so a dropped file and a chosen file cannot behave differently. What
/// is new is where the file comes from, and one of the two sources has no file at all: image data copied from a browser or a screenshot tool
/// has no name, no path and no metadata, and GroupLab says so where that matters.
/// </para>
/// <para>
/// <b>The clipboard is read only on an explicit Paste</b>, never on its own, and only through <see cref="IOutsideWorld"/>. A test that read
/// the real clipboard would take whatever happened to be on the machine at that moment; one that wrote it would take something away from the
/// person running the tests.
/// </para>
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>
    /// What Open accepts, and therefore what a drop and a paste accept. One list, so the three routes cannot drift apart.
    /// </summary>
    // Suggestion 74: a HEIC dropped is taken on every computer, so where it cannot be read yet it says how to send a JPEG.
    internal static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".heic", ".heif"];

    /// <summary>
    /// Suggestion 74: what Open and the pickers offer; HEIC wherever this computer reads it now (a Mac always, Windows with its extensions,
    /// Linux with libheif and its HEVC decoder).
    /// </summary>
    internal static string[] PicturePatterns => ImageLoader.HeicReadable ? ["*.jpg", "*.jpeg", "*.png", "*.heic", "*.heif"] : ["*.jpg", "*.jpeg", "*.png"];

    /// <summary>Where a pasted image is written: GroupLab's own folder, never beside the person's files.</summary>
    internal static string PastedFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GroupLab", "pasted");

    /// <summary>The overlay shown while a file is dragged over the window.</summary>
    private readonly Border dropTarget = new()
    {
        IsVisible = false,
        IsHitTestVisible = false,
        Classes = { AppStyles.DropTarget },
        Child = new TextBlock
        {
            Text = "Drop to open this image",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Classes = { AppStyles.Title },
        },
    };

    /// <summary>
    /// Wires up dropping and pasting, and tells the outside world how to read this window's clipboard. Called once, as the window is built.
    /// </summary>
    private void ListenForDropsAndPastes()
    {
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, e) => ShowDropTarget(e), Avalonia.Interactivity.RoutingStrategies.Bubble);
        AddHandler(DragDrop.DragEnterEvent, (_, e) => ShowDropTarget(e), Avalonia.Interactivity.RoutingStrategies.Bubble);
        AddHandler(DragDrop.DragLeaveEvent, (_, _) => dropTarget.IsVisible = false, Avalonia.Interactivity.RoutingStrategies.Bubble);
        AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            dropTarget.IsVisible = false;
            OpenDropped(Dropped(e));
            e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Bubble);

        // The clipboard belongs to a window, and GroupLab.Core has none, so the application hands it the way to read this one.
        TheOutsideWorld.ReadsTheClipboard = ReadThisWindowsClipboard;
    }

    /// <summary>Whether a drag carries something GroupLab could open, and the overlay that says so.</summary>
    private void ShowDropTarget(DragEventArgs e)
    {
        bool any = Dropped(e).Count > 0;
        e.DragEffects = any ? DragDropEffects.Copy : DragDropEffects.None;
        dropTarget.IsVisible = any;
        e.Handled = true;
    }

    /// <summary>The image files in a drag, in the order given, ignoring everything else.</summary>
    private static IReadOnlyList<string> Dropped(DragEventArgs e) =>
        e.DataTransfer.TryGetFiles() is { } files
            ? [.. files.Select(f => f.TryGetLocalPath()).OfType<string>().Where(LooksLikeAnImage)]
            : [];

    /// <summary>Whether a path has one of the extensions Open accepts. The file itself still has to decode.</summary>
    internal static bool LooksLikeAnImage(string path) =>
        ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Opens what was dropped. NOTES-FROM-PLANNING.md entry 423: one picture opens as it always has, except that a tab already holding a
    /// target is never replaced by a drop; the picture opens in a new tab beside it. Several pictures are read first, and the sheets of one
    /// set open together in ONE tab, pooled, with no question asked (<see cref="DropSeveral"/>).
    /// </summary>
    internal void OpenDropped(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Count == 0)
        {
            Failed("That is not an image", $"That is not an image GroupLab can open. It opens {ImageWords}.");
            return;
        }

        if (SetIsReading())
        {
            return;
        }

        if (paths.Count > 1 || targets.Current.Set is not null)
        {
            Dropping = DropSeveral(paths);
            return;
        }

        if (!TabHoldsATarget)
        {
            Dropping = OpenImageSafely(paths[0]);
            return;
        }

        // Entry 423 section 0, Alan: a drop onto a tab holding a sheet cleared that tab and opened the picture in it. It now opens beside it.
        var from = targets.Current;
        if (AddTarget(choose: false) is null)
        {
            return;
        }

        Dropping = OpenBeside(paths[0], from);
    }

    /// <summary>A picture opened in a new tab beside the target it was dropped on; where it cannot open, the empty tab goes again.</summary>
    private async Task OpenBeside(string path, OpenTarget from)
    {
        if (await OpenImageSafely(path).ConfigureAwait(true))
        {
            status.Text += " " + DroppedBeside;
            return;
        }

        if (!TabHoldsATarget && targets.All.Contains(from))
        {
            // The refusal stays in the middle of the window and in the status line, over the target that was there.
            string said = status.Text ?? "";
            targets.Close(targets.Current);
            Bind(from);
            status.Text = said;
        }
    }

    /// <summary>What the status line adds when a dropped picture opened in a new tab rather than over the target it was dropped on.</summary>
    internal const string DroppedBeside = "It opened in a tab of its own; the target it was dropped on is as you left it.";

    /// <summary>The drop under way, which the headless tests wait on.</summary>
    internal Task Dropping { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Whether the tab showing holds a target, which a drop must never replace (entry 423 section 0): a picture, a marking, a saved session,
    /// a pooled set. Only an empty tab is filled in place.
    /// </summary>
    internal bool TabHoldsATarget => targets.Current.Set is not null || grey is not null || currentSession is not null
        || session.State.ImagePath is not null || session.State.Shots.Count > 0 || session.State.Bulls.Count > 0;

    /// <summary>
    /// Ctrl+V, entry 137 section 2: an image file copied in a file manager, or image data with no file behind it, such as a screenshot or an
    /// image copied from a browser.
    /// </summary>
    internal async Task PasteImage()
    {
        var clipboard = await TheOutsideWorld.Current.ReadClipboardAsync(CancellationToken.None).ConfigureAwait(true);
        var files = clipboard.Files.Where(LooksLikeAnImage).ToList();
        if (files.Count > 0)
        {
            OpenDropped(files);
            return;
        }

        if (clipboard.Bytes is not { Length: > 0 } bytes)
        {
            Failed("There is no image to paste", $"There is no image on the clipboard. Copy an image file or an image itself, then press {CommandKey.Label("V")}. GroupLab opens {ImageWords}.");
            return;
        }

        // Image data has no file behind it, so it gets one inside GroupLab's own folder, and is an ordinary opened file from then on.
        string into = Path.Combine(PastedFolder, "pasted-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + (clipboard.Extension ?? ".png"));
        try
        {
            Directory.CreateDirectory(PastedFolder);
            await File.WriteAllBytesAsync(into, bytes).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Failed("The pasted image was not opened", "The pasted image could not be written to GroupLab's own folder, so it was not opened.");
            return;
        }

        // Entry 423 section 0: pasting is the same act as dropping, so a tab holding a target is never replaced by it either.
        if (SetIsReading() || (TabHoldsATarget && AddTarget(choose: false) is null))
        {
            return;
        }

        if (await OpenImageSafely(into).ConfigureAwait(true))
        {
            // Entry 137 section 2: pasted data carries no file name and no metadata, and the one place that costs something is the scale
            // on a blank sheet, which otherwise comes from the scan's own resolution.
            status.Text += " It was pasted, so it has no file name and no resolution of its own: set the scale by measuring a known distance.";
        }
    }

    /// <summary>Question 43 (entry 388 section 3): how long opening a picture may take before GroupLab stops waiting for it.</summary>
    internal static TimeSpan OpenTimeLimit { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>The open under way, which the headless tests wait on; true where it opened.</summary>
    internal Task<bool> Opening { get; private set; } = Task.FromResult(true);

    /// <summary>Counts the opens begun, so a slow one finishing after a later one has started is put down rather than shown.</summary>
    private int opensBegun;

    /// <summary>
    /// Opens an image and says plainly where it cannot, rather than letting a decode failure reach the crash reporter. All three routes in,
    /// Open, drop and paste, come through here, so a file refused one way is refused the same way by the others.
    /// <para>
    /// Question 43, approved by Alan in entry 388 section 3: the file is decoded on a background thread, so a large scan no longer stops
    /// the window answering, and GroupLab stops waiting after <see cref="OpenTimeLimit"/>. OpenCV cannot be stopped part way, so a decode
    /// past the limit is left to finish on its own and what it made is put down. A file larger than GroupLab reads is refused before it is
    /// decoded, with the size its header gives and the limit.
    /// </para>
    /// </summary>
    /// <returns>Whether it opened.</returns>
    internal Task<bool> OpenImageSafely(string path) => Opening = OpenOffThread(path, ++opensBegun);

    private async Task<bool> OpenOffThread(string path, int number)
    {
        string name = Path.GetFileName(path);
        status.Text = "Opening " + name + "...";
        var decode = Task.Run(() => ImageLoader.LoadForEditor(path));
        try
        {
            var loaded = await decode.WaitAsync(OpenTimeLimit).ConfigureAwait(true);
            if (number != opensBegun)
            {
                loaded.Colour.Dispose();
                return false;
            }

            OpenImageLoaded(path, loaded);
            return true;
        }
        catch (TimeoutException)
        {
            _ = decode.ContinueWith(t => t.Result.Colour.Dispose(), CancellationToken.None, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            DiagnosticLog.Info("image.slow", [.. DiagnosticLog.File(path), ("seconds", OpenTimeLimit.TotalSeconds)]);
            Failed("The picture took too long to open", string.Create(CultureInfo.InvariantCulture,
                $"GroupLab stopped waiting for {name} after {OpenTimeLimit.TotalSeconds:0} seconds. The file may be very large or damaged; a copy saved at a lower resolution will open."));
            return false;
        }
        catch (Exception ex) when (ImageLoader.IsHeic(ex))
        {
            DiagnosticLog.Info("image.refused", [.. DiagnosticLog.File(path), ("reason", "heic")]);
            ShowHeicHelp(path);
            return false;
        }
        catch (Exception ex) when (ImageLoader.IsTooLarge(ex))
        {
            DiagnosticLog.Info("image.refused", [.. DiagnosticLog.File(path), ("reason", "too-large")]);
            Failed("The picture is too large to open", ex.Message.Replace(path, name, StringComparison.Ordinal));
            return false;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or OpenCvSharp.OpenCVException)
        {
            DiagnosticLog.Info("image.refused", DiagnosticLog.File(path));
            Failed("The picture could not be opened", $"That file could not be opened as an image. GroupLab opens {ImageWords}.");
            return false;
        }
    }

    /// <summary>The accepted types as a person reads them, used in every message about a refusal.</summary>
    private static string ImageWords => ImageLoader.HeicReadable ? "JPEG, PNG and HEIC images" : "JPEG and PNG images";

    // The HEIC picture waiting for something to be installed, read again when GroupLab comes back to the front with it now readable.
    private string? heicWaiting;
    private bool heicWatching;

    /// <summary>
    /// Suggestion 74 (Alan, 2026-12-11): a HEIC this computer cannot read yet. On Windows, Get the extensions opens the Store page of each of
    /// the two extensions, where the person installs them; on Linux, the command that installs libheif for this distribution, with Copy the
    /// command; and how to send a JPEG instead. Try again reads the picture, and so does coming back to GroupLab once they are in, with no
    /// restart where Windows allows it. GroupLab never installs anything itself.
    /// </summary>
    internal void ShowHeicHelp(string path)
    {
        var help = ImageLoader.HeicHelp();
        heicWaiting = path;
        if (!heicWatching)
        {
            heicWatching = true;
            Activated += (_, _) => ReadHeicIfReadableNow();
        }

        var choices = new List<(string Label, Action Act)>();
        if (help.StorePages.Count > 0)
        {
            choices.Add((GroupLab.Core.Imaging.HeicPictures.GetExtensions, () =>
            {
                foreach (var (_, address) in help.StorePages)
                {
                    TheOutsideWorld.Current.OpenAddress(address);
                }

                DiagnosticLog.Info("heic.store-pages");
                ShowHeicHelp(path);
            }));
        }

        if (help.Command is { } command)
        {
            choices.Add((GroupLab.Core.Imaging.HeicPictures.CopyCommand, () =>
            {
                _ = TheOutsideWorld.Current.WriteClipboardTextAsync(command, CancellationToken.None);
                ShowHeicHelp(path);
            }));
        }

        if (choices.Count > 0)
        {
            choices.Add((GroupLab.Core.Imaging.HeicPictures.TryAgain, () => _ = ReadHeicAgain(path)));
            choices.Add(("Not now", () => heicWaiting = null));
        }

        Failed(help.Heading, help.Command is { } shown ? help.Says + Environment.NewLine + Environment.NewLine + shown : help.Says, [.. choices]);
    }

    /// <summary>The HEIC heading showing now, for the tests and for reading the picture again on coming back to GroupLab.</summary>
    private bool HeicHelpShown => ProblemOpen && heicWaiting is not null && ProblemTitle == ImageLoader.HeicHelp().Heading;

    private async Task ReadHeicAgain(string path)
    {
        heicWaiting = null;
        ImageLoader.HeicAskAgain();
        DiagnosticLog.Info("heic.try-again", ("readable", ImageLoader.HeicReadable));
        await OpenImageSafely(path).ConfigureAwait(true);
    }

    /// <summary>Back in GroupLab with the HEIC message showing: the picture read at once where what was missing is now in.</summary>
    internal void ReadHeicIfReadableNow()
    {
        if (!HeicHelpShown || heicWaiting is not { } path)
        {
            return;
        }

        ImageLoader.HeicAskAgain();
        if (ImageLoader.HeicReadable)
        {
            DismissProblem();
            _ = ReadHeicAgain(path);
        }
    }

    /// <summary>
    /// Reads this window's clipboard. It is the only place in GroupLab that touches a real clipboard, and it is reached only through
    /// <see cref="IOutsideWorld"/>, which the tests replace.
    /// </summary>
    private async Task<ClipboardContents> ReadThisWindowsClipboard(CancellationToken token)
    {
        if (Clipboard is not { } board)
        {
            return ClipboardContents.Nothing;
        }

        using var transfer = await board.TryGetDataAsync().ConfigureAwait(true);
        if (transfer is null)
        {
            return ClipboardContents.Nothing;
        }

        // Files first: a file copied in a file manager has a name, a path and its own metadata, all of which are worth more than the pixels.
        if (await transfer.TryGetValuesAsync(DataFormat.File).ConfigureAwait(true) is { } items)
        {
            var paths = items.Select(i => i.TryGetLocalPath()).OfType<string>().ToList();
            if (paths.Count > 0)
            {
                return new ClipboardContents(paths, null, null);
            }
        }

        // Image data with no file behind it: a screenshot, or an image copied from a browser. The platform hands it over as a bitmap, so it
        // is written out as a PNG, which is lossless and is what GroupLab would rather read anyway.
        if (await transfer.TryGetValueAsync(DataFormat.Bitmap).ConfigureAwait(true) is { } bitmap)
        {
            using var memory = new MemoryStream();
            bitmap.Save(memory, new PngBitmapEncoderOptions());
            return new ClipboardContents([], memory.ToArray(), ".png");
        }

        return ClipboardContents.Nothing;
    }
}
