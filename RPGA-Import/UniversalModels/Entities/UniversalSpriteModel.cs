namespace RPGA_Import.UniversalModels.Entities;

/// <summary>
/// Cardinal direction for character sprites.
/// Values match RMMZ direction codes.
/// </summary>
public enum SpriteDirection
{
    Down = 2,
    Left = 4,
    Right = 6,
    Up = 8
}

/// <summary>
/// Base class for universal sprite models used by events/entities.
/// </summary>
public abstract class UniversalSpriteModel
{
    /// <summary>
    /// The path to the spritesheet file (relative to Content folder).
    /// </summary>
    public string SpritesheetPath { get; set; } = "";
}

/// <summary>
/// Sprite model for tile-based sprites.
/// Used when an event uses a tileset tile as its appearance.
/// </summary>
public class UniversalTileSpriteModel : UniversalSpriteModel
{
    /// <summary>
    /// X position in pixels within the tileset spritesheet.
    /// </summary>
    public int PixelX { get; set; }

    /// <summary>
    /// Y position in pixels within the tileset spritesheet.
    /// </summary>
    public int PixelY { get; set; }
}

/// <summary>
/// Sprite model for doodad/object sprites.
/// Used when an event uses a character sprite with ! prefix (object character).
/// Doodads don't have directional facing.
/// </summary>
public class UniversalDoodadSpriteModel : UniversalSpriteModel
{
    /// <summary>
    /// Index of the sprite within the spritesheet (0-7 for regular sheets).
    /// </summary>
    public int SpriteIndex { get; set; }

    /// <summary>
    /// Current animation frame index (0-2 typically).
    /// </summary>
    public int AnimationFrameIndex { get; set; }

    /// <summary>
    /// Whether this is a big sprite ($ prefix in original filename).
    /// Big sprites take up the entire spritesheet instead of being one of 8.
    /// </summary>
    public bool IsBig { get; set; }
}

/// <summary>
/// Sprite model for character sprites.
/// Used when an event uses a character sprite without ! prefix.
/// Characters have directional facing.
/// </summary>
public class UniversalCharacterSpriteModel : UniversalSpriteModel
{
    /// <summary>
    /// Index of the sprite within the spritesheet (0-7 for regular sheets).
    /// </summary>
    public int SpriteIndex { get; set; }

    /// <summary>
    /// Current animation frame index (0-2 typically).
    /// </summary>
    public int AnimationFrameIndex { get; set; }

    /// <summary>
    /// Direction the character is facing.
    /// </summary>
    public SpriteDirection Direction { get; set; } = SpriteDirection.Down;

    /// <summary>
    /// Whether this is a big sprite ($ prefix in original filename).
    /// Big sprites take up the entire spritesheet instead of being one of 8.
    /// </summary>
    public bool IsBig { get; set; }
}

/// <summary>
/// Factory for creating universal sprite models from RMMZ event image data.
/// </summary>
public static class UniversalSpriteModelFactory
{
    /// <summary>
    /// Creates the appropriate sprite model from RMMZ event image properties.
    /// </summary>
    /// <param name="tileId">RMMZ tile ID (non-zero means tile sprite)</param>
    /// <param name="characterName">Character spritesheet name (without extension)</param>
    /// <param name="characterIndex">Index of character in spritesheet</param>
    /// <param name="direction">RMMZ direction code (2=down, 4=left, 6=right, 8=up)</param>
    /// <param name="pattern">Animation frame index</param>
    /// <param name="characterResults">Character processing results for path lookup</param>
    /// <param name="getTileLocation">Function to get tile pixel location from tile ID</param>
    /// <returns>The appropriate sprite model, or null if no valid sprite</returns>
    public static UniversalSpriteModel? Create(
        int tileId,
        string? characterName,
        int characterIndex,
        int direction,
        int pattern,
        Processors.CharacterProcessingResult? characterResults,
        Func<int, (int pixelX, int pixelY, string spritesheetPath)?> getTileLocation)
    {
        // If tileId is non-zero, this is a tile sprite
        if (tileId != 0)
        {
            var tileLocation = getTileLocation(tileId);
            if (tileLocation == null)
                return null;

            return new UniversalTileSpriteModel
            {
                PixelX = tileLocation.Value.pixelX,
                PixelY = tileLocation.Value.pixelY,
                SpritesheetPath = tileLocation.Value.spritesheetPath
            };
        }

        // If no character name, no sprite
        if (string.IsNullOrEmpty(characterName))
            return null;

        // Check for prefixes
        bool isObject = characterName.Contains('!');
        bool isBig = characterName.Contains('$');

        // Get the output path for this character
        string? spritesheetPath = characterResults?.GetCharacterPath(characterName);
        if (string.IsNullOrEmpty(spritesheetPath))
            return null;

        if (isObject)
        {
            // Doodad sprite (no direction)
            return new UniversalDoodadSpriteModel
            {
                SpritesheetPath = spritesheetPath,
                SpriteIndex = characterIndex,
                AnimationFrameIndex = pattern,
                IsBig = isBig
            };
        }
        else
        {
            // Character sprite (with direction)
            return new UniversalCharacterSpriteModel
            {
                SpritesheetPath = spritesheetPath,
                SpriteIndex = characterIndex,
                AnimationFrameIndex = pattern,
                Direction = ConvertDirection(direction),
                IsBig = isBig
            };
        }
    }

    /// <summary>
    /// Converts RMMZ direction code to SpriteDirection enum.
    /// </summary>
    private static SpriteDirection ConvertDirection(int rmmzDirection)
    {
        return rmmzDirection switch
        {
            2 => SpriteDirection.Down,
            4 => SpriteDirection.Left,
            6 => SpriteDirection.Right,
            8 => SpriteDirection.Up,
            _ => SpriteDirection.Down // Default to down
        };
    }
}
