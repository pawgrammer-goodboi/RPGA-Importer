using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;

namespace RPGA_Import.UniversalModels;

/// <summary>
/// Basic tile type containing a single image for a single tile
/// </summary>
public class BasicTileType : AbstractTileType
{
    /// <summary>
    /// The image for this tile (48x48 pixels for a single tile)
    /// </summary>
    public Image<Rgba32> Image { get; set; }

    public BasicTileType(Image<Rgba32> image, TileFlags? flags = null)
        : base(flags)
    {
        Image = image;
    }
}
