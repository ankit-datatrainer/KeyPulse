using System.Windows;
using MessageBox = System.Windows.MessageBox;

namespace KeyPulse.Installer;

public partial class MainWindow : Window
{
    private readonly bool _uninstallMode;

    public MainWindow(bool uninstallMode = false)
    {
        _uninstallMode = uninstallMode;
        InitializeComponent();
        TxtInstallDir.Text = (uninstallMode ? InstallEngine.RegisteredInstallDir : null) ?? InstallEngine.DefaultInstallDir;

        if (_uninstallMode)
        {
            Title = "Uninstall KeyPulse";
            BtnAction.Content = "Uninstall KeyPulse";
            BtnAction.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xC4, 0x2F, 0x2F));
            BtnAction.Foreground = System.Windows.Media.Brushes.White;
            ChkStartMenu.Visibility = Visibility.Collapsed;
            ChkDesktop.Visibility = Visibility.Collapsed;
            ChkStartup.Visibility = Visibility.Collapsed;
            ChkLaunchNow.Visibility = Visibility.Collapsed;
            TxtStatus.Text = "Removes KeyPulse files, shortcuts, and Windows startup entry.";
        }
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            SelectedPath = TxtInstallDir.Text
        };
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            try
            {
                // Show the real destination: KeyPulse always gets a folder of its own.
                TxtInstallDir.Text = InstallEngine.ResolveInstallDir(dlg.SelectedPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "KeyPulse Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private async void OnActionClick(object sender, RoutedEventArgs e)
    {
        BtnAction.IsEnabled = false;
        try
        {
            if (_uninstallMode)
            {
                TxtStatus.Text = "Uninstalling KeyPulse...";
                var dir = TxtInstallDir.Text.Trim();
                await Task.Run(() => InstallEngine.Uninstall(dir));
                MessageBox.Show("KeyPulse has been uninstalled.", "KeyPulse Uninstaller", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
                return;
            }

            if (!InstallEngine.HasEmbeddedPayload())
            {
                MessageBox.Show("Installer payload not bundled yet. Run the release build script first.", "KeyPulse Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                BtnAction.IsEnabled = true;
                return;
            }

            TxtStatus.Text = "Installing KeyPulse...";
            var opts = new InstallOptions(
                InstallDir: TxtInstallDir.Text.Trim(),
                CreateStartMenuShortcut: ChkStartMenu.IsChecked == true,
                CreateDesktopShortcut: ChkDesktop.IsChecked == true,
                LaunchOnStartup: ChkStartup.IsChecked == true,
                LaunchAfterInstall: ChkLaunchNow.IsChecked == true);

            await Task.Run(() => InstallEngine.Install(opts));
            TxtStatus.Text = "Installation complete!";
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Operation failed:\n{ex.Message}", "KeyPulse Setup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            BtnAction.IsEnabled = true;
            TxtStatus.Text = "Ready";
        }
    }
}
