using System.Text.Json.Serialization;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Represents map metadata from RPG Maker MZ MapInfos.json.
/// Contains map name, hierarchy, and editor display info.
/// </summary>
public class RpgMakerMapInfo
{
    [JsonConstructor]
    public RpgMakerMapInfo() { }

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("expanded")]
    public bool Expanded { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("order")]
    public int Order { get; set; }

    [JsonPropertyName("parentId")]
    public int ParentId { get; set; }

    [JsonPropertyName("scrollX")]
    public double ScrollX { get; set; }

    [JsonPropertyName("scrollY")]
    public double ScrollY { get; set; }
}
