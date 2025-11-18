namespace RPGA_Import.Processors;

/// <summary>
/// Tracks the state of a transformation/processing operation
/// Manages created files and directories for cleanup on cancellation
/// </summary>
public class TransformationState
{
    private readonly List<string> _createdFiles = new();
    private readonly List<string> _createdDirectories = new();
    private readonly object _lock = new();

    /// <summary>
    /// Track a file that was created during processing
    /// </summary>
    public void TrackFile(string filePath)
    {
        lock (_lock)
        {
            _createdFiles.Add(filePath);
        }
    }

    /// <summary>
    /// Track a directory that was created during processing
    /// </summary>
    public void TrackDirectory(string directoryPath)
    {
        lock (_lock)
        {
            _createdDirectories.Add(directoryPath);
        }
    }

    /// <summary>
    /// Track multiple files at once
    /// </summary>
    public void TrackFiles(IEnumerable<string> filePaths)
    {
        lock (_lock)
        {
            _createdFiles.AddRange(filePaths);
        }
    }

    /// <summary>
    /// Track multiple directories at once
    /// </summary>
    public void TrackDirectories(IEnumerable<string> directoryPaths)
    {
        lock (_lock)
        {
            _createdDirectories.AddRange(directoryPaths);
        }
    }

    /// <summary>
    /// Clean up all tracked files and directories
    /// Called when processing is cancelled or fails
    /// </summary>
    public void Cleanup(Action<string>? logger = null)
    {
        lock (_lock)
        {
            if (_createdFiles.Count == 0 && _createdDirectories.Count == 0)
            {
                logger?.Invoke("\nNo temporary files to clean up.");
                return;
            }

            logger?.Invoke("\n" + new string('=', 60));
            logger?.Invoke("CLEANUP - Removing temporary files");
            logger?.Invoke(new string('=', 60));
            logger?.Invoke($"Files to delete: {_createdFiles.Count}");
            logger?.Invoke($"Directories to delete: {_createdDirectories.Count}");
            logger?.Invoke("");

            int filesDeleted = 0;
            int filesFailed = 0;
            int dirsDeleted = 0;
            int dirsFailed = 0;

            // Delete all created files
            foreach (var file in _createdFiles)
            {
                try
                {
                    if (File.Exists(file))
                    {
                        File.Delete(file);
                        logger?.Invoke($"  ✓ Deleted file: {file}");
                        filesDeleted++;
                    }
                }
                catch (Exception ex)
                {
                    logger?.Invoke($"  ✗ Failed to delete file {file}: {ex.Message}");
                    filesFailed++;
                }
            }

            // Delete all created directories
            foreach (var dir in _createdDirectories)
            {
                try
                {
                    if (Directory.Exists(dir))
                    {
                        Directory.Delete(dir, true);
                        logger?.Invoke($"  ✓ Deleted directory: {dir}");
                        dirsDeleted++;
                    }
                }
                catch (Exception ex)
                {
                    logger?.Invoke($"  ✗ Failed to delete directory {dir}: {ex.Message}");
                    dirsFailed++;
                }
            }

            logger?.Invoke("");
            logger?.Invoke($"Cleanup summary:");
            logger?.Invoke($"  Files: {filesDeleted} deleted, {filesFailed} failed");
            logger?.Invoke($"  Directories: {dirsDeleted} deleted, {dirsFailed} failed");
            logger?.Invoke(new string('=', 60));
        }
    }

    /// <summary>
    /// Get the count of tracked files
    /// </summary>
    public int TrackedFileCount
    {
        get
        {
            lock (_lock)
            {
                return _createdFiles.Count;
            }
        }
    }

    /// <summary>
    /// Get the count of tracked directories
    /// </summary>
    public int TrackedDirectoryCount
    {
        get
        {
            lock (_lock)
            {
                return _createdDirectories.Count;
            }
        }
    }
}
