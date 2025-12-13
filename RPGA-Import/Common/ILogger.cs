namespace RPGA_Import.Common;

/// <summary>
/// Simple logging interface for consistent logging throughout the application
/// </summary>
public interface ILogger
{
    void Log(string message);
    void LogError(string message, Exception? ex = null);
    void LogSection(string title);
    void LogSectionEnd();
}

/// <summary>
/// Static helper for writing crash logs to file
/// </summary>
public static class CrashLog
{
    /// <summary>
    /// Get all possible crash log paths, in order of preference
    /// </summary>
    private static IEnumerable<string> GetLogPaths()
    {
        // Try multiple locations in case some aren't writable
        yield return Path.Combine(AppContext.BaseDirectory, "crash.log");
        yield return Path.Combine(Environment.CurrentDirectory, "crash.log");
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RPGA-Import",
            "crash.log");
        yield return Path.Combine(Path.GetTempPath(), "rpga-import-crash.log");
    }

    /// <summary>
    /// Write an exception to the crash log file
    /// </summary>
    public static void Write(string message, Exception ex)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var logEntry = $"""
            ================================================================================
            [{timestamp}] {message}
            ================================================================================
            Base Directory: {AppContext.BaseDirectory}
            Current Directory: {Environment.CurrentDirectory}

            {FormatException(ex)}
            """;

        // Try each path until one works
        foreach (var logPath in GetLogPaths())
        {
            try
            {
                var dir = Path.GetDirectoryName(logPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.AppendAllText(logPath, logEntry + Environment.NewLine);

                // Also write to stderr so it shows in console
                Console.Error.WriteLine($"[CRASH LOG] Written to: {logPath}");
                return;
            }
            catch
            {
                // Try next path
            }
        }

        // Last resort: write to stderr
        Console.Error.WriteLine("[CRASH LOG] Could not write to any log file location!");
        Console.Error.WriteLine(logEntry);
    }

    /// <summary>
    /// Format an exception with full details including all inner exceptions
    /// </summary>
    public static string FormatException(Exception ex)
    {
        var result = $"""
            Exception Type: {ex.GetType().FullName}
            Message: {ex.Message}

            Stack Trace:
            {ex.StackTrace ?? "(no stack trace)"}
            """;

        if (ex.InnerException != null)
        {
            result += Environment.NewLine + Environment.NewLine +
                      "--- Inner Exception ---" + Environment.NewLine +
                      FormatException(ex.InnerException);
        }

        return result;
    }

    /// <summary>
    /// Get a brief summary of the exception chain (messages only)
    /// </summary>
    public static string GetExceptionChain(Exception ex)
    {
        var messages = new List<string>();
        var current = ex;
        while (current != null)
        {
            messages.Add($"[{current.GetType().Name}] {current.Message}");
            current = current.InnerException;
        }
        return string.Join(" -> ", messages);
    }
}

/// <summary>
/// Static file logger that captures all output to a log file
/// </summary>
public static class FileLog
{
    private static string? _logFilePath;
    private static readonly object _lock = new();

    /// <summary>
    /// Get the directory where the actual executable is located (works with single-file publish)
    /// </summary>
    private static string? GetExecutableDirectory()
    {
        try
        {
            // Environment.ProcessPath works correctly for single-file apps
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath))
            {
                return Path.GetDirectoryName(processPath);
            }
        }
        catch { }
        return null;
    }

    /// <summary>
    /// Initialize the file log - call once at startup
    /// </summary>
    public static void Initialize()
    {
        var exeDir = GetExecutableDirectory();

        // Try multiple locations - temp first as most reliable
        var paths = new List<string>
        {
            Path.Combine(Path.GetTempPath(), "rpga-import.log")
        };

        // Add exe directory if available
        if (!string.IsNullOrEmpty(exeDir))
        {
            paths.Insert(0, Path.Combine(exeDir, "rpga-import.log"));
        }

        // Add other fallbacks
        paths.Add(Path.Combine(Environment.CurrentDirectory, "rpga-import.log"));
        paths.Add(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RPGA-Import",
            "rpga-import.log"));
        paths.Add(Path.Combine(AppContext.BaseDirectory, "rpga-import.log"));

        foreach (var path in paths)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                // Test write with detailed info
                var initMessage = $"""
                    [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] === Log initialized ===
                    Log path: {path}
                    Executable path: {Environment.ProcessPath}
                    Executable directory: {exeDir}
                    AppContext.BaseDirectory: {AppContext.BaseDirectory}
                    Environment.CurrentDirectory: {Environment.CurrentDirectory}
                    Temp path: {Path.GetTempPath()}

                    """;
                File.AppendAllText(path, initMessage);
                _logFilePath = path;
                Console.WriteLine($"[FileLog] Logging to: {path}");
                return;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[FileLog] Failed to write to {path}: {ex.Message}");
            }
        }

        Console.Error.WriteLine("[FileLog] WARNING: Could not initialize file logging to any location!");
    }

    /// <summary>
    /// Write a message to the log file
    /// </summary>
    public static void Write(string message)
    {
        if (_logFilePath == null) return;

        lock (_lock)
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                File.AppendAllText(_logFilePath, $"[{timestamp}] {message}{Environment.NewLine}");
            }
            catch
            {
                // Ignore write failures
            }
        }
    }

    /// <summary>
    /// Write an exception to the log file with full details
    /// </summary>
    public static void WriteException(string message, Exception ex)
    {
        Write($"ERROR: {message}");
        Write(CrashLog.FormatException(ex));
    }

    /// <summary>
    /// Get the current log file path (for display to user)
    /// </summary>
    public static string? LogFilePath => _logFilePath;
}

/// <summary>
/// Logger implementation that writes to console, file, and an optional UI callback
/// </summary>
public class CompositeLogger : ILogger
{
    private readonly Action<string>? _uiLogger;

    public CompositeLogger(Action<string>? uiLogger = null)
    {
        _uiLogger = uiLogger;
    }

    public void Log(string message)
    {
        Console.WriteLine(message);
        FileLog.Write(message);
        _uiLogger?.Invoke(message);
    }

    public void LogError(string message, Exception? ex = null)
    {
        if (ex != null)
        {
            // Log brief chain to console/UI
            var chainMessage = $"{message}: {CrashLog.GetExceptionChain(ex)}";
            Console.WriteLine(chainMessage);
            _uiLogger?.Invoke(chainMessage);

            // Log full details to file
            FileLog.WriteException(message, ex);
            CrashLog.Write(message, ex);
        }
        else
        {
            Console.WriteLine(message);
            FileLog.Write($"ERROR: {message}");
            _uiLogger?.Invoke(message);
        }
    }

    public void LogSection(string title)
    {
        Log("\n" + new string('=', 60));
        Log(title);
        Log(new string('=', 60));
    }

    public void LogSectionEnd()
    {
        Log(new string('=', 60));
    }
}
