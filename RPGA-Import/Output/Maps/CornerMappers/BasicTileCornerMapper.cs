namespace RPGA_Import.Output.Maps.CornerMappers;

/// <summary>
/// Maps basic (non-autotile) tiles to their corner coordinates.
/// Basic tiles use all four corners from the same tile position.
/// </summary>
public static class BasicTileCornerMapper
{
    /// <summary>
    /// Maps a basic tile to its corners using the base position directly.
    /// </summary>
    /// <param name="baseCornerX">Base corner X coordinate (24px units)</param>
    /// <param name="baseCornerY">Base corner Y coordinate (24px units)</param>
    /// <returns>All four corners from the base position</returns>
    public static TileCorners MapCorners(int baseCornerX, int baseCornerY)
    {
        return new TileCorners(
            Northwest: (baseCornerX, baseCornerY),
            Northeast: (baseCornerX + 1, baseCornerY),
            Southwest: (baseCornerX, baseCornerY + 1),
            Southeast: (baseCornerX + 1, baseCornerY + 1)
        );
    }
}
