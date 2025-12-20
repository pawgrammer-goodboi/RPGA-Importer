using RPGA_Import.UniversalModels;
using RPGA_Import.UniversalModels.Entities;

namespace RPGA_Import.UniversalModels.Maps;

/// <summary>
/// Represents a map in universal intermediate format.
/// This is the format used between RPG Maker input and RPGA output.
/// </summary>
public class UniversalMap
{
    /// <summary>
    /// The source map ID from RPG Maker
    /// </summary>
    public int SourceMapId { get; set; }

    /// <summary>
    /// The map name
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Map width in tiles
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Map height in tiles
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// The tileset ID this map uses (INPUT tileset index, not output)
    /// </summary>
    public int SourceTilesetId { get; set; }

    /// <summary>
    /// The tile layers (4 layers: ground, ground overlay, upper, upper overlay)
    /// </summary>
    public List<UniversalMapLayer> Layers { get; set; } = new List<UniversalMapLayer>();

    /// <summary>
    /// Shadow data for each tile position.
    /// Index = y * width + x
    /// Each entry contains which corners have shadows.
    /// </summary>
    public List<UniversalShadow> Shadows { get; set; } = new List<UniversalShadow>();

    /// <summary>
    /// Region tags for each tile position.
    /// Index = y * width + x
    /// </summary>
    public List<int> Regions { get; set; } = new List<int>();

    /// <summary>
    /// Parent map ID in the map hierarchy (0 = root)
    /// </summary>
    public int ParentMapId { get; set; }

    /// <summary>
    /// Display order in the map tree
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Background music audio data (null if autoplay disabled or not set)
    /// </summary>
    public UniversalAudio? Bgm { get; set; }

    /// <summary>
    /// Background sound audio data (null if autoplay disabled or not set)
    /// </summary>
    public UniversalAudio? Bgs { get; set; }

    /// <summary>
    /// Parallax data for this map (null if no parallax)
    /// </summary>
    public UniversalParallax? Parallax { get; set; }

    /// <summary>
    /// Entities on this map (converted from RPG Maker events)
    /// </summary>
    public List<UniversalEntity> Entities { get; set; } = new();

    public UniversalMap()
    {
    }

    public UniversalMap(int sourceMapId, string name, int width, int height, int sourceTilesetId)
    {
        SourceMapId = sourceMapId;
        Name = name;
        Width = width;
        Height = height;
        SourceTilesetId = sourceTilesetId;

        // Initialize layers
        for (int i = 0; i < 4; i++)
        {
            Layers.Add(new UniversalMapLayer(i, width, height));
        }

        // Initialize shadow and region data
        int totalTiles = width * height;
        for (int i = 0; i < totalTiles; i++)
        {
            Shadows.Add(new UniversalShadow());
            Regions.Add(0);
        }
    }

    /// <summary>
    /// Gets the shadow data at the specified position
    /// </summary>
    public UniversalShadow GetShadow(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return new UniversalShadow();

        int index = y * Width + x;
        return Shadows[index];
    }

    /// <summary>
    /// Sets the shadow data at the specified position
    /// </summary>
    public void SetShadow(int x, int y, UniversalShadow shadow)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        int index = y * Width + x;
        Shadows[index] = shadow;
    }

    /// <summary>
    /// Sets the shadow data at the specified position from RPG Maker bitflags
    /// </summary>
    public void SetShadowFromBits(int x, int y, int shadowBits)
    {
        SetShadow(x, y, UniversalShadow.FromRpgMaker(shadowBits));
    }

    /// <summary>
    /// Gets the region tag at the specified position
    /// </summary>
    public int GetRegion(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return 0;

        int index = y * Width + x;
        return Regions[index];
    }

    /// <summary>
    /// Sets the region tag at the specified position
    /// </summary>
    public void SetRegion(int x, int y, int region)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        int index = y * Width + x;
        Regions[index] = region;
    }

    /// <summary>
    /// Gets the total number of non-empty tiles across all layers
    /// </summary>
    public int TotalNonEmptyTiles()
    {
        return Layers.Sum(layer => layer.CountNonEmptyTiles());
    }

    public override string ToString()
    {
        int totalTiles = TotalNonEmptyTiles();
        return $"UniversalMap(id={SourceMapId}, name='{Name}', {Width}x{Height}, tileset={SourceTilesetId}, {totalTiles} tiles)";
    }
}
