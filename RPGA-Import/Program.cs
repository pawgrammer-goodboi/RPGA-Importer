using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using RPGA_Import.Processors;

namespace RPGA_Import;

class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Console.WriteLine("RPGA Tileset Import Tool\n");

        try
        {
            // Set up processing handler BEFORE showing the UI
            App.ProcessingRequestedHandler = (window, args) =>
            {
                // Run processing on a background thread
                Task.Run(async () =>
                {
                    try
                    {
                        await ProcessTilesets(args.InputDirectory, args.OutputDirectory, window, args.AppendTilesets, args.CancellationToken);

                        // Processing complete - reset UI for another run
                        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            window.ProcessingComplete();
                        });
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine("Processing cancelled by user.");

                        // Cleanup is handled in the finally block
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error during processing: {ex.Message}");

                        // Update UI to show error and re-enable buttons
                        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            window.StatusMessage = $"Error: {ex.Message}";
                            window.StatusColor = "Red";
                            window.OkButtonEnabled = true;
                            window.HideProgress();
                        });
                    }
                });
            };

            // Use GUI pickers for folders
            Console.WriteLine("Opening folder picker dialogs...");
            var result = GetFolderPaths();

            // Check if user confirmed (clicked OK) or cancelled/closed the dialog
            if (!App.WasConfirmed)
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

    private static async Task ProcessTilesets(string inputDir, string outputDir, UI.SequentialPickerWindow window, bool appendTilesets, CancellationToken cancellationToken)
    {
        var transformationState = new Processors.TransformationState();

        // Helper to write to both console and UI log
        void Log(string message)
        {
            Console.WriteLine(message);
            Avalonia.Threading.Dispatcher.UIThread.Post(() => window.WriteLog(message));
        }

        try
        {
            // Check cancellation before starting
            cancellationToken.ThrowIfCancellationRequested();

            // Validate that output directory is an existing RPGA project
            var contentFolder = Path.Combine(outputDir, "Content");
            var projectFile = Path.Combine(outputDir, "RPG.project");

            if (!Directory.Exists(contentFolder))
            {
                Log("\n" + new string('=', 60));
                Log("ERROR: Invalid RPGA Project");
                Log(new string('=', 60));
                Log($"The output directory must be an existing RPGA project.");
                Log($"Missing required folder: Content");
                Log($"\nExpected location: {contentFolder}");
                Log("\nPlease select a valid RPGA project directory.");
                Log(new string('=', 60));
                return;
            }

            if (!File.Exists(projectFile))
            {
                Log("\n" + new string('=', 60));
                Log("ERROR: Invalid RPGA Project");
                Log(new string('=', 60));
                Log($"The output directory must be an existing RPGA project.");
                Log($"Missing required file: RPG.project");
                Log($"\nExpected location: {projectFile}");
                Log("\nPlease select a valid RPGA project directory.");
                Log(new string('=', 60));
                return;
            }

            Log($"✓ Valid RPGA project detected");
            cancellationToken.ThrowIfCancellationRequested();

            Log($"\nSelected input directory: {inputDir}");
            Log($"Selected output directory: {outputDir}");

            // Set up progress reporter
            var progressReporter = new UI.ProgressReporter();
            progressReporter.ProgressChanged += async (progress, message) =>
            {
                // Check for cancellation
                if (cancellationToken.IsCancellationRequested)
                    return;

                // Update UI on Avalonia dispatcher thread
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    window.UpdateProgress(progress, message);
                });
            };

            // Use MasterProcessor to orchestrate all processing steps
            var masterProcessor = new MasterProcessor();

            masterProcessor.ProcessAll(
                inputDir,
                outputDir,
                appendTilesets,
                transformationState,
                cancellationToken,
                progressReporter,
                Log);

            cancellationToken.ThrowIfCancellationRequested();

            // Hide progress bar when done
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                window.HideProgress();
            });
        }
        catch (OperationCanceledException)
        {
            // Use transformation state to cleanup all created files and directories
            transformationState.Cleanup(Log);
            throw; // Re-throw to propagate cancellation
        }
    }

    private static (string? InputPath, string? OutputPath, UI.SequentialPickerWindow? Window) GetFolderPaths()
    {
        var result = (InputPath: (string?)null, OutputPath: (string?)null, Window: (UI.SequentialPickerWindow?)null);
        var resetEvent = new ManualResetEventSlim(false);

        var thread = new Thread(() =>
        {
            try
            {
                AppBuilder.Configure<App>()
                    .UsePlatformDetect()
                    .StartWithClassicDesktopLifetime(Array.Empty<string>(), ShutdownMode.OnExplicitShutdown);

                result = (App.SelectedFolder, App.SelectedOutput, App.MainWindow);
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

        return result;
    }
}