using System.Text.Json.Serialization;
using RPGA_Import.Input;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Represents the data from an RPG Maker MZ Map###.json file.
/// Contains tile data, dimensions, and map properties.
/// </summary>
public class RpgMakerMapData
{
    [JsonConstructor]
    public RpgMakerMapData() { }

    [JsonPropertyName("autoplayBgm")]
    public bool AutoplayBgm { get; set; }

    [JsonPropertyName("autoplayBgs")]
    public bool AutoplayBgs { get; set; }

    /// <summary>
    /// Background music settings for this map
    /// </summary>
    [JsonPropertyName("bgm")]
    public RpgMakerAudioFile? Bgm { get; set; }

    /// <summary>
    /// Background sound settings for this map
    /// </summary>
    [JsonPropertyName("bgs")]
    public RpgMakerAudioFile? Bgs { get; set; }

    [JsonPropertyName("battleback1Name")]
    public string? Battleback1Name { get; set; }

    [JsonPropertyName("battleback2Name")]
    public string? Battleback2Name { get; set; }

    [JsonPropertyName("disableDashing")]
    public bool DisableDashing { get; set; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("encounterStep")]
    public int EncounterStep { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }

    [JsonPropertyName("parallaxLoopX")]
    public bool ParallaxLoopX { get; set; }

    [JsonPropertyName("parallaxLoopY")]
    public bool ParallaxLoopY { get; set; }

    [JsonPropertyName("parallaxName")]
    public string? ParallaxName { get; set; }

    [JsonPropertyName("parallaxShow")]
    public bool ParallaxShow { get; set; }

    [JsonPropertyName("parallaxSx")]
    public int ParallaxSx { get; set; }

    [JsonPropertyName("parallaxSy")]
    public int ParallaxSy { get; set; }

    [JsonPropertyName("scrollType")]
    public int ScrollType { get; set; }

    [JsonPropertyName("specifyBattleback")]
    public bool SpecifyBattleback { get; set; }

    [JsonPropertyName("tilesetId")]
    public int TilesetId { get; set; }

    [JsonPropertyName("width")]
    public int Width { get; set; }

    /// <summary>
    /// Events/entities on this map.
    /// The array is 1-indexed with null at index 0, then events at their ID positions.
    /// Null entries indicate removed or non-existent events.
    /// </summary>
    [JsonPropertyName("events")]
    public List<RpgMakerEvent?>? Events { get; set; }

    /// <summary>
    /// Flattened tile data array.
    /// Layout: 6 layers × height × width
    /// Index = layer * (width * height) + y * width + x
    ///
    /// Layers:
    /// 0 = Ground tiles
    /// 1 = Ground overlay
    /// 2 = Upper tiles
    /// 3 = Upper overlay
    /// 4 = Shadow (bitflags)
    /// 5 = Region tags
    ///
    /// Note: Individual elements can be null in RPG Maker MZ JSON.
    /// </summary>
    [JsonPropertyName("data")]
    public List<int?>? Data { get; set; }

    /// <summary>
    /// Number of tile layers (excluding shadow and region)
    /// </summary>
    public const int TileLayerCount = 4;

    /// <summary>
    /// Total number of data layers (including shadow and region)
    /// </summary>
    public const int TotalLayerCount = 6;

    /// <summary>
    /// Index of the shadow layer in the data array
    /// </summary>
    public const int ShadowLayerIndex = 4;

    /// <summary>
    /// Index of the region layer in the data array
    /// </summary>
    public const int RegionLayerIndex = 5;

    /// <summary>
    /// Gets a tile ID at the specified position and layer
    /// </summary>
    public int GetTileId(int x, int y, int layer)
    {
        if (Data == null) return 0;
        int index = layer * (Width * Height) + y * Width + x;
        if (index < 0 || index >= Data.Count) return 0;
        return Data[index] ?? 0;
    }

    /// <summary>
    /// Gets the shadow bitflags at the specified position
    /// </summary>
    public int GetShadow(int x, int y)
    {
        return GetTileId(x, y, ShadowLayerIndex);
    }

    /// <summary>
    /// Gets the region tag at the specified position
    /// </summary>
    public int GetRegion(int x, int y)
    {
        return GetTileId(x, y, RegionLayerIndex);
    }
}
