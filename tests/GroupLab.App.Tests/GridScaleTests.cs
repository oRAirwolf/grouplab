using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GroupLab.App;
using GroupLab.Core.Imaging;
using GroupLab.Core.Marking;
using OpenCvSharp;

namespace GroupLab.App.Tests;

/// <summary>
/// Alan's queue of 2026-12-13 item 1 on the computer: with the length tool, two crossings tapped on a printed grid, how many squares apart
/// and one square's size typed, and the scale is the squares times the size.
/// </summary>
public class GridScaleTests
{
    private static void Settle() => Dispatcher.UIThread.RunJobs();

    [AvaloniaFact]
    public void APrintedGridSetsTheScaleOnTheComputer()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"grouplab-grid-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "store-grid.png");
        using (var mat = new Mat(600, 800, MatType.CV_8UC1, new Scalar(230)))
        {
            for (int i = 0; i <= 6; i++)
            {
                Cv2.Line(mat, new OpenCvSharp.Point(100 + (i * 100), 0), new OpenCvSharp.Point(100 + (i * 100), 600), new Scalar(40), 2);
            }

            Cv2.ImWrite(path, mat);
        }

        var store = new AppSettingsStore(Path.Combine(folder, "settings.json"));
        store.SaveUnits(UnitSettings.Metric);
        var window = new MainWindow(store) { Width = 1400, Height = 900 };
        try
        {
            window.Show();
            window.OpenImage(path);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Settle();
            window.KeyPress(Key.L, RawInputModifiers.None, PhysicalKey.L, "l");
            window.KeyRelease(Key.L, RawInputModifiers.None, PhysicalKey.L, "l");
            Settle();
            Assert.Contains(GridScale.Taps, window.StatusText);
            var canvas = window.Canvas;
            foreach (var point in new[] { new PointD(200, 300), new PointD(500, 300) })
            {
                var at = canvas.TranslatePoint(canvas.ToControl(point), window)!.Value;
                window.MouseDown(at, MouseButton.Left);
                window.MouseUp(at, MouseButton.Left);
                Settle();
            }

            var use = window.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Content as string == GridScale.Choice);
            Assert.True(use is not null, "the grid was not offered: " + window.StatusText);
            var boxes = ((Panel)use!.Parent!).Children.OfType<TextBox>().ToList();
            Assert.Equal(2, boxes.Count);

            // Not a whole number of squares: nothing set, and the reason said.
            boxes[0].Text = "2.5";
            boxes[1].Text = "1";
            use.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Null(window.Session.State.Scale);
            Assert.Equal(GridScale.Needs, window.StatusText);

            // Three 1 cm squares apart: 3 cm, kept in inches.
            boxes[0].Text = "3";
            use.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            var scale = Assert.IsType<LengthReference>(window.Session.State.Scale);
            Assert.Equal(3 / 2.54, scale.Inches, 9);
            Assert.Equal(new PointD(200, 300), scale.A);
            Assert.Equal(new PointD(500, 300), scale.B);
        }
        finally
        {
            window.Close();
            GroupLab.Tests.Support.Temp.Delete(folder);
        }
    }
}
