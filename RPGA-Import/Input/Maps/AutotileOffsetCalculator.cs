using RPGA_Import.UniversalModels;
using RPGA_Import.UniversalModels.Autotiles;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Converts autotile offsets (0-47 for floor, 0-15 for wall, 0-3 for waterfall)
/// to autotile boolean representations.
///
/// For floor autotiles: Water = inner tile (false), Sand = border (true)
/// The booleans represent whether each edge/corner shows the border tile.
/// </summary>
public static class AutotileOffsetCalculator
{
    /// <summary>
    /// Maximum valid offset for floor autotiles (48 variants: 0-47)
    /// </summary>
    public const int FloorMaxOffset = 47;

    /// <summary>
    /// Maximum valid offset for wall autotiles (16 unique variants: 0-15)
    /// Note: RPG Maker still uses 48 IDs per wall autotile, so offsets 0-47 are valid inputs
    /// </summary>
    public const int WallMaxOffset = 47;

    /// <summary>
    /// Maximum valid offset for waterfall autotiles (4 variants: 0-3)
    /// </summary>
    public const int WaterfallMaxOffset = 3;

    /// <summary>
    /// Converts a tile ID offset to autotile boolean data.
    /// </summary>
    /// <param name="offset">The offset within the autotile (tileId % 48)</param>
    /// <param name="autotileType">The type of autotile</param>
    /// <returns>Autotile data with appropriate boolean values</returns>
    public static IAutotile CalculateFromOffset(int offset, AutotileType autotileType)
    {
        return autotileType switch
        {
            AutotileType.Floor => CalculateFloorAutotile(offset),
            AutotileType.Wall => CalculateWallAutotile(offset),
            AutotileType.Waterfall => CalculateWaterfallAutotile(offset),
            _ => throw new ArgumentOutOfRangeException(nameof(autotileType), autotileType, "Unknown autotile type")
        };
    }

    /// <summary>
    /// Floor autotile lookup table. Each entry is a tuple of:
    /// (TopLeftCorner, TopEdge, TopRightCorner, LeftEdge, RightEdge, BottomLeftCorner, BottomEdge, BottomRightCorner)
    /// true = border (sand), false = inner (water)
    ///
    /// Bit order from input: TLC, TE, TRC, LE, RE, BLC, BE, BRC
    /// Derived from RPG Maker MZ floor autotile shape diagram.
    /// </summary>
    private static readonly (bool TLC, bool TE, bool TRC, bool LE, bool RE, bool BLC, bool BE, bool BRC)[] FloorAutotileLookup =
    {
        // Row 0 (offsets 0-7): 00000000, 10000000, 00100000, 10100000, 00000001, 10000001, 00100001, 10100001
        (false, false, false, false, false, false, false, false), // 0:  00000000
        (true,  false, false, false, false, false, false, false), // 1:  10000000
        (false, false, true,  false, false, false, false, false), // 2:  00100000
        (true,  false, true,  false, false, false, false, false), // 3:  10100000
        (false, false, false, false, false, false, false, true),  // 4:  00000001
        (true,  false, false, false, false, false, false, true),  // 5:  10000001
        (false, false, true,  false, false, false, false, true),  // 6:  00100001
        (true,  false, true,  false, false, false, false, true),  // 7:  10100001

        // Row 1 (offsets 8-15): 00000100, 10000100, 00100100, 10100100, 00000101, 10000101, 00100101, 10100101
        (false, false, false, false, false, true,  false, false), // 8:  00000100
        (true,  false, false, false, false, true,  false, false), // 9:  10000100
        (false, false, true,  false, false, true,  false, false), // 10: 00100100
        (true,  false, true,  false, false, true,  false, false), // 11: 10100100
        (false, false, false, false, false, true,  false, true),  // 12: 00000101
        (true,  false, false, false, false, true,  false, true),  // 13: 10000101
        (false, false, true,  false, false, true,  false, true),  // 14: 00100101
        (true,  false, true,  false, false, true,  false, true),  // 15: 10100101

        // Row 2 (offsets 16-23): 10010100, 10110100, 10010101, 10110101, 11100000, 11100001, 11100100, 11100101
        (true,  false, false, true,  false, true,  false, false), // 16: 10010100
        (true,  false, true,  true,  false, true,  false, false), // 17: 10110100
        (true,  false, false, true,  false, true,  false, true),  // 18: 10010101
        (true,  false, true,  true,  false, true,  false, true),  // 19: 10110101
        (true,  true,  true,  false, false, false, false, false), // 20: 11100000
        (true,  true,  true,  false, false, false, false, true),  // 21: 11100001
        (true,  true,  true,  false, false, true,  false, false), // 22: 11100100
        (true,  true,  true,  false, false, true,  false, true),  // 23: 11100101

        // Row 3 (offsets 24-31): 00101001, 00101101, 10101001, 10101101, 00000111, 10000111, 00100111, 10100111
        (false, false, true,  false, true,  false, false, true),  // 24: 00101001
        (false, false, true,  false, true,  true,  false, true),  // 25: 00101101
        (true,  false, true,  false, true,  false, false, true),  // 26: 10101001
        (true,  false, true,  false, true,  true,  false, true),  // 27: 10101101
        (false, false, false, false, false, true,  true,  true),  // 28: 00000111
        (true,  false, false, false, false, true,  true,  true),  // 29: 10000111
        (false, false, true,  false, false, true,  true,  true),  // 30: 00100111
        (true,  false, true,  false, false, true,  true,  true),  // 31: 10100111

        // Row 4 (offsets 32-39): 10111101, 11100111, 11110100, 11110101, 11101001, 11101101, 00101111, 10101111
        (true,  false, true,  true,  true,  true,  false, true),  // 32: 10111101
        (true,  true,  true,  false, false, true,  true,  true),  // 33: 11100111
        (true,  true,  true,  true,  false, true,  false, false), // 34: 11110100
        (true,  true,  true,  true,  false, true,  false, true),  // 35: 11110101
        (true,  true,  true,  false, true,  false, false, true),  // 36: 11101001
        (true,  true,  true,  false, true,  true,  false, true),  // 37: 11101101
        (false, false, true,  false, true,  true,  true,  true),  // 38: 00101111
        (true,  false, true,  false, true,  true,  true,  true),  // 39: 10101111

        // Row 5 (offsets 40-47): 10010111, 10110111, 11111101, 11110111, 10111111, 11101111, 11111111, 11111111
        (true,  false, false, true,  false, true,  true,  true),  // 40: 10010111
        (true,  false, true,  true,  false, true,  true,  true),  // 41: 10110111
        (true,  true,  true,  true,  true,  true,  false, true),  // 42: 11111101
        (true,  true,  true,  true,  false, true,  true,  true),  // 43: 11110111
        (true,  false, true,  true,  true,  true,  true,  true),  // 44: 10111111
        (true,  true,  true,  false, true,  true,  true,  true),  // 45: 11101111
        (true,  true,  true,  true,  true,  true,  true,  true),  // 46: 11111111
        (true,  true,  true,  true,  true,  true,  true,  true),  // 47: 11111111
    };

    /// <summary>
    /// Calculates floor autotile from offset (0-47).
    /// </summary>
    private static FloorAutotile CalculateFloorAutotile(int offset)
    {
        if (offset < 0 || offset > FloorMaxOffset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset,
                $"Floor autotile offset must be 0-{FloorMaxOffset}");
        }

        var lookup = FloorAutotileLookup[offset];
        return new FloorAutotile(
            lookup.TLC, lookup.TRC, lookup.BLC, lookup.BRC,
            lookup.TE, lookup.RE, lookup.BE, lookup.LE
        );
    }

    /// <summary>
    /// Wall autotile lookup table. Each entry is a tuple of:
    /// (LeftEdge, TopEdge, RightEdge, BottomEdge)
    /// true = border, false = continues
    ///
    /// Bit order from input: LE, UE, RE, BE
    /// Derived from RPG Maker MZ wall autotile shape diagram.
    /// </summary>
    private static readonly (bool LE, bool TE, bool RE, bool BE)[] WallAutotileLookup =
    {
        // Row 0 (offsets 0-3): 0000, 1000, 0100, 1100
        (false, false, false, false), // 0:  0000
        (true,  false, false, false), // 1:  1000
        (false, true,  false, false), // 2:  0100
        (true,  true,  false, false), // 3:  1100

        // Row 1 (offsets 4-7): 0010, 1010, 0110, 1110
        (false, false, true,  false), // 4:  0010
        (true,  false, true,  false), // 5:  1010
        (false, true,  true,  false), // 6:  0110
        (true,  true,  true,  false), // 7:  1110

        // Row 2 (offsets 8-11): 0001, 1001, 0101, 1101
        (false, false, false, true),  // 8:  0001
        (true,  false, false, true),  // 9:  1001
        (false, true,  false, true),  // 10: 0101
        (true,  true,  false, true),  // 11: 1101

        // Row 3 (offsets 12-15): 0011, 1011, 0111, 1111
        (false, false, true,  true),  // 12: 0011
        (true,  false, true,  true),  // 13: 1011
        (false, true,  true,  true),  // 14: 0111
        (true,  true,  true,  true),  // 15: 1111
    };

    /// <summary>
    /// Calculates wall autotile from offset (0-47).
    /// RPG Maker uses 48 IDs per wall autotile. Offsets 0-15 are the 16 unique variants,
    /// offsets 16-47 repeat the pattern (offset % 16 gives the variant).
    /// </summary>
    private static WallAutotile CalculateWallAutotile(int offset)
    {
        if (offset < 0 || offset > WallMaxOffset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset,
                $"Wall autotile offset must be 0-{WallMaxOffset}");
        }

        // Map to 0-15 range (the 16 unique variants)
        int mappedOffset = offset % 16;
        var lookup = WallAutotileLookup[mappedOffset];
        return new WallAutotile(lookup.TE, lookup.RE, lookup.BE, lookup.LE);
    }

    /// <summary>
    /// Waterfall autotile lookup table. Each entry is a tuple of:
    /// (LeftEdge, RightEdge)
    /// true = border, false = continues
    ///
    /// Bit order from input: LE, RE
    /// Derived from RPG Maker MZ waterfall autotile shape diagram.
    /// </summary>
    private static readonly (bool LE, bool RE)[] WaterfallAutotileLookup =
    {
        (false, false), // 0: 00
        (true,  false), // 1: 10
        (false, true),  // 2: 01
        (true,  true),  // 3: 11
    };

    /// <summary>
    /// Calculates waterfall autotile from offset (0-3).
    /// </summary>
    private static WaterfallAutotile CalculateWaterfallAutotile(int offset)
    {
        if (offset < 0 || offset > WaterfallMaxOffset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset,
                $"Waterfall autotile offset must be 0-{WaterfallMaxOffset}");
        }

        var lookup = WaterfallAutotileLookup[offset];
        return new WaterfallAutotile(lookup.LE, lookup.RE);
    }

    /// <summary>
    /// Gets the maximum valid offset for an autotile type
    /// </summary>
    public static int GetMaxOffset(AutotileType autotileType)
    {
        return autotileType switch
        {
            AutotileType.Floor => FloorMaxOffset,
            AutotileType.Wall => WallMaxOffset,
            AutotileType.Waterfall => WaterfallMaxOffset,
            _ => throw new ArgumentOutOfRangeException(nameof(autotileType), autotileType, "Unknown autotile type")
        };
    }

    /// <summary>
    /// Validates that an offset is valid for the given autotile type
    /// </summary>
    public static bool IsValidOffset(int offset, AutotileType autotileType)
    {
        int maxOffset = GetMaxOffset(autotileType);
        return offset >= 0 && offset <= maxOffset;
    }
}
