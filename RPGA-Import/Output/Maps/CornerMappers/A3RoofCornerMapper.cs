using RPGA_Import.UniversalModels.Autotiles;

namespace RPGA_Import.Output.Maps.CornerMappers;

/// <summary>
/// Maps A3 roof corners from wall autotile data (4 edge booleans) to OIXYZA floor format.
/// A3 roofs use wall-type autotile parsing (16 variants) but output to the standard
/// 2x3 terraforming layout (OIXYZA format) since the reconstruction converts 2x2 to 2x3.
/// </summary>
/// <remarks>
/// OIXYZA layout (2x3 tiles = 4x6 corners):
///   [Outer: 0,0] [Inner: 2,0]  - Y offset 0-1 (not used for wall-style mapping)
///   [UL: 0,2]    [UR: 2,2]     - Y offset 2-3
///   [BL: 0,4]    [BR: 2,4]     - Y offset 4-5
///
/// The bottom 4 tiles (UL/UR/BL/BR) work exactly like wall autotiles:
/// - Pick tile based on whether edges are bordered
/// - Quarter within tile always matches output corner position
/// </remarks>
public static class A3RoofCornerMapper
{
    // Corner tile positions in OIXYZA format (bottom 2x2 of the 2x3 layout)
    // These are at Y offset +2 compared to wall tiles
    private const int ULTileX = 0;
    private const int ULTileY = 2;
    private const int URTileX = 2;
    private const int URTileY = 2;
    private const int BLTileX = 0;
    private const int BLTileY = 4;
    private const int BRTileX = 2;
    private const int BRTileY = 4;

    /// <summary>
    /// Maps an A3 roof tile (using wall autotile data) to OIXYZA floor format coordinates.
    /// Uses the same algorithm as WallAutotileCornerMapper but with OIXYZA tile positions.
    /// </summary>
    public static TileCorners MapCorners(int baseCornerX, int baseCornerY, WallAutotile autotile)
    {
        bool te = autotile.TopEdge;
        bool re = autotile.RightEdge;
        bool be = autotile.BottomEdge;
        bool le = autotile.LeftEdge;

        var nw = GetRoofCorner(baseCornerX, baseCornerY, le, te, CornerPosition.Northwest);
        var ne = GetRoofCorner(baseCornerX, baseCornerY, re, te, CornerPosition.Northeast);
        var sw = GetRoofCorner(baseCornerX, baseCornerY, le, be, CornerPosition.Southwest);
        var se = GetRoofCorner(baseCornerX, baseCornerY, re, be, CornerPosition.Southeast);

        return new TileCorners(nw, ne, sw, se);
    }

    /// <summary>
    /// Gets a single roof corner based on horizontal and vertical edge booleans.
    /// Same logic as wall corners, but using OIXYZA tile positions.
    /// </summary>
    private static (int X, int Y) GetRoofCorner(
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
        // Top row (NW/NE) -> top tiles (y=2) if top border, else bottom tiles (y=4) for inner
        // Bottom row (SW/SE) -> bottom tiles (y=4) if bottom border, else top tiles (y=2) for inner
        int tileY = position.IsTopSide()
            ? (vertEdge ? ULTileY : BLTileY)
            : (vertEdge ? BLTileY : ULTileY);

        // Quarter within the tile: always matches output corner position
        int qx = position.GetQuarterX();
        int qy = position.GetQuarterY();

        return (baseX + tileX + qx, baseY + tileY + qy);
    }
}
