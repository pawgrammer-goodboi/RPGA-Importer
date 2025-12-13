using System.Text.Json.Serialization;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Input;

/// <summary>
/// Represents the tileset data structure from the JSON file
/// </summary>
public class TilesetData
{
    [JsonConstructor]
    public TilesetData() { }

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("flags")]
    public int[] Flags { get; set; } = Array.Empty<int>();

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("note")]
    public string Note { get; set; } = "";

    [JsonPropertyName("tilesetNames")]
    public string[] TilesetNames { get; set; } = Array.Empty<string>();
}
