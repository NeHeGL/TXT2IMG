using System.Diagnostics;
using System.Security.Cryptography;

namespace TXT2IMG;

/// <summary>
/// AI upscale after diffusion: Real-ESRGAN x4plus (BSD-3-Clause, official weights) run by the image engine in tiles
/// on the graphics card, then resized to the chosen long edge.
/// </summary>
public static class ImageUpscale
{
    private const string ModelUrl = "https://github.com/xinntao/Real-ESRGAN/releases/download/v0.1.0/RealESRGAN_x4plus.pth";
    private const string ModelSha256 = "4fa0d38905f75ac06eb49a7951b426670021be3018265fd191d2125df9d682f1";
    private const long ModelBytes = 67_040_989;
    private const int Scale = 4;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static string ModelPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TXT2IMG", "Models", "real-esrgan", "RealESRGAN_x4plus.pth");

    /// <summary>Upscales to <paramref name="targetLongEdge"/> px on the long edge. Returns the input if it is already that large.</summary>
    public static async Task<byte[]> UpscaleAsync(byte[] pngBytes, int targetLongEdge, IProgress<string>? status = null, bool pixelArt = false, IProgress<double>? progress = null)
    {
        await Gate.WaitAsync();
        try
        {
            var (src, w, h) = Pixels.Decode(pngBytes);
            if (w == 0 || h == 0 || Math.Max(w, h) >= targetLongEdge)
                return pngBytes;

            double grow = targetLongEdge / (double)Math.Max(w, h);
            int newW = Math.Max(1, (int)Math.Round(w * grow)), newH = Math.Max(1, (int)Math.Round(h * grow));

            // Pixel Art: hard-edged enlargement (blocks stay blocks); the AI model would smooth them away.
            if (pixelArt)
                return Pixels.Encode(Pixels.Resize(src, w, h, newW, newH, nearest: true), newW, newH);

            await EnsureModelAsync(status);
            var (big, bigW, bigH) = Pixels.Decode(await RunEngineAsync(pngBytes, progress));

            return await Task.Run(() =>
            {
                var finalPx = Pixels.Resize(big, bigW, bigH, newW, newH);
                // Real-ESRGAN gives crisp edges but smooths away fine texture (pores, grain, paper fibre).
                // Plain-resize the original to the same size and add back its fine detail on top of the AI result.
                var plainPx = Pixels.Resize(src, w, h, newW, newH);
                AddBackTexture(finalPx, plainPx, newW, newH, grow);
                return Pixels.Encode(finalPx, newW, newH);
            });
        }
        finally
        {
            Gate.Release();
        }
    }

    // sd-cli's upscale mode prints "done/total" as it works through the tiles.
    private static async Task<byte[]> RunEngineAsync(byte[] png, IProgress<double>? progress)
    {
        await EngineStore.EnsureRuntimeAsync();
        var folder = Path.Combine(Path.GetTempPath(), "TXT2IMG");
        Directory.CreateDirectory(folder);
        var id = Guid.NewGuid().ToString("N");
        string input = Path.Combine(folder, $"up-{id}.png"), output = Path.Combine(folder, $"up-{id}-x{Scale}.png");
        try
        {
            await File.WriteAllBytesAsync(input, png);
            var psi = EngineStore.StartInfo(EngineStore.RuntimeExe);
            foreach (var a in new[] { "-M", "upscale", "--upscale-model", ModelPath, "-i", input, "-o", output })
                psi.ArgumentList.Add(a);

            var log = new Queue<string>();
            void Read(string? line)
            {
                if (line is null) return;
                var tiles = System.Text.RegularExpressions.Regex.Match(line, @"\b(\d+)/(\d+)\b");
                if (tiles.Success && int.TryParse(tiles.Groups[2].Value, out var total) && total > 0)
                    progress?.Report(Math.Min(1.0, int.Parse(tiles.Groups[1].Value) / (double)total));
                lock (log)
                {
                    log.Enqueue(line);
                    while (log.Count > 6) log.Dequeue();
                }
            }

            using var process = new Process { StartInfo = psi };
            process.OutputDataReceived += (_, e) => Read(e.Data);
            process.ErrorDataReceived += (_, e) => Read(e.Data);
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0 || !File.Exists(output))
                throw new InvalidOperationException($"The upscaler stopped (exit code {process.ExitCode}).\n\n{string.Join('\n', log)}");
            return await File.ReadAllBytesAsync(output);
        }
        finally
        {
            try { File.Delete(input); File.Delete(output); } catch { /* temp files */ }
        }
    }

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
