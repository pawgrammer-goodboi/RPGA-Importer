using RPGA_Import.Common;

namespace RPGA_Import;

class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // Write to temp immediately as a fallback diagnostic
        try
        {
            var tempLog = Path.Combine(Path.GetTempPath(), "rpga-import-startup.log");
            File.AppendAllText(tempLog, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] RPGA-Import starting...{Environment.NewLine}");
            File.AppendAllText(tempLog, $"  ProcessPath: {Environment.ProcessPath}{Environment.NewLine}");
            File.AppendAllText(tempLog, $"  BaseDirectory: {AppContext.BaseDirectory}{Environment.NewLine}");
            File.AppendAllText(tempLog, $"  CurrentDirectory: {Environment.CurrentDirectory}{Environment.NewLine}");
        }
        catch { }

        try
        {
            // Initialize file logging
            FileLog.Initialize();
            FileLog.Write("=== RPGA-Import Starting ===");
            FileLog.Write($"Process Path: {Environment.ProcessPath}");
            FileLog.Write($"Base Directory: {AppContext.BaseDirectory}");
            FileLog.Write($"Current Directory: {Environment.CurrentDirectory}");
            FileLog.Write($"OS: {Environment.OSVersion}");
            FileLog.Write($".NET Version: {Environment.Version}");
        }
        catch (Exception ex)
        {
            try
            {
                var tempLog = Path.Combine(Path.GetTempPath(), "rpga-import-startup.log");
                File.AppendAllText(tempLog, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] FileLog.Initialize failed: {ex}{Environment.NewLine}");
            }
            catch { }
        }

        // Set up global exception handlers
        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                FileLog.WriteException("UNHANDLED EXCEPTION (AppDomain)", ex);
                CrashLog.Write("UNHANDLED EXCEPTION (AppDomain)", ex);
            }
        };

        TaskScheduler.UnobservedTaskException += (sender, e) =>
        {
            FileLog.WriteException("UNOBSERVED TASK EXCEPTION", e.Exception);
            CrashLog.Write("UNOBSERVED TASK EXCEPTION", e.Exception);
            e.SetObserved();
        };

        try
        {
            FileLog.Write("Creating App instance...");
            var app = new App();
            FileLog.Write("Running App...");
            app.Run();
        }
        catch (Exception ex)
        {
            FileLog.WriteException("FATAL EXCEPTION IN MAIN", ex);
            CrashLog.Write("FATAL EXCEPTION IN MAIN", ex);

            // Also write to temp as last resort
            try
            {
                var tempLog = Path.Combine(Path.GetTempPath(), "rpga-import-startup.log");
                File.AppendAllText(tempLog, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] FATAL: {ex}{Environment.NewLine}");
            }
            catch { }

            throw;
        }
        finally
        {
            FileLog.Write("=== RPGA-Import Exiting ===");
        }
    }
}
