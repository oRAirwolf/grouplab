using GroupLab.Cli.Imaging;
using GroupLab.Core.Imaging;

namespace GroupLab.App.Tests;

/// <summary>
/// Alan's queue of 2026-12-11, item 3: the hole finder's blobs are found on the binary image itself, with no copy first, because OpenCV
/// (since 3.2) leaves findContours' input as it was. The hole finder reads that image again afterwards, so this holds OpenCV to it.
/// </summary>
public class FilledBlobsTests
{
    [Fact]
    public void FindingTheBlobsLeavesTheImageAsItWas()
    {
        const int width = 97, height = 61;
        var pixels = new byte[width * height];
        void Disc(int cx, int cy, int r, bool ring)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int d = ((x - cx) * (x - cx)) + ((y - cy) * (y - cy));
                    if (d <= r * r && (!ring || d >= (r - 2) * (r - 2)))
                    {
                        pixels[(y * width) + x] = 255;
                    }
                }
            }
        }

        Disc(15, 15, 9, ring: false);
        Disc(50, 30, 14, ring: true);
        Disc(50, 30, 3, ring: false);
        Disc(85, 50, 6, ring: false);
        pixels[0] = 255;
        pixels[^1] = 255;
        byte[] before = [.. pixels];

        var blobs = new OpenCvSharpBackend().FilledBlobs(new GrayImage(width, height, pixels));

        Assert.Equal(before, pixels);
        Assert.Equal(5, blobs.Count);
        // The ring is filled: its blob counts the disc inside it and the gap between, not only the ring's own pixels.
        Assert.Contains(blobs, b => b.Width == 29 && b.Area > 600);
    }
}
