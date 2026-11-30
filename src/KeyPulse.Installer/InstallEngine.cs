using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace KeyPulse.Installer;

public sealed record InstallOptions(
    string InstallDir,
    bool CreateStartMenuShortcut,
    bool CreateDesktopShortcut,
    bool LaunchOnStartup,
    bool LaunchAfterInstall);

public static class InstallEngine
{
    private const string ResourceName = "KeyPulse.Payload.exe";
    private const string UninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KeyPulse";
    private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppFolderName = "KeyPulse";
    private const string AppExeName = "KeyPulse.exe";
    private const string UninstallExeName = "Uninstall.exe";

    /// <summary>The only files the installer ever creates in, or removes from, the install folder.</summary>
    private static readonly string[] OwnedFiles = [AppExeName, UninstallExeName];

    public static string AppVersion
    {
        get
        {
            var v = typeof(InstallEngine).Assembly.GetName().Version;
            return v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    public static string DefaultInstallDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppFolderName);

    /// <summary>Where an earlier install put KeyPulse, if Windows has a record of it.</summary>
    public static string? RegisteredInstallDir
    {
        get
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(UninstallRegPath);
                return k?.GetValue("InstallLocation") as string;
            }
            catch
            {
                return null;
            }
        }
    }

    public static bool HasEmbeddedPayload()
        => Assembly.GetExecutingAssembly().GetManifestResourceInfo(ResourceName) is not null;

    /// <summary>
    /// Turns whatever folder the user picked into a dedicated KeyPulse folder. Picking
    /// "C:\Tools" installs to "C:\Tools\KeyPulse", so KeyPulse never shares a folder with
    /// other files. Drive roots and Windows system folders are refused outright.
    /// </summary>
    public static string ResolveInstallDir(string requested)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return DefaultInstallDir;
        }

        var full = Path.GetFullPath(requested.Trim().Trim('"'));
        full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        if (IsProtectedLocation(full))
        {
            throw new InvalidOperationException($"KeyPulse can't be installed directly into \"{full}\". Choose a different folder.");
        }

        if (!string.Equals(Path.GetFileName(full), AppFolderName, StringComparison.OrdinalIgnoreCase))
        {
            full = Path.Combine(full, AppFolderName);
        }

        return full;
    }

    private static bool IsProtectedLocation(string fullPath)
    {
        if (string.IsNullOrEmpty(fullPath)) return true;

        // A drive root such as "C:" or a UNC share root.
        var root = Path.GetPathRoot(fullPath + Path.DirectorySeparatorChar)?.TrimEnd(Path.DirectorySeparatorChar);
        if (string.Equals(root, fullPath, StringComparison.OrdinalIgnoreCase)) return true;

        string[] blocked =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.SystemX86)
        ];

        return blocked.Any(b => !string.IsNullOrEmpty(b) &&
            (fullPath.Equals(b, StringComparison.OrdinalIgnoreCase) ||
             fullPath.StartsWith(b + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)));
    }

    public static string Install(InstallOptions opts)
    {
        var installDir = ResolveInstallDir(opts.InstallDir);
        StopRunningKeyPulse(installDir);
        Directory.CreateDirectory(installDir);

        var targetExe = Path.Combine(installDir, AppExeName);
        using (var payloadStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
                                   ?? throw new InvalidOperationException("Embedded KeyPulse.exe payload not found. Publish KeyPulse.App first."))
        using (var fs = File.Create(targetExe))
        {
            payloadStream.CopyTo(fs);
        }

        // Keep a copy of this installer as the uninstaller.
        var currentExe = Environment.ProcessPath;
        var uninstallExe = Path.Combine(installDir, UninstallExeName);
        if (!string.IsNullOrWhiteSpace(currentExe) &&
            !string.Equals(Path.GetFullPath(currentExe), Path.GetFullPath(uninstallExe), StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(currentExe, uninstallExe, overwrite: true);
        }

        if (opts.CreateStartMenuShortcut)
        {
            var startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs");
            Directory.CreateDirectory(startMenuDir);
            CreateShortcut(Path.Combine(startMenuDir, "KeyPulse.lnk"), targetExe, installDir, "KeyPulse - Keystroke & Mouse Visualizer");
        }

        if (opts.CreateDesktopShortcut)
        {
            var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            CreateShortcut(Path.Combine(desktopDir, "KeyPulse.lnk"), targetExe, installDir, "KeyPulse - Keystroke & Mouse Visualizer");
        }

        using (var runKey = Registry.CurrentUser.CreateSubKey(RunRegPath))
        {
            if (opts.LaunchOnStartup)
            {
                runKey.SetValue("KeyPulse", $"\"{targetExe}\" --minimized");
            }
            else
            {
                runKey.DeleteValue("KeyPulse", throwOnMissingValue: false);
            }
        }

        var exeSizeKb = (int)(new FileInfo(targetExe).Length / 1024);
        using (var uninstKey = Registry.CurrentUser.CreateSubKey(UninstallRegPath))
        {
            uninstKey.SetValue("DisplayName", "KeyPulse");
            uninstKey.SetValue("DisplayVersion", AppVersion);
            uninstKey.SetValue("Publisher", "KeyPulse contributors");
            uninstKey.SetValue("URLInfoAbout", "https://github.com/ankit-datatrainer/KeyPulse");
            uninstKey.SetValue("InstallLocation", installDir);
            uninstKey.SetValue("DisplayIcon", targetExe);
            uninstKey.SetValue("UninstallString", $"\"{uninstallExe}\" --uninstall");
            uninstKey.SetValue("QuietUninstallString", $"\"{uninstallExe}\" --uninstall --silent");
            uninstKey.SetValue("EstimatedSize", exeSizeKb, RegistryValueKind.DWord);
            uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
            uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        if (opts.LaunchAfterInstall)
        {
            Process.Start(new ProcessStartInfo(targetExe) { UseShellExecute = true, WorkingDirectory = installDir });
        }

        return installDir;
    }

    /// <summary>
    /// Removes KeyPulse. Only the files the installer created are deleted, and the folder is
    /// removed only if it is then empty, so pointing the uninstaller at the wrong folder can
    /// never wipe anything else.
    /// </summary>
    public static void Uninstall(string? installDirOverride = null)
    {
        var installDir = string.IsNullOrWhiteSpace(installDirOverride)
            ? RegisteredInstallDir ?? DefaultInstallDir
            : installDirOverride;
        installDir = Path.GetFullPath(installDir.Trim().Trim('"'))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        StopRunningKeyPulse(installDir);

        var startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "KeyPulse.lnk");
        if (File.Exists(startLnk)) File.Delete(startLnk);

        var desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "KeyPulse.lnk");
        if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

        using (var runKey = Registry.CurrentUser.OpenSubKey(RunRegPath, writable: true))
        {
            runKey?.DeleteValue("KeyPulse", throwOnMissingValue: false);
        }

        Registry.CurrentUser.DeleteSubKeyTree(UninstallRegPath, throwOnMissingSubKey: false);

        RemoveInstalledFiles(installDir);
    }

    /// <summary>Deletes only <see cref="OwnedFiles"/>, then the folder if nothing else is in it.</summary>
    public static void RemoveInstalledFiles(string installDir)
    {
        if (!Directory.Exists(installDir)) return;

        var currentExe = Environment.ProcessPath is { } p ? Path.GetFullPath(p) : string.Empty;
        var runningFromInstallDir = false;

        foreach (var name in OwnedFiles)
        {
            var file = Path.Combine(installDir, name);
            if (!File.Exists(file)) continue;

            if (string.Equals(file, currentExe, StringComparison.OrdinalIgnoreCase))
            {
                runningFromInstallDir = true; // can't delete ourselves while running
                continue;
            }

            try { File.Delete(file); } catch { /* in use; left behind */ }
        }

        if (runningFromInstallDir)
        {
            ScheduleSelfDelete(currentExe, installDir);
        }
        else
        {
            TryRemoveEmptyDirectory(installDir);
        }
    }

    /// <summary>
    /// After this process exits, deletes the uninstaller and then the folder if it is empty
    /// ("rmdir" without /s refuses to remove a folder that still has anything in it).
    /// </summary>
    private static void ScheduleSelfDelete(string exePath, string installDir)
    {
        // cmd.exe expands % and ^ even inside quotes; skip the clean-up rather than risk it.
        if (exePath.IndexOfAny(['"', '%', '^', '!']) >= 0 || installDir.IndexOfAny(['"', '%', '^', '!']) >= 0)
        {
            return;
        }

        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
        Process.Start(new ProcessStartInfo(Path.Combine(system, "cmd.exe"),
            $"/d /c timeout /t 2 /nobreak > nul & del /f /q \"{exePath}\" & rmdir \"{installDir}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = system
        });
    }

    private static void TryRemoveEmptyDirectory(string dir)
    {
        try
        {
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
            {
                Directory.Delete(dir, recursive: false);
            }
        }
        catch
        {
            // Not empty or in use: leave it.
        }
    }

    /// <summary>Closes KeyPulse instances that run from the install folder, and nothing else.</summary>
    private static void StopRunningKeyPulse(string installDir)
    {
        var target = Path.Combine(installDir, AppExeName);
        foreach (var proc in Process.GetProcessesByName("KeyPulse"))
        {
            try
            {
                var path = proc.MainModule?.FileName;
                if (path is null || !string.Equals(Path.GetFullPath(path), target, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                proc.Kill();
                proc.WaitForExit(2000);
            }
            catch
            {
                // Not ours to close, or already gone.
            }
            finally
            {
                proc.Dispose();
            }
        }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null) return;
        dynamic? shell = Activator.CreateInstance(shellType);
        if (shell is null) return;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = workingDir;
        shortcut.Description = description;
        shortcut.IconLocation = targetPath;
        shortcut.Save();
    }
}
