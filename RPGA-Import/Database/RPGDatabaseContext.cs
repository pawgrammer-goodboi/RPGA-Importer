using MAR.Game.RPGCore.Models.Database;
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
    /// Load the RPG database from Database.json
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
