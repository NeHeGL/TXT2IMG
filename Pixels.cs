using SkiaSharp;

namespace TXT2IMG;

/// <summary>PNG in and out as plain BGRA bytes, the same on every system (Skia, which the interface already uses).</summary>
public static class Pixels
{
    private static SKImageInfo Info(int width, int height) => new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

    public static (int Width, int Height) Size(byte[] png)
    {
        using var data = SKData.CreateCopy(png);
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("Not a picture.");
        return (codec.Info.Width, codec.Info.Height);
    }

    public static (byte[] Bgra, int Width, int Height) Decode(byte[] png)
    {
        var (width, height) = Size(png);
        using var bitmap = SKBitmap.Decode(png, Info(width, height)) ?? throw new InvalidDataException("Not a picture.");
        return (bitmap.Bytes, width, height);
    }

    private static unsafe SKImage Wrap(byte* pixels, int width, int height) =>
        SKImage.FromPixelCopy(Info(width, height), (IntPtr)pixels, width * 4);

    public static unsafe byte[] Encode(byte[] bgra, int width, int height)
    {
        fixed (byte* p = bgra)
        {
            using var image = Wrap(p, width, height);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
    }

    /// <summary>New size: nearest keeps hard edges; otherwise a smooth filter suited to shrinking and enlarging.</summary>
    public static unsafe byte[] Resize(byte[] bgra, int width, int height, int newWidth, int newHeight, bool nearest = false)
    {
        var quality = nearest ? SKFilterQuality.None : newWidth < width ? SKFilterQuality.Medium : SKFilterQuality.High;
        var result = new byte[newWidth * newHeight * 4];
        fixed (byte* p = bgra)
        fixed (byte* q = result)
        {
            using var image = Wrap(p, width, height);
            if (!image.ScalePixels(new SKPixmap(Info(newWidth, newHeight), (IntPtr)q, newWidth * 4), quality))
                throw new InvalidOperationException("Could not resize the picture.");
        }
        return result;
    }
}
