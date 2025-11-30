using RPGA_Import.Input;

namespace RPGA_Import.Output;

/// <summary>
/// Registry that maps input sheet types to output slot types and configurations.
/// This is the boundary between input processing (RPG Maker formats) and output processing.
/// </summary>
/// <remarks>
/// When adding support for new input formats, this registry is where you define
/// how tiles from that format should be routed to output slots.
/// </remarks>
public class OutputSlotMappingRegistry
{
    private readonly Dictionary<TilesetSheetType, (OutputSlotType SlotType, OutputSlotConfig? Config)> _mappings;

    public OutputSlotMappingRegistry()
    {
        _mappings = new Dictionary<TilesetSheetType, (OutputSlotType, OutputSlotConfig?)>
        {
            { TilesetSheetType.A1, (OutputSlotType.Animated, OutputSlotConfig.Animated) },
            { TilesetSheetType.A2, (OutputSlotType.Terraforming, OutputSlotConfig.Terraforming) },
            { TilesetSheetType.A3, (OutputSlotType.Structural, OutputSlotConfig.Structural) },
            { TilesetSheetType.A4, (OutputSlotType.Structural, OutputSlotConfig.Structural) },
            { TilesetSheetType.A5, (OutputSlotType.Basic, OutputSlotConfig.Basic8) },
            { TilesetSheetType.B, (OutputSlotType.Basic, OutputSlotConfig.Basic16) },
            { TilesetSheetType.C, (OutputSlotType.Basic, OutputSlotConfig.Basic16) },
            { TilesetSheetType.D, (OutputSlotType.Basic, OutputSlotConfig.Basic16) },
            { TilesetSheetType.E, (OutputSlotType.Basic, OutputSlotConfig.Basic16) },
            { TilesetSheetType.Other, (OutputSlotType.Basic, OutputSlotConfig.Basic16) }
        };
    }

    /// <summary>
    /// Gets the output slot type and configuration for an input sheet type.
    /// </summary>
    /// <param name="inputSheetType">The input sheet type (RPG Maker format)</param>
    /// <returns>The output slot type and optional configuration</returns>
    public (OutputSlotType SlotType, OutputSlotConfig? Config) GetMapping(TilesetSheetType inputSheetType)
    {
        if (_mappings.TryGetValue(inputSheetType, out var mapping))
        {
            return mapping;
        }

        // Default fallback for unknown sheet types
        return (OutputSlotType.Basic, OutputSlotConfig.Basic16);
    }

    /// <summary>
    /// Gets all registered input sheet types.
    /// </summary>
    public IEnumerable<TilesetSheetType> RegisteredInputTypes => _mappings.Keys;
}
