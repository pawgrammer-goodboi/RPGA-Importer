using RPGA_Import.Input;

namespace RPGA_Import.UniversalModels;

/// <summary>
/// Structural tile type containing roof and wall terraforming components
/// </summary>
public class StructuralTileType : AbstractTileType
{
    /// <summary>
    /// The roof component (terraforming tile)
    /// </summary>
    public TerraformingTileType Roof { get; set; }

    /// <summary>
    /// The wall component (terraforming tile)
    /// </summary>
    public TerraformingTileType Wall { get; set; }

    public StructuralTileType(
        TerraformingTileType roof,
        TerraformingTileType wall,
        TileFlags? flags = null)
        : base(flags)
    {
        Roof = roof;
        Wall = wall;
    }
}
