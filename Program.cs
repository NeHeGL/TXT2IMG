namespace TXT2IMG;

public static class Program
{
    // The Windows App SDK runtime is bundled with the app (WindowsAppSDKSelfContained), so there is no
    // installed runtime to look for before starting.
    [STAThread]
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) => CrashLog.ReportFatal(e.ExceptionObject as Exception);

        try
        {
            global::WinRT.ComWrappersSupport.InitializeComWrappers();
            global::Microsoft.UI.Xaml.Application.Start(p =>
            {
                var context = new global::Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(global::Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
                global::System.Threading.SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }
        catch (Exception ex)
        {
            CrashLog.ReportFatal(ex);
            throw;
        }
    }
}
