using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace TXT2IMG;

/// <summary>
/// Keeps one sd-server (stable-diffusion.cpp) process loaded with the selected engine, so a click does not pay the model
/// reload for every picture (measured on an RTX 5090: Klein 3.3 s to 0.9 s per 640 px picture, SDXL 5.9 s to 2.4 s per 1024 px
/// picture, pixel-identical output). The server stays loaded until the app closes or the other engine is picked; it is
/// also tied to a Windows job object, so it dies with the app even after a crash and never leaves a model in VRAM.
/// Not used on cards under 10 GB: there the one-process-per-image path frees the GPU between pictures for the upscaler.
/// If the server fails or hangs (a GPU driver "device lost" wedged one during testing), it is restarted and the picture is
/// retried; <see cref="SdCppGenerator"/> falls back to the one-process path if that fails too.
/// </summary>
public static class SdServerHost
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly Queue<string> LogTail = new();
    private static Process? _process;
    private static EngineDefinition? _engine;
    private static int _port;
    private static IntPtr _job;

    public static string RecentLog { get { lock (LogTail) return string.Join("\n", LogTail); } }

    /// <summary>Draws one picture on the resident server (text-to-image, or image-to-image when an init image is given).</summary>
    public static async Task<byte[]> GenerateAsync(
        GenerationRequest request, string prompt, int seed, CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        try
        {
            Exception? last = null;
            for (var attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    await EnsureStartedAsync(request.Engine, ct);
                    return await PostAsync(request, prompt, seed, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    StopCore(); // the server cannot cancel a running picture; stopping it frees the GPU at once
                    throw;
                }
                catch (Exception ex)
                {
                    last = ex;
                    StopCore(); // restart on the next attempt
                }
            }

            throw new InvalidOperationException($"The image server failed twice.\n\n{RecentLog}", last);
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Stops the server at once, without waiting for a picture in progress (window closing). The job object
    /// is the safety net if the app dies before this runs.</summary>
    public static void Shutdown()
    {
        var p = _process;
        try { if (p is { HasExited: false }) p.Kill(entireProcessTree: true); }
        catch { /* already gone */ }
    }

    private static async Task<byte[]> PostAsync(GenerationRequest request, string prompt, int seed, CancellationToken ct)
    {
        var engine = request.Engine;
        var guidance = request.Guidance ?? engine.Guidance;
        var body = new Dictionary<string, object?>
        {
            ["prompt"] = prompt,
            ["width"] = request.Width,
            ["height"] = request.Height,
            ["steps"] = engine.Steps,
            ["cfg_scale"] = guidance,
            ["seed"] = seed,
        };
        if (request.Negative.Length > 0 && guidance > 1.0f)
            body["negative_prompt"] = request.Negative;

        var route = "txt2img";
        if (request.InitImage is not null)
        {
            route = "img2img";
            body["init_images"] = new[] { Convert.ToBase64String(request.InitImage) };
            body["denoising_strength"] = request.Strength;
        }

        // A 1 MP picture takes 2 to 6 s and the largest native one (3.7 MP) about 20 s; a wedged server never answers.
        var megapixels = Math.Max(1.0, request.Width * (double)request.Height / 1_000_000.0);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(60 + 30 * megapixels));

        using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        HttpResponseMessage response;
        try
        {
            response = await Http.PostAsync($"http://127.0.0.1:{_port}/sdapi/v1/{route}", content, timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException("The image server did not answer in time.");
        }

        using (response)
        {
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var b64 = doc.RootElement.GetProperty("images")[0].GetString()
                      ?? throw new InvalidDataException("The image server returned no picture.");
            return Convert.FromBase64String(b64);
        }
    }

    private static async Task EnsureStartedAsync(EngineDefinition engine, CancellationToken ct)
    {
        if (_process is { HasExited: false } && _engine?.Id == engine.Id)
            return;

        StopCore(); // different engine picked (or the server died): unload the old one first

        var psi = new ProcessStartInfo(Path.Combine(EngineStore.RuntimeFolder, "sd-server.exe"))
        {
            WorkingDirectory = EngineStore.RuntimeFolder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in SdCppGenerator.ModelArgs(engine)) psi.ArgumentList.Add(a);
        foreach (var a in SdCppGenerator.CommonArgs) psi.ArgumentList.Add(a);
        _port = FreePort();
        psi.ArgumentList.Add("--listen-ip");
        psi.ArgumentList.Add("127.0.0.1");
        psi.ArgumentList.Add("--listen-port");
        psi.ArgumentList.Add(_port.ToString());

        lock (LogTail) LogTail.Clear();
        var process = new Process { StartInfo = psi };
        process.OutputDataReceived += (_, e) => Remember(e.Data);
        process.ErrorDataReceived += (_, e) => Remember(e.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        KillWithApp(process);
        _process = process;
        _engine = engine;

        // Model load takes about 10 to 25 s; wait until the server answers.
        var deadline = DateTime.UtcNow.AddSeconds(180);
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (process.HasExited)
                throw new InvalidOperationException($"The image server stopped while starting.\n\n{RecentLog}");
            try
            {
                using var probe = CancellationTokenSource.CreateLinkedTokenSource(ct);
                probe.CancelAfter(TimeSpan.FromSeconds(2));
                using var r = await Http.GetAsync($"http://127.0.0.1:{_port}/v1/models", probe.Token);
                if (r.StatusCode == HttpStatusCode.OK)
                    return;
            }
            catch (Exception) when (!ct.IsCancellationRequested) { /* not up yet */ }

            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The image server did not start in time.");
            await Task.Delay(500, ct);
        }
    }

    private static void StopCore()
    {
        var p = _process;
        _process = null;
        _engine = null;
        if (p is null) return;
        try { if (!p.HasExited) p.Kill(entireProcessTree: true); p.WaitForExit(5000); }
        catch { /* already gone */ }
        p.Dispose();
    }

    private static void Remember(string? line)
    {
        if (line is null) return;
        lock (LogTail)
        {
            LogTail.Enqueue(line);
            while (LogTail.Count > 40) LogTail.Dequeue();
        }
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    // ---- die with the app: a Windows job object that kills its processes when the app's handle closes ----

    private static void KillWithApp(Process process)
    {
        try
        {
            if (_job == IntPtr.Zero)
            {
                _job = CreateJobObject(IntPtr.Zero, null);
                var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                info.BasicLimitInformation.LimitFlags = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                var size = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
                var ptr = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(info, ptr, false);
                    SetInformationJobObject(_job, 9, ptr, (uint)size); // JobObjectExtendedLimitInformation
                }
                finally { Marshal.FreeHGlobal(ptr); }
            }
            AssignProcessToJobObject(_job, process.Handle);
        }
        catch { /* best effort: Stop() on window close still covers a normal exit */ }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateJobObject(IntPtr attributes, string? name);

    [DllImport("kernel32.dll")]
    private static extern bool SetInformationJobObject(IntPtr job, int infoClass, IntPtr info, uint size);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
        public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }
}
