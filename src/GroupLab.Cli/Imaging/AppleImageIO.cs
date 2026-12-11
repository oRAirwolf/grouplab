using System.Runtime.InteropServices;

namespace GroupLab.Cli.Imaging;

/// <summary>
/// Suggestion 74 (Alan's yes, 2026-12-10): a HEIC picture turned into a JPEG on a Mac by Apple's own ImageIO, the same conversion the
/// iPhone does before a photo is read (<c>PhotoFiles</c> in the iOS project), so everything after it is unchanged. It works in memory, with
/// no file written, which the Mac App Store's sandbox allows; the copy leaves out the GPS block, so no location travels with it, and keeps
/// everything else, the orientation included, as a JPEG from the phone would carry it. Only ever called on macOS.
/// </summary>
public static class AppleImageIO
{
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string ImageIO = "/System/Library/Frameworks/ImageIO.framework/ImageIO";
    private const uint Utf8 = 0x08000100;
    private const nint DoubleType = 13;

    /// <summary>The JPEG's quality, high enough that the holes' edges are the photo's own.</summary>
    private const double Quality = 0.95;

    /// <summary>The HEIC's first picture as JPEG bytes, or null where ImageIO could not read it.</summary>
    public static byte[]? ToJpeg(byte[] heic) => Convert(heic, "public.jpeg");

    /// <summary>A picture's first image written in another type ImageIO knows ("public.jpeg", "public.heic"), or null where it could not.</summary>
    public static byte[]? Convert(byte[] heic, string type)
    {
        ArgumentNullException.ThrowIfNull(heic);
        var made = new List<IntPtr>();
        IntPtr Kept(IntPtr cf)
        {
            if (cf != IntPtr.Zero)
            {
                made.Add(cf);
            }

            return cf;
        }

        try
        {
            IntPtr data = Kept(CFDataCreate(IntPtr.Zero, heic, heic.Length));
            IntPtr source = Kept(CGImageSourceCreateWithData(data, IntPtr.Zero));
            if (source == IntPtr.Zero || CGImageSourceGetCount(source) < 1)
            {
                return null;
            }

            IntPtr output = Kept(CFDataCreateMutable(IntPtr.Zero, 0));
            IntPtr jpeg = Kept(CFStringCreateWithCString(IntPtr.Zero, type, Utf8));
            IntPtr destination = Kept(CGImageDestinationCreateWithData(output, jpeg, 1, IntPtr.Zero));
            if (destination == IntPtr.Zero)
            {
                return null;
            }

            // The GPS block taken out (kCFNull deletes a property), and the quality.
            double quality = Quality;
            IntPtr qualityNumber = Kept(CFNumberCreate(IntPtr.Zero, DoubleType, ref quality));
            IntPtr[] keys = [Constant(ImageIO, "kCGImagePropertyGPSDictionary"), Constant(ImageIO, "kCGImageDestinationLossyCompressionQuality")];
            IntPtr[] values = [Constant(CoreFoundation, "kCFNull"), qualityNumber];
            IntPtr properties = Kept(CFDictionaryCreate(IntPtr.Zero, keys, values, keys.Length,
                Address(CoreFoundation, "kCFTypeDictionaryKeyCallBacks"), Address(CoreFoundation, "kCFTypeDictionaryValueCallBacks")));
            CGImageDestinationAddImageFromSource(destination, source, 0, properties);
            if (!CGImageDestinationFinalize(destination))
            {
                return null;
            }

            int length = checked((int)CFDataGetLength(output));
            var bytes = new byte[length];
            Marshal.Copy(CFDataGetBytePtr(output), bytes, 0, length);
            return bytes;
        }
        finally
        {
            foreach (var cf in made)
            {
                CFRelease(cf);
            }
        }
    }

    /// <summary>A framework's exported constant, a reference held in a variable.</summary>
    private static IntPtr Constant(string library, string name) => Marshal.ReadIntPtr(Address(library, name));

    /// <summary>The address of a framework's exported variable or structure.</summary>
    private static IntPtr Address(string library, string name) => NativeLibrary.GetExport(NativeLibrary.Load(library), name);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFDataCreate(IntPtr allocator, byte[] bytes, nint length);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFDataCreateMutable(IntPtr allocator, nint capacity);

    [DllImport(CoreFoundation)]
    private static extern nint CFDataGetLength(IntPtr data);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFDataGetBytePtr(IntPtr data);

    [DllImport(CoreFoundation, CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string text, uint encoding);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFNumberCreate(IntPtr allocator, nint type, ref double value);

    [DllImport(CoreFoundation)]
    private static extern IntPtr CFDictionaryCreate(IntPtr allocator, IntPtr[] keys, IntPtr[] values, nint count, IntPtr keyCallBacks, IntPtr valueCallBacks);

    [DllImport(CoreFoundation)]
    private static extern void CFRelease(IntPtr cf);

    [DllImport(ImageIO)]
    private static extern IntPtr CGImageSourceCreateWithData(IntPtr data, IntPtr options);

    [DllImport(ImageIO)]
    private static extern nint CGImageSourceGetCount(IntPtr source);

    [DllImport(ImageIO)]
    private static extern IntPtr CGImageDestinationCreateWithData(IntPtr data, IntPtr type, nint count, IntPtr options);

    [DllImport(ImageIO)]
    private static extern void CGImageDestinationAddImageFromSource(IntPtr destination, IntPtr source, nint index, IntPtr properties);

    [DllImport(ImageIO)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool CGImageDestinationFinalize(IntPtr destination);
}
