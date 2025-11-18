using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System.Text;

namespace RPGA_Import.UI.Components;

/// <summary>
/// Reusable log viewer component with toggle button
/// </summary>
public partial class LogViewer : UserControl
{
    private readonly Button _toggleButton;
    private readonly Border _logContainer;
    private readonly TextBlock _logTextBlock;
    private readonly StringBuilder _logBuilder;
    private bool _isExpanded;

    // Event that fires when the log viewer is toggled
    public event EventHandler<bool>? Toggled;

    public LogViewer()
    {
        InitializeComponent();

        _toggleButton = this.FindControl<Button>("ToggleButton")
            ?? throw new InvalidOperationException("ToggleButton not found");
        _logContainer = this.FindControl<Border>("LogContainer")
            ?? throw new InvalidOperationException("LogContainer not found");
        _logTextBlock = this.FindControl<TextBlock>("LogTextBlock")
            ?? throw new InvalidOperationException("LogTextBlock not found");

        _logBuilder = new StringBuilder();
        _isExpanded = false;

        _toggleButton.Click += OnToggleClick;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnToggleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _isExpanded = !_isExpanded;
        _logContainer.IsVisible = _isExpanded;
        _toggleButton.Content = _isExpanded ? "▲ Hide Log" : "▼ Show Log";

        // Fire the Toggled event
        Toggled?.Invoke(this, _isExpanded);
    }

    public void AppendLog(string message)
    {
        _logBuilder.AppendLine(message);
        _logTextBlock.Text = _logBuilder.ToString();

        // Auto-scroll to bottom
        if (_logContainer.IsVisible)
        {
            var scrollViewer = _logContainer.Child as ScrollViewer;
            scrollViewer?.ScrollToEnd();
        }
    }

    public void Clear()
    {
        _logBuilder.Clear();
        _logTextBlock.Text = string.Empty;
    }
}
