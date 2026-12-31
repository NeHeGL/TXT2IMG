namespace TXT2IMG;

/// <summary>One downloadable file: where it lives on disk (relative to the engine store), where it comes from, and its exact size.</summary>
public sealed record EngineFile(string RelativePath, string Url, long Bytes);

/// <summary>
/// A text-to-image model the app can run through stable-diffusion.cpp. Engines share the Qwen3-4B text
/// encoder and the sd.cpp runtime, so adding a second engine only downloads its own model and VAE.
/// <see cref="Model"/> is the 8-bit file; <see cref="SmallModel"/> is the 4-bit file used on cards under
/// <see cref="Engines.SmallModelBelowGigabytes"/> GB (measured: visually the same, about a third less VRAM).
/// </summary>
public sealed record EngineDefinition(
    string Id,
    string DisplayName,
    string Blurb,
    int Steps,
    float Guidance,
    EngineFile Model,
    EngineFile SmallModel,
    EngineFile? Vae,
    long MaxNativePixels,
    long SmallModelMaxNativePixels,
    EngineKind Kind = EngineKind.Flux2,
    string[]? SamplerArgs = null);

/// <summary>How stable-diffusion.cpp is launched for an engine. Flux2 = separate diffusion model + Qwen text encoder + VAE;
/// Sdxl = one all-in-one checkpoint (text encoders and VAE are inside the file).</summary>
public enum EngineKind { Flux2, Sdxl }

public static class Engines
{
    // Cards under this much dedicated VRAM get the 4-bit model files.
    public const double SmallModelBelowGigabytes = 10;

    private const string RuntimeVersion = "master-1171-f93d45b";

    // Vulkan build on Windows and Linux (NVIDIA, AMD and Intel without any vendor SDK), Metal on Apple silicon.
    public static readonly EngineFile Runtime = RuntimeFor(
        OperatingSystem.IsWindows() ? ("win-vulkan-x64", 31_139_756)
        : OperatingSystem.IsMacOS() ? ("Darwin-macOS-26.7.2-arm64", 43_224_837)
        : ("Linux-Ubuntu-26.04-x86_64-vulkan", 44_876_731));

    private static EngineFile RuntimeFor((string Name, long Bytes) build) => new(
        "runtime/runtime.zip",
        $"https://github.com/leejet/stable-diffusion.cpp/releases/download/{RuntimeVersion}/sd-master-f93d45b-bin-{build.Name}.zip",
        build.Bytes);

    // Qwen3-4B (Apache-2.0) is the text encoder.
    public static readonly EngineFile TextEncoder = new(
        "shared/Qwen3-4B-Q4_K_M.gguf",
        "https://huggingface.co/unsloth/Qwen3-4B-GGUF/resolve/main/Qwen3-4B-Q4_K_M.gguf",
        2_497_281_312);

    public static readonly EngineDefinition Klein = new(
        Id: "klein",
        DisplayName: "FLUX.2 Klein",
        Blurb: "Fast and sharp; best all-rounder",
        Steps: 8,
        Guidance: 1.2f,
        Model: new("klein/flux-2-klein-4b-Q8_0.gguf",
            "https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF/resolve/main/flux-2-klein-4b-Q8_0.gguf", 4_300_629_440),
        SmallModel: new("klein/flux-2-klein-4b-Q4_0.gguf",
            "https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF/resolve/main/flux-2-klein-4b-Q4_0.gguf", 2_460_378_560),
        Vae: new("klein/vae.safetensors",
            "https://huggingface.co/black-forest-labs/FLUX.2-klein-4B/resolve/main/vae/diffusion_pytorch_model.safetensors", 168_120_878),
        // Native quality is limited by total pixels, not by the long edge. Measured with 4 prompts x 3 seeds per shape
        // (puppy, portrait, storm scene, group of four): up to 3.7 MP (1920x1920, 2560x1408, 1408x2560) every image was clean;
        // 2560x2560 (6.5 MP) softened hair and faces; 3840x2176 (8.3 MP) smeared everything and drew a two-headed puppy; a 3840x3840
        // square took 13 minutes. Peak VRAM at 3.7 MP is about 7 GB over idle, and 12, 16, 24 and 32 GB cards ran it at the same
        // speed (no spill into system RAM). Bigger pictures come from the Upscale picker.
        MaxNativePixels: 3_750_000,
        // Cards under 10 GB: measured with 8 GB free (4-bit model), 1080p took 9 s but 2560x1408 and 1920x1920 took about
        // 200 s because they spilled into system RAM. So these cards stop at 1080p; Upscale covers anything bigger.
        SmallModelMaxNativePixels: 2_100_000);

    // SDXL: DreamShaper XL Lightning (CreativeML OpenRAIL++-M, commercial use allowed), one 6.9 GB fp16 checkpoint. Settings measured
    // in the style gallery: 6 steps, CFG 2 (3.5 over-bakes a Lightning model), DPM++ 2M with the Karras schedule, drawn at SDXL's
    // native ~1 MP; bigger pictures come from the Upscale picker. There is no 4-bit file, so the 4-bit "small" slot is the same file;
    // measured to fit 8 GB cards at 1 MP. The shared Qwen text encoder is not used.
    public static readonly EngineDefinition Sdxl = new(
        Id: "sdxl",
        DisplayName: "SDXL (DreamShaper)",
        Blurb: "Lighter on the GPU; rich, detailed artwork styles",
        Steps: 6,
        Guidance: 2.0f,
        Model: new("sdxl/DreamShaperXL_Lightning.safetensors",
            "https://huggingface.co/Lykon/dreamshaper-xl-lightning/resolve/main/DreamShaperXL_Lightning.safetensors", 6_939_220_250),
        SmallModel: new("sdxl/DreamShaperXL_Lightning.safetensors",
            "https://huggingface.co/Lykon/dreamshaper-xl-lightning/resolve/main/DreamShaperXL_Lightning.safetensors", 6_939_220_250),
        Vae: null,
        MaxNativePixels: 1_100_000,
        SmallModelMaxNativePixels: 1_100_000,
        Kind: EngineKind.Sdxl,
        SamplerArgs: ["--sampling-method", "dpm++2m", "--scheduler", "karras"]);

    public static readonly EngineDefinition[] All = [Klein, Sdxl];

    public static EngineDefinition ById(string? id) => All.FirstOrDefault(e => e.Id == id) ?? Klein;
}
