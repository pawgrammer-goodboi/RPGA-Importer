using RPGA_Import.Common;
using RPGA_Import.Input;
using RPGA_Import.Input.Maps;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Processors.TilesetProcessing;

/// <summary>
/// Result of building dictionary entries for a processed sheet.
/// Returns new entries rather than mutating external state.
/// </summary>
public class DictionaryBuildResult
{
    /// <summary>
    /// The sheet type that was processed.
    /// </summary>
    public required TilesetSheetType SheetType { get; init; }

    /// <summary>
    /// New tile ID dictionary entries to add.
    /// </summary>
    public required Dictionary<int, ResolvedTile> NewEntries { get; init; }

    /// <summary>
    /// The slot category that was used.
    /// </summary>
    public required TilesetSlotCategory SlotCategory { get; init; }

    /// <summary>
    /// The slot order that was used (for incrementing).
    /// </summary>
    public required int SlotOrderUsed { get; init; }

    /// <summary>
    /// Number of entries added for the main sheet.
    /// </summary>
    public int MainEntryCount => NewEntries.Count;
}

/// <summary>
/// Builds tile ID dictionary entries from sheet processing results.
/// Returns explicit results instead of mutating external state.
/// </summary>
public class TileIdDictionaryPopulator
{
    private readonly ILogger? _logger;

    public TileIdDictionaryPopulator(ILogger? logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Builds dictionary entries for a processed sheet.
    /// Returns new entries to be merged rather than mutating state directly.
    /// </summary>
    /// <param name="sheetResult">The sheet processing result</param>
    /// <param name="currentSlotOrders">Current slot orders by category (read-only)</param>
    /// <param name="a1UniversalTiles">A1 tiles for terraforming entries (only needed for A2)</param>
    /// <returns>Result containing new dictionary entries to merge</returns>
    public DictionaryBuildResult BuildDictionaryEntries(
        SheetProcessingResult sheetResult,
        IReadOnlyDictionary<TilesetSlotCategory, int> currentSlotOrders,
        List<AbstractTileType>? a1UniversalTiles = null)
    {
        var sheetType = sheetResult.SheetType;
        var slotCategory = GetSlotCategory(sheetType);
        int slotOrder = currentSlotOrders.GetValueOrDefault(slotCategory, 0);

        // Build tile ID dictionary entries into a new dictionary
        var newEntries = new Dictionary<int, ResolvedTile>();

        TileIdDictionaryBuilder.BuildDictionaryForSheet(
            sheetResult.TileMappings,
            sheetType,
            newEntries,
            slotOrder,
            sheetType == TilesetSheetType.A1 ? sheetResult.ExtractionResult.Tiles : null);

        // For A2, also build A1 terraforming dictionary entries
        if (sheetType == TilesetSheetType.A2 && a1UniversalTiles != null)
        {
            TileIdDictionaryBuilder.BuildA1TerraformingDictionaryEntries(
                a1UniversalTiles,
                sheetResult.ExtractionResult.Tiles.Count,
                sheetResult.WriteResult.ReconstructedImagePath,
                newEntries,
                slotOrder);
            _logger?.Log($"  Added A1 terraforming tiles to tile ID dictionary");
        }

        return new DictionaryBuildResult
        {
            SheetType = sheetType,
            NewEntries = newEntries,
            SlotCategory = slotCategory,
            SlotOrderUsed = slotOrder
        };
    }

    /// <summary>
    /// Gets the tileset slot category for a given sheet type.
    /// </summary>
    public static TilesetSlotCategory GetSlotCategory(TilesetSheetType sheetType)
    {
        return sheetType switch
        {
            TilesetSheetType.A1 => TilesetSlotCategory.Animated,
            TilesetSheetType.A2 => TilesetSlotCategory.Terraforming,
            TilesetSheetType.A3 => TilesetSlotCategory.Structural,
            TilesetSheetType.A4 => TilesetSlotCategory.Structural,
            _ => TilesetSlotCategory.Flat
        };
    }
}
