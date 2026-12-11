using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using OpenCvSharp;

namespace GroupLab.Cli.Imaging;

/// <summary>
/// Suggestion 74 on Windows (Alan, 2026-12-11): a HEIC picture read by Windows' own codecs through the Windows Imaging Component, which
/// can once Microsoft's HEIF Image Extensions and HEVC Video Extensions are installed from the Store. GroupLab bundles no HEVC decoder and
/// installs nothing. The picture is decoded in memory, turned upright, and handed on as a JPEG carrying only the camera fields GroupLab
/// reads (<see cref="HeicJpeg"/>), so no location travels with it; a new imaging factory each time, so extensions installed while GroupLab is open are found without a restart where
/// Windows allows it. Only ever called on Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public static class WindowsHeif
{
    private static readonly Guid ImagingFactory = new("cacaf262-9370-4615-a13b-9f5539da4c0a");
    private static readonly Guid Bgr24 = new("6fddc324-4e03-4bfe-b185-3d77768dc90c");
    private static readonly Guid Bgra32 = new("6fddc324-4e03-4bfe-b185-3d77768dc90f");
    private static readonly Guid Grey8 = new("6fddc324-4e03-4bfe-b185-3d77768dc908");
    private static readonly Guid HeifContainer = new("e1e62521-6787-405b-a339-500715b5763f");

    /// <summary>The HEIC's picture, upright, as JPEG bytes with no metadata; null where Windows cannot read it.</summary>
    public static byte[]? ToJpeg(byte[] heic)
    {
        using var upright = Decode(heic);
        return upright is null ? null : HeicJpeg.From(upright, heic);
    }

    /// <summary>The HEIC's picture as Windows reads it, upright; null where Windows cannot read it (no extensions, or a damaged file).</summary>
    public static Mat? Decode(byte[] heic)
    {
        ArgumentNullException.ThrowIfNull(heic);
        var handle = GCHandle.Alloc(heic, GCHandleType.Pinned);
        var made = new List<object>();
        T Kept<T>(T com)
            where T : class
        {
            made.Add(com);
            return com;
        }

        try
        {
            var factory = Kept((IWICImagingFactory)Activator.CreateInstance(Type.GetTypeFromCLSID(ImagingFactory, throwOnError: true)!)!);
            if (Stopped("stream", factory.CreateStream(out var stream)))
            {
                return null;
            }

            Kept(stream);
            if (Stopped("memory", stream.InitializeFromMemory(handle.AddrOfPinnedObject(), (uint)heic.Length))
                || Stopped("decoder", factory.CreateDecoderFromStream(stream, IntPtr.Zero, 0 /* on demand */, out var decoder)))
            {
                return null;
            }

            Kept(decoder);
            if (Stopped("frame", decoder.GetFrame(0, out var frame)))
            {
                return null;
            }

            Kept(frame);
            // Colour as BGR; where the converter will not give that (a monochrome HEIC), BGRA, then grey, each turned into BGR here.
            Mat? raw = null;
            uint width = 0, height = 0;
            foreach (var (format, type, toBgr) in new[] { (Bgr24, MatType.CV_8UC3, (ColorConversionCodes?)null), (Bgra32, MatType.CV_8UC4, ColorConversionCodes.BGRA2BGR), (Grey8, MatType.CV_8UC1, ColorConversionCodes.GRAY2BGR) })
            {
                if (Stopped("converter", factory.CreateFormatConverter(out var converter)))
                {
                    return null;
                }

                Kept(converter);
                var wanted = format;
                if (Stopped("convert", converter.Initialize(frame, ref wanted, 0, IntPtr.Zero, 0, 0)) || Stopped("size", converter.GetSize(out width, out height))
                    || width == 0 || height == 0 || (long)width * height > ImageLoader.MostPixels)
                {
                    continue;
                }

                var read = new Mat((int)height, (int)width, type);
                uint stride = (uint)read.Step();
                if (Stopped("pixels", converter.CopyPixels(IntPtr.Zero, stride, checked(stride * height), read.Data)))
                {
                    read.Dispose();
                    continue;
                }

                if (toBgr is { } code)
                {
                    raw = new Mat();
                    Cv2.CvtColor(read, raw, code);
                    read.Dispose();
                }
                else
                {
                    raw = read;
                }

                break;
            }

            if (raw is null)
            {
                return null;
            }

            Failure = null;

            int? orientation = Orientation(frame);
            // An iPhone's photo carries its turn in the file's own boxes as well as in its orientation; where Windows has already turned
            // the picture by them (its size is the declared size turned), the orientation is not applied a second time.
            var boxes = GroupLab.Core.Imaging.HeicPictures.Transforms(heic);
            bool alreadyTurned = boxes.Quarters % 2 == 1 && boxes.Width > 0 && width == boxes.Height && height == boxes.Width && boxes.Width != boxes.Height;
            if (orientation is null or 1 || alreadyTurned)
            {
                return raw;
            }

            var upright = UprightMat.Apply(raw, orientation);
            raw.Dispose();
            return upright;
        }
        catch (Exception e) when (e is COMException or InvalidCastException or ArgumentException or OverflowException)
        {
            Failure = e.GetType().Name;
            return null;
        }
        finally
        {
            handle.Free();
            foreach (var com in Enumerable.Reverse(made))
            {
                Marshal.ReleaseComObject(com);
            }
        }
    }

    /// <summary>
    /// Whether Windows can read an iPhone's HEIC now: a HEIF decoder among its imaging codecs (HEIF Image Extensions) and an HEVC decoder
    /// among its video decoders (HEVC Video Extensions), both asked afresh, so extensions installed while GroupLab is open are seen.
    /// </summary>
    public static bool CanRead()
    {
        object? factory = null;
        try
        {
            factory = Activator.CreateInstance(Type.GetTypeFromCLSID(ImagingFactory, throwOnError: true)!);
            var container = HeifContainer;
            if (((IWICImagingFactory)factory!).CreateDecoder(ref container, IntPtr.Zero, out var decoder) != 0 || decoder is null)
            {
                return false;
            }

            Marshal.ReleaseComObject(decoder);
            return HevcDecoders() > 0;
        }
        catch (Exception e) when (e is COMException or InvalidCastException or DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
        finally
        {
            if (factory is not null)
            {
                Marshal.ReleaseComObject(factory);
            }
        }
    }

    /// <summary>How many HEVC video decoders Media Foundation lists, the Store's included.</summary>
    private static int HevcDecoders()
    {
        var input = new TypeInfo { Major = new Guid("73646976-0000-0010-8000-00aa00389b71"), Sub = new Guid("43564548-0000-0010-8000-00aa00389b71") };
        // Synchronous, asynchronous and hardware decoders, the field of use and local ones, sorted, and those installed from the Store.
        const uint All = 0x3F | 0x400;
        if (MFTEnumEx(new Guid("d6c02d4b-6833-45b4-971a-05a4b04bab91"), All, ref input, IntPtr.Zero, out IntPtr list, out uint count) != 0 || list == IntPtr.Zero)
        {
            return 0;
        }

        for (int i = 0; i < count; i++)
        {
            Marshal.Release(Marshal.ReadIntPtr(list, i * IntPtr.Size));
        }

        Marshal.FreeCoTaskMem(list);
        return (int)count;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TypeInfo
    {
        public Guid Major;
        public Guid Sub;
    }

    [DllImport("mfplat.dll")]
    private static extern int MFTEnumEx(Guid category, uint flags, ref TypeInfo input, IntPtr output, out IntPtr activates, out uint count);

    /// <summary>The picture's orientation as Windows reports it (the HEIF file's own turn, or its EXIF orientation), 1 to 8; null where none.</summary>
    private static int? Orientation(IWICBitmapFrameDecode frame)
    {
        if (frame.GetMetadataQueryReader(out var reader) != 0 || reader is null)
        {
            return null;
        }

        var value = Marshal.AllocCoTaskMem(24);
        try
        {
            for (int i = 0; i < 24; i++)
            {
                Marshal.WriteByte(value, i, 0);
            }

            if (reader.GetMetadataByName("System.Photo.Orientation", value) != 0)
            {
                return null;
            }

            // A PROPVARIANT: its type, then the value eight bytes in; the orientation is VT_UI2.
            const ushort UnsignedShort = 18;
            int read = Marshal.ReadInt16(value) == UnsignedShort ? (ushort)Marshal.ReadInt16(value, 8) : 0;
            PropVariantClear(value);
            return read is >= 1 and <= 8 ? read : null;
        }
        finally
        {
            Marshal.FreeCoTaskMem(value);
            Marshal.ReleaseComObject(reader);
        }
    }

    /// <summary>Where the last read stopped and with what code, for GroupLab's own log; null after a read that worked.</summary>
    public static string? Failure { get; private set; }

    private static bool Stopped(string step, int result)
    {
        if (result != 0)
        {
            Failure = $"{step} {result:X8}";
        }

        return result != 0;
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(IntPtr value);

    // The COM interfaces, each method in its place in the table; the ones GroupLab never calls are kept as placeholders so the rest line up.
    [ComImport, Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWICImagingFactory
    {
        [PreserveSig] int CreateDecoderFromFilename();
        [PreserveSig] int CreateDecoderFromStream(IWICStream stream, IntPtr vendor, int options, out IWICBitmapDecoder decoder);
        [PreserveSig] int CreateDecoderFromFileHandle();
        [PreserveSig] int CreateComponentInfo();
        [PreserveSig] int CreateDecoder(ref Guid container, IntPtr vendor, out IWICBitmapDecoder decoder);
        [PreserveSig] int CreateEncoder();
        [PreserveSig] int CreatePalette();
        [PreserveSig] int CreateFormatConverter(out IWICFormatConverter converter);
        [PreserveSig] int CreateBitmapScaler();
        [PreserveSig] int CreateBitmapClipper();
        [PreserveSig] int CreateBitmapFlipRotator();
        [PreserveSig] int CreateStream(out IWICStream stream);
    }

    [ComImport, Guid("135ff860-22b7-4ddf-b0f6-218f4f299a43"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWICStream
    {
        [PreserveSig] int Read();
        [PreserveSig] int Write();
        [PreserveSig] int Seek(long move, int origin, out ulong position);
        [PreserveSig] int SetSize();
        [PreserveSig] int CopyTo();
        [PreserveSig] int Commit();
        [PreserveSig] int Revert();
        [PreserveSig] int LockRegion();
        [PreserveSig] int UnlockRegion();
        [PreserveSig] int Stat();
        [PreserveSig] int Clone();
        [PreserveSig] int InitializeFromIStream();
        [PreserveSig] int InitializeFromFilename();
        [PreserveSig] int InitializeFromMemory(IntPtr buffer, uint size);
    }

    [ComImport, Guid("9edde9e7-8dee-47ea-99df-e6faf2ed44bf"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWICBitmapDecoder
    {
        [PreserveSig] int QueryCapability();
        [PreserveSig] int Initialize();
        [PreserveSig] int GetContainerFormat();
        [PreserveSig] int GetDecoderInfo();
        [PreserveSig] int CopyPalette();
        [PreserveSig] int GetMetadataQueryReader();
        [PreserveSig] int GetPreview();
        [PreserveSig] int GetColorContexts();
        [PreserveSig] int GetThumbnail();
        [PreserveSig] int GetFrameCount(out uint count);
        [PreserveSig] int GetFrame(uint index, out IWICBitmapFrameDecode frame);
    }

    [ComImport, Guid("3b16811b-6a43-4ec9-a813-3d930c13b940"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWICBitmapFrameDecode
    {
        [PreserveSig] int GetSize(out uint width, out uint height);
        [PreserveSig] int GetPixelFormat(out Guid format);
        [PreserveSig] int GetResolution(out double x, out double y);
        [PreserveSig] int CopyPalette(IntPtr palette);
        [PreserveSig] int CopyPixels(IntPtr rect, uint stride, uint size, IntPtr buffer);
        [PreserveSig] int GetMetadataQueryReader(out IWICMetadataQueryReader reader);
    }

    [ComImport, Guid("00000301-a8f2-4877-ba0a-fd2b6645fb94"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWICFormatConverter
    {
        [PreserveSig] int GetSize(out uint width, out uint height);
        [PreserveSig] int GetPixelFormat(out Guid format);
        [PreserveSig] int GetResolution(out double x, out double y);
        [PreserveSig] int CopyPalette(IntPtr palette);
        [PreserveSig] int CopyPixels(IntPtr rect, uint stride, uint size, IntPtr buffer);
        [PreserveSig] int Initialize(IWICBitmapFrameDecode source, ref Guid format, int dither, IntPtr palette, double alpha, int paletteType);
    }

    [ComImport, Guid("30989668-e1c9-4597-b395-458eedb808df"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWICMetadataQueryReader
    {
        [PreserveSig] int GetContainerFormat();
        [PreserveSig] int GetLocation();
        [PreserveSig] int GetMetadataByName([MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr value);
    }
}
