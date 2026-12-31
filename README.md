# TXT2IMG

## Easy setup (from the source code)

Download the source (**Code**, then **Download ZIP**) and unzip it. Then:

- **Windows:** double-click `setup.bat`.
- **Linux and macOS:** run `sh setup.sh`.

A small window offers **Start app**, **Build single program** and **Add shortcuts**. It installs what is needed, and asks before installing Python or other tools.
The menu itself runs on Python; if you only want to build, you can run the build script directly instead.

**2026 Jeff Molofee (NeHe)**

**Type a sentence. Get five pictures. Two world-class AI models, one simple app.**

Runs on Windows, Linux and macOS. **Windows** is tested most. **Linux** is tested on Ubuntu, but not yet with a graphics card. **macOS** is untested.

TXT2IMG turns a text prompt into images on your own graphics card, with 76 hand-tuned art styles, one-click upscaling to 8K, and a choice between two very different image models, **FLUX.2 Klein** and **SDXL**, one dropdown apart. No account, no API keys, no Python, no command line, no cloud. Download, extract, run.

---

<p align="center"><img src="app_image.jpg" width="640" alt="TXT2IMG: prompt, model, style, aspect ratio, resolution and upscale controls above a large preview and five results"></p>

<p align="center"><b>Two models, one app. Every picture below was made in TXT2IMG, one prompt per tile.</b></p>

<table>
  <tr>
    <td align="center" width="50%"><b>FLUX.2 Klein</b><br>sharp, precise, convincing materials<br><img src="docs/showcase-klein.jpg" alt="Sixteen FLUX.2 Klein images in different styles: X-ray dog, wax fruit bowl, voxel lighthouse, underwater girl, tilt-shift town, felt boat, embroidered fisherman, glass fruit bowl and more"></td>
    <td align="center" width="50%"><b>SDXL</b><br>rich, painterly, dramatic<br><img src="docs/showcase-sdxl.jpg" alt="Sixteen SDXL images in different styles: X-ray dog, wax fruit bowl, voxel lighthouse, underwater girl, felt boat, stained glass lighthouse, lithophane bear and more"></td>
  </tr>
</table>

---

## Download and go

1. Grab the latest `TXT2IMG-…-windows-x64.zip` from the [Releases page](https://github.com/NeHeGL/TXT2IMG/releases).
2. Extract it anywhere and run `TXT2IMG.exe`.
3. Type a prompt and press **Enter**.

That is the whole setup. The first time you pick a model, the app downloads it for you (with a progress bar on the **Generate** button, and it resumes if interrupted). There is nothing else to install, no sign-in, and no gated downloads. After that, everything runs offline on your PC; your prompts and pictures never leave it.

---

## Two models, one app

Most image generators make you pick one model and live with its personality. TXT2IMG ships with two, and switching is a single dropdown, with the same prompt, the same styles and the same buttons.

| | **FLUX.2 Klein 4B** | **SDXL (DreamShaper XL Lightning)** |
|---|---|---|
| **Think of it as** | The sharp all-rounder | The rich, painterly artist |
| **Strengths** | Follows your sentence closely, clean detail, convincing materials (wax, glass, felt, thread, paper, stone) | Lush detail, dramatic lighting, expressive painted and illustrated looks, great poster-style art |
| **Style set** | 74 styles | 73 styles |
| **License** | Apache-2.0 | CreativeML OpenRAIL++-M |
| **Download** | about 5 GB (4-bit) or 7 GB (8-bit) | one 6.9 GB file |

The same prompt looks genuinely different on each engine, so when one model misses, the other often nails it. Each style is worded and tested separately for each model, because the two read style words differently.

See the pictures at the top of this page: the same sixteen ideas, drawn once by each model.

---

## Features

- **Simple by design** — one prompt box, a few dropdowns, one **Generate** button. Pick a model, a style, a shape and a size. That's it.
- **Two engines, picked in the app** — FLUX.2 Klein and SDXL, each downloaded on first use only if you choose it
- **76 hand-tuned style presets** — alphabetized, each with a live description of what it does (see [Styles](#styles))
- **Five variations per prompt** so you can pick the best one in a single pass
- **Runs on 8 GB to 32 GB graphics cards** — tested across that whole range; smaller cards automatically get a smaller (4-bit) Klein file, larger cards use the full one (see [Requirements](#requirements))
- **Fast** — a resident engine server keeps the model loaded between pictures (Klein about 0.9 s per 640 px picture, SDXL about 2.4 s per 1024 px picture on an RTX 5090, output identical to one-shot runs)
- **Real display sizes** — **240p, 480p, 720p, 1080p and 2K**, offered only where the picture stays clean for the chosen aspect ratio
- **AI upscale to 1080p / 2K / 4K / 8K** — optional, one picture at a time on your GPU with Real-ESRGAN, with fine texture added back so it looks sharp, not smeared
- **Aspect ratios** — Square, Landscape and Portrait 16:9, Landscape and Portrait 4:3
- **"New Variation"** — another take on the picture you like, same idea with new details
- **Copy or save** — copy to the clipboard or save as PNG; the filename includes the panel number and style, and the prompt and style are embedded in the PNG
- **Private and offline** — the only network use is the one-time model download

---

## Usage

1. Type a prompt and press **Enter** (or click **Generate**)
2. Pick a **Model**, a **Graphics style** and an **Aspect ratio**; the panel next to the results describes the selected style
3. Pick a **Resolution** (default 1080p) and, if you like, an **Upscale** size (1080p, 2K, 4K or 8K)
4. Click any of the five results to preview it; use **New Variation** on a keeper for another take
5. **Copy to Clipboard** or **Save as PNG**

---

## Styles

The style presets are the heart of this app. Each style is a short, plain-language description added after your prompt, written and tested against each model. The craft styles are phrased as "an artwork made entirely of paper (or thread, or glass…)" so the whole picture is made of that material, not a photograph of a paper object.

- **Painting & drawing** — Oil Painting, Soft Oil, Graphic Oil, Baroque, Impressionist, Fauvism, Pointillism, Watercolor, Gouache Painting, Ink Wash, Ukiyo-e Woodblock, Chalk Pastel, Pencil Sketch, Colored Pencil, Crayon Drawing, Marker Illustration, Etching, Linocut, Scratchboard, Zentangle, Cave Painting, Greek Vase Painting, Tribal, Line Art, Coloring Book
- **Illustration & fantasy** — Cartoon, Anime, Comic Book, Storybook Illustration, Pop Art, Psychedelic Poster, Art Nouveau, Bauhaus Poster, Retro Futurism, Silhouette, Icon, Fantasy Art, Dark Fantasy, Horror, Rotting, Surrealism, Bioluminescent Botanical Surrealism
- **Craft & sculpture** — Claymation, Origami, Paper Cut Collage, Paper Quilling, Paper Sculpture, Papercut Shadow Box, Stacked Papercut, Felt Craft, Embroidery, Cross-Stitch, Batik, Mosaic, Stained Glass, Crystal Glass, Porcelain, Lithophane, Wax Sculpture
- **Digital & technical** — 3D Render, Low Poly, Voxel Art, Pixel Art, Cyberpunk, Sci-Fi Tech, Steampunk, Blueprint, Topographic Map, X-Ray
- **Photographic** — Photorealistic, Greyscale, Film Noir, Vintage Photo, VHS Analog, Tilt-Shift Miniature, Underwater
- **None** — no style at all; the model interprets your prompt on its own

A few styles only work properly on one engine, so the list hides them on the other: **Stacked Papercut, Topographic Map and X-Ray** are Klein-only, and **Cross-Stitch and Pixel Art** are SDXL-only.

---

## Models

Two open models run locally through [stable-diffusion.cpp](https://github.com/leejet/stable-diffusion.cpp) (Vulkan), so they work on NVIDIA, AMD and Intel graphics cards with no vendor SDK.

- **FLUX.2 Klein 4B** — 8 steps at CFG 1.2: sharp, with strong prompt following. About 7 GB for the full 8-bit model; cards under 10 GB of video memory automatically get the 4-bit file (about 5 GB in total), which is visually the same.
- **SDXL (DreamShaper XL Lightning)** — 6 steps: rich, detailed artwork. One 6.9 GB file with its own text encoders and VAE, drawn at about 1 megapixel (bigger pictures come from Upscale).

Each model downloads the first time you pick it and generate, into `%LocalAppData%\TXT2IMG\Engines\` (`~/.local/share/TXT2IMG` on Linux), with no account or login.

Everything the app downloads is free to use: Klein 4B (Apache-2.0), the Qwen3-4B text encoder (Apache-2.0), stable-diffusion.cpp (MIT), the Real-ESRGAN upscaler (BSD-3-Clause) and DreamShaper XL Lightning (CreativeML OpenRAIL++-M, which allows commercial use but carries use-based restrictions, unlike the others). Models with a non-commercial license were left out on purpose.

Measured on an RTX 5090: 1080p takes about 7 seconds a picture and 2K about 10, using about 7 GB of video memory at the largest clean size. The largest sizes ran at the same speed with the card limited to 24, 16 and 12 GB of free memory, and nothing spilled into system RAM.

---

## Design notes

- **Native size is limited by total pixels, about 3.7 MP.** Tested on four prompt types (animal, portrait, scene, group) at three aspect ratios: up to 3.7 MP every picture was clean; at 6.5 MP hair and faces soften; at 8.3 MP everything smears and a subject can double. The picker therefore offers only sizes inside that budget for the chosen aspect ratio, and **Upscale** produces 2K, 4K and 8K.
- **Built for 8 GB cards too.** With 8 GB free, anything above 1080p spilled into system RAM and took about 200 s instead of 9 s, so cards under 10 GB stop at 1080p and use the 4-bit model; Upscale covers bigger sizes. Those cards run one process per picture, so the GPU is free for the upscaler between pictures.
- **A resident engine server on cards with 10 GB or more.** The selected engine stays loaded until you close the app or switch engines (Klein 3.3 s to 0.9 s per 640 px picture, SDXL 5.9 s to 2.4 s per 1024 px picture, pixel-identical output). It is stopped when the app closes, and a failed or hung server is restarted and the picture retried.
- **Klein runs 8 steps at CFG 1.2**, which gave noticeably fewer extra limbs and tails than the faster 4-step setting. SDXL has per-style guidance and short per-style negative prompts where they measurably help.
- **The look is part of the pixels for some styles.** Greyscale, Film Noir, Zentangle, Pencil Sketch and Scratchboard are converted to true grayscale, Blueprint keeps everything blue and white, Pixel Art gets a real pixel grid, Comic Book gets Ben-Day halftone dots, and Line Art is reduced to outlines, because prompts alone do not enforce those looks.
- **People prompts vary.** When your prompt is about people, each of the five results gets a small hint about age, hair and clothing so the set is not five copies of one person.

---

## What's new

### v3.0.1

- **Fixed:** the first-use message no longer reads "~0.0 GB" when only a small download is missing.

### v3.0.0

- **One app for Windows, Linux and macOS**, with the interface rebuilt in [Avalonia](https://avaloniaui.net/). The Windows download is now one program plus the Microsoft runtime files.
- **Upscale** now runs in the image engine itself, on the graphics card on every system. It downloads a new 64 MB model the first time.
- **Fixed:** switching to SDXL no longer drops the resolution to 240p.

### v2.0.7

- The Visual C++ runtime now comes with the download and is placed next to the image engine, so pictures generate on PCs that never installed the Visual C++ Redistributable (before, the engine could not start there).

### v2.0.6

- The Windows App SDK runtime now comes inside the download, so TXT2IMG starts on any Windows 10 or 11 PC without installing anything first.

### v2.0.5

- Updated the Windows App SDK to 2.7, ONNX Runtime (used by Upscale) to 1.24.4 and Vortice.DXGI to 3.8.3. If TXT2IMG does not start, install the latest [Windows App SDK Runtime](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads) (2.7 or later).

### v2.0.4

- Build clean-up: the engine's command-line arguments are built from plain arrays, which the Windows App SDK trimming tools fully support (no change in how the app works).

### v2.0.3

- Updated from .NET 8 to .NET 10 LTS. .NET 8 support ended on 2026-11-10; the download still includes everything it needs, so there is nothing new to install.

### v2.0.0

This release is a rebuild of the engine under the same simple app:

- **Added FLUX.2 Klein 4B** next to SDXL, and replaced the old ONNX runtime with stable-diffusion.cpp (Vulkan) for both. You pick the model in the app and it downloads on first use.
- **76 styles, up from 39.** New: Baroque, Fauvism, Retro Futurism, VHS Analog, Bauhaus Poster, Tilt-Shift Miniature, Storybook Illustration, Coloring Book, Underwater, Sci-Fi Tech, Ukiyo-e Woodblock, Vintage Photo, Voxel Art, Wax Sculpture, X-Ray, Cave Painting, Greek Vase Painting, Marker Illustration, Etching, Lithophane, Porcelain, Batik, Cross-Stitch, Crystal Glass, Mosaic, Topographic Map, Stained Glass, Blueprint, Paper Sculpture, Bioluminescent Botanical Surrealism, Horror, Rotting, Surrealism, Chalk Pastel, Colored Pencil, Crayon Drawing, Gouache Painting, Graphic Oil, Soft Oil, Linocut, Scratchboard, Embroidery, Felt Craft, Claymation, Photorealistic, 3D Render, Cartoon, Anime and more. Every style was reworded and re-tested on both engines. Black & White became **Greyscale**. Removed because they could not be made consistent: Cubist, Kirigami, Minecraft, Minimalist, Concept Art, Colorful Vector and Futuristic.
- **Styles that suit the engine** — each model hides the few styles it cannot draw convincingly.
- **Speed** — a resident engine server keeps the model loaded between pictures, about 2.5 to 3.5 times faster per picture with identical output.
- **Tested from 8 GB to 32 GB of video memory** — smaller cards get the 4-bit Klein file and sensible size limits automatically; large cards get the full-quality model.
- **Real display sizes** (240p to 2K) chosen by a measured pixel budget, replacing the old 768/896 picker.
- **Upscaling rebuilt** around Real-ESRGAN with texture add-back, to 1080p, 2K, 4K or 8K.
- **Finishing steps** for Greyscale, Film Noir, Zentangle, Pencil Sketch, Scratchboard, Blueprint, Pixel Art, Comic Book and Line Art.
- **Resumable model downloads** with progress on the Generate button.

Earlier releases (v1.1.x) added the style system, the "New Variation" button, blank-image detection and the first upscaler; see the [Releases page](https://github.com/NeHeGL/TXT2IMG/releases).

---

## Requirements

- Windows 10 or 11 (x64) and a graphics card with Vulkan support (NVIDIA, AMD or Intel). Tested from **8 GB to 32 GB** of video memory; 16 GB is the design target, and cards under 10 GB automatically get the smaller 4-bit Klein file.
- Linux (x86-64) with a Vulkan graphics driver; the engine download is built for Ubuntu 26.04. Or an Apple silicon Mac (untested).
- About 8 to 12 GB of free disk per model (a one-time download that resumes if interrupted).

---

## Help make it better

TXT2IMG is a one-person project and it gets better with other people's eyes.

- **Made a cool style?** If you have a style that works well, send it over and I will test it on both engines and consider adding it, with credit. A good style is a short plain-language description plus a prompt or two that shows it off.
- **Fixed a bug or improved something?** Pull requests are very welcome. If you can make the program faster, simpler or more reliable, please reach out.
- **Found a problem or have an idea?** [Open an issue](https://github.com/NeHeGL/TXT2IMG/issues) with what you typed, the model and style you picked, and your graphics card; that is usually enough to reproduce it.

---

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

**Windows:** run **`build_windows.bat`** (the same build used for GitHub Releases). The program is `publish\TXT2IMG.exe`.

**Linux and macOS:**

```sh
sh build_linux.sh    # Linux; on Ubuntu and Debian it installs what is missing
sh build_mac.sh      # macOS, untested
```

Then run `./TXT2IMG`.

---

## Project layout

- [Program.cs](Program.cs) — application entry point
- [MainWindow.cs](MainWindow.cs) — main UI and generation flow
- [Clipboard.cs](Clipboard.cs) — copying a picture, for each system
- [Pixels.cs](Pixels.cs) — reading, resizing and writing PNG pixels
- [Engines.cs](Engines.cs) — the model catalog: file URLs, sizes, steps, guidance and the native pixel budget
- [EngineStore.cs](EngineStore.cs) — first-use download (resumable, size-checked) of the runtime, text encoder and model
- [SdServerHost.cs](SdServerHost.cs) — the resident stable-diffusion.cpp server (kept loaded between pictures)
- [SdCppGenerator.cs](SdCppGenerator.cs) — generation requests, the one-process-per-picture fallback, and img2img variation
- [EngineStyles.cs](EngineStyles.cs) — per-style wording, per-engine overrides, negatives and guidance
- [GpuCapabilitiesProbe.cs](GpuCapabilitiesProbe.cs) — dedicated video memory, to choose the 8-bit or 4-bit Klein file
- [ImageUpscale.cs](ImageUpscale.cs) — Real-ESRGAN x4plus tiled upscale with texture add-back
- [PngGrayscale.cs](PngGrayscale.cs) / [PngBlueprint.cs](PngBlueprint.cs) / [PngPixelate.cs](PngPixelate.cs) / [PngHalftone.cs](PngHalftone.cs) / [PngLineArt.cs](PngLineArt.cs) (with [PixelArtFilter.cs](PixelArtFilter.cs), [ComicHalftoneFilter.cs](ComicHalftoneFilter.cs) and [LineArtFilter.cs](LineArtFilter.cs)) — the per-style finishing steps applied to the pixels
- [PngSanity.cs](PngSanity.cs) / [PngTextChunk.cs](PngTextChunk.cs) — blank-image detection, PNG size helpers and metadata
- [CrashLog.cs](CrashLog.cs) — fatal-error logging
- [build_windows.bat](build_windows.bat) — Release publish to `publish\TXT2IMG.exe`
- [build_linux.sh](build_linux.sh) / [build_mac.sh](build_mac.sh) — the same for Linux and macOS

---

## Author

2026 Jeff Molofee (NeHe)

---

## Credits

The models and the runtime are open source and credited here. Style wording was developed and tested one prompt at a time against both models.

- [FLUX.2 klein 4B](https://huggingface.co/black-forest-labs/FLUX.2-klein-4B) (Black Forest Labs, Apache-2.0) and the [GGUF conversion](https://huggingface.co/leejet/FLUX.2-klein-4B-GGUF).
- [Qwen3-4B](https://huggingface.co/unsloth/Qwen3-4B-GGUF) text encoder (Apache-2.0).
- [DreamShaper XL Lightning](https://huggingface.co/Lykon/dreamshaper-xl-lightning) (Lykon, CreativeML OpenRAIL++-M), built on SDXL by Stability AI.
- [stable-diffusion.cpp](https://github.com/leejet/stable-diffusion.cpp) (MIT) runs the models.
- [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) x4plus (BSD-3-Clause) for the upscale.

## License

Licensed under the **GNU General Public License v3.0** (GPL-3.0). Free to use and change; if you share a modified version, you must share its source under the same license. See [LICENSE](LICENSE).

© 2026 Jeff Molofee

## Support

If you find this project useful, you can support my work on [Ko-fi](https://ko-fi.com/nehegl).

[![Support me on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/nehegl)
