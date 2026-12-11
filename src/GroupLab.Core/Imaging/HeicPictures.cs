namespace GroupLab.Core.Imaging;

/// <summary>
/// Suggestion 74 (Alan's yes, 2026-12-10): HEIC, the iPhone's own photo format, on the computer. A Mac reads it through Apple's own
/// ImageIO, as the iPhone does; Windows comes second, through the system's extensions where they are installed; until then a HEIC opened
/// on Windows or Linux says plainly how to send a JPEG instead. A HEIC file is known by its bytes, not its name.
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

    /// <summary>The heading where a HEIC cannot be read on this computer.</summary>
    public const string Heading = "GroupLab cannot read HEIC pictures on this computer yet";

    /// <summary>What to do instead, in the words a person reads where a HEIC cannot be read.</summary>
    public const string Refusal = "This picture is in HEIC, the iPhone's own photo format, which GroupLab reads on a Mac and on the phone but not "
        + "yet on this computer. Read it with GroupLab on the phone, or send it as a JPEG instead: on the iPhone, Settings, Camera, Formats, "
        + "Most Compatible takes JPEG photos from now on, and on a Mac, Preview's File, Export saves a copy of one already taken as a JPEG.";
}
