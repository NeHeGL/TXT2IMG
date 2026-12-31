using System.Runtime.InteropServices;

namespace TXT2IMG;

// A crash is written to crash.log beside the program; on Windows it is also shown.
internal static class CrashLog
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(nint hWnd, string text, string caption, uint type);

    public static void ReportFatal(Exception? ex)
    {
        var message = ex?.ToString() ?? "Unknown fatal error (no exception object).";
        Console.Error.WriteLine(message);

        try
        {
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory, "crash.log"),
                $"{DateTime.Now:O}\n{message}\n");
        }
        catch
        {
            // Best-effort logging only - must not mask the original crash.
        }

        if (OperatingSystem.IsWindows())
            MessageBoxW(0, message, "TXT2IMG - Fatal Error", 0x10 /* MB_ICONERROR */);
    }
}
