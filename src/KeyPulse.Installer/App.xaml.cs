using System.Windows;

namespace KeyPulse.Installer;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var uninstall = e.Args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase) || a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
        var silent = e.Args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase) || a.Equals("/S", StringComparison.OrdinalIgnoreCase));

        if (silent)
        {
            try
            {
                if (uninstall)
                {
                    InstallEngine.Uninstall();
                }
                else
                {
                    InstallEngine.Install(new InstallOptions(
                        InstallEngine.DefaultInstallDir,
                        CreateStartMenuShortcut: true,
                        CreateDesktopShortcut: true,
                        LaunchOnStartup: false,
                        LaunchAfterInstall: false));
                }
                Shutdown(0);
            }
            catch
            {
                Shutdown(1);
            }
            return;
        }

        var win = new MainWindow(uninstall);
        win.Show();
    }
}
