using System.Text.Json;
using System.Text.Json.Serialization;
using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Common;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Output;

/// <summary>
/// Generates MAR.Game.RPGCore tileset detail objects from universal tiles.
///
/// This class works entirely with universal tile types and output slot configuration -
/// it has no knowledge of input formats (e.g., RPG Maker sheet types).
/// </summary>
public class TilesetDetailsGenerator
{
    private readonly TilesetDataGenerator _dataGenerator = new();
    private readonly ILogger? _logger;

    public TilesetDetailsGenerator(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Generate tileset details based on output slot type.
    /// Works with universal tile types - no input format knowledge needed.
    /// </summary>
    public List<TilesetDetails> GenerateTilesetDetails(
        List<AbstractTileType> tiles,
        OutputSlotType slotType,
        string imagePath,
        string tilesetName,
        OutputSlotConfig? config,
        out List<TilePosition> tilePositions)
    {
        tilePositions = new List<TilePosition>();
        var details = new List<TilesetDetails>();

        switch (slotType)
        {
            case OutputSlotType.Animated:
                details.AddRange(GenerateAnimatedDetails(tiles, imagePath, tilesetName, tilePositions));
                break;

            case OutputSlotType.Terraforming:
                details.Add(GenerateTerraformingDetails(tiles, imagePath, tilesetName, tilePositions));
                break;

            case OutputSlotType.Structural:
                details.Add(GenerateStructuralDetails(tiles, imagePath, tilesetName, tilePositions));
                break;

            case OutputSlotType.Basic:
                details.Add(GenerateBasicDetails(tiles, imagePath, tilesetName, config, tilePositions));
                break;
        }

        return details;
    }

    /// <summary>
    /// Generate animated details: AnimatedTilesetDetails for animation tiles.
    /// Layout is 7x2 grid, each animation is 2 tiles wide x 9 tiles tall (3 frames stacked).
    /// </summary>
    private List<TilesetDetails> GenerateAnimatedDetails(
        List<AbstractTileType> tiles,
        string imagePath,
        string tilesetName,
        List<TilePosition> tilePositions)
    {
        var details = new List<TilesetDetails>();

        // Count animations (AnimatedTileType tiles)
        int animationCount = tiles.Count(t => t is AnimatedTileType);

        // Create AnimatedTilesetDetails
        var animatedDetails = new AnimatedTilesetDetails
        {
            ImageSource = imagePath,
            Frames = 3,              // Each animation has 3 frames
            FrameDuration = 200,      // 200ms per frame
            IsTerraforming = true,    // Animated tiles are terraforming
            UnitHeight = 1.0f
        };

        // Set Name property (JsonIgnore but needed for initialization)
        typeof(TilesetDetails).GetProperty("Name")!.SetValue(animatedDetails, tilesetName);

        // Filter to only animated tiles (exclude non-animated terraforming tiles)
        var animatedTiles = new List<AbstractTileType>();

        // Track animation positions in 7x2 grid (must be done before generating data arrays)
        // Each animation slot has two coordinate systems:
        // - Image coordinates: full animation with 3 frames stacked (2×9 tiles = 96×432 pixels)
        // - Logical coordinates: single-frame for corner mapping (2×3 tiles = 96×144 pixels)
        int animIndex = 0;
        int imageHeightTiles = TerraformingTileHeight * A1AnimationFrames;  // 3 frames × 3 tiles = 9 tiles (image)
        int logicalHeightTiles = TerraformingTileHeight;                     // Single frame = 3 tiles (logical)
        foreach (var tile in tiles)
        {
            if (tile is AnimatedTileType)
            {
                int row = animIndex / 7;
                int col = animIndex % 7;
                int x = col * TerraformingTileWidth * TileSize;       // Each animation is 2 tiles wide
                int imageY = row * imageHeightTiles * TileSize;        // Image: each row is 9 tiles tall
                int logicalY = row * logicalHeightTiles * TileSize;    // Logical: each row is 3 tiles tall

                tilePositions.Add(new TilePosition(
                    x, imageY,
                    TerraformingTileWidth * TileSize, imageHeightTiles * TileSize,
                    animIndex,
                    logicalY, logicalHeightTiles * TileSize));
                animatedTiles.Add(tile);
                animIndex++;
            }
        }

        // Generate Data and LayerData arrays using only animated tiles
        animatedDetails.Data = _dataGenerator.GenerateDataArray(animatedTiles, tilePositions);
        animatedDetails.LayerData = _dataGenerator.GenerateLayerDataArray(animatedTiles, tilePositions);

        details.Add(animatedDetails);

        _logger?.Log($"[Animated Details] Created AnimatedTilesetDetails: {animationCount} animations, {A1AnimationFrames} frames each, {DefaultAnimationDurationMs}ms duration");

        return details;
    }

    /// <summary>
    /// Generate terraforming details: TerraformingTilesetDetails.
    /// Terraforming tiles in 8 tiles per row layout, each tile is 2x3.
    /// </summary>
    private TilesetDetails GenerateTerraformingDetails(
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
        for (int i = 0; i < tiles.Count; i++)
        {
            int row = i / TerraformingTilesPerRow;
            int col = i % TerraformingTilesPerRow;
            int x = col * TerraformingTileWidth * TileSize;
            int y = row * TerraformingTileHeight * TileSize;

            tilePositions.Add(new TilePosition(x, y, TerraformingTileWidth * TileSize, TerraformingTileHeight * TileSize, i));
        }

        // Generate Data and LayerData arrays
        details.Data = _dataGenerator.GenerateDataArray(tiles, tilePositions);
        details.LayerData = _dataGenerator.GenerateLayerDataArray(tiles, tilePositions);

        _logger?.Log($"[Terraforming Details] Created TerraformingTilesetDetails: {tiles.Count} tiles");

        return details;
    }

    /// <summary>
    /// Generate structural details: StructureTilesetDetails.
    /// Each tile is 2x5 (2x3 terraforming roof + 2x2 wall).
    /// </summary>
    private TilesetDetails GenerateStructuralDetails(
        List<AbstractTileType> tiles,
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
        for (int i = 0; i < tiles.Count; i++)
        {
            int row = i / TerraformingTilesPerRow;
            int col = i % TerraformingTilesPerRow;
            int x = col * TerraformingTileWidth * TileSize;
            int y = row * StructuralTileHeight * TileSize;

            tilePositions.Add(new TilePosition(x, y, TerraformingTileWidth * TileSize, StructuralTileHeight * TileSize, i));
        }

        // Generate Data and LayerData arrays
        details.Data = _dataGenerator.GenerateDataArray(tiles, tilePositions);
        details.LayerData = _dataGenerator.GenerateLayerDataArray(tiles, tilePositions);

        _logger?.Log($"[Structural Details] Created StructureTilesetDetails: {tiles.Count} tiles, wall height={DefaultWallHeightTiles} tiles");

        return details;
    }

    /// <summary>
    /// Generate basic tileset details: TilesetDetails for flat tiles.
    /// Uses configurable tiles per row (default 16).
    /// </summary>
    private TilesetDetails GenerateBasicDetails(
        List<AbstractTileType> tiles,
        string imagePath,
        string tilesetName,
        OutputSlotConfig? config,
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

        // Determine tiles per row from config or use default
        int tilesPerRow = config?.TilesPerRow ?? BasicTilesPerRow;

        // Track tile positions
        for (int i = 0; i < tiles.Count; i++)
        {
            int row = i / tilesPerRow;
            int col = i % tilesPerRow;
            int x = col * TileSize;
            int y = row * TileSize;

            tilePositions.Add(new TilePosition(x, y, TileSize, TileSize, i));
        }

        // Generate Data and LayerData arrays
        details.Data = _dataGenerator.GenerateDataArray(tiles, tilePositions);
        details.LayerData = _dataGenerator.GenerateLayerDataArray(tiles, tilePositions);

        _logger?.Log($"[Basic Details] Created TilesetDetails: {tiles.Count} tiles, {tilesPerRow} per row");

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

        _logger?.Log($"  Saved tileset details to: {outputPath}");
    }
}
