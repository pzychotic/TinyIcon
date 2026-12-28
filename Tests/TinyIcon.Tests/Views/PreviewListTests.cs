using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TinyIcon.Models;
using TinyIcon.Services;
using TinyIcon.ViewModels;

namespace TinyIcon.Tests.Views;

/// <summary>Renders the real main window's preview list off-screen and checks what ends up visible.</summary>
[TestFixture]
public class PreviewListTests
{
    /// <summary>Marks the test bitmap's pixels; nothing else in the window is expected to have this blue value.</summary>
    private const byte MarkerBlue = 0x5B;

    [Test]
    public void Preview_ShowsEveryRowAndColumnOfTheSubImage(
        [Values(16, 32, 48)] int size, [Values(1.0, 1.25, 1.5, 2.0)] double dpiScale)
    {
        var rendered = RenderWindowContent(CoordinateBitmap(size), dpiScale);

        Assert.That(MissingRowsAndColumns(rendered, size), Is.Empty);
    }

    private static BitmapSource RenderWindowContent(BitmapSource bitmap, double dpiScale)
    {
        var window = new MainWindow(new NullSettingsService(), new AppSettings());
        var viewModel = (MainViewModel)window.DataContext;
        // Left unselected, so the detail view stays empty and only the list shows the bitmap.
        viewModel.SubImages.Add(new SubImageViewModel(bitmap.PixelWidth, bitmap.PixelHeight, 32) { Bitmap = bitmap });

        // Laid out detached from the window, which would need to be shown and then use the monitor's DPI.
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        content.DataContext = viewModel;
        content.UseLayoutRounding = window.UseLayoutRounding;
        content.SnapsToDevicePixels = window.SnapsToDevicePixels;
        VisualTreeHelper.SetRootDpi(content, new DpiScale(dpiScale, dpiScale));

        var size = new Size(900, 600);
        content.Measure(size);
        content.Arrange(new Rect(size));
        // Let pending data bindings run before the final layout pass.
        content.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        content.UpdateLayout();

        var target = new RenderTargetBitmap(
            (int)(size.Width * dpiScale), (int)(size.Height * dpiScale),
            96 * dpiScale, 96 * dpiScale, PixelFormats.Pbgra32);
        target.Render(content);
        return target;
    }

    /// <summary>An opaque bitmap whose red and green channels encode each pixel's own column and row.</summary>
    private static BitmapSource CoordinateBitmap(int size)
    {
        var pixels = new byte[size * size * 4];
        for (int y = 0, i = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++, i += 4)
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (MarkerBlue, (byte)y, (byte)x, 255);
        }

        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Lists the rows and columns of the coordinate bitmap that appear nowhere in the rendering.</summary>
    private static List<string> MissingRowsAndColumns(BitmapSource rendered, int size)
    {
        var pixels = new byte[rendered.PixelWidth * rendered.PixelHeight * 4];
        rendered.CopyPixels(pixels, rendered.PixelWidth * 4, 0);

        var columns = new HashSet<int>();
        var rows = new HashSet<int>();
        for (int i = 0; i < pixels.Length; i += 4)
        {
            // Pixels outside the coordinate range are other content that happens to share the blue value.
            if (pixels[i] == MarkerBlue && pixels[i + 1] < size && pixels[i + 2] < size)
            {
                rows.Add(pixels[i + 1]);
                columns.Add(pixels[i + 2]);
            }
        }

        return
        [
            .. Enumerable.Range(0, size).Except(columns).Select(x => $"column {x}"),
            .. Enumerable.Range(0, size).Except(rows).Select(y => $"row {y}"),
        ];
    }

    private sealed class NullSettingsService : ISettingsService
    {
        public AppSettings? Load() => null;
        public void Save(AppSettings settings) { }
    }
}
