using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using System.Runtime.InteropServices.WindowsRuntime;

namespace TXT2IMG;

// Blueprint is white lines on blue paper. Z-Image still draws animals as full-color photographs on that paper
// (an orange fox on a blue drawing), and no wording stops it. This recolors every pixel that is not blue or white
// into the blue-to-white range by its brightness, so the animal becomes a cyanotype-style figure and the whole
// picture stays blue and white. Blue pixels (the paper, the lines) are left exactly as drawn.
public static class PngBlueprint
{
    public static async Task<byte[]> ConvertAsync(byte[] pngBytes)
    {
        using var input = new InMemoryRandomAccessStream();
        await input.WriteAsync(pngBytes.AsBuffer());
        input.Seek(0);

        var decoder = await BitmapDecoder.CreateAsync(input);
        var pixelData = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform(),
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);
        var pixels = pixelData.DetachPixelData();

        Parallel.For(0, pixels.Length / 4, p =>
        {
            var i = p * 4;
            float b = pixels[i] / 255f, g = pixels[i + 1] / 255f, r = pixels[i + 2] / 255f;
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            var delta = max - min;
            if (max <= 0f || delta / max <= 0.12f)
                return; // grey or white: already fine

            float hue;
            if (max == r) hue = 60f * (((g - b) / delta) % 6f);
            else if (max == g) hue = 60f * ((b - r) / delta) + 120f;
            else hue = 60f * ((r - g) / delta) + 240f;
            if (hue < 0f) hue += 360f;
            if (hue >= 170f && hue <= 270f)
                return; // blue: the paper and its lines

            var lum = 0.299f * r + 0.587f * g + 0.114f * b;
            var t = Math.Min(1f, lum * 1.35f);
            // Blend from the paper blue (0.10, 0.32, 0.75) to white by brightness.
            pixels[i] = (byte)((0.75f * (1f - t) + t) * 255f);
            pixels[i + 1] = (byte)((0.32f * (1f - t) + t) * 255f);
            pixels[i + 2] = (byte)((0.10f * (1f - t) + t) * 255f);
        });

        using var output = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            decoder.PixelWidth,
            decoder.PixelHeight,
            decoder.DpiX,
            decoder.DpiY,
            pixels);
        await encoder.FlushAsync();

        var reader = new DataReader(output.GetInputStreamAt(0));
        var size = (uint)output.Size;
        await reader.LoadAsync(size);
        var result = new byte[size];
        reader.ReadBytes(result);
        return result;
    }
}
