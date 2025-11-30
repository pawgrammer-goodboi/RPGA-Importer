using SixLabors.ImageSharp;
using RPGA_Import.Common;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;

namespace RPGA_Import.Output;

/// <summary>
/// Writes universal tile types and their images to output files.
///
/// This class works entirely with universal tile types and output slot configuration -
/// it has no knowledge of input formats (e.g., RPG Maker sheet types).
/// The caller is responsible for mapping input formats to output slots.
/// </summary>
public class UniversalTileWriter
{
    private readonly UniversalTileSheetReconstructor _reconstructor;
    private readonly TilesetDetailsGenerator _detailsGenerator;
    private readonly ILogger? _logger;

    public UniversalTileWriter(ILogger? logger = null)
    {
        _logger = logger;
        _reconstructor = new UniversalTileSheetReconstructor(logger);
        _detailsGenerator = new TilesetDetailsGenerator(logger);
    }

    /// <summary>
    /// Write universal tiles to a directory with metadata and images.
    /// Returns the generated tileset details, tile positions, and any extracted terraforming tiles.
    /// </summary>
    /// <param name="tiles">Universal tiles to write</param>
    /// <param name="outputDirectory">Directory to write output files</param>
    /// <param name="tilesetFileName">Base filename for output files</param>
    /// <param name="slotType">Output slot type determining layout</param>
    /// <param name="projectOutputDirectory">Project output directory for relative path calculation</param>
    /// <param name="slotConfig">Optional slot configuration (uses defaults if null)</param>
    /// <param name="additionalTerraformingTiles">For Terraforming slots: extra tiles from A1 to append</param>
    /// <param name="debugMode">If true, write intermediate debug files (details JSON, universal.txt)</param>
    /// <returns>
    /// - Details: Generated tileset details for the database
    /// - Positions: Tile positions in the output sheet
    /// - ExtractedTerraformingTiles: For Animated slots, non-animated terraforming tiles extracted for A2 processing
    /// </returns>
    public (List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> Details, List<TilePosition> Positions, List<TerraformingTileType>? ExtractedTerraformingTiles) WriteUniversalTiles(
        List<AbstractTileType> tiles,
        string outputDirectory,
        string tilesetFileName,
        OutputSlotType slotType,
        string projectOutputDirectory,
        OutputSlotConfig? slotConfig = null,
        List<TerraformingTileType>? additionalTerraformingTiles = null,
        bool debugMode = false)
    {
        List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> generatedDetails = new();
        List<TilePosition> tilePositions = new();
        List<TerraformingTileType>? extractedTerraformingTiles = null;

        // Calculate relative path from Content folder
        string relativePath = GetRelativePathFromContent(outputDirectory, projectOutputDirectory);

        // Create output directory if it doesn't exist
        Directory.CreateDirectory(outputDirectory);

        // Write metadata file only in debug mode
        if (debugMode)
        {
            string metadataPath = Path.Combine(outputDirectory, $"{tilesetFileName}_universal.txt");
            WriteMetadata(tiles, metadataPath, tilesetFileName);
        }

        // Reconstruct and write the tilesheet
        (generatedDetails, tilePositions, extractedTerraformingTiles) = WriteReconstructedTilesheet(
            tiles,
            outputDirectory,
            tilesetFileName,
            slotType,
            relativePath,
            slotConfig,
            additionalTerraformingTiles,
            debugMode);

        _logger?.Log($"  Wrote {tiles.Count} universal tiles to {outputDirectory}");

        return (generatedDetails, tilePositions, extractedTerraformingTiles);
    }

    /// <summary>
    /// Get the relative path from the Content folder
    /// </summary>
    private string GetRelativePathFromContent(string fullPath, string projectOutputDirectory)
    {
        // fullPath is something like: /home/user/project/Content/Tiles/RMMZ/Dungeon
        // projectOutputDirectory is: /home/user/project
        // We want: Tiles/RMMZ/Dungeon

        string contentPath = Path.Combine(projectOutputDirectory, "Content");
        string relativePath = Path.GetRelativePath(contentPath, fullPath);

        // Replace backslashes with forward slashes for consistency
        return relativePath.Replace(Path.DirectorySeparatorChar, '/');
    }

    /// <summary>
    /// Reconstruct and write the tilesheet from universal tiles.
    /// Works entirely with output slot types - no input format knowledge.
    /// </summary>
    /// <param name="tiles">Universal tiles to write</param>
    /// <param name="outputDirectory">Directory to write output files</param>
    /// <param name="tilesetFileName">Base filename for output files</param>
    /// <param name="slotType">Output slot type determining layout</param>
    /// <param name="relativePath">Relative path for Content folder references</param>
    /// <param name="slotConfig">Optional slot configuration</param>
    /// <param name="additionalTerraformingTiles">For Terraforming slots: extra tiles from A1 to append</param>
    /// <param name="debugMode">If true, write intermediate debug files</param>
    /// <returns>
    /// - Details: Generated tileset details
    /// - Positions: Tile positions in output sheet
    /// - ExtractedTerraformingTiles: For Animated slots, non-animated terraforming tiles extracted for A2
    /// </returns>
    private (List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> Details, List<TilePosition> Positions, List<TerraformingTileType>? ExtractedTerraformingTiles) WriteReconstructedTilesheet(
        List<AbstractTileType> tiles,
        string outputDirectory,
        string tilesetFileName,
        OutputSlotType slotType,
        string relativePath,
        OutputSlotConfig? slotConfig,
        List<TerraformingTileType>? additionalTerraformingTiles,
        bool debugMode = false)
    {
        List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> tilesetDetails = new();
        List<TilePosition> tilePositions = new();
        List<TerraformingTileType>? extractedTerraformingTiles = null;

        try
        {
            // Reconstruct the sheet
            // For Animated slots: extractedTerraformingTiles will contain non-animated tiles for A2
            // For Terraforming slots: additionalTerraformingTiles contains tiles from A1 to append
            var (reconstructedImage, extracted) = _reconstructor.ReconstructSheet(
                tiles,
                slotType,
                slotConfig,
                additionalTerraformingTiles);
            extractedTerraformingTiles = extracted;

            // Save the reconstructed tilesheet
            string imageFileName = $"{tilesetFileName}_reconstructed.png";
            string fullImagePath = Path.Combine(outputDirectory, imageFileName);
            using (var fileStream = File.Create(fullImagePath))
            {
                reconstructedImage.Save(fileStream, new PngEncoder());
            }

            _logger?.Log($"  Wrote reconstructed tilesheet: {fullImagePath}");

            // Construct path relative to Content folder for JSON
            string relativeImagePath = $"{relativePath}/{imageFileName}".Replace(Path.DirectorySeparatorChar, '/');

            // For Terraforming slots, combine original tiles with additional tiles for data generation
            var tilesForDataGeneration = tiles;
            if (slotType == OutputSlotType.Terraforming && additionalTerraformingTiles != null)
            {
                tilesForDataGeneration = new List<AbstractTileType>(tiles);
                tilesForDataGeneration.AddRange(additionalTerraformingTiles);
            }

            // Generate tileset details (always needed for reconstruction)
            tilesetDetails = _detailsGenerator.GenerateTilesetDetails(
                tilesForDataGeneration,
                slotType,
                relativeImagePath,
                tilesetFileName,
                slotConfig,
                out tilePositions);

            // Save details JSON only in debug mode
            if (debugMode)
            {
                string jsonPath = Path.Combine(outputDirectory, $"{tilesetFileName}_details.json");
                _detailsGenerator.SaveTilesetDetailsToJson(tilesetDetails, tilePositions, jsonPath);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError($"  Failed to reconstruct tilesheet", ex);
        }

        return (tilesetDetails, tilePositions, extractedTerraformingTiles);
    }

    /// <summary>
    /// Write metadata about the universal tiles
    /// </summary>
    private void WriteMetadata(List<AbstractTileType> tiles, string outputPath, string tilesetName)
    {
        using var writer = new StreamWriter(outputPath);

        writer.WriteLine($"Universal Tile Types for: {tilesetName}");
        writer.WriteLine($"Generated: {DateTime.Now}");
        writer.WriteLine($"Total Tiles: {tiles.Count}");
        writer.WriteLine(new string('=', 80));
        writer.WriteLine();

        for (int i = 0; i < tiles.Count; i++)
        {
            var tile = tiles[i];
            writer.WriteLine($"Tile #{i}:");
            writer.WriteLine($"  Type: {tile.GetType().Name}");

            // Write type-specific information
            switch (tile)
            {
                case BasicTileType basic:
                    writer.WriteLine($"  Size: {basic.Image.Width}x{basic.Image.Height} pixels");
                    writer.WriteLine($"  Image: images/{tilesetName}_tile_{i}.png");
                    break;

                case TerraformingTileType terraforming:
                    writer.WriteLine($"  Format: {terraforming.Format}");
                    writer.WriteLine($"  Layout: {terraforming.GetLayoutDescription()}");
                    writer.WriteLine($"  Size: {terraforming.Image.Width}x{terraforming.Image.Height} pixels");
                    writer.WriteLine($"  Image: images/{tilesetName}_tile_{i}.png");
                    break;

                case StructuralTileType structural:
                    writer.WriteLine($"  Roof Format: {structural.Roof.Format}");
                    writer.WriteLine($"  Roof Layout: {structural.Roof.GetLayoutDescription()}");
                    writer.WriteLine($"  Roof Image: images/{tilesetName}_tile_{i}_roof.png");
                    writer.WriteLine($"  Wall Format: {structural.Wall.Format}");
                    writer.WriteLine($"  Wall Layout: {structural.Wall.GetLayoutDescription()}");
                    writer.WriteLine($"  Wall Image: images/{tilesetName}_tile_{i}_wall.png");
                    break;

                case AnimatedTileType animated:
                    writer.WriteLine($"  Animation Type: {animated.AnimationType}");
                    writer.WriteLine($"  Frame Count: {animated.FrameCount}");
                    for (int f = 0; f < animated.FrameCount; f++)
                    {
                        var frame = animated.Frames[f];
                        writer.WriteLine($"  Frame {f}: {frame.GetType().Name}");
                        writer.WriteLine($"    Image: images/{tilesetName}_tile_{i}_frame_{f}.png");
                    }
                    break;
            }

            // Write flags
            if (tile.Flags != null)
            {
                writer.WriteLine($"  Flags: {tile.Flags}");
            }
            else
            {
                writer.WriteLine($"  Flags: None");
            }

            writer.WriteLine();
        }

        writer.WriteLine(new string('=', 80));
        writer.WriteLine($"Total tiles written: {tiles.Count}");
    }

    /// <summary>
    /// Write images for all tiles
    /// </summary>
    private void WriteImages(List<AbstractTileType> tiles, string imagesDir, string tilesetName)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            var tile = tiles[i];

            switch (tile)
            {
                case BasicTileType basic:
                    SaveImage(basic.Image, Path.Combine(imagesDir, $"{tilesetName}_tile_{i}.png"));
                    break;

                case TerraformingTileType terraforming:
                    SaveImage(terraforming.Image, Path.Combine(imagesDir, $"{tilesetName}_tile_{i}.png"));
                    break;

                case StructuralTileType structural:
                    SaveImage(structural.Roof.Image, Path.Combine(imagesDir, $"{tilesetName}_tile_{i}_roof.png"));
                    SaveImage(structural.Wall.Image, Path.Combine(imagesDir, $"{tilesetName}_tile_{i}_wall.png"));
                    break;

                case AnimatedTileType animated:
                    for (int f = 0; f < animated.FrameCount; f++)
                    {
                        var frame = animated.Frames[f];
                        string framePath = Path.Combine(imagesDir, $"{tilesetName}_tile_{i}_frame_{f}.png");

                        if (frame is BasicTileType basicFrame)
                        {
                            SaveImage(basicFrame.Image, framePath);
                        }
                        else if (frame is TerraformingTileType terraformingFrame)
                        {
                            SaveImage(terraformingFrame.Image, framePath);
                        }
                        else if (frame is StructuralTileType structuralFrame)
                        {
                            // For structural frames, save roof and wall separately
                            SaveImage(structuralFrame.Roof.Image, Path.Combine(imagesDir, $"{tilesetName}_tile_{i}_frame_{f}_roof.png"));
                            SaveImage(structuralFrame.Wall.Image, Path.Combine(imagesDir, $"{tilesetName}_tile_{i}_frame_{f}_wall.png"));
                        }
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Save an image to a file
    /// </summary>
    private void SaveImage(Image<Rgba32> image, string path)
    {
        using var fileStream = File.Create(path);
        image.Save(fileStream, new PngEncoder());
    }
}
