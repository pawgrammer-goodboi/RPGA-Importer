using RPGA_Import.Common;
using RPGA_Import.Database;
using RPGA_Import.Output.Fonts;

namespace RPGA_Import.Processors;

/// <summary>
/// Master processor that orchestrates all individual processors and handles database updates.
///
/// Data Flow (Conversion Phase):
/// 1. ProcessTilesets(context) → tilesetResults
/// 2. ProcessAudio(config, services) → audioResults
/// 3. ProcessParallaxes(config, services) → parallaxResults
/// 4. ProcessCharacters(config, services) → characterResults
/// 5. ProcessPortraits(config, services) → portraitResults
/// 6. ProcessFonts(config, services) → fontResults
/// 7. ProcessUserInterfaces(context, fontResults) → uiResults
/// 8. ProcessMaps(config, services, tilesetResults, audioResults, parallaxResults, characterResults, portraitResults) → mapResults
///
/// Data Flow (Database Phase):
/// 9. UpdateTilesets(tilesetResults) → database updated
/// 10. UpdateFonts(fontResults) → database updated
/// 11. UpdateUserInterfaces(uiResults) → database updated
/// 12. UpdateMaps(mapResults) → database updated
/// 13. UpdateResolution(config) → Cores.json updated
///
/// Conversion is separated from database writes so all processing completes
/// before any database modifications occur.
/// </summary>
public class MasterProcessor
{
    private readonly TilesetProcessor _tilesetProcessor;
    private readonly AudioProcessor _audioProcessor;
    private readonly ParallaxProcessor _parallaxProcessor;
    private readonly CharacterProcessor _characterProcessor;
    private readonly PortraitProcessor _portraitProcessor;
    private readonly FontProcessor _fontProcessor;
    private readonly FontReconstructor _fontReconstructor;
    private readonly UserInterfaceProcessor _uiProcessor;
    private readonly MapProcessor _mapProcessor;
    private readonly RpgaEditor _rpgaEditor;
    private const double NumberOfSteps = 13;

    public MasterProcessor(
        TilesetProcessor tilesetProcessor,
        AudioProcessor audioProcessor,
        ParallaxProcessor parallaxProcessor,
        CharacterProcessor characterProcessor,
        PortraitProcessor portraitProcessor,
        FontProcessor fontProcessor,
        FontReconstructor fontReconstructor,
        UserInterfaceProcessor uiProcessor,
        MapProcessor mapProcessor,
        RpgaEditor rpgaEditor)
    {
        _tilesetProcessor = tilesetProcessor;
        _audioProcessor = audioProcessor;
        _parallaxProcessor = parallaxProcessor;
        _characterProcessor = characterProcessor;
        _portraitProcessor = portraitProcessor;
        _fontProcessor = fontProcessor;
        _fontReconstructor = fontReconstructor;
        _uiProcessor = uiProcessor;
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

        // Step 2: Process audio
        // Input: config, services
        // Output: audioResults (file path mappings for map processing)
        services.Progress?.BeginStep("Processing audio", 1.0 / NumberOfSteps);

        var audioResults = _audioProcessor.ProcessAudio(context.Config, services);
        result.AudioResults = audioResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 3: Process parallaxes
        // Input: config, services
        // Output: parallaxResults (file path and dimension mappings for map processing)
        services.Progress?.BeginStep("Processing parallaxes", 1.0 / NumberOfSteps);

        var parallaxResults = _parallaxProcessor.ProcessParallaxes(context.Config, services);
        result.ParallaxResults = parallaxResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 4: Process characters
        // Input: config, services
        // Output: characterResults (character spritesheet path mappings)
        services.Progress?.BeginStep("Processing characters", 1.0 / NumberOfSteps);

        var characterResults = _characterProcessor.ProcessCharacters(context.Config, services);
        result.CharacterResults = characterResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 5: Process portraits
        // Input: config, services
        // Output: portraitResults (portrait/face image path mappings)
        services.Progress?.BeginStep("Processing portraits", 1.0 / NumberOfSteps);

        var portraitResults = _portraitProcessor.ProcessPortraits(context.Config, services);
        result.PortraitResults = portraitResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 6: Process fonts
        // Input: config, services
        // Output: fontResults (font files and family info)
        services.Progress?.BeginStep("Processing fonts", 1.0 / NumberOfSteps);

        var fontResults = _fontProcessor.ProcessFonts(context.Config, context.Services);
        result.FontResults = fontResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 7: Process user interfaces
        // Input: context, fontResults (for font family index lookup)
        // Output: uiResults (UserInterface objects for database)
        services.Progress?.BeginStep("Processing user interfaces", 1.0 / NumberOfSteps);

        var uiResults = _uiProcessor.ProcessUserInterfaces(context, fontResults);
        result.UserInterfaceResults = uiResults;

        services.Progress?.EndStep();
        services.ThrowIfCancellationRequested();

        // Step 8: Process maps
        // Input: config, services, tilesetResults (for tile ID dictionaries), audioResults (for audio paths), parallaxResults (for parallax info), characterResults (for sprite paths), portraitResults (for face paths)
        // Output: mapResults
        if (tilesetResults.Count > 0)
        {
            services.Progress?.BeginStep("Processing maps", 1.0 / NumberOfSteps);

            var mapResults = _mapProcessor.ProcessMaps(context.Config, services, tilesetResults, audioResults, parallaxResults, characterResults, portraitResults);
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

        // Step 9: Update tileset database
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

        // Step 10: Update font database
        // Input: fontResults
        // Output: database updated (side effect)
        if (result.FontResults != null && result.FontResults.Fonts.Count > 0)
        {
            services.Progress?.BeginStep("Updating font database", 1.0 / NumberOfSteps);

            var reconstructedFonts = _fontReconstructor.ReconstructFonts(result.FontResults);

            logger.Log($"\nUpdating database with {reconstructedFonts.Count} font family/families");
            _rpgaEditor.UpdateFonts(context, reconstructedFonts);

            services.Progress?.EndStep();
        }
        else
        {
            logger.Log("\nNo fonts were successfully processed. Font database not updated.");
        }

        services.ThrowIfCancellationRequested();

        // Step 11: Update UserInterface database
        // Input: uiResults
        // Output: database updated (side effect)
        if (result.UserInterfaceResults != null && result.UserInterfaceResults.HasResults)
        {
            services.Progress?.BeginStep("Updating UserInterface database", 1.0 / NumberOfSteps);

            logger.Log($"\nUpdating database with {result.UserInterfaceResults.Count} UserInterface(s)");
            _rpgaEditor.UpdateUserInterfaces(context, result.UserInterfaceResults.ReconstructedUserInterfaces);

            services.Progress?.EndStep();
        }
        else
        {
            logger.Log("\nNo UserInterfaces were generated. UserInterface database not updated.");
        }

        services.ThrowIfCancellationRequested();

        // Step 12: Update project with maps
        // Input: mapResults, tilesetResults (for shadow slot info), userInterfaceResults (for message UI ID)
        // Output: project updated (side effect)
        if (result.MapResults != null && result.MapResults.Maps.Count > 0)
        {
            services.Progress?.BeginStep("Updating project with maps", 1.0 / NumberOfSteps);

            _rpgaEditor.UpdateMaps(context, result.MapResults, result.MapResults.MapInfos, result.TilesetResults, result.UserInterfaceResults);

            services.Progress?.EndStep();
        }
        else
        {
            logger.Log("\nNo maps were successfully processed. Project not updated with maps.");
        }

        services.ThrowIfCancellationRequested();

        // Step 13: Update core resolution
        // Input: context.Config.GameResolutionWidth, context.Config.GameResolutionHeight
        // Output: Cores.json updated (side effect)
        services.Progress?.BeginStep("Updating core resolution", 1.0 / NumberOfSteps);

        logger.Log($"\nUpdating core resolution to {context.Config.GameResolutionWidth}x{context.Config.GameResolutionHeight}");
        _rpgaEditor.UpdateResolution(context, context.Config.GameResolutionWidth, context.Config.GameResolutionHeight);

        services.Progress?.EndStep();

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
    /// Results from audio processing
    /// </summary>
    public AudioProcessingResult AudioResults { get; set; } = new();

    /// <summary>
    /// Results from parallax processing
    /// </summary>
    public ParallaxProcessingResult ParallaxResults { get; set; } = new();

    /// <summary>
    /// Results from character processing
    /// </summary>
    public CharacterProcessingResult CharacterResults { get; set; } = new();

    /// <summary>
    /// Results from portrait processing
    /// </summary>
    public PortraitProcessingResult PortraitResults { get; set; } = new();

    /// <summary>
    /// Results from font processing (null if skipped)
    /// </summary>
    public FontProcessingResult? FontResults { get; set; }

    /// <summary>
    /// Results from user interface processing (null if skipped)
    /// </summary>
    public UserInterfaceProcessingResult? UserInterfaceResults { get; set; }

    /// <summary>
    /// Results from map processing (null if skipped)
    /// </summary>
    public AllMapsProcessingResult? MapResults { get; set; }
}
