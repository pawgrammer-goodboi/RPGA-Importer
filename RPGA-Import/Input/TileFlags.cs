namespace RPGA_Import.Input;

/// <summary>
/// Represents the flags for a tile type, parsed from the tileset flags array
/// Each flag int contains 16 bit flags for tile properties
/// </summary>
public class TileFlags
{
    public bool ImpassableDownward { get; set; }
    public bool ImpassableLeftward { get; set; }
    public bool ImpassableRightward { get; set; }
    public bool ImpassableUpward { get; set; }
    public bool DisplayNormal { get; set; }
    public bool IsLadder { get; set; }
    public bool IsBush { get; set; }
    public bool CanTriggerEventsOnOtherSide { get; set; }
    public bool IsDamageFloor { get; set; }
    public bool ImpassableByBoat { get; set; }
    public bool ImpassableByAirship { get; set; }
    public bool CanAirshipLand { get; set; }
    public int TerrainTag { get; set; }

    /// <summary>
    /// Parse flags from a raw integer value
    /// </summary>
    public static TileFlags FromRawFlags(int rawFlags)
    {
        return new TileFlags
        {
            ImpassableDownward = (rawFlags & 0x0001) != 0,
            ImpassableLeftward = (rawFlags & 0x0002) != 0,
            ImpassableRightward = (rawFlags & 0x0004) != 0,
            ImpassableUpward = (rawFlags & 0x0008) != 0,
            DisplayNormal = (rawFlags & 0x0010) != 0,
            IsLadder = (rawFlags & 0x0020) != 0,
            IsBush = (rawFlags & 0x0040) != 0,
            CanTriggerEventsOnOtherSide = (rawFlags & 0x0080) != 0,
            IsDamageFloor = (rawFlags & 0x0100) != 0,
            ImpassableByBoat = (rawFlags & 0x0200) != 0,
            ImpassableByAirship = (rawFlags & 0x0400) != 0,
            CanAirshipLand = (rawFlags & 0x0800) == 0,  // Inverted!
            TerrainTag = (rawFlags & 0xF000) >> 12
        };
    }

    /// <summary>
    /// Get the base index in the flags array for a given sheet type
    /// </summary>
    public static int GetBaseIndexForSheet(TilesetSheetType sheetType)
    {
        return sheetType switch
        {
            TilesetSheetType.B => 0,
            TilesetSheetType.C => 256,
            TilesetSheetType.D => 512,
            TilesetSheetType.E => 768,
            TilesetSheetType.A5 => 1536,
            TilesetSheetType.A1 => 2048,
            TilesetSheetType.A2 => 2816,
            TilesetSheetType.A3 => 4352,
            TilesetSheetType.A4 => 5888,
            _ => 0
        };
    }

    public override string ToString()
    {
        var flags = new List<string>();
        if (ImpassableDownward) flags.Add("ImpassableDown");
        if (ImpassableLeftward) flags.Add("ImpassableLeft");
        if (ImpassableRightward) flags.Add("ImpassableRight");
        if (ImpassableUpward) flags.Add("ImpassableUp");
        if (DisplayNormal) flags.Add("DisplayNormal");
        if (IsLadder) flags.Add("Ladder");
        if (IsBush) flags.Add("Bush");
        if (CanTriggerEventsOnOtherSide) flags.Add("CanTriggerEvents");
        if (IsDamageFloor) flags.Add("DamageFloor");
        if (ImpassableByBoat) flags.Add("NoBoat");
        if (ImpassableByAirship) flags.Add("NoAirship");
        if (CanAirshipLand) flags.Add("CanLandAirship");
        if (TerrainTag > 0) flags.Add($"Terrain:{TerrainTag}");

        return flags.Count > 0 ? string.Join(", ", flags) : "None";
    }
}
