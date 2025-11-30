namespace RPGA_Import.UniversalModels.Maps;

/// <summary>
/// Represents a single layer of tiles in a universal map.
/// Tiles are stored in row-major order (index = y * width + x).
/// </summary>
public class UniversalMapLayer
{
    /// <summary>
    /// Layer name (for debugging/display purposes)
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Layer index (0 = ground, 1 = ground overlay, 2 = upper, 3 = upper overlay)
    /// </summary>
    public int LayerIndex { get; set; }

    /// <summary>
    /// Width of the layer in tiles
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Height of the layer in tiles
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// The tiles in this layer, stored in row-major order
    /// </summary>
    public List<UniversalTile> Tiles { get; set; } = new List<UniversalTile>();

    public UniversalMapLayer()
    {
    }

    public UniversalMapLayer(int layerIndex, int width, int height)
    {
        LayerIndex = layerIndex;
        Width = width;
        Height = height;
        Name = GetDefaultLayerName(layerIndex);

        // Initialize with empty tiles
        int totalTiles = width * height;
        for (int i = 0; i < totalTiles; i++)
        {
            Tiles.Add(UniversalTile.Empty());
        }
    }

    /// <summary>
    /// Gets the tile at the specified position
    /// </summary>
    public UniversalTile GetTile(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return UniversalTile.Empty();

        int index = y * Width + x;
        return Tiles[index];
    }

    /// <summary>
    /// Sets the tile at the specified position
    /// </summary>
    public void SetTile(int x, int y, UniversalTile tile)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        int index = y * Width + x;
        Tiles[index] = tile;
    }

    /// <summary>
    /// Counts the number of non-empty tiles in this layer
    /// </summary>
    public int CountNonEmptyTiles()
    {
        return Tiles.Count(t => !t.IsEmpty);
    }

    /// <summary>
    /// Gets the default layer name for a layer index
    /// </summary>
    private static string GetDefaultLayerName(int layerIndex)
    {
        return layerIndex switch
        {
            0 => "Ground",
            1 => "Ground Overlay",
            2 => "Upper",
            3 => "Upper Overlay",
            _ => $"Layer {layerIndex}"
        };
    }

    public override string ToString()
    {
        int nonEmpty = CountNonEmptyTiles();
        return $"UniversalMapLayer({Name}, {Width}x{Height}, {nonEmpty} tiles)";
    }
}
