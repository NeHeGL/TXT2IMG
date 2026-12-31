using System.IO.Compression;
using System.Net.Http;

namespace TXT2IMG;

/// <summary>
/// Downloads and locates everything an engine needs: the sd.cpp runtime, the shared text encoder, and the
/// engine's own model and VAE. Files are fetched on first use of an engine (resumable, size-checked) into
/// %LOCALAPPDATA%\TXT2IMG\Engines.
/// </summary>
public static class EngineStore
{
    public static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TXT2IMG", "Engines");

    public static string RuntimeFolder => Path.Combine(Root, "runtime");
    public static string RuntimeExe => Path.Combine(RuntimeFolder, Program("sd-cli"));

    public static string Program(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    /// <summary>How an engine program is started: hidden, output captured, its libraries found beside it.</summary>
    public static System.Diagnostics.ProcessStartInfo StartInfo(string path)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(path)
        {
            WorkingDirectory = RuntimeFolder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
        };
        if (!OperatingSystem.IsWindows())
            psi.Environment[OperatingSystem.IsMacOS() ? "DYLD_LIBRARY_PATH" : "LD_LIBRARY_PATH"] = RuntimeFolder;
        return psi;
    }

    /// <summary>Fetches the engine itself when only upscaling is asked for before any picture was made.</summary>
    public static async Task EnsureRuntimeAsync()
    {
        if (File.Exists(RuntimeExe))
            return;
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        await DownloadAsync(http, Engines.Runtime, null, default);
        ExtractRuntime();
    }

    /// <summary>True on cards with little VRAM: they get the 4-bit model files.</summary>
    public static bool UseSmallModel { get; set; }

    /// <summary>Largest native picture (in pixels) this card can draw without spilling into system RAM.</summary>
    public static long MaxNativePixelsFor(EngineDefinition engine) => UseSmallModel ? engine.SmallModelMaxNativePixels : engine.MaxNativePixels;

    public static EngineFile ModelFor(EngineDefinition engine) => UseSmallModel ? engine.SmallModel : engine.Model;

    public static string PathOf(EngineFile file) => Path.Combine(Root, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));

    private static bool Has(EngineFile file) =>
        File.Exists(PathOf(file)) && new FileInfo(PathOf(file)).Length == file.Bytes;

    private static IEnumerable<EngineFile> Needed(EngineDefinition engine)
    {
        yield return Engines.Runtime;
        if (engine.Kind == EngineKind.Flux2)
            yield return Engines.TextEncoder;
        yield return ModelFor(engine);
        if (engine.Vae is { } vae)
            yield return vae;
    }

    public static bool IsReady(EngineDefinition engine) =>
        File.Exists(RuntimeExe) && Needed(engine).Where(f => f != Engines.Runtime).All(Has);

    /// <summary>Total bytes still to download for this engine (0 when ready).</summary>
    public static long BytesMissing(EngineDefinition engine) =>
        Needed(engine).Where(f => f == Engines.Runtime ? !File.Exists(RuntimeExe) : !Has(f)).Sum(f => f.Bytes);

    public static async Task EnsureAsync(
        EngineDefinition engine,
        IProgress<(long Downloaded, long Total)>? progress,
        CancellationToken cancellationToken = default)
    {
        var todo = Needed(engine)
            .Where(f => f == Engines.Runtime ? !File.Exists(RuntimeExe) : !Has(f))
            .ToList();
        if (todo.Count == 0)
            return;

        var total = todo.Sum(f => f.Bytes);
        long done = 0;
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };

        foreach (var file in todo)
        {
            var baseDone = done;
            var perFile = progress is null
                ? null
                : new Progress<long>(n => progress.Report((baseDone + n, total)));
            await DownloadAsync(http, file, perFile, cancellationToken);
            done += file.Bytes;
            progress?.Report((done, total));

            if (file == Engines.Runtime)
                ExtractRuntime();
        }
    }

    /// <summary>
    /// sd.cpp's Windows build needs the Visual C++ runtime. The app ships those DLLs beside TXT2IMG.exe
    /// (build_windows.bat adds them); copy them next to sd-cli.exe and sd-server.exe, which load DLLs from their own
    /// folder first, so the engine runs on PCs without the VC++ Redistributable. Copies only what is missing
    /// or different, so it is cheap to call before every generation.
    /// </summary>
    public static void EnsureVcRuntime()
    {
        if (!OperatingSystem.IsWindows() || !Directory.Exists(RuntimeFolder))
            return;
        var shipped = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll")
            .Where(p => Path.GetFileName(p) is var n &&
                        (n.StartsWith("vcruntime140", StringComparison.OrdinalIgnoreCase) ||
                         n.StartsWith("msvcp140", StringComparison.OrdinalIgnoreCase) ||
                         n.Equals("vcomp140.dll", StringComparison.OrdinalIgnoreCase) ||
                         n.Equals("concrt140.dll", StringComparison.OrdinalIgnoreCase)));
        foreach (var source in shipped)
        {
            var target = Path.Combine(RuntimeFolder, Path.GetFileName(source));
            if (File.Exists(target) && new FileInfo(target).Length == new FileInfo(source).Length)
                continue;
            try { File.Copy(source, target, overwrite: true); }
            catch (IOException) { /* in use by a running engine server: that copy is already loaded */ }
        }
    }

    private static void ExtractRuntime()
    {
        var zipPath = PathOf(Engines.Runtime);
        // The archive is flat (sd-cli and its libraries); extract next to the zip, then drop the zip.
        ZipFile.ExtractToDirectory(zipPath, RuntimeFolder, overwriteFiles: true);
        if (!OperatingSystem.IsWindows())
            MakeRunnable();
        File.Delete(zipPath);
        if (!File.Exists(RuntimeExe))
            throw new InvalidDataException("The image engine download did not contain sd-cli.");
    }

    // The two programs must be runnable, whatever the download recorded.
    private static void MakeRunnable()
    {
#pragma warning disable CA1416 // not reached on Windows
        foreach (var name in new[] { "sd-cli", "sd-server" })
        {
            var path = Path.Combine(RuntimeFolder, name);
            if (File.Exists(path))
                File.SetUnixFileMode(path, File.GetUnixFileMode(path) | UnixFileMode.UserExecute);
        }
#pragma warning restore CA1416
    }

    private static async Task DownloadAsync(HttpClient http, EngineFile file, IProgress<long>? progress, CancellationToken ct)
    {
        var path = PathOf(file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".part";
        var have = File.Exists(temp) ? new FileInfo(temp).Length : 0L;

        if (have > file.Bytes)
        {
            File.Delete(temp);
            have = 0;
        }

        if (have < file.Bytes)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, file.Url);
            if (have > 0)
                request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(have, null);

            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            var mode = FileMode.Append;
            if (have > 0 && response.StatusCode != System.Net.HttpStatusCode.PartialContent)
            {
                // Server ignored the range request: start this file over.
                response.EnsureSuccessStatusCode();
                have = 0;
                mode = FileMode.Create;
            }
            else
            {
                response.EnsureSuccessStatusCode();
                if (have == 0) mode = FileMode.Create;
            }

            await using var body = await response.Content.ReadAsStreamAsync(ct);
            await using var output = new FileStream(temp, mode, FileAccess.Write, FileShare.None);
            var buffer = new byte[1 << 20];
            long written = have;
            int read;
            progress?.Report(written);
            while ((read = await body.ReadAsync(buffer, ct)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                written += read;
                progress?.Report(written);
            }
        }

        if (new FileInfo(temp).Length != file.Bytes)
        {
            File.Delete(temp);
            throw new InvalidDataException($"{Path.GetFileName(path)} downloaded with the wrong size; please try again.");
        }

        File.Move(temp, path, overwrite: true);
    }
}
