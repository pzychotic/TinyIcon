using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Xaml.Behaviors;
using TinyIcon.Behaviors;
using TinyIcon.Models;
using TinyIcon.Services;
using TinyIcon.ViewModels;

namespace TinyIcon.Tests.Views;

/// <summary>Lays out the real main window's preview list off-screen and checks what is visible and where drops go.</summary>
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

    [Test]
    public void Items_LeaveNoGapWhereADropWouldReplaceEverySubImage([Values(1.0, 1.25, 1.5, 2.0)] double dpiScale)
    {
        var content = LayOutWindowContent(dpiScale, new(16, 16, 32), new(32, 32, 32), new(48, 48, 32));
        var items = Descendants<ListBoxItem>(content).ToList();
        Assert.That(items, Has.Count.EqualTo(3));

        var bounds = items
            .Select(item => item.TransformToAncestor(content).TransformBounds(new Rect(item.RenderSize)))
            .Aggregate(Rect.Union);

        // One line down through all items and one across them, sampled at the center of each device pixel.
        double pixel = 1 / dpiScale;
        var gaps = new List<Point>();
        for (double y = bounds.Top + pixel / 2; y < bounds.Bottom; y += pixel)
            AddIfGap(new Point(bounds.Left + bounds.Width / 2, y));
        for (double x = bounds.Left + pixel / 2; x < bounds.Right; x += pixel)
            AddIfGap(new Point(x, bounds.Top + bounds.Height / 2));

        Assert.That(gaps, Is.Empty);

        void AddIfGap(Point point)
        {
            if (DropTargetAt(content, point) is not SubImageViewModel)
                gaps.Add(point);
        }
    }

    /// <summary>The target of the innermost drop behavior at a point; null means the drop concerns the whole window.</summary>
    private static object? DropTargetAt(Visual root, Point point)
    {
        for (var hit = VisualTreeHelper.HitTest(root, point)?.VisualHit; hit != null; hit = VisualTreeHelper.GetParent(hit))
        {
            if (Interaction.GetBehaviors(hit).OfType<DropBehavior>().FirstOrDefault() is { } behavior)
                return behavior.Target;
        }

        return null;
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
                yield return match;
            foreach (var descendant in Descendants<T>(child))
                yield return descendant;
        }
    }

    private static BitmapSource RenderWindowContent(BitmapSource bitmap, double dpiScale)
    {
        var content = LayOutWindowContent(
            dpiScale, new SubImageViewModel(bitmap.PixelWidth, bitmap.PixelHeight, 32) { Bitmap = bitmap });

        var target = new RenderTargetBitmap(
            (int)(content.ActualWidth * dpiScale), (int)(content.ActualHeight * dpiScale),
            96 * dpiScale, 96 * dpiScale, PixelFormats.Pbgra32);
        target.Render(content);
        return target;
    }

    private static FrameworkElement LayOutWindowContent(double dpiScale, params SubImageViewModel[] subImages)
    {
        var window = new MainWindow(new NullSettingsService(), new AppSettings());
        var viewModel = (MainViewModel)window.DataContext;
        // Left unselected, so the detail view stays empty and only the list shows the bitmaps.
        foreach (var subImage in subImages)
            viewModel.SubImages.Add(subImage);

        // Laid out detached from the window, which would need to be shown and then use the monitor's DPI.
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        content.DataContext = viewModel;
        content.UseLayoutRounding = window.UseLayoutRounding;
        content.SnapsToDevicePixels = window.SnapsToDevicePixels;

        var size = new Size(900, 600);
        content.Measure(size);
        content.Arrange(new Rect(size));
        // Let pending data bindings run before the final layout pass.
        content.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        content.UpdateLayout();

        // Only reaches visuals that already exist; those created later would round their layout to the process's DPI.
        VisualTreeHelper.SetRootDpi(content, new DpiScale(dpiScale, dpiScale));
        foreach (var element in Descendants<UIElement>(content).Prepend(content))
        {
            element.InvalidateMeasure();
            element.InvalidateArrange();
        }
        content.UpdateLayout();
        return content;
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
