namespace TXT2IMG;

/// <summary>
/// SDXL was trained on ~1 megapixel buckets. Off-bucket sizes (especially far below 1 MP) give soft,
/// crop-like frames; far above it, duplicated subjects. "Native" uses only these trained sizes.
/// All are multiples of 64. VRAM stays flat up to ~1.4 MP (measured), so this is safe on 16 GB
/// when the low-memory options are on (see <see cref="NeedsLowMemory"/>).
/// </summary>
public static class NativeSizes
{
    public static (int Width, int Height) Get(string aspect) => aspect switch
    {
        "Landscape (16:9)" => (1344, 768),
        "Portrait (9:16)" => (768, 1344),
        "Landscape (4:3)" => (1152, 896),
        "Portrait (3:4)" => (896, 1152),
        _ => (1024, 1024),
    };

    /// <summary>
    /// Below this much dedicated VRAM, Native turns on OnnxStack's low-memory options (unload the text
    /// encoders, low-memory decode/compute, tiled VAE). Measured ~6 GB peak vs ~14.6 GB without, same
    /// pixels, ~20% slower. Bigger cards keep everything loaded for speed.
    /// </summary>
    public const double LowMemoryBelowGigabytes = 24;

    public static bool NeedsLowMemory(double dedicatedGigabytes) => dedicatedGigabytes < LowMemoryBelowGigabytes;
}
