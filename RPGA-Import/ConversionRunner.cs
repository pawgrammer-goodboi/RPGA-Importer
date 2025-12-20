using RPGA_Import.Common;
using RPGA_Import.Processors;
using RPGA_Import.UI;
using static RPGA_Import.Common.PathConstants;

namespace RPGA_Import;

/// <summary>
/// Provides a programmatic API to run the tileset conversion suite.
/// This is the core conversion logic, separated from UI concerns.
/// </summary>
public class ConversionRunner
{
    /// <summary>
    /// Result of a conversion run
    /// </summary>
    public class ConversionResult
    {
        public bool Success { get; init; }
        public string? ErrorMessage { get; init; }
        public List<string> CreatedFiles { get; init; } = new();
        public List<string> LogMessages { get; init; } = new();
        public List<TilesetProcessingResult> TilesetResults { get; init; } = new();
    }

    /// <summary>
    /// Run the conversion suite
    /// </summary>
    /// <param name="inputDirectory">Path to RPG Maker MZ project (containing data/Tilesets.json and img/tilesets/)</param>
    /// <param name="outputDirectory">Path to RPGA project (containing Content/ and RPG.project)</param>
    /// <param name="debugMode">If true, output intermediate debug files</param>
    /// <param name="gameResolutionWidth">Target game resolution width (default 816)</param>
    /// <param name="gameResolutionHeight">Target game resolution height (default 624)</param>
    /// <param name="logger">Optional logger for output messages</param>
    /// <param name="progressReporter">Optional progress reporter for UI updates</param>
    /// <param name="transformationState">Optional state tracker for cleanup on failure</param>
    /// <param name="cancellationToken">Optional cancellation token</param>
    /// <returns>Result containing success status, errors, and created files</returns>
    public ConversionResult Run(
        string inputDirectory,
        string outputDirectory,
        bool debugMode = false,
        int gameResolutionWidth = 816,
        int gameResolutionHeight = 624,
        ILogger? logger = null,
        ProgressReporter? progressReporter = null,
        TransformationState? transformationState = null,
        CancellationToken cancellationToken = default)
    {
        var logMessages = new List<string>();
        var createdFiles = new List<string>();
        transformationState ??= new TransformationState();

        // Create a capturing logger if none provided
        var captureLogger = new CaptureLogger(logMessages, logger);

        try
        {
            // Validate input directory
            var validationResult = ValidateDirectories(inputDirectory, outputDirectory, logMessages);
            if (validationResult != null)
            {
                return validationResult;
            }

            captureLogger.Log($"Valid RPGA project detected");
            cancellationToken.ThrowIfCancellationRequested();

            captureLogger.Log($"Input directory: {inputDirectory}");
            captureLogger.Log($"Output directory: {outputDirectory}");
            captureLogger.Log($"Debug mode: {debugMode}");
            captureLogger.Log($"Game resolution: {gameResolutionWidth}x{gameResolutionHeight}");

            // Create processing context with all shared state
            var config = new ProcessingConfig
            {
                InputDirectory = inputDirectory,
                OutputDirectory = outputDirectory,
                DebugMode = debugMode,
                GameResolutionWidth = gameResolutionWidth,
                GameResolutionHeight = gameResolutionHeight
            };

            var services = new ProcessingServices
            {
                State = transformationState,
                CancellationToken = cancellationToken,
                Progress = progressReporter,
                Logger = captureLogger
            };

            var context = new ProcessingContext(config, services);

            // Use MasterProcessor to orchestrate all processing steps
            using var scope = ServiceContainer.CreateScope(captureLogger);
            var masterProcessor = ServiceContainer.GetService<MasterProcessor>(scope);
            var masterResult = masterProcessor.ProcessAllFiles(context);

            cancellationToken.ThrowIfCancellationRequested();

            // Get tileset results from processing result
            var tilesetResults = masterResult.TilesetResults;

            // Collect created files from results
            foreach (var result in tilesetResults)
            {
                createdFiles.AddRange(result.GeneratedImageFiles);
                createdFiles.AddRange(result.GeneratedJsonFiles);
            }

            captureLogger.Log($"Conversion completed successfully. Created {createdFiles.Count} files.");

            return new ConversionResult
            {
                Success = true,
                CreatedFiles = createdFiles,
                LogMessages = logMessages,
                TilesetResults = tilesetResults
            };
        }
        catch (OperationCanceledException)
        {
            transformationState.Cleanup(captureLogger.Log);

            return new ConversionResult
            {
                Success = false,
                ErrorMessage = "Operation was cancelled",
                LogMessages = logMessages
            };
        }
        catch (Exception ex)
        {
            captureLogger.LogError("Conversion failed", ex);
            transformationState.Cleanup(captureLogger.Log);

            return new ConversionResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                LogMessages = logMessages
            };
        }
    }

    private ConversionResult? ValidateDirectories(string inputDirectory, string outputDirectory, List<string> logMessages)
    {
        var rmmzProjectPath = GetRmmzProjectFilePath(inputDirectory);
        var tilesetsJsonPath = GetTilesetsJsonPath(inputDirectory);
        var tilesetsImgPath = GetTilesetsImgPath(inputDirectory);

        if (!File.Exists(rmmzProjectPath))
        {
            return new ConversionResult
            {
                Success = false,
                ErrorMessage = $"Input directory is not a valid RPG Maker MZ project. Missing: {rmmzProjectPath}",
                LogMessages = logMessages
            };
        }

        if (!File.Exists(tilesetsJsonPath))
        {
            return new ConversionResult
            {
                Success = false,
                ErrorMessage = $"Input directory is not a valid RPG Maker MZ project. Missing: {tilesetsJsonPath}",
                LogMessages = logMessages
            };
        }

        if (!Directory.Exists(tilesetsImgPath))
        {
            return new ConversionResult
            {
                Success = false,
                ErrorMessage = $"Input directory is not a valid RPG Maker MZ project. Missing: {tilesetsImgPath}",
                LogMessages = logMessages
            };
        }

        var contentFolder = GetContentPath(outputDirectory);
        var projectFile = GetProjectFilePath(outputDirectory);

        if (!Directory.Exists(contentFolder))
        {
            return new ConversionResult
            {
                Success = false,
                ErrorMessage = $"Output directory is not a valid RPGA project. Missing Content folder: {contentFolder}",
                LogMessages = logMessages
            };
        }

        if (!File.Exists(projectFile))
        {
            return new ConversionResult
            {
                Success = false,
                ErrorMessage = $"Output directory is not a valid RPGA project. Missing RPG.project file: {projectFile}",
                LogMessages = logMessages
            };
        }

        return null; // Validation passed
    }
}

/// <summary>
/// Logger that captures messages to a list and optionally forwards to another logger
/// </summary>
internal class CaptureLogger : ILogger
{
    private readonly List<string> _messages;
    private readonly ILogger? _forwardLogger;

    public CaptureLogger(List<string> messages, ILogger? forwardLogger = null)
    {
        _messages = messages;
        _forwardLogger = forwardLogger;
    }

    public void Log(string message)
    {
        _messages.Add(message);
        FileLog.Write(message);
        if (_forwardLogger != null)
        {
            _forwardLogger.Log(message);
        }
        else
        {
            Console.WriteLine(message);
        }
    }

    public void LogError(string message, Exception? ex = null)
    {
        if (ex != null)
        {
            var chainMessage = $"{message}: {CrashLog.GetExceptionChain(ex)}";
            _messages.Add(chainMessage);

            // Always write to file log
            FileLog.WriteException(message, ex);

            if (_forwardLogger != null)
            {
                _forwardLogger.LogError(message, ex);
            }
            else
            {
                Console.WriteLine(chainMessage);
                CrashLog.Write(message, ex);
            }
        }
        else
        {
            _messages.Add(message);
            FileLog.Write($"ERROR: {message}");
            if (_forwardLogger != null)
            {
                _forwardLogger.LogError(message);
            }
            else
            {
                Console.WriteLine(message);
            }
        }
    }

    public void LogSection(string title)
    {
        var separator = new string('=', 60);
        _messages.Add("");
        _messages.Add(separator);
        _messages.Add(title);
        _messages.Add(separator);
        FileLog.Write("");
        FileLog.Write(separator);
        FileLog.Write(title);
        FileLog.Write(separator);
        if (_forwardLogger != null)
        {
            _forwardLogger.LogSection(title);
        }
        else
        {
            Console.WriteLine();
            Console.WriteLine(separator);
            Console.WriteLine(title);
            Console.WriteLine(separator);
        }
    }

    public void LogSectionEnd()
    {
        var separator = new string('=', 60);
        _messages.Add(separator);
        FileLog.Write(separator);
        if (_forwardLogger != null)
        {
            _forwardLogger.LogSectionEnd();
        }
        else
        {
            Console.WriteLine(separator);
        }
    }
}
