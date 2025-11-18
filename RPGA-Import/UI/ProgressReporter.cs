namespace RPGA_Import.UI;

/// <summary>
/// Hierarchical progress reporter that supports steps with substeps
/// Each step has a weight that determines its portion of the parent's progress
/// </summary>
public class ProgressReporter
{
    private readonly Stack<ProgressStep> _stepStack = new();
    private double _currentProgress = 0.0;

    public event Action<double, string>? ProgressChanged;

    /// <summary>
    /// Start a new progress step with a given weight (0.0 to 1.0)
    /// </summary>
    public void BeginStep(string description, double weight)
    {
        var step = new ProgressStep
        {
            Description = description,
            Weight = weight,
            StartProgress = _currentProgress,
            ParentStep = _stepStack.Count > 0 ? _stepStack.Peek() : null
        };

        _stepStack.Push(step);
        ReportProgress(0.0, description);
    }

    /// <summary>
    /// Report progress within the current step (0.0 to 1.0)
    /// </summary>
    public void ReportProgress(double stepProgress, string? status = null)
    {
        if (_stepStack.Count == 0)
        {
            _currentProgress = stepProgress;
            ProgressChanged?.Invoke(_currentProgress, status ?? string.Empty);
            return;
        }

        var currentStep = _stepStack.Peek();

        // Calculate absolute progress based on step hierarchy
        double absoluteProgress = CalculateAbsoluteProgress(stepProgress);

        _currentProgress = absoluteProgress;
        string message = status ?? currentStep.Description;

        ProgressChanged?.Invoke(_currentProgress, message);
    }

    /// <summary>
    /// End the current step
    /// </summary>
    public void EndStep()
    {
        if (_stepStack.Count == 0) return;

        var step = _stepStack.Pop();

        // Mark this step as complete
        _currentProgress = step.StartProgress + step.Weight * GetParentWeight();
    }

    /// <summary>
    /// Reset the progress reporter
    /// </summary>
    public void Reset()
    {
        _stepStack.Clear();
        _currentProgress = 0.0;
        ProgressChanged?.Invoke(0.0, string.Empty);
    }

    private double CalculateAbsoluteProgress(double stepProgress)
    {
        if (_stepStack.Count == 0) return stepProgress;

        var currentStep = _stepStack.Peek();
        double stepContribution = currentStep.Weight * stepProgress;

        return currentStep.StartProgress + stepContribution * GetParentWeight();
    }

    private double GetParentWeight()
    {
        if (_stepStack.Count <= 1) return 1.0;

        double weight = 1.0;
        var steps = _stepStack.ToList();

        // Calculate cumulative weight from parent steps
        for (int i = steps.Count - 2; i >= 0; i--)
        {
            weight *= steps[i].Weight;
        }

        return weight;
    }

    private class ProgressStep
    {
        public string Description { get; set; } = string.Empty;
        public double Weight { get; set; }
        public double StartProgress { get; set; }
        public ProgressStep? ParentStep { get; set; }
    }
}
