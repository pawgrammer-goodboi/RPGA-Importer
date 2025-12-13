using System.Text.Json.Serialization;

namespace RPGA_Import.Input;

/// <summary>
/// Represents an audio file reference from RPG Maker MZ.
/// Used for BGM, BGS, ME, and SE audio types.
/// </summary>
public class RpgMakerAudioFile
{
    [JsonConstructor]
    public RpgMakerAudioFile() { }

    /// <summary>
    /// Audio filename (without extension)
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>
    /// Pan level (-100 to +100, 0 = center)
    /// </summary>
    [JsonPropertyName("pan")]
    public int Pan { get; set; }

    /// <summary>
    /// Pitch level (50-150, 100 = normal)
    /// </summary>
    [JsonPropertyName("pitch")]
    public int Pitch { get; set; } = 100;

    /// <summary>
    /// Volume level (0-100)
    /// </summary>
    [JsonPropertyName("volume")]
    public int Volume { get; set; } = 90;

    /// <summary>
    /// Whether this audio reference is valid (has a name)
    /// </summary>
    [JsonIgnore]
    public bool IsValid => !string.IsNullOrEmpty(Name);

    public override string ToString()
    {
        return $"RpgMakerAudioFile(name='{Name}', vol={Volume}, pitch={Pitch}, pan={Pan})";
    }
}