namespace RPGA_Import.Common;

/// <summary>
/// Constants for tile dimensions and layout calculations used throughout the application.
/// RPG Maker MZ uses 48x48 pixel tiles with 24x24 pixel corners for autotile calculations.
/// </summary>
public static class TileConstants
{
    /// <summary>
    /// Standard tile size in pixels (48x48 for RPG Maker MZ)
    /// </summary>
    public const int TileSize = 48;

    /// <summary>
    /// Half tile size in pixels, used for corner calculations in autotiles
    /// </summary>
    public const int HalfTile = TileSize / 2;

    /// <summary>
    /// Corner unit size (same as HalfTile), used for autotile corner coordinate calculations
    /// </summary>
    public const int CornerSize = 24;

    /// <summary>
    /// Number of animation frames in A1 animated tiles
    /// </summary>
    public const int A1AnimationFrames = 3;

    /// <summary>
    /// Width of A1 sheet in animation slots (7 animations per row)
    /// </summary>
    public const int A1GridWidth = 7;

    /// <summary>
    /// Height of A1 sheet in animation rows (2 rows of animations)
    /// </summary>
    public const int A1GridHeight = 2;

    /// <summary>
    /// Total number of animation slots in A1 sheet
    /// </summary>
    public const int A1TotalAnimations = A1GridWidth * A1GridHeight;

    /// <summary>
    /// Number of tiles per row for terraforming sheets (A2, A3, A4)
    /// </summary>
    public const int TerraformingTilesPerRow = 8;

    /// <summary>
    /// Number of tiles per row for basic sheets (B, C, D, E)
    /// </summary>
    public const int BasicTilesPerRow = 16;

    /// <summary>
    /// Number of tiles per row for A5 sheet
    /// </summary>
    public const int A5TilesPerRow = 8;

    /// <summary>
    /// Default animation frame duration in milliseconds
    /// </summary>
    public const int DefaultAnimationDurationMs = 200;

    /// <summary>
    /// Wall height in tiles for structural tilesets (A3, A4)
    /// </summary>
    public const int DefaultWallHeightTiles = 2;

    /// <summary>
    /// Width of a terraforming tile type in tiles (2 tiles wide)
    /// </summary>
    public const int TerraformingTileWidth = 2;

    /// <summary>
    /// Height of a terraforming tile type in tiles (3 tiles tall for OIXYZA layout)
    /// </summary>
    public const int TerraformingTileHeight = 3;

    /// <summary>
    /// Height of a structural tile type in tiles (5 tiles = 3 roof + 2 wall)
    /// </summary>
    public const int StructuralTileHeight = 5;

    /// <summary>
    /// Number of autotile variations (48 combinations for standard autotiles)
    /// </summary>
    public const int AutotileIdSpan = 48;

    /// <summary>
    /// Number of tile ID/flag slots per A1/A2/A3/A4 tile type
    /// </summary>
    public const int AutotileFlagsLength = 48;

    /// <summary>
    /// Number of entries in the A1 tile ID reordering array
    /// </summary>
    public const int A1TileIdOrderLength = 16;

    /// <summary>
    /// RPG Maker A1 tile ID ordering - maps tile ID/flag slot index to extraction order.
    /// Pattern accounts for RPG Maker's non-sequential tile ID assignment.
    /// </summary>
    public static readonly int[] A1TileIdOrder = { 0, 4, 1, 5, 2, 3, 6, 7, 8, 9, 12, 13, 10, 11, 14, 15 };
}
