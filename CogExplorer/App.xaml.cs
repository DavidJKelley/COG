using System.Windows;

namespace CogExplorer;

/// <summary>The COG explorer and wallet WPF application.</summary>
public partial class App : Application
{
    /// <summary>Registers the shared window commands before the main window opens.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CogExplorer.Theming.WindowCommands.Register();
        new MainWindow().Show();
    }
}
