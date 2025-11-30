using System.Text.Json;
using RPGA_Import.Common;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Loads map data and map info from RPG Maker MZ project files.
/// </summary>
public class MapDataLoader
{
    private readonly ILogger _logger;

    public MapDataLoader(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Loads a single map from a Map###.json file
    /// </summary>
    /// <param name="mapFilePath">Path to the Map###.json file</param>
    /// <returns>The loaded map data, or null if file doesn't exist or is invalid</returns>
    public RpgMakerMapData? LoadMap(string mapFilePath)
    {
        if (!File.Exists(mapFilePath))
        {
            _logger.Log($"[MapDataLoader] File not found: {mapFilePath}");
            return null;
        }

        try
        {
            string jsonString = File.ReadAllText(mapFilePath);
            var result = JsonSerializer.Deserialize<RpgMakerMapData>(jsonString);
            if (result == null)
            {
                _logger.Log($"[MapDataLoader] Deserialization returned null for: {mapFilePath}");
            }
            return result;
        }
        catch (JsonException ex)
        {
            _logger.LogError($"[MapDataLoader] JSON parse error for {mapFilePath}", ex);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError($"[MapDataLoader] Unexpected error loading {mapFilePath}", ex);
            return null;
        }
    }

    /// <summary>
    /// Loads the raw map info list from MapInfos.json (preserving null entries and order)
    /// </summary>
    /// <param name="inputDirectory">The RPG Maker MZ project directory</param>
    /// <returns>List of map infos (index = map ID, index 0 is null)</returns>
    public List<RpgMakerMapInfo?> LoadMapInfosList(string inputDirectory)
    {
        string mapInfosPath = Path.Combine(inputDirectory, "data", "MapInfos.json");

        if (!File.Exists(mapInfosPath))
            return new List<RpgMakerMapInfo?>();

        try
        {
            string jsonString = File.ReadAllText(mapInfosPath);
            return JsonSerializer.Deserialize<List<RpgMakerMapInfo?>>(jsonString)
                   ?? new List<RpgMakerMapInfo?>();
        }
        catch (JsonException)
        {
            return new List<RpgMakerMapInfo?>();
        }
    }

    /// <summary>
    /// Converts a map info list to a dictionary keyed by map ID
    /// </summary>
    /// <param name="mapInfosList">The list from LoadMapInfosList</param>
    /// <returns>Dictionary of map ID to map info</returns>
    public static Dictionary<int, RpgMakerMapInfo> MapInfosListToDictionary(List<RpgMakerMapInfo?> mapInfosList)
    {
        var result = new Dictionary<int, RpgMakerMapInfo>();

        foreach (var mapInfo in mapInfosList)
        {
            if (mapInfo != null)
            {
                result[mapInfo.Id] = mapInfo;
            }
        }

        return result;
    }

    /// <summary>
    /// Gets a list of all map file paths in the project
    /// </summary>
    /// <param name="inputDirectory">The RPG Maker MZ project directory</param>
    /// <returns>List of map file paths sorted by map ID</returns>
    public List<(int MapId, string FilePath)> GetMapFilePaths(string inputDirectory)
    {
        var result = new List<(int MapId, string FilePath)>();
        string dataDirectory = Path.Combine(inputDirectory, "data");

        if (!Directory.Exists(dataDirectory))
            return result;

        // Find all Map###.json files
        var mapFiles = Directory.GetFiles(dataDirectory, "Map*.json")
            .Where(f => !Path.GetFileName(f).Equals("MapInfos.json", StringComparison.OrdinalIgnoreCase));

        foreach (string filePath in mapFiles)
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);

            // Extract map ID from filename (e.g., "Map001" -> 1)
            if (fileName.StartsWith("Map", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(fileName.Substring(3), out int mapId))
            {
                result.Add((mapId, filePath));
            }
        }

        // Sort by map ID
        result.Sort((a, b) => a.MapId.CompareTo(b.MapId));

        return result;
    }

    /// <summary>
    /// Loads a map by ID from the project directory
    /// </summary>
    /// <param name="inputDirectory">The RPG Maker MZ project directory</param>
    /// <param name="mapId">The map ID to load</param>
    /// <returns>The loaded map data, or null if not found</returns>
    public RpgMakerMapData? LoadMapById(string inputDirectory, int mapId)
    {
        string fileName = $"Map{mapId:D3}.json";
        string filePath = Path.Combine(inputDirectory, "data", fileName);
        return LoadMap(filePath);
    }

    /// <summary>
    /// Loads all maps from the project directory
    /// </summary>
    /// <param name="inputDirectory">The RPG Maker MZ project directory</param>
    /// <returns>Dictionary of map ID to map data</returns>
    public Dictionary<int, RpgMakerMapData> LoadAllMaps(string inputDirectory)
    {
        var result = new Dictionary<int, RpgMakerMapData>();
        var mapFiles = GetMapFilePaths(inputDirectory);

        _logger.Log($"Found {mapFiles.Count} map file(s)");

        foreach (var (mapId, filePath) in mapFiles)
        {
            var mapData = LoadMap(filePath);
            if (mapData != null)
            {
                result[mapId] = mapData;
                _logger.Log($"  Loaded Map{mapId:D3} ({mapData.Width}x{mapData.Height})");
            }
            else
            {
                _logger.Log($"  Warning: Failed to load Map{mapId:D3}");
            }
        }

        return result;
    }
}
