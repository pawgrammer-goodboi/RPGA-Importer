using RPGA_Import.UniversalModels.Autotiles;

namespace RPGA_Import.Output.Maps.CornerMappers;

/// <summary>
/// Maps waterfall autotile corners (4 variants from 2 booleans: LeftEdge, RightEdge).
/// Waterfall uses the bottom row of the terraforming tile (BL at 0,4 and BR at 2,4).
/// </summary>
/// <remarks>
/// Waterfall tiles are vertical (1 tile wide, 2+ tiles tall).
/// Left edge uses left column, right edge uses right column.
/// When an edge is bordered (true), use the outer column.
/// When an edge continues (false), use the inner column.
/// </remarks>
public static class WaterfallAutotileCornerMapper
{
    // Waterfall tiles are in the bottom row of terraforming
    private const int WaterfallRowOffset = 4;
    private const int BLTileX = 0;
    private const int BRTileX = 2;

    /// <summary>
    /// Maps a waterfall autotile to its four corner coordinates.
    /// </summary>
    public static TileCorners MapCorners(int baseCornerX, int baseCornerY, WaterfallAutotile autotile)
    {
        int waterfallY = baseCornerY + WaterfallRowOffset;

        // Left side: left column (0) of BL if border, left column (0) of BR (opposite tile) if continues (inner)
        int leftTileX = autotile.LeftEdge
            ? baseCornerX + BLTileX
            : baseCornerX + BRTileX;

        // Right side: right column (1) of BR if border, right column (1) of BL (opposite tile) if continues (inner)
        int rightTileX = autotile.RightEdge
            ? baseCornerX + BRTileX + 1
            : baseCornerX + BLTileX + 1;

        return new TileCorners(
            Northwest: (leftTileX, waterfallY),
            Northeast: (rightTileX, waterfallY),
            Southwest: (leftTileX, waterfallY + 1),
            Southeast: (rightTileX, waterfallY + 1)
        );
    }
}
