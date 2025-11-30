using RPGA_Import.UniversalModels.Autotiles;

namespace RPGA_Import.Output.Maps.CornerMappers;

/// <summary>
/// Maps floor autotile corners (48 variants from 8 booleans).
/// Terraforming layout is 2x3 tiles (4x6 corners): Outer, Inner on row 0; UL, UR on row 1; BL, BR on row 2.
/// </summary>
/// <remarks>
/// Corner selection rules (for each output corner):
/// - All 8 borders = Outer tile
/// - No adjacent borders = Inner tile (reversed from bottom 4)
/// - Single corner border = Inner tile quarter
/// - Edge (3 in a line) = Edge from bottom 4 tiles
/// - 3 connected corners (L-shape) = Corner tile from bottom 4
/// - 4 corners with gap = Fusion of two corner tiles
/// </remarks>
public static class FloorAutotileCornerMapper
{
    // Terraforming tile positions (in corner coordinates relative to base)
    private const int OuterTileX = 0;
    private const int OuterTileY = 0;
    private const int InnerTileX = 2;
    private const int InnerTileY = 0;
    private const int ULTileX = 0;
    private const int ULTileY = 2;
    private const int URTileX = 2;
    private const int URTileY = 2;
    private const int BLTileX = 0;
    private const int BLTileY = 4;
    private const int BRTileX = 2;
    private const int BRTileY = 4;

    /// <summary>
    /// Maps a floor autotile to its four corner coordinates.
    /// </summary>
    public static TileCorners MapCorners(int baseCornerX, int baseCornerY, FloorAutotile autotile)
    {
        var nw = MapSingleCorner(baseCornerX, baseCornerY,
            autotile.TopLeftCorner, autotile.TopEdge, autotile.LeftEdge,
            autotile.TopRightCorner, autotile.BottomLeftCorner,
            autotile.RightEdge, autotile.BottomEdge, autotile.BottomRightCorner,
            CornerPosition.Northwest);

        var ne = MapSingleCorner(baseCornerX, baseCornerY,
            autotile.TopRightCorner, autotile.TopEdge, autotile.RightEdge,
            autotile.TopLeftCorner, autotile.BottomRightCorner,
            autotile.LeftEdge, autotile.BottomEdge, autotile.BottomLeftCorner,
            CornerPosition.Northeast);

        var sw = MapSingleCorner(baseCornerX, baseCornerY,
            autotile.BottomLeftCorner, autotile.BottomEdge, autotile.LeftEdge,
            autotile.BottomRightCorner, autotile.TopLeftCorner,
            autotile.RightEdge, autotile.TopEdge, autotile.TopRightCorner,
            CornerPosition.Southwest);

        var se = MapSingleCorner(baseCornerX, baseCornerY,
            autotile.BottomRightCorner, autotile.BottomEdge, autotile.RightEdge,
            autotile.BottomLeftCorner, autotile.TopRightCorner,
            autotile.LeftEdge, autotile.TopEdge, autotile.TopLeftCorner,
            CornerPosition.Southeast);

        return new TileCorners(nw, ne, sw, se);
    }

    /// <summary>
    /// Maps a single floor corner based on adjacent borders.
    /// Parameters are rotated so that "corner" is always the corner being calculated,
    /// "horizEdge" and "vertEdge" are the two edges adjacent to this corner,
    /// "horizCorner" and "vertCorner" are the corners along those edges,
    /// and "oppositeEdge1/2" and "oppositeCorner" are across the tile.
    /// </summary>
    private static (int X, int Y) MapSingleCorner(
        int baseX, int baseY,
        bool corner, bool horizEdge, bool vertEdge,
        bool horizCorner, bool vertCorner,
        bool oppositeEdge1, bool oppositeEdge2, bool oppositeCorner,
        CornerPosition position)
    {
        int totalBorders = CountBorders(corner, horizEdge, vertEdge, horizCorner,
            vertCorner, oppositeEdge1, oppositeEdge2, oppositeCorner);

        int qx = position.GetQuarterX();
        int qy = position.GetQuarterY();

        // All 8 borders = Outer tile
        if (totalBorders == 8)
        {
            return (baseX + OuterTileX + qx, baseY + OuterTileY + qy);
        }

        int adjacentCount = CountAdjacentBorders(corner, horizEdge, vertEdge);

        // No adjacent borders = use inner quarters of the 2x2 corner tiles
        if (adjacentCount == 0)
        {
            return GetInnerQuarterFromCornerTiles(baseX, baseY, position);
        }

        // Single corner border only (no edges) = Inner tile quarter (same position)
        if (adjacentCount == 1 && corner && !horizEdge && !vertEdge)
        {
            return (baseX + InnerTileX + qx, baseY + InnerTileY + qy);
        }

        // Edge case: both edges but no corner (L-shape without corner)
        if (horizEdge && vertEdge && !corner)
        {
            return GetCornerTileQuarter(baseX, baseY, position, qx, qy);
        }

        // Both edges and corner = corner tile
        if (horizEdge && vertEdge && corner)
        {
            // Check if we need fusion (4 corners with gap)
            if (oppositeCorner && ((!oppositeEdge1 && horizCorner && vertCorner) ||
                                   (!oppositeEdge2 && horizCorner && vertCorner)))
            {
                return GetCornerTileQuarter(baseX, baseY, position, qx, qy);
            }
            return GetCornerTileQuarter(baseX, baseY, position, qx, qy);
        }

        // Single horizontal edge = horizontal edge piece
        if (horizEdge && !vertEdge)
        {
            return GetEdgePieceHorizontal(baseX, baseY, position, qy);
        }

        // Single vertical edge = vertical edge piece
        if (vertEdge && !horizEdge)
        {
            return GetEdgePieceVertical(baseX, baseY, position, qx);
        }

        // Default fallback - outer tile
        return (baseX + OuterTileX + qx, baseY + OuterTileY + qy);
    }

    private static int CountBorders(bool c, bool h, bool v, bool hc, bool vc, bool o1, bool o2, bool oc) =>
        (c ? 1 : 0) + (h ? 1 : 0) + (v ? 1 : 0) + (hc ? 1 : 0) +
        (vc ? 1 : 0) + (o1 ? 1 : 0) + (o2 ? 1 : 0) + (oc ? 1 : 0);

    private static int CountAdjacentBorders(bool corner, bool horizEdge, bool vertEdge) =>
        (corner ? 1 : 0) + (horizEdge ? 1 : 0) + (vertEdge ? 1 : 0);

    /// <summary>
    /// Gets inner quarters from the corner tiles when no adjacent borders are present.
    /// Uses the diagonally opposite tile with matching quarter position.
    /// E.g., Northwest output needs the NW quarter of the BR (diagonal opposite) tile.
    /// </summary>
    private static (int X, int Y) GetInnerQuarterFromCornerTiles(int baseX, int baseY, CornerPosition position)
    {
        return position switch
        {
            CornerPosition.Northwest => (baseX + BRTileX + 0, baseY + BRTileY + 0), // BR tile, NW quarter
            CornerPosition.Northeast => (baseX + BLTileX + 1, baseY + BLTileY + 0), // BL tile, NE quarter
            CornerPosition.Southwest => (baseX + URTileX + 0, baseY + URTileY + 1), // UR tile, SW quarter
            CornerPosition.Southeast => (baseX + ULTileX + 1, baseY + ULTileY + 1), // UL tile, SE quarter
            _ => (baseX, baseY)
        };
    }

    /// <summary>
    /// Gets the appropriate quarter from the corner tiles (bottom 4 of terraforming)
    /// </summary>
    private static (int X, int Y) GetCornerTileQuarter(int baseX, int baseY, CornerPosition position, int qx, int qy)
    {
        return position switch
        {
            CornerPosition.Northwest => (baseX + ULTileX + qx, baseY + ULTileY + qy),
            CornerPosition.Northeast => (baseX + URTileX + qx, baseY + URTileY + qy),
            CornerPosition.Southwest => (baseX + BLTileX + qx, baseY + BLTileY + qy),
            CornerPosition.Southeast => (baseX + BRTileX + qx, baseY + BRTileY + qy),
            _ => (baseX + qx, baseY + qy)
        };
    }

    /// <summary>
    /// Gets edge piece for horizontal edges (top/bottom of tile).
    /// Uses horizontally opposite tile with matching quarter position.
    /// E.g., for top edge: NW quarter comes from UR tile's NW quarter.
    /// </summary>
    private static (int X, int Y) GetEdgePieceHorizontal(int baseX, int baseY, CornerPosition position, int qy)
    {
        return position switch
        {
            // Top edge: use UR/UL tiles (horizontally opposite)
            CornerPosition.Northwest => (baseX + URTileX + 0, baseY + URTileY + qy), // UR tile, NW quarter
            CornerPosition.Northeast => (baseX + ULTileX + 1, baseY + ULTileY + qy), // UL tile, NE quarter
            // Bottom edge: use BR/BL tiles (horizontally opposite)
            CornerPosition.Southwest => (baseX + BRTileX + 0, baseY + BRTileY + qy), // BR tile, SW quarter
            CornerPosition.Southeast => (baseX + BLTileX + 1, baseY + BLTileY + qy), // BL tile, SE quarter
            _ => (baseX, baseY + qy)
        };
    }

    /// <summary>
    /// Gets edge piece for vertical edges (left/right of tile).
    /// Uses vertically opposite tile with matching quarter position.
    /// E.g., for left edge: NW quarter comes from BL tile's NW quarter,
    ///                      SW quarter comes from UL tile's SW quarter.
    /// </summary>
    private static (int X, int Y) GetEdgePieceVertical(int baseX, int baseY, CornerPosition position, int qx)
    {
        return position switch
        {
            // Left edge: NW from BL tile, SW from UL tile (vertically opposite)
            CornerPosition.Northwest => (baseX + BLTileX + qx, baseY + BLTileY + 0), // BL tile, NW quarter
            CornerPosition.Southwest => (baseX + ULTileX + qx, baseY + ULTileY + 1), // UL tile, SW quarter
            // Right edge: NE from BR tile, SE from UR tile (vertically opposite)
            CornerPosition.Northeast => (baseX + BRTileX + qx, baseY + BRTileY + 0), // BR tile, NE quarter
            CornerPosition.Southeast => (baseX + URTileX + qx, baseY + URTileY + 1), // UR tile, SE quarter
            _ => (baseX + qx, baseY)
        };
    }
}
