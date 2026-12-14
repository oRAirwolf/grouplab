using System.Text.RegularExpressions;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Tests.Support;
using OpenCvSharp;

namespace GroupLab.Core.Tests.Imaging;

/// <summary>
/// Question 121, Alan's queue of 2026-12-14, item 3: the code the phones compile reads and writes a Mat's numbers by copying its memory,
/// never through OpenCvSharp's generic accessors, which crashed where the iPhone's compiled code called into the interpreted OpenCvSharp.
/// Each reader is held to OpenCvSharp's own accessor on the same Mat, element for element, a region of a larger Mat included, and the
/// shared files are held to using none of the generic accessors.
/// </summary>
public class MatMemoryTests
{
    [Fact]
    public void EveryReaderGivesWhatOpenCvSharpGives()
    {
        var random = new Random(121);
        using var bytes = new Mat(37, 53, MatType.CV_8UC3);
        Cv2.Randu(bytes, Scalar.All(0), Scalar.All(256));
        using var ints = new Mat(29, 5, MatType.CV_32SC1);
        Cv2.Randu(ints, Scalar.All(-100000), Scalar.All(100000));
        using var floats = new Mat(31, 41, MatType.CV_32FC1);
        Cv2.Randu(floats, Scalar.All(-1e3), Scalar.All(1e3));
        using var doubles = new Mat(3, 3, MatType.CV_64FC1);
        Cv2.Randu(doubles, Scalar.All(-1e6), Scalar.All(1e6));

        bytes.GetArray(out Vec3b[] expectedPixels);
        Assert.Equal(expectedPixels, MatMemory.Vec3bs(bytes));
        ints.GetArray(out int[] expectedInts);
        Assert.Equal(expectedInts, MatMemory.Ints(ints));
        floats.GetArray(out float[] expectedFloats);
        Assert.Equal(expectedFloats, MatMemory.Floats(floats));
        doubles.GetArray(out double[] expectedDoubles);
        Assert.Equal(expectedDoubles, MatMemory.Doubles(doubles));

        var b = MatMemory.Reader(bytes);
        var i = MatMemory.Reader(ints);
        var f = MatMemory.Reader(floats);
        var d = MatMemory.Reader(doubles);
        for (int k = 0; k < 500; k++)
        {
            int row = random.Next(bytes.Rows), col = random.Next(bytes.Cols), channel = random.Next(3);
            Assert.Equal(bytes.At<Vec3b>(row, col)[channel], b.Byte(row, col, channel));
            (row, col) = (random.Next(ints.Rows), random.Next(ints.Cols));
            Assert.Equal(ints.At<int>(row, col), i.Int(row, col));
            (row, col) = (random.Next(floats.Rows), random.Next(floats.Cols));
            Assert.Equal(floats.At<float>(row, col), f.Float(row, col));
            (row, col) = (random.Next(3), random.Next(3));
            Assert.Equal(doubles.At<double>(row, col), d.Double(row, col));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => i.Int(ints.Rows, 0));
    }

    [Fact]
    public void ARegionOfALargerMatIsReadAsItsOwnElements()
    {
        using var whole = new Mat(40, 60, MatType.CV_8UC1);
        Cv2.Randu(whole, Scalar.All(0), Scalar.All(256));
        using var region = new Mat(whole, new Rect(7, 5, 23, 17));
        Assert.False(region.IsContinuous());
        region.GetArray(out byte[] expected);
        Assert.Equal(expected, MatMemory.Bytes(region));
        var read = MatMemory.Reader(region);
        int rows = region.Rows, cols = region.Cols;
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                Assert.Equal(region.At<byte>(row, col), read.Byte(row, col));
            }
        }
    }

    [Fact]
    public void WritesAndPointsMatchOpenCvSharp()
    {
        var values = Enumerable.Range(0, 12 * 9).Select(v => (byte)((v * 37) % 256)).ToArray();
        using var a = new Mat(12, 9, MatType.CV_8UC1);
        using var b = new Mat(12, 9, MatType.CV_8UC1);
        a.SetArray(values);
        MatMemory.Write(b, values);
        Assert.Equal(MatMemory.Bytes(a), MatMemory.Bytes(b));

        var shorts = Enumerable.Range(0, 6 * 7).Select(v => (short)((v * 911) - 20000)).ToArray();
        using var s = new Mat(6, 7, MatType.CV_16SC1);
        MatMemory.Write(s, shorts);
        s.GetArray(out short[] back);
        Assert.Equal(shorts, back);

        var floats = Enumerable.Range(0, 5 * 4).Select(v => v * 0.37f).ToArray();
        using var g = new Mat(5, 4, MatType.CV_32FC1);
        MatMemory.Write(g, floats);
        Assert.Equal(floats, MatMemory.Floats(g));
        Assert.Throws<InvalidOperationException>(() => MatMemory.Write(g, new float[3]));

        using var nonZero = new Mat();
        Cv2.FindNonZero(a, nonZero);
        nonZero.GetArray(out Point[] expectedPoints);
        Assert.Equal(expectedPoints, MatMemory.Points(nonZero));
    }

    /// <summary>The files the phones compile, by the phone project's own list, use none of OpenCvSharp's generic Mat accessors.</summary>
    [Fact]
    public void TheCodeThePhonesCompileUsesNoGenericMatAccessor()
    {
        string project = File.ReadAllText(Path.Combine(Repo.Root, "mobile", "GroupLab.Mobile", "GroupLab.Mobile.csproj"));
        var files = new List<string>();
        foreach (Match m in Regex.Matches(project, "<Compile Include=\"([^\"]+)\""))
        {
            string pattern = m.Groups[1].Value.Replace('\\', '/');
            string full = Path.GetFullPath(Path.Combine(Repo.Root, "mobile", "GroupLab.Mobile", pattern.Contains('*') ? Path.GetDirectoryName(pattern)! : pattern));
            files.AddRange(pattern.Contains('*') ? Directory.GetFiles(full, Path.GetFileName(pattern)) : File.Exists(full) ? [full] : []);
        }

        files.AddRange(Directory.GetFiles(Path.Combine(Repo.Root, "mobile", "GroupLab.Mobile"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")));
        files.AddRange(Directory.GetFiles(Path.Combine(Repo.Root, "ios", "GroupLab.iOS"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")));
        Assert.Contains(files, f => f.EndsWith("OpenCvSharpBackend.cs", StringComparison.Ordinal));

        var accessor = new Regex(@"\.(At|Get|Set)<|\.GetArray\(|\.SetArray\(|GetGenericIndexer|GetUnsafeGenericIndexer");
        var found = files.Distinct().SelectMany(f => File.ReadAllLines(f).Select((line, n) => (f, line, n)))
            .Where(x => accessor.IsMatch(x.line) && !x.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && !x.line.TrimStart().StartsWith("///", StringComparison.Ordinal))
            .Select(x => $"{Path.GetRelativePath(Repo.Root, x.f)}:{x.n + 1}").ToList();
        Assert.True(found.Count == 0, "a generic Mat accessor in code the phones compile (question 121; use MatMemory): " + string.Join(", ", found));
    }
}
