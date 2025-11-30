using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Output;

/// <summary>
/// Represents the position of a tile in a reconstructed tilesheet.
///
/// For animated tiles, there are two coordinate systems:
/// - Image coordinates (X, Y, Width, Height): Actual position in the output image,
///   where animations have 3 frames stacked vertically (2x9 tiles = 96x432 pixels)
/// - Logical coordinates (LogicalY, LogicalHeight): Single-frame position for corner mapping,
///   where each animation is treated as a single 2x3 tile (96x144 pixels)
///
/// For non-animated tiles, image and logical coordinates are identical.
/// </summary>
public class TilePosition
{
    /// <summary>
    /// X position in pixels (image coordinate - same for all tile types)
    /// </summary>
    public int X { get; set; }

    /// <summary>
    /// Y position in pixels (image coordinate - for animated tiles, this is the full animation position)
    /// </summary>
    public int Y { get; set; }

    /// <summary>
    /// Width in pixels (image coordinate)
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Height in pixels (image coordinate - for animated tiles, this is the full animation height)
    /// </summary>
    public int Height { get; set; }

    public int TileIndex { get; set; }

    /// <summary>
    /// Logical Y position in pixels for corner mapping.
    /// For animated tiles: single-frame Y position (e.g., row * 144 for 2x3 tiles)
    /// For non-animated tiles: same as Y
    /// </summary>
    public int LogicalY { get; set; }

    /// <summary>
    /// Logical height in pixels for corner mapping.
    /// For animated tiles: single-frame height (e.g., 144 for 2x3 tiles)
    /// For non-animated tiles: same as Height
    /// </summary>
    public int LogicalHeight { get; set; }

    /// <summary>
    /// Row index in 48px tile coordinates (0-based, increases downward)
    /// Uses logical Y for correct corner mapping of animated tiles.
    /// </summary>
    public int TileRow => LogicalY / TileSize;

    /// <summary>
    /// Column index in 48px tile coordinates (0-based, increases rightward)
    /// </summary>
    public int TileColumn => X / TileSize;

    /// <summary>
    /// Corner X coordinate (24px units, 0-based)
    /// </summary>
    public int CornerX => X / CornerSize;

    /// <summary>
    /// Corner Y coordinate (24px units, 0-based)
    /// Uses logical Y for correct corner mapping of animated tiles.
    /// </summary>
    public int CornerY => LogicalY / CornerSize;

    /// <summary>
    /// Creates a TilePosition where image and logical coordinates are identical.
    /// Use this for non-animated tiles.
    /// </summary>
    public TilePosition(int x, int y, int width, int height, int tileIndex)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        TileIndex = tileIndex;
        LogicalY = y;
        LogicalHeight = height;
    }

    /// <summary>
    /// Creates a TilePosition with separate image and logical coordinates.
    /// Use this for animated tiles where the image has stacked frames.
    /// </summary>
    public TilePosition(int x, int y, int width, int height, int tileIndex, int logicalY, int logicalHeight)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        TileIndex = tileIndex;
        LogicalY = logicalY;
        LogicalHeight = logicalHeight;
    }
}
