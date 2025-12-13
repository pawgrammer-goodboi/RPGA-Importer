using System.Collections.ObjectModel;
using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Common;
using RPGA_Import.Input;
using RPGA_Import.Output;
using RPGA_Import.Processors.TilesetProcessing;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.PathConstants;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes tilesets by organizing tileset images into output folders.
/// Orchestrates the tileset processing pipeline through specialized components.
///
/// Data Flow:
/// - Input: ProcessingContext (config + services)
/// - Output: List&lt;TilesetProcessingResult&gt;
///
/// Internal flow per tileset:
/// 1. Load tileset data from JSON
/// 2. For each sheet: Extract → Write → Map
/// 3. Build final result with all mappings
///
/// A1→A2 Terraforming Tile Flow:
/// The A1 (Animated) sheet contains both animated tiles AND non-animated terraforming tiles.
/// When A1 is processed, the terraforming tiles are extracted and cached.
/// When A2 (Terraforming) is processed, the cached A1 tiles are appended to the A2 output.
/// This flow is managed explicitly in ProcessAllSheets() where it's visible.
/// </summary>
public class TilesetProcessor
{
    private readonly ILogger _logger;
    private readonly RpgMakerUniversalExtractor _universalExtractor;
    private readonly TilesetDataLoader _dataLoader;
    private readonly TilesetResultBuilder _resultBuilder;
    private readonly OutputSlotMappingRegistry _outputSlotMappingRegistry;

    /// <summary>
    /// The source filename for the shadow spritesheet (relative to executable's parent directory)
    /// </summary>
    private const string ShadowSourceFilename = "shadows.png";

    /// <summary>
    /// The relative path within Assets folder
    /// </summary>
    private const string AssetsFolder = "Assets";

    /// <summary>
    /// The output path for shadow spritesheets (relative to Content folder)
    /// </summary>
    public const string ShadowOutputPath = "Tiles/RMMZ/shadows.png";

    public TilesetProcessor(
        ILogger logger,
        RpgMakerUniversalExtractor universalExtractor,
        TilesetDataLoader dataLoader,
        TilesetResultBuilder resultBuilder,
        OutputSlotMappingRegistry outputSlotMappingRegistry)
    {
        _logger = logger;
        _universalExtractor = universalExtractor;
        _dataLoader = dataLoader;
        _resultBuilder = resultBuilder;
        _outputSlotMappingRegistry = outputSlotMappingRegistry;
    }

    /// <summary>
    /// Process all tilesets using RPG Architect Importer's export functionality.
    /// Also copies the shadow spritesheet and adds shadow slots to each tileset.
    /// </summary>
    /// <param name="context">Processing context with config and services</param>
    /// <returns>List of TilesetProcessingResult containing files and database data</returns>
    /// <exception cref="ProcessingException">Thrown on fatal processing errors</exception>
    public List<TilesetProcessingResult> ProcessTilesets(ProcessingContext context)
    {
        // Extract what we need from context
        var config = context.Config;
        var services = context.Services;

        try
        {
            // Load tileset data from input directory
            var tilesets = _dataLoader.LoadTilesetData(
                config.InputDirectory,
                services.CancellationToken);

            if (tilesets.Count == 0)
            {
                _logger.Log("\nNo tilesets loaded. Aborting tileset processing.");
                return new List<TilesetProcessingResult>();
            }

            services.ThrowIfCancellationRequested();

            _logger.LogSection("PROCESSING TILESETS");

            // Process shadow spritesheet first (copies file if available)
            string? shadowFilePath = ProcessShadowSpritesheet(config, services);

            var results = new List<TilesetProcessingResult>();
            string inputTilesetDir = _dataLoader.ValidateTilesetImagesDirectory(config.InputDirectory);

            for (int i = 0; i < tilesets.Count; i++)
            {
                services.ThrowIfCancellationRequested();

                var tileset = tilesets[i];

                if (String.IsNullOrWhiteSpace(tileset.Name))
                    continue;

                // Report progress for this tileset
                services.Progress?.ReportProgress((double)i / tilesets.Count, $"Processing tileset: {tileset.Name}");

                var result = ProcessTileset(
                    tileset,
                    inputTilesetDir,
                    config,
                    services);

                if (result != null)
                {
                    // Add shadow slot if shadow spritesheet is available
                    if (!string.IsNullOrEmpty(shadowFilePath))
                    {
                        result.ShadowSlotIndex = AddShadowSlotToTileset(result.ReconstructedTileset, shadowFilePath);
                    }

                    results.Add(result);
                }
            }

            services.ThrowIfCancellationRequested();

            // Report completion of tileset processing
            services.Progress?.ReportProgress(1.0, "All tilesets processed");

            _logger.LogSection("PROCESSING COMPLETE");

            return results;
        }
        catch (DataLoadException ex)
        {
            _logger.LogError("Failed to load tileset data", ex);
            return new List<TilesetProcessingResult>();
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("TILESET PROCESSING CANCELLED");
            throw;
        }
        catch (ProcessingException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ProcessingException("Tileset Processing", "Fatal error during tileset processing", ex);
        }
    }

    /// <summary>
    /// Process a single tileset.
    /// </summary>
    /// <param name="tileset">Tileset data to process</param>
    /// <param name="inputTilesetDir">Directory containing input tileset images</param>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, state, etc.)</param>
    private TilesetProcessingResult? ProcessTileset(
        TilesetData tileset,
        string inputTilesetDir,
        ProcessingConfig config,
        ProcessingServices services)
    {
        _logger.Log($"\nProcessing tileset: '{tileset.Name}' (ID: {tileset.Id})");

        // Create output folder for this tileset
        string outputTilesetFolder = CreateTilesetOutputFolder(
            config.OutputDirectory,
            tileset.Name,
            services.State);

        // Create components for this tileset
        var universalWriter = new UniversalTileWriter(_logger);
        var sheetProcessor = new SheetProcessor(_universalExtractor, _outputSlotMappingRegistry, _logger);
        var dictionaryPopulator = new TileIdDictionaryPopulator(_logger);

        // Initialize tracking state
        var processingState = new TilesetProcessingState();

        // Process all sheets for this tileset
        ProcessAllSheets(
            tileset,
            inputTilesetDir,
            outputTilesetFolder,
            universalWriter,
            sheetProcessor,
            dictionaryPopulator,
            processingState,
            config,
            services);

        _logger.Log($"  Summary: {processingState.ProcessedCount} processed, {processingState.ErrorCount} errors");

        // Build and return final result
        return _resultBuilder.BuildResult(
            tileset,
            outputTilesetFolder,
            processingState,
            services.State);
    }

    /// <summary>
    /// Creates the output folder for a tileset.
    /// </summary>
    /// <param name="outputDirectory">Base output directory</param>
    /// <param name="tilesetName">Name of the tileset</param>
    /// <param name="fileTracker">Tracks created directories for cleanup</param>
    private string CreateTilesetOutputFolder(
        string outputDirectory,
        string tilesetName,
        TransformationState fileTracker)
    {
        string outputTilesetFolder = GetTilesetOutputPath(
            outputDirectory, TilesetResultBuilder.SanitizeFolderName(tilesetName));

        try
        {
            Directory.CreateDirectory(outputTilesetFolder);
            fileTracker.TrackDirectory(outputTilesetFolder);
            _logger.Log($"  Created folder: {outputTilesetFolder}");
            return outputTilesetFolder;
        }
        catch (Exception ex)
        {
            throw new ProcessingException("Tileset Processing",
                "Failed to create output folder", ex, tilesetName);
        }
    }

    /// <summary>
    /// Process all sheets for a tileset.
    ///
    /// A1→A2 Terraforming Tile Flow (managed here for visibility):
    /// 1. When A1 is processed, it returns ExtractedTerraformingTiles in the result
    /// 2. We cache these tiles in cachedA1TerraformingTiles
    /// 3. When A2 is processed, we pass the cached tiles to be appended to the A2 output
    /// </summary>
    private void ProcessAllSheets(
        TilesetData tileset,
        string inputTilesetDir,
        string outputTilesetFolder,
        UniversalTileWriter universalWriter,
        SheetProcessor sheetProcessor,
        TileIdDictionaryPopulator dictionaryPopulator,
        TilesetProcessingState state,
        ProcessingConfig config,
        ProcessingServices services)
    {
        // A1→A2 Terraforming Tile Cache:
        // When processing A1 (Animated), terraforming tiles are extracted and stored here.
        // When processing A2 (Terraforming), these tiles are passed to be appended to the output.
        List<TerraformingTileType>? cachedA1TerraformingTiles = null;

        for (int sheetIndex = 0; sheetIndex < tileset.TilesetNames.Length; sheetIndex++)
        {
            string tilesetFileName = tileset.TilesetNames[sheetIndex];

            if (String.IsNullOrWhiteSpace(tilesetFileName))
                continue;

            services.ThrowIfCancellationRequested();

            try
            {
                var sheetInput = new SheetProcessingInput
                {
                    InputTilesetDir = inputTilesetDir,
                    OutputTilesetFolder = outputTilesetFolder,
                    TilesetFileName = tilesetFileName,
                    SheetIndex = sheetIndex,
                    TilesetName = tileset.Name,
                    Flags = tileset.Flags,
                    OutputDirectory = config.OutputDirectory,
                    DebugMode = config.DebugMode,
                    FileTracker = services.State
                };

                // Determine if this is an A2 sheet that needs the cached A1 terraforming tiles
                var a1TilesForA2 = sheetInput.SheetType == TilesetSheetType.A2
                    ? cachedA1TerraformingTiles
                    : null;

                var sheetResult = sheetProcessor.ProcessSheet(sheetInput, universalWriter, a1TilesForA2);

                if (sheetResult != null)
                {
                    // A1→A2 Flow: Cache terraforming tiles extracted from A1 for later A2 processing
                    if (sheetResult.HasTerraformingTilesToCache)
                    {
                        cachedA1TerraformingTiles = sheetResult.ExtractedTerraformingTiles;
                        _logger.Log($"    Cached {cachedA1TerraformingTiles!.Count} terraforming tiles from A1 for A2 processing");
                    }

                    // Store A1 tiles for later A2 processing (for dictionary building)
                    if (sheetResult.SheetType == TilesetSheetType.A1)
                    {
                        state.A1UniversalTiles = sheetResult.ExtractionResult.Tiles;
                    }

                    // Store mappings by sheet type
                    state.TileMappingsBySheet[sheetResult.SheetType] = sheetResult.TileMappings;

                    // Build dictionary entries - returns explicit result instead of mutating state
                    var dictResult = dictionaryPopulator.BuildDictionaryEntries(
                        sheetResult,
                        state.GetSlotOrders(),
                        state.A1UniversalTiles);

                    // Merge the result into state
                    state.MergeDictionaryResult(dictResult);

                    // Collect generated details and mappings
                    // Map input sheet type to output slot type at the processor boundary
                    var (outputSlotType, _) = _outputSlotMappingRegistry.GetMapping(sheetResult.SheetType);
                    state.AddGeneratedDetails(outputSlotType, sheetResult.WriteResult.GeneratedDetails);
                    state.AllTileMappings.AddRange(sheetResult.TileMappings);

                    state.ProcessedCount++;
                    _logger.Log($"  Created {sheetResult.WriteResult.TilePositions.Count} tile mappings, {state.TileIdDictionary.Count} total tile IDs");
                }
                else
                {
                    state.ErrorCount++;
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Log($"  Processing cancelled for {tilesetFileName}");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError($"  Error processing {tilesetFileName}", ex);
                state.ErrorCount++;
            }
        }
    }

    /// <summary>
    /// Process the shadow spritesheet - copy from Assets to output.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services</param>
    /// <returns>Output path for shadow spritesheet (relative to Content), or null if not found</returns>
    private string? ProcessShadowSpritesheet(ProcessingConfig config, ProcessingServices services)
    {
        try
        {
            // Find the shadow source file
            string? sourcePath = FindShadowSourceFile();

            if (sourcePath == null)
            {
                _logger.Log("Shadow spritesheet not found - shadows will not be rendered.");
                _logger.Log("  Expected location: ../Assets/shadows.png (relative to executable)");
                return null;
            }

            _logger.Log($"Found shadow spritesheet: {sourcePath}");

            services.ThrowIfCancellationRequested();

            // Create output directory
            string outputDir = Path.Combine(config.OutputDirectory, "Content", "Tiles", "RMMZ");
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
                _logger.Log($"  Created directory: {outputDir}");
            }

            // Copy the shadow file
            string outputPath = Path.Combine(config.OutputDirectory, "Content", ShadowOutputPath);
            File.Copy(sourcePath, outputPath, overwrite: true);
            services.State.TrackFile(outputPath);

            _logger.Log($"Copied shadow spritesheet to: Content/{ShadowOutputPath}");

            return ShadowOutputPath;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing shadow spritesheet", ex);
            // Don't throw - shadows are optional, we can continue without them
            return null;
        }
    }

    /// <summary>
    /// Find the shadow source file at ../Assets/shadows.png relative to executable.
    /// </summary>
    private static string? FindShadowSourceFile()
    {
        var exeDir = Path.GetDirectoryName(Environment.ProcessPath);
        if (string.IsNullOrEmpty(exeDir))
            return null;

        var path = Path.Combine(exeDir, "..", AssetsFolder, ShadowSourceFilename);
        return File.Exists(path) ? Path.GetFullPath(path) : null;
    }

    /// <summary>
    /// Adds a shadow slot to the tileset's FlatSlots.
    /// </summary>
    /// <param name="tileset">The tileset to add the shadow slot to</param>
    /// <param name="shadowFilePath">Path to the shadow spritesheet (relative to Content folder)</param>
    /// <returns>The slot index of the shadow slot (for use in map reconstruction)</returns>
    private int AddShadowSlotToTileset(Tileset tileset, string shadowFilePath)
    {
        if (tileset.FlatSlots == null)
        {
            tileset.FlatSlots = new ObservableCollection<TilesetDetails>();
        }

        // Create the shadow tileset details
        // Shadow spritesheet is a simple grid of 24x24 corner tiles
        var shadowDetails = new TilesetDetails
        {
            ImageSource = shadowFilePath,
            IsTerraforming = false,
            UnitHeight = 1.0f,
            Metadata = null
        };

        tileset.FlatSlots.Add(shadowDetails);

        // Calculate slot index:
        // 0-2: Animated slots (A, B, C)
        // 3-5: Terraforming slots (A, B, C)
        // 6-8: Structure slots (A, B, C)
        // 9+: Flat slots
        int flatSlotIndex = tileset.FlatSlots.Count - 1;
        int totalSlotIndex = 9 + flatSlotIndex;

        _logger.Log($"  Added shadow slot at index {totalSlotIndex} (FlatSlots[{flatSlotIndex}])");

        return totalSlotIndex;
    }
}
