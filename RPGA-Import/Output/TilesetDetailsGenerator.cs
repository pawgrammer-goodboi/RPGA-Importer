using System.Text.Json;
using System.Text.Json.Serialization;
using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Input;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Output;

/// <summary>
/// Generates MAR.Game.RPGCore tileset detail objects from universal tiles
/// </summary>
public class TilesetDetailsGenerator
{
    private const int TILE_SIZE = 48;
    private readonly TilesetDataGenerator _dataGenerator = new();

    /// <summary>
    /// Generate tileset details based on sheet type
    /// </summary>
    public List<TilesetDetails> GenerateTilesetDetails(
        List<AbstractTileType> tiles,
        TilesetSheetType sheetType,
        string imagePath,
        string tilesetName,
        out List<TilePosition> tilePositions)
    {
        tilePositions = new List<TilePosition>();
        var details = new List<TilesetDetails>();

        switch (sheetType)
        {
            case TilesetSheetType.A1:
                details.AddRange(GenerateA1Details(tiles, imagePath, tilesetName, tilePositions));
                break;

            case TilesetSheetType.A2:
                details.Add(GenerateA2Details(tiles, imagePath, tilesetName, tilePositions));
                break;

            case TilesetSheetType.A3:
            case TilesetSheetType.A4:
                details.Add(GenerateStructuralDetails(tiles, sheetType, imagePath, tilesetName, tilePositions));
                break;

            case TilesetSheetType.A5:
            case TilesetSheetType.B:
            case TilesetSheetType.C:
            case TilesetSheetType.D:
            case TilesetSheetType.E:
                details.Add(GenerateBasicDetails(tiles, sheetType, imagePath, tilesetName, tilePositions));
                break;
        }

        return details;
    }

    /// <summary>
    /// Generate A1 details: both AnimatedTilesetDetails and TerraformingTilesetDetails
    /// A1 has 14 animations in a 7x2 grid, each animation is 2 tiles wide x 9 tiles tall (3 frames)
    /// </summary>
    private List<TilesetDetails> GenerateA1Details(
        List<AbstractTileType> tiles,
        string imagePath,
        string tilesetName,
        List<TilePosition> tilePositions)
    {
        var details = new List<TilesetDetails>();

        // Count animations (AnimatedTileTypeV2 tiles)
        int animationCount = tiles.Count(t => t is AnimatedTileType);

        // Create AnimatedTilesetDetails
        // A1 animations have 3 frames each
        var animatedDetails = new AnimatedTilesetDetails
        {
            ImageSource = imagePath,
            Frames = 3,              // Each animation has 3 frames
            FrameDuration = 200,      // 200ms per frame
            IsTerraforming = true,    // A1 animations are terraforming
            UnitHeight = 1.0f
        };

        // Set Name property (JsonIgnore but needed for initialization)
        typeof(TilesetDetails).GetProperty("Name")!.SetValue(animatedDetails, tilesetName);

        // Filter to only animated tiles (exclude terraforming tiles that are moved to A2)
        var animatedTiles = new List<AbstractTileType>();

        // Track animation positions in 7x2 grid (must be done before generating data arrays)
        int animIndex = 0;
        foreach (var tile in tiles)
        {
            if (tile is AnimatedTileType)
            {
                int row = animIndex / 7;
                int col = animIndex % 7;
                int x = col * 2 * TILE_SIZE;  // Each animation is 2 tiles wide
                int y = row * 9 * TILE_SIZE;  // Each animation is 9 tiles tall (3 frames of 3 tiles)

                tilePositions.Add(new TilePosition(x, y, 2 * TILE_SIZE, 9 * TILE_SIZE, animIndex));
                animatedTiles.Add(tile);
                animIndex++;
            }
        }

        // Generate Data and LayerData arrays using only animated tiles
        // (terraforming tiles are excluded since they're moved to A2)
        animatedDetails.Data = _dataGenerator.GenerateDataArray(animatedTiles, tilePositions);
        animatedDetails.LayerData = _dataGenerator.GenerateLayerDataArray(animatedTiles, tilePositions);

        details.Add(animatedDetails);

        Console.WriteLine($"[A1 Details] Created AnimatedTilesetDetails: {animationCount} animations, 3 frames each, 200ms duration");

        return details;
    }

    /// <summary>
    /// Generate A2 details: TerraformingTilesetDetails
    /// A2 has terraforming tiles in 8 tiles per row layout
    /// </summary>
    private TilesetDetails GenerateA2Details(
        List<AbstractTileType> tiles,
        string imagePath,
        string tilesetName,
        List<TilePosition> tilePositions)
    {
        var details = new TerraformingTilesetDetails
        {
            ImageSource = imagePath,
            IsTerraforming = true,
            UnitHeight = 1.0f
        };

        // Set Name property
        typeof(TilesetDetails).GetProperty("Name")!.SetValue(details, tilesetName);

        // Track tile positions (8 tiles per row, each tile is 2x3)
        // Note: positions must be tracked before generating data arrays
        const int tilesPerRow = 8;
        for (int i = 0; i < tiles.Count; i++)
        {
            int row = i / tilesPerRow;
            int col = i % tilesPerRow;
            int x = col * 2 * TILE_SIZE;
            int y = row * 3 * TILE_SIZE;

            tilePositions.Add(new TilePosition(x, y, 2 * TILE_SIZE, 3 * TILE_SIZE, i));
        }

        // Generate Data and LayerData arrays
        details.Data = _dataGenerator.GenerateDataArray(tiles, tilePositions);
        details.LayerData = _dataGenerator.GenerateLayerDataArray(tiles, tilePositions);

        Console.WriteLine($"[A2 Details] Created TerraformingTilesetDetails: {tiles.Count} tiles");

        return details;
    }

    /// <summary>
    /// Generate structural details for A3/A4: StructureTilesetDetails
    /// Each tile is 2x5 (2x3 terraforming + 2x2 wall)
    /// </summary>
    private TilesetDetails GenerateStructuralDetails(
        List<AbstractTileType> tiles,
        TilesetSheetType sheetType,
        string imagePath,
        string tilesetName,
        List<TilePosition> tilePositions)
    {
        var details = new StructureTilesetDetails
        {
            ImageSource = imagePath,
            Height = 2,  // Wall height in tiles (not pixels)
            UsesDiagonalEdges = false,
            IsTerraforming = true,   // Structural tiles have terraforming component
            UnitHeight = 1.0f
        };

        // Set Name property
        typeof(TilesetDetails).GetProperty("Name")!.SetValue(details, tilesetName);

        // Track tile positions (8 tiles per row, each tile is 2x5)
        const int tilesPerRow = 8;
        for (int i = 0; i < tiles.Count; i++)
        {
            int row = i / tilesPerRow;
            int col = i % tilesPerRow;
            int x = col * 2 * TILE_SIZE;
            int y = row * 5 * TILE_SIZE;

            tilePositions.Add(new TilePosition(x, y, 2 * TILE_SIZE, 5 * TILE_SIZE, i));
        }

        // Generate Data and LayerData arrays
        details.Data = _dataGenerator.GenerateDataArray(tiles, tilePositions);
        details.LayerData = _dataGenerator.GenerateLayerDataArray(tiles, tilePositions);

        Console.WriteLine($"[{sheetType} Details] Created StructureTilesetDetails: {tiles.Count} tiles, wall height=2 tiles");

        return details;
    }

    /// <summary>
    /// Generate basic tileset details for A5/B/C/D/E
    /// </summary>
    private TilesetDetails GenerateBasicDetails(
        List<AbstractTileType> tiles,
        TilesetSheetType sheetType,
        string imagePath,
        string tilesetName,
        List<TilePosition> tilePositions)
    {
        var details = new TilesetDetails
        {
            ImageSource = imagePath,
            IsTerraforming = false,
            UnitHeight = 1.0f
        };

        // Set Name property
        typeof(TilesetDetails).GetProperty("Name")!.SetValue(details, tilesetName);

        // Determine tiles per row based on sheet type
        int tilesPerRow = sheetType == TilesetSheetType.A5 ? 8 : 16;

        // Track tile positions
        for (int i = 0; i < tiles.Count; i++)
        {
            int row = i / tilesPerRow;
            int col = i % tilesPerRow;
            int x = col * TILE_SIZE;
            int y = row * TILE_SIZE;

            tilePositions.Add(new TilePosition(x, y, TILE_SIZE, TILE_SIZE, i));
        }

        // Generate Data and LayerData arrays
        details.Data = _dataGenerator.GenerateDataArray(tiles, tilePositions);
        details.LayerData = _dataGenerator.GenerateLayerDataArray(tiles, tilePositions);

        Console.WriteLine($"[{sheetType} Details] Created TilesetDetails: {tiles.Count} tiles");

        return details;
    }

    /// <summary>
    /// Serialize tileset details to JSON, preserving concrete types
    /// </summary>
    public void SaveTilesetDetailsToJson(
        List<TilesetDetails> details,
        List<TilePosition> positions,
        string outputPath)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            // Include type discriminator to preserve concrete types during serialization
            TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver()
        };

        // Serialize each detail with its concrete type preserved
        var serializedDetails = details.Select(detail =>
        {
            // Serialize using the actual runtime type, not the base type
            var actualType = detail.GetType();
            return JsonSerializer.SerializeToElement(detail, actualType, options);
        }).ToList();

        // Create a wrapper object with both details and positions
        var output = new
        {
            TilesetDetails = serializedDetails,
            TilePositions = positions
        };

        string json = JsonSerializer.Serialize(output, options);
        File.WriteAllText(outputPath, json);

        Console.WriteLine($"  ✓ Saved tileset details to: {outputPath}");
    }
}
