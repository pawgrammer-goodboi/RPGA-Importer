using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Input;
using RPGA_Import.Input.Maps;
using RPGA_Import.Output;
using RPGA_Import.Processors;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Common;

/// <summary>
/// Result of extracting universal tiles from a single sheet.
/// Captures all data produced by tile extraction for explicit data flow.
/// </summary>
public class SheetExtractionResult
{
    /// <summary>
    /// The sheet type that was processed
    /// </summary>
    public required TilesetSheetType SheetType { get; init; }

    /// <summary>
    /// All universal tiles extracted from the sheet
    /// </summary>
    public required List<AbstractTileType> Tiles { get; init; }

    /// <summary>
    /// Terraforming tiles extracted from A1 sheet (for A2 processing).
    /// Only populated for A1 sheets.
    /// </summary>
    public List<TerraformingTileType>? A1TerraformingTiles { get; init; }

    /// <summary>
    /// Source file path of the sheet image
    /// </summary>
    public required string SourcePath { get; init; }

    /// <summary>
    /// Original filename without extension
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// Whether this result contains any tiles
    /// </summary>
    public bool HasTiles => Tiles.Count > 0;

    /// <summary>
    /// Whether this result contains A1 terraforming tiles for A2 processing
    /// </summary>
    public bool HasA1TerraformingTiles => A1TerraformingTiles != null && A1TerraformingTiles.Count > 0;
}

/// <summary>
/// Result of writing/reconstructing a single sheet.
/// Captures output data including file paths, positions, and generated details.
/// </summary>
public class SheetWriteResult
{
    /// <summary>
    /// The sheet type that was processed
    /// </summary>
    public required TilesetSheetType SheetType { get; init; }

    /// <summary>
    /// Generated tileset details for this sheet
    /// </summary>
    public required List<TilesetDetails> GeneratedDetails { get; init; }

    /// <summary>
    /// Tile positions in the reconstructed sheet
    /// </summary>
    public required List<TilePosition> TilePositions { get; init; }

    /// <summary>
    /// Full path to the reconstructed image file
    /// </summary>
    public required string ReconstructedImagePath { get; init; }

    /// <summary>
    /// Whether details JSON was written (debug mode)
    /// </summary>
    public string? DetailsJsonPath { get; init; }

    /// <summary>
    /// Whether metadata was written (debug mode)
    /// </summary>
    public string? MetadataPath { get; init; }
}

/// <summary>
/// Result of processing a single sheet through the full pipeline
/// (extraction -> writing -> mapping -> dictionary building).
/// </summary>
public class SheetProcessingResult
{
    /// <summary>
    /// The sheet type that was processed
    /// </summary>
    public required TilesetSheetType SheetType { get; init; }

    /// <summary>
    /// Extraction result containing universal tiles
    /// </summary>
    public required SheetExtractionResult ExtractionResult { get; init; }

    /// <summary>
    /// Write result containing output paths and positions
    /// </summary>
    public required SheetWriteResult WriteResult { get; init; }

    /// <summary>
    /// Tile mappings from universal tiles to output positions
    /// </summary>
    public required List<UniversalTileMapping> TileMappings { get; init; }

    /// <summary>
    /// For A1 (Animated) sheets: terraforming tiles extracted during reconstruction.
    /// These should be cached by the caller and passed to A2 processing.
    /// Null for non-A1 sheets.
    /// </summary>
    public List<TerraformingTileType>? ExtractedTerraformingTiles { get; init; }

    /// <summary>
    /// Number of tiles processed successfully
    /// </summary>
    public int TileCount => ExtractionResult.Tiles.Count;

    /// <summary>
    /// Whether this sheet was processed successfully
    /// </summary>
    public bool Success => TileCount > 0;

    /// <summary>
    /// Whether this result has terraforming tiles that should be cached for A2 processing
    /// </summary>
    public bool HasTerraformingTilesToCache =>
        ExtractedTerraformingTiles != null && ExtractedTerraformingTiles.Count > 0;
}

/// <summary>
/// Exception thrown when a processing operation fails in a way that should
/// halt the entire pipeline and trigger cleanup.
/// </summary>
public class ProcessingException : Exception
{
    /// <summary>
    /// The processing stage where the error occurred
    /// </summary>
    public string Stage { get; }

    /// <summary>
    /// Optional context about what was being processed
    /// </summary>
    public string? ItemContext { get; }

    public ProcessingException(string stage, string message, string? itemContext = null)
        : base(FormatMessage(stage, message, itemContext))
    {
        Stage = stage;
        ItemContext = itemContext;
    }

    public ProcessingException(string stage, string message, Exception innerException, string? itemContext = null)
        : base(FormatMessage(stage, message, itemContext), innerException)
    {
        Stage = stage;
        ItemContext = itemContext;
    }

    private static string FormatMessage(string stage, string message, string? itemContext)
    {
        if (string.IsNullOrEmpty(itemContext))
            return $"[{stage}] {message}";
        return $"[{stage}] {message} (processing: {itemContext})";
    }
}

/// <summary>
/// Exception thrown when data loading fails.
/// Indicates the caller should handle gracefully (e.g., skip item) rather than halt entirely.
/// </summary>
public class DataLoadException : Exception
{
    /// <summary>
    /// Path to the file that failed to load
    /// </summary>
    public string? FilePath { get; }

    public DataLoadException(string message, string? filePath = null)
        : base(filePath != null ? $"{message}: {filePath}" : message)
    {
        FilePath = filePath;
    }

    public DataLoadException(string message, Exception innerException, string? filePath = null)
        : base(filePath != null ? $"{message}: {filePath}" : message, innerException)
    {
        FilePath = filePath;
    }
}
