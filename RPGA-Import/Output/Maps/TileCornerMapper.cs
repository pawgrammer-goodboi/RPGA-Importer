using RPGA_Import.Output.Maps.CornerMappers;
using RPGA_Import.UniversalModels;
using RPGA_Import.UniversalModels.Autotiles;
using RPGA_Import.UniversalModels.Maps;

namespace RPGA_Import.Output.Maps;

/// <summary>
/// Maps tile data to corner coordinates in the output spritesheet.
/// Delegates to specialized mappers for each autotile type.
/// </summary>
public static class TileCornerMapper
{
    /// <summary>
    /// Wall autotile Y offset for structural tiles.
    /// The roof uses Y offsets 0-5 (3 tiles), the wall uses Y offsets 6-9 (2 tiles).
    /// </summary>
    private const int StructuralWallYOffset = 6;

    /// <summary>
    /// Maps a universal tile to its four corner coordinates in the output spritesheet.
    /// </summary>
    /// <param name="tile">The universal tile to map</param>
    /// <returns>Corner coordinates, or null for empty tiles</returns>
    public static TileCorners? MapTileCorners(UniversalTile tile)
    {
        if (tile.IsEmpty || tile.ResolvedTile == null)
            return null;

        var resolvedTile = tile.ResolvedTile;
        var (baseCornerX, baseCornerY) = resolvedTile.GetBaseCornerCoordinates();

        // For structural tiles, wall autotiles are located 6 corners below the roof
        // EXCEPTION: A3 roofs use Wall autotile type but are NOT actual walls - don't offset them
        if (IsStructuralWall(tile, resolvedTile))
        {
            baseCornerY += StructuralWallYOffset;
        }

        if (tile.IsAutotile && tile.AutotileData != null)
        {
            return MapAutotileCorners(baseCornerX, baseCornerY, tile.AutotileData, resolvedTile);
        }

        return BasicTileCornerMapper.MapCorners(baseCornerX, baseCornerY);
    }

    /// <summary>
    /// Determines if this tile is a structural wall (not an A3 roof).
    /// </summary>
    private static bool IsStructuralWall(UniversalTile tile, ResolvedTile resolvedTile)
    {
        return tile.IsAutotile &&
               tile.AutotileData != null &&
               tile.AutotileData.Type == AutotileType.Wall &&
               resolvedTile.UniversalTile is StructuralTileType &&
               !resolvedTile.IsA3Roof;
    }

    /// <summary>
    /// Maps an autotile to its corners by delegating to the appropriate specialized mapper.
    /// </summary>
    private static TileCorners MapAutotileCorners(
        int baseCornerX,
        int baseCornerY,
        IAutotile autotileData,
        ResolvedTile resolvedTile)
    {
        // A3 roofs use Wall autotile data but need OIXYZA floor output mapping
        if (resolvedTile.IsA3Roof && autotileData is WallAutotile a3WallData)
        {
            return A3RoofCornerMapper.MapCorners(baseCornerX, baseCornerY, a3WallData);
        }

        return autotileData.Type switch
        {
            AutotileType.Floor => FloorAutotileCornerMapper.MapCorners(
                baseCornerX, baseCornerY, (FloorAutotile)autotileData),

            AutotileType.Wall => WallAutotileCornerMapper.MapCorners(
                baseCornerX, baseCornerY, (WallAutotile)autotileData),

            AutotileType.Waterfall => WaterfallAutotileCornerMapper.MapCorners(
                baseCornerX, baseCornerY, (WaterfallAutotile)autotileData),

            _ => BasicTileCornerMapper.MapCorners(baseCornerX, baseCornerY)
        };
    }
}
