using RPGA_Import.Input;

namespace RPGA_Import.UniversalModels;

/// <summary>
/// Abstract base class for all universal tile types
/// Contains only flags - no position information
/// </summary>
public abstract class AbstractTileType
{
    /// <summary>
    /// Tile flags (currently using RPG Maker flags)
    /// </summary>
    public TileFlags? Flags { get; set; }

    protected AbstractTileType(TileFlags? flags = null)
    {
        Flags = flags;
    }
}
