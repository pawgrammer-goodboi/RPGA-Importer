using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;

namespace RPGA_Import.UniversalModels;

/// <summary>
/// Terraforming tile type containing an image and format specification
/// </summary>
public class TerraformingTileType : AbstractTileType
{
    /// <summary>
    /// The image containing the terraforming tiles
    /// Size depends on format:
    /// - Standard: 96x144 (2x3 tiles)
    /// - RpgMakerRoof/Wall: 96x96 (2x2 tiles)
    /// - Waterfall: 96x48 (2x1 tiles)
    /// </summary>
    public Image<Rgba32> Image { get; set; }

    /// <summary>
    /// The format/layout of the terraforming tiles
    /// </summary>
    public TerraformingFormat Format { get; set; }

    public TerraformingTileType(Image<Rgba32> image, TerraformingFormat format, TileFlags? flags = null)
        : base(flags)
    {
        Image = image;
        Format = format;
    }

    /// <summary>
    /// Get a description of the tile layout based on format
    /// </summary>
    public string GetLayoutDescription()
    {
        return Format switch
        {
            TerraformingFormat.Standard => "2x3 (Outer, Inner, UL, UR, LL, LR)",
            TerraformingFormat.RpgMakerRoof => "2x2 Roof (UL, UR, LL, LR)",
            TerraformingFormat.Wall => "2x2 Wall (UL, UR, LL, LR)",
            TerraformingFormat.Waterfall => "2x1 (Left, Right)",
            _ => "Unknown"
        };
    }
}
