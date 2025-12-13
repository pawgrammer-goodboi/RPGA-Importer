using RPGA_Import.Common;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes audio files from RPG Maker MZ and copies them to the RPGA output directory.
/// Audio files are organized by type (BGM, BGS, ME, SE) in uppercase folders.
/// </summary>
public class AudioProcessor
{
    private readonly ILogger _logger;

    /// <summary>
    /// Audio folder names in RPG Maker (lowercase)
    /// </summary>
    private static readonly string[] AudioFolders = { "bgm", "bgs", "me", "se" };

    /// <summary>
    /// The base output folder for imported audio
    /// </summary>
    private const string RpgaAudioBasePath = "Music/RMMZ";

    public AudioProcessor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Process all audio files from the RPG Maker project and copy them to the RPGA output directory.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, progress, etc.)</param>
    /// <returns>Audio processing result containing copied file mappings</returns>
    public AudioProcessingResult ProcessAudio(
        ProcessingConfig config,
        ProcessingServices services)
    {
        var result = new AudioProcessingResult();

        try
        {
            _logger.LogSection("AUDIO PROCESSOR - Starting audio processing");

            string inputAudioDir = Path.Combine(config.InputDirectory, "audio");

            if (!Directory.Exists(inputAudioDir))
            {
                _logger.Log($"No audio directory found at: {inputAudioDir}");
                _logger.Log("Skipping audio processing.");
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Process each audio folder type
            int totalCopied = 0;

            foreach (var folder in AudioFolders)
            {
                services.ThrowIfCancellationRequested();

                string inputFolder = Path.Combine(inputAudioDir, folder);
                if (!Directory.Exists(inputFolder))
                {
                    _logger.Log($"  Skipping {folder.ToUpperInvariant()}: folder not found");
                    continue;
                }

                int copied = ProcessAudioFolder(
                    config,
                    services,
                    result,
                    inputFolder,
                    folder);

                totalCopied += copied;
            }

            services.Progress?.ReportProgress(1.0, "Audio processing complete");

            _logger.Log($"\nAudio processing summary: {totalCopied} file(s) copied");
            _logger.LogSection("AUDIO PROCESSOR - Complete");

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("AUDIO PROCESSOR - Processing cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogSection("AUDIO PROCESSOR - Fatal error");
            _logger.LogError("Fatal error during audio processing", ex);
            throw;
        }
    }

    /// <summary>
    /// Process a single audio folder (bgm, bgs, me, or se)
    /// </summary>
    private int ProcessAudioFolder(
        ProcessingConfig config,
        ProcessingServices services,
        AudioProcessingResult result,
        string inputFolder,
        string folderName)
    {
        // Get all audio files
        var audioFiles = Directory.GetFiles(inputFolder)
            .Where(f => IsAudioFile(f))
            .ToList();

        if (audioFiles.Count == 0)
        {
            _logger.Log($"  {folderName.ToUpperInvariant()}: no audio files found");
            return 0;
        }

        // Create output folder (uppercase)
        string outputFolderName = folderName.ToUpperInvariant();
        string outputFolder = Path.Combine(
            config.OutputDirectory,
            RpgaAudioBasePath,
            outputFolderName);

        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
            _logger.Log($"  Created folder: {RpgaAudioBasePath}/{outputFolderName}");
        }

        // Copy files
        int copied = 0;
        foreach (var inputFile in audioFiles)
        {
            services.ThrowIfCancellationRequested();

            string fileName = Path.GetFileName(inputFile);
            string outputPath = Path.Combine(outputFolder, fileName);

            // Build the relative path for the audio file mapping
            // Format: Music/RMMZ/BGM/Filename.ogg (relative to RPGA project dir)
            string relativePath = $"Music/RMMZ/{outputFolderName}/{fileName}";

            try
            {
                File.Copy(inputFile, outputPath, overwrite: true);
                services.State.TrackFile(outputPath);

                // Track the mapping for later use in map processing
                string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
                result.AddAudioFile(folderName, nameWithoutExtension, relativePath);

                copied++;
            }
            catch (Exception ex)
            {
                _logger.LogError($"  Failed to copy {fileName}", ex);
                throw;
            }
        }

        _logger.Log($"  {outputFolderName}: {copied} file(s) copied");
        return copied;
    }

    /// <summary>
    /// Check if a file is a supported audio format
    /// </summary>
    private static bool IsAudioFile(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension is ".ogg" or ".m4a" or ".wav" or ".mp3";
    }
}

/// <summary>
/// Result of audio processing, containing file mappings for later use
/// </summary>
public class AudioProcessingResult
{
    /// <summary>
    /// Maps audio file names to their output paths.
    /// Key: "{folder}/{name}" (e.g., "bgm/Town1")
    /// Value: RPGA relative path (e.g., "Music/RMMZ/BGM/Town1.ogg")
    /// </summary>
    public Dictionary<string, string> AudioFilePaths { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Total number of files copied
    /// </summary>
    public int TotalFilesCopied => AudioFilePaths.Count;

    /// <summary>
    /// Add a processed audio file to the result
    /// </summary>
    public void AddAudioFile(string folder, string name, string outputPath)
    {
        string key = $"{folder}/{name}";
        AudioFilePaths[key] = outputPath;
    }

    /// <summary>
    /// Get the RPGA output path for an audio file
    /// </summary>
    /// <param name="folder">Audio folder type (bgm, bgs, me, se)</param>
    /// <param name="name">Audio file name without extension</param>
    /// <returns>RPGA relative path, or null if not found</returns>
    public string? GetAudioPath(string folder, string name)
    {
        string key = $"{folder}/{name}";
        return AudioFilePaths.TryGetValue(key, out var path) ? path : null;
    }
}
