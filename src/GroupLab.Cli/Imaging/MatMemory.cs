using System.Runtime.InteropServices;
using OpenCvSharp;

namespace GroupLab.Cli.Imaging;

/// <summary>
/// A Mat's numbers read and written as copies of its memory, never through OpenCvSharp's generic accessors (question 121, Alan's queue of
/// 2026-12-14, item 3). On the iPhone and iPad OpenCvSharp runs in Mono's interpreter, and the first build that compiled GroupLab's own
/// code ahead of time crashed where compiled code called <c>Mat.At&lt;int&gt;</c>, a generic method returning a reference, in the interpreted
/// assembly. These copy the same bytes with <see cref="Marshal.Copy(IntPtr, byte[], int, int)"/> and its overloads, which are not generic
/// and live in .NET itself, so every result on every platform is unchanged to the bit.
/// </summary>
public static class MatMemory
{
    /// <summary>Every element of an 8-bit Mat, row after row, channels interleaved.</summary>
    public static byte[] Bytes(Mat mat)
    {
        Expect(mat, MatType.CV_8U);
        return Read(mat, n => new byte[n], (from, to, count) => Marshal.Copy(from, to, 0, count));
    }

    /// <summary>Every element of a 32-bit integer Mat, row after row.</summary>
    public static int[] Ints(Mat mat)
    {
        Expect(mat, MatType.CV_32S);
        return Read(mat, n => new int[n], (from, to, count) => Marshal.Copy(from, to, 0, count));
    }

    /// <summary>Every element of a 32-bit floating point Mat, row after row.</summary>
    public static float[] Floats(Mat mat)
    {
        Expect(mat, MatType.CV_32F);
        return Read(mat, n => new float[n], (from, to, count) => Marshal.Copy(from, to, 0, count));
    }

    /// <summary>Every element of a 64-bit floating point Mat, row after row.</summary>
    public static double[] Doubles(Mat mat)
    {
        Expect(mat, MatType.CV_64F);
        return Read(mat, n => new double[n], (from, to, count) => Marshal.Copy(from, to, 0, count));
    }

    /// <summary>Every point of a two-channel 32-bit integer Mat, as <see cref="Cv2.FindNonZero"/> gives them.</summary>
    public static Point[] Points(Mat mat)
    {
        Expect(mat, MatType.CV_32S);
        if (mat.Channels() != 2)
        {
            throw new InvalidOperationException($"Expected a two-channel point list, got {mat.Channels()} channels.");
        }

        var values = Ints(mat);
        var points = new Point[values.Length / 2];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Point(values[2 * i], values[(2 * i) + 1]);
        }

        return points;
    }

    /// <summary>Every pixel of a three-channel 8-bit Mat, row after row.</summary>
    public static Vec3b[] Vec3bs(Mat mat)
    {
        if (mat.Channels() != 3)
        {
            throw new InvalidOperationException($"Expected three channels, got {mat.Channels()}.");
        }

        var values = Bytes(mat);
        var pixels = new Vec3b[values.Length / 3];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Vec3b(values[3 * i], values[(3 * i) + 1], values[(3 * i) + 2]);
        }

        return pixels;
    }

    /// <summary>Writes <paramref name="values"/> over an 8-bit Mat that already has exactly that many elements.</summary>
    public static void Write(Mat mat, byte[] values)
    {
        Expect(mat, MatType.CV_8U);
        Writable(mat, values.Length);
        Marshal.Copy(values, 0, mat.Data, values.Length);
    }

    /// <summary>Writes <paramref name="values"/> over a 32-bit floating point Mat that already has exactly that many elements.</summary>
    public static void Write(Mat mat, float[] values)
    {
        Expect(mat, MatType.CV_32F);
        Writable(mat, values.Length);
        Marshal.Copy(values, 0, mat.Data, values.Length);
    }

    /// <summary>Writes <paramref name="values"/> over a 16-bit signed Mat that already has exactly that many elements.</summary>
    public static void Write(Mat mat, short[] values)
    {
        Expect(mat, MatType.CV_16S);
        Writable(mat, values.Length);
        Marshal.Copy(values, 0, mat.Data, values.Length);
    }

    /// <summary>A reader of single elements of <paramref name="mat"/>, which must outlive it: its address and row stride, taken once.</summary>
    public static MatReader Reader(Mat mat)
    {
        ArgumentNullException.ThrowIfNull(mat);
        return new MatReader(mat.Data, mat.Step(), (int)mat.ElemSize(), mat.Rows, mat.Cols);
    }

    private static T[] Read<T>(Mat mat, Func<int, T[]> make, Action<IntPtr, T[], int> copy)
    {
        using var contiguous = mat.IsContinuous() ? null : mat.Clone();
        var data = contiguous ?? mat;
        long count = data.Total() * data.Channels();
        var values = make(checked((int)count));
        if (count > 0)
        {
            copy(data.Data, values, values.Length);
        }

        return values;
    }

    private static void Expect(Mat mat, MatType depth)
    {
        ArgumentNullException.ThrowIfNull(mat);
        if (mat.Depth() != depth.Depth)
        {
            throw new InvalidOperationException($"Expected a Mat of depth {depth}, got {mat.Type()}.");
        }
    }

    private static void Writable(Mat mat, int count)
    {
        if (!mat.IsContinuous() || mat.Total() * mat.Channels() != count)
        {
            throw new InvalidOperationException($"Expected a continuous Mat of {count} elements, got {mat.Total() * mat.Channels()}.");
        }
    }
}

/// <summary>
/// Single elements of a Mat read from its memory, as <c>Mat.At</c> reads them, without a generic call into OpenCvSharp (question 121). The
/// Mat it was taken from must stay alive while it is used; a place outside the Mat is refused rather than read.
/// </summary>
public readonly struct MatReader(IntPtr data, long step, int elementSize, int rows, int cols)
{
    public byte Byte(int row, int col, int channel = 0) => Marshal.ReadByte(Address(row, col), channel);

    public int Int(int row, int col) => Marshal.ReadInt32(Address(row, col));

    public float Float(int row, int col) => BitConverter.Int32BitsToSingle(Marshal.ReadInt32(Address(row, col)));

    public double Double(int row, int col) => BitConverter.Int64BitsToDouble(Marshal.ReadInt64(Address(row, col)));

    private IntPtr Address(int row, int col)
    {
        if ((uint)row >= (uint)rows || (uint)col >= (uint)cols)
        {
            throw new ArgumentOutOfRangeException(nameof(row), $"({row}, {col}) is outside a {rows} by {cols} Mat.");
        }

        return data + (nint)((row * step) + ((long)col * elementSize));
    }
}
