using System.Text.Json;
using RPGA_Import.Common;
using RPGA_Import.Input;
using static RPGA_Import.Common.PathConstants;

namespace RPGA_Import.Processors.TilesetProcessing;

/// <summary>
/// Handles loading tileset data from the input directory's Tilesets.json file.
/// </summary>
public class TilesetDataLoader
{
    private readonly ILogger _logger;

    public TilesetDataLoader(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Loads tileset data from the Tilesets.json file.
    /// </summary>
    /// <param name="inputDirectory">Path to input directory containing data/Tilesets.json</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of TilesetData</returns>
    /// <exception cref="DataLoadException">Thrown when file is missing or invalid</exception>
    public List<TilesetData> LoadTilesetData(
        string inputDirectory,
        CancellationToken cancellationToken = default)
    {
        var jsonPath = GetTilesetsJsonPath(inputDirectory);

        if (!File.Exists(jsonPath))
        {
            throw new DataLoadException("Tilesets.json not found", jsonPath);
        }

        cancellationToken.ThrowIfCancellationRequested();

        _logger.Log($"\nReading: {jsonPath}");

        try
        {
            string jsonString = File.ReadAllText(jsonPath);
            var data = JsonSerializer.Deserialize<List<TilesetData>>(jsonString);

            if (data == null || data.Count == 0)
            {
                throw new DataLoadException("Could not parse JSON file or file is empty", jsonPath);
            }

            // Remove null tileset at start (RPG Maker convention)
            data.RemoveAt(0);

            _logger.Log($"Loaded {data.Count} tileset(s)");
            foreach (var tileset in data)
            {
                _logger.Log($"  - ID={tileset.Id}, Name={tileset.Name}");
            }

            return data;
        }
        catch (JsonException ex)
        {
            throw new DataLoadException("Invalid JSON format", ex, jsonPath);
        }
    }

    /// <summary>
    /// Validates that the tileset image directory exists.
    /// </summary>
    /// <param name="inputDirectory">Input directory path</param>
    /// <returns>Path to tileset images directory</returns>
    /// <exception cref="ProcessingException">Thrown when directory doesn't exist</exception>
    public string ValidateTilesetImagesDirectory(string inputDirectory)
    {
        string inputTilesetDir = GetTilesetsImgPath(inputDirectory);

        if (!Directory.Exists(inputTilesetDir))
        {
            throw new ProcessingException("Tileset Processing",
                $"Input tileset directory not found: {inputTilesetDir}");
        }

        return inputTilesetDir;
    }
}
