using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TXT2IMG;

/// <summary>Puts a picture on the clipboard. The interface toolkit cannot, so each system is asked in its own way.</summary>
public static class PictureClipboard
{
    public static async Task CopyAsync(byte[] png)
    {
        if (OperatingSystem.IsWindows())
            CopyWindows(png);
        else if (OperatingSystem.IsMacOS())
        {
            var file = Path.Combine(Path.GetTempPath(), "TXT2IMG-clipboard.png");
            await File.WriteAllBytesAsync(file, png);
            await RunAsync("osascript", ["-e", $"set the clipboard to (read (POSIX file \"{file}\") as «class PNGf»)"], null);
        }
        else if (Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") is { Length: > 0 } && Exists("wl-copy"))
            await RunAsync("wl-copy", ["--type", "image/png"], png);
        else if (Exists("xclip"))
            await RunAsync("xclip", ["-selection", "clipboard", "-t", "image/png", "-i"], png);
        else
            throw new InvalidOperationException("Copying pictures needs xclip (or wl-clipboard on Wayland):\nsudo apt install xclip");
    }

    private static bool Exists(string program) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Any(d => File.Exists(Path.Combine(d, program)));

    private static async Task RunAsync(string program, string[] args, byte[]? input)
    {
        var psi = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardInput = input is not null };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var process = Process.Start(psi)!;
        if (input is not null)
        {
            await process.StandardInput.BaseStream.WriteAsync(input);
            process.StandardInput.Close();
        }
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{program} could not copy the picture.");
    }

    // ── Windows: a bitmap for every program, plus PNG for those that prefer it ─────────────────────
    private static void CopyWindows(byte[] png)
    {
        var (bgra, width, height) = Pixels.Decode(png);
        var dib = new byte[40 + bgra.Length];
        BitConverter.GetBytes(40).CopyTo(dib, 0);
        BitConverter.GetBytes(width).CopyTo(dib, 4);
        BitConverter.GetBytes(height).CopyTo(dib, 8);
        BitConverter.GetBytes((short)1).CopyTo(dib, 12);
        BitConverter.GetBytes((short)32).CopyTo(dib, 14);
        for (var y = 0; y < height; y++)   // bitmaps are stored bottom row first
            Buffer.BlockCopy(bgra, y * width * 4, dib, 40 + (height - 1 - y) * width * 4, width * 4);

        if (!OpenClipboard(IntPtr.Zero))
            throw new InvalidOperationException("The clipboard is in use by another program; try again.");
        try
        {
            EmptyClipboard();
            Put(8 /* CF_DIB */, dib);
            Put(RegisterClipboardFormat("PNG"), png);
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static void Put(uint format, byte[] bytes)
    {
        var handle = GlobalAlloc(0x0002 /* GMEM_MOVEABLE */, (nuint)bytes.Length);
        if (handle == IntPtr.Zero) throw new OutOfMemoryException();
        Marshal.Copy(bytes, 0, GlobalLock(handle), bytes.Length);
        GlobalUnlock(handle);
        if (SetClipboardData(format, handle) == IntPtr.Zero)
            GlobalFree(handle); // otherwise the clipboard owns it
    }

    [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] private static extern bool EmptyClipboard();
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr handle);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, nuint bytes);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr handle);
}
