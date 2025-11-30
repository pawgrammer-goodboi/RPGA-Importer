using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using RPGA_Import.UI;

namespace RPGA_Import;

/// <summary>
/// Avalonia application bootstrap - creates the main window
/// </summary>
public partial class AvaloniaApp : Application
{
    public static string? SelectedFolder { get; private set; }
    public static string? SelectedOutput { get; private set; }
    public static bool WasConfirmed { get; private set; }
    public static SequentialPickerWindow? MainWindow { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new SequentialPickerWindow();
            desktop.MainWindow = window;
            MainWindow = window;

            window.ProcessingRequested += (s, args) =>
            {
                ProcessingRequestedHandler?.Invoke(window, args);
            };

            window.Closed += (s, e) =>
            {
                SelectedFolder = window.SelectedFolderPath;
                SelectedOutput = window.SelectedOutputPath;
                WasConfirmed = window.WasOkClicked;
                desktop.Shutdown();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static Action<SequentialPickerWindow, ProcessingRequestedEventArgs>? ProcessingRequestedHandler { get; set; }
}
