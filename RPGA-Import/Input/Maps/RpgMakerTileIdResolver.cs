using RPGA_Import.UniversalModels;
using RPGA_Import.UniversalModels.Autotiles;
using RPGA_Import.UniversalModels.Maps;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// Resolves RPG Maker tile IDs to universal tiles using the tile ID dictionary.
/// Handles autotile offset calculation and validation.
/// </summary>
public class RpgMakerTileIdResolver
{
    private readonly Dictionary<int, ResolvedTile> _tileIdDictionary;

    public RpgMakerTileIdResolver(Dictionary<int, ResolvedTile> tileIdDictionary)
    {
        _tileIdDictionary = tileIdDictionary ?? throw new ArgumentNullException(nameof(tileIdDictionary));
    }

    /// <summary>
    /// Resolves an RPG Maker tile ID to a universal tile.
    /// </summary>
    /// <param name="tileId">The RPG Maker tile ID from map data</param>
    /// <param name="region">The region tag for this tile position</param>
    /// <returns>A UniversalTile with resolved data</returns>
    /// <exception cref="InvalidOperationException">If the tile ID cannot be resolved</exception>
    public UniversalTile ResolveTileId(int tileId, int region = 0)
    {
        // Tile ID 0 is empty
        if (tileId == 0)
        {
            return new UniversalTile(null, null, 0, region);
        }

        // Check if this is an autotile
        if (RpgMakerTileIdRanges.IsAutotile(tileId))
        {
            return ResolveAutotile(tileId, region);
        }
        else
        {
            return ResolveBasicTile(tileId, region);
        }
    }

    /// <summary>
    /// Resolves an autotile (A1-A4 tiles)
    /// </summary>
    private UniversalTile ResolveAutotile(int tileId, int region)
    {
        // Get the base tile ID (lower multiple of 48)
        int baseTileId = RpgMakerTileIdRanges.GetAutotileBaseId(tileId);
        int offset = RpgMakerTileIdRanges.GetAutotileOffset(tileId);

        // Look up the base tile in the dictionary
        if (!_tileIdDictionary.TryGetValue(baseTileId, out var resolvedTile))
        {
            throw new InvalidOperationException(
                $"Autotile base ID {baseTileId} (from tile ID {tileId}) not found in tile dictionary. " +
                $"Sheet type: {RpgMakerTileIdRanges.GetSheetType(tileId)}");
        }

        // Get the autotile type
        var autotileType = resolvedTile.AutotileType;
        if (autotileType == null)
        {
            throw new InvalidOperationException(
                $"Tile ID {tileId} is in autotile range but resolved tile has no autotile type");
        }

        // Validate the offset for this autotile type
        if (!AutotileOffsetCalculator.IsValidOffset(offset, autotileType.Value))
        {
            throw new InvalidOperationException(
                $"Invalid autotile offset {offset} for {autotileType.Value} autotile (tile ID {tileId})");
        }

        // Calculate the autotile booleans from the offset
        var autotileData = AutotileOffsetCalculator.CalculateFromOffset(offset, autotileType.Value);

        return new UniversalTile(resolvedTile, autotileData, tileId, region);
    }

    /// <summary>
    /// Resolves a basic (non-autotile) tile
    /// </summary>
    private UniversalTile ResolveBasicTile(int tileId, int region)
    {
        // For basic tiles, look up directly
        if (!_tileIdDictionary.TryGetValue(tileId, out var resolvedTile))
        {
            throw new InvalidOperationException(
                $"Basic tile ID {tileId} not found in tile dictionary. " +
                $"Sheet type: {RpgMakerTileIdRanges.GetSheetType(tileId)}");
        }

        return new UniversalTile(resolvedTile, null, tileId, region);
    }

    /// <summary>
    /// Tries to resolve a tile ID, returning null instead of throwing on failure.
    /// Useful for validation without exceptions.
    /// </summary>
    public UniversalTile? TryResolveTileId(int tileId, int region = 0)
    {
        try
        {
            return ResolveTileId(tileId, region);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Checks if a tile ID can be resolved
    /// </summary>
    public bool CanResolve(int tileId)
    {
        if (tileId == 0)
            return true;

        if (RpgMakerTileIdRanges.IsAutotile(tileId))
        {
            int baseTileId = RpgMakerTileIdRanges.GetAutotileBaseId(tileId);
            return _tileIdDictionary.ContainsKey(baseTileId);
        }
        else
        {
            return _tileIdDictionary.ContainsKey(tileId);
        }
    }

    /// <summary>
    /// Gets statistics about the tile ID dictionary
    /// </summary>
    public (int TotalEntries, int AutotileEntries, int BasicEntries) GetDictionaryStats()
    {
        int autotileEntries = 0;
        int basicEntries = 0;

        foreach (var entry in _tileIdDictionary)
        {
            if (entry.Value.AutotileType.HasValue)
                autotileEntries++;
            else
                basicEntries++;
        }

        return (_tileIdDictionary.Count, autotileEntries, basicEntries);
    }
}
