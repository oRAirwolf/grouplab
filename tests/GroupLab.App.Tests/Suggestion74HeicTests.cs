using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Imaging;

namespace GroupLab.App.Tests;

/// <summary>
/// Suggestion 74 (Alan's yes, 2026-12-10, finished 2026-12-11): HEIC, the iPhone's photo format, on the computer. A Mac reads it through
/// Apple's ImageIO, Windows through its own codecs with Microsoft's two extensions, Linux through the system's libheif; where it cannot be
/// read, it says what to install and how to send a JPEG; Open and the pickers offer HEIC only where it is read.
/// </summary>
public class Suggestion74HeicTests
{
    /// <summary>The start of an iPhone photo's file: its <c>ftyp</c> box, major brand heic, then mif1 and heic as compatible brands.</summary>
    private static byte[] HeicHeader() =>
        [0, 0, 0, 24, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'h', (byte)'e', (byte)'i', (byte)'c', 0, 0, 0, 0,
         (byte)'m', (byte)'i', (byte)'f', (byte)'1', (byte)'h', (byte)'e', (byte)'i', (byte)'c', 0, 0, 0, 8];

    [Fact]
    public void AHeicIsKnownByItsBytesNotItsName()
    {
        Assert.True(HeicPictures.IsHeic(HeicHeader()));
        byte[] generalBrand = HeicHeader();
        generalBrand[8] = (byte)'m';
        generalBrand[9] = (byte)'s';
        generalBrand[10] = (byte)'f';
        generalBrand[11] = (byte)'1';
        Assert.True(HeicPictures.IsHeic(generalBrand));
        byte[] video = HeicHeader();
        "isom"u8.CopyTo(video.AsSpan(8));
        "mp41"u8.CopyTo(video.AsSpan(16));
        "mp42"u8.CopyTo(video.AsSpan(20));
        Assert.False(HeicPictures.IsHeic(video), "an ordinary video is not a HEIC");
        Assert.False(HeicPictures.IsHeic([0xFF, 0xD8, 0xFF, 0xE0, 0, 16, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1]), "a JPEG is not a HEIC");
        Assert.True(HeicPictures.Named("IMG_0001.HEIC"));
        Assert.False(HeicPictures.Named("IMG_0001.jpg"));
        Assert.Contains("Settings, Camera, Formats, Most Compatible", HeicPictures.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void OpenOffersHeicOnlyWhereItIsRead()
    {
        Assert.Equal(ImageLoader.HeicReadable, MainWindow.PicturePatterns.Contains("*.heic"));
        Assert.True(ImageLoader.HeicReadable || !OperatingSystem.IsMacOS(), "a Mac always reads HEIC");
        Assert.True(MainWindow.LooksLikeAnImage("photo.heic"), "a HEIC dropped is taken, to be read or to say how to send a JPEG");
        ImageLoader.HeicForcedMissing = true;
        try
        {
            Assert.DoesNotContain("*.heic", MainWindow.PicturePatterns);
        }
        finally
        {
            ImageLoader.HeicForcedMissing = false;
        }
    }

    /// <summary>Alan, 2026-12-11: the small HEIC pictures beside these tests, made by libheif's own encoder (Fixtures/heic/README.md).</summary>
    internal static string Fixture(string name, [System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "heic", name);

    [Fact]
    public void TheFileSaysHowItTurns()
    {
        var turned = HeicPictures.Transforms(File.ReadAllBytes(Fixture("turned.heic")));
        Assert.Equal(3, turned.Quarters);
        Assert.Null(turned.Mirror);
        var square = HeicPictures.Transforms(File.ReadAllBytes(Fixture("square.heic")));
        Assert.Equal((0, (int?)null), (square.Quarters, square.Mirror));
        Assert.Equal((64, 64), (square.Width, square.Height));
    }

    /// <summary>
    /// The picture read upright, as a JPEG carrying only the camera fields and orientation 1: the turned one 40 by 80 with its red band along
    /// the top, the square 64 by 64 with its disc in the middle.
    /// </summary>
    private static void ReadUpright(Func<byte[], byte[]?> toJpeg, bool monochrome = true)
    {
        byte[]? jpeg = toJpeg(File.ReadAllBytes(Fixture("turned.heic")));
        Assert.True(jpeg is not null, $"the turned picture could not be read: {(OperatingSystem.IsWindows() ? WindowsHeif.Failure : null)}");
        using var turned = OpenCvSharp.Cv2.ImDecode(jpeg, OpenCvSharp.ImreadModes.Color);
        Assert.Equal((40, 80), (turned.Width, turned.Height));
        var top = turned.At<OpenCvSharp.Vec3b>(5, 20);
        var foot = turned.At<OpenCvSharp.Vec3b>(70, 20);
        Assert.True(top.Item2 > 180 && top.Item1 < 90, $"the red band is along the top, read {top.Item0},{top.Item1},{top.Item2}");
        Assert.True(foot.Item0 > 200 && foot.Item1 > 200, "white below it");
        var said = ImageMetadataReader.Read(jpeg);
        Assert.Equal(1, said.Orientation ?? 1);
        Assert.DoesNotContain("GPS", System.Text.Encoding.ASCII.GetString(jpeg), StringComparison.Ordinal);

        if (!monochrome)
        {
            return;
        }

        // The square is a monochrome HEIC, which libheif writes for a grey picture; Windows' codec reads none, and no phone makes one.
        byte[]? squareJpeg = toJpeg(File.ReadAllBytes(Fixture("square.heic")));
        Assert.True(squareJpeg is not null, $"the square could not be read: {(OperatingSystem.IsWindows() ? WindowsHeif.Failure : null)}");
        using var square = OpenCvSharp.Cv2.ImDecode(squareJpeg!, OpenCvSharp.ImreadModes.Grayscale);
        Assert.Equal((64, 64), (square.Width, square.Height));
        Assert.True(square.At<byte>(32, 32) < 60 && square.At<byte>(4, 4) > 100, "the dark disc in the middle of grey");
    }

    [Fact]
    public void WindowsReadsAHeicUprightWithItsExtensions()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows' own codecs");
            return;
        }

        Assert.SkipUnless(WindowsHeif.CanRead(), "this Windows has not got the HEIF and HEVC extensions; the missing case is tested on its own");
        ReadUpright(WindowsHeif.ToJpeg, monochrome: false);
        Assert.True(ImageLoader.HeicReadable);
    }

    /// <summary>
    /// Request 127 (entry 531): photos taken on a real iPhone, many tiles and a turn in the file, through this computer's own reader and then
    /// GroupLab's loader, whole and upright. GROUPLAB_REAL_HEIC names a folder of them; they are never committed, so without it this is skipped.
    /// GROUPLAB_REAL_HEIC_OUT, where set, takes each as GroupLab saw it, to be looked at.
    /// </summary>
    [Fact]
    public void RealIphonePhotosReadWholeAndUpright()
    {
        string? folder = Environment.GetEnvironmentVariable("GROUPLAB_REAL_HEIC");
        Assert.SkipUnless(folder is not null, "no folder of real iPhone photos was given");
        var files = Directory.EnumerateFiles(folder!).Where(HeicPictures.Named).ToList();
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            byte[] heic = File.ReadAllBytes(file);
            var said = HeicPictures.Transforms(heic);
            byte[]? jpeg = OperatingSystem.IsWindows() ? WindowsHeif.ToJpeg(heic) : OperatingSystem.IsLinux() ? LinuxHeif.ToJpeg(heic) : AppleImageIO.ToJpeg(heic);
            Assert.True(jpeg is not null, Path.GetFileName(file) + " could not be read");
            using var picture = OpenCvSharp.Cv2.ImDecode(jpeg!, OpenCvSharp.ImreadModes.Color);
            Assert.Equal(said.Quarters % 2 == 0 ? (said.Width, said.Height) : (said.Height, said.Width), (picture.Width, picture.Height));
            // Every sixteenth of the picture holds something: a tile the codec left out comes back one flat color.
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    using var part = new OpenCvSharp.Mat(picture, new OpenCvSharp.Rect(x * picture.Width / 4, y * picture.Height / 4, picture.Width / 4, picture.Height / 4));
                    OpenCvSharp.Cv2.MeanStdDev(part, out _, out var spread);
                    Assert.True(spread.Val0 + spread.Val1 + spread.Val2 > 1, $"{Path.GetFileName(file)}: part {x},{y} is one flat color");
                }
            }

            var kept = ImageMetadataReader.Read(jpeg!);
            Assert.Equal("Apple", kept.CameraMake);
            Assert.Equal(1, kept.Orientation ?? 1);
            Assert.DoesNotContain("GPS", System.Text.Encoding.ASCII.GetString(jpeg!), StringComparison.Ordinal);
            if (Environment.GetEnvironmentVariable("GROUPLAB_REAL_HEIC_OUT") is { } to)
            {
                using var small = new OpenCvSharp.Mat();
                OpenCvSharp.Cv2.Resize(picture, small, new OpenCvSharp.Size(picture.Width / 6, picture.Height / 6), 0, 0, OpenCvSharp.InterpolationFlags.Area);
                OpenCvSharp.Cv2.ImWrite(Path.Combine(to, Path.GetFileNameWithoutExtension(file) + ".png"), small);
            }
        }
    }

    [Fact]
    public void LinuxReadsAHeicUprightWithLibheif()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "the system's libheif");
        Assert.SkipUnless(LinuxHeif.CanRead(), "this Linux has not got libheif with its HEVC decoder; CI installs it");
        ReadUpright(LinuxHeif.ToJpeg);
        Assert.True(ImageLoader.HeicReadable);
    }

    [Fact]
    public void LinuxNamesTheCommandForItsDistribution()
    {
        Assert.Equal("sudo apt install libheif1 libheif-plugin-libde265", HeicPictures.LinuxInstall("ID=ubuntu\nVERSION_CODENAME=noble\nUBUNTU_CODENAME=noble").Command);
        Assert.Equal("sudo apt install libheif1", HeicPictures.LinuxInstall("ID=ubuntu\nUBUNTU_CODENAME=jammy").Command);
        Assert.Equal("sudo apt install libheif1 libheif-plugin-libde265", HeicPictures.LinuxInstall("ID=linuxmint\nID_LIKE=\"ubuntu debian\"\nUBUNTU_CODENAME=noble").Command);
        Assert.Equal("sudo apt install libheif1", HeicPictures.LinuxInstall("ID=debian\nVERSION_CODENAME=bookworm").Command);
        var fedora = HeicPictures.LinuxInstall("ID=fedora\nVERSION_ID=41");
        Assert.Equal("sudo dnf install libheif-freeworld", fedora.Command);
        Assert.Contains("RPM Fusion", fedora.Note, StringComparison.Ordinal);
        Assert.Equal("sudo pacman -S libheif", HeicPictures.LinuxInstall("ID=manjaro\nID_LIKE=arch").Command);
        var unknown = HeicPictures.LinuxInstall("ID=gentoo");
        Assert.Null(unknown.Name);
        foreach (string each in new[] { "apt install", "dnf install", "pacman -S" })
        {
            Assert.Contains(each, unknown.Command, StringComparison.Ordinal);
        }

        var help = HeicPictures.ForLinux("ID=arch");
        Assert.Equal("sudo pacman -S libheif", help.Command);
        Assert.Contains("Copy the command", help.Says, StringComparison.Ordinal);
        Assert.Contains("Most Compatible", help.Says, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsNamesBothExtensionsAndTheirCost()
    {
        var help = HeicPictures.ForWindows();
        Assert.Equal([HeicPictures.HeifStorePage, HeicPictures.HevcStorePage], help.StorePages.Select(p => p.Address));
        foreach (string said in new[] { "HEIF Image Extensions", "HEVC Video Extensions", "may cost a small amount", "Get the extensions", "Try again", "Most Compatible" })
        {
            Assert.Contains(said, help.Says, StringComparison.Ordinal);
        }

        Assert.Null(help.Command);
    }

    [Fact]
    public void TheJpegsExifHoldsTheCameraAndNothingElse()
    {
        var camera = new ImageMetadata("jpeg", 4032, 3024, null, null, "Apple", "iPhone 17 Pro", 6, 6.86, 24, 1.78, 1.0, "iPhone 17 Pro back camera", 80, 1.0 / 120, 4032, 3024);
        byte[] block = HeicExif.Block(camera, 3024, 4032);
        byte[] jpeg = HeicExif.Into([0xFF, 0xD8, 0xFF, 0xD9], block);
        var read = ImageMetadataReader.Read(jpeg);
        Assert.Equal(("Apple", "iPhone 17 Pro", 1), (read.CameraMake, read.CameraModel, read.Orientation));
        Assert.Equal(6.86, read.FocalLengthMm!.Value, 3);
        Assert.Equal(24, read.FocalLength35mm);
        Assert.Equal(1.78, read.FNumber!.Value, 3);
        Assert.Equal(80, read.IsoSpeed);
        Assert.Equal(1.0 / 120, read.ExposureTimeSeconds!.Value, 5);
        Assert.Equal("iPhone 17 Pro back camera", read.LensModel);
        Assert.Equal((3024, 4032), (read.RecordedWidth, read.RecordedHeight));
        Assert.DoesNotContain("GPS", System.Text.Encoding.ASCII.GetString(jpeg), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task WhereAHeicCannotBeReadItSaysWhatToInstallAndReadsItOnceItCan()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        string heic = Path.Combine(Path.GetDirectoryName(path)!, "IMG_0074.HEIC");
        File.Copy(Fixture("turned.heic"), heic);
        var recorder = new GroupLab.Core.Updates.RecordedOutsideWorld();
        var before = GroupLab.Core.Updates.TheOutsideWorld.Current;
        GroupLab.Core.Updates.TheOutsideWorld.Current = recorder;
        ImageLoader.HeicForcedMissing = true;
        try
        {
            string was = window.Session.State.ImagePath!;
            Assert.False(await window.OpenImageSafely(heic));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(was, window.Session.State.ImagePath);
            Assert.Contains("Most Compatible", window.StatusText, StringComparison.Ordinal);
            var help = ImageLoader.HeicHelp();
            Assert.Equal(help.Heading, window.ProblemTitle);
            if (OperatingSystem.IsWindows())
            {
                window.PressProblemChoice(HeicPictures.GetExtensions);
                Assert.Equal([HeicPictures.HeifStorePage, HeicPictures.HevcStorePage], recorder.Asked.Where(a => a.What == "address").Select(a => a.Target));
                Assert.Equal(help.Heading, window.ProblemTitle);
            }
            else if (OperatingSystem.IsLinux())
            {
                window.PressProblemChoice(HeicPictures.CopyCommand);
                Assert.Contains(recorder.Asked, a => a.What == "copy" && a.Target == help.Command);
                Assert.Equal(help.Heading, window.ProblemTitle);
                Assert.Contains(help.Command!, window.StatusText, StringComparison.Ordinal);
            }

            if (help.StorePages.Count > 0 || help.Command is not null)
            {
                // Installed meanwhile: Try again reads the picture where this computer can, and says the same again where it still cannot.
                ImageLoader.HeicForcedMissing = false;
                window.PressProblemChoice(HeicPictures.TryAgain);
                await window.Opening.ConfigureAwait(true);
                Dispatcher.UIThread.RunJobs();
                if (ImageLoader.HeicReadable)
                {
                    Assert.Equal(heic, window.Session.State.ImagePath);
                }
                else
                {
                    Assert.Equal(help.Heading, window.ProblemTitle);
                }
            }

            window.Close();
        }
        finally
        {
            ImageLoader.HeicForcedMissing = false;
            ImageLoader.HeicAskAgain();
            GroupLab.Core.Updates.TheOutsideWorld.Current = before;
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }

    [AvaloniaFact]
    public async Task AHeicOpensOnAMacAndSaysHowToSendAJpegElsewhere()
    {
        var (window, path, _) = Entry109Tests.Sheet();
        string heic = Path.Combine(Path.GetDirectoryName(path)!, "IMG_0074.HEIC");
        try
        {
            if (OperatingSystem.IsMacOS())
            {
                // The sheet's own picture made into a HEIC by ImageIO, as an iPhone makes one; a machine with no HEIC encoder cannot make one.
                byte[]? made = AppleImageIO.Convert(File.ReadAllBytes(path), "public.heic");
                Assert.SkipWhen(made is null, "this Mac's ImageIO has no HEIC encoder to make the test's picture with");
                File.WriteAllBytes(heic, made!);
                Assert.True(HeicPictures.IsHeic(made));
                byte[]? back = AppleImageIO.ToJpeg(made!);
                Assert.NotNull(back);
                Assert.Equal(0xFF, back![0]);
                Assert.Equal(0xD8, back[1]);
                Assert.True(await window.OpenImageSafely(heic), window.StatusText);
                Assert.Equal(heic, window.Session.State.ImagePath);
            }
            else
            {
                // A damaged HEIC, which no reader on any computer reads.
                File.WriteAllBytes(heic, [.. HeicHeader(), .. new byte[4096]]);
                string was = window.Session.State.ImagePath!;
                Assert.False(await window.OpenImageSafely(heic));
                Dispatcher.UIThread.RunJobs();
                // Where HEIC cannot be read here it says how to send a JPEG; where it can, the file itself is what is wrong.
                Assert.Contains(ImageLoader.HeicReadable ? "could not be opened" : "Settings, Camera, Formats, Most Compatible", window.StatusText, StringComparison.Ordinal);
                Assert.Equal(was, window.Session.State.ImagePath);
                Assert.Throws<InvalidDataException>(() => ImageLoader.Load(heic));
            }

            window.Close();
        }
        finally
        {
            GroupLab.Tests.Support.Temp.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
