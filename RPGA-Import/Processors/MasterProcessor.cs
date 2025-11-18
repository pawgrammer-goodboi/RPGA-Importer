using RPGA_Import.Database;
using RPGA_Import.Input;
using RPGA_Import.UI;

namespace RPGA_Import.Processors;

/// <summary>
/// Master processor that orchestrates all individual processors and handles database updates
/// </summary>
public class MasterProcessor
{
    private readonly TilesetProcessor _tilesetProcessor;
    private readonly DatabaseEditor _databaseEditor;
    private const double NUMBER_OF_STEPS = 2; // Processing tilesets + updating database

    public MasterProcessor()
    {
        _tilesetProcessor = new TilesetProcessor();
        _databaseEditor = new DatabaseEditor();
    }

    private void Log(string message, Action<string>? logger)
    {
        Console.WriteLine(message);
        logger?.Invoke(message);
    }

    /// <summary>
    /// Process all data and update the database
    /// </summary>
    /// <param name="inputDirectory">Input directory containing RPG Maker MZ project</param>
    /// <param name="outputDirectory">Output directory containing RPGA project</param>
    /// <param name="appendTilesets">If true, append to existing tilesets. If false, replace all.</param>
    /// <param name="state">Transformation state for tracking created files (for cleanup on cancellation)</param>
    /// <param name="cancellationToken">Cancellation token for async cancellation</param>
    /// <param name="progressReporter">Optional progress reporter</param>
    /// <param name="logger">Optional logger</param>
    public void ProcessAll(
        string inputDirectory,
        string outputDirectory,
        bool appendTilesets,
        TransformationState state,
        CancellationToken cancellationToken,
        ProgressReporter? progressReporter = null,
        Action<string>? logger = null)
    {
        try
        {
            Log("\n" + new string('=', 60), logger);
            Log("MASTER PROCESSOR - Starting processing pipeline", logger);
            Log(new string('=', 60), logger);

            cancellationToken.ThrowIfCancellationRequested();

            // Step 1: Process tilesets (loads data internally) (50% of total progress)
            progressReporter?.BeginStep("Processing tilesets", 1.0 / NUMBER_OF_STEPS);

            var tilesetResults = _tilesetProcessor.ProcessTilesets(
                inputDirectory,
                outputDirectory,
                state,
                cancellationToken,
                progressReporter,
                logger);

            // Files and directories are now tracked immediately by TilesetProcessor

            progressReporter?.EndStep();

            cancellationToken.ThrowIfCancellationRequested();

            // Step 2: Update database with all results (50% of total progress)
            if (tilesetResults.Count > 0)
            {
                progressReporter?.BeginStep("Updating database", 1.0 / NUMBER_OF_STEPS);

                // Extract Tileset objects from results
                var reconstructedTilesets = tilesetResults
                    .Select(r => r.ReconstructedTileset)
                    .ToList();

                cancellationToken.ThrowIfCancellationRequested();

                Log($"\nUpdating database with {reconstructedTilesets.Count} tileset(s)", logger);
                _databaseEditor.UpdateTilesets(
                    outputDirectory,
                    reconstructedTilesets,
                    appendTilesets,
                    cancellationToken,
                    progressReporter,
                    logger);

                progressReporter?.EndStep();
            }
            else
            {
                Log("\nNo tilesets were successfully reconstructed. Database not updated.", logger);
            }

            cancellationToken.ThrowIfCancellationRequested();

            Log("\n" + new string('=', 60), logger);
            Log("MASTER PROCESSOR - Processing pipeline complete", logger);
            Log(new string('=', 60), logger);
        }
        catch (OperationCanceledException)
        {
            Log("\n" + new string('=', 60), logger);
            Log("MASTER PROCESSOR - Processing cancelled by user", logger);
            Log(new string('=', 60), logger);
            throw; // Re-throw to propagate cancellation to caller
        }
        catch (Exception ex)
        {
            Log("\n" + new string('=', 60), logger);
            Log($"MASTER PROCESSOR - Fatal error: {ex.Message}", logger);
            Log($"  {ex.StackTrace}", logger);
            Log(new string('=', 60), logger);
            throw; // Re-throw unexpected exceptions
        }
    }
}
