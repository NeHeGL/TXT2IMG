using System.Security.Cryptography;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using System.Runtime.InteropServices.WindowsRuntime;

namespace TXT2IMG;

/// <summary>
/// AI upscale after diffusion: Real-ESRGAN x4plus (BSD-3-Clause, official weights exported to ONNX) run in
/// overlapping tiles on DirectML, then Fant-resized to the chosen long edge.
/// </summary>
public static class ImageUpscale
{

    private const string ModelUrl = "https://huggingface.co/SceneWorks/real-esrgan-onnx/resolve/main/real_esrgan_x4.onnx";
    private const string ModelSha256 = "5c586662929cbc686c1a5c38d9c060dbdb4ea5863a1f7672b8c0761e6b89c033";
    private const long ModelBytes = 67_051_616;
    private const int Scale = 4;

    // Small tiles keep the upscaler's extra VRAM low (the image engine is a separate process that has exited by then); 16 px of
    // overlap on each side is discarded so tile seams do not show.
    private const int Tile = 128;
    private const int Pad = 16;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static string ModelPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TXT2IMG", "Models", "real-esrgan", "real_esrgan_x4.onnx");

    /// <summary>Upscales to <paramref name="targetLongEdge"/> px on the long edge. Returns the input if it is already that large.</summary>
    public static async Task<byte[]> UpscaleAsync(byte[] pngBytes, int targetLongEdge, IProgress<string>? status = null, bool pixelArt = false, IProgress<double>? progress = null)
    {
        await Gate.WaitAsync();
        try
        {
            using var input = new InMemoryRandomAccessStream();
            await input.WriteAsync(pngBytes.AsBuffer());
            input.Seek(0);
            var decoder = await BitmapDecoder.CreateAsync(input);
            int w = (int)decoder.PixelWidth, h = (int)decoder.PixelHeight;
            if (w == 0 || h == 0 || Math.Max(w, h) >= targetLongEdge)
                return pngBytes;

            if (pixelArt)
                return await ResizeNearestAsync(decoder, w, h, targetLongEdge);

            await EnsureModelAsync(status);

            var pixelData = await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform(),
                ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
            var src = pixelData.DetachPixelData();

            var big = await Task.Run(() => RunTiles(src, w, h, progress));

            // 4x result -> PNG -> Fant resize to the requested long edge.
            using var bigStream = new InMemoryRandomAccessStream();
            var enc = await BitmapEncoder.CreateAsync(BitmapEncoder.BmpEncoderId, bigStream);
            enc.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)(w * Scale), (uint)(h * Scale),
                decoder.DpiX, decoder.DpiY, big);
            await enc.FlushAsync();
            bigStream.Seek(0);

            var bigDecoder = await BitmapDecoder.CreateAsync(bigStream);
            double k = targetLongEdge / (double)Math.Max(w * Scale, h * Scale);
            var transform = new BitmapTransform
            {
                ScaledWidth = (uint)Math.Max(1, Math.Round(w * Scale * k)),
                ScaledHeight = (uint)Math.Max(1, Math.Round(h * Scale * k)),
                InterpolationMode = BitmapInterpolationMode.Fant,
            };
            var final = await bigDecoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform,
                ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
            var finalPx = final.DetachPixelData();

            // Real-ESRGAN gives crisp edges but smooths away fine texture (pores, grain, paper fibre).
            // Plain-resize the original to the same size and add back its fine detail on top of the AI result.
            var plainPx = (await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore,
                new BitmapTransform { ScaledWidth = transform.ScaledWidth, ScaledHeight = transform.ScaledHeight, InterpolationMode = BitmapInterpolationMode.Fant },
                ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
            await Task.Run(() => AddBackTexture(finalPx, plainPx, (int)transform.ScaledWidth, (int)transform.ScaledHeight,
                scale: targetLongEdge / (double)Math.Max(w, h)));

            using var output = new InMemoryRandomAccessStream();
            var enc2 = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
            enc2.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform.ScaledWidth, transform.ScaledHeight,
                decoder.DpiX, decoder.DpiY, finalPx);
            await enc2.FlushAsync();

            var reader = new DataReader(output.GetInputStreamAt(0));
            var size = (uint)output.Size;
            await reader.LoadAsync(size);
            var result = new byte[size];
            reader.ReadBytes(result);
            return result;
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Pixel Art: hard-edged enlargement (blocks stay blocks); the AI model would smooth them away.</summary>
    private static async Task<byte[]> ResizeNearestAsync(BitmapDecoder decoder, int w, int h, int targetLongEdge)
    {
        var k = targetLongEdge / (double)Math.Max(w, h);
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)Math.Max(1, Math.Round(w * k)),
            ScaledHeight = (uint)Math.Max(1, Math.Round(h * k)),
            InterpolationMode = BitmapInterpolationMode.NearestNeighbor,
        };
        var data = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform,
            ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);

        using var output = new InMemoryRandomAccessStream();
        var enc = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        enc.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform.ScaledWidth, transform.ScaledHeight,
            decoder.DpiX, decoder.DpiY, data.DetachPixelData());
        await enc.FlushAsync();

        var reader = new DataReader(output.GetInputStreamAt(0));
        var size = (uint)output.Size;
        await reader.LoadAsync(size);
        var result = new byte[size];
        reader.ReadBytes(result);
        return result;
    }

    private static byte[] RunTiles(byte[] bgra, int w, int h, IProgress<double>? progress)
    {
        var options = new SessionOptions();
        try { options.AppendExecutionProvider_DML(0); } catch { /* falls back to CPU below */ }
        options.AppendExecutionProvider_CPU();
        using var session = new InferenceSession(ModelPath, options);

        int outW = w * Scale, outH = h * Scale;
        var outPx = new byte[outW * outH * 4];
        int tilesX = (w + Tile - 1) / Tile, tilesY = (h + Tile - 1) / Tile, done = 0;

        for (int ty = 0; ty < h; ty += Tile)
        for (int tx = 0; tx < w; tx += Tile)
        {
            int x0 = Math.Max(0, tx - Pad), y0 = Math.Max(0, ty - Pad);
            int x1 = Math.Min(w, tx + Tile + Pad), y1 = Math.Min(h, ty + Tile + Pad);
            int tw = x1 - x0, th = y1 - y0;

            var t = new DenseTensor<float>(new[] { 1, 3, th, tw });
            var tin = t.Buffer.Span;
            int plane = th * tw;
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                int i = ((y0 + y) * w + (x0 + x)) * 4; // BGRA
                int d = y * tw + x;
                tin[d] = bgra[i + 2] / 255f;
                tin[plane + d] = bgra[i + 1] / 255f;
                tin[2 * plane + d] = bgra[i] / 255f;
            }

            using var res = session.Run(new[] { NamedOnnxValue.CreateFromTensor("input", t) });
            var o = (DenseTensor<float>)res.First().AsTensor<float>();
            var tout = o.Buffer.Span;
            int ow = tw * Scale, oplane = th * Scale * ow;

            int cx0 = tx - x0, cy0 = ty - y0;
            int cw = Math.Min(Tile, w - tx), ch = Math.Min(Tile, h - ty);
            for (int y = 0; y < ch * Scale; y++)
            {
                int srcRow = (cy0 * Scale + y) * ow + cx0 * Scale;
                int dstRow = ((ty * Scale + y) * outW + tx * Scale) * 4;
                for (int x = 0; x < cw * Scale; x++)
                {
                    int s = srcRow + x, d = dstRow + x * 4;
                    outPx[d] = ToByte(tout[2 * oplane + s]);
                    outPx[d + 1] = ToByte(tout[oplane + s]);
                    outPx[d + 2] = ToByte(tout[s]);
                    outPx[d + 3] = 255;
                }
            }

            progress?.Report(++done / (double)(tilesX * tilesY));
        }

        return outPx;
    }

    private static byte ToByte(float v) => (byte)Math.Clamp(v * 255f + 0.5f, 0f, 255f);

    private const float TextureGain = 0.9f;

    /// <summary>ai += gain * (plain - blur(plain)) on B,G,R. Blur radius follows the upscale factor (~3 px at 3.75x).</summary>
    private static void AddBackTexture(byte[] ai, byte[] plain, int w, int h, double scale)
    {
        double sigma = Math.Max(1.0, 0.8 * scale);
        int r = Math.Max(1, (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2)); // 3 box passes ~ gaussian
        var a = (byte[])plain.Clone();
        var b = new byte[plain.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            BoxBlur(a, b, w, h, r, horizontal: true);
            BoxBlur(b, a, w, h, r, horizontal: false);
        }
        Parallel.For(0, h, y =>
        {
            int row = y * w * 4;
            for (int i = row; i < row + w * 4; i += 4)
            for (int c = 0; c < 3; c++)
            {
                float v = ai[i + c] + TextureGain * (plain[i + c] - a[i + c]);
                ai[i + c] = (byte)Math.Clamp(v + 0.5f, 0f, 255f);
            }
        });
    }

    private static void BoxBlur(byte[] src, byte[] dst, int w, int h, int r, bool horizontal)
    {
        int len = horizontal ? w : h, lines = horizontal ? h : w;
        int step = horizontal ? 4 : w * 4, lineStep = horizontal ? w * 4 : 4;
        int window = 2 * r + 1;
        Parallel.For(0, lines, line =>
        {
        for (int c = 0; c < 3; c++)
        {
            int baseIdx = line * lineStep + c;
            int sum = 0;
            for (int k = -r; k <= r; k++)
                sum += src[baseIdx + Math.Clamp(k, 0, len - 1) * step];
            for (int p = 0; p < len; p++)
            {
                dst[baseIdx + p * step] = (byte)((sum + window / 2) / window);
                int add = Math.Min(len - 1, p + r + 1), sub = Math.Max(0, p - r);
                sum += src[baseIdx + add * step] - src[baseIdx + sub * step];
            }
        }
        });
    }

    private static async Task EnsureModelAsync(IProgress<string>? status)
    {
        var path = ModelPath;
        if (File.Exists(path) && new FileInfo(path).Length == ModelBytes)
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        status?.Report("Downloading upscaler...");
        var temp = path + ".part";
        using (var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(10) })
        using (var resp = await http.GetAsync(ModelUrl, System.Net.Http.HttpCompletionOption.ResponseHeadersRead))
        {
            resp.EnsureSuccessStatusCode();
            await using var fs = File.Create(temp);
            await resp.Content.CopyToAsync(fs);
        }

        // The file is a one-time ~64 MB download; refuse anything that is not the exact published weights.
        string hash;
        await using (var fs = File.OpenRead(temp))
            hash = Convert.ToHexString(await SHA256.HashDataAsync(fs)).ToLowerInvariant();
        if (hash != ModelSha256)
        {
            File.Delete(temp);
            throw new InvalidDataException("Upscaler model failed its integrity check; not using it.");
        }

        File.Move(temp, path, overwrite: true);
    }
}
