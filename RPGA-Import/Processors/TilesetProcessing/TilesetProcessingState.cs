using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Input;
using RPGA_Import.Output;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Processors.TilesetProcessing;

/// <summary>
/// Tracks state during processing of a single tileset.
/// Accumulates results from each sheet for final tileset construction.
/// </summary>
public class TilesetProcessingState
{
    public int ProcessedCount { get; set; }
    public int ErrorCount { get; set; }

    /// <summary>
    /// Generated tileset details by output slot type.
    /// Keyed by OutputSlotType (output format) rather than TilesetSheetType (input format)
    /// to maintain proper separation between input and output layers.
    /// </summary>
    public Dictionary<OutputSlotType, List<TilesetDetails>> AllGeneratedDetails { get; } = new();

    /// <summary>
    /// All tile mappings from all processed sheets
    /// </summary>
    public List<UniversalTileMapping> AllTileMappings { get; } = new();

    /// <summary>
    /// Tile mappings organized by sheet type
    /// </summary>
    public Dictionary<TilesetSheetType, List<UniversalTileMapping>> TileMappingsBySheet { get; } = new();

    /// <summary>
    /// RPG Maker tile ID to resolved tile mapping
    /// </summary>
    public Dictionary<int, ResolvedTile> TileIdDictionary { get; } = new();

    /// <summary>
    /// Tracks slot order for each category during processing
    /// </summary>
    public Dictionary<TilesetSlotCategory, int> SlotOrderByCategory { get; } = new()
    {
        { TilesetSlotCategory.Animated, 0 },
        { TilesetSlotCategory.Terraforming, 0 },
        { TilesetSlotCategory.Structural, 0 },
        { TilesetSlotCategory.Flat, 0 }
    };

    /// <summary>
    /// A1 universal tiles stored for A2 terraforming dictionary entries
    /// </summary>
    public List<AbstractTileType>? A1UniversalTiles { get; set; }

    /// <summary>
    /// Gets or increments the slot order for a category.
    /// </summary>
    public int GetAndIncrementSlotOrder(TilesetSlotCategory category)
    {
        int order = SlotOrderByCategory.GetValueOrDefault(category, 0);
        SlotOrderByCategory[category] = order + 1;
        return order;
    }

    /// <summary>
    /// Adds generated details for an output slot type.
    /// The caller is responsible for mapping from input format (e.g., TilesetSheetType)
    /// to output format (OutputSlotType).
    /// </summary>
    public void AddGeneratedDetails(OutputSlotType slotType, List<TilesetDetails> details)
    {
        if (!AllGeneratedDetails.ContainsKey(slotType))
            AllGeneratedDetails[slotType] = new List<TilesetDetails>();
        AllGeneratedDetails[slotType].AddRange(details);
    }

    /// <summary>
    /// Merges dictionary build results into the state.
    /// Provides explicit tracking of what was added.
    /// </summary>
    public void MergeDictionaryResult(DictionaryBuildResult result)
    {
        // Add all new entries to the tile ID dictionary
        foreach (var kvp in result.NewEntries)
        {
            TileIdDictionary[kvp.Key] = kvp.Value;
        }

        // Increment slot order for the category
        SlotOrderByCategory[result.SlotCategory] = result.SlotOrderUsed + 1;
    }

    /// <summary>
    /// Gets current slot orders as a read-only view.
    /// </summary>
    public IReadOnlyDictionary<TilesetSlotCategory, int> GetSlotOrders()
    {
        return SlotOrderByCategory;
    }
}
