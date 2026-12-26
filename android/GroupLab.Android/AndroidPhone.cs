using Android.Content;
using Avalonia.Controls;
using GroupLab.App.Diagnostics;
using GroupLab.Core.Gltd.Model;
using GroupLab.Mobile;
using OpenCvSharp;

namespace GroupLab.Android;

/// <summary>
/// What the shared phone screens need from Android, NOTES-FROM-PLANNING.md entry 290 section 2 item 1. Each member is what the screens did
/// themselves before they moved into the shared mobile project, unchanged, so Android behaves exactly as it did.
/// </summary>
internal sealed class AndroidPhone : IPhonePlatform
{
    private static Context Context => global::Android.App.Application.Context;

    /// <summary>The file provider's authority, from the manifest's <c>${applicationId}</c>, so nothing names the package.</summary>
    internal static string Authority => Context.PackageName + ".files";

    public string FilesFolder => Context.FilesDir!.AbsolutePath;

    public string CacheFolder => Context.CacheDir!.AbsolutePath;

    public string DeviceWords => "GroupLab " + AppInfo.Version + " on " + global::Android.OS.Build.Manufacturer + " " + global::Android.OS.Build.Model;

    /// <summary>The phone as the survey describes it: Android's own version and the model, as docs/SURVEY.md section 2 lists them.</summary>
    public GroupLab.Core.Survey.MachineFacts Machine() =>
        GroupLab.Core.Survey.SurveyReport.ThisMachine(device: global::Android.OS.Build.Manufacturer + " " + global::Android.OS.Build.Model)
            with { OperatingSystem = "Android " + global::Android.OS.Build.VERSION.Release };

    public void CopyBundledTargets(string into)
    {
        foreach (string assets in (string[])["targets", "targets/frozen"])
        {
            string folder = Path.Combine(into, assets);
            Directory.CreateDirectory(folder);
            foreach (string name in (Context.Assets!.List(assets) ?? []).Where(n => n.EndsWith(".gltd.json", StringComparison.Ordinal)))
            {
                using var from = Context.Assets.Open($"{assets}/{name}");
                using var file = File.Create(Path.Combine(folder, name));
                from.CopyTo(file);
            }
        }
    }

    /// <remarks>
    /// Entry 239: the picture is decoded by Android at a power of two fraction of its size (<see cref="GroupLab.Core.Imaging.WorkingSize.SampleFor"/>),
    /// so a 600 dpi scan of 32 megapixels is 8 from the start and never exists in memory at full size. Like the OpenCV decode it replaces, it
    /// leaves the orientation flag to the marking, which reads it.
    /// </remarks>
    public (Mat Colour, int Width, int Height, int Sample)? DecodeReduced(string photo, double mostMegapixels)
    {
        var bounds = new global::Android.Graphics.BitmapFactory.Options { InJustDecodeBounds = true };
        global::Android.Graphics.BitmapFactory.DecodeFile(photo, bounds);
        if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0)
        {
            return null;
        }

        int sample = GroupLab.Core.Imaging.WorkingSize.SampleFor(bounds.OutWidth, bounds.OutHeight, mostMegapixels);
        var colour = new Mat();
        using (var bitmap = global::Android.Graphics.BitmapFactory.DecodeFile(photo, new global::Android.Graphics.BitmapFactory.Options { InSampleSize = sample, InPreferredConfig = global::Android.Graphics.Bitmap.Config.Argb8888, InScaled = false }))
        {
            if (bitmap is null)
            {
                colour.Dispose();
                return null;
            }

            IntPtr pixels = bitmap.LockPixels();
            try
            {
                using var rgba = Mat.FromPixelData(bitmap.Height, bitmap.Width, MatType.CV_8UC4, pixels, bitmap.RowBytes);
                Cv2.CvtColor(rgba, colour, ColorConversionCodes.RGBA2BGR);
            }
            finally
            {
                bitmap.UnlockPixels();
                bitmap.Recycle();
            }
        }

        return (colour, bounds.OutWidth, bounds.OutHeight, sample);
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 240: the memory this analysis may use, from what the device says now: its total and available memory and
    /// its low memory threshold (<c>ActivityManager.getMemoryInfo</c>), the floor when it says memory is low. Logged with the device's memory
    /// classes, so a report says what the phone allowed.
    /// </summary>
    public double MemoryBudgetMegabytes()
    {
        var activity = (global::Android.App.ActivityManager?)Context.GetSystemService(Context.ActivityService);
        if (activity is null)
        {
            return GroupLab.Core.Imaging.MemoryBudget.FloorMegabytes;
        }

        var info = new global::Android.App.ActivityManager.MemoryInfo();
        activity.GetMemoryInfo(info);
        const double Mb = 1024.0 * 1024;
        double budget = GroupLab.Core.Imaging.MemoryBudget.Phone(info.TotalMem / Mb, info.AvailMem / Mb, info.Threshold / Mb, info.LowMemory);
        DiagnosticLog.Info("memory.budget", ("totalMb", (long)(info.TotalMem / Mb)), ("availableMb", (long)(info.AvailMem / Mb)), ("low", info.LowMemory),
            ("class", activity.MemoryClass), ("largeClass", activity.LargeMemoryClass), ("budgetMb", (long)budget));
        return budget;
    }

    public bool CameraAllowed() => MainActivity.CameraAllowed();

    public Task<(GroupLab.Core.Printing.Labels.IPrinterLink? Link, string? Why)> OpenSerialPrinterAsync(string nameHint, CancellationToken token) =>
        AndroidSerialPrinter.OpenAsync(nameHint, token);

    public Task<(GroupLab.Core.Printing.Labels.IPrinterLink? Link, string? Why)> OpenLePrinterAsync(GroupLab.Core.Printing.Labels.PrinterProfile profile, CancellationToken token) =>
        AndroidLePrinter.OpenAsync(profile, token);

    public bool ReduceMotion() => MainActivity.Current is { } activity
        && global::Android.Provider.Settings.Global.GetFloat(activity.ContentResolver, global::Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;

    /// <summary>
    /// Error report 99: Android 11 and later keep why each run of an application ended, and give an application its own runs only. Read at
    /// the start, before this run has an ending. A phone that will not say is a phone that did not say; the start goes on.
    /// </summary>
    public IReadOnlyList<RunEnd> RunEnds()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            return [];
        }

        try
        {
            var manager = (global::Android.App.ActivityManager?)Context.GetSystemService(Context.ActivityService);
            var ends = new List<RunEnd>();
            foreach (var end in manager?.GetHistoricalProcessExitReasons(null, 0, 8) ?? [])
            {
                ends.Add(new RunEnd(end.Pid, DateTimeOffset.FromUnixTimeMilliseconds(end.Timestamp).UtcDateTime, RunEnd.Word((int)end.Reason), end.Status));
            }

            return ends;
        }
        catch (Exception e) when (e is Java.Lang.Throwable or InvalidOperationException)
        {
            DiagnosticLog.Exception(GroupLab.App.Diagnostics.LogLevel.Warn, "app.ended", e);
            return [];
        }
    }

    public bool ShutterSoundRequired() => OperatingSystem.IsAndroidVersionAtLeast(33) && global::Android.Media.MediaActionSound.MustPlayShutterSound();

    public bool CameraGranted() => MainActivity.Current is { } activity
        && AndroidX.Core.Content.ContextCompat.CheckSelfPermission(activity, global::Android.Manifest.Permission.Camera) == global::Android.Content.PM.Permission.Granted;

    public Control Camera(Action<string, bool> taken, Action back, Action choose, Action? result = null) => new CameraView(taken, back, choose, result);

    public bool IsCamera(object? content) => content is CameraView;

    public bool CameraOpen => CameraSession.Active is not null;

    public string? ShareFile(string path, string mimeType, string title)
    {
        if (MainActivity.Current is not { } activity)
        {
            return "The share sheet is not available.";
        }

        var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(activity, Authority, new Java.IO.File(path));
        var send = new Intent(Intent.ActionSend);
        send.SetType(mimeType);
        send.PutExtra(Intent.ExtraStream, uri);
        send.AddFlags(ActivityFlags.GrantReadUriPermission);
        activity.StartActivity(Intent.CreateChooser(send, title));
        return null;
    }

    public string? PrintPdf(byte[] pdf, string name, PageSize paper) => PdfOut.Print(pdf, name, paper);

    public string? SharePdf(byte[] pdf, string name) => PdfOut.Share(pdf, name);

    public IReadOnlyList<byte[]> PdfPages(byte[] pdf, int width) => PdfOut.Pages(pdf, width);

    public string SavePdf(byte[] pdf, string name) => PdfOut.Save(pdf, name);

    /// <summary>
    /// Entry 280 section 2, Share A's "Save to gallery": the picture goes into the phone's own Pictures/GroupLab through MediaStore, which on
    /// Android 10 and later (the least this application runs on) needs no permission for a file the application adds itself. It is written
    /// while marked pending, so the gallery never shows half a picture.
    /// </summary>
    public string? SaveToGallery(string path, string mimeType)
    {
        try
        {
            var resolver = Context.ContentResolver!;
            var values = new ContentValues();
            values.Put(global::Android.Provider.MediaStore.IMediaColumns.DisplayName, Path.GetFileName(path));
            values.Put(global::Android.Provider.MediaStore.IMediaColumns.MimeType, mimeType);
            values.Put(global::Android.Provider.MediaStore.IMediaColumns.RelativePath, global::Android.OS.Environment.DirectoryPictures + "/GroupLab");
            values.Put(global::Android.Provider.MediaStore.IMediaColumns.IsPending, 1);
            var collection = global::Android.Provider.MediaStore.Images.Media.GetContentUri(global::Android.Provider.MediaStore.VolumeExternalPrimary)!;
            if (resolver.Insert(collection, values) is not { } uri)
            {
                return "The gallery would not take the picture.";
            }

            using (var to = resolver.OpenOutputStream(uri))
            using (var from = File.OpenRead(path))
            {
                if (to is null)
                {
                    return "The gallery would not take the picture.";
                }

                from.CopyTo(to);
            }

            values.Clear();
            values.Put(global::Android.Provider.MediaStore.IMediaColumns.IsPending, 0);
            resolver.Update(uri, values, null, null);
            DiagnosticLog.Info("share.gallery", ("bytes", new FileInfo(path).Length));
            return null;
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or IOException)
        {
            DiagnosticLog.Exception(GroupLab.App.Diagnostics.LogLevel.Warn, "share.gallery", ex);
            return "The picture could not be saved to the gallery.";
        }
    }

    /// <summary>Entry 463: where the sync folder's tree address is kept, beside the settings, so it is still reachable after a restart.</summary>
    private string SyncFolderFile => Path.Combine(FilesFolder, "sync-folder.txt");

    /// <summary>
    /// Entry 463: Android's own folder picker (the Storage Access Framework), which reaches OneDrive, Dropbox or Google Drive through their
    /// apps; its permission is kept across restarts (<see cref="SafSyncFolder.Remember"/>) and its address beside the settings.
    /// </summary>
    public async Task<string?> ChooseSyncFolder(TopLevel? top)
    {
        if (MainActivity.Current is not { } activity)
        {
            return null;
        }

        var data = await activity.ForResult(SafSyncFolder.PickIntent(), SafSyncFolder.PickRequest);
        if (data?.Data is not { } tree)
        {
            return null;
        }

        SafSyncFolder.Remember(activity, tree);
        File.WriteAllText(SyncFolderFile, tree.ToString());
        DiagnosticLog.Info("sync.folder", ("picked", true));
        // "primary:Documents/GroupLab" names the folder well enough to see which it is; a provider's own id is shown whole.
        string id = global::Android.Provider.DocumentsContract.GetTreeDocumentId(tree) ?? "";
        return id.Contains(':', StringComparison.Ordinal) ? id[(id.IndexOf(':', StringComparison.Ordinal) + 1)..] : id;
    }

    public T? WithSyncFolder<T>(Func<GroupLab.Core.Sync.ISyncFolder, T> work) =>
        File.Exists(SyncFolderFile) && global::Android.Net.Uri.Parse(File.ReadAllText(SyncFolderFile).Trim()) is { } tree
            ? work(new SafSyncFolder(Context, tree))
            : default;

    public void ForgetSyncFolder() => File.Delete(SyncFolderFile);

    /// <summary>
    /// Entry 292 sections 1.1, 1.2 and 4.3: the system photo picker, images only, or the chooser of every app that offers pictures, which is
    /// also where Choose a photograph goes on a phone with no photo picker. What comes back is fetched by the shared screens.
    /// </summary>
    public async Task<IReadOnlyList<PhotoHandle>> PickPhotos(PhotoSource source, TopLevel? top)
    {
        if (MainActivity.Current is not { } activity)
        {
            return [];
        }

        bool picker = PhotoPickers.PhotoPickerAvailable(activity);
        var opens = PhotoIntake.Opens(source, picker);
        DiagnosticLog.Info("phone.pick.open", ("asked", source.ToString()), ("opens", opens.ToString()), ("photoPicker", picker));
        Intent? data;
        try
        {
            data = await activity.ForResult(PhotoPickers.For(activity, opens), PhotoPickers.PickRequest);
        }
        catch (ActivityNotFoundException) when (opens == PhotoSource.Photos)
        {
            // A phone that says it has a photo picker and then has none gets the apps instead, never an error.
            DiagnosticLog.Info("phone.pick.open", ("asked", source.ToString()), ("opens", nameof(PhotoSource.OtherApp)), ("photoPicker", "missing"));
            data = await activity.ForResult(PhotoPickers.For(activity, PhotoSource.OtherApp), PhotoPickers.PickRequest);
        }

        var uris = PhotoPickers.Returned(data);
        return uris.Count == 0 ? [] : await Task.Run(() => (IReadOnlyList<PhotoHandle>)PhotoPickers.Handles(activity, uris));
    }

    /// <summary>
    /// Entry 292 section 1.4: whether the phone is online, from the connectivity service. The permission to ask is already in the manifest,
    /// merged in from the AndroidX libraries; where the phone refuses, GroupLab says it cannot tell.
    /// </summary>
    public bool? Online
    {
        get
        {
            try
            {
                var connectivity = (global::Android.Net.ConnectivityManager?)Context.GetSystemService(Context.ConnectivityService);
                var network = connectivity?.ActiveNetwork;
                return network is not null
                    && connectivity!.GetNetworkCapabilities(network)?.HasCapability(global::Android.Net.NetCapability.Internet) == true;
            }
            catch (Java.Lang.SecurityException)
            {
                return null;
            }
        }
    }

    /// <summary>Entry 347: Wi-Fi or another connection the person does not pay for by the byte, from the connectivity service.</summary>
    public bool? Unmetered
    {
        get
        {
            try
            {
                var connectivity = (global::Android.Net.ConnectivityManager?)Context.GetSystemService(Context.ConnectivityService);
                return connectivity?.ActiveNetwork is { } network
                    && connectivity.GetNetworkCapabilities(network)?.HasCapability(global::Android.Net.NetCapability.NotMetered) == true;
            }
            catch (Java.Lang.SecurityException)
            {
                return null;
            }
        }
    }

    /// <summary>Entry 347: below 15 percent and not charging, or saving power, as Android's own "battery low" is near 15 percent.</summary>
    public bool? BatteryLow
    {
        get
        {
            var battery = (global::Android.OS.BatteryManager?)Context.GetSystemService(Context.BatteryService);
            var power = (global::Android.OS.PowerManager?)Context.GetSystemService(Context.PowerService);
            if (battery is null)
            {
                return null;
            }

            int percent = battery.GetIntProperty((int)global::Android.OS.BatteryProperty.Capacity);
            return power?.IsPowerSaveMode == true || (percent is > 0 and < 15 && !battery.IsCharging);
        }
    }

    /// <summary>Entry 347: under 500 MB free where GroupLab keeps its files, which is when Android starts to say storage is low.</summary>
    public bool? StorageLow
    {
        get
        {
            try
            {
                return new global::Android.OS.StatFs(FilesFolder).AvailableBytes < 500L * 1024 * 1024;
            }
            catch (Java.Lang.IllegalArgumentException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Entry 258: Paste a picture. Android lets an application read the clipboard only while it is in front, which it is when the button is
    /// pressed; the clipboard holds its content address; the picture is copied into <paramref name="folder"/>.
    /// </summary>
    public async Task<string?> PastePicture(string folder)
    {
        var clipboard = Context.GetSystemService(Context.ClipboardService) as ClipboardManager;
        var uri = clipboard?.PrimaryClip is { ItemCount: > 0 } clip ? clip.GetItemAt(0)?.Uri : null;
        string? type = uri is null ? null : Context.ContentResolver?.GetType(uri);
        if (uri is null || type?.StartsWith("image/", StringComparison.Ordinal) != true || Context.ContentResolver?.OpenInputStream(uri) is not { } from)
        {
            return null;
        }

        string copy = Path.Combine(folder, "pasted" + (type == "image/png" ? ".png" : ".jpg"));
        await using (from)
        await using (var to = File.Create(copy))
        {
            await from.CopyToAsync(to);
        }

        return copy;
    }

    public Control? UpdateCard() =>
#if GROUPLAB_UPDATER
        Updates.UpdateCard.Build();
#else
        null;
#endif

    public bool IsDevBuild =>
#if GROUPLAB_DEV
        true;
#else
        false;
#endif
}
