using System.Text.Json;
using System.Text.Json.Serialization;

namespace RPGA_Import.Input;

/// <summary>
/// Partial model for RMMZ System.json, containing only the fields we need.
/// </summary>
public class RpgMakerSystemData
{
    /// <summary>
    /// The currency unit string (e.g., "G", "Gold", "$").
    /// </summary>
    [JsonPropertyName("currencyUnit")]
    public string CurrencyUnit { get; set; } = "G";

    /// <summary>
    /// Loads system data from the RMMZ data folder.
    /// </summary>
    /// <param name="inputDirectory">The RMMZ project directory</param>
    /// <returns>The system data, or a default instance if not found</returns>
    public static RpgMakerSystemData Load(string inputDirectory)
    {
        string systemPath = Path.Combine(inputDirectory, "data", "System.json");

        if (!File.Exists(systemPath))
        {
            return new RpgMakerSystemData();
        }

        try
        {
            string json = File.ReadAllText(systemPath);
            var systemData = JsonSerializer.Deserialize<RpgMakerSystemData>(json);
            return systemData ?? new RpgMakerSystemData();
        }
        catch
        {
            return new RpgMakerSystemData();
        }
    }
}
