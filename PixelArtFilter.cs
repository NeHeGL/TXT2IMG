namespace TXT2IMG;

/// <summary>
/// Image models do not draw true pixels: even with pixel-art prompts, animals, cars and faces keep smooth shading.
/// Like the Black &amp; White grayscale step, the look is enforced on the pixels after generation: average each
/// block, quantize the palette, and repeat the block, so every result is genuinely blocky with a limited palette.
/// </summary>
public static class PixelArtFilter
{
    /// <summary>Blocks along the long edge (about 10 px blocks on a 896 px image).</summary>
    public const int Cells = 96;

    /// <summary>Levels per color channel (5 levels = 125 colors, a retro limited palette).</summary>
    public const int Levels = 5;

    /// <summary>In-place on BGRA bytes; alpha is left alone.</summary>
    public static void Apply(byte[] bgra, int width, int height, int cells = Cells, int levels = Levels)
    {
        var block = Math.Max(2, (Math.Max(width, height) + cells - 1) / cells);
        var step = 255f / (levels - 1);

        for (var by = 0; by < height; by += block)
        for (var bx = 0; bx < width; bx += block)
        {
            var x1 = Math.Min(width, bx + block);
            var y1 = Math.Min(height, by + block);
            long b = 0, g = 0, r = 0;
            var n = (x1 - bx) * (y1 - by);

            for (var y = by; y < y1; y++)
            for (var x = bx; x < x1; x++)
            {
                var i = (y * width + x) * 4;
                b += bgra[i];
                g += bgra[i + 1];
                r += bgra[i + 2];
            }

            var qb = Quantize(b / (float)n, step);
            var qg = Quantize(g / (float)n, step);
            var qr = Quantize(r / (float)n, step);

            for (var y = by; y < y1; y++)
            for (var x = bx; x < x1; x++)
            {
                var i = (y * width + x) * 4;
                bgra[i] = qb;
                bgra[i + 1] = qg;
                bgra[i + 2] = qr;
            }
        }
    }

    private static byte Quantize(float v, float step) =>
        (byte)Math.Clamp(MathF.Round(v / step) * step + 0.5f, 0f, 255f);
}
