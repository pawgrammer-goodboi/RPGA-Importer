namespace RPGA_Import.UniversalModels.Autotiles;

/// <summary>
/// Autotile data for waterfall tiles with 4 variants.
/// Has 2 booleans: left and right edges.
/// Used by A1 waterfall tiles.
///
/// A "true" value means that edge is the border (edge of waterfall).
/// A "false" value means that edge continues (waterfall continues).
/// </summary>
public class WaterfallAutotile : IAutotile
{
    public AutotileType Type => AutotileType.Waterfall;

    // Edge booleans (only left and right for waterfalls)
    public bool LeftEdge { get; set; }
    public bool RightEdge { get; set; }

    public WaterfallAutotile()
    {
    }

    public WaterfallAutotile(bool leftEdge, bool rightEdge)
    {
        LeftEdge = leftEdge;
        RightEdge = rightEdge;
    }

    /// <summary>
    /// Creates a waterfall autotile with all borders (both edges are borders)
    /// </summary>
    public static WaterfallAutotile AllBorders() => new WaterfallAutotile(true, true);

    /// <summary>
    /// Creates a waterfall autotile with no borders (waterfall continues on both sides)
    /// </summary>
    public static WaterfallAutotile NoBorders() => new WaterfallAutotile(false, false);

    public IAutotile Clone() => new WaterfallAutotile(LeftEdge, RightEdge);

    public override string ToString()
    {
        return $"WaterfallAutotile(L:{B(LeftEdge)} R:{B(RightEdge)})";
    }

    private static string B(bool value) => value ? "1" : "0";
}
