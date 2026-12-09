using System.Diagnostics;
using System.Text;

namespace TXT2IMG;

public sealed record GenerationRequest(
    EngineDefinition Engine,
    string Prompt,
    int Width,
    int Height,
    int Count,
    byte[]? InitImage = null,
    float Strength = 0.62f,
    string Negative = "",
    float? Guidance = null);

public interface IImageGenerator
{
    Task<IReadOnlyList<byte[]>> GenerateAsync(
        GenerationRequest request,
        IProgress<string>? status = null,
        Func<int, byte[], Task>? onImage = null,
        IProgress<double>? fill = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Runs the selected engine (Klein or SDXL) through stable-diffusion.cpp (Vulkan), on a resident sd-server for cards with
/// 10 GB or more (<see cref="SdServerHost"/>), otherwise one sd-cli process per image: the model loads, draws
/// one picture and exits, so the GPU is free again for the upscaler and nothing stays resident between clicks.
/// A click makes <see cref="BatchSize"/> images with different seeds; <c>onImage</c> is awaited after each one, so
/// finishing steps (filters, upscale) run one image at a time and never overlap the next draw on the GPU.
/// </summary>
public sealed class SdCppGenerator : IImageGenerator
{
    public const int BatchSize = 5;

    // Image decode runs in tiles: without this the 2048-pixel decode crashes the runtime (measured).
    internal static readonly string[] CommonArgs = ["--vae-tiling", "--diffusion-fa"];

    public async Task<IReadOnlyList<byte[]>> GenerateAsync(
        GenerationRequest request,
        IProgress<string>? status = null,
        Func<int, byte[], Task>? onImage = null,
        IProgress<double>? fill = null,
        CancellationToken cancellationToken = default)
    {
        var engine = request.Engine;
        if (!EngineStore.IsReady(engine))
        {
            status?.Report("Downloading...");
            var progress = new Progress<(long Downloaded, long Total)>(p =>
            {
                var fraction = p.Total > 0 ? (double)p.Downloaded / p.Total : 0;
                status?.Report($"Downloading {(int)(fraction * 100)}%");
                fill?.Report(fraction);
            });
            await EngineStore.EnsureAsync(engine, progress, cancellationToken);
            fill?.Report(1.0);
        }
        EngineStore.EnsureVcRuntime();

        var workFolder = Path.Combine(Path.GetTempPath(), "TXT2IMG");
        Directory.CreateDirectory(workFolder);

        string? initPath = null;
        if (request.InitImage is not null)
        {
            initPath = Path.Combine(workFolder, $"init-{Guid.NewGuid():N}.png");
            await File.WriteAllBytesAsync(initPath, request.InitImage, cancellationToken);
        }

        try
        {
            var images = new List<byte[]>(request.Count);
            fill?.Report(0.0);
            for (var i = 0; i < request.Count; i++)
            {
                status?.Report(i == 0 ? "Loading..." : $"Generating {i + 1} of {request.Count}");
                var bytes = await RunOneAsync(request, initPath, workFolder, Random.Shared.Next(1, int.MaxValue), cancellationToken,
                    request.InitImage is null ? PersonHints[i % PersonHints.Length] : "");
                images.Add(bytes);
                if (onImage is not null)
                    await onImage(i, bytes);
                fill?.Report((double)images.Count / request.Count);
            }

            return images;
        }
        finally
        {
            if (initPath is not null)
                TryDelete(initPath);
        }
    }

    // The models are distilled, so five seeds of "a portrait of a man" give nearly the same man. For prompts about
    // people, images 2-5 get a short hint that moves age, hair and clothing; image 1 is exactly the user's prompt.
    private static readonly string[] PersonHints =
    {
        "",
        "A different, unique individual from the usual.",
        "A candid, distinctive individual with unusual features.",
        "An uncommon-looking individual of a varied age.",
        "A distinctive individual with unique hair and face.",
    };

    private static readonly System.Text.RegularExpressions.Regex PersonWords = new(
        @"(man|men|woman|women|person|people|portrait|girl|boy|child|children|kid|kids|friends?|family|couple|" +
        @"fisherman|farmer|king|queen|knight|wizard|warrior|lady|guy|baby|grandmother|grandfather|student|dancer|musician|chef)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    private static bool MentionsPerson(string prompt) => PersonWords.IsMatch(prompt);

    private static string FinalPrompt(GenerationRequest request, string promptHint) =>
        promptHint.Length > 0 && MentionsPerson(request.Prompt) ? $"{request.Prompt} {promptHint}" : request.Prompt;

    /// <summary>Model, text encoder, VAE and sampler arguments for an engine (shared by sd-cli and sd-server).</summary>
    internal static List<string> ModelArgs(EngineDefinition engine)
    {
        var args = new List<string>();
        if (engine.Kind == EngineKind.Sdxl)
        {
            // One all-in-one checkpoint: text encoders and VAE are inside it.
            args.AddRange(new[] { "-m", EngineStore.PathOf(EngineStore.ModelFor(engine)) });
        }
        else
        {
            args.AddRange(new[] { "--diffusion-model", EngineStore.PathOf(EngineStore.ModelFor(engine)) });
            args.AddRange(new[] { "--llm", EngineStore.PathOf(Engines.TextEncoder) });
            args.AddRange(new[] { "--vae", EngineStore.PathOf(engine.Vae!) });
        }
        if (engine.SamplerArgs is { Length: > 0 })
            args.AddRange(engine.SamplerArgs);
        return args;
    }

    // Cards with 10 GB or more keep the engine loaded in a resident server (much faster); smaller cards, and any server
    // failure, use one sd-cli process per picture so the GPU is free again between pictures.
    private static async Task<byte[]> RunOneAsync(
        GenerationRequest request, string? initPath, string workFolder, int seed, CancellationToken ct, string promptHint = "")
    {
        if (!EngineStore.UseSmallModel)
        {
            try
            {
                return await SdServerHost.GenerateAsync(request, FinalPrompt(request, promptHint), seed, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // fall through to the one-process path below
            }
        }

        return await RunOneProcessAsync(request, initPath, workFolder, seed, ct, promptHint);
    }

    private static async Task<byte[]> RunOneProcessAsync(
        GenerationRequest request, string? initPath, string workFolder, int seed, CancellationToken ct, string promptHint = "")
    {
        var engine = request.Engine;
        var outPath = Path.Combine(workFolder, $"out-{Guid.NewGuid():N}.png");

        var psi = new ProcessStartInfo(EngineStore.RuntimeExe)
        {
            WorkingDirectory = EngineStore.RuntimeFolder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        // ArgumentList keeps the prompt intact (quotes, punctuation) with no shell quoting involved.
        void Add(params string[] a) { foreach (var s in a) psi.ArgumentList.Add(s); }
        Add(ModelArgs(engine).ToArray());
        // Klein is given no negatives (EngineStyles.BuildNegative returns empty for it), so they are only sent where they act.
        var guidance = request.Guidance ?? engine.Guidance;
        if (request.Negative.Length > 0 && guidance > 1.0f)
            Add("-n", request.Negative);
        Add("-p", FinalPrompt(request, promptHint));
        Add("--cfg-scale", guidance.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("--steps", engine.Steps.ToString());
        Add("-s", seed.ToString());
        Add("-W", request.Width.ToString(), "-H", request.Height.ToString());
        if (initPath is not null)
            Add("-i", initPath, "--strength", request.Strength.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add(CommonArgs);
        Add("-o", outPath);

        using var process = new Process { StartInfo = psi };
        var log = new StringBuilder();
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.AppendLine(e.Data); };

        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync(ct);

            if (process.ExitCode != 0 || !File.Exists(outPath))
                throw new InvalidOperationException(
                    $"The image engine stopped (exit code {process.ExitCode}).\n\n{Tail(log)}");

            return await File.ReadAllBytesAsync(outPath, ct);
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { /* already gone */ }
            throw;
        }
        finally
        {
            TryDelete(outPath);
        }
    }

    private static string Tail(StringBuilder log)
    {
        string text;
        lock (log) text = log.ToString();
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join('\n', lines.TakeLast(6));
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { /* temp file; harmless if it stays */ }
    }
}
