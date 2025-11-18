using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace RPGA_Import.UI.Components;

/// <summary>
/// Reusable progress indicator component
/// </summary>
public partial class ProgressIndicator : UserControl
{
    private readonly TextBlock _progressLabel;
    private readonly ProgressBar _progressBar;

    // Avalonia styled property for IsVisible
    public static readonly StyledProperty<bool> IsProgressVisibleProperty =
        AvaloniaProperty.Register<ProgressIndicator, bool>(nameof(IsProgressVisible), false);

    public bool IsProgressVisible
    {
        get => GetValue(IsProgressVisibleProperty);
        set => SetValue(IsProgressVisibleProperty, value);
    }

    // Avalonia styled property for Progress (0.0 to 1.0)
    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<ProgressIndicator, double>(nameof(Progress), 0.0);

    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    // Avalonia styled property for Message
    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<ProgressIndicator, string>(nameof(Message), string.Empty);

    public string Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public ProgressIndicator()
    {
        InitializeComponent();

        _progressLabel = this.FindControl<TextBlock>("ProgressLabel")
            ?? throw new InvalidOperationException("ProgressLabel not found");
        _progressBar = this.FindControl<ProgressBar>("ProgressBar")
            ?? throw new InvalidOperationException("ProgressBar not found");
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsProgressVisibleProperty)
        {
            bool isVisible = change.GetNewValue<bool>();
            _progressLabel.IsVisible = isVisible;
            _progressBar.IsVisible = isVisible;
        }
        else if (change.Property == ProgressProperty || change.Property == MessageProperty)
        {
            UpdateLabel();
            UpdateProgressBar();
        }
    }

    private void UpdateProgressBar()
    {
        // Update the progress bar value (0-100)
        _progressBar.Value = Progress * 100;
    }

    public void UpdateProgress(double progress, string message)
    {
        IsProgressVisible = true;
        Progress = progress;
        Message = message;
    }

    public void Hide()
    {
        IsProgressVisible = false;
        Progress = 0;
        Message = string.Empty;
    }

    private void UpdateLabel()
    {
        int percentage = (int)(Progress * 100);
        _progressLabel.Text = $"[{percentage}%] {Message}";
    }
}
