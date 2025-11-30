using RPGA_Import.UniversalModels.Autotiles;

namespace RPGA_Import.UniversalModels.Maps;

/// <summary>
/// Represents a single tile in the universal map format.
/// Contains a reference to the resolved tile and autotile data.
/// </summary>
public class UniversalTile
{
    /// <summary>
    /// The resolved tile from the tile ID dictionary.
    /// Null for empty tiles (tile ID 0).
    /// </summary>
    public ResolvedTile? ResolvedTile { get; set; }

    /// <summary>
    /// The autotile data if this is an autotile.
    /// Null for basic tiles or empty tiles.
    /// </summary>
    public IAutotile? AutotileData { get; set; }

    /// <summary>
    /// The region tag for this tile position (from layer 5)
    /// </summary>
    public int Region { get; set; }

    /// <summary>
    /// The original RPG Maker tile ID
    /// </summary>
    public int OriginalTileId { get; set; }

    /// <summary>
    /// Whether this tile is empty (no tile)
    /// </summary>
    public bool IsEmpty => ResolvedTile == null;

    /// <summary>
    /// Whether this tile is an autotile
    /// </summary>
    public bool IsAutotile => AutotileData != null;

    public UniversalTile()
    {
    }

    public UniversalTile(ResolvedTile? resolvedTile, IAutotile? autotileData, int originalTileId, int region = 0)
    {
        ResolvedTile = resolvedTile;
        AutotileData = autotileData;
        OriginalTileId = originalTileId;
        Region = region;
    }

    /// <summary>
    /// Creates an empty tile
    /// </summary>
    public static UniversalTile Empty() => new UniversalTile();

    public override string ToString()
    {
        if (IsEmpty)
            return "UniversalTile(empty)";

        string autotileStr = AutotileData != null ? $", {AutotileData}" : "";
        string regionStr = Region > 0 ? $", region={Region}" : "";
        return $"UniversalTile(id={OriginalTileId}{autotileStr}{regionStr})";
    }
}
