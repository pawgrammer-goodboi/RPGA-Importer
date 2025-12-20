using RPGA_Import.Processors;
using RPGA_Import.UI;

namespace RPGA_Import.Common;

/// <summary>
/// Shared services available throughout the processing pipeline.
/// These are stateless services that provide logging, progress reporting,
/// cancellation support, and file tracking.
/// </summary>
public class ProcessingServices
{
    /// <summary>
    /// Logger for consistent logging throughout the pipeline
    /// </summary>
    public required ILogger Logger { get; init; }

    /// <summary>
    /// Progress reporter for hierarchical progress tracking
    /// </summary>
    public ProgressReporter? Progress { get; init; }

    /// <summary>
    /// Cancellation token for async cancellation
    /// </summary>
    public CancellationToken CancellationToken { get; init; }

    /// <summary>
    /// Tracks created files/directories for cleanup on cancellation
    /// </summary>
    public required TransformationState State { get; init; }

    /// <summary>
    /// Throws if cancellation has been requested
    /// </summary>
    public void ThrowIfCancellationRequested()
    {
        CancellationToken.ThrowIfCancellationRequested();
    }
}

/// <summary>
/// Immutable configuration for a processing run.
/// </summary>
public class ProcessingConfig
{
    /// <summary>
    /// Input directory containing RPG Maker MZ project
    /// </summary>
    public required string InputDirectory { get; init; }

    /// <summary>
    /// Output directory containing RPGA project
    /// </summary>
    public required string OutputDirectory { get; init; }

    /// <summary>
    /// If true, output intermediate debug files (details JSON, universal.txt metadata).
    /// </summary>
    public bool DebugMode { get; init; }

    /// <summary>
    /// Target game resolution width in pixels.
    /// This affects UI element positioning and system video settings.
    /// Default is RMMZ standard resolution (816).
    /// </summary>
    public int GameResolutionWidth { get; init; } = 816;

    /// <summary>
    /// Target game resolution height in pixels.
    /// This affects UI element positioning and system video settings.
    /// Default is RMMZ standard resolution (624).
    /// </summary>
    public int GameResolutionHeight { get; init; } = 624;
}
