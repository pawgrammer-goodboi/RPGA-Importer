using RPGA_Import.UniversalModels.Maps;

namespace RPGA_Import.Output.Maps;

/// <summary>
/// Maps UniversalShadow configurations to RPGA shadow tilesheet corner coordinates.
/// The shadow tilesheet has different sprites for each shadow corner combination.
/// </summary>
public static class ShadowCornerMapper
{
    /// <summary>
    /// Represents the corner coordinates for a shadow sprite in the shadow tilesheet.
    /// Each shadow tile is made up of 4 corners (24x24 pixels each).
    /// </summary>
    public class ShadowCorners
    {
        /// <summary>X coordinate of northwest corner in 24px units</summary>
        public int NorthwestX { get; init; }
        /// <summary>Y coordinate of northwest corner in 24px units</summary>
        public int NorthwestY { get; init; }
        /// <summary>X coordinate of northeast corner in 24px units</summary>
        public int NortheastX { get; init; }
        /// <summary>Y coordinate of northeast corner in 24px units</summary>
        public int NortheastY { get; init; }
        /// <summary>X coordinate of southwest corner in 24px units</summary>
        public int SouthwestX { get; init; }
        /// <summary>Y coordinate of southwest corner in 24px units</summary>
        public int SouthwestY { get; init; }
        /// <summary>X coordinate of southeast corner in 24px units</summary>
        public int SoutheastX { get; init; }
        /// <summary>Y coordinate of southeast corner in 24px units</summary>
        public int SoutheastY { get; init; }

        /// <summary>
        /// Converts to RPGA Data array format (13 elements).
        /// Format: NW_X, NW_Y, NE_X, NE_Y, SW_X, SW_Y, SE_X, SE_Y, Source0, Source1, Source2, Source3, Region
        /// Shadow tiles use source index 12 for all corners (shadow tileset slot).
        /// </summary>
        public int[] ToDataArray()
        {
            return new[]
            {
                NorthwestX, NorthwestY,
                NortheastX, NortheastY,
                SouthwestX, SouthwestY,
                SoutheastX, SoutheastY,
                12, 12, 12, 12, 0 // Shadow source indices (12=shadow slot) and region (0)
            };
        }
    }

    /// <summary>
    /// Shadow configuration lookup table.
    /// Key matches RPG Maker bit format: bit 0=LL, bit 1=LR, bit 2=UL, bit 3=UR
    /// </summary>
    private static readonly Dictionary<int, ShadowCorners> ShadowLookup = new()
    {
        // No shadow (0b0000 = 0) - not in list, return null

        // LL only (0b0001 = 1)
        [1] = new ShadowCorners
        {
            NorthwestX = 2, NorthwestY = 18,
            NortheastX = 3, NortheastY = 18,
            SouthwestX = 2, SouthwestY = 19,
            SoutheastX = 3, SoutheastY = 19
        },

        // LR only (0b0010 = 2)
        [2] = new ShadowCorners
        {
            NorthwestX = 0, NorthwestY = 14,
            NortheastX = 1, NortheastY = 14,
            SouthwestX = 0, SouthwestY = 15,
            SoutheastX = 1, SoutheastY = 15
        },

        // LL,LR (0b0011 = 3)
        [3] = new ShadowCorners
        {
            NorthwestX = 4, NorthwestY = 12,
            NortheastX = 5, NortheastY = 12,
            SouthwestX = 4, SouthwestY = 13,
            SoutheastX = 5, SoutheastY = 13
        },

        // UL only (0b0100 = 4)
        [4] = new ShadowCorners
        {
            NorthwestX = 2, NorthwestY = 16,
            NortheastX = 3, NortheastY = 16,
            SouthwestX = 2, SouthwestY = 17,
            SoutheastX = 3, SoutheastY = 17
        },

        // UL,LL (0b0101 = 5)
        [5] = new ShadowCorners
        {
            NorthwestX = 6, NorthwestY = 6,
            NortheastX = 7, NortheastY = 6,
            SouthwestX = 6, SouthwestY = 7,
            SoutheastX = 7, SoutheastY = 7
        },

        // UL,LR (diagonal: 0b0110 = 6)
        [6] = new ShadowCorners
        {
            NorthwestX = 0, NorthwestY = 22,
            NortheastX = 1, NortheastY = 22,
            SouthwestX = 0, SouthwestY = 23,
            SoutheastX = 1, SoutheastY = 23
        },

        // UL,LL,LR (0b0111 = 7)
        [7] = new ShadowCorners
        {
            NorthwestX = 14, NorthwestY = 0,
            NortheastX = 15, NortheastY = 0,
            SouthwestX = 14, SouthwestY = 1,
            SoutheastX = 15, SoutheastY = 1
        },

        // UR only (0b1000 = 8)
        [8] = new ShadowCorners
        {
            NorthwestX = 0, NorthwestY = 20,
            NortheastX = 1, NortheastY = 20,
            SouthwestX = 0, SouthwestY = 21,
            SoutheastX = 1, SoutheastY = 21
        },

        // UR,LL (diagonal: 0b1001 = 9)
        [9] = new ShadowCorners
        {
            NorthwestX = 2, NorthwestY = 22,
            NortheastX = 3, NortheastY = 22,
            SouthwestX = 2, SouthwestY = 23,
            SoutheastX = 3, SoutheastY = 23
        },

        // UR,LR (0b1010 = 10)
        [10] = new ShadowCorners
        {
            NorthwestX = 4, NorthwestY = 8,
            NortheastX = 5, NortheastY = 8,
            SouthwestX = 4, SouthwestY = 9,
            SoutheastX = 5, SoutheastY = 9
        },

        // UR,LL,LR (0b1011 = 11)
        [11] = new ShadowCorners
        {
            NorthwestX = 12, NorthwestY = 0,
            NortheastX = 13, NortheastY = 0,
            SouthwestX = 12, SouthwestY = 1,
            SoutheastX = 13, SoutheastY = 1
        },

        // UL,UR (0b1100 = 12)
        [12] = new ShadowCorners
        {
            NorthwestX = 6, NorthwestY = 10,
            NortheastX = 7, NortheastY = 10,
            SouthwestX = 6, SouthwestY = 11,
            SoutheastX = 7, SoutheastY = 11
        },

        // UL,UR,LL (0b1101 = 13)
        [13] = new ShadowCorners
        {
            NorthwestX = 14, NorthwestY = 2,
            NortheastX = 15, NortheastY = 2,
            SouthwestX = 14, SouthwestY = 3,
            SoutheastX = 15, SoutheastY = 3
        },

        // UL,UR,LR (0b1110 = 14)
        [14] = new ShadowCorners
        {
            NorthwestX = 12, NorthwestY = 2,
            NortheastX = 13, NortheastY = 2,
            SouthwestX = 12, SouthwestY = 3,
            SoutheastX = 13, SoutheastY = 3
        },

        // UL,UR,LL,LR (all corners: 0b1111 = 15)
        [15] = new ShadowCorners
        {
            NorthwestX = 36, NorthwestY = 2,
            NortheastX = 37, NortheastY = 2,
            SouthwestX = 36, SouthwestY = 3,
            SoutheastX = 37, SoutheastY = 3
        }
    };

    /// <summary>
    /// Maps a UniversalShadow to its tilesheet corner coordinates.
    /// </summary>
    /// <param name="shadow">The shadow configuration</param>
    /// <returns>The corner coordinates, or null if no shadow</returns>
    public static ShadowCorners? MapShadowCorners(UniversalShadow shadow)
    {
        if (!shadow.HasAnyShadow)
            return null;

        int key = GetShadowKey(shadow);
        return ShadowLookup.TryGetValue(key, out var corners) ? corners : null;
    }

    /// <summary>
    /// Maps shadow bitflags directly to tilesheet corner coordinates.
    /// </summary>
    /// <param name="shadowBits">The shadow bitflags (LL=bit0, LR=bit1, UL=bit2, UR=bit3)</param>
    /// <returns>The corner coordinates, or null if no shadow</returns>
    public static ShadowCorners? MapShadowCorners(int shadowBits)
    {
        if (shadowBits == 0)
            return null;

        // RPG Maker bit format: bit 0=LL, bit 1=LR, bit 2=UL, bit 3=UR
        int key = shadowBits & 0xF;
        return ShadowLookup.TryGetValue(key, out var corners) ? corners : null;
    }

    /// <summary>
    /// Gets the lookup key for a shadow configuration.
    /// Key matches RPG Maker bit format: bit 0=LL, bit 1=LR, bit 2=UL, bit 3=UR
    /// </summary>
    private static int GetShadowKey(UniversalShadow shadow)
    {
        int key = 0;
        if (shadow.LowerLeft) key |= 0x1;
        if (shadow.LowerRight) key |= 0x2;
        if (shadow.UpperLeft) key |= 0x4;
        if (shadow.UpperRight) key |= 0x8;
        return key;
    }
}
