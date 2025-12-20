using System.Diagnostics;
using System.Text.Json;

namespace RPGA_Import.UI;

/// <summary>
/// Application settings for persisting user preferences
/// </summary>
public class AppSettings
{
    [System.Text.Json.Serialization.JsonConstructor]
    public AppSettings() { }

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RPGAImport",
        "settings.json"
    );

    public string? LastInputDirectory { get; set; }
    public string? LastOutputDirectory { get; set; }

    /// <summary>
    /// Target game resolution width in pixels.
    /// This affects UI element positioning and system video settings.
    /// Default is RMMZ standard resolution (816).
    /// </summary>
    public int GameResolutionWidth { get; set; } = 816;

    /// <summary>
    /// Target game resolution height in pixels.
    /// This affects UI element positioning and system video settings.
    /// Default is RMMZ standard resolution (624).
    /// </summary>
    public int GameResolutionHeight { get; set; } = 624;

    /// <summary>
    /// Load settings from disk, or create default if not found
    /// </summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to load settings: {ex.Message}");
        }

        return new AppSettings();
    }

    /// <summary>
    /// Save settings to disk
    /// </summary>
    public void Save()
    {
        try
        {
            string directory = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(directory);

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to save settings: {ex.Message}");
        }
    }
}
