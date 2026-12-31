namespace TXT2IMG;

// Pixel Art: enforce blocky pixels and a limited palette on the generated PNG (see PixelArtFilter).
public static class PngPixelate
{
    public static Task<byte[]> ConvertAsync(byte[] pngBytes) => Task.Run(() =>
    {
        var (pixels, width, height) = Pixels.Decode(pngBytes);

        PixelArtFilter.Apply(pixels, width, height);

        return Pixels.Encode(pixels, width, height);
    });
}
