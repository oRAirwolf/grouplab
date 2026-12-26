using Avalonia.Controls;
using GroupLab.Core.Gltd.Model;
using OpenCvSharp;

namespace GroupLab.Mobile;

/// <summary>
/// Everything the phone's screens need from the operating system underneath them, NOTES-FROM-PLANNING.md entry 290 section 2 item 1: the
/// screens live once, in this project, and each head (Android, iOS) answers these in its own way. Nothing else in this project may call
/// Android or iOS directly, and a test holds that (<c>MobileProjectTests</c>).
/// </summary>
public interface IPhonePlatform
{
    /// <summary>The application's own files, where the sessions, the database and the settings live; nothing outside it can read them.</summary>
    string FilesFolder { get; }

    /// <summary>The application's own cache, for a copy of a picture on its way in or a file on its way out.</summary>
    string CacheFolder { get; }

    /// <summary>The device in the words a shared session names it by, such as "GroupLab 0.2.0 on samsung SM-F966U1".</summary>
    string DeviceWords { get; }

    /// <summary>The operating system and the device, for the hardware survey.</summary>
    GroupLab.Core.Survey.MachineFacts Machine();

    /// <summary>Copies the sheets the application carries into <paramref name="into"/>: <c>targets</c> and <c>targets/frozen</c>.</summary>
    void CopyBundledTargets(string into);

    /// <summary>
    /// Decodes a picture at a power-of-two fraction of its size chosen so it stays under <paramref name="mostMegapixels"/>, as BGR, with the
    /// picture's own width and height before any reduction; null where it is not an image. Android decodes it reduced (entry 239), so a large
    /// scan never exists in memory at full size.
    /// </summary>
    (Mat Colour, int Width, int Height, int Sample)? DecodeReduced(string photo, double mostMegapixels);

    /// <summary>The memory, in megabytes, an analysis may use now (entry 240), logged with what the device said.</summary>
    double MemoryBudgetMegabytes();

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 313 section 1.3: asks the system to let a reading go on while the screen locks, until the result is
    /// disposed. iOS suspends an application soon after its screen locks and gives it some more time only where asked. Android keeps a
    /// reading running while the screen is off, so the default asks nothing and Android is as it was.
    /// </summary>
    IDisposable KeepRunning(string why) => NothingHeld.Instance;

    /// <summary>Whether the camera may be used; where not, it asks, and the person presses again once it is allowed.</summary>
    bool CameraAllowed();

    /// <summary>
    /// Whether the camera has been allowed, asking nothing: entry 312 section 6, so the line asking for it goes once it is. False where a
    /// platform cannot say, which leaves the line as it was.
    /// </summary>
    bool CameraGranted() => false;

    /// <summary>Whether the phone asks for less motion (Android's Remove animations, the iPhone's Reduce Motion): entry 422's flash is then a steady tint.</summary>
    bool ReduceMotion() => false;

    /// <summary>
    /// Entry 505 section 1: the iOS or iPadOS version as the device gives it, such as "18.6.2", so a device below the supported floor is
    /// warned once (<see cref="UnsupportedIos"/>). Null on Android, and on a Mac running the iPad application.
    /// </summary>
    string? IosVersion => null;

    /// <summary>
    /// Entry 468 section 2.3: whether the phone itself requires the camera's sound, so GroupLab's setting cannot turn it off: the iPhone makes
    /// it for every picture, and Android says where the law requires it.
    /// </summary>
    bool ShutterSoundRequired() => false;

    /// <summary>The camera screen: <paramref name="taken"/> hears the picture's path and whether the torch was on.</summary>
    Control Camera(Action<string, bool> taken, Action back, Action choose, Action? result = null);

    /// <summary>Whether a control is the camera screen this platform made.</summary>
    bool IsCamera(object? content);

    /// <summary>Whether the camera is open now: an update never installs while it is (entry 288).</summary>
    bool CameraOpen { get; }

    /// <summary>Hands a file to the system's share sheet; a sentence where it could not, else null.</summary>
    string? ShareFile(string path, string mimeType, string title);

    /// <summary>Prints a PDF through the system's print dialog; a sentence where it could not, else null.</summary>
    string? PrintPdf(byte[] pdf, string name, PageSize paper);

    /// <summary>
    /// Request 73: a connection to a printer paired over classic Bluetooth's serial port, the first whose name holds
    /// <paramref name="nameHint"/>, or why there is none in words for the screen. An iPhone offers no classic Bluetooth to GroupLab, so a
    /// head without it keeps this default, which says so.
    /// </summary>
    Task<(GroupLab.Core.Printing.Labels.IPrinterLink? Link, string? Why)> OpenSerialPrinterAsync(string nameHint, CancellationToken token) =>
        Task.FromResult<(GroupLab.Core.Printing.Labels.IPrinterLink?, string?)>((null, "Printing straight to this printer needs classic Bluetooth, which this phone does not offer GroupLab. Use Share for a printer app instead."));

    /// <summary>
    /// Entry 386: a label printer over Bluetooth LE, such as the Phomemo M220, found paired or nearby, or why not in words for the screen. Only
    /// the Android head has it so far; this default says so.
    /// </summary>
    Task<(GroupLab.Core.Printing.Labels.IPrinterLink? Link, string? Why)> OpenLePrinterAsync(GroupLab.Core.Printing.Labels.PrinterProfile profile, CancellationToken token) =>
        Task.FromResult<(GroupLab.Core.Printing.Labels.IPrinterLink?, string?)>((null, "Printing straight to this label printer is not on this phone yet. Use Share for the printer's app instead."));

    /// <summary>Shares a PDF; a sentence where it could not, else null.</summary>
    string? SharePdf(byte[] pdf, string name);

    /// <summary>
    /// Entry 376 item B6: each page of a PDF drawn as a PNG <paramref name="width"/> pixels wide, so a report is seen inside GroupLab before
    /// it is shared; none where the phone cannot draw one, and the page then says so.
    /// </summary>
    IReadOnlyList<byte[]> PdfPages(byte[] pdf, int width) => [];

    /// <summary>Entry 376 item B6: saves a PDF on the phone where its files app finds it; a sentence saying where, or why it could not.</summary>
    string SavePdf(byte[] pdf, string name) => "Saving a PDF is not offered on this phone yet. Use Share and choose Save to Files.";

    /// <summary>
    /// Saves a picture into the device's own gallery, entry 280 section 2 (Share A, "Save to gallery"); a sentence where it could not, else
    /// null. A head that has no gallery yet keeps this default, which says so, so the screens build against every head.
    /// </summary>
    string? SaveToGallery(string path, string mimeType) => "Saving to the gallery is not available on this device yet; use Share instead.";

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 463: the sync folder, chosen through the system's own picker (Android's folder picker, a folder in Files
    /// on iPhone and iPad) and remembered across restarts; the name to show, or null where the person backed out or the phone has none.
    /// </summary>
    Task<string?> ChooseSyncFolder(TopLevel? top) => Task.FromResult<string?>(null);

    /// <summary>Runs <paramref name="work"/> on the chosen sync folder, with access opened and closed around it where the platform asks; default where none is chosen.</summary>
    T? WithSyncFolder<T>(Func<GroupLab.Core.Sync.ISyncFolder, T> work) => default;

    /// <summary>Forgets the chosen sync folder on this phone; nothing in it is touched.</summary>
    void ForgetSyncFolder()
    {
    }

    /// <summary>
    /// NOTES-FROM-PLANNING.md entry 292: opens the picker for <paramref name="source"/> and hands back the photographs chosen, unread, so
    /// the screens fetch each with a progress line that can be canceled. Android opens the system photo picker, or the apps that offer
    /// pictures by name; a head that has neither yet keeps this default, the system's file picker, so the screens build against every head.
    /// </summary>
    Task<IReadOnlyList<PhotoHandle>> PickPhotos(PhotoSource source, TopLevel? top) => PhotoIntake.FromFilePicker(top, several: false);

    /// <summary>
    /// Whether the phone has a connection to the internet now, so a photograph kept only in the cloud that could not be fetched is said to
    /// be for that reason (entry 292 section 1.4); null where the head cannot tell, which keeps this default.
    /// </summary>
    bool? Online => null;

    /// <summary>
    /// Whether the connection now is one the person does not pay for by the byte, Wi-Fi or a wired line (entry 347, as entry 343's rules for
    /// GroupLab Dev's update check); null where the head cannot tell, and then nothing is fetched in the background.
    /// </summary>
    bool? Unmetered => null;

    /// <summary>Whether the battery is low, or the phone is saving power; null where the head cannot tell (entry 347).</summary>
    bool? BatteryLow => null;

    /// <summary>Whether the phone's storage is low; null where the head cannot tell (entry 347).</summary>
    bool? StorageLow => null;

    /// <summary>How the phone says GroupLab's earlier runs ended, newest first (error report 99); empty where the phone does not say.</summary>
    IReadOnlyList<GroupLab.App.Diagnostics.RunEnd> RunEnds() => [];

    /// <summary>Copies a picture on the clipboard into <paramref name="folder"/> and returns its path, or null where there is none.</summary>
    Task<string?> PastePicture(string folder);

    /// <summary>The updater's card for Settings, About, in a build that has one (entry 288); null in every other.</summary>
    Control? UpdateCard();

    /// <summary>Whether this is the development build, which says so in Settings.</summary>
    bool IsDevBuild { get; }

    /// <summary>
    /// Whether Settings, About offers to keep every picture of a sitting (entry 291 section 7.5), and whether it is on until turned off. GroupLab
    /// Dev on Android keeps them unless turned off; the Play build never offers it. Entry 311 section 3 item 2: the iPhone and iPad application
    /// offers it too, off until turned on, and its kept pictures are in the Files app under On My iPad, GroupLab.
    /// </summary>
    (bool Offered, bool OnByDefault) KeepsSittings => (IsDevBuild, IsDevBuild);

    /// <summary>
    /// Opens a web address in the phone's browser (entries 299 and 309): what GroupLab sends, the phone's getting-started guide. By default
    /// through Avalonia's launcher, which both heads provide; a test phone records it instead.
    /// </summary>
    void OpenAddress(string address)
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.ISingleViewApplicationLifetime { MainView: { } view }
            && TopLevel.GetTopLevel(view) is { } top)
        {
            _ = top.Launcher.LaunchUriAsync(new Uri(address));
        }
    }
}
