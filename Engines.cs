namespace TXT2IMG;

/// <summary>One downloadable file: where it lives on disk (relative to the engine store), where it comes from, and its exact size.</summary>
public sealed record EngineFile(string RelativePath, string Url, long Bytes);

/// <summary>
/// A text-to-image model the app can run through stable-diffusion.cpp. Both engines share the Qwen3-4B text
/// encoder and the sd.cpp runtime, so choosing a second engine only downloads its own model and VAE.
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
    EngineFile Vae,
    int MaxNativeLongEdge);

public static class Engines
{
    // Cards under this much dedicated VRAM get the 4-bit model files.
    public const double SmallModelBelowGigabytes = 10;

    private const string RuntimeVersion = "master-1171-f93d45b";

    // Vulkan build: runs on NVIDIA, AMD and Intel GPUs without any vendor SDK.
    public static readonly EngineFile Runtime = new(
        "runtime/runtime.zip",
        $"https://github.com/leejet/stable-diffusion.cpp/releases/download/{RuntimeVersion}/sd-master-f93d45b-bin-win-vulkan-x64.zip",
        31_139_756);

    // Qwen3-4B (Apache-2.0) is the text encoder for both models.
    public static readonly EngineFile TextEncoder = new(
        "shared/Qwen3-4B-Q4_K_M.gguf",
        "https://huggingface.co/unsloth/Qwen3-4B-GGUF/resolve/main/Qwen3-4B-Q4_K_M.gguf",
        2_497_281_312);

    public static readonly EngineDefinition Klein = new(
        Id: "klein",
        DisplayName: "FLUX.2 Klein",
        Blurb: "Fast and sharp; best all-rounder",
        Steps: 4,
        Guidance: 1.0f,
        Model: new("klein/flux-2-klein-4b-Q8_0.gguf",
            "https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF/resolve/main/flux-2-klein-4b-Q8_0.gguf", 4_300_629_440),
        SmallModel: new("klein/flux-2-klein-4b-Q4_0.gguf",
            "https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF/resolve/main/flux-2-klein-4b-Q4_0.gguf", 2_460_378_560),
        Vae: new("klein/vae.safetensors",
            "https://huggingface.co/black-forest-labs/FLUX.2-klein-4B/resolve/main/vae/diffusion_pytorch_model.safetensors", 168_120_878),
        // Clean up to about 4 MP (2048x2048); faces smear from about 7 MP.
        MaxNativeLongEdge: 2048);

    public static readonly EngineDefinition ZImage = new(
        Id: "zimage",
        DisplayName: "Z-Image Turbo",
        Blurb: "Realistic photos and natural people",
        Steps: 9,
        Guidance: 1.0f,
        Model: new("zimage/z_image_turbo-Q8_0.gguf",
            "https://huggingface.co/leejet/Z-Image-Turbo-GGUF/resolve/main/z_image_turbo-Q8_0.gguf", 6_577_440_704),
        SmallModel: new("zimage/z_image_turbo-Q4_K.gguf",
            "https://huggingface.co/leejet/Z-Image-Turbo-GGUF/resolve/main/z_image_turbo-Q4_K.gguf", 3_864_250_304),
        Vae: new("zimage/vae.safetensors",
            "https://huggingface.co/Tongyi-MAI/Z-Image-Turbo/resolve/main/vae/diffusion_pytorch_model.safetensors", 167_666_902),
        // Measured on "a golden retriever puppy sitting on a wooden porch", 60 seeds per size: 1024x576 and
        // 1536x864 never drew a second dog, 2048x1152 did 4 times in 60. Bigger pictures come from the upscaler.
        MaxNativeLongEdge: 1536);

    public static readonly EngineDefinition[] All = [Klein, ZImage];

    public static EngineDefinition ById(string? id) => All.FirstOrDefault(e => e.Id == id) ?? Klein;
}
