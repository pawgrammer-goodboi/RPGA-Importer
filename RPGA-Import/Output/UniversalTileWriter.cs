using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;
using RPGA_Import.Output;

namespace RPGA_Import.Output;

/// <summary>
/// Writes universal tile types and their images to output files
/// </summary>
public class UniversalTileWriter
{
    private readonly UniversalTileSheetReconstructor _reconstructor = new();
    private readonly TilesetDetailsGenerator _detailsGenerator = new();
    private static List<TerraformingTileType>? _a1TerraformingTilesCache = null;

    /// <summary>
    /// Write universal tiles to a directory with metadata and images
    /// Returns the generated tileset details and tile positions for reconstruction
    /// </summary>
    public (List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> Details, List<TilePosition> Positions) WriteUniversalTiles(
        List<AbstractTileType> tiles,
        string outputDirectory,
        string tilesetName,
        TilesetSheetType sheetType,
        string projectOutputDirectory)
    {
        List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> generatedDetails = new();
        List<TilePosition> tilePositions = new();

        // Calculate relative path from Content folder
        string relativePath = GetRelativePathFromContent(outputDirectory, projectOutputDirectory);

        // Create output directory if it doesn't exist
        Directory.CreateDirectory(outputDirectory);

        // Write metadata file
        string metadataPath = Path.Combine(outputDirectory, $"{tilesetName}_universal.txt");
        WriteMetadata(tiles, metadataPath, tilesetName);

        // Reconstruct and write the tilesheet
        (generatedDetails, tilePositions) = WriteReconstructedTilesheet(tiles, outputDirectory, tilesetName, sheetType, relativePath);

        Console.WriteLine($"  ✓ Wrote {tiles.Count} universal tiles to {outputDirectory}");

        return (generatedDetails, tilePositions);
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
    /// Reconstruct and write the tilesheet from universal tiles
    /// Returns the generated tileset details and tile positions
    /// </summary>
    private (List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> Details, List<TilePosition> Positions) WriteReconstructedTilesheet(
        List<AbstractTileType> tiles,
        string outputDirectory,
        string tilesetName,
        TilesetSheetType sheetType,
        string relativePath)
    {
        List<MAR.Game.RPGCore.Models.Maps.TilesetDetails> tilesetDetails = new();
        List<TilePosition> tilePositions = new();

        try
        {
            List<TerraformingTileType>? extractedA1Tiles = null;

            // For A2, use the cached A1 terraforming tiles
            if (sheetType == TilesetSheetType.A2 && _a1TerraformingTilesCache != null)
            {
                extractedA1Tiles = _a1TerraformingTilesCache;
            }

            // Reconstruct the sheet
            var reconstructedImage = _reconstructor.ReconstructSheet(
                tiles,
                sheetType,
                out var newExtractedA1Tiles,
                extractedA1Tiles);

            // Cache A1 terraforming tiles for A2 sheet
            if (sheetType == TilesetSheetType.A1 && newExtractedA1Tiles != null)
            {
                _a1TerraformingTilesCache = newExtractedA1Tiles;
            }

            // Save the reconstructed tilesheet
            string imageFileName = $"{tilesetName}_reconstructed.png";
            string fullImagePath = Path.Combine(outputDirectory, imageFileName);
            using (var fileStream = File.Create(fullImagePath))
            {
                reconstructedImage.Save(fileStream, new PngEncoder());
            }

            Console.WriteLine($"  ✓ Wrote reconstructed tilesheet: {fullImagePath}");

            // Construct path relative to Content folder for JSON
            string relativeImagePath = $"{relativePath}/{imageFileName}".Replace(Path.DirectorySeparatorChar, '/');

            // For A2, combine original tiles with A1 terraforming tiles for data generation
            var tilesForDataGeneration = tiles;
            if (sheetType == TilesetSheetType.A2 && extractedA1Tiles != null)
            {
                tilesForDataGeneration = new List<AbstractTileType>(tiles);
                tilesForDataGeneration.AddRange(extractedA1Tiles);
            }

            // Generate and save tileset details JSON
            tilesetDetails = _detailsGenerator.GenerateTilesetDetails(
                tilesForDataGeneration,
                sheetType,
                relativeImagePath,  // Use relative path from Content folder
                tilesetName,
                out tilePositions);

            string jsonPath = Path.Combine(outputDirectory, $"{tilesetName}_details.json");
            _detailsGenerator.SaveTilesetDetailsToJson(tilesetDetails, tilePositions, jsonPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ⚠ Failed to reconstruct tilesheet: {ex.Message}");
            Console.WriteLine($"     {ex.StackTrace}");
        }

        return (tilesetDetails, tilePositions);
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
