using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using RPGA_Import.UI.Components;
using static RPGA_Import.Common.PathConstants;

namespace RPGA_Import.UI;

/// <summary>
/// Event args for when processing is requested
/// </summary>
public class ProcessingRequestedEventArgs : EventArgs
{
    public string InputDirectory { get; set; } = string.Empty;
    public string OutputDirectory { get; set; } = string.Empty;
    public bool DebugMode { get; set; } = false;
    public int GameResolutionWidth { get; set; } = 816;
    public int GameResolutionHeight { get; set; } = 624;
    public CancellationToken CancellationToken { get; set; }
}

/// <summary>
/// Window for selecting input and output directories
/// </summary>
public partial class SequentialPickerWindow : Window
{
    public string? SelectedFolderPath { get; private set; }
    public string? SelectedOutputPath { get; private set; }
    public bool WasOkClicked { get; private set; }

    private readonly FolderPicker _inputPicker;
    private readonly FolderPicker _outputPicker;
    private readonly TextBox _resolutionWidthInput;
    private readonly TextBox _resolutionHeightInput;
    private readonly CheckBox _debugModeCheckbox;
    private readonly TextBlock _statusLabel;
    private readonly OkCancelButtons _actionButtons;
    private readonly ProgressIndicator _progressIndicator;
    private readonly LogViewer _logViewer;
    private readonly AppSettings _settings;

    private CancellationTokenSource? _cancellationTokenSource;
    private bool _isProcessing;

    private const double CollapsedHeight = 420;
    private const double ExpandedHeight = 640;

    // Event for when processing is requested
    public event EventHandler<ProcessingRequestedEventArgs>? ProcessingRequested;

    public SequentialPickerWindow()
    {
        InitializeComponent();

        // Load settings
        _settings = AppSettings.Load();

        // Get references to components defined in XAML
        _inputPicker = this.FindControl<FolderPicker>("InputPicker")
            ?? throw new InvalidOperationException("InputPicker not found");
        _outputPicker = this.FindControl<FolderPicker>("OutputPicker")
            ?? throw new InvalidOperationException("OutputPicker not found");
        _resolutionWidthInput = this.FindControl<TextBox>("ResolutionWidthInput")
            ?? throw new InvalidOperationException("ResolutionWidthInput not found");
        _resolutionHeightInput = this.FindControl<TextBox>("ResolutionHeightInput")
            ?? throw new InvalidOperationException("ResolutionHeightInput not found");
        _debugModeCheckbox = this.FindControl<CheckBox>("DebugModeCheckbox")
            ?? throw new InvalidOperationException("DebugModeCheckbox not found");
        _statusLabel = this.FindControl<TextBlock>("StatusLabel")
            ?? throw new InvalidOperationException("StatusLabel not found");
        _actionButtons = this.FindControl<OkCancelButtons>("ActionButtons")
            ?? throw new InvalidOperationException("ActionButtons not found");
        _progressIndicator = this.FindControl<ProgressIndicator>("ProgressIndicator")
            ?? throw new InvalidOperationException("ProgressIndicator not found");
        _logViewer = this.FindControl<LogViewer>("LogViewer")
            ?? throw new InvalidOperationException("LogViewer not found");

        // Wire up event handlers
        _inputPicker.BrowseClicked += OnInputBrowseClicked;
        _outputPicker.BrowseClicked += OnOutputBrowseClicked;
        _actionButtons.OkClicked += OnOkButtonClick;
        _actionButtons.CancelClicked += OnCancelButtonClick;
        _logViewer.Toggled += OnLogViewerToggled;
        Closing += OnWindowClosing;

        // Load previous selections
        LoadPreviousSelections();
    }

    private void OnLogViewerToggled(object? sender, bool isExpanded)
    {
        // Disable auto-sizing so manual height takes effect
        SizeToContent = SizeToContent.Manual;
        // Resize window based on log viewer state
        Height = isExpanded ? ExpandedHeight : CollapsedHeight;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void LoadPreviousSelections()
    {
        // Load input folder path
        if (!string.IsNullOrEmpty(_settings.LastInputDirectory) && Directory.Exists(_settings.LastInputDirectory))
        {
            SelectedFolderPath = _settings.LastInputDirectory;
            _inputPicker.SelectedPath = SelectedFolderPath;
        }

        // Load output folder path
        if (!string.IsNullOrEmpty(_settings.LastOutputDirectory) && Directory.Exists(_settings.LastOutputDirectory))
        {
            SelectedOutputPath = _settings.LastOutputDirectory;
            _outputPicker.SelectedPath = SelectedOutputPath;
        }

        // Load resolution settings
        _resolutionWidthInput.Text = _settings.GameResolutionWidth.ToString();
        _resolutionHeightInput.Text = _settings.GameResolutionHeight.ToString();

        UpdateStatus();
    }

    private async void OnInputBrowseClicked(object? sender, EventArgs e)
    {
        try
        {
            var selectedPath = await ShowFolderPickerAsync("Select Input Directory");

            if (!string.IsNullOrEmpty(selectedPath))
            {
                SelectedFolderPath = selectedPath;
                _inputPicker.SelectedPath = selectedPath;
                Debug.WriteLine($"[DEBUG] Selected folder path: {selectedPath}");
                UpdateStatus();
            }
            else
            {
                Debug.WriteLine("[DEBUG] No folder selected");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DEBUG] Exception in OnInputBrowseClicked: {ex}");
            SetStatus($"Error selecting folder: {ex.Message}", "Red");
        }
    }

    private async void OnOutputBrowseClicked(object? sender, EventArgs e)
    {
        try
        {
            var selectedPath = await ShowFolderPickerAsync("Select Output Directory");

            if (!string.IsNullOrEmpty(selectedPath))
            {
                SelectedOutputPath = selectedPath;
                _outputPicker.SelectedPath = selectedPath;
                Debug.WriteLine($"[DEBUG] Selected output path: {selectedPath}");
                UpdateStatus();
            }
            else
            {
                Debug.WriteLine("[DEBUG] No output folder selected");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DEBUG] Exception in OnOutputBrowseClicked: {ex}");
            SetStatus($"Error selecting output folder: {ex.Message}", "Red");
        }
    }

    private void UpdateStatus()
    {
        bool hasInput = !string.IsNullOrEmpty(SelectedFolderPath);
        bool hasOutput = !string.IsNullOrEmpty(SelectedOutputPath);

        // Validate RPG Maker MZ project structure if input directory is selected
        bool isValidRmmzProject = false;
        if (hasInput)
        {
            var rmmzProjectFile = GetRmmzProjectFilePath(SelectedFolderPath!);
            isValidRmmzProject = File.Exists(rmmzProjectFile);

            if (!isValidRmmzProject)
            {
                SetStatus($"⚠ Input directory is not a valid RPG Maker MZ project!\nMissing: game.rmmzproject file", "Red");
                _actionButtons.OkEnabled = false;
                return;
            }
        }

        // Validate RPGA project structure if output directory is selected
        bool isValidRpgaProject = false;
        if (hasOutput)
        {
            var contentFolder = GetContentPath(SelectedOutputPath!);
            var projectFile = GetProjectFilePath(SelectedOutputPath!);

            bool hasContentFolder = Directory.Exists(contentFolder);
            bool hasProjectFile = File.Exists(projectFile);

            isValidRpgaProject = hasContentFolder && hasProjectFile;

            if (!isValidRpgaProject)
            {
                List<string> missing = new();
                if (!hasContentFolder) missing.Add("Content folder");
                if (!hasProjectFile) missing.Add("RPG.project file");

                SetStatus($"⚠ Output directory is not a valid RPGA project!\nMissing: {string.Join(", ", missing)}", "Red");
                _actionButtons.OkEnabled = false;
                return;
            }
        }

        if (hasInput && hasOutput && isValidRmmzProject && isValidRpgaProject)
        {
            SetStatus("✓ All selections complete. Click OK to proceed.\nTilesets.json will be loaded from <input>/data/Tilesets.json", "Green");
            _actionButtons.OkEnabled = true;
        }
        else
        {
            List<string> missing = new();
            if (!hasInput) missing.Add("input directory");
            if (!hasOutput) missing.Add("output directory");

            SetStatus($"Please select: {string.Join(", ", missing)}", "Red");
            _actionButtons.OkEnabled = false;
        }
    }

    private void SetStatus(string message, string color)
    {
        _statusLabel.Text = message;
        _statusLabel.Foreground = color switch
        {
            "Red" => Brushes.Red,
            "Green" => Brushes.Green,
            "Orange" => Brushes.Orange,
            "LightGreen" => Brushes.LightGreen,
            "Gray" => Brushes.LightGray,
            _ => Brushes.LightGray
        };
    }

    private void OnOkButtonClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(SelectedFolderPath) || string.IsNullOrEmpty(SelectedOutputPath))
            return;

        // Validate RPG Maker MZ project structure
        var rmmzProjectFile = GetRmmzProjectFilePath(SelectedFolderPath);
        if (!File.Exists(rmmzProjectFile))
        {
            SetStatus("Error: Input directory is not a valid RPG Maker MZ project!", "Red");
            return;
        }

        // Validate RPGA project structure
        var contentFolder = GetContentPath(SelectedOutputPath);
        var projectFile = GetProjectFilePath(SelectedOutputPath);

        if (!Directory.Exists(contentFolder) || !File.Exists(projectFile))
        {
            SetStatus("Error: Output directory is not a valid RPGA project!", "Red");
            return;
        }

        // Validate resolution inputs
        if (!int.TryParse(_resolutionWidthInput.Text, out int resolutionWidth) || resolutionWidth <= 0)
        {
            SetStatus("Error: Resolution width must be a number greater than 0!", "Red");
            return;
        }

        if (!int.TryParse(_resolutionHeightInput.Text, out int resolutionHeight) || resolutionHeight <= 0)
        {
            SetStatus("Error: Resolution height must be a number greater than 0!", "Red");
            return;
        }

        // Save settings
        _settings.LastInputDirectory = SelectedFolderPath;
        _settings.LastOutputDirectory = SelectedOutputPath;
        _settings.GameResolutionWidth = resolutionWidth;
        _settings.GameResolutionHeight = resolutionHeight;
        _settings.Save();

        // Mark that OK was clicked
        WasOkClicked = true;

        // Hide the status label
        _statusLabel.IsVisible = false;

        // Set processing flag and create cancellation token
        _isProcessing = true;
        _cancellationTokenSource = new CancellationTokenSource();

        // Clear the log for new operation
        _logViewer.Clear();

        // Disable OK button but keep Cancel enabled during processing
        _actionButtons.OkEnabled = false;

        // Fire processing requested event
        var args = new ProcessingRequestedEventArgs
        {
            InputDirectory = SelectedFolderPath,
            OutputDirectory = SelectedOutputPath,
            DebugMode = _debugModeCheckbox.IsChecked ?? false,
            GameResolutionWidth = resolutionWidth,
            GameResolutionHeight = resolutionHeight,
            CancellationToken = _cancellationTokenSource.Token
        };

        ProcessingRequested?.Invoke(this, args);
    }

    private void OnCancelButtonClick(object? sender, EventArgs e)
    {
        if (_isProcessing)
        {
            // Cancel the ongoing processing
            _cancellationTokenSource?.Cancel();

            // Reset to initial state
            ResetToInitialState();
        }
        else
        {
            // Normal cancel - close the window
            SelectedFolderPath = null;
            SelectedOutputPath = null;
            WasOkClicked = false;
            Close();
        }
    }

    private void ResetToInitialState()
    {
        _isProcessing = false;
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;

        // Show the status label again
        _statusLabel.IsVisible = true;

        // Re-enable buttons
        _actionButtons.OkEnabled = true;
        _actionButtons.EnableButtons();

        // Hide progress
        _progressIndicator.Hide();

        // Update status
        UpdateStatus();
    }

    public void ProcessingComplete()
    {
        _isProcessing = false;
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;

        // Show the status label again
        _statusLabel.IsVisible = true;

        // Re-enable buttons for another run
        _actionButtons.EnableButtons();

        // Hide progress
        _progressIndicator.Hide();

        // Update status to show completion
        SetStatus("✓ Processing completed successfully! You can run another import or close the window.", "Green");
        _actionButtons.OkEnabled = true;
    }

    /// <summary>
    /// Called when processing fails with an error.
    /// Displays the error message and resets the UI for another attempt.
    /// </summary>
    /// <param name="errorMessage">The error message to display</param>
    public void ProcessingFailed(string errorMessage)
    {
        _isProcessing = false;
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;

        // Show the status label again
        _statusLabel.IsVisible = true;

        // Re-enable buttons for another run
        _actionButtons.EnableButtons();

        // Hide progress
        _progressIndicator.Hide();

        // Update status to show error
        SetStatus($"✗ Error: {errorMessage}", "Red");
        _actionButtons.OkEnabled = true;
    }

    private void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // If OK wasn't explicitly clicked, clear the selected paths
        if (!WasOkClicked)
        {
            SelectedFolderPath = null;
            SelectedOutputPath = null;
        }
    }

    private async Task<string?> ShowFolderPickerAsync(string title)
    {
        var result = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });

        return result.Count > 0 ? result[0].TryGetLocalPath() : null;
    }

    /// <summary>
    /// Show the progress and update its value
    /// </summary>
    public void UpdateProgress(double progress, string message)
    {
        _progressIndicator.UpdateProgress(progress, message);

        // Update status message too for consistency
        int percentage = (int)(progress * 100);
        SetStatus($"[{percentage}%] {message}", percentage >= 100 ? "LightGreen" : "Orange");
    }

    /// <summary>
    /// Hide the progress display
    /// </summary>
    public void HideProgress()
    {
        _progressIndicator.Hide();
    }

    /// <summary>
    /// Write a message to the log viewer
    /// </summary>
    public void WriteLog(string message)
    {
        _logViewer.AppendLog(message);
    }

    /// <summary>
    /// Clear the log viewer
    /// </summary>
    public void ClearLog()
    {
        _logViewer.Clear();
    }

    // Properties for backward compatibility with Program.cs
    public string StatusMessage
    {
        get => _statusLabel.Text ?? string.Empty;
        set => _statusLabel.Text = value;
    }

    public string StatusColor
    {
        set => SetStatus(_statusLabel.Text ?? string.Empty, value);
    }

    public bool OkButtonEnabled
    {
        get => _actionButtons.OkEnabled;
        set => _actionButtons.OkEnabled = value;
    }
}
