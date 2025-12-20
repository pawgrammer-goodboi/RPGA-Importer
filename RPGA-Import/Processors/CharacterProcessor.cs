using RPGA_Import.Common;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes character spritesheets from RPG Maker MZ and copies them to the RPGA output directory.
///
/// Character types are determined by filename prefixes:
/// - $ = Big character (larger sprite size)
/// - ! = Object character (different rendering behavior, no shadow)
/// - Can have both: $! or !$
///
/// Output folder structure:
/// - Doodads/Animated/Regular/ - Object characters, regular size
/// - Doodads/Animated/Big/ - Object characters, big size
/// - Characters/Regular/ - Non-object characters, regular size
/// - Characters/Big/ - Non-object characters, big size
/// </summary>
public class CharacterProcessor
{
    private readonly ILogger _logger;

    /// <summary>
    /// Input folder name in RPG Maker project (img/characters)
    /// </summary>
    private const string RpgMakerCharactersDir = "characters";

    /// <summary>
    /// The base output folder for imported character spritesheets (relative to Content)
    /// </summary>
    public const string RpgaCharactersBasePath = "Characters";

    /// <summary>
    /// The base output folder for imported object/doodad spritesheets (relative to Content)
    /// </summary>
    public const string RpgaDoodadsBasePath = "Doodads/Animated";

    public CharacterProcessor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Process all character spritesheets from the RPG Maker project and copy them to the RPGA output directory.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, progress, etc.)</param>
    /// <returns>Character processing result containing copied file mappings</returns>
    public CharacterProcessingResult ProcessCharacters(
        ProcessingConfig config,
        ProcessingServices services)
    {
        var result = new CharacterProcessingResult();

        try
        {
            _logger.LogSection("CHARACTER PROCESSOR - Starting character processing");

            string inputCharacterDir = Path.Combine(config.InputDirectory, "img", RpgMakerCharactersDir);

            if (!Directory.Exists(inputCharacterDir))
            {
                _logger.Log($"No characters directory found at: {inputCharacterDir}");
                _logger.Log("Skipping character processing.");
                _logger.LogSectionEnd();
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Get all PNG files from the characters folder
            var characterFiles = Directory.GetFiles(inputCharacterDir, "*.png")
                .ToList();

            if (characterFiles.Count == 0)
            {
                _logger.Log("No character spritesheets found.");
                _logger.LogSectionEnd();
                return result;
            }

            _logger.Log($"Found {characterFiles.Count} character spritesheet(s)");

            // Create output folders
            string contentFolder = Path.Combine(config.OutputDirectory, "Content");
            EnsureOutputFoldersExist(contentFolder);

            // Process and copy files
            int copied = 0;
            int objectRegular = 0, objectBig = 0, regularRegular = 0, regularBig = 0;

            foreach (var inputFile in characterFiles)
            {
                services.ThrowIfCancellationRequested();

                string originalFileName = Path.GetFileName(inputFile);

                // Determine character type from prefix
                var charType = DetermineCharacterType(originalFileName);

                // Get the clean filename (without $ and ! prefixes)
                string cleanFileName = RemovePrefixes(originalFileName);

                // Determine output path based on type
                string relativePath = GetOutputRelativePath(charType, cleanFileName);
                string outputPath = Path.Combine(contentFolder, relativePath);

                try
                {
                    File.Copy(inputFile, outputPath, overwrite: true);
                    services.State.TrackFile(outputPath);

                    // Track the mapping
                    result.AddCharacterFile(
                        Path.GetFileNameWithoutExtension(originalFileName),
                        relativePath,
                        charType.IsObject,
                        charType.IsBig);

                    copied++;

                    // Count by type
                    if (charType.IsObject && charType.IsBig) objectBig++;
                    else if (charType.IsObject) objectRegular++;
                    else if (charType.IsBig) regularBig++;
                    else regularRegular++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"  Failed to copy {originalFileName}", ex);
                    throw;
                }
            }

            services.Progress?.ReportProgress(1.0, "Character processing complete");

            _logger.Log($"Character processing summary: {copied} file(s) copied");
            _logger.Log($"  Objects/Regular: {objectRegular}");
            _logger.Log($"  Objects/Big: {objectBig}");
            _logger.Log($"  Regular/Regular: {regularRegular}");
            _logger.Log($"  Regular/Big: {regularBig}");
            _logger.LogSectionEnd();

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("CHARACTER PROCESSOR - Processing cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogSection("CHARACTER PROCESSOR - Fatal error");
            _logger.LogError("Fatal error during character processing", ex);
            throw;
        }
    }

    /// <summary>
    /// Ensures all output subfolders exist.
    /// </summary>
    private void EnsureOutputFoldersExist(string contentFolder)
    {
        string[] subFolders =
        [
            $"{RpgaDoodadsBasePath}/Regular",
            $"{RpgaDoodadsBasePath}/Big",
            $"{RpgaCharactersBasePath}/Regular",
            $"{RpgaCharactersBasePath}/Big"
        ];

        foreach (var subFolder in subFolders)
        {
            string fullPath = Path.Combine(contentFolder, subFolder);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }
        }

        _logger.Log($"Created folder structure: Content/{RpgaCharactersBasePath}/[Regular|Big], Content/{RpgaDoodadsBasePath}/[Regular|Big]");
    }

    /// <summary>
    /// Determines the character type from the filename prefix.
    /// $ = Big character, ! = Object character.
    /// The prefixes can appear in either order at the start of the filename.
    /// </summary>
    private static CharacterType DetermineCharacterType(string fileName)
    {
        bool isBig = false;
        bool isObject = false;

        // Check first few characters for $ and !
        foreach (char c in fileName)
        {
            if (c == '$') isBig = true;
            else if (c == '!') isObject = true;
            else break; // Stop at first non-prefix character
        }

        return new CharacterType(isObject, isBig);
    }

    /// <summary>
    /// Removes the $ and ! prefixes from a filename.
    /// </summary>
    private static string RemovePrefixes(string fileName)
    {
        int startIndex = 0;

        // Skip all leading $ and ! characters
        while (startIndex < fileName.Length && (fileName[startIndex] == '$' || fileName[startIndex] == '!'))
        {
            startIndex++;
        }

        return startIndex > 0 ? fileName[startIndex..] : fileName;
    }

    /// <summary>
    /// Gets the output relative path (from Content folder) based on character type.
    /// </summary>
    private static string GetOutputRelativePath(CharacterType charType, string fileName)
    {
        string basePath = charType.IsObject ? RpgaDoodadsBasePath : RpgaCharactersBasePath;
        string sizeFolder = charType.IsBig ? "Big" : "Regular";
        return $"{basePath}/{sizeFolder}/{fileName}";
    }

    /// <summary>
    /// Represents the type of a character spritesheet.
    /// </summary>
    private readonly record struct CharacterType(bool IsObject, bool IsBig);
}

/// <summary>
/// Result of character processing, containing file mappings
/// </summary>
public class CharacterProcessingResult
{
    /// <summary>
    /// Information about a processed character file
    /// </summary>
    public class CharacterFileInfo
    {
        public string OutputPath { get; set; } = "";
        public bool IsObject { get; set; }
        public bool IsBig { get; set; }
    }

    /// <summary>
    /// Maps original character file names (without extension) to their info.
    /// Key: Original name with prefixes (e.g., "$BigChar")
    /// Value: CharacterFileInfo with output path and type info
    /// </summary>
    public Dictionary<string, CharacterFileInfo> CharacterFiles { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Total number of files copied
    /// </summary>
    public int TotalFilesCopied => CharacterFiles.Count;

    /// <summary>
    /// Add a processed character file to the result
    /// </summary>
    public void AddCharacterFile(string originalName, string outputPath, bool isObject, bool isBig)
    {
        CharacterFiles[originalName] = new CharacterFileInfo
        {
            OutputPath = outputPath,
            IsObject = isObject,
            IsBig = isBig
        };
    }

    /// <summary>
    /// Get the info for a character file by its original name (with prefixes)
    /// </summary>
    /// <param name="originalName">Original file name without extension (e.g., "$BigChar")</param>
    /// <returns>CharacterFileInfo, or null if not found</returns>
    public CharacterFileInfo? GetCharacterInfo(string originalName)
    {
        return CharacterFiles.TryGetValue(originalName, out var info) ? info : null;
    }

    /// <summary>
    /// Get the output path for a character file by its original name
    /// </summary>
    /// <param name="originalName">Original file name without extension</param>
    /// <returns>Output path relative to Content folder, or null if not found</returns>
    public string? GetCharacterPath(string originalName)
    {
        return CharacterFiles.TryGetValue(originalName, out var info) ? info.OutputPath : null;
    }
}
