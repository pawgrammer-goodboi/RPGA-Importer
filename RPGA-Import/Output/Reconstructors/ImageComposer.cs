using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace RPGA_Import.Output.Reconstructors;

/// <summary>
/// Utility class for common image composition operations.
/// Reduces duplication of ImageSharp boilerplate across reconstructors.
/// </summary>
public static class ImageComposer
{
    /// <summary>
    /// Creates a new image and draws multiple images onto it at specified positions.
    /// </summary>
    /// <param name="width">Output image width</param>
    /// <param name="height">Output image height</param>
    /// <param name="layers">Images to draw with their positions</param>
    /// <returns>Composite image</returns>
    public static Image<Rgba32> Compose(int width, int height, params (Image<Rgba32> Image, int X, int Y)[] layers)
    {
        var output = new Image<Rgba32>(width, height);
        output.Mutate(ctx =>
        {
            foreach (var (image, x, y) in layers)
            {
                ctx.DrawImage(image, new Point(x, y), 1f);
            }
        });
        return output;
    }

    /// <summary>
    /// Draws an image onto an existing image at the specified position.
    /// </summary>
    public static void DrawOnto(Image<Rgba32> target, Image<Rgba32> source, int x, int y)
    {
        target.Mutate(ctx => ctx.DrawImage(source, new Point(x, y), 1f));
    }

    /// <summary>
    /// Crops a region from an image.
    /// </summary>
    public static Image<Rgba32> CropRegion(Image<Rgba32> source, int x, int y, int width, int height)
    {
        return source.Clone(ctx => ctx.Crop(new Rectangle(x, y, width, height)));
    }

    /// <summary>
    /// Stacks images vertically.
    /// </summary>
    /// <param name="images">Images to stack (must have same width)</param>
    /// <returns>Vertically stacked image</returns>
    public static Image<Rgba32> StackVertically(IReadOnlyList<Image<Rgba32>> images)
    {
        if (images.Count == 0)
            throw new ArgumentException("No images to stack", nameof(images));

        int width = images[0].Width;
        int totalHeight = images.Sum(img => img.Height);

        var output = new Image<Rgba32>(width, totalHeight);
        int y = 0;

        output.Mutate(ctx =>
        {
            foreach (var image in images)
            {
                ctx.DrawImage(image, new Point(0, y), 1f);
                y += image.Height;
            }
        });

        return output;
    }
}
