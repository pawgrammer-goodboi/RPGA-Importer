namespace RPGA_Import.UniversalModels.Entities;

/// <summary>
/// Represents an entity in universal intermediate format.
/// Bridges RPG Maker events to RPGA entities.
/// </summary>
public class UniversalEntity
{
    /// <summary>
    /// Internal unique identifier for this entity
    /// </summary>
    public Guid EntityId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The source event ID from RPG Maker (preserved for reference in other events)
    /// </summary>
    public int SourceEventId { get; set; }

    /// <summary>
    /// Entity name
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// X position on the map (tile coordinates)
    /// </summary>
    public int X { get; set; }

    /// <summary>
    /// Y position on the map (tile coordinates)
    /// </summary>
    public int Y { get; set; }

    /// <summary>
    /// Note/comment field from RPG Maker
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Entity scripts (one per RPG Maker event page)
    /// </summary>
    public List<UniversalEntityScript> Scripts { get; set; } = new();
}
