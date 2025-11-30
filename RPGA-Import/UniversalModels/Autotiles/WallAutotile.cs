namespace RPGA_Import.UniversalModels.Autotiles;

/// <summary>
/// Autotile data for wall tiles with 16 variants.
/// Has 4 booleans: 4 edges (no corners).
/// Used by A4 wall tiles.
///
/// A "true" value means that edge is the border.
/// A "false" value means that edge continues (no border).
/// </summary>
public class WallAutotile : IAutotile
{
    public AutotileType Type => AutotileType.Wall;

    // Edge booleans
    public bool TopEdge { get; set; }
    public bool RightEdge { get; set; }
    public bool BottomEdge { get; set; }
    public bool LeftEdge { get; set; }

    public WallAutotile()
    {
    }

    public WallAutotile(bool topEdge, bool rightEdge, bool bottomEdge, bool leftEdge)
    {
        TopEdge = topEdge;
        RightEdge = rightEdge;
        BottomEdge = bottomEdge;
        LeftEdge = leftEdge;
    }

    /// <summary>
    /// Creates a wall autotile with all borders (all true)
    /// </summary>
    public static WallAutotile AllBorders() => new WallAutotile(true, true, true, true);

    /// <summary>
    /// Creates a wall autotile with no borders (all false)
    /// </summary>
    public static WallAutotile NoBorders() => new WallAutotile(false, false, false, false);

    public IAutotile Clone() => new WallAutotile(TopEdge, RightEdge, BottomEdge, LeftEdge);

    public override string ToString()
    {
        return $"WallAutotile(T:{B(TopEdge)} R:{B(RightEdge)} B:{B(BottomEdge)} L:{B(LeftEdge)})";
    }

    private static string B(bool value) => value ? "1" : "0";
}
