using System.Text.Json.Serialization;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Represents an event from an RPG Maker MZ Map###.json file.
/// Events are interactive entities placed on maps.
/// </summary>
public class RpgMakerEvent
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }

    [JsonPropertyName("pages")]
    public List<RpgMakerEventPage>? Pages { get; set; }
}
