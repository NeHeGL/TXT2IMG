namespace TXT2IMG;

/// <summary>
/// Real comics are printed with Ben-Day halftone dots; image models cannot draw a fine regular dot pattern reliably, so the look is added
/// to the pixels after generation (like the grayscale step for Black &amp; White and the pixel grid for Pixel Art).
/// Dots sit on a 45-degree screen and grow with the local darkness, so shadows and dark areas get printed-dot shading.
/// </summary>
public static class ComicHalftoneFilter
{
    /// <summary>In-place on BGRA bytes; alpha is left alone.</summary>
    public static void Apply(byte[] bgra, int width, int height, int cell = 0, float strength = 0.55f)
    {
        if (cell <= 0) cell = Math.Max(5, (int)Math.Round(Math.Max(width, height) / 100.0));

        // Luminance 0..1, then a box blur (radius = cell) via an integral image = local darkness.
        var lum = new float[width * height];
        for (var i = 0; i < lum.Length; i++)
        {
            var o = i * 4;
            lum[i] = (0.299f * bgra[o + 2] + 0.587f * bgra[o + 1] + 0.114f * bgra[o]) / 255f;
        }

        var integral = new double[(width + 1) * (height + 1)];
        for (var y = 0; y < height; y++)
        {
            double row = 0;
            for (var x = 0; x < width; x++)
            {
                row += lum[y * width + x];
                integral[(y + 1) * (width + 1) + x + 1] = integral[y * (width + 1) + x + 1] + row;
            }
        }

        var cos = MathF.Cos(MathF.PI / 4);
        var sin = MathF.Sin(MathF.PI / 4);
        var keep = 1f - strength;

        for (var y = 0; y < height; y++)
        {
            var y0 = Math.Max(0, y - cell);
            var y1 = Math.Min(height, y + cell + 1);
            for (var x = 0; x < width; x++)
            {
                var x0 = Math.Max(0, x - cell);
                var x1 = Math.Min(width, x + cell + 1);
                var sum = integral[y1 * (width + 1) + x1] - integral[y0 * (width + 1) + x1]
                          - integral[y1 * (width + 1) + x0] + integral[y0 * (width + 1) + x0];
                var mean = (float)(sum / ((x1 - x0) * (y1 - y0)));
                var dark = 1f - mean;
                if (dark <= 0.25f) continue;

                var radius = cell * 0.5f * MathF.Sqrt(Math.Clamp((dark - 0.25f) / 0.75f, 0f, 1f)) * 1.25f;
                var u = x * cos + y * sin;
                var v = -x * sin + y * cos;
                var cu = (MathF.Floor(u / cell) + 0.5f) * cell;
                var cv = (MathF.Floor(v / cell) + 0.5f) * cell;
                var dx = u - cu;
                var dy = v - cv;
                if (dx * dx + dy * dy >= radius * radius) continue;

                var o = (y * width + x) * 4;
                bgra[o] = (byte)(bgra[o] * keep);
                bgra[o + 1] = (byte)(bgra[o + 1] * keep);
                bgra[o + 2] = (byte)(bgra[o + 2] * keep);
            }
        }
    }
}
