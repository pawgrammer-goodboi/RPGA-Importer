using RPGA_Import.Common;
using RPGA_Import.Input;
using RPGA_Import.Processors;

namespace RPGA_Import.Processors.TilesetProcessing;

/// <summary>
/// Groups all input parameters needed to process a single tileset sheet.
/// Separates input concerns (source format) from output concerns (reconstruction).
/// All dependencies are explicit - no hidden context object.
/// </summary>
public class SheetProcessingInput
{
    /// <summary>
    /// Directory containing the input tileset images.
    /// </summary>
    public required string InputTilesetDir { get; init; }

    /// <summary>
    /// Directory where output files will be written.
    /// </summary>
    public required string OutputTilesetFolder { get; init; }

    /// <summary>
    /// Name of the tileset file (without extension).
    /// </summary>
    public required string TilesetFileName { get; init; }

    /// <summary>
    /// Index of this sheet within the tileset (determines sheet type).
    /// </summary>
    public required int SheetIndex { get; init; }

    /// <summary>
    /// Name of the parent tileset (for caching and logging).
    /// </summary>
    public required string TilesetName { get; init; }

    /// <summary>
    /// RPG Maker tile flags array for this tileset.
    /// </summary>
    public required int[] Flags { get; init; }

    /// <summary>
    /// Output directory for relative path calculation.
    /// </summary>
    public required string OutputDirectory { get; init; }

    /// <summary>
    /// Whether to output intermediate debug files.
    /// </summary>
    public required bool DebugMode { get; init; }

    /// <summary>
    /// Tracks created files for cleanup on cancellation.
    /// </summary>
    public required TransformationState FileTracker { get; init; }

    /// <summary>
    /// Full path to the source image file.
    /// </summary>
    public string SourcePath => Path.Combine(InputTilesetDir, TilesetFileName + ".png");

    /// <summary>
    /// Whether the source file exists.
    /// </summary>
    public bool SourceExists => File.Exists(SourcePath);

    /// <summary>
    /// The sheet type derived from the sheet index.
    /// </summary>
    public TilesetSheetType SheetType => TilesetSheetTypeExtensions.FromIndex(SheetIndex);
}
