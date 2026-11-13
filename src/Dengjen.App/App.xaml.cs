using Microsoft.UI.Xaml;

namespace Dengjen.App;

public partial class App : Application
{
    // Typed as Window: the window disposes itself when it closes.
    private Window? window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new MainWindow();
        window.Activate();
    }
}
