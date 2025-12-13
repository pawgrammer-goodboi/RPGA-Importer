namespace RPGA_Import.UniversalModels;

/// <summary>
/// Represents audio data in a universal intermediate format.
/// Contains all audio properties needed for both BGM and BGS/BGE.
/// </summary>
public class UniversalAudio
{
    /// <summary>
    /// Audio filename (without extension or path)
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// The full output filepath where the audio file is located in RPGA.
    /// E.g., "Music/RMMZ/BGM/Town1.ogg"
    /// </summary>
    public string FilePath { get; set; } = "";

    /// <summary>
    /// Volume level (0.0 to 1.0)
    /// Converted from RPG Maker's 0-100 scale.
    /// </summary>
    public float Volume { get; set; } = 1.0f;

    /// <summary>
    /// Pitch adjustment (-1.0 to 1.0, 0 = normal)
    /// Converted from RPG Maker's 50-150 scale (where 100 = normal).
    /// </summary>
    public float Pitch { get; set; } = 0.0f;

    /// <summary>
    /// Pan level (-1.0 to 1.0, 0 = center)
    /// Converted from RPG Maker's -100 to +100 scale.
    /// </summary>
    public float Pan { get; set; } = 0.0f;

    /// <summary>
    /// Creates an empty UniversalAudio instance
    /// </summary>
    public UniversalAudio()
    {
    }

    /// <summary>
    /// Creates a UniversalAudio from RPG Maker audio data with unit conversion.
    /// </summary>
    /// <param name="name">Audio filename</param>
    /// <param name="filePath">Full output filepath (relative to RPGA project dir)</param>
    /// <param name="volume">RPG Maker volume (0-100)</param>
    /// <param name="pitch">RPG Maker pitch (50-150, 100 = normal)</param>
    /// <param name="pan">RPG Maker pan (-100 to +100)</param>
    public static UniversalAudio FromRpgMaker(string name, string filePath, int volume, int pitch, int pan)
    {
        return new UniversalAudio
        {
            Name = name,
            FilePath = filePath,
            // RPG Maker: 0-100 -> RPGA: 0.0-1.0
            Volume = volume / 100.0f,
            // RPG Maker: 50-150 (100 = normal) -> RPGA: -1.0 to 1.0 (0 = normal)
            // (pitch - 100) / 50 gives: 50 -> -1.0, 100 -> 0, 150 -> 1.0
            Pitch = (pitch - 100) / 50.0f,
            // RPG Maker: -100 to +100 -> RPGA: -1.0 to 1.0
            Pan = pan / 100.0f
        };
    }

    /// <summary>
    /// Whether this audio reference is valid (has a name)
    /// </summary>
    public bool IsValid => !string.IsNullOrEmpty(Name);

    public override string ToString()
    {
        return $"UniversalAudio(name='{Name}', path='{FilePath}', vol={Volume:F2}, pitch={Pitch:F2}, pan={Pan:F2})";
    }
}