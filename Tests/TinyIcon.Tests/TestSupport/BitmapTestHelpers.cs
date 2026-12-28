using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TinyIcon.Tests.TestSupport;

/// <summary>Small helpers for producing in-memory and on-disk bitmaps for the imaging tests.</summary>
internal static class BitmapTestHelpers
{
    /// <summary>Creates a frozen solid-color Bgra32 bitmap of the given size.</summary>
    public static BitmapSource SolidColor(int width, int height, byte b, byte g, byte r, byte a)
    {
        int stride = width * 4;
        var pixels = new byte[stride * height];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = a;
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>
    /// Creates a frozen Bgra32 bitmap whose opaque pixels cycle through <paramref name="colorCount"/>
    /// distinct colors, so color-reduction tests can start from a known number of them.
    /// </summary>
    public static BitmapSource DistinctColors(int width, int height, int colorCount)
    {
        int stride = width * 4;
        var pixels = new byte[stride * height];
        for (int p = 0, i = 0; i < pixels.Length; p++, i += 4)
        {
            // Spread the colors far apart so nearest-color mapping has unambiguous answers.
            int n = p % colorCount;
            pixels[i] = (byte)(n * 7 % 251);
            pixels[i + 1] = (byte)(n * 29 % 241);
            pixels[i + 2] = (byte)(n * 61 % 239);
            pixels[i + 3] = 255;
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Creates a frozen Bgra32 bitmap whose left half is opaque and right half fully transparent.</summary>
    public static BitmapSource HalfTransparent(int width, int height, byte b = 10, byte g = 20, byte r = 30)
    {
        int stride = width * 4;
        var pixels = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width / 2; x++)
            {
                int i = y * stride + x * 4;
                pixels[i] = b;
                pixels[i + 1] = g;
                pixels[i + 2] = r;
                pixels[i + 3] = 255;
            }
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Reads one pixel as straight (non-premultiplied) BGRA, whatever the bitmap's format.</summary>
    public static (int B, int G, int R, int A) PixelAt(BitmapSource bitmap, int x, int y)
    {
        var bgra = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        var pixel = new byte[4];
        bgra.CopyPixels(new System.Windows.Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return (pixel[0], pixel[1], pixel[2], pixel[3]);
    }

    /// <summary>Writes a solid-color PNG to a temp file and returns its path.</summary>
    public static string WriteTempPng(int width, int height, byte b = 10, byte g = 20, byte r = 30, byte a = 255)
    {
        var bitmap = SolidColor(width, height, b, g, r, a);
        string path = Path.Combine(Path.GetTempPath(), $"tinyicon-test-{Guid.NewGuid():N}.png");

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    /// <summary>
    /// Writes straight BGRA <paramref name="pixels"/> to a temp PNG and returns its path. With
    /// <paramref name="withGamma"/>, a gAMA chunk (gamma 1.0) asks decoders to color-correct the image.
    /// </summary>
    public static string WriteTempPng(byte[] pixels, int width, int height, double dpi, bool withGamma)
    {
        var bitmap = BitmapSource.Create(width, height, dpi, dpi, PixelFormats.Bgra32, null, pixels, width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        var png = StripColorChunks(stream.ToArray());

        if (withGamma)
        {
            const int afterHeader = 8 + 25; // signature + IHDR
            byte[] typeAndData = [.. "gAMA"u8, 0x00, 0x01, 0x86, 0xA0]; // 100000 = gamma 1.0
            byte[] chunk = [0, 0, 0, 4, .. typeAndData, .. Crc32BigEndian(typeAndData)];
            png = [.. png[..afterHeader], .. chunk, .. png[afterHeader..]];
        }

        string path = Path.Combine(Path.GetTempPath(), $"tinyicon-test-{Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, png);
        return path;
    }

    /// <summary>Drops the sRGB/gAMA chunks the WPF encoder adds, so they can't override ours.</summary>
    private static byte[] StripColorChunks(byte[] png)
    {
        List<byte> result = [.. png[..8]];
        for (int pos = 8; pos < png.Length;)
        {
            int length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(pos)) + 12;
            string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            if (type is not ("sRGB" or "gAMA" or "cHRM"))
                result.AddRange(png[pos..(pos + length)]);
            pos += length;
        }

        return [.. result];
    }

    private static byte[] Crc32BigEndian(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }

        crc = ~crc;
        return [(byte)(crc >> 24), (byte)(crc >> 16), (byte)(crc >> 8), (byte)crc];
    }
}
