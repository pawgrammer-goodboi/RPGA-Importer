using System.Security.Cryptography;
using System.Text;
using RPGA_Import.Input.Windows;

namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// Base class for all window elements in the universal format.
/// </summary>
public abstract class UniversalWindowElement
{
    /// <summary>Element name for identification.</summary>
    public required string Name { get; init; }

    /// <summary>Unique identifier for this element.</summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Generates a deterministic GUID from a string key.
    /// This ensures consistent IDs across runs for the same element.
    /// </summary>
    public static Guid GenerateDeterministicGuid(string key)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(key));
        return new Guid(hash);
    }

    /// <summary>X position relative to parent (0.0 - 1.0).</summary>
    public float RelativeX { get; set; }

    /// <summary>Y position relative to parent (0.0 - 1.0).</summary>
    public float RelativeY { get; set; }

    /// <summary>Width relative to parent (0.0 - 1.0).</summary>
    public float RelativeWidth { get; set; }

    /// <summary>Height relative to parent (0.0 - 1.0).</summary>
    public float RelativeHeight { get; set; }

    /// <summary>Fixed pixel width (0 = use relative).</summary>
    public int PixelWidth { get; set; }

    /// <summary>Fixed pixel height (0 = use relative).</summary>
    public int PixelHeight { get; set; }

    /// <summary>Whether this element is visible.</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Margin around the element.</summary>
    public ElementMargin Margin { get; set; } = new();
}

/// <summary>
/// Margin definition for window elements.
/// </summary>
public class ElementMargin
{
    public float Top { get; set; }
    public float Bottom { get; set; }
    public float Left { get; set; }
    public float Right { get; set; }
}
