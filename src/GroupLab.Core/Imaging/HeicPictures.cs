namespace GroupLab.Core.Imaging;

/// <summary>
/// Suggestion 74 (Alan's yes, 2026-12-10, and his word of 2026-12-11 to finish it): HEIC, the iPhone's own photo format, on the computer.
/// A Mac reads it through Apple's own ImageIO, as the iPhone does; Windows through its own codecs once Microsoft's HEIF Image Extensions
/// and HEVC Video Extensions are installed; Linux through the system's libheif, loaded when it is needed and never bundled. Where it
/// cannot be read, the words say what to install and how to send a JPEG instead (<see cref="HeicHelp"/>). A HEIC file is known by its
/// bytes, not its name.
/// </summary>
public static class HeicPictures
{
    /// <summary>The HEIF brands a phone's photo carries in its <c>ftyp</c> box: HEIC itself, its sequences, and the general image brand.</summary>
    private static readonly string[] Brands = ["heic", "heix", "heim", "heis", "hevc", "hevx", "hevm", "hevs", "mif1", "msf1"];

    /// <summary>Whether these are the bytes of a HEIC or HEIF picture: an ISO media file whose <c>ftyp</c> box names a HEIF brand.</summary>
    public static bool IsHeic(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 12 || bytes[4] != 'f' || bytes[5] != 't' || bytes[6] != 'y' || bytes[7] != 'p')
        {
            return false;
        }

        // The box's size, then the major brand, a minor version, and the compatible brands to the end of the box.
        int size = (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];
        int end = Math.Min(size >= 16 ? size : 16, bytes.Length);
        for (int at = 8; at + 4 <= end; at += at == 8 ? 8 : 4)
        {
            string brand = System.Text.Encoding.ASCII.GetString(bytes.Slice(at, 4));
            if (Brands.Contains(brand, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a file's name says HEIC or HEIF, for the pickers and for what a drop takes.</summary>
    public static bool Named(string path) =>
        Path.GetExtension(path) is { } e && (e.Equals(".heic", StringComparison.OrdinalIgnoreCase) || e.Equals(".heif", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The turn and mirror a HEIF file's own boxes ask for (<c>irot</c>, quarter turns anticlockwise, and <c>imir</c>), and the largest
    /// image size it declares (<c>ispe</c>), which is the photo's own, before any turn. An iPhone's photo carries the turn here; a photo
    /// with no <c>irot</c> or <c>imir</c> relies on its EXIF orientation instead. Read from the boxes alone, never the metadata.
    /// </summary>
    public static (int Quarters, int? Mirror, int Width, int Height) Transforms(ReadOnlySpan<byte> bytes)
    {
        int quarters = 0, width = 0, height = 0;
        int? mirror = null;
        bool turned = false;
        // Only inside the file's meta box, wherever it is, so the picture's own data is never taken for a box.
        if (HeicExif.Box(bytes, 0, bytes.Length, "meta") is not { } meta)
        {
            return (0, null, 0, 0);
        }

        int limit = meta.End;
        for (int at = meta.Start + 4; at + 8 <= limit; at++)
        {
            if (bytes[at] == 'i' && bytes[at + 1] == 'r' && bytes[at + 2] == 'o' && bytes[at + 3] == 't' && !turned && Size(bytes, at) == 9)
            {
                quarters = bytes[at + 4] & 3;
                turned = true;
            }
            else if (bytes[at] == 'i' && bytes[at + 1] == 'm' && bytes[at + 2] == 'i' && bytes[at + 3] == 'r' && mirror is null && Size(bytes, at) == 9)
            {
                mirror = bytes[at + 4] & 1;
            }
            else if (bytes[at] == 'i' && bytes[at + 1] == 's' && bytes[at + 2] == 'p' && bytes[at + 3] == 'e' && Size(bytes, at) == 20 && at + 16 <= limit)
            {
                // A full box: version and flags, then the width and height.
                int w = Big(bytes, at + 8), h = Big(bytes, at + 12);
                if ((long)w * h > (long)width * height)
                {
                    (width, height) = (w, h);
                }
            }
        }

        return (quarters, mirror, width, height);
    }

    private static int Size(ReadOnlySpan<byte> bytes, int name) => Big(bytes, name - 4);

    private static int Big(ReadOnlySpan<byte> bytes, int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];

    /// <summary>The heading where a HEIC cannot be read on this computer and nothing can be installed to read it.</summary>
    public const string Heading = "GroupLab cannot read HEIC pictures on this computer yet";

    /// <summary>How to send a JPEG instead, said wherever a HEIC cannot be read.</summary>
    public const string AsJpeg = "Or send it as a JPEG instead: on the iPhone, Settings, Camera, Formats, Most Compatible takes JPEG photos from now on, "
        + "and on a Mac, Preview's File, Export saves a copy of one already taken as a JPEG.";

    /// <summary>What to do instead, where nothing on this computer can be installed to read it.</summary>
    public const string Refusal = "This picture is in HEIC, the iPhone's own photo format, which GroupLab reads on a Mac, on Windows and Linux with "
        + "their own HEIC support, and on the phone. Read it with GroupLab on the phone. " + AsJpeg;

    /// <summary>The Microsoft Store's page for HEIF Image Extensions, which is free.</summary>
    public const string HeifStorePage = "ms-windows-store://pdp/?ProductId=9PMMSR1CGPWG";

    /// <summary>The Microsoft Store's page for HEVC Video Extensions, which may cost a small amount.</summary>
    public const string HevcStorePage = "ms-windows-store://pdp/?ProductId=9NMZLZ57R3T7";

    public const string GetExtensions = "Get the extensions";

    public const string TryAgain = "Try again";

    public const string CopyCommand = "Copy the command";

    /// <summary>
    /// Windows without the extensions: GroupLab never installs anything itself; the person installs them from the Store, and Try again
    /// reads the picture once they are in.
    /// </summary>
    public static HeicHelp ForWindows() => new(
        "Windows needs two extensions from Microsoft to read HEIC photos",
        "This picture is in HEIC, the iPhone's own photo format. Windows reads it once Microsoft's HEIF Image Extensions and HEVC Video "
        + "Extensions are installed. Get the extensions opens each one's page in the Microsoft Store, where you install them yourself; HEIF "
        + "Image Extensions is free, and HEVC Video Extensions may cost a small amount. Once both are in, Try again reads the picture; if it "
        + "still cannot, close GroupLab and open it again. " + AsJpeg,
        null,
        [("HEIF Image Extensions", HeifStorePage), ("HEVC Video Extensions", HevcStorePage)]);

    /// <summary>
    /// Linux without libheif, or with a libheif that cannot decode HEVC (Fedora's own): the install command for this distribution, read
    /// from <c>/etc/os-release</c>, or for each of the three where it is none of them.
    /// </summary>
    public static HeicHelp ForLinux(string? osRelease)
    {
        var (name, command, note) = LinuxInstall(osRelease);
        return new(
            "Linux needs libheif to read HEIC photos",
            "This picture is in HEIC, the iPhone's own photo format. GroupLab reads it through libheif, the system's own HEIC library, which "
            + "this computer does not have with HEVC support. " + (name is null ? "The command for each distribution is below" : $"On {name}, the command that installs it is below")
            + ", and Copy the command puts it on the clipboard to paste into a terminal. " + (note is null ? "" : note + " ")
            + "Then Try again reads the picture. " + AsJpeg,
            command,
            []);
    }

    /// <summary>The distribution's name, the command that installs libheif with HEVC there, and anything it needs first; all three where unknown.</summary>
    public static (string? Name, string Command, string? Note) LinuxInstall(string? osRelease)
    {
        var fields = (osRelease ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Split('=', 2))
            .Where(p => p.Length == 2)
            .GroupBy(p => p[0].Trim(), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First()[1].Trim().Trim('"').ToLowerInvariant(), StringComparer.Ordinal);
        string id = fields.GetValueOrDefault("ID") ?? "";
        string like = fields.GetValueOrDefault("ID_LIKE") ?? "";
        bool Is(string what) => id == what || like.Split(' ').Contains(what, StringComparer.Ordinal);
        const string Fedora = "sudo dnf install libheif-freeworld";
        const string FedoraNote = "On Fedora, libheif-freeworld comes from RPM Fusion, which has to be enabled first, since Fedora's own libheif cannot read iPhone photos.";
        const string Arch = "sudo pacman -S libheif";
        if (Is("debian") || Is("ubuntu"))
        {
            // From Ubuntu 24.04 and Debian 13 the HEVC decoder is a package of its own; before them it came with libheif1.
            string codename = fields.GetValueOrDefault("UBUNTU_CODENAME") ?? fields.GetValueOrDefault("VERSION_CODENAME") ?? "";
            bool older = codename is "focal" or "jammy" or "kinetic" or "lunar" or "mantic" or "buster" or "bullseye" or "bookworm";
            return (Is("ubuntu") ? "Ubuntu" : "Debian", older ? "sudo apt install libheif1" : "sudo apt install libheif1 libheif-plugin-libde265", null);
        }

        if (Is("fedora") || Is("rhel"))
        {
            return ("Fedora", Fedora, FedoraNote);
        }

        if (Is("arch"))
        {
            return ("Arch", Arch, null);
        }

        return (null, $"Debian and Ubuntu: sudo apt install libheif1 libheif-plugin-libde265{Environment.NewLine}Fedora: {Fedora}{Environment.NewLine}Arch: {Arch}", FedoraNote);
    }
}

/// <summary>
/// Suggestion 74: what a person reads where a HEIC cannot be read on this computer: a heading, the words, a command to install with (Linux),
/// and the Store pages to open (Windows). GroupLab never installs anything itself.
/// </summary>
public sealed record HeicHelp(string Heading, string Says, string? Command, IReadOnlyList<(string Name, string Address)> StorePages);
