namespace GroupLab.Core.Imaging;

/// <summary>
/// Suggestion 74 on Windows and Linux: what a HEIC's EXIF says that GroupLab reads (the camera, the lens, the focal length, the exposure),
/// carried into the JPEG made from it, as the Mac's conversion carries it. Its EXIF is found among the file's items and read by
/// <see cref="ImageMetadataReader"/>, which never follows the GPS block; and the JPEG gets a new EXIF block holding those fields alone, the
/// orientation 1 since its pixels are already upright, so no location and nothing else of the original goes with it.
/// </summary>
public static class HeicExif
{
    /// <summary>The fields GroupLab reads from the HEIC's EXIF; null where it has none or the file cannot be followed.</summary>
    public static ImageMetadata? Read(ReadOnlySpan<byte> heic)
    {
        if (Tiff(heic) is not { Length: > 8 } tiff)
        {
            return null;
        }

        // The block read as a JPEG holding it would be, which is the one form the reader knows.
        var wrapped = new List<byte> { 0xFF, 0xD8 };
        wrapped.AddRange(Segment(tiff));
        wrapped.AddRange([0xFF, 0xD9]);
        return ImageMetadataReader.Read(wrapped.ToArray());
    }

    /// <summary>The HEIC's EXIF block, from its TIFF header, or null: the item of type <c>Exif</c> in <c>iinf</c>, located by <c>iloc</c>.</summary>
    public static byte[]? Tiff(ReadOnlySpan<byte> f)
    {
        try
        {
            if (Box(f, 0, f.Length, "meta") is not { } meta)
            {
                return null;
            }

            int inside = meta.Start + 4;
            uint? exif = null;
            if (Box(f, inside, meta.End, "iinf") is { } iinf)
            {
                int version = f[iinf.Start];
                int at = iinf.Start + 4 + (version == 0 ? 2 : 4);
                while (at + 8 <= iinf.End)
                {
                    int size = (int)U32(f, at);
                    if (size < 8 || at + size > iinf.End)
                    {
                        break;
                    }

                    if (Name(f, at + 4) == "infe" && f[at + 8] >= 2)
                    {
                        int body = at + 12;
                        uint id = f[at + 8] == 2 ? U16(f, body) : U32(f, body);
                        int type = body + (f[at + 8] == 2 ? 2 : 4) + 2;
                        if (Name(f, type) == "Exif")
                        {
                            exif = id;
                            break;
                        }
                    }

                    at += size;
                }
            }

            if (exif is not { } want || Box(f, inside, meta.End, "iloc") is not { } iloc)
            {
                return null;
            }

            int v = f[iloc.Start];
            int p = iloc.Start + 4;
            int offsetSize = f[p] >> 4, lengthSize = f[p] & 15, baseSize = f[p + 1] >> 4, indexSize = v is 1 or 2 ? f[p + 1] & 15 : 0;
            p += 2;
            uint count = v < 2 ? U16(f, p) : U32(f, p);
            p += v < 2 ? 2 : 4;
            for (uint i = 0; i < count && p < iloc.End; i++)
            {
                uint id = v < 2 ? U16(f, p) : U32(f, p);
                p += v < 2 ? 2 : 4;
                int method = 0;
                if (v is 1 or 2)
                {
                    method = (int)(U16(f, p) & 15);
                    p += 2;
                }

                p += 2;
                long base_ = Sized(f, p, baseSize);
                p += baseSize;
                int extents = (int)U16(f, p);
                p += 2;
                var data = new List<byte>();
                for (int e = 0; e < extents; e++)
                {
                    p += indexSize;
                    long offset = Sized(f, p, offsetSize);
                    p += offsetSize;
                    long length = Sized(f, p, lengthSize);
                    p += lengthSize;
                    if (id == want && method == 0 && base_ + offset + length <= f.Length && length > 0)
                    {
                        data.AddRange(f.Slice((int)(base_ + offset), (int)length).ToArray());
                    }
                }

                if (id == want)
                {
                    // The item starts with the distance from its own fifth byte to the TIFF header.
                    if (data.Count < 12)
                    {
                        return null;
                    }

                    int start = 4 + (int)((data[0] << 24) | (data[1] << 16) | (data[2] << 8) | data[3]);
                    return start + 8 <= data.Count ? data.GetRange(start, data.Count - start).ToArray() : null;
                }
            }

            return null;
        }
        catch (Exception e) when (e is ArgumentOutOfRangeException or IndexOutOfRangeException or OverflowException)
        {
            return null;
        }
    }

    /// <summary>
    /// A new EXIF block for a JPEG made from a HEIC, as an APP1 segment: the camera, lens and exposure GroupLab reads, the size of the JPEG's
    /// own pixels, and orientation 1. Nothing else, so no location.
    /// </summary>
    public static byte[] Block(ImageMetadata? m, int width, int height)
    {
        var first = new List<Entry>();
        if (m?.CameraMake is { Length: > 0 } make)
        {
            first.Add(Ascii(0x010F, make));
        }

        if (m?.CameraModel is { Length: > 0 } model)
        {
            first.Add(Ascii(0x0110, model));
        }

        first.Add(Short(0x0112, 1));
        var exif = new List<Entry>();
        if (m?.ExposureTimeSeconds is > 0 and var exposure)
        {
            exif.Add(Rational(0x829A, exposure));
        }

        if (m?.FNumber is > 0 and var number)
        {
            exif.Add(Rational(0x829D, number));
        }

        if (m?.IsoSpeed is > 0 and <= ushort.MaxValue and var iso)
        {
            exif.Add(Short(0x8827, iso));
        }

        if (m?.FocalLengthMm is > 0 and var focal)
        {
            exif.Add(Rational(0x920A, focal));
        }

        exif.Add(Long(0xA002, width));
        exif.Add(Long(0xA003, height));
        if (m?.DigitalZoomRatio is > 0 and var zoom)
        {
            exif.Add(Rational(0xA404, zoom));
        }

        if (m?.FocalLength35mm is > 0 and <= ushort.MaxValue and var f35)
        {
            exif.Add(Short(0xA405, f35));
        }

        if (m?.LensModel is { Length: > 0 } lens)
        {
            exif.Add(Ascii(0xA434, lens));
        }

        // IFD0 at 8, with a pointer to the EXIF IFD that follows it and its own values.
        int firstSize = IfdSize(first.Count + 1, first);
        first.Add(new Entry(0x8769, 4, 1, BigEndian((uint)(8 + firstSize))));
        first.Sort((a, b) => a.Tag.CompareTo(b.Tag));
        var tiff = new List<byte> { (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8 };
        tiff.AddRange(Ifd(first, 8));
        tiff.AddRange(Ifd(exif, 8 + firstSize));
        return Segment(tiff.ToArray());
    }

    /// <summary>A JPEG with a new EXIF block put right after its start, where readers look first.</summary>
    public static byte[] Into(byte[] jpeg, byte[] block)
    {
        ArgumentNullException.ThrowIfNull(jpeg);
        ArgumentNullException.ThrowIfNull(block);
        var made = new byte[jpeg.Length + block.Length];
        jpeg.AsSpan(0, 2).CopyTo(made);
        block.CopyTo(made.AsSpan(2));
        jpeg.AsSpan(2).CopyTo(made.AsSpan(2 + block.Length));
        return made;
    }

    private sealed record Entry(ushort Tag, ushort Type, uint Count, byte[] Value);

    private static Entry Ascii(ushort tag, string text)
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes(text.Length > 200 ? text[..200] : text).Append((byte)0).ToArray();
        return new Entry(tag, 2, (uint)bytes.Length, bytes);
    }

    private static Entry Short(ushort tag, int value) => new(tag, 3, 1, [(byte)(value >> 8), (byte)value, 0, 0]);

    private static Entry Long(ushort tag, int value) => new(tag, 4, 1, BigEndian((uint)value));

    private static Entry Rational(ushort tag, double value)
    {
        uint denominator = value < 1 ? 1_000_000u : 10_000u;
        uint numerator = (uint)Math.Clamp(Math.Round(value * denominator), 0, uint.MaxValue);
        return new Entry(tag, 5, 1, [.. BigEndian(numerator), .. BigEndian(denominator)]);
    }

    private static int IfdSize(int entries, IEnumerable<Entry> values) =>
        2 + 12 * entries + 4 + values.Where(e => e.Value.Length > 4).Sum(e => e.Value.Length + (e.Value.Length & 1));

    private static byte[] Ifd(List<Entry> entries, int start)
    {
        var table = new List<byte> { (byte)(entries.Count >> 8), (byte)entries.Count };
        var data = new List<byte>();
        int dataAt = start + 2 + 12 * entries.Count + 4;
        foreach (var e in entries)
        {
            table.AddRange([(byte)(e.Tag >> 8), (byte)e.Tag, (byte)(e.Type >> 8), (byte)e.Type]);
            table.AddRange(BigEndian(e.Count));
            if (e.Value.Length <= 4)
            {
                table.AddRange(e.Value.Concat(new byte[4 - e.Value.Length]));
            }
            else
            {
                table.AddRange(BigEndian((uint)(dataAt + data.Count)));
                data.AddRange(e.Value);
                if ((e.Value.Length & 1) == 1)
                {
                    data.Add(0);
                }
            }
        }

        table.AddRange([0, 0, 0, 0]);
        table.AddRange(data);
        return [.. table];
    }

    private static byte[] Segment(byte[] tiff)
    {
        int length = 2 + 6 + tiff.Length;
        return [0xFF, 0xE1, (byte)(length >> 8), (byte)length, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0, .. tiff];
    }

    private static byte[] BigEndian(uint value) => [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];

    /// <summary>A box by name among those from <paramref name="from"/> to <paramref name="to"/>: where its contents start and end.</summary>
    internal static (int Start, int End)? Box(ReadOnlySpan<byte> f, int from, int to, string name)
    {
        int at = from;
        while (at + 8 <= to)
        {
            long size = U32(f, at);
            int header = 8;
            if (size == 1)
            {
                size = (long)((ulong)U32(f, at + 8) << 32 | U32(f, at + 12));
                header = 16;
            }
            else if (size == 0)
            {
                size = to - at;
            }

            if (size < header || at + size > to)
            {
                return null;
            }

            if (Name(f, at + 4) == name)
            {
                return (at + header, (int)(at + size));
            }

            at += (int)size;
        }

        return null;
    }

    private static string Name(ReadOnlySpan<byte> f, int at) => System.Text.Encoding.ASCII.GetString(f.Slice(at, 4));

    private static uint U32(ReadOnlySpan<byte> f, int at) => (uint)((f[at] << 24) | (f[at + 1] << 16) | (f[at + 2] << 8) | f[at + 3]);

    private static uint U16(ReadOnlySpan<byte> f, int at) => (uint)((f[at] << 8) | f[at + 1]);

    private static long Sized(ReadOnlySpan<byte> f, int at, int size) => size switch
    {
        0 => 0,
        4 => U32(f, at),
        8 => (long)((ulong)U32(f, at) << 32 | U32(f, at + 4)),
        _ => throw new ArgumentOutOfRangeException(nameof(size)),
    };
}
