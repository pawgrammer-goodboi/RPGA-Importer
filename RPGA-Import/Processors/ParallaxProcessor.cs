using RPGA_Import.Common;
using SixLabors.ImageSharp;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes parallax images from RPG Maker MZ and copies them to the RPGA output directory.
/// Parallax images are copied from img/parallaxes to Content/Parallax/RMMZ.
/// </summary>
public class ParallaxProcessor
{
    private readonly ILogger _logger;

    /// <summary>
    /// Input folder name in RPG Maker project (img/parallaxes)
    /// </summary>
    private const string RpgMakerParallaxesDir = "parallaxes";

    /// <summary>
    /// The base output folder for imported parallax images (relative to Content)
    /// </summary>
    public const string RpgaParallaxBasePath = "Parallax/RMMZ";

    public ParallaxProcessor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Process all parallax files from the RPG Maker project and copy them to the RPGA output directory.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, progress, etc.)</param>
    /// <returns>Parallax processing result containing copied file mappings and image dimensions</returns>
    public ParallaxProcessingResult ProcessParallaxes(
        ProcessingConfig config,
        ProcessingServices services)
    {
        var result = new ParallaxProcessingResult();

        try
        {
            _logger.LogSection("PARALLAX PROCESSOR - Starting parallax processing");

            string inputParallaxDir = Path.Combine(config.InputDirectory, "img", RpgMakerParallaxesDir);

            if (!Directory.Exists(inputParallaxDir))
            {
                _logger.Log($"No parallax directory found at: {inputParallaxDir}");
                _logger.Log("Skipping parallax processing.");
                _logger.LogSectionEnd();
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Get all PNG files from the parallaxes folder
            var parallaxFiles = Directory.GetFiles(inputParallaxDir, "*.png")
                .ToList();

            if (parallaxFiles.Count == 0)
            {
                _logger.Log("No parallax images found.");
                _logger.LogSectionEnd();
                return result;
            }

            // Create output folder
            string outputFolder = Path.Combine(config.OutputDirectory, "Content", RpgaParallaxBasePath);
            if (!Directory.Exists(outputFolder))
            {
                Directory.CreateDirectory(outputFolder);
                _logger.Log($"Created folder: Content/{RpgaParallaxBasePath}");
            }

            // Copy files
            int copied = 0;
            foreach (var inputFile in parallaxFiles)
            {
                services.ThrowIfCancellationRequested();

                string fileName = Path.GetFileName(inputFile);
                string fileNameWithoutExt = Path.GetFileNameWithoutExtension(inputFile);
                string outputPath = Path.Combine(outputFolder, fileName);

                // Build the relative path for the parallax file mapping
                // Format: Parallax/RMMZ/Filename.png (relative to Content folder)
                string relativePath = $"{RpgaParallaxBasePath}/{fileName}";

                try
                {
                    // Get image dimensions before copying
                    var imageInfo = Image.Identify(inputFile);
                    int width = imageInfo.Width;
                    int height = imageInfo.Height;

                    File.Copy(inputFile, outputPath, overwrite: true);
                    services.State.TrackFile(outputPath);

                    // Track the mapping for later use in map processing
                    result.AddParallaxFile(fileNameWithoutExt, relativePath, width, height);

                    copied++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"  Failed to copy {fileName}", ex);
                    throw;
                }
            }

            services.Progress?.ReportProgress(1.0, "Parallax processing complete");

            _logger.Log($"Parallax processing summary: {copied} file(s) copied");
            _logger.LogSectionEnd();

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("PARALLAX PROCESSOR - Processing cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogSection("PARALLAX PROCESSOR - Fatal error");
            _logger.LogError("Fatal error during parallax processing", ex);
            throw;
        }
    }
}

/// <summary>
/// Result of parallax processing, containing file mappings and image dimensions
/// </summary>
public class ParallaxProcessingResult
{
    /// <summary>
    /// Information about a processed parallax file
    /// </summary>
    public class ParallaxFileInfo
    {
        public string OutputPath { get; set; } = "";
        public int Width { get; set; }
        public int Height { get; set; }
    }

    /// <summary>
    /// Maps parallax file names (without extension) to their info.
    /// Key: Parallax name (e.g., "Mountains")
    /// Value: ParallaxFileInfo with path and dimensions
    /// </summary>
    public Dictionary<string, ParallaxFileInfo> ParallaxFiles { get; } = new Dictionary<string, ParallaxFileInfo>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Total number of files copied
    /// </summary>
    public int TotalFilesCopied => ParallaxFiles.Count;

    /// <summary>
    /// Add a processed parallax file to the result
    /// </summary>
    public void AddParallaxFile(string name, string outputPath, int width, int height)
    {
        ParallaxFiles[name] = new ParallaxFileInfo
        {
            OutputPath = outputPath,
            Width = width,
            Height = height
        };
    }

    /// <summary>
    /// Get the info for a parallax file
    /// </summary>
    /// <param name="name">Parallax file name without extension</param>
    /// <returns>ParallaxFileInfo, or null if not found</returns>
    public ParallaxFileInfo? GetParallaxInfo(string name)
    {
        return ParallaxFiles.TryGetValue(name, out var info) ? info : null;
    }
}
