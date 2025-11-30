namespace RPGA_Import.UniversalModels.Autotiles;

/// <summary>
/// Autotile data for floor/ground tiles with 48 variants.
/// Has 8 booleans: 4 corners and 4 edges.
/// Used by A1 water and A2 ground tiles.
///
/// A "true" value means that edge/corner is the border (e.g., grass edge of lake).
/// A "false" value means that edge/corner is the inner tile (e.g., water).
/// </summary>
public class FloorAutotile : IAutotile
{
    public AutotileType Type => AutotileType.Floor;

    // Corner booleans
    public bool TopLeftCorner { get; set; }
    public bool TopRightCorner { get; set; }
    public bool BottomLeftCorner { get; set; }
    public bool BottomRightCorner { get; set; }

    // Edge booleans
    public bool TopEdge { get; set; }
    public bool RightEdge { get; set; }
    public bool BottomEdge { get; set; }
    public bool LeftEdge { get; set; }

    public FloorAutotile()
    {
    }

    public FloorAutotile(
        bool topLeftCorner, bool topRightCorner, bool bottomLeftCorner, bool bottomRightCorner,
        bool topEdge, bool rightEdge, bool bottomEdge, bool leftEdge)
    {
        TopLeftCorner = topLeftCorner;
        TopRightCorner = topRightCorner;
        BottomLeftCorner = bottomLeftCorner;
        BottomRightCorner = bottomRightCorner;
        TopEdge = topEdge;
        RightEdge = rightEdge;
        BottomEdge = bottomEdge;
        LeftEdge = leftEdge;
    }

    /// <summary>
    /// Creates a floor autotile with all borders (all true)
    /// </summary>
    public static FloorAutotile AllBorders() => new FloorAutotile(
        true, true, true, true,
        true, true, true, true
    );

    /// <summary>
    /// Creates a floor autotile with no borders (all false - inner tile)
    /// </summary>
    public static FloorAutotile NoBorders() => new FloorAutotile(
        false, false, false, false,
        false, false, false, false
    );

    public IAutotile Clone() => new FloorAutotile(
        TopLeftCorner, TopRightCorner, BottomLeftCorner, BottomRightCorner,
        TopEdge, RightEdge, BottomEdge, LeftEdge
    );

    public override string ToString()
    {
        var corners = $"Corners[TL:{B(TopLeftCorner)} TR:{B(TopRightCorner)} BL:{B(BottomLeftCorner)} BR:{B(BottomRightCorner)}]";
        var edges = $"Edges[T:{B(TopEdge)} R:{B(RightEdge)} B:{B(BottomEdge)} L:{B(LeftEdge)}]";
        return $"FloorAutotile({corners} {edges})";
    }

    private static string B(bool value) => value ? "1" : "0";
}
