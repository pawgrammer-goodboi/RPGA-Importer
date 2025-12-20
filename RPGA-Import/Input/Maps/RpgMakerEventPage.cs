using System.Text.Json;
using System.Text.Json.Serialization;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Represents a page from an RPG Maker MZ event.
/// Each page defines conditions, appearance, and commands for the event.
/// </summary>
public class RpgMakerEventPage
{
    /// <summary>
    /// The image/appearance settings for this event page.
    /// </summary>
    [JsonPropertyName("image")]
    public RpgMakerEventImage? Image { get; set; }

    /// <summary>
    /// The list of event commands for this page.
    /// </summary>
    [JsonPropertyName("list")]
    public List<RpgMakerEventCommand>? List { get; set; }
}

/// <summary>
/// Represents a single event command from an RPG Maker MZ event page.
/// </summary>
public class RpgMakerEventCommand
{
    /// <summary>
    /// The command code that identifies the command type.
    /// See command-reference.md for the full list of codes.
    /// </summary>
    [JsonPropertyName("code")]
    public int Code { get; set; }

    /// <summary>
    /// The indentation level for nested commands (conditionals, loops).
    /// </summary>
    [JsonPropertyName("indent")]
    public int Indent { get; set; }

    /// <summary>
    /// The command parameters as raw JSON elements.
    /// Parameters vary by command type.
    /// </summary>
    [JsonPropertyName("parameters")]
    public List<JsonElement>? Parameters { get; set; }
}

/// <summary>
/// Represents the image/appearance settings for an event page.
/// </summary>
public class RpgMakerEventImage
{
    /// <summary>
    /// Tile ID when the event uses a tileset tile as its appearance.
    /// 0 means no tile is used (uses character sprite instead).
    /// </summary>
    [JsonPropertyName("tileId")]
    public int TileId { get; set; }

    /// <summary>
    /// Character spritesheet name (without extension).
    /// Empty when using a tile sprite.
    /// </summary>
    [JsonPropertyName("characterName")]
    public string CharacterName { get; set; } = "";

    /// <summary>
    /// Index of the character within the spritesheet (0-7 for regular sheets).
    /// </summary>
    [JsonPropertyName("characterIndex")]
    public int CharacterIndex { get; set; }

    /// <summary>
    /// Direction the character is facing.
    /// RMMZ codes: 2=down, 4=left, 6=right, 8=up.
    /// </summary>
    [JsonPropertyName("direction")]
    public int Direction { get; set; } = 2;

    /// <summary>
    /// Animation pattern/frame index (0-2 typically).
    /// </summary>
    [JsonPropertyName("pattern")]
    public int Pattern { get; set; }
}
