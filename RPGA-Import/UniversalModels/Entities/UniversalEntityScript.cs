using RPGA_Import.Input.Maps;
using RPGA_Import.UniversalModels.Commands;

namespace RPGA_Import.UniversalModels.Entities;

/// <summary>
/// Types of interaction triggers for entity scripts.
/// </summary>
public enum InteractionTriggerType
{
    /// <summary>
    /// Triggered when the player presses the action button while colliding with the entity.
    /// </summary>
    PlayerKeyInteraction
}

/// <summary>
/// Represents an entity script in universal intermediate format.
/// Each script corresponds to one RPG Maker event page.
/// </summary>
public class UniversalEntityScript
{
    /// <summary>
    /// The page index (0-based) from the source event
    /// </summary>
    public int PageIndex { get; set; }

    /// <summary>
    /// Source page data - will be processed when implementing page processing.
    /// Contains conditions, commands, image settings, movement settings, etc.
    /// </summary>
    public RpgMakerEventPage? SourcePage { get; set; }

    /// <summary>
    /// The sprite model for this script's appearance.
    /// Created from the event page's image settings.
    /// </summary>
    public UniversalSpriteModel? SpriteModel { get; set; }

    /// <summary>
    /// The type of interaction that triggers this script.
    /// </summary>
    public InteractionTriggerType InteractionTrigger { get; set; } = InteractionTriggerType.PlayerKeyInteraction;

    /// <summary>
    /// The list of universal commands for this script.
    /// Parsed from the source page's command list.
    /// </summary>
    public List<UniversalCommand> Commands { get; set; } = new();
}
