using RPGA_Import.Common;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes portrait/face images from RPG Maker MZ and copies them to the RPGA output directory.
///
/// RMMZ face images are 4x2 grids of 144x144 pixel faces.
/// Output location: Content/Portraits/RMMZ/{filename}
/// </summary>
public class PortraitProcessor
{
    private readonly ILogger _logger;

    /// <summary>
    /// Input folder name in RPG Maker project (img/faces)
    /// </summary>
    private const string RpgMakerFacesDir = "faces";

    /// <summary>
    /// The output folder for imported portrait images (relative to Content)
    /// </summary>
    public const string RpgaPortraitsPath = "Portraits/RMMZ";

    public PortraitProcessor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Process all portrait images from the RPG Maker project and copy them to the RPGA output directory.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, progress, etc.)</param>
    /// <returns>Portrait processing result containing copied file mappings</returns>
    public PortraitProcessingResult ProcessPortraits(
        ProcessingConfig config,
        ProcessingServices services)
    {
        var result = new PortraitProcessingResult();

        try
        {
            _logger.LogSection("PORTRAIT PROCESSOR - Starting portrait processing");

            string inputFaceDir = Path.Combine(config.InputDirectory, "img", RpgMakerFacesDir);

            if (!Directory.Exists(inputFaceDir))
            {
                _logger.Log($"No faces directory found at: {inputFaceDir}");
                _logger.Log("Skipping portrait processing.");
                _logger.LogSectionEnd();
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Get all PNG files from the faces folder
            var faceFiles = Directory.GetFiles(inputFaceDir, "*.png")
                .ToList();

            if (faceFiles.Count == 0)
            {
                _logger.Log("No portrait images found.");
                _logger.LogSectionEnd();
                return result;
            }

            _logger.Log($"Found {faceFiles.Count} portrait image(s)");

            // Create output folder
            string contentFolder = Path.Combine(config.OutputDirectory, "Content");
            string outputFolder = Path.Combine(contentFolder, RpgaPortraitsPath);

            if (!Directory.Exists(outputFolder))
            {
                Directory.CreateDirectory(outputFolder);
                _logger.Log($"Created folder: Content/{RpgaPortraitsPath}");
            }

            // Process and copy files
            int copied = 0;

            foreach (var inputFile in faceFiles)
            {
                services.ThrowIfCancellationRequested();

                string fileName = Path.GetFileName(inputFile);
                string outputPath = Path.Combine(outputFolder, fileName);

                try
                {
                    File.Copy(inputFile, outputPath, overwrite: true);
                    services.State.TrackFile(outputPath);

                    // Track the mapping (key is filename without extension)
                    string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                    string relativePath = $"{RpgaPortraitsPath}/{fileName}";
                    result.AddPortraitFile(nameWithoutExt, relativePath);

                    copied++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"  Failed to copy {fileName}", ex);
                    throw;
                }
            }

            services.Progress?.ReportProgress(1.0, "Portrait processing complete");

            _logger.Log($"Portrait processing summary: {copied} file(s) copied to Content/{RpgaPortraitsPath}");
            _logger.LogSectionEnd();

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("PORTRAIT PROCESSOR - Processing cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogSection("PORTRAIT PROCESSOR - Fatal error");
            _logger.LogError("Fatal error during portrait processing", ex);
            throw;
        }
    }
}

/// <summary>
/// Result of portrait processing, containing file mappings
/// </summary>
public class PortraitProcessingResult
{
    /// <summary>
    /// Maps original face file names (without extension) to their output paths.
    /// Key: Original name (e.g., "Actor1")
    /// Value: Relative path from Content folder (e.g., "Portraits/RMMZ/Actor1.png")
    /// </summary>
    public Dictionary<string, string> PortraitFiles { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Total number of files copied
    /// </summary>
    public int TotalFilesCopied => PortraitFiles.Count;

    /// <summary>
    /// Add a processed portrait file to the result
    /// </summary>
    public void AddPortraitFile(string originalName, string outputPath)
    {
        PortraitFiles[originalName] = outputPath;
    }

    /// <summary>
    /// Get the output path for a portrait file by its original name
    /// </summary>
    /// <param name="originalName">Original file name without extension (e.g., "Actor1")</param>
    /// <returns>Output path relative to Content folder, or null if not found</returns>
    public string? GetPortraitPath(string originalName)
    {
        return PortraitFiles.TryGetValue(originalName, out var path) ? path : null;
    }
}
