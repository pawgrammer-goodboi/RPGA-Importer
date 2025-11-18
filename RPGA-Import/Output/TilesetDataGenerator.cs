using RPGA_Import.Input;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Output;

/// <summary>
/// Generates Data and LayerData arrays for tilesets based on tile flags
/// </summary>
public class TilesetDataGenerator
{
    private const int TILE_SIZE = 48;

    /// <summary>
    /// Generate Data array: X,Y,CollisionType,Tag for tiles with collision or terrain tags
    /// Each tile has 4 corners, indexed at (tileX*2, tileY*2), (tileX*2, tileY*2+1), (tileX*2+1, tileY*2), (tileX*2+1, tileY*2+1)
    /// </summary>
    public int[] GenerateDataArray(List<AbstractTileType> tiles, List<TilePosition> tilePositions)
    {
        var dataList = new List<int>();

        for (int i = 0; i < tiles.Count && i < tilePositions.Count; i++)
        {
            var tile = tiles[i];
            var position = tilePositions[i];

            if (tile.Flags == null)
                continue;

            var flags = tile.Flags;

            // Check if tile should be included in data (impassable or has terrain tag)
            bool isImpassable = flags.ImpassableDownward || flags.ImpassableLeftward ||
                               flags.ImpassableRightward || flags.ImpassableUpward;
            bool hasTerrainTag = flags.TerrainTag > 0;

            if (!isImpassable && !hasTerrainTag)
                continue;

            // Calculate tile grid position from pixel position
            int tileX = position.X / TILE_SIZE;
            int tileY = position.Y / TILE_SIZE;

            // Calculate how many tiles this multi-tile element covers
            int tilesWide = position.Width / TILE_SIZE;
            int tilesTall = position.Height / TILE_SIZE;

            // For animations, only use one frame's dimensions (animations have 3 frames stacked vertically)
            // For example, A1 animations are 2×9 tiles total (3 frames of 2×3), but should write data for 2×3
            // Also adjust the Y position: image position / frame count = logical position
            if (tile is AnimatedTileType animatedTile)
            {
                tilesTall = tilesTall / animatedTile.FrameCount;
                tileY = tileY / animatedTile.FrameCount;
            }

            // Collision type: 1 if impassable, 0 otherwise
            int collisionType = isImpassable ? 1 : 0;
            int tag = flags.TerrainTag;

            // Add data for all tile positions covered by this multi-tile element
            // For example, a 2×3 terraforming tile covers 6 tile positions
            for (int ty = 0; ty < tilesTall; ty++)
            {
                for (int tx = 0; tx < tilesWide; tx++)
                {
                    // Add data for all 4 corners of each tile position
                    // Format: X, Y, CollisionType, Tag
                    AddCornerData(dataList, tileX + tx, tileY + ty, collisionType, tag);
                }
            }
        }

        return dataList.ToArray();
    }

    /// <summary>
    /// Generate LayerData array: X,Y,1 for tiles with DisplayNormal flag
    /// </summary>
    public int[] GenerateLayerDataArray(List<AbstractTileType> tiles, List<TilePosition> tilePositions)
    {
        var layerDataList = new List<int>();

        for (int i = 0; i < tiles.Count && i < tilePositions.Count; i++)
        {
            var tile = tiles[i];
            var position = tilePositions[i];

            if (tile.Flags == null)
                continue;

            var flags = tile.Flags;

            // Check if tile should be rendered in layer above
            if (!flags.DisplayNormal)
                continue;

            // Calculate tile grid position from pixel position
            int tileX = position.X / TILE_SIZE;
            int tileY = position.Y / TILE_SIZE;

            // Calculate how many tiles this multi-tile element covers
            int tilesWide = position.Width / TILE_SIZE;
            int tilesTall = position.Height / TILE_SIZE;

            // For animations, only use one frame's dimensions (animations have 3 frames stacked vertically)
            // For example, A1 animations are 2×9 tiles total (3 frames of 2×3), but should write data for 2×3
            // Also adjust the Y position: image position / frame count = logical position
            if (tile is AnimatedTileType animatedTile)
            {
                tilesTall = tilesTall / animatedTile.FrameCount;
                tileY = tileY / animatedTile.FrameCount;
            }

            // Add layer data for all tile positions covered by this multi-tile element
            // For example, a 2×3 terraforming tile covers 6 tile positions
            for (int ty = 0; ty < tilesTall; ty++)
            {
                for (int tx = 0; tx < tilesWide; tx++)
                {
                    // Add layer data for all 4 corners of each tile position
                    // Format: X, Y, 1
                    AddCornerLayerData(layerDataList, tileX + tx, tileY + ty);
                }
            }
        }

        return layerDataList.ToArray();
    }

    /// <summary>
    /// Add data for all 4 corners of a tile
    /// Tile at (tileX, tileY) has corners at:
    /// - (tileX*2, tileY*2)
    /// - (tileX*2, tileY*2+1)
    /// - (tileX*2+1, tileY*2)
    /// - (tileX*2+1, tileY*2+1)
    /// </summary>
    private void AddCornerData(List<int> dataList, int tileX, int tileY, int collisionType, int tag)
    {
        int cornerBaseX = tileX * 2;
        int cornerBaseY = tileY * 2;

        // Add all 4 corners: X, Y, CollisionType, Tag
        for (int dy = 0; dy < 2; dy++)
        {
            for (int dx = 0; dx < 2; dx++)
            {
                dataList.Add(cornerBaseX + dx);  // X
                dataList.Add(cornerBaseY + dy);  // Y
                dataList.Add(collisionType);     // CollisionType
                dataList.Add(tag);               // Tag
            }
        }
    }

    /// <summary>
    /// Add layer data for all 4 corners of a tile
    /// </summary>
    private void AddCornerLayerData(List<int> layerDataList, int tileX, int tileY)
    {
        int cornerBaseX = tileX * 2;
        int cornerBaseY = tileY * 2;

        // Add all 4 corners: X, Y, 1
        for (int dy = 0; dy < 2; dy++)
        {
            for (int dx = 0; dx < 2; dx++)
            {
                layerDataList.Add(cornerBaseX + dx);  // X
                layerDataList.Add(cornerBaseY + dy);  // Y
                layerDataList.Add(1);                 // Layer flag
            }
        }
    }
}
