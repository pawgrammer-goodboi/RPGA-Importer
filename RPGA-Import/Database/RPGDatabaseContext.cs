using System.Text.Json;
using System.Text.Json.Nodes;
using MAR.Game.RPGCore.Models.Database;
using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Extensions;

namespace RPGA_Import.Database;

/// <summary>
/// Provides a clean interface for loading and saving RPG Architect databases
/// without exposing serialization details to callers
/// </summary>
public class RPGDatabaseContext
{
    private readonly string _databasePath;
    private static bool _typesInitialized = false;

    public RPGDatabaseContext(string projectDirectory)
    {
        _databasePath = Path.Combine(projectDirectory, "Content", "Database.json");

        // Initialize JSON type registry once
        if (!_typesInitialized)
        {
            JsonExtensions.PrepareTypes();
            _typesInitialized = true;
        }
    }

    /// <summary>
    /// Load the RPG database from Database.json.
    /// Note: This may fail if the database contains polymorphic types not registered with PrepareTypes().
    /// Use UpdateTilesetsOnly() for a safer partial update approach.
    /// </summary>
    public RPGDatabase? Load()
    {
        if (!File.Exists(_databasePath))
        {
            throw new FileNotFoundException($"Database.json not found at: {_databasePath}");
        }

        string jsonContent = File.ReadAllText(_databasePath);
        return jsonContent.Deserialize<RPGDatabase>();
    }

    /// <summary>
    /// Save the RPG database to Database.json
    /// </summary>
    public void Save(RPGDatabase database)
    {
        string updatedJson = database.Serialize();
        File.WriteAllText(_databasePath, updatedJson);
    }

    /// <summary>
    /// Update only the Tilesets section of the database without deserializing the entire database.
    /// This avoids polymorphic deserialization issues with types like BaseSceneTransition.
    /// </summary>
    /// <param name="tilesets">The tilesets to replace the existing ones with</param>
    /// <returns>The number of tilesets that were in the database before replacement</returns>
    public int UpdateTilesetsOnly(List<Tileset> tilesets)
    {
        if (!File.Exists(_databasePath))
        {
            throw new FileNotFoundException($"Database.json not found at: {_databasePath}");
        }

        // Read as JSON DOM to avoid full deserialization
        string jsonContent = File.ReadAllText(_databasePath);
        var rootNode = JsonNode.Parse(jsonContent);

        if (rootNode == null)
        {
            throw new InvalidOperationException("Failed to parse Database.json as JSON");
        }

        // Navigate to Tilesets.Items
        var tilesetsNode = rootNode["Tilesets"];
        if (tilesetsNode == null)
        {
            throw new InvalidOperationException("Database.json does not contain a Tilesets section");
        }

        var itemsNode = tilesetsNode["Items"];
        if (itemsNode == null)
        {
            throw new InvalidOperationException("Database.json Tilesets section does not contain Items array");
        }

        // Get current count before clearing
        int previousCount = itemsNode.AsArray().Count;

        // Serialize the new tilesets using RPGA's serializer to get proper type discriminators
        var newTilesetsJson = tilesets.Serialize();
        var newTilesetsArray = JsonNode.Parse(newTilesetsJson);

        // Replace the Items array
        tilesetsNode["Items"] = newTilesetsArray;

        // Write back with consistent formatting
        var options = new JsonSerializerOptions { WriteIndented = false };
        string updatedJson = rootNode.ToJsonString(options);
        File.WriteAllText(_databasePath, updatedJson);

        return previousCount;
    }

    /// <summary>
    /// Check if the database file exists
    /// </summary>
    public bool Exists()
    {
        return File.Exists(_databasePath);
    }

    /// <summary>
    /// Get the database file path
    /// </summary>
    public string DatabasePath => _databasePath;
}
