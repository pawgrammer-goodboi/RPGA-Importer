using RPGA_Import.Common;
using RPGA_Import.Database;

namespace RPGA_Import.Processors;

/// <summary>
/// Master processor that orchestrates all individual processors and handles database updates.
///
/// Data Flow (Conversion Phase):
/// 1. ProcessTilesets(context) → tilesetResults
/// 2. ProcessMaps(config, services, tilesetResults) → mapResults
///
/// Data Flow (Database Phase):
/// 3. UpdateTilesets(tilesetResults) → database updated
/// 4. UpdateMaps(mapResults) → database updated
///
/// Conversion is separated from database writes so all processing completes
/// before any database modifications occur.
/// </summary>
public class MasterProcessor
{
    private readonly TilesetProcessor _tilesetProcessor;
    private readonly MapProcessor _mapProcessor;
    private readonly RpgaEditor _rpgaEditor;
    private const double NumberOfSteps = 4;

    public MasterProcessor(
        TilesetProcessor tilesetProcessor,
        MapProcessor mapProcessor,
        RpgaEditor rpgaEditor)
    {
        _tilesetProcessor = tilesetProcessor;
        _mapProcessor = mapProcessor;
        _rpgaEditor = rpgaEditor;
    }

    /// <summary>
    /// Process all data and update the database.
    ///
    /// Pipeline phases:
    /// - Conversion Phase: Process tilesets and maps (no database writes)
    /// - Database Phase: Write all results to database
    /// </summary>
    /// <param name="context">Processing context containing configuration and services</param>
    /// <returns>Processing results for external use (e.g., by ConversionRunner)</returns>
    public MasterProcessingResult ProcessAllFiles(ProcessingContext context)
    {
        var logger = context.Logger;
        var services = context.Services;

        try
        {
            logger.LogSection("MASTER PROCESSOR - Starting processing pipeline");

            // ===== CONVERSION PHASE =====
            // All processing happens here, no database writes
            var result = RunConversionPhase(context);

            services.ThrowIfCancellationRequested();

            // ===== DATABASE PHASE =====
            // All database writes happen here, after conversion is complete
            RunDatabasePhase(context, result);

            logger.LogSection("MASTER PROCESSOR - Processing pipeline complete");

            return result;
        }
        catch (OperationCanceledException)
        {
            logger.LogSection("MASTER PROCESSOR - Processing cancelled by user");
            throw;
        }
        catch (Exception ex)
        {
            logger.LogSection("MASTER PROCESSOR - Fatal error");
            logger.LogError("Fatal error", ex);
            logger.LogSectionEnd();
            throw;
        }
    }

    /// <summary>
    /// Runs the conversion phase: processes tilesets and maps without database writes.
    /// </summary>
    private MasterProcessingResult RunConversionPhase(ProcessingContext context)
    {
        var logger = context.Logger;
        var services = context.Services;
        var result = new MasterProcessingResult();

        logger.Log("\n--- CONVERSION PHASE ---");

        services.ThrowIfCancellationRequested();

        // Step 1: Process tilesets
        // Input: context (config + services)
        // Output: tilesetResults
        services.Progress?.BeginStep("Processing tilesets", 1.0 / NumberOfSteps);

        var tilesetResults = _tilesetProcessor.ProcessTilesets(context);
        result.TilesetResults = tilesetResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 2: Process maps
        // Input: config, services, tilesetResults (for tile ID dictionaries)
        // Output: mapResults
        if (tilesetResults.Count > 0)
        {
            services.Progress?.BeginStep("Processing maps", 1.0 / NumberOfSteps);

            var mapResults = _mapProcessor.ProcessMaps(context.Config, services, tilesetResults);
            result.MapResults = mapResults;

            services.Progress?.EndStep();
        }
        else
        {
            logger.Log("\nNo tilesets available - skipping map processing.");
        }

        logger.Log("\n--- CONVERSION PHASE COMPLETE ---");

        return result;
    }

    /// <summary>
    /// Runs the database phase: writes all conversion results to the database.
    /// </summary>
    private void RunDatabasePhase(ProcessingContext context, MasterProcessingResult result)
    {
        var logger = context.Logger;
        var services = context.Services;

        logger.Log("\n--- DATABASE PHASE ---");

        services.ThrowIfCancellationRequested();

        // Step 3: Update tileset database
        // Input: tilesetResults
        // Output: database updated (side effect)
        if (result.TilesetResults.Count > 0)
        {
            services.Progress?.BeginStep("Updating tileset database", 1.0 / NumberOfSteps);

            var reconstructedTilesets = result.TilesetResults
                .Select(r => r.ReconstructedTileset)
                .ToList();

            logger.Log($"\nUpdating database with {reconstructedTilesets.Count} tileset(s)");
            _rpgaEditor.UpdateTilesets(context, reconstructedTilesets);

            services.Progress?.EndStep();
        }
        else
        {
            logger.Log("\nNo tilesets were successfully reconstructed. Tileset database not updated.");
        }

        services.ThrowIfCancellationRequested();

        // Step 4: Update project with maps
        // Input: mapResults
        // Output: project updated (side effect)
        if (result.MapResults != null && result.MapResults.Maps.Count > 0)
        {
            services.Progress?.BeginStep("Updating project with maps", 1.0 / NumberOfSteps);

            _rpgaEditor.UpdateMaps(context, result.MapResults, result.MapResults.MapInfos);

            services.Progress?.EndStep();
        }
        else
        {
            logger.Log("\nNo maps were successfully processed. Project not updated with maps.");
        }

        logger.Log("\n--- DATABASE PHASE COMPLETE ---");
    }
}

/// <summary>
/// Results from the master processing pipeline.
/// Contains all results from sub-processors for external use.
/// </summary>
public class MasterProcessingResult
{
    /// <summary>
    /// Results from tileset processing
    /// </summary>
    public List<TilesetProcessingResult> TilesetResults { get; set; } = new();

    /// <summary>
    /// Results from map processing (null if skipped)
    /// </summary>
    public AllMapsProcessingResult? MapResults { get; set; }
}
