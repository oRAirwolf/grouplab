using System.Runtime.InteropServices;
using OpenCvSharp;

namespace GroupLab.Cli.Imaging;

/// <summary>
/// Suggestion 74 on Linux (Alan, 2026-12-11): a HEIC picture read by the system's own libheif, loaded when it is first needed and never
/// bundled, so GroupLab carries no HEVC decoder of its own. libheif turns the picture by the file's own boxes as it decodes; a picture
/// whose turn is only in its EXIF orientation is turned by that. Where libheif is missing, or present without an HEVC decoder (Fedora's own
/// build), the picture cannot be read here and the words say what to install (<see cref="GroupLab.Core.Imaging.HeicPictures.ForLinux"/>).
/// </summary>
public static class LinuxHeif
{
    private static readonly string[] Names = ["libheif.so.1", "libheif.so"];

    /// <summary>The HEIC's picture, upright, as JPEG bytes carrying only the camera fields GroupLab reads; null where it cannot be read here.</summary>
    public static byte[]? ToJpeg(byte[] heic)
    {
        using var upright = Decode(heic);
        return upright is null ? null : HeicJpeg.From(upright, heic);
    }

    /// <summary>Whether libheif can be loaded on this computer at all; it may still have no HEVC decoder.</summary>
    public static bool Present => Library() != IntPtr.Zero;

    /// <summary>Whether this computer's libheif can read an iPhone's HEIC: loaded, and with a decoder for HEVC among its plugins.</summary>
    public static bool CanRead()
    {
        IntPtr lib = Library();
        if (lib == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            const int Hevc = 1;
            return Get<HaveDecoder>(lib, "heif_have_decoder_for_format")(Hevc) != 0;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>The HEIC's picture as libheif reads it, upright; null where libheif is missing, has no HEVC decoder, or the file is damaged.</summary>
    public static Mat? Decode(byte[] heic)
    {
        ArgumentNullException.ThrowIfNull(heic);
        IntPtr lib = Library();
        if (lib == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var alloc = Get<ContextAlloc>(lib, "heif_context_alloc");
            var free = Get<ContextFree>(lib, "heif_context_free");
            var read = Get<ReadFromMemory>(lib, "heif_context_read_from_memory_without_copy");
            var primary = Get<PrimaryHandle>(lib, "heif_context_get_primary_image_handle");
            var releaseHandle = Get<Release>(lib, "heif_image_handle_release");
            var decode = Get<DecodeImage>(lib, "heif_decode_image");
            var releaseImage = Get<Release>(lib, "heif_image_release");
            var plane = Get<PlaneReadonly>(lib, "heif_image_get_plane_readonly");
            var widthOf = Get<Dimension>(lib, "heif_image_get_width");
            var heightOf = Get<Dimension>(lib, "heif_image_get_height");
            IntPtr context = alloc();
            if (context == IntPtr.Zero)
            {
                return null;
            }

            var pinned = GCHandle.Alloc(heic, GCHandleType.Pinned);
            IntPtr handle = IntPtr.Zero, image = IntPtr.Zero;
            try
            {
                if (read(context, pinned.AddrOfPinnedObject(), (nuint)heic.Length, IntPtr.Zero).Code != 0
                    || primary(context, out handle).Code != 0
                    || decode(handle, out image, ColourspaceRgb, ChromaInterleavedRgb, IntPtr.Zero).Code != 0)
                {
                    return null;
                }

                int width = widthOf(image, ChannelInterleaved), height = heightOf(image, ChannelInterleaved);
                IntPtr pixels = plane(image, ChannelInterleaved, out int stride);
                if (pixels == IntPtr.Zero || width <= 0 || height <= 0 || (long)width * height > ImageLoader.MostPixels)
                {
                    return null;
                }

                using var rgb = Mat.FromPixelData(height, width, MatType.CV_8UC3, pixels, stride);
                var bgr = new Mat();
                Cv2.CvtColor(rgb, bgr, ColorConversionCodes.RGB2BGR);
                // libheif has turned it by the file's own boxes; a photo whose turn is in its EXIF alone is turned by that here.
                if (GroupLab.Core.Imaging.HeicPictures.Transforms(heic) is { Quarters: 0, Mirror: null }
                    && GroupLab.Core.Imaging.HeicExif.Read(heic)?.Orientation is > 1 and <= 8 and var orientation)
                {
                    var upright = UprightMat.Apply(bgr, orientation);
                    bgr.Dispose();
                    return upright;
                }

                return bgr;
            }
            finally
            {
                if (image != IntPtr.Zero)
                {
                    releaseImage(image);
                }

                if (handle != IntPtr.Zero)
                {
                    releaseHandle(handle);
                }

                free(context);
                pinned.Free();
            }
        }
        catch (Exception e) when (e is EntryPointNotFoundException or MarshalDirectiveException or OpenCVException)
        {
            return null;
        }
    }

    private static IntPtr loaded;
    private static readonly Lock Gate = new();

    /// <summary>libheif, loaded once; a library installed after a failed try is looked for again on the next.</summary>
    private static IntPtr Library()
    {
        if (!OperatingSystem.IsLinux() || Forced)
        {
            return IntPtr.Zero;
        }

        lock (Gate)
        {
            if (loaded != IntPtr.Zero)
            {
                return loaded;
            }

            foreach (string name in Names)
            {
                if (NativeLibrary.TryLoad(name, out loaded))
                {
                    break;
                }
            }

            // From libheif 1.13 its decoders are plugins, loaded by heif_init; an older libheif has them built in and no heif_init.
            if (loaded != IntPtr.Zero && NativeLibrary.TryGetExport(loaded, "heif_init", out IntPtr init))
            {
                Marshal.GetDelegateForFunctionPointer<Init>(init)(IntPtr.Zero);
            }

            return loaded;
        }
    }

    /// <summary>For the tests: behave as a computer without libheif.</summary>
    internal static bool Forced { get; set; }

    private static T Get<T>(IntPtr lib, string name)
        where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, name));

    private const int ColourspaceRgb = 1;
    private const int ChromaInterleavedRgb = 10;
    private const int ChannelInterleaved = 10;

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct HeifError
    {
        public readonly int Code;
        public readonly int Subcode;
        public readonly IntPtr Message;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate HeifError Init(IntPtr parameters);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr ContextAlloc();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ContextFree(IntPtr context);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate HeifError ReadFromMemory(IntPtr context, IntPtr memory, nuint size, IntPtr options);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate HeifError PrimaryHandle(IntPtr context, out IntPtr handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate HeifError DecodeImage(IntPtr handle, out IntPtr image, int colourspace, int chroma, IntPtr options);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void Release(IntPtr thing);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr PlaneReadonly(IntPtr image, int channel, out int stride);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Dimension(IntPtr image, int channel);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int HaveDecoder(int format);
}

/// <summary>
/// Suggestion 74 on Windows and Linux: an upright picture decoded from a HEIC, as a JPEG at quality 95 with a new EXIF block holding only the
/// camera fields GroupLab reads and orientation 1 (<see cref="GroupLab.Core.Imaging.HeicExif"/>), so no location travels with it, as the
/// Mac's conversion leaves it out.
/// </summary>
public static class HeicJpeg
{
    public static byte[] From(Mat upright, byte[] heic)
    {
        ArgumentNullException.ThrowIfNull(upright);
        byte[] jpeg = upright.ImEncode(".jpg", new ImageEncodingParam(ImwriteFlags.JpegQuality, 95));
        var block = GroupLab.Core.Imaging.HeicExif.Block(GroupLab.Core.Imaging.HeicExif.Read(heic), upright.Width, upright.Height);
        return GroupLab.Core.Imaging.HeicExif.Into(jpeg, block);
    }
}
