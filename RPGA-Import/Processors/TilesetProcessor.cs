using System.Text.Json;
using SixLabors.ImageSharp.Formats.Png;
using RPGA_Import.Input;
using RPGA_Import.Output;
using RPGA_Import.UI;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes tilesets by organizing tileset images into output folders using RPG Architect Importer
/// </summary>
class TilesetProcessor
{
    private readonly RpgMakerUniversalExtractor _universalExtractor;
    private readonly UniversalTileWriter _universalWriter;
    private readonly TilesetReconstructor _tilesetReconstructor;

    public TilesetProcessor()
    {
        _universalExtractor = new RpgMakerUniversalExtractor();
        _universalWriter = new UniversalTileWriter();
        _tilesetReconstructor = new TilesetReconstructor();
    }

    private void Log(string message, Action<string>? logger)
    {
        Console.WriteLine(message);
        logger?.Invoke(message);
    }

    /// <summary>
    /// Load tileset data from the input directory's Tilesets.json file
    /// </summary>
    /// <returns>List of TilesetData, or empty list if loading fails</returns>
    private List<TilesetData> LoadTilesetData(string inputDirectory, CancellationToken cancellationToken, Action<string>? logger)
    {
        var jsonPath = Path.Combine(inputDirectory, "data", "Tilesets.json");

        if (!File.Exists(jsonPath))
        {
            Log($"Error: Tilesets.json not found at {jsonPath}", logger);
            return new List<TilesetData>();
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            Log($"\nReading: {jsonPath}", logger);
            string jsonString = File.ReadAllText(jsonPath);
            var data = JsonSerializer.Deserialize<List<TilesetData>>(jsonString);

            if (data == null || data.Count == 0)
            {
                Log("Error: Could not parse JSON file or file is empty", logger);
                return new List<TilesetData>();
            }

            // Remove null tileset at start
            data.RemoveAt(0);

            Log($"Loaded {data.Count} tileset(s)", logger);
            foreach (var tileset in data)
            {
                Log($"  - ID={tileset.Id}, Name={tileset.Name}", logger);
            }

            return data;
        }
        catch (Exception ex)
        {
            Log($"Error loading tileset data: {ex.Message}", logger);
            return new List<TilesetData>();
        }
    }

    /// <summary>
    /// Process all tilesets using RPG Architect Importer's export functionality
    /// Loads tileset data internally from input directory
    /// </summary>
    /// <returns>List of TilesetProcessingResult containing files and database data</returns>
    public List<TilesetProcessingResult> ProcessTilesets(
        string inputDirectory,
        string outputDirectory,
        TransformationState state,
        CancellationToken cancellationToken,
        ProgressReporter? progressReporter = null,
        Action<string>? logger = null)
    {
        try
        {
            // Load tileset data from input directory
            var tilesets = LoadTilesetData(inputDirectory, cancellationToken, logger);

            if (tilesets.Count == 0)
            {
                Log("\nNo tilesets loaded. Aborting tileset processing.", logger);
                return new List<TilesetProcessingResult>();
            }

            cancellationToken.ThrowIfCancellationRequested();

            Log("\n" + new string('=', 60), logger);
            Log("PROCESSING TILESETS", logger);
            Log(new string('=', 60), logger);

            var results = new List<TilesetProcessingResult>();

            string inputTilesetDir = Path.Combine(inputDirectory, "img", "tilesets");

            if (!Directory.Exists(inputTilesetDir))
            {
                Log($"Error: Input tileset directory not found: {inputTilesetDir}", logger);
                return results;
            }

            for (int i = 0; i < tilesets.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var tileset = tilesets[i];

                if (String.IsNullOrWhiteSpace(tileset.Name))
                    continue;

                // Report progress for this tileset
                progressReporter?.ReportProgress((double)i / tilesets.Count, $"Processing tileset: {tileset.Name}");

                var result = ProcessTileset(tileset, inputTilesetDir, outputDirectory, state, cancellationToken, logger);
                if (result != null)
                {
                    results.Add(result);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Report completion of tileset processing
            progressReporter?.ReportProgress(1.0, "All tilesets processed");

            Log("\n" + new string('=', 60), logger);
            Log("PROCESSING COMPLETE", logger);
            Log(new string('=', 60), logger);

            return results;
        }
        catch (OperationCanceledException)
        {
            Log("\n" + new string('=', 60), logger);
            Log("TILESET PROCESSING CANCELLED", logger);
            Log(new string('=', 60), logger);
            throw; // Re-throw to propagate cancellation
        }
        catch (Exception ex)
        {
            Log($"\nFatal error during tileset processing: {ex.Message}", logger);
            Log($"  {ex.StackTrace}", logger);
            throw; // Re-throw unexpected exceptions
        }
    }

    /// <summary>
    /// Process a single tileset using RPG Architect Importer's export functionality
    /// </summary>
    /// <returns>TilesetProcessingResult containing files and data, or null if failed</returns>
    private TilesetProcessingResult? ProcessTileset(
        TilesetData tileset,
        string inputTilesetDir,
        string outputDirectory,
        TransformationState state,
        CancellationToken cancellationToken,
        Action<string>? logger)
    {
        Log($"\nProcessing tileset: '{tileset.Name}' (ID: {tileset.Id})", logger);

        // Create output folder for this tileset in Content/Tiles/RMMZ/<TilesetName>
        string outputTilesetFolder = Path.Combine(outputDirectory, "Content", "Tiles", "RMMZ", SanitizeFolderName(tileset.Name));

        try
        {
            Directory.CreateDirectory(outputTilesetFolder);
            state.TrackDirectory(outputTilesetFolder);
            Log($"  Created folder: {outputTilesetFolder}", logger);
        }
        catch (Exception ex)
        {
            Log($"  Error creating folder: {ex.Message}", logger);
            return null;
        }

        // Process each tileset image file using RPG Architect Importer
        int processedCount = 0;
        int errorCount = 0;

        // Dictionary to collect all generated tileset details for this tileset
        var allGeneratedDetails = new Dictionary<TilesetSheetType, List<MAR.Game.RPGCore.Models.Maps.TilesetDetails>>();

        // List to collect all tile mappings for this tileset
        var allTileMappings = new List<UniversalTileMapping>();

        foreach (string tilesetFileName in tileset.TilesetNames)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (String.IsNullOrWhiteSpace(tilesetFileName))
                    continue;

                string sourcePath = Path.Combine(inputTilesetDir, tilesetFileName + ".png");

                if (!File.Exists(sourcePath))
                {
                    Log($"  ✗ Not found: {tilesetFileName}", logger);
                    errorCount++;
                    continue;
                }

                Log($"  Processing: {tilesetFileName}", logger);

                // Detect sheet type
                TilesetSheetType sheetType = DetectSheetType(tilesetFileName);

                // ============================================================
                // UNIVERSAL TILE EXTRACTION
                // ============================================================

                Log($"  Extracting universal tiles from RPG Maker format...", logger);

                // Extract universal tile types from the RPG Maker tilesheet
                var universalTiles = _universalExtractor.ExtractUniversalTiles(
                    sourcePath,
                    sheetType,
                    tileset.Flags
                );

                Log($"  ✓ Extracted {universalTiles.Count} universal tiles", logger);

                // ============================================================
                // OUTPUT RESULTS
                // ============================================================

                // Write universal tiles and images to output directory
                var (generatedDetails, tilePositions) = _universalWriter.WriteUniversalTiles(
                    universalTiles,
                    outputTilesetFolder,
                    tilesetFileName,
                    sheetType,
                    outputDirectory
                );

                // Track the generated files immediately
                string reconstructedImagePath = Path.Combine(outputTilesetFolder, $"{tilesetFileName}_reconstructed.png");
                string detailsJsonPath = Path.Combine(outputTilesetFolder, $"{tilesetFileName}_details.json");
                string metadataPath = Path.Combine(outputTilesetFolder, $"{tilesetFileName}_universal.txt");

                state.TrackFile(reconstructedImagePath);
                state.TrackFile(detailsJsonPath);
                state.TrackFile(metadataPath);

                // Collect the generated details for this sheet
                if (!allGeneratedDetails.ContainsKey(sheetType))
                {
                    allGeneratedDetails[sheetType] = new List<MAR.Game.RPGCore.Models.Maps.TilesetDetails>();
                }
                allGeneratedDetails[sheetType].AddRange(generatedDetails);

                // Create tile mappings from universal tiles and their positions
                for (int i = 0; i < universalTiles.Count && i < tilePositions.Count; i++)
                {
                    var tile = universalTiles[i];
                    var position = tilePositions[i];

                    var mapping = new UniversalTileMapping(
                        tile,
                        reconstructedImagePath,
                        position.TileRow,
                        position.TileColumn
                    );

                    allTileMappings.Add(mapping);
                }

                Log($"  ✓ Created {tilePositions.Count} tile mappings", logger);

                processedCount++;
            }
            catch (OperationCanceledException)
            {
                Log($"  ⚠ Processing cancelled for {tilesetFileName}", logger);
                throw; // Re-throw to propagate cancellation
            }
            catch (Exception ex)
            {
                Log($"  ✗ Error processing {tilesetFileName}: {ex.Message}", logger);
                Log($"     {ex.StackTrace}", logger);
                errorCount++;
            }
        }

        Log($"  Summary: {processedCount} processed, {errorCount} errors", logger);

        // Reconstruct the complete Tileset object
        if (allGeneratedDetails.Count > 0)
        {
            try
            {
                var reconstructedTileset = _tilesetReconstructor.ReconstructTileset(tileset, allGeneratedDetails);

                string tilesetJsonPath = Path.Combine(outputTilesetFolder, $"{SanitizeFolderName(tileset.Name)}_Tileset.json");
                _tilesetReconstructor.SaveTilesetToJson(reconstructedTileset, tilesetJsonPath);

                // Track the tileset JSON file immediately
                state.TrackFile(tilesetJsonPath);

                // Create result with file tracking
                var result = new TilesetProcessingResult(
                    reconstructedTileset,
                    outputTilesetFolder,
                    tileset.Name,
                    tileset.Id
                );

                // Track the JSON file
                result.GeneratedJsonFiles.Add(tilesetJsonPath);

                // Track all generated image files in the output folder
                if (Directory.Exists(outputTilesetFolder))
                {
                    result.GeneratedImageFiles.AddRange(Directory.GetFiles(outputTilesetFolder, "*.png"));
                }

                // Add all tile mappings to result
                result.TileMappings.AddRange(allTileMappings);
                Log($"  ✓ Total tile mappings for tileset: {allTileMappings.Count}", logger);

                return result;
            }
            catch (Exception ex)
            {
                Log($"  ⚠ Failed to reconstruct complete Tileset: {ex.Message}", logger);
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// Detect sheet type from filename
    /// Based on index: A1=0, A2=1, A3=2, A4=3, A5=4, B=5, C=6, D=7, E=8
    /// </summary>
    private TilesetSheetType DetectSheetType(string fileName)
    {
        if (fileName.Contains("_A1")) return TilesetSheetType.A1;
        if (fileName.Contains("_A2")) return TilesetSheetType.A2;
        if (fileName.Contains("_A3")) return TilesetSheetType.A3;
        if (fileName.Contains("_A4")) return TilesetSheetType.A4;
        if (fileName.Contains("_A5")) return TilesetSheetType.A5;
        if (fileName.Contains("_B")) return TilesetSheetType.B;
        if (fileName.Contains("_C")) return TilesetSheetType.C;
        if (fileName.Contains("_D")) return TilesetSheetType.D;
        if (fileName.Contains("_E")) return TilesetSheetType.E;
        return TilesetSheetType.Other;
    }

    /// <summary>
    /// Sanitize folder name by removing invalid characters
    /// </summary>
    private string SanitizeFolderName(string name)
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
