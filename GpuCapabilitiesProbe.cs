using Vortice.DXGI;

namespace TXT2IMG;

public sealed record GpuCapabilities(ulong DedicatedVideoMemoryBytes, string AdapterDescription)
{
    public double DedicatedVideoMemoryGigabytes =>
        DedicatedVideoMemoryBytes / (1024.0 * 1024.0 * 1024.0);
}

/// <summary>
/// DXGI dedicated VRAM on the adapter Windows prefers for high-performance GPU work. Used to pick the 8-bit or
/// 4-bit model files (see <see cref="Engines.SmallModelBelowGigabytes"/>).
/// </summary>
public static class GpuCapabilitiesProbe
{
    public static GpuCapabilities Detect()
    {
        if (!OperatingSystem.IsWindows())
            return DetectElsewhere();
        try
        {
            using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
            var (vram, name) = TryGetHighPerformanceAdapter(factory)
                ?? TryGetLargestDedicatedAdapter(factory);
            return new GpuCapabilities(vram, name);
        }
        catch
        {
            return new GpuCapabilities(0, "Unknown");
        }
    }

    // Linux: NVIDIA's own tool, else what AMD and Intel drivers publish. Unknown (0) means the full-size models.
    private static GpuCapabilities DetectElsewhere()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("nvidia-smi", "--query-gpu=memory.total,name --format=csv,noheader,nounits")
            {
                RedirectStandardOutput = true, UseShellExecute = false,
            };
            using var process = System.Diagnostics.Process.Start(psi)!;
            var first = process.StandardOutput.ReadLine()?.Split(", ", 2);
            process.WaitForExit(5000);
            if (first is { Length: 2 } && ulong.TryParse(first[0], out var megabytes))
                return new GpuCapabilities(megabytes * 1024 * 1024, first[1]);
        }
        catch { /* no NVIDIA driver */ }

        ulong best = 0;
        try
        {
            foreach (var card in Directory.EnumerateDirectories("/sys/class/drm", "card*"))
            {
                var file = Path.Combine(card, "device", "mem_info_vram_total");
                if (File.Exists(file) && ulong.TryParse(File.ReadAllText(file).Trim(), out var bytes))
                    best = Math.Max(best, bytes);
            }
        }
        catch { /* no such folder (macOS) */ }
        return new GpuCapabilities(best, "Unknown");
    }

    private static (ulong Vram, string Name)? TryGetHighPerformanceAdapter(IDXGIFactory1 _)
    {
        try
        {
            using var factory6 = DXGI.CreateDXGIFactory1<IDXGIFactory6>();
            if (factory6.EnumAdapterByGpuPreference(0, GpuPreference.HighPerformance, out IDXGIAdapter1? adapter).Failure
                || adapter is null)
                return null;

            using (adapter)
            {
                var desc = adapter.Description1;
                if ((desc.Flags & AdapterFlags.Software) != 0)
                    return null;
                return (desc.DedicatedVideoMemory, desc.Description);
            }
        }
        catch
        {
            return null;
        }
    }

    private static (ulong Vram, string Name) TryGetLargestDedicatedAdapter(IDXGIFactory1 factory)
    {
        ulong bestVram = 0;
        var bestName = "Unknown";

        for (uint i = 0; ; i++)
        {
            var result = factory.EnumAdapters1(i, out var adapter);
            if (result.Failure)
                break;

            using (adapter)
            {
                var desc = adapter.Description1;
                if ((desc.Flags & AdapterFlags.Software) != 0)
                    continue;

                var vram = desc.DedicatedVideoMemory;
                if (vram > bestVram)
                {
                    bestVram = vram;
                    bestName = desc.Description;
                }
            }
        }

        return (bestVram, bestName);
    }
}