using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using RPGA_Import.Input;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Base class for sheet processors with common utility methods
/// </summary>
public abstract class BaseSheetProcessor : ISheetProcessor
{

    public abstract TilesetSheetType SheetType { get; }

    public abstract List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray);

    /// <summary>
    /// Extract a rectangular region from the source image
    /// </summary>
    protected Image<Rgba32> ExtractImageRegion(Image<Rgba32> source, int x, int y, int width, int height)
    {
        var targetImage = new Image<Rgba32>(width, height);

        targetImage.Mutate(ctx => ctx.DrawImage(
            source,
            new Point(-x, -y),
            1f
        ));

        return targetImage;
    }

    /// <summary>
    /// RPG Maker A1 tile IDs and flags are ordered differently than the spritesheet layout.
    /// This array represents the tile ID order: value at index i is the extraction index
    /// that corresponds to tile ID/flag slot i.
    /// Pattern: { 0, 4, 1, 5, 2, 3, 6, 7, 8, 9, 12, 13, 10, 11, 14, 15 }
    /// </summary>
    private static readonly int[] A1TileIdOrder = { 0, 4, 1, 5, 2, 3, 6, 7, 8, 9, 12, 13, 10, 11, 14, 15 };

    /// <summary>
    /// Inverted map: A1ExtractionToFlagSlot[extractionIndex] = flagSlot
    /// Pre-computed for O(1) lookup.
    /// </summary>
    private static readonly int[] A1ExtractionToFlagSlot;

    static BaseSheetProcessor()
    {
        // Build the inverted map
        A1ExtractionToFlagSlot = new int[16];
        for (int slot = 0; slot < A1TileIdOrder.Length; slot++)
        {
            int extractionIndex = A1TileIdOrder[slot];
            A1ExtractionToFlagSlot[extractionIndex] = slot;
        }
    }

    /// <summary>
    /// Get flags for a specific tile type
    /// </summary>
    protected TileFlags? GetFlags(int[] flagsArray, int tileIndex)
    {
        if (flagsArray == null || flagsArray.Length == 0)
            return null;

        int baseIndex = TileFlags.GetBaseIndexForSheet(SheetType);
        int length = GetFlagsLength();

        // Only A1 uses the reorder map - it maps extraction order to RPG Maker's flag storage order
        // A2, A3, A4 use direct tile indices without reordering
        int physicalTileIndex = tileIndex;
        if (SheetType == TilesetSheetType.A1 && tileIndex < A1ExtractionToFlagSlot.Length)
        {
            // Use inverted map: extraction index → flag slot (A1 only)
            physicalTileIndex = A1ExtractionToFlagSlot[tileIndex];
        }

        int flagIndex = baseIndex + (physicalTileIndex * length);

        if (flagIndex >= flagsArray.Length)
            return null;

        return TileFlags.FromRawFlags(flagsArray[flagIndex]);
    }

    /// <summary>
    /// Get flags for a basic tile using 8-column-group layout
    /// Used for B, C, D, E sheets where flags are arranged in 8-column chunks
    /// </summary>
    protected TileFlags? GetFlagsForBasicTile(int[] flagsArray, int row, int col, int numRows)
    {
        if (flagsArray == null || flagsArray.Length == 0)
            return null;

        int baseIndex = TileFlags.GetBaseIndexForSheet(SheetType);

        // Flags are stored in 8-column groups
        // For a 16-wide sheet: columns 0-7 all rows, then columns 8-15 all rows
        int columnGroup = col / 8;
        int columnInGroup = col % 8;
        int flagIndexInGroup = row * 8 + columnInGroup;
        int flagIndex = baseIndex + (columnGroup * numRows * 8) + flagIndexInGroup;

        if (flagIndex >= flagsArray.Length)
            return null;

        return TileFlags.FromRawFlags(flagsArray[flagIndex]);
    }

    /// <summary>
    /// Get the length of flags array for each tile type
    /// Override in derived classes if different from 48
    /// </summary>
    protected virtual int GetFlagsLength()
    {
        return SheetType switch
        {
            TilesetSheetType.A1 or TilesetSheetType.A2 or TilesetSheetType.A3 or TilesetSheetType.A4 => 48,
            _ => 1
        };
    }
}
