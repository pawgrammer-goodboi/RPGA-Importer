namespace RPGA_Import.Output;

/// <summary>
/// Defines the output slot types for reconstructed tilesheets.
/// These are independent of input format - any input format can produce tiles
/// that go into any of these slots based on the tile's semantic type.
///
/// The output system doesn't know or care about RPG Maker's A1-E sheet naming -
/// it only knows about these semantic slot types.
/// </summary>
public enum OutputSlotType
{
    /// <summary>
    /// Animated tiles (water, lava, waterfalls with animation frames).
    /// Tiles are AnimatedTileType containing TerraformingTileType frames.
    /// Layout: 7 columns x 2 rows of animations, each animation is 2x9 tiles (3 frames of 2x3).
    /// </summary>
    Animated,

    /// <summary>
    /// Terraforming/autotile ground tiles (grass, dirt, paths).
    /// Tiles are TerraformingTileType with OIXYZA corner format.
    /// Layout: 8 columns, each tile is 2x3 tiles.
    /// </summary>
    Terraforming,

    /// <summary>
    /// Structural tiles with roof and wall components.
    /// Tiles are StructuralTileType containing roof (TerraformingTileType) and wall.
    /// Layout: 8 columns, each tile is 2x5 tiles (2x3 roof + 2x2 wall).
    /// </summary>
    Structural,

    /// <summary>
    /// Basic flat tiles (no autotiling, no animation).
    /// Tiles are BasicTileType, simple 1x1 tiles.
    /// Layout: configurable columns (8 or 16), each tile is 1x1.
    /// </summary>
    Basic
}

/// <summary>
/// Configuration for an output slot, describing its layout parameters.
/// </summary>
public record OutputSlotConfig
{
    /// <summary>
    /// The slot type this config applies to.
    /// </summary>
    public required OutputSlotType SlotType { get; init; }

    /// <summary>
    /// Number of tile columns in the output sheet.
    /// </summary>
    public required int TilesPerRow { get; init; }

    /// <summary>
    /// Width of each tile unit in grid cells (1 for basic, 2 for terraforming/structural).
    /// </summary>
    public required int TileWidth { get; init; }

    /// <summary>
    /// Height of each tile unit in grid cells.
    /// </summary>
    public required int TileHeight { get; init; }

    /// <summary>
    /// Human-readable name for logging.
    /// </summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// Standard animated slot config (7x2 grid of 2x9 animations).
    /// </summary>
    public static OutputSlotConfig Animated => new()
    {
        SlotType = OutputSlotType.Animated,
        TilesPerRow = 7,
        TileWidth = 2,
        TileHeight = 3, // Per frame (actual output is 9 for 3 frames)
        DisplayName = "Animated"
    };

    /// <summary>
    /// Standard terraforming slot config (8 columns of 2x3 tiles).
    /// </summary>
    public static OutputSlotConfig Terraforming => new()
    {
        SlotType = OutputSlotType.Terraforming,
        TilesPerRow = 8,
        TileWidth = 2,
        TileHeight = 3,
        DisplayName = "Terraforming"
    };

    /// <summary>
    /// Standard structural slot config (8 columns of 2x5 tiles).
    /// </summary>
    public static OutputSlotConfig Structural => new()
    {
        SlotType = OutputSlotType.Structural,
        TilesPerRow = 8,
        TileWidth = 2,
        TileHeight = 5,
        DisplayName = "Structural"
    };

    /// <summary>
    /// Basic slot config with 8 columns (for smaller sheets like A5).
    /// </summary>
    public static OutputSlotConfig Basic8 => new()
    {
        SlotType = OutputSlotType.Basic,
        TilesPerRow = 8,
        TileWidth = 1,
        TileHeight = 1,
        DisplayName = "Basic (8-wide)"
    };

    /// <summary>
    /// Basic slot config with 16 columns (for larger sheets like B, C, D, E).
    /// </summary>
    public static OutputSlotConfig Basic16 => new()
    {
        SlotType = OutputSlotType.Basic,
        TilesPerRow = 16,
        TileWidth = 1,
        TileHeight = 1,
        DisplayName = "Basic (16-wide)"
    };
}
