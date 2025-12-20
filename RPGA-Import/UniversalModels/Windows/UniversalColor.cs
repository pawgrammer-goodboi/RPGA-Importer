namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// RGBA color representation (values from 0.0 to 1.0).
/// </summary>
public readonly struct UniversalColor
{
    public float R { get; }
    public float G { get; }
    public float B { get; }
    public float A { get; }

    public UniversalColor(float r, float g, float b, float a = 1.0f)
    {
        R = Math.Clamp(r, 0f, 1f);
        G = Math.Clamp(g, 0f, 1f);
        B = Math.Clamp(b, 0f, 1f);
        A = Math.Clamp(a, 0f, 1f);
    }

    /// <summary>White color (1,1,1,1).</summary>
    public static UniversalColor White => new(1f, 1f, 1f, 1f);

    /// <summary>Black color (0,0,0,1).</summary>
    public static UniversalColor Black => new(0f, 0f, 0f, 1f);

    /// <summary>Transparent color (0,0,0,0).</summary>
    public static UniversalColor Transparent => new(0f, 0f, 0f, 0f);

    /// <summary>
    /// Creates a color from a hex string (e.g., "#FF0000" or "FF0000").
    /// </summary>
    public static UniversalColor FromHex(string hex)
    {
        hex = hex.TrimStart('#');

        if (hex.Length == 6)
        {
            var r = Convert.ToInt32(hex[..2], 16) / 255f;
            var g = Convert.ToInt32(hex[2..4], 16) / 255f;
            var b = Convert.ToInt32(hex[4..6], 16) / 255f;
            return new UniversalColor(r, g, b);
        }
        else if (hex.Length == 8)
        {
            var r = Convert.ToInt32(hex[..2], 16) / 255f;
            var g = Convert.ToInt32(hex[2..4], 16) / 255f;
            var b = Convert.ToInt32(hex[4..6], 16) / 255f;
            var a = Convert.ToInt32(hex[6..8], 16) / 255f;
            return new UniversalColor(r, g, b, a);
        }

        return White;
    }

    /// <summary>
    /// Creates a color from byte values (0-255).
    /// </summary>
    public static UniversalColor FromBytes(byte r, byte g, byte b, byte a = 255)
    {
        return new UniversalColor(r / 255f, g / 255f, b / 255f, a / 255f);
    }

    /// <summary>
    /// Converts to comma-separated string format "R,G,B,A".
    /// </summary>
    public string ToCommaSeparated()
    {
        return $"{R},{G},{B},{A}";
    }

    /// <summary>
    /// Converts to hex string "#RRGGBB" or "#RRGGBBAA".
    /// </summary>
    public string ToHex(bool includeAlpha = false)
    {
        var r = (int)(R * 255);
        var g = (int)(G * 255);
        var b = (int)(B * 255);

        if (includeAlpha)
        {
            var a = (int)(A * 255);
            return $"#{r:X2}{g:X2}{b:X2}{a:X2}";
        }

        return $"#{r:X2}{g:X2}{b:X2}";
    }

    public override string ToString() => ToCommaSeparated();
}
