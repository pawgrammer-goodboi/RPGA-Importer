using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Common;
using RPGA_Import.Output.Reconstructors;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Output;

/// <summary>
/// Reconstructs tilesheet images from universal tile types.
/// Delegates to specialized reconstructors based on output slot type.
///
/// This class works entirely with universal tile types and output slot configuration -
/// it has no knowledge of input formats (e.g., RPG Maker sheet types).
/// </summary>
public class UniversalTileSheetReconstructor
{
    private readonly ILogger? _logger;
    private readonly AnimatedSheetReconstructor _animatedReconstructor;
    private readonly TerraformingSheetReconstructor _terraformingReconstructor;
    private readonly StructuralSheetReconstructor _structuralReconstructor;
    private readonly BasicTilesReconstructor _basicReconstructor;

    public UniversalTileSheetReconstructor(ILogger? logger = null)
    {
        _logger = logger;
        _animatedReconstructor = new AnimatedSheetReconstructor(logger);
        _terraformingReconstructor = new TerraformingSheetReconstructor(logger);
        _structuralReconstructor = new StructuralSheetReconstructor(logger);
        _basicReconstructor = new BasicTilesReconstructor(logger);
    }

    /// <summary>
    /// Reconstruct tilesheet based on output slot type.
    /// Works entirely with universal tile types - no input format knowledge needed.
    /// </summary>
    /// <param name="tiles">Universal tiles to reconstruct</param>
    /// <param name="slotType">Output slot type determining layout</param>
    /// <param name="config">Optional slot config for customization (uses defaults if null)</param>
    /// <param name="additionalTerraformingTiles">For Terraforming slots: extra tiles to append (e.g., from animated sheet)</param>
    /// <returns>
    /// - Image: Reconstructed tilesheet image
    /// - ExtractedTerraformingTiles: For Animated slots, non-animated terraforming tiles extracted for A2 processing
    /// </returns>
    public (Image<Rgba32> Image, List<TerraformingTileType>? ExtractedTerraformingTiles) ReconstructSheet(
        List<AbstractTileType> tiles,
        OutputSlotType slotType,
        OutputSlotConfig? config = null,
        List<TerraformingTileType>? additionalTerraformingTiles = null)
    {
        switch (slotType)
        {
            case OutputSlotType.Animated:
                var (image, extracted) = _animatedReconstructor.Reconstruct(tiles);
                return (image, extracted);

            case OutputSlotType.Terraforming:
                return (_terraformingReconstructor.Reconstruct(tiles, additionalTerraformingTiles), null);

            case OutputSlotType.Structural:
                return (_structuralReconstructor.Reconstruct(tiles), null);

            case OutputSlotType.Basic:
            default:
                return (_basicReconstructor.Reconstruct(tiles, config?.TilesPerRow ?? 16), null);
        }
    }
}
