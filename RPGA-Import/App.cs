using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using RPGA_Import.Common;
using RPGA_Import.Processors;
using RPGA_Import.UI;

namespace RPGA_Import;

/// <summary>
/// Main application class that orchestrates conversion and UI interaction.
/// Handles dispatching between the conversion runner and the UI layer.
/// </summary>
public class App
{
    private CancellationTokenSource? _cancellationTokenSource;
    private SequentialPickerWindow? _window;

    /// <summary>
    /// Run the application with UI
    /// </summary>
    public void Run()
    {
        Console.WriteLine("RPGA Tileset Import Tool\n");

        try
        {
            // Set up processing handler before showing UI
            AvaloniaApp.ProcessingRequestedHandler = OnProcessingRequested;

            // Launch UI
            Console.WriteLine("Opening folder picker dialogs...");
            RunAvaloniaApp();

            if (!AvaloniaApp.WasConfirmed)
            {
                Console.WriteLine("Operation cancelled by user.");
                return;
            }

            Console.WriteLine("Processing completed successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    private void OnProcessingRequested(SequentialPickerWindow window, ProcessingRequestedEventArgs args)
    {
        _window = window;
        _cancellationTokenSource = new CancellationTokenSource();

        Task.Run(() => RunConversionWithUiUpdates(
            args.InputDirectory,
            args.OutputDirectory,
            args.DebugMode,
            args.GameResolutionWidth,
            args.GameResolutionHeight,
            _cancellationTokenSource.Token));
    }

    private void RunConversionWithUiUpdates(
        string inputDirectory,
        string outputDirectory,
        bool debugMode,
        int gameResolutionWidth,
        int gameResolutionHeight,
        CancellationToken cancellationToken)
    {
        var transformationState = new TransformationState();
        UiDispatchingLogger? logger = null;

        try
        {
            // Create logger that dispatches to UI
            logger = new UiDispatchingLogger(message =>
            {
                DispatchToUi(() => _window?.WriteLog(message));
            });

            // Create progress reporter that dispatches to UI
            var progressReporter = new ProgressReporter();
            progressReporter.ProgressChanged += (progress, message) =>
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    DispatchToUi(() => _window?.UpdateProgress(progress, message));
                }
            };

            // Run conversion
            var runner = new ConversionRunner();
            var result = runner.Run(
                inputDirectory,
                outputDirectory,
                debugMode,
                gameResolutionWidth,
                gameResolutionHeight,
                logger,
                progressReporter,
                transformationState,
                cancellationToken);

            if (result.Success)
            {
                DispatchToUi(() =>
                {
                    _window?.HideProgress();
                    _window?.ProcessingComplete();
                });
            }
            else
            {
                DispatchToUi(() => _window?.ProcessingFailed(result.ErrorMessage ?? "Unknown error"));
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Processing cancelled by user.");
            transformationState.Cleanup(msg => logger?.Log(msg));
        }
        catch (Exception ex)
        {
            transformationState.Cleanup(msg => Console.WriteLine(msg));
            DispatchToUi(() => _window?.ProcessingFailed(ex.Message));
        }
    }

    private static void DispatchToUi(Action action)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(action);
    }

    private static void RunAvaloniaApp()
    {
        var resetEvent = new ManualResetEventSlim(false);

        var thread = new Thread(() =>
        {
            try
            {
                AppBuilder.Configure<AvaloniaApp>()
                    .UsePlatformDetect()
                    .StartWithClassicDesktopLifetime(Array.Empty<string>(), ShutdownMode.OnExplicitShutdown);
            }
            finally
            {
                resetEvent.Set();
            }
        });

        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        resetEvent.Wait();
    }
}

/// <summary>
/// Logger that dispatches messages to the UI thread
/// </summary>
internal class UiDispatchingLogger : ILogger
{
    private readonly Action<string> _dispatchLog;

    public UiDispatchingLogger(Action<string> dispatchLog)
    {
        _dispatchLog = dispatchLog;
    }

    public void Log(string message)
    {
        Console.WriteLine(message);
        _dispatchLog(message);
    }

    public void LogError(string message, Exception? ex = null)
    {
        var fullMessage = ex != null ? $"{message}: {ex.Message}" : message;
        Console.WriteLine(fullMessage);
        _dispatchLog(fullMessage);
    }

    public void LogSection(string title)
    {
        var separator = new string('=', 60);
        Log("");
        Log(separator);
        Log(title);
        Log(separator);
    }

    public void LogSectionEnd()
    {
        Log(new string('=', 60));
    }
}
