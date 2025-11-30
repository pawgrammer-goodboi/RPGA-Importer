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
/// Logger implementation that writes to console and an optional UI callback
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
        _uiLogger?.Invoke(message);
    }

    public void LogError(string message, Exception? ex = null)
    {
        var fullMessage = ex != null ? $"{message}: {ex.Message}\n  {ex.StackTrace}" : message;
        Console.WriteLine(fullMessage);
        _uiLogger?.Invoke(fullMessage);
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
