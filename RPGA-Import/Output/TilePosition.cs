namespace RPGA_Import.Output;

/// <summary>
/// Represents the position of a tile in a reconstructed tilesheet
/// </summary>
public class TilePosition
{
    private const int TILE_SIZE = 48;

    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int TileIndex { get; set; }

    /// <summary>
    /// Row index in tile coordinates (0-based, increases downward)
    /// </summary>
    public int TileRow => Y / TILE_SIZE;

    /// <summary>
    /// Column index in tile coordinates (0-based, increases rightward)
    /// </summary>
    public int TileColumn => X / TILE_SIZE;

    public TilePosition(int x, int y, int width, int height, int tileIndex)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        TileIndex = tileIndex;
    }
}
