using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace RPGA_Import.UI.Components;

/// <summary>
/// Reusable folder picker component with label, text display, and browse button
/// </summary>
public partial class FolderPicker : UserControl
{
    private readonly TextBlock _labelText;
    private readonly TextBlock _pathDisplay;
    private readonly Button _pickerButton;

    // Avalonia styled property for Label
    public static readonly StyledProperty<string> LabelProperty =
        AvaloniaProperty.Register<FolderPicker, string>(nameof(Label), "Directory:");

    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    // Avalonia styled property for SelectedPath
    public static readonly StyledProperty<string?> SelectedPathProperty =
        AvaloniaProperty.Register<FolderPicker, string?>(nameof(SelectedPath));

    public string? SelectedPath
    {
        get => GetValue(SelectedPathProperty);
        set => SetValue(SelectedPathProperty, value);
    }

    // Event for when the browse button is clicked
    public event EventHandler? BrowseClicked;

    public FolderPicker()
    {
        InitializeComponent();

        _labelText = this.FindControl<TextBlock>("LabelText")
            ?? throw new InvalidOperationException("LabelText not found");
        _pathDisplay = this.FindControl<TextBlock>("PathDisplay")
            ?? throw new InvalidOperationException("PathDisplay not found");
        _pickerButton = this.FindControl<Button>("PickerButton")
            ?? throw new InvalidOperationException("PickerButton not found");

        _pickerButton.Click += (s, e) => BrowseClicked?.Invoke(this, EventArgs.Empty);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LabelProperty)
        {
            _labelText.Text = change.GetNewValue<string>() ?? "Directory:";
        }
        else if (change.Property == SelectedPathProperty)
        {
            UpdatePathDisplay(change.GetNewValue<string?>());
        }
    }

    private void UpdatePathDisplay(string? path)
    {
        if (!string.IsNullOrEmpty(path))
        {
            _pathDisplay.Text = path;
            _pathDisplay.Foreground = Brushes.White;
        }
        else
        {
            _pathDisplay.Text = "(no directory selected)";
            _pathDisplay.Foreground = Brushes.Gray;
        }
    }
}
