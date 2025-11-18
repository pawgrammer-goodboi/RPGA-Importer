using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace RPGA_Import.UI.Components;

/// <summary>
/// Reusable OK/Cancel button panel component
/// </summary>
public partial class OkCancelButtons : UserControl
{
    private readonly Button _okButton;
    private readonly Button _cancelButton;

    // Avalonia styled property for OkEnabled
    public static readonly StyledProperty<bool> OkEnabledProperty =
        AvaloniaProperty.Register<OkCancelButtons, bool>(nameof(OkEnabled), false);

    public bool OkEnabled
    {
        get => GetValue(OkEnabledProperty);
        set => SetValue(OkEnabledProperty, value);
    }

    // Events
    public event EventHandler? OkClicked;
    public event EventHandler? CancelClicked;

    public OkCancelButtons()
    {
        InitializeComponent();

        _okButton = this.FindControl<Button>("OkButton")
            ?? throw new InvalidOperationException("OkButton not found");
        _cancelButton = this.FindControl<Button>("CancelButton")
            ?? throw new InvalidOperationException("CancelButton not found");

        _okButton.Click += (s, e) => OkClicked?.Invoke(this, EventArgs.Empty);
        _cancelButton.Click += (s, e) => CancelClicked?.Invoke(this, EventArgs.Empty);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == OkEnabledProperty)
        {
            bool enabled = change.GetNewValue<bool>();
            _okButton.IsEnabled = enabled;
            _okButton.Opacity = enabled ? 1.0 : 0.5;
        }
    }

    public void EnableButtons()
    {
        _okButton.IsEnabled = true;
        _cancelButton.IsEnabled = true;
    }
}
