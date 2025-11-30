namespace RPGA_Import.Output.Maps.CornerMappers;

/// <summary>
/// Represents the four corner coordinates for a tile.
/// Each corner is a (X, Y) coordinate in the output spritesheet's corner grid (24px units).
/// </summary>
public record TileCorners(
    (int X, int Y) Northwest,
    (int X, int Y) Northeast,
    (int X, int Y) Southwest,
    (int X, int Y) Southeast
);

/// <summary>
/// Identifies a corner position within a tile
/// </summary>
public enum CornerPosition
{
    Northwest,
    Northeast,
    Southwest,
    Southeast
}

/// <summary>
/// Helper methods for corner position calculations
/// </summary>
public static class CornerPositionExtensions
{
    /// <summary>
    /// Gets the quarter-tile X offset (0 for left, 1 for right)
    /// </summary>
    public static int GetQuarterX(this CornerPosition position) =>
        position is CornerPosition.Northeast or CornerPosition.Southeast ? 1 : 0;

    /// <summary>
    /// Gets the quarter-tile Y offset (0 for top, 1 for bottom)
    /// </summary>
    public static int GetQuarterY(this CornerPosition position) =>
        position is CornerPosition.Southwest or CornerPosition.Southeast ? 1 : 0;

    /// <summary>
    /// Returns true if this is a left-side corner (Northwest or Southwest)
    /// </summary>
    public static bool IsLeftSide(this CornerPosition position) =>
        position is CornerPosition.Northwest or CornerPosition.Southwest;

    /// <summary>
    /// Returns true if this is a top-side corner (Northwest or Northeast)
    /// </summary>
    public static bool IsTopSide(this CornerPosition position) =>
        position is CornerPosition.Northwest or CornerPosition.Northeast;
}
