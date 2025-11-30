using RPGA_Import.UniversalModels.Autotiles;

namespace RPGA_Import.Output.Maps.CornerMappers;

/// <summary>
/// Maps wall autotile corners (16 variants from 4 booleans: TopEdge, RightEdge, BottomEdge, LeftEdge).
/// </summary>
/// <remarks>
/// Wall layout is 2x2 tiles (4x4 corners) at the baseY position:
///   [UL: 0,0] [UR: 2,0]
///   [BL: 0,2] [BR: 2,2]
///
/// Note: For structural tiles (A4), baseCornerY should be pre-offset by +6 to skip past the roof.
///
/// Corner selection:
/// - No borders = inner quarters (UL of BR, UR of BL, BL of UR, BR of UL)
/// - Left edge = left quarters from left tiles (UL/BL)
/// - Right edge = right quarters from right tiles (UR/BR)
/// - Top edge = top quarters from top tiles (UL/UR)
/// - Bottom edge = bottom quarters from bottom tiles (BL/BR)
/// </remarks>
public static class WallAutotileCornerMapper
{
    // Tile positions in corner coordinates relative to base
    private const int ULTileX = 0;
    private const int ULTileY = 0;
    private const int URTileX = 2;
    private const int URTileY = 0;
    private const int BLTileX = 0;
    private const int BLTileY = 2;
    private const int BRTileX = 2;
    private const int BRTileY = 2;

    /// <summary>
    /// Maps a wall autotile to its four corner coordinates.
    /// </summary>
    public static TileCorners MapCorners(int baseCornerX, int baseCornerY, WallAutotile autotile)
    {
        bool te = autotile.TopEdge;
        bool re = autotile.RightEdge;
        bool be = autotile.BottomEdge;
        bool le = autotile.LeftEdge;

        var nw = GetWallCorner(baseCornerX, baseCornerY, le, te, CornerPosition.Northwest);
        var ne = GetWallCorner(baseCornerX, baseCornerY, re, te, CornerPosition.Northeast);
        var sw = GetWallCorner(baseCornerX, baseCornerY, le, be, CornerPosition.Southwest);
        var se = GetWallCorner(baseCornerX, baseCornerY, re, be, CornerPosition.Southeast);

        return new TileCorners(nw, ne, sw, se);
    }

    /// <summary>
    /// Gets a single wall corner based on horizontal and vertical edge booleans.
    /// </summary>
    private static (int X, int Y) GetWallCorner(
        int baseX, int baseY,
        bool horizEdge, bool vertEdge,
        CornerPosition position)
    {
        // Determine tile column (x): based on which side of the output we're on
        // Left side (NW/SW) -> left tiles (x=0) if left border, else right tiles (x=2) for inner
        // Right side (NE/SE) -> right tiles (x=2) if right border, else left tiles (x=0) for inner
        int tileX = position.IsLeftSide()
            ? (horizEdge ? ULTileX : URTileX)
            : (horizEdge ? URTileX : ULTileX);

        // Determine tile row (y): based on vertical edge for this corner's row
        // Top row (NW/NE) -> top tiles (y=0) if top border, else bottom tiles (y=2) for inner
        // Bottom row (SW/SE) -> bottom tiles (y=2) if bottom border, else top tiles (y=0) for inner
        int tileY = position.IsTopSide()
            ? (vertEdge ? ULTileY : BLTileY)
            : (vertEdge ? BLTileY : ULTileY);

        // Quarter within the tile: always matches output corner position
        int qx = position.GetQuarterX();
        int qy = position.GetQuarterY();

        return (baseX + tileX + qx, baseY + tileY + qy);
    }
}
