namespace RPGA_Import.UniversalModels;

/// <summary>
/// Represents a resolved tile from the tile ID dictionary.
/// Maps an RPG Maker tile ID to a universal tile and its output spritesheet position.
/// </summary>
public class ResolvedTile
{
    /// <summary>
    /// The universal tile type this resolves to
    /// </summary>
    public AbstractTileType UniversalTile { get; }

    /// <summary>
    /// Path to the output spritesheet containing this tile
    /// </summary>
    public string SpritesheetPath { get; }

    /// <summary>
    /// Base tile row in the output spritesheet (0-based, in 48px units)
    /// For autotiles, this is the position of the terraforming image
    /// </summary>
    public int BaseTileRow { get; }

    /// <summary>
    /// Base tile column in the output spritesheet (0-based, in 48px units)
    /// For autotiles, this is the position of the terraforming image
    /// </summary>
    public int BaseTileColumn { get; }

    /// <summary>
    /// Base corner X coordinate (0-based, in 24px units)
    /// </summary>
    public int BaseCornerX { get; }

    /// <summary>
    /// Base corner Y coordinate (0-based, in 24px units)
    /// </summary>
    public int BaseCornerY { get; }

    /// <summary>
    /// The type of autotile, if this is an autotile. Null for basic tiles.
    /// </summary>
    public AutotileType? AutotileType { get; }

    /// <summary>
    /// Whether this tile is animated (has multiple frames)
    /// </summary>
    public bool IsAnimated { get; }

    /// <summary>
    /// The category of tileset slot this tile belongs to.
    /// </summary>
    public TilesetSlotCategory SlotCategory { get; }

    /// <summary>
    /// The order this tile's slot was processed within its category (0-based).
    /// Used to determine the specific slot index within the category.
    /// </summary>
    public int SlotOrder { get; }

    /// <summary>
    /// Whether this is an A3-style roof tile.
    /// A3 roofs use Wall autotile parsing (16 variants) but map to OIXYZA floor layout.
    /// This affects corner mapping - A3 roofs don't get the +6 Y offset that true walls do.
    /// </summary>
    public bool IsA3Roof { get; }

    public ResolvedTile(
        AbstractTileType universalTile,
        string spritesheetPath,
        int baseTileRow,
        int baseTileColumn,
        int baseCornerX,
        int baseCornerY,
        AutotileType? autotileType = null,
        bool isAnimated = false,
        TilesetSlotCategory slotCategory = TilesetSlotCategory.Flat,
        int slotOrder = 0,
        bool isA3Roof = false)
    {
        UniversalTile = universalTile;
        SpritesheetPath = spritesheetPath;
        BaseTileRow = baseTileRow;
        BaseTileColumn = baseTileColumn;
        BaseCornerX = baseCornerX;
        BaseCornerY = baseCornerY;
        AutotileType = autotileType;
        IsAnimated = isAnimated;
        SlotCategory = slotCategory;
        SlotOrder = slotOrder;
        IsA3Roof = isA3Roof;
    }

    /// <summary>
    /// Gets the base corner coordinates in the quarter-tile coordinate system.
    /// Each 24x24 pixel block is one corner unit.
    /// </summary>
    /// <returns>Base corner X and Y coordinates</returns>
    public (int CornerX, int CornerY) GetBaseCornerCoordinates()
    {
        return (BaseCornerX, BaseCornerY);
    }

    public override string ToString()
    {
        var tileType = AutotileType.HasValue ? $"{AutotileType.Value} autotile" : "basic tile";
        var animated = IsAnimated ? " (animated)" : "";
        return $"ResolvedTile[{tileType}{animated}] at ({BaseTileColumn},{BaseTileRow}) in {System.IO.Path.GetFileName(SpritesheetPath)}";
    }
}

/// <summary>
/// Types of autotiles in RPG Maker
/// </summary>
public enum AutotileType
{
    /// <summary>
    /// Floor/ground autotile with 48 variants (8 booleans: 4 corners + 4 edges)
    /// Used by A1 water and A2 ground tiles
    /// </summary>
    Floor,

    /// <summary>
    /// Wall autotile with 16 variants (4 booleans: 4 edges)
    /// Used by A4 wall tiles
    /// </summary>
    Wall,

    /// <summary>
    /// Waterfall autotile with 4 variants (2 booleans: left/right edges)
    /// Used by A1 waterfall tiles
    /// </summary>
    Waterfall
}

/// <summary>
/// Categories of tileset slots, independent of target engine specifics.
/// </summary>
public enum TilesetSlotCategory
{
    /// <summary>
    /// Animated tiles (e.g., water with animation frames)
    /// </summary>
    Animated,

    /// <summary>
    /// Terraforming/autotile ground tiles
    /// </summary>
    Terraforming,

    /// <summary>
    /// Structural tiles (walls, roofs)
    /// </summary>
    Structural,

    /// <summary>
    /// Flat/basic tiles without autotile behavior
    /// </summary>
    Flat
}
