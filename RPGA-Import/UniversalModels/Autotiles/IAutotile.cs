namespace RPGA_Import.UniversalModels.Autotiles;

/// <summary>
/// Interface for autotile data representing which edges/corners are borders.
/// A "border" edge/corner means the outer/edge tile (e.g., grass at the edge of a lake).
/// A non-border means the inner tile (e.g., water in the middle of a lake).
/// </summary>
public interface IAutotile
{
    /// <summary>
    /// The type of autotile
    /// </summary>
    AutotileType Type { get; }

    /// <summary>
    /// Creates a copy of this autotile
    /// </summary>
    IAutotile Clone();
}
