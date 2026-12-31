namespace TXT2IMG;

// A prompt alone cannot reliably remove color (live Greyscale: orange water, blue hull).
// Force true grayscale on the PNG pixels after generation.
public static class PngGrayscale
{
    public static Task<byte[]> ConvertAsync(byte[] pngBytes) => Task.Run(() =>
    {
        var (pixels, width, height) = Pixels.Decode(pngBytes);

        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            // BGRA — Rec.601 luminance
            var y = (byte)(0.114 * pixels[i] + 0.587 * pixels[i + 1] + 0.299 * pixels[i + 2]);
            pixels[i] = y;
            pixels[i + 1] = y;
            pixels[i + 2] = y;
        }

        return Pixels.Encode(pixels, width, height);
    });
}
