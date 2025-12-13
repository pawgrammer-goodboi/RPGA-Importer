namespace RPGA_Import.UniversalModels.Maps;

/// <summary>
/// Represents shadow data for a single tile position in universal format.
/// Each corner can independently have a shadow.
/// </summary>
public class UniversalShadow
{
    /// <summary>
    /// Whether the upper-left corner has a shadow
    /// </summary>
    public bool UpperLeft { get; set; }

    /// <summary>
    /// Whether the upper-right corner has a shadow
    /// </summary>
    public bool UpperRight { get; set; }

    /// <summary>
    /// Whether the lower-left corner has a shadow
    /// </summary>
    public bool LowerLeft { get; set; }

    /// <summary>
    /// Whether the lower-right corner has a shadow
    /// </summary>
    public bool LowerRight { get; set; }

    /// <summary>
    /// Returns true if any corner has a shadow
    /// </summary>
    public bool HasAnyShadow => UpperLeft || UpperRight || LowerLeft || LowerRight;

    /// <summary>
    /// Creates a shadow with no corners shadowed
    /// </summary>
    public UniversalShadow()
    {
    }

    /// <summary>
    /// Creates a shadow with specified corners
    /// </summary>
    public UniversalShadow(bool upperLeft, bool upperRight, bool lowerLeft, bool lowerRight)
    {
        UpperLeft = upperLeft;
        UpperRight = upperRight;
        LowerLeft = lowerLeft;
        LowerRight = lowerRight;
    }

    /// <summary>
    /// Creates a UniversalShadow from RPG Maker shadow bitflags.
    /// RPG Maker uses:
    /// - Bit 0 (0x1): Lower-left corner
    /// - Bit 1 (0x2): Lower-right corner
    /// - Bit 2 (0x4): Upper-left corner
    /// - Bit 3 (0x8): Upper-right corner
    /// </summary>
    /// <param name="shadowBits">The raw shadow bitflags from RPG Maker</param>
    /// <returns>A new UniversalShadow instance</returns>
    public static UniversalShadow FromRpgMaker(int shadowBits)
    {
        return new UniversalShadow
        {
            LowerLeft = (shadowBits & 0x1) != 0,
            LowerRight = (shadowBits & 0x2) != 0,
            UpperLeft = (shadowBits & 0x4) != 0,
            UpperRight = (shadowBits & 0x8) != 0
        };
    }

    /// <summary>
    /// Converts to RPG Maker shadow bitflags format
    /// </summary>
    public int ToRpgMakerBits()
    {
        int bits = 0;
        if (LowerLeft) bits |= 0x1;
        if (LowerRight) bits |= 0x2;
        if (UpperLeft) bits |= 0x4;
        if (UpperRight) bits |= 0x8;
        return bits;
    }

    public override string ToString()
    {
        if (!HasAnyShadow) return "Shadow(none)";

        var corners = new List<string>();
        if (UpperLeft) corners.Add("UL");
        if (UpperRight) corners.Add("UR");
        if (LowerLeft) corners.Add("LL");
        if (LowerRight) corners.Add("LR");

        return $"Shadow({string.Join(",", corners)})";
    }

    public override bool Equals(object? obj)
    {
        if (obj is UniversalShadow other)
        {
            return UpperLeft == other.UpperLeft &&
                   UpperRight == other.UpperRight &&
                   LowerLeft == other.LowerLeft &&
                   LowerRight == other.LowerRight;
        }
        return false;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(UpperLeft, UpperRight, LowerLeft, LowerRight);
    }
}
