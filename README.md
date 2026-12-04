# TXT2IMG

**2026 Jeff Molofee (NeHe)**

A Windows desktop app (WinUI 3) that turns a text prompt into images on your own GPU — with hand-tuned style presets (oil, anime, pixel, cyberpunk, and more), five variations per run, and one-click copy to the clipboard. No account, no API keys; the only network use is the one-time model download.

---

<p align="center"><img src="app_image.jpg" width="500" alt="Example TXT2IMG output"></p>

---

## Download

Grab the latest build from the [Releases page](https://github.com/NeHeGL/TXT2IMG/releases) — download `TXT2IMG-v1.1.2-windows-x64.zip` (or newer), extract anywhere, and run `TXT2IMG.exe`.

If you don't already have it (most Windows 11 PCs do, from other WinUI apps), install the [Windows App SDK Runtime](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads) first — a small, one-time Microsoft redistributable, same idea as a VC++ Redistributable.

---

## Features

- **Local generation** — prompts and images stay on your PC; the only network use is the one-time model download on first use
- **Two engines, picked in the app** — **FLUX.2 Klein 4B** (Apache-2.0) and **SDXL (DreamShaper XL Lightning)** (OpenRAIL++-M); each downloads on first use, with no sign-in (see [Models](#models))
- **75 style presets** — alphabetized in the dropdown, each with a live description, worded and tested (see [Styles](#styles))
- **Styles that suit the engine** — a few styles only work properly on one engine, so the style list hides the others: Blueprint, Crystal Glass, Lithophane, Silhouette, Stacked Papercut, Stained Glass, Topographic Map, X-Ray, Baroque, Fauvism, Retro Futurism, VHS Analog, Cel-Shaded, Bauhaus Poster, Tilt-Shift Miniature, Storybook Illustration and Coloring Book are Klein-only; Cross-Stitch, Mosaic and Pixel Art are SDXL-only
- **Aspect ratio picker** — Square, Landscape/Portrait 16:9, Landscape/Portrait 4:3 (defaults to Landscape 16:9)
- **Resolution** — real display sizes: **240p, 480p, 720p, 1080p** and **2K**, shown only when the picture stays within the clean native range (about 3.7 megapixels), so 2K appears for 16:9 and 9:16 but not for square or 4:3; larger sizes come from Upscale. The largest sizes were tested with the card limited to 12, 16 and 24 GB of free memory as well as the full 32 GB. Cards under 10 GB (4-bit model) stop at 1080p, because with 8 GB free anything larger spilled into system RAM and took about 200 s instead of 9 s
- **AI upscale** — optional **1080p / 2K / 4K / 8K** long edge, done one image at a time after all five are drawn (one progress bar), using Real-ESRGAN x4plus (BSD-3-Clause) on your GPU; sharper edges, hair and fabric, with fine texture added back; the 64 MB model downloads once on first use
- **Generates 5 variations per prompt** so you can pick the best result in one pass
- **"New Variation" button** — image-to-image tweak of the selected result (same prompt/layout, new details)
- **Model download progress** — first-use download fills the **Generate** button with percent; downloads resume if interrupted
- **Copy to clipboard or save as PNG** — save suggests a filename that includes the panel number and style, e.g. `fairy-with-wings-2-icon.png`; PNGs also embed the prompt and style as metadata

---

## Usage

1. Type a prompt and press Enter (or click **Generate**)
2. Pick a **Style** and an **Aspect Ratio** — the panel next to the results describes the selected style
3. Pick **Resolution** (default 1080p) and optionally **Upscale** (1080p / 2K / 4K / 8K) for export size
4. Click any of the 5 results to preview it; use **"New Variation"** on a keeper for another take
5. **Copy to Clipboard** or **Save as PNG**

---

## Styles

The style presets are the heart of this app. Each style is a short, plain-language description added after your prompt, written and tested separately for each model, because the two read style words differently. The paper-craft styles are phrased as "an artwork made entirely of paper" so the whole picture is made of paper rather than a photograph of a paper object.

- **Painterly & traditional media** — **Oil Painting**, **Soft Oil**, **Graphic Oil**, **Watercolor**, **Claymation**, **Ink Wash**, **Impressionist**, **Pointillism**, **Tribal**, **Zentangle**, **Etching**, **Cave Painting**, **Greek Vase Painting**, **Marker Illustration**, **Pencil Sketch**, **Colored Pencil**, **Crayon Drawing**, **Chalk Pastel**, **Gouache Painting**, **Linocut**, **Scratchboard**.
- **Illustration & comics** — **Cartoon**, **Anime**, **Comic Book**, **Fantasy Art**, **Dark Fantasy**, **Horror**, **Rotting**, **Surrealism**, **Psychedelic Poster**, **Pop Art**, **Line Art**, **Silhouette**, **Art Nouveau**.
- **Graphic & digital / craft** — **Icon**, **Pixel Art**, **3D Render**, **Cyberpunk**, **Steampunk**, **Origami**, **Paper Quilling**, **Paper Cut Collage**, **Papercut Shadow Box**, **Stacked Papercut**, **Stained Glass**, **Mosaic**, **Felt Craft**, **Embroidery**, **Cross-Stitch**, **Batik**, **Crystal Glass**, **Porcelain**, **Lithophane**, **Low Poly**, **Voxel Art**, **Blueprint**, **Topographic Map**, **X-Ray**.
- **Photographic** — **Photorealistic**, **Greyscale**, **Vintage Photo**, **Film Noir**.
- **None** — no style at all, letting the model interpret your prompt on its own.

---

## Models

Two open models run locally through [stable-diffusion.cpp](https://github.com/leejet/stable-diffusion.cpp) (Vulkan). **FLUX.2 Klein 4B** (4 steps, sharp, strong prompt following) is about 7 GB, and cards under 10 GB of VRAM get the 4-bit file. **SDXL (DreamShaper XL Lightning)** (6 steps, rich detailed artwork styles) is one 6.9 GB file that includes its own text encoders and VAE, drawn at about 1 MP (bigger pictures come from the Upscale picker). Each downloads the first time you pick it and generate, into `%LocalAppData%\TXT2IMG\Engines\`, with no account or login.

Everything the app downloads is free to use, with no gated download or sign-in: Klein 4B (Apache-2.0), the Qwen3-4B text encoder (Apache-2.0), stable-diffusion.cpp (MIT), the Real-ESRGAN upscaler (BSD-3-Clause) and DreamShaper XL Lightning (CreativeML OpenRAIL++-M, which allows commercial use but carries use-based restrictions, unlike the others). Models with a non-commercial license were left out on purpose.

Measured on an RTX 5090: 1080p takes about 7 seconds an image, 2K about 10, using about 7 GB of video memory at the largest clean size. The largest clean sizes ran at the same speed with the card limited to 24, 16 and 12 GB of free memory, and nothing spilled into system RAM.

---

## Design notes

- **Native size is limited by total pixels, about 3.7 MP.** Tested on four prompt types (animal, portrait, scene, group) at three aspect ratios: up to 3.7 MP (1920², 2560×1408, 1408×2560) every image was clean; at 6.5 MP (2560²) hair and faces soften; at 8.3 MP (3840×2176) everything smears and a subject can double. The picker therefore offers only sizes inside that budget for the chosen aspect ratio, and **Upscale** produces 2K, 4K and 8K.
- **A resident engine server on cards with 10 GB or more.** The selected engine stays loaded in a stable-diffusion.cpp server until you close the app or switch engines (Klein 3.3 s to 0.9 s per 640 px picture and SDXL 5.9 s to 2.4 s per 1024 px picture on an RTX 5090, pixel-identical output). It is tied to a Windows job object so it can never outlive the app, and a failed or hung server is restarted and the picture retried, then drawn with a one-process-per-image run as a last resort. Cards under 10 GB always use one process per image, so the GPU is free for the upscaler between pictures.
- **The look is part of the pixels for some styles.** Greyscale, Film Noir, Zentangle, Pencil Sketch and Scratchboard are converted to true grayscale, Blueprint keeps everything blue and white, Pixel Art gets a real pixel grid, Comic Book gets Ben-Day halftone dots, and Line Art is reduced to outlines, because prompts alone do not enforce those looks.
- **Single centered Preview** — generation is text + style; **"New Variation"** is a separate, targeted image-to-image pass on a finished result.

---

## What's new (unreleased)

- **Engines.** OnnxStack is removed; both engines now run through stable-diffusion.cpp, downloaded on first use: **FLUX.2 Klein 4B** and **SDXL (DreamShaper XL Lightning)**. Z-Image Turbo was tried and dropped because its VAE comes from a model with a non-commercial license.
- **Resolution picker uses real display sizes** (240p to 2K), limited by a measured pixel budget; 4K and 8K come from Upscale. People prompts get a small per-image variation hint so the five results differ more.
- **Style set re-tested.** Styles that could not be made consistent were cut (Low Poly, Concept Art, Colorful Vector, Minimalist, Minecraft); the rest were reworded and checked on Klein.
- **Finishing steps** for Greyscale, Film Noir, Zentangle, Pencil Sketch, Scratchboard (grayscale), Blueprint (blue and white only), Pixel Art (real pixel grid), Comic Book (halftone dots) and Line Art (outlines only).
- **Upscaler** rebuilt around Real-ESRGAN with texture add-back instead of a plain resize.

## What's new in v1.1.2

- **Resolution picker** — **768** (fast), **896** (sharper) or **Native** (~1 MP trained sizes).
- **Large-GPU denoise** — cards with enough dedicated VRAM automatically use a stronger step/CFG recipe at **896** (same pixel size).
- **AI upscale** — optional 1080p / 2K / 4K via Real-ESRGAN x4plus ONNX after each image for preview/save/clipboard.
- **Added "New Variation" button** — img2img variation of the selected result (same stored prompt/layout, new details).
- **Model download progress** — first-run download fills the **Generate** button with percent; status text cycles yellow notice → green download message → **"New Variation"** hint; downloads resume if interrupted.
- **Blank-image detection** — skips/report empty outputs after generation or variation.

## What's new in v1.1.1

- **More styles** — **Film Noir**, **Impressionist**, **Pointillism**, **Pop Art**, **Steampunk**, plus StyleSelectorXL papercraft / geometric / ink presets (**Line Art**, **Origami**, **Paper Quilling**, **Paper Cut Collage**, **Papercut Shadow Box**, **Silhouette**, **Stacked Papercut**, **Tribal**, **Zentangle**, **Ink Wash**). See [Styles](#styles).
- **Style recipe tuning** — subject fences where XL templates drifted (e.g. **Tribal** wallpaper-only outputs).
- **Style dropdown** — ComboBox wheel-scroll and top-align polish (one style per notch; opens aligned to the control).

## What's new in v1.1.0

- **Style expansion** — core v1.1.0 styles and first StyleSelectorXL / DreamStudio trial batch. See [Styles](#styles).
- **Retuned existing styles** — **Anime**, **Oil Painting**, **Pixel Art**, **Watercolor**, **Comic Book**, and **Fantasy Art** got stronger recipes and neighbor-fencing negatives. **Dark Fantasy** keeps the older muted fantasy look; **Soft Oil** keeps the gentler former Oil Painting feel; **Graphic Oil** is the hard palette-knife lane.
- **Styles alphabetized** in the dropdown; the selected item no longer gets a competing highlight fill (hover shows what a click will pick).
- **Greyscale** enforces grayscale on the output pixels, since the model leaks color from prompts and lighting alone.
- **DreamShaper-only** — SDXL Base / model picker removed; DreamShaper is the sole engine.
- **Reference photo panel removed** — free-form photo edits were unreliable; see [Design notes](#design-notes). (The **"New Variation"** button in v1.1.2 is a different, result-only path.)
- **Photorealistic and Cel-Shaded removed** — Photorealistic overlapped the photo-oriented lanes; Cel-Shaded overlapped Cartoon/Anime and was inconsistent.
- **Seed readout and "keep this + 4 new" variation button removed** — generation still batches 5 varied results per prompt.
- **Layout** — single centered Preview; defaults to Landscape 16:9.
- **Style uniqueness pass** — neighbor-targeted negatives plus an anti "red-and-black poster" collapse.
- **Fixed occasional GPU hang (`DXGI_ERROR_DEVICE_HUNG`) mid-batch** — baseline resolution lowered to 768.
- **Fixed anatomy artifacts** — broader negatives and more inference steps (8 → 12, with a boost on non-square aspects).
- **Fixed non-square aspects reintroducing anatomy/GPU-hang risk** — long edge capped at the model's native resolution.
- **Fixed flat/vector styles occasionally rendering photorealistic** — scoped guidance-scale increase.
- **Style dropdown mouse-wheel scrolling** — one style per notch (workaround for [microsoft-ui-xaml#8764](https://github.com/microsoft/microsoft-ui-xaml/issues/8764)).
- **Fixed result thumbnails / style description overflowing** on Landscape/Portrait.

---

## Requirements

- Windows 10/11 x64 and a GPU with Vulkan support (NVIDIA, AMD or Intel). 16 GB of video memory is the design target; cards with less than 10 GB automatically get the smaller 4-bit model files.
- About 8 to 12 GB of free disk per model (the first-run download is one-time and resumes if interrupted).
- [Windows App SDK Runtime](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads) 1.7+ (one-time install, see Download above)

---

## Building from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) with the Windows App SDK workload.

**To produce a distributable `.exe`** (the same self-contained build used for GitHub Releases), run **`build.bat`** from the project root — it publishes a Release, self-contained `win-x64` build to `publish\TXT2IMG.exe`.

**For development** (debugging in Visual Studio), open `TXT2IMG.csproj`, or from a terminal:

```bat
dotnet build TXT2IMG.csproj
```

It targets `net8.0-windows10.0.19041.0` with WinUI 3.

---

## Project layout

- [Program.cs](Program.cs) / [App.xaml](App.xaml) / [App.xaml.cs](App.xaml.cs) — application entry point and Windows App SDK bootstrap
- [MainWindow.xaml](MainWindow.xaml) / [MainWindow.xaml.cs](MainWindow.xaml.cs) — main UI and generation flow
- [Engines.cs](Engines.cs) — the model catalog, file URLs, sizes and the native pixel budget
- [EngineStore.cs](EngineStore.cs) — first-use download (resumable, size-checked) of the runtime, text encoder and model
- [SdCppGenerator.cs](SdCppGenerator.cs) — runs stable-diffusion.cpp, one process per image (txt2img and img2img variation)
- [EngineStyles.cs](EngineStyles.cs) — per-style wording for each model
- [GpuCapabilitiesProbe.cs](GpuCapabilitiesProbe.cs) — dedicated VRAM, to choose the 8-bit or 4-bit model files
- [ImageUpscale.cs](ImageUpscale.cs) — Real-ESRGAN x4plus tiled upscale with texture add-back
- [PngGrayscale.cs](PngGrayscale.cs) / [PixelArtFilter.cs](PixelArtFilter.cs) / [ComicHalftoneFilter.cs](ComicHalftoneFilter.cs) / [LineArtFilter.cs](LineArtFilter.cs) (with their `Png*.cs` wrappers) — the per-style finishing steps applied to the pixels
- [PngSanity.cs](PngSanity.cs) / [PngTextChunk.cs](PngTextChunk.cs) — blank-image detection, PNG size helpers and metadata
- [CrashLog.cs](CrashLog.cs) — fatal-error logging
- [build.bat](build.bat) — Release publish to `publish\TXT2IMG.exe`

---

## Author

2026 Jeff Molofee (NeHe)

---

## Credits

The model and the runtime are open source and credited under [Models](#models). Style wording was developed and tested here, one prompt at a time, against the model.

- [FLUX.2 klein 4B](https://huggingface.co/black-forest-labs/FLUX.2-klein-4B) (Black Forest Labs, Apache-2.0) and the [GGUF conversion](https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF).
- [Qwen3-4B](https://huggingface.co/unsloth/Qwen3-4B-GGUF) text encoder (Apache-2.0).
- [DreamShaper XL Lightning](https://huggingface.co/Lykon/dreamshaper-xl-lightning) (Lykon, CreativeML OpenRAIL++-M), built on SDXL by Stability AI.
- [stable-diffusion.cpp](https://github.com/leejet/stable-diffusion.cpp) (MIT) runs the model.
- [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) x4plus (BSD-3-Clause) for the upscale.
