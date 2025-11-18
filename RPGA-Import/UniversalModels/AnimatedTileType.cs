using RPGA_Import.Input;

namespace RPGA_Import.UniversalModels;

/// <summary>
/// Type of animation for an animated tile
/// </summary>
public enum AnimationType
{
    Basic,
    Terraforming,
    Structural
}

/// <summary>
/// Animated tile type containing a list of frames
/// Each frame is a tile type (BasicTileType, TerraformingTileType, or StructuralTileType)
/// </summary>
public class AnimatedTileType : AbstractTileType
{
    /// <summary>
    /// List of frames for the animation
    /// Each frame is a tile type
    /// </summary>
    public List<AbstractTileType> Frames { get; set; }

    /// <summary>
    /// The type of animation (basic, terraforming, or structural)
    /// </summary>
    public AnimationType AnimationType { get; set; }

    public AnimatedTileType(
        List<AbstractTileType> frames,
        AnimationType animationType,
        TileFlags? flags = null)
        : base(flags)
    {
        Frames = frames;
        AnimationType = animationType;
    }

    /// <summary>
    /// Get the number of frames in the animation
    /// </summary>
    public int FrameCount => Frames.Count;
}
