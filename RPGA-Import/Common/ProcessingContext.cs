using RPGA_Import.Processors;
using RPGA_Import.UI;

namespace RPGA_Import.Common;

/// <summary>
/// Holds all shared state for a processing run.
/// Provides access to configuration and services through explicit properties.
///
/// NOTE: This class is being refactored to make data flow more explicit.
/// Prefer using Services and Config properties over the direct properties.
/// The StoreResult/GetResult pattern is deprecated - pass data explicitly between processors.
/// </summary>
public class ProcessingContext
{
    /// <summary>
    /// Shared services (logging, progress, cancellation, file tracking)
    /// </summary>
    public ProcessingServices Services { get; }

    /// <summary>
    /// Immutable configuration (directories, debug mode)
    /// </summary>
    public ProcessingConfig Config { get; }

    // Convenience accessors that delegate to Services/Config
    // These maintain backward compatibility during migration

    /// <summary>
    /// Input directory containing RPG Maker MZ project
    /// </summary>
    public string InputDirectory => Config.InputDirectory;

    /// <summary>
    /// Output directory containing RPGA project
    /// </summary>
    public string OutputDirectory => Config.OutputDirectory;

    /// <summary>
    /// If true, output intermediate debug files (details JSON, universal.txt metadata).
    /// </summary>
    public bool DebugMode => Config.DebugMode;

    /// <summary>
    /// Tracks created files/directories for cleanup on cancellation
    /// </summary>
    public TransformationState State => Services.State;

    /// <summary>
    /// Cancellation token for async cancellation
    /// </summary>
    public CancellationToken CancellationToken => Services.CancellationToken;

    /// <summary>
    /// Progress reporter for hierarchical progress tracking
    /// </summary>
    public ProgressReporter? Progress => Services.Progress;

    /// <summary>
    /// Logger for consistent logging throughout the pipeline
    /// </summary>
    public ILogger Logger => Services.Logger;

    /// <summary>
    /// Results from processors, keyed by result type.
    /// DEPRECATED: Pass data explicitly between processors instead.
    /// </summary>
    private readonly Dictionary<Type, object> _processorResults = new();

    public ProcessingContext(ProcessingConfig config, ProcessingServices services)
    {
        Config = config;
        Services = services;
    }

    /// <summary>
    /// Store a processor result for use by subsequent processors.
    /// DEPRECATED: Pass data explicitly between processors instead.
    /// </summary>
    public void StoreResult<T>(T result) where T : notnull
    {
        _processorResults[typeof(T)] = result;
    }

    /// <summary>
    /// Retrieve a result from a previous processor.
    /// DEPRECATED: Pass data explicitly between processors instead.
    /// </summary>
    public T? GetResult<T>() where T : class
    {
        return _processorResults.TryGetValue(typeof(T), out var result) ? (T)result : null;
    }

    /// <summary>
    /// Check if a result type exists.
    /// DEPRECATED: Pass data explicitly between processors instead.
    /// </summary>
    public bool HasResult<T>()
    {
        return _processorResults.ContainsKey(typeof(T));
    }

    /// <summary>
    /// Throws if cancellation has been requested
    /// </summary>
    public void ThrowIfCancellationRequested()
    {
        Services.ThrowIfCancellationRequested();
    }
}
