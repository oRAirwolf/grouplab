using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Cli.Imaging;
using GroupLab.Core.Imaging;

namespace GroupLab.App.Tests;

/// <summary>
/// Suggestion 74 (Alan's yes, 2026-12-10): HEIC, the iPhone's photo format, on the computer. A Mac reads it through Apple's ImageIO; on
/// Windows and Linux a HEIC opened or dropped says how to send a JPEG; Open and the pickers offer HEIC only where it is read.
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
        Assert.Equal(OperatingSystem.IsMacOS(), MainWindow.PicturePatterns.Contains("*.heic"));
        Assert.True(MainWindow.LooksLikeAnImage("photo.heic"), "a HEIC dropped is taken, to be read or to say how to send a JPEG");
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
                File.WriteAllBytes(heic, [.. HeicHeader(), .. new byte[4096]]);
                string was = window.Session.State.ImagePath!;
                Assert.False(await window.OpenImageSafely(heic));
                Dispatcher.UIThread.RunJobs();
                Assert.Contains("Settings, Camera, Formats, Most Compatible", window.StatusText, StringComparison.Ordinal);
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
