using RPGA_Import.Common;
using RPGA_Import.Input;
using RPGA_Import.Output;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Processors.TilesetProcessing;

/// <summary>
/// Processes individual tileset sheets through the extraction, writing, and mapping pipeline.
///
/// Architecture:
/// - Input processing (ExtractSheet): Converts RPG Maker format → Universal tiles
///   The extractor knows about RPG Maker's sheet layouts (A1-A5, B-E) and tile formats.
///
/// - Output processing (WriteSheet): Converts Universal tiles → Output files
///   The writer works with universal tile types (AnimatedTileType, TerraformingTileType, etc.)
///   and uses the sheet type to determine output layout/slot configuration.
///
/// - The SheetType serves dual purpose:
///   1. Input: Determines which RPG Maker extraction algorithm to use
///   2. Output: Determines which output slot/layout to use (via OutputSlotMappingRegistry)
///
/// - Universal tiles are the bridge between input and output - they don't carry
///   information about their source format, only their semantic type.
///
/// A1→A2 Terraforming Tile Flow:
/// - When processing A1 (Animated), terraforming tiles are extracted and returned in the result
/// - When processing A2 (Terraforming), the caller passes these tiles via the cache
/// - This flow is managed at the TilesetProcessor level where it's visible
/// </summary>
public class SheetProcessor
{
    private readonly RpgMakerUniversalExtractor _universalExtractor;
    private readonly OutputSlotMappingRegistry _outputSlotMappingRegistry;
    private readonly ILogger? _logger;

    public SheetProcessor(
        RpgMakerUniversalExtractor extractor,
        OutputSlotMappingRegistry outputSlotMappingRegistry,
        ILogger? logger)
    {
        _universalExtractor = extractor;
        _outputSlotMappingRegistry = outputSlotMappingRegistry;
        _logger = logger;
    }

    /// <summary>
    /// Processes a single sheet within a tileset using grouped input parameters.
    /// </summary>
    /// <param name="input">Sheet processing input parameters</param>
    /// <param name="universalWriter">Writer for output tiles</param>
    /// <param name="a1TerraformingTiles">
    /// For A2 (Terraforming) sheets: terraforming tiles extracted from A1 to append.
    /// Pass null for non-A2 sheets.
    /// </param>
    /// <returns>Sheet processing result, or null if sheet not found</returns>
    public SheetProcessingResult? ProcessSheet(
        SheetProcessingInput input,
        UniversalTileWriter universalWriter,
        List<TerraformingTileType>? a1TerraformingTiles = null)
    {
        if (!input.SourceExists)
        {
            _logger?.Log($"  Not found: {input.TilesetFileName}");
            return null;
        }

        _logger?.Log($"  Processing: {input.TilesetFileName}");

        var sheetType = input.SheetType;

        // Extract universal tiles (input processing - RPG Maker format)
        var extractionResult = ExtractSheet(input);

        // Write reconstructed sheet (output processing - universal format)
        // Pass a1TerraformingTiles for A2 processing, get back extracted tiles from A1
        var (writeResult, extractedTerraformingTiles) = WriteSheet(
            input, extractionResult, universalWriter, a1TerraformingTiles);

        // Create tile mappings
        var tileMappings = CreateTileMappings(extractionResult, writeResult, sheetType);

        return new SheetProcessingResult
        {
            SheetType = sheetType,
            ExtractionResult = extractionResult,
            WriteResult = writeResult,
            TileMappings = tileMappings,
            // For A1: these are the terraforming tiles extracted during reconstruction
            // The caller should cache these for later A2 processing
            ExtractedTerraformingTiles = extractedTerraformingTiles
        };
    }

    /// <summary>
    /// Extracts universal tiles from a sheet image (input processing - RPG Maker format).
    /// </summary>
    private SheetExtractionResult ExtractSheet(SheetProcessingInput input)
    {
        _logger?.Log($"  Extracting universal tiles from RPG Maker format...");

        var universalTiles = _universalExtractor.ExtractUniversalTiles(
            input.SourcePath, input.SheetType, input.Flags);

        _logger?.Log($"  Extracted {universalTiles.Count} universal tiles");

        // Extract A1 terraforming tiles for later A2 processing
        List<TerraformingTileType>? a1TerraformingTiles = null;
        if (input.SheetType == TilesetSheetType.A1)
        {
            a1TerraformingTiles = universalTiles.OfType<TerraformingTileType>().ToList();
        }

        return new SheetExtractionResult
        {
            SheetType = input.SheetType,
            Tiles = universalTiles,
            A1TerraformingTiles = a1TerraformingTiles,
            SourcePath = input.SourcePath,
            FileName = input.TilesetFileName
        };
    }

    /// <summary>
    /// Writes extracted tiles to output and generates details (output processing - universal format).
    /// Maps from input sheet type to output slot type at this boundary.
    /// </summary>
    /// <param name="input">Sheet processing input</param>
    /// <param name="extractionResult">Extracted tiles from input processing</param>
    /// <param name="universalWriter">Writer for output</param>
    /// <param name="a1TerraformingTiles">For A2: terraforming tiles from A1 to append</param>
    /// <returns>Write result and any extracted terraforming tiles (for A1)</returns>
    private (SheetWriteResult Result, List<TerraformingTileType>? ExtractedTerraformingTiles) WriteSheet(
        SheetProcessingInput input,
        SheetExtractionResult extractionResult,
        UniversalTileWriter universalWriter,
        List<TerraformingTileType>? a1TerraformingTiles)
    {
        // Map input sheet type to output slot type and config
        var (outputSlotType, outputSlotConfig) = _outputSlotMappingRegistry.GetMapping(extractionResult.SheetType);

        // Write tiles - pass a1TerraformingTiles for A2 sheets, get back extracted tiles for A1 sheets
        var (generatedDetails, tilePositions, extractedTerraformingTiles) = universalWriter.WriteUniversalTiles(
            extractionResult.Tiles,
            input.OutputTilesetFolder,
            extractionResult.FileName,
            outputSlotType,
            input.OutputDirectory,
            outputSlotConfig,
            a1TerraformingTiles,
            input.DebugMode);

        string reconstructedImagePath = Path.Combine(input.OutputTilesetFolder,
            $"{extractionResult.FileName}_reconstructed.png");
        input.FileTracker.TrackFile(reconstructedImagePath);

        string? detailsJsonPath = null;
        string? metadataPath = null;

        if (input.DebugMode)
        {
            detailsJsonPath = Path.Combine(input.OutputTilesetFolder, $"{extractionResult.FileName}_details.json");
            metadataPath = Path.Combine(input.OutputTilesetFolder, $"{extractionResult.FileName}_universal.txt");
            input.FileTracker.TrackFile(detailsJsonPath);
            input.FileTracker.TrackFile(metadataPath);
        }

        var writeResult = new SheetWriteResult
        {
            SheetType = extractionResult.SheetType,
            GeneratedDetails = generatedDetails,
            TilePositions = tilePositions,
            ReconstructedImagePath = reconstructedImagePath,
            DetailsJsonPath = detailsJsonPath,
            MetadataPath = metadataPath
        };

        return (writeResult, extractedTerraformingTiles);
    }

    /// <summary>
    /// Creates tile mappings from extraction and write results.
    /// Maps universal tiles to their positions in the output spritesheet.
    /// </summary>
    /// <remarks>
    /// For A1 sheets, terraforming tiles are excluded from mappings here because they're
    /// placed in the A2 output sheet instead. The mapping is done based on tile type
    /// (TerraformingTileType), not sheet type, demonstrating the input/output separation.
    /// </remarks>
    private List<UniversalTileMapping> CreateTileMappings(
        SheetExtractionResult extractionResult,
        SheetWriteResult writeResult,
        TilesetSheetType sheetType)
    {
        var mappings = new List<UniversalTileMapping>();
        var tiles = extractionResult.Tiles;
        var positions = writeResult.TilePositions;

        // Check if we need to filter out terraforming tiles (A1 case)
        // This is the one place where sheet type affects mapping - terraforming tiles
        // from A1 are placed in A2 output, so they don't have positions in A1 output.
        bool hasExcludedTerraformingTiles = sheetType == TilesetSheetType.A1
            && tiles.Any(t => t is TerraformingTileType);

        if (hasExcludedTerraformingTiles)
        {
            // A1: tilePositions only contains animated tiles, skip terraforming
            int positionIndex = 0;
            for (int i = 0; i < tiles.Count && positionIndex < positions.Count; i++)
            {
                var tile = tiles[i];
                if (tile is TerraformingTileType)
                    continue;

                var position = positions[positionIndex++];
                mappings.Add(CreateMapping(tile, writeResult.ReconstructedImagePath, position));
            }
        }
        else
        {
            // Standard case: positions correspond directly to tiles
            for (int i = 0; i < tiles.Count && i < positions.Count; i++)
            {
                mappings.Add(CreateMapping(tiles[i], writeResult.ReconstructedImagePath, positions[i]));
            }
        }

        return mappings;
    }

    /// <summary>
    /// Creates a single tile mapping.
    /// </summary>
    private UniversalTileMapping CreateMapping(
        AbstractTileType tile,
        string spritesheetPath,
        TilePosition position)
    {
        return new UniversalTileMapping(
            tile,
            spritesheetPath,
            position.TileRow,
            position.TileColumn,
            position.CornerX,
            position.CornerY);
    }
}
