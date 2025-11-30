using RPGA_Import.Processors;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Builds the tile ID dictionary from tileset processing results.
/// Maps RPG Maker tile IDs to resolved tiles with output spritesheet positions.
/// </summary>
public static class TileIdDictionaryBuilder
{
    /// <summary>
    /// Builds the tile ID dictionary from tile mappings for a specific sheet type.
    /// Delegates to specialized builders for sheet-specific logic.
    /// </summary>
    /// <param name="tileMappings">The tile mappings from tileset processing</param>
    /// <param name="sheetType">The sheet type being processed</param>
    /// <param name="existingDictionary">Dictionary to add entries to</param>
    /// <param name="slotOrder">The order of this slot within its category (0-based)</param>
    /// <param name="originalTiles">For A1 only: the original extracted tiles list (needed to track extraction indices)</param>
    public static void BuildDictionaryForSheet(
        List<UniversalTileMapping> tileMappings,
        TilesetSheetType sheetType,
        Dictionary<int, ResolvedTile> existingDictionary,
        int slotOrder = 0,
        List<AbstractTileType>? originalTiles = null)
    {
        switch (sheetType)
        {
            case TilesetSheetType.A1:
                A1DictionaryBuilder.BuildDictionary(tileMappings, existingDictionary, slotOrder, originalTiles);
                break;
            case TilesetSheetType.A3:
            case TilesetSheetType.A4:
                StructuralDictionaryBuilder.BuildDictionary(tileMappings, sheetType, existingDictionary, slotOrder);
                break;
            default:
                StandardDictionaryBuilder.BuildDictionary(tileMappings, sheetType, existingDictionary, slotOrder);
                break;
        }
    }

    /// <summary>
    /// Builds tile ID dictionary entries for A1 terraforming tiles.
    /// These tiles are placed in the A2 output sheet after A2 tiles.
    /// </summary>
    public static void BuildA1TerraformingDictionaryEntries(
        List<AbstractTileType> a1UniversalTiles,
        int a2TileCount,
        string a2SpritesheetPath,
        Dictionary<int, ResolvedTile> existingDictionary,
        int slotOrder = 0)
    {
        A1DictionaryBuilder.BuildTerraformingEntries(
            a1UniversalTiles, a2TileCount, a2SpritesheetPath, existingDictionary, slotOrder);
    }

    /// <summary>
    /// Gets the tileset slot category for a given sheet type.
    /// </summary>
    internal static TilesetSlotCategory GetSlotCategory(TilesetSheetType sheetType)
    {
        return sheetType switch
        {
            TilesetSheetType.A1 => TilesetSlotCategory.Animated,
            TilesetSheetType.A2 => TilesetSlotCategory.Terraforming,
            TilesetSheetType.A3 => TilesetSlotCategory.Structural,
            TilesetSheetType.A4 => TilesetSlotCategory.Structural,
            _ => TilesetSlotCategory.Flat
        };
    }

    /// <summary>
    /// Checks if a sheet type contains autotiles
    /// </summary>
    internal static bool IsAutotileSheet(TilesetSheetType sheetType)
    {
        return sheetType switch
        {
            TilesetSheetType.A1 => true,
            TilesetSheetType.A2 => true,
            TilesetSheetType.A3 => true,
            TilesetSheetType.A4 => true,
            _ => false
        };
    }

    /// <summary>
    /// Determines the autotile type based on the universal tile type and sheet
    /// </summary>
    internal static AutotileType? GetAutotileType(AbstractTileType tileType, TilesetSheetType sheetType)
    {
        if (tileType is BasicTileType)
            return null;

        return sheetType switch
        {
            TilesetSheetType.A1 => A1DictionaryBuilder.GetAutotileType(tileType),
            TilesetSheetType.A2 => AutotileType.Floor,
            TilesetSheetType.A3 => AutotileType.Wall,  // A3 roofs use wall autotile (16 variants)
            TilesetSheetType.A4 => AutotileType.Floor, // A4 roofs use floor autotile (48 variants)
            _ => null
        };
    }
}

/// <summary>
/// Builds dictionary entries for A1 sheets (animated water/waterfalls with terraforming).
/// Handles special tile ID reordering and terraforming tile placement in A2 sheet.
/// </summary>
internal static class A1DictionaryBuilder
{
    /// <summary>
    /// Inverted map: A1ExtractionToTileIdSlot[extractionIndex] = tileIdSlot
    /// Pre-computed for O(1) lookup from extraction order to tile ID slot.
    /// </summary>
    private static readonly int[] A1ExtractionToTileIdSlot;

    static A1DictionaryBuilder()
    {
        // Build inverted lookup from the A1 tile ID order constant
        A1ExtractionToTileIdSlot = new int[A1TileIdOrderLength];
        for (int slot = 0; slot < A1TileIdOrder.Length; slot++)
        {
            int extractionIndex = A1TileIdOrder[slot];
            A1ExtractionToTileIdSlot[extractionIndex] = slot;
        }
    }

    /// <summary>
    /// Builds tile ID dictionary entries for A1 animated tiles.
    /// </summary>
    public static void BuildDictionary(
        List<UniversalTileMapping> tileMappings,
        Dictionary<int, ResolvedTile> existingDictionary,
        int slotOrder,
        List<AbstractTileType>? originalTiles)
    {
        if (originalTiles == null)
            return;

        int sheetStartId = RpgMakerTileIdRanges.GetSheetStartId(TilesetSheetType.A1);
        TilesetSlotCategory slotCategory = TilesetSlotCategory.Animated;

        // Build a lookup from tile reference to mapping (for animated tiles only)
        var tileToMapping = new Dictionary<AbstractTileType, UniversalTileMapping>();
        foreach (var mapping in tileMappings)
        {
            tileToMapping[mapping.TileType] = mapping;
        }

        // Iterate using extraction indices from original tiles
        for (int extractionIndex = 0; extractionIndex < originalTiles.Count; extractionIndex++)
        {
            var tile = originalTiles[extractionIndex];

            // Skip terraforming tiles - they're handled by BuildTerraformingEntries
            if (tile is TerraformingTileType)
                continue;

            if (!tileToMapping.TryGetValue(tile, out var mapping))
                continue;

            // Use the inverted map to get the tile ID slot for this extraction index
            int tileIdSlot = extractionIndex < A1ExtractionToTileIdSlot.Length
                ? A1ExtractionToTileIdSlot[extractionIndex]
                : extractionIndex;

            int rpgMakerTileId = sheetStartId + (tileIdSlot * RpgMakerTileIdRanges.AutotileIdSpan);

            var resolvedTile = new ResolvedTile(
                tile,
                mapping.SpritesheetPath,
                mapping.TileRow,
                mapping.TileColumn,
                mapping.CornerX,
                mapping.CornerY,
                GetAutotileType(tile),
                tile is AnimatedTileType,
                slotCategory,
                slotOrder);

            existingDictionary[rpgMakerTileId] = resolvedTile;
        }
    }

    /// <summary>
    /// Builds tile ID dictionary entries for A1 terraforming tiles placed in A2 sheet.
    /// </summary>
    public static void BuildTerraformingEntries(
        List<AbstractTileType> a1UniversalTiles,
        int a2TileCount,
        string a2SpritesheetPath,
        Dictionary<int, ResolvedTile> existingDictionary,
        int slotOrder)
    {
        int a1StartId = RpgMakerTileIdRanges.GetSheetStartId(TilesetSheetType.A1);
        const int tilesPerRow = 8;  // A2 layout: 8 tiles per row

        int terraformingIndex = 0;

        for (int i = 0; i < a1UniversalTiles.Count; i++)
        {
            var tile = a1UniversalTiles[i];

            if (tile is not TerraformingTileType)
                continue;

            // Calculate position in A2 output sheet (after A2 tiles)
            int positionInA2 = a2TileCount + terraformingIndex;
            int row = positionInA2 / tilesPerRow;
            int col = positionInA2 % tilesPerRow;
            int x = col * TerraformingTileWidth * TileSize;
            int y = row * TerraformingTileHeight * TileSize;
            int cornerX = x / CornerSize;
            int cornerY = y / CornerSize;

            // Calculate RPG Maker tile ID using inverted reorder map
            int tileIdSlot = i < A1ExtractionToTileIdSlot.Length
                ? A1ExtractionToTileIdSlot[i]
                : i;
            int rpgMakerTileId = a1StartId + (tileIdSlot * RpgMakerTileIdRanges.AutotileIdSpan);

            var resolvedTile = new ResolvedTile(
                tile,
                a2SpritesheetPath,
                row,
                col,
                cornerX,
                cornerY,
                AutotileType.Floor,
                false,
                TilesetSlotCategory.Terraforming,
                slotOrder);

            existingDictionary[rpgMakerTileId] = resolvedTile;
            terraformingIndex++;
        }
    }

    /// <summary>
    /// Determines autotile type for A1 tiles
    /// </summary>
    public static AutotileType? GetAutotileType(AbstractTileType tileType)
    {
        if (tileType is TerraformingTileType terraforming)
        {
            return terraforming.Format == TerraformingFormat.Waterfall
                ? AutotileType.Waterfall
                : AutotileType.Floor;
        }

        if (tileType is AnimatedTileType animated && animated.Frames.Count > 0)
        {
            if (animated.Frames[0] is TerraformingTileType firstFrame)
            {
                return firstFrame.Format == TerraformingFormat.Waterfall
                    ? AutotileType.Waterfall
                    : AutotileType.Floor;
            }
        }

        return AutotileType.Floor;
    }
}

/// <summary>
/// Builds dictionary entries for structural sheets (A3 and A4).
/// Both sheets contain structural tiles with roof and wall components.
/// Each structural tile creates TWO dictionary entries (one for roof, one for wall).
///
/// A3: 2x4 tiles per type (2x2 roof + 2x2 wall), 32 total types
/// A4: 2x5 tiles per type (2x3 roof + 2x2 wall), 48 total types
/// </summary>
internal static class StructuralDictionaryBuilder
{
    private const int TilesPerRow = 8;

    /// <summary>
    /// Builds tile ID dictionary entries for structural tiles (A3 or A4).
    /// </summary>
    public static void BuildDictionary(
        List<UniversalTileMapping> tileMappings,
        TilesetSheetType sheetType,
        Dictionary<int, ResolvedTile> existingDictionary,
        int slotOrder)
    {
        int sheetStartId = RpgMakerTileIdRanges.GetSheetStartId(sheetType);
        TilesetSlotCategory slotCategory = TilesetSlotCategory.Structural;

        // A3 roofs use Wall autotile (16 variants), A4 roofs use Floor autotile (48 variants)
        AutotileType roofAutotileType = sheetType == TilesetSheetType.A3
            ? AutotileType.Wall
            : AutotileType.Floor;

        for (int i = 0; i < tileMappings.Count; i++)
        {
            var mapping = tileMappings[i];

            if (mapping.TileType is not StructuralTileType structuralTile)
                continue;

            // Calculate ceiling and wall type indices based on alternating row layout
            // Both A3 and A4 use the same ID layout pattern:
            // - Each row of 8 structural tiles maps to 16 tile types (8 roofs + 8 walls)
            // - Roof/ceiling IDs come first, followed by wall IDs
            int row = i / TilesPerRow;
            int col = i % TilesPerRow;

            // Ceiling type index: row * 16 + col (each row has 8 ceilings + 8 walls = 16 types)
            // Wall type index: ceiling + 8 (walls follow ceilings)
            int ceilingTypeIndex = (row * 16) + col;
            int wallTypeIndex = ceilingTypeIndex + TilesPerRow;

            // Roof/ceiling tile ID
            // A3 roofs need special flag: they use wall autotile parsing but OIXYZA floor output
            bool isA3Roof = sheetType == TilesetSheetType.A3;
            int roofTileId = sheetStartId + (ceilingTypeIndex * RpgMakerTileIdRanges.AutotileIdSpan);
            existingDictionary[roofTileId] = new ResolvedTile(
                structuralTile,
                mapping.SpritesheetPath,
                mapping.TileRow,
                mapping.TileColumn,
                mapping.CornerX,
                mapping.CornerY,
                roofAutotileType,
                false,
                slotCategory,
                slotOrder,
                isA3Roof);

            // Wall tile ID
            int wallTileId = sheetStartId + (wallTypeIndex * RpgMakerTileIdRanges.AutotileIdSpan);
            existingDictionary[wallTileId] = new ResolvedTile(
                structuralTile,
                mapping.SpritesheetPath,
                mapping.TileRow,
                mapping.TileColumn,
                mapping.CornerX,
                mapping.CornerY,
                AutotileType.Wall,
                false,
                slotCategory,
                slotOrder);
        }
    }

    /// <summary>
    /// Determines autotile type for structural tiles (A3/A4).
    /// Structural tiles can be either Floor (for roof/ceiling) or Wall type.
    /// </summary>
    public static AutotileType? GetAutotileType(AbstractTileType tileType)
    {
        // Default to Wall for structural tiles; actual type is determined by tile ID
        return tileType is StructuralTileType ? AutotileType.Wall : null;
    }
}

/// <summary>
/// Builds dictionary entries for standard sheets (A2, A5, B, C, D, E).
/// Uses straightforward index-to-tile-ID mapping.
/// </summary>
internal static class StandardDictionaryBuilder
{
    /// <summary>
    /// Builds tile ID dictionary entries for standard sheets.
    /// </summary>
    public static void BuildDictionary(
        List<UniversalTileMapping> tileMappings,
        TilesetSheetType sheetType,
        Dictionary<int, ResolvedTile> existingDictionary,
        int slotOrder)
    {
        int sheetStartId = RpgMakerTileIdRanges.GetSheetStartId(sheetType);
        bool isAutotileSheet = TileIdDictionaryBuilder.IsAutotileSheet(sheetType);
        TilesetSlotCategory slotCategory = TileIdDictionaryBuilder.GetSlotCategory(sheetType);

        for (int i = 0; i < tileMappings.Count; i++)
        {
            var mapping = tileMappings[i];

            int rpgMakerTileId = isAutotileSheet
                ? sheetStartId + (i * RpgMakerTileIdRanges.AutotileIdSpan)
                : sheetStartId + ConvertBasicTileExtractionIndexToTileId(i, sheetType);

            AutotileType? autotileType = TileIdDictionaryBuilder.GetAutotileType(mapping.TileType, sheetType);
            bool isAnimated = mapping.TileType is AnimatedTileType;

            var resolvedTile = new ResolvedTile(
                mapping.TileType,
                mapping.SpritesheetPath,
                mapping.TileRow,
                mapping.TileColumn,
                mapping.CornerX,
                mapping.CornerY,
                autotileType,
                isAnimated,
                slotCategory,
                slotOrder);

            existingDictionary[rpgMakerTileId] = resolvedTile;
        }
    }

    /// <summary>
    /// Converts a basic tile extraction index to RPG Maker tile ID offset.
    /// Basic tiles are extracted row-major but IDs use 8-column groups.
    /// </summary>
    private static int ConvertBasicTileExtractionIndexToTileId(int extractionIndex, TilesetSheetType sheetType)
    {
        int tilesWide = sheetType == TilesetSheetType.A5 ? 8 : 16;
        int tilesHigh = 16;

        // A5 is only 8 columns wide, so extraction order = tile ID order
        if (tilesWide <= 8)
            return extractionIndex;

        // For 16-wide sheets: convert from row-major to 8-column groups
        int extractionRow = extractionIndex / tilesWide;
        int extractionCol = extractionIndex % tilesWide;

        int columnGroup = extractionCol / 8;
        int columnInGroup = extractionCol % 8;

        int tilesPerGroup = tilesHigh * 8;
        return (columnGroup * tilesPerGroup) + (extractionRow * 8) + columnInGroup;
    }
}
