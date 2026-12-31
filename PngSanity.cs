namespace TXT2IMG;

/// <summary>
/// Catches blank/near-black PNGs that show up when the GPU driver resets mid-batch at heavy resolutions.
/// </summary>
public static class PngSanity
{
    public static Task<(int Width, int Height)> GetPixelSizeAsync(byte[] pngBytes) => Task.FromResult(Pixels.Size(pngBytes));

    public static Task<bool> IsMostlyBlankAsync(byte[] pngBytes) => Task.Run(() =>
    {
        if (pngBytes.Length < 512)
            return true;

        try
        {
            var (full, width, height) = Pixels.Decode(pngBytes);
            var pixels = Pixels.Resize(full, width, height, 64, 64);

            long sum = 0;
            var samples = 0;
            for (var i = 0; i + 3 < pixels.Length; i += 4)
            {
                sum += (int)(0.114 * pixels[i] + 0.587 * pixels[i + 1] + 0.299 * pixels[i + 2]);
                samples++;
            }

            return samples == 0 || sum / (double)samples < 1.5;
        }
        catch
        {
            return true;
        }
    });
}
