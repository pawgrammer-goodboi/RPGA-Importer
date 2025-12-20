namespace RPGA_Import.Common;

/// <summary>
/// Constants for map reconstruction and layer positioning.
/// </summary>
public static class MapConstants
{
    /// <summary>
    /// Base height for entity positioning and layer calculations.
    /// All entities and layers are positioned at or above this height.
    /// </summary>
    public const float BaseHeight = 1.0f;

    /// <summary>
    /// Height increment between consecutive tile layers.
    /// </summary>
    public const float LayerHeightIncrement = 0.001f;

    /// <summary>
    /// Height offset for the shadow layer above all tile layers.
    /// </summary>
    public const float ShadowLayerOffset = 0.004f;
}
