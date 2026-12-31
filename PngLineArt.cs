namespace TXT2IMG;

// Line Art: keep only the drawn lines (no filled areas) on the generated PNG (see LineArtFilter).
public static class PngLineArt
{
    public static Task<byte[]> ConvertAsync(byte[] pngBytes) => Task.Run(() =>
    {
        var (pixels, width, height) = Pixels.Decode(pngBytes);

        LineArtFilter.Apply(pixels, width, height);

        return Pixels.Encode(pixels, width, height);
    });
}
