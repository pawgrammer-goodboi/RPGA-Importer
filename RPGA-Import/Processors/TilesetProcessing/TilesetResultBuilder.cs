using RPGA_Import.Common;
using RPGA_Import.Input;
using RPGA_Import.Output;
using RPGA_Import.Processors;
using static RPGA_Import.Common.PathConstants;

namespace RPGA_Import.Processors.TilesetProcessing;

/// <summary>
/// Builds the final TilesetProcessingResult from accumulated state.
/// </summary>
public class TilesetResultBuilder
{
    private readonly ILogger _logger;
    private readonly TilesetReconstructor _tilesetReconstructor;

    public TilesetResultBuilder(ILogger logger, TilesetReconstructor tilesetReconstructor)
    {
        _logger = logger;
        _tilesetReconstructor = tilesetReconstructor;
    }

    /// <summary>
    /// Builds the final tileset processing result.
    /// </summary>
    /// <param name="tileset">Source tileset data</param>
    /// <param name="outputTilesetFolder">Output folder path</param>
    /// <param name="state">Accumulated processing state</param>
    /// <param name="fileTracker">Tracks created files for cleanup</param>
    /// <returns>TilesetProcessingResult, or null if no tiles were processed</returns>
    public TilesetProcessingResult? BuildResult(
        TilesetData tileset,
        string outputTilesetFolder,
        TilesetProcessingState state,
        TransformationState fileTracker)
    {
        if (state.AllGeneratedDetails.Count == 0)
            return null;

        try
        {
            var reconstructedTileset = _tilesetReconstructor.ReconstructTileset(
                tileset.Name, tileset.Note, state.AllGeneratedDetails);

            string tilesetJsonPath = Path.Combine(outputTilesetFolder,
                $"{SanitizeFolderName(tileset.Name)}_Tileset.json");
            _tilesetReconstructor.SaveTilesetToJson(reconstructedTileset, tilesetJsonPath);
            fileTracker.TrackFile(tilesetJsonPath);

            var result = new TilesetProcessingResult(
                reconstructedTileset,
                outputTilesetFolder,
                tileset.Name,
                tileset.Id);

            result.GeneratedJsonFiles.Add(tilesetJsonPath);

            if (Directory.Exists(outputTilesetFolder))
            {
                result.GeneratedImageFiles.AddRange(Directory.GetFiles(outputTilesetFolder, "*.png"));
            }

            result.TileMappings.AddRange(state.AllTileMappings);
            _logger.Log($"  Total tile mappings for tileset: {state.AllTileMappings.Count}");

            foreach (var kvp in state.TileIdDictionary)
            {
                result.TileIdDictionary[kvp.Key] = kvp.Value;
            }
            _logger.Log($"  Total tile IDs in dictionary: {result.TileIdDictionary.Count}");

            return result;
        }
        catch (Exception ex)
        {
            throw new ProcessingException("Tileset Reconstruction",
                "Failed to reconstruct complete Tileset", ex, tileset.Name);
        }
    }

    /// <summary>
    /// Sanitizes folder name by removing invalid characters.
    /// </summary>
    public static string SanitizeFolderName(string name)
    {
        char[] invalidChars = Path.GetInvalidFileNameChars();
        string sanitized = name;

        foreach (char c in invalidChars)
        {
            sanitized = sanitized.Replace(c, '_');
        }

        return sanitized;
    }
}
