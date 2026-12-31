namespace TXT2IMG;

// Comic Book: print Ben-Day halftone dots on the generated PNG (see ComicHalftoneFilter).
public static class PngHalftone
{
    public static Task<byte[]> ConvertAsync(byte[] pngBytes) => Task.Run(() =>
    {
        var (pixels, width, height) = Pixels.Decode(pngBytes);

        ComicHalftoneFilter.Apply(pixels, width, height);

        return Pixels.Encode(pixels, width, height);
    });
}
