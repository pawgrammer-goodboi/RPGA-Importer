using RPGA_Import.Common;
using RPGA_Import.UniversalModels.Fonts;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes font files from RPG Maker MZ and prepares them for RPGA.
/// Handles WOFF to TTF conversion since RPGA doesn't support WOFF files.
/// </summary>
public class FontProcessor
{
    private readonly ILogger _logger;

    /// <summary>
    /// Supported font file extensions
    /// </summary>
    private static readonly string[] FontExtensions = { ".woff", ".ttf", ".otf" };

    /// <summary>
    /// The base output folder for imported fonts (relative to Content)
    /// </summary>
    private const string RpgaFontsBasePath = "Fonts/RMMZ";

    public FontProcessor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Process all font files from the RPG Maker project.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, progress, etc.)</param>
    /// <returns>Font processing result containing discovered fonts</returns>
    public FontProcessingResult ProcessFonts(
        ProcessingConfig config,
        ProcessingServices services)
    {
        var result = new FontProcessingResult();

        try
        {
            _logger.LogSection("FONT PROCESSOR - Starting font processing");

            string inputFontsDir = Path.Combine(config.InputDirectory, "fonts");

            if (!Directory.Exists(inputFontsDir))
            {
                _logger.Log($"No fonts directory found at: {inputFontsDir}");
                _logger.Log("Skipping font processing.");
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Discover all font files
            var fontFiles = DiscoverFontFiles(inputFontsDir);
            _logger.Log($"Found {fontFiles.Count} font file(s)");

            if (fontFiles.Count == 0)
            {
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Group fonts by base name (without extension) to create font families
            var fontGroups = GroupFontsByFamily(fontFiles);
            _logger.Log($"Grouped into {fontGroups.Count} font family/families");

            // Process each font family
            foreach (var (familyName, files) in fontGroups)
            {
                services.ThrowIfCancellationRequested();

                var universalFont = CreateUniversalFont(inputFontsDir, familyName, files);
                result.Fonts.Add(universalFont);

                _logger.Log($"  Font family: {familyName}");
                if (universalFont.RegularFileName != null)
                    _logger.Log($"    Regular: {universalFont.RegularFileName}");
                if (universalFont.BoldFileName != null)
                    _logger.Log($"    Bold: {universalFont.BoldFileName}");
                if (universalFont.RequiresConversion)
                    _logger.Log($"    Requires WOFF to TTF conversion");
            }

            // Copy/convert fonts to output
            CopyFontsToOutput(config, services, result);

            services.Progress?.ReportProgress(1.0, "Font processing complete");

            _logger.Log($"\nFont processing summary: {result.Fonts.Count} font family/families processed");
            _logger.Log($"Total font files: {result.CopiedFiles.Count}");

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("FONT PROCESSOR - Processing cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogSection("FONT PROCESSOR - Fatal error");
            _logger.LogError("Fatal error during font processing", ex);
            throw;
        }
    }

    /// <summary>
    /// Discovers all font files in the input directory.
    /// </summary>
    private List<string> DiscoverFontFiles(string inputDir)
    {
        var fontFiles = new List<string>();

        foreach (var extension in FontExtensions)
        {
            var files = Directory.GetFiles(inputDir, $"*{extension}", SearchOption.TopDirectoryOnly);
            fontFiles.AddRange(files);
        }

        return fontFiles;
    }

    /// <summary>
    /// Groups font files by family name.
    /// For RMMZ, each font file is treated as its own family since there's typically
    /// only one variant per font.
    /// </summary>
    private Dictionary<string, List<string>> GroupFontsByFamily(List<string> fontFiles)
    {
        var groups = new Dictionary<string, List<string>>();

        foreach (var file in fontFiles)
        {
            string fileName = Path.GetFileNameWithoutExtension(file);

            // For now, treat each font file as its own family
            // Could be enhanced later to detect bold/italic variants by naming convention
            if (!groups.ContainsKey(fileName))
            {
                groups[fileName] = new List<string>();
            }
            groups[fileName].Add(file);
        }

        return groups;
    }

    /// <summary>
    /// Creates a UniversalFont from discovered font files.
    /// </summary>
    private UniversalFont CreateUniversalFont(string sourceFolder, string familyName, List<string> files)
    {
        var font = new UniversalFont
        {
            SourceFolder = sourceFolder,
            Name = familyName // Default to filename, will be overwritten if we can extract from font
        };

        foreach (var file in files)
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            string fileName = Path.GetFileName(file);

            // For RMMZ, we only have regular fonts
            // Bold/Italic detection could be added based on filename patterns
            if (font.RegularFileName == null)
            {
                font.RegularFileName = fileName;
            }

            // Check if WOFF conversion is needed and extract font family name
            if (extension == ".woff")
            {
                font.RequiresConversion = true;

                // Extract the actual font family name from the WOFF file
                string? extractedName = WoffConverter.GetFontFamilyName(file);
                if (!string.IsNullOrEmpty(extractedName))
                {
                    font.Name = extractedName;
                }
            }
        }

        return font;
    }

    /// <summary>
    /// Copies fonts to the output directory, converting WOFF to TTF if needed.
    /// </summary>
    private void CopyFontsToOutput(
        ProcessingConfig config,
        ProcessingServices services,
        FontProcessingResult result)
    {
        string outputDir = Path.Combine(config.OutputDirectory, "Content", RpgaFontsBasePath);
        Directory.CreateDirectory(outputDir);

        foreach (var font in result.Fonts)
        {
            services.ThrowIfCancellationRequested();

            // Process regular font
            if (font.RegularFileName != null)
            {
                string sourcePath = Path.Combine(font.SourceFolder, font.RegularFileName);
                string outputFileName = GetOutputFileName(font.RegularFileName, font.RequiresConversion);
                string outputPath = Path.Combine(outputDir, outputFileName);

                if (font.RequiresConversion && font.RegularFileName.EndsWith(".woff", StringComparison.OrdinalIgnoreCase))
                {
                    ConvertWoffToTtf(sourcePath, outputPath);
                }
                else
                {
                    File.Copy(sourcePath, outputPath, overwrite: true);
                }

                // Store the relative path (from Content folder)
                string relativePath = Path.Combine(RpgaFontsBasePath, outputFileName).Replace('\\', '/');
                result.CopiedFiles[font.Name] = relativePath;

                services.State.TrackFile(outputPath);
                _logger.Log($"    Copied: {font.RegularFileName} -> {relativePath}");
            }
        }
    }

    /// <summary>
    /// Gets the output filename, changing extension from .woff to .ttf if needed.
    /// </summary>
    private static string GetOutputFileName(string inputFileName, bool requiresConversion)
    {
        if (requiresConversion && inputFileName.EndsWith(".woff", StringComparison.OrdinalIgnoreCase))
        {
            return Path.ChangeExtension(inputFileName, ".ttf");
        }
        return inputFileName;
    }

    /// <summary>
    /// Converts a WOFF font file to TTF format.
    /// </summary>
    private void ConvertWoffToTtf(string woffPath, string ttfPath)
    {
        // WOFF is essentially a compressed container for TTF/OTF data
        // We need to decompress it to extract the original font

        using var woffStream = File.OpenRead(woffPath);
        using var ttfStream = File.Create(ttfPath);

        WoffConverter.ConvertToTtf(woffStream, ttfStream);

        _logger.Log($"    Converted WOFF to TTF: {Path.GetFileName(woffPath)}");
    }
}

/// <summary>
/// Result of font processing containing discovered fonts and their output paths.
/// </summary>
public class FontProcessingResult
{
    /// <summary>
    /// All discovered font families.
    /// </summary>
    public List<UniversalFont> Fonts { get; } = new();

    /// <summary>
    /// Maps font family names to their output paths (relative to Content folder).
    /// Key: Font family name (e.g., "mplus-1m-regular")
    /// Value: RPGA relative path (e.g., "Fonts/RMMZ/mplus-1m-regular.ttf")
    /// </summary>
    public Dictionary<string, string> CopiedFiles { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Total number of font files processed.
    /// </summary>
    public int TotalFontsProcessed => CopiedFiles.Count;

    /// <summary>
    /// Gets the output path for a font by its family name.
    /// </summary>
    public string? GetFontPath(string familyName)
    {
        return CopiedFiles.TryGetValue(familyName, out var path) ? path : null;
    }

    /// <summary>
    /// Gets the index of a font by its source filename.
    /// Returns -1 if not found.
    /// </summary>
    public int GetFontIndexByFilename(string filename)
    {
        for (int i = 0; i < Fonts.Count; i++)
        {
            if (string.Equals(Fonts[i].RegularFileName, filename, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Gets the index of the main font (mplus-1m-regular.woff).
    /// Returns 0 if not found (fallback to first font).
    /// </summary>
    public int GetMainFontIndex()
    {
        int index = GetFontIndexByFilename(Input.Windows.RmmzWindowConfig.MainFontFilename);
        return index >= 0 ? index : 0;
    }
}
