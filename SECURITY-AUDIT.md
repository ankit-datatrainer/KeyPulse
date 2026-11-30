# Security Audit Report

| | |
| --- | --- |
| **Project** | KeyPulse 2.3.0 (keystroke and mouse visualizer for Windows) |
| **Date** | 2026-11-30 |
| **Audited by** | Claude (Opus 5.5) using the app-security-audit skill |
| **Scope** | All source in `src/` and `tests/`, build script, installer, project and manifest files |
| **Method** | Static code review, secret scan, NuGet vulnerability audit, sandboxed runtime checks of the fixes |

## Summary

**Verdict: Good shape** (after fixes). Before fixes: **Fix before launch**.

KeyPulse is an offline Windows desktop app that reads global keyboard and mouse input and draws it on screen. It has no network code and stores nothing but its settings, which removes most classes of web-style vulnerability. The review found one serious problem in the uninstaller (it could delete an entire folder of unrelated files) and several weaker spots around privacy, shared profiles and DLL loading. All code-level findings are now fixed and verified; two items need the owner's accounts.

| Severity | Found | Fixed | Remaining |
| --- | --- | --- | --- |
| Critical | 0 | 0 | 0 |
| High | 1 | 1 | 0 |
| Medium | 4 | 4 | 0 |
| Low | 3 | 2 | 1 (needs your action) |
| Info | 1 | 1 | 0 |

### Fix these first (all done)

1. **[SEC-001] Uninstaller could delete a whole folder**: choosing an existing folder such as Desktop or Documents at install time meant uninstalling would wipe it.
2. **[SEC-002] Passwords shown on screen in most apps**: only three Windows prompts were protected; password managers and password boxes were displayed to the audience.
3. **[SEC-003] Shared profiles could switch off password protection**: importing a profile from the internet silently disabled auto-pause and could enable startup.

### Actions required from you

- [ ] **Code-sign the releases (SEC-008).** Buy or obtain a code-signing certificate (for open source, [SignPath Foundation](https://signpath.org) offers free signing) and add a signing step to `.github/workflows/release.yml`. Until then, Windows SmartScreen warns on first run.
- [ ] **Turn on private vulnerability reporting** in the GitHub repository: *Settings > Code security > Private vulnerability reporting > Enable*, so `SECURITY.md` works.
- [ ] **Protect the `main` branch**: *Settings > Branches > Add rule*: require pull requests and passing CI before merging.

## What the app is and what it protects

- **Stack:** C# / .NET 10, WPF, Win32 low-level hooks, NAudio (WinMM); per-user installer.
- **Valuable assets:** everything the user types, including passwords; the user's files (installer and uninstaller write and delete files); the integrity of the executables users download.
- **Who can reach it:** the local user; anyone who can get a file onto the user's PC (a shared profile JSON, a file dropped into Downloads); anyone who can tamper with a download.
- **Entry points reviewed:** keyboard and mouse hook callbacks, settings load and save, profile import and export, installer and uninstaller (paths, registry, shortcuts, process handling, command line), single-instance IPC, native library loading, build and release script.

## Findings

### SEC-001: Uninstaller could delete an entire user-chosen folder

| | |
| --- | --- |
| **Severity** | High |
| **Confidence** | Confirmed |
| **Category** | Insecure Design / Improper Input Validation (OWASP A06:2025) |
| **Location** | `src/KeyPulse.Installer/InstallEngine.cs:128-143` (before fix) |
| **Status** | Fixed |

**What was wrong.** The installer accepted any folder from *Browse* and installed `KeyPulse.exe` straight into it. The uninstaller then ran `rmdir /s /q "<folder>"` (or `Directory.Delete(folder, recursive: true)`), deleting the folder and everything in it. The uninstall window also showed an editable path box, and silent uninstall trusted the `InstallLocation` registry value.

**What could happen.** A user who picked `C:\Users\<name>\Desktop` or `Documents` as the install location would lose every file in that folder, with no Recycle Bin, the moment they uninstalled. Any program running as the user could also edit the registry value to aim the next uninstall at another folder.

**Evidence.**

```csharp
Process.Start(new ProcessStartInfo("cmd.exe", $"/c timeout /t 2 /nobreak > nul & rmdir /s /q \"{installDir}\""));
...
try { Directory.Delete(installDir, recursive: true); } catch { }
```

**Fix applied.** `ResolveInstallDir` always gives KeyPulse its own `KeyPulse` folder and refuses drive roots and Windows system folders. Uninstall deletes only the two files the installer creates (`KeyPulse.exe`, `Uninstall.exe`) and removes the folder only if it is then empty (`rmdir` without `/s`). The self-delete command uses the full path to `cmd.exe`, `/d`, and is skipped for paths containing `% ^ ! "`. Verified with a sandbox test: a folder holding the two KeyPulse files plus other documents keeps the other documents; a clean install folder is removed; drive roots and `C:\Windows\...` are refused (8/8 checks passed).

---

### SEC-002: Passwords shown on screen in password managers and password boxes

| | |
| --- | --- |
| **Severity** | Medium |
| **Confidence** | Confirmed |
| **Category** | Sensitive Data Exposure (OWASP A02:2025) |
| **Location** | `src/KeyPulse.Windows/InputHookService.cs:174-180` (before fix) |
| **Status** | Fixed (browser password fields remain a documented limitation) |

**What was wrong.** "Auto-pause on password apps" only matched three Windows processes (`CredentialUIBroker.exe`, `Consent.exe`, `LockApp.exe`). Everything else, including KeePass, 1Password, Bitwarden and classic Win32 password boxes, was drawn on screen.

**What could happen.** A streamer or presenter unlocking a password manager would show their master password, key by key, to everyone watching or to the recording.

**Fix applied.** Keystrokes are now dropped when the focused control has the Win32 `ES_PASSWORD` style (checked with two cheap system calls inside the hook), when the foreground app is a Windows sign-in, UAC or lock-screen prompt (`LogonUI.exe` added), or when it is on a user-editable *Private Apps* list that ships with common password managers. The setting is now called *Hide Passwords* and the list is editable on the Dashboard. Browser password fields cannot be detected this way; README and SECURITY.md tell users to pause with Shift + F10.

---

### SEC-003: Imported profiles could disable password protection and enable startup

| | |
| --- | --- |
| **Severity** | Medium |
| **Confidence** | Confirmed |
| **Category** | Software and Data Integrity Failures (OWASP A08:2025) |
| **Location** | `src/KeyPulse.App/Views/StudioWindow.xaml.cs:1632` (before fix) |
| **Status** | Fixed |

**What was wrong.** Importing a profile replaced *all* settings, including `autoPauseOnPasswordApps`, `launchOnStartup` and the toggle shortcut.

**What could happen.** A "cool theme" shared online could quietly turn off password hiding, so the user's next password appears on stream, and make KeyPulse start with Windows.

**Fix applied.** `SettingsStore.ImportProfile` keeps the local privacy and Windows-integration settings (password hiding, private apps, pause state, startup, start minimized, toggle shortcut, monitor selection) and takes only the look and behaviour from the file. Covered by the test `ImportedProfile_CannotTurnOffPasswordHidingOrEnableStartup`.

---

### SEC-004: Malformed settings or profiles could crash KeyPulse on every start

| | |
| --- | --- |
| **Severity** | Medium |
| **Confidence** | Confirmed |
| **Category** | Improper Input Validation (OWASP A06:2025) |
| **Location** | `src/KeyPulse.Core/Storage/SettingsStore.cs` (before fix) |
| **Status** | Fixed |

**What was wrong.** Settings JSON was deserialized and used without validation: `"general": null`, enum numbers outside the defined range, or values like `fontSize: 1e9` and `maxHistoryCount: 2000000000` were accepted, and import had no size limit.

**What could happen.** A crafted profile could freeze the overlay or crash the app; because the broken settings were then saved, KeyPulse would crash again on every start until the user found and deleted the file.

**Fix applied.** New `SettingsSanitizer` rebuilds missing sections, resets unknown enum values, clamps every number to a safe range, caps list and text lengths, and is applied on load and import. Profiles over 1 MB are rejected. Five regression tests cover null sections, extreme values, unknown enums, oversized input and corrupt files.

---

### SEC-005: DLL planting when run from a shared folder such as Downloads

| | |
| --- | --- |
| **Severity** | Medium |
| **Confidence** | Likely (pre-fix exploit path not reproduced; fix verified) |
| **Category** | Uncontrolled Search Path Element, CWE-427 (OWASP A08:2025) |
| **Location** | `src/KeyPulse.Audio/PolyphonicSoundEngine.cs:197`, NAudio.WinMM imports, installer start-up |
| **Status** | Fixed |

**What was wrong.** `winmm.dll` is not a Windows "known DLL". .NET resolves `[DllImport("winmm.dll")]` by trying the application's folder first, and the installer is normally run straight from Downloads, where a malicious `winmm.dll` could already be waiting from an earlier drive-by download.

**What could happen.** The planted DLL would run inside KeyPulse with the user's rights, including access to every keystroke.

**Fix applied.** Both executables now call `SetDllDirectory("")`, `SetDefaultDllDirectories(SYSTEM32)` and the *prefer System32 images* / *no remote images* process mitigation from a module initializer before anything else loads. Our assemblies carry `DefaultDllImportSearchPaths(System32)`, and NAudio's imports are pinned to System32 with a `DllImportResolver`. Verified: with a copy of `winmm.dll` placed next to `KeyPulse.exe`, the running process loads `C:\Windows\System32\winmm.dll`.

---

### SEC-006: Slow process lookup inside the keyboard hook

| | |
| --- | --- |
| **Severity** | Low |
| **Confidence** | Likely |
| **Category** | Security Misconfiguration / availability (OWASP A02:2025) |
| **Location** | `src/KeyPulse.Windows/DisplayMonitorService.cs:111-126` |
| **Status** | Fixed |

**What was wrong.** Every key press called `Process.GetProcessById(...).ProcessName` inside the low-level hook. Windows silently removes low-level hooks that repeatedly exceed `LowLevelHooksTimeout`, and slow hooks add input lag system-wide.

**What could happen.** Under load the hook could be dropped, so KeyPulse stops showing keys, including the pause shortcut no longer working, without any error.

**Fix applied.** The foreground process name is cached per process ID for 3 seconds.

---

### SEC-007: Installer force-closed any process named "KeyPulse"

| | |
| --- | --- |
| **Severity** | Low |
| **Confidence** | Confirmed |
| **Category** | Insecure Design (OWASP A06:2025) |
| **Location** | `src/KeyPulse.Installer/InstallEngine.cs:147-161` (before fix) |
| **Status** | Fixed |

**What was wrong / what could happen.** Install and uninstall killed every process named `KeyPulse`, whatever program it was, losing that program's unsaved work.

**Fix applied.** Only processes whose executable is `<install folder>\KeyPulse.exe` are closed.

---

### SEC-008: Release executables are not code-signed

| | |
| --- | --- |
| **Severity** | Low |
| **Confidence** | Confirmed |
| **Category** | Software and Data Integrity Failures (OWASP A08:2025) |
| **Location** | Release process |
| **Status** | Partially fixed (needs your action) |

**What is wrong.** Users can't tell a genuine `KeyPulseSetup.exe` from a repackaged one, and SmartScreen shows a warning.

**What could happen.** Someone could redistribute a trojanised "KeyPulse" on another site; a keystroke tool is an attractive disguise for a keylogger.

**Fix applied.** `release.yml` builds releases only in GitHub Actions from a tag, publishes `SHA256SUMS.txt`, and creates a signed build-provenance attestation (`gh attestation verify`). Authenticode signing needs a certificate only the owner can obtain (see *Actions required from you*).

---

### SEC-009: No dependency pinning or automated updates

| | |
| --- | --- |
| **Severity** | Info |
| **Confidence** | Confirmed |
| **Category** | Software Supply Chain Failures (OWASP A03:2025) |
| **Location** | Repository configuration |
| **Status** | Fixed |

**Fix applied.** `Directory.Build.props` enables NuGet lock files (restored in locked mode on CI) and fails the build on moderate-or-worse NuGet vulnerabilities. Dependabot updates NuGet packages and GitHub Actions weekly; all Actions are pinned to commit SHAs; workflows run with read-only tokens except the release job; CodeQL scans every push and weekly.

## What is already done well

- **No network code at all**, so no telemetry, update or API attack surface. Keep it that way (CONTRIBUTING.md makes this a rule).
- **Keystrokes are never written to disk.** The diagnostics list keeps the last 35 events in memory only, and only while the Studio window is open.
- **Per-user install** to `%LOCALAPPDATA%\Programs` with no admin rights or UAC elevation.
- **Quoted paths** in the `Run` key and uninstall strings (no unquoted-path hijack).
- **Overlays are click-through and never take focus**, so they can't capture input meant for other windows.
- **Safe JSON**: System.Text.Json into plain classes, with no polymorphic type handling.
- **Atomic settings writes** (write to `.tmp`, then move).
- No secrets in the repository; NuGet audit found no vulnerable packages.

## Not covered

- No dynamic fuzzing or penetration testing; findings come from code review plus targeted runtime checks.
- Third-party code (NAudio, .NET runtime, WPF) was not reviewed beyond how KeyPulse calls it.
- The .NET host (`apphost`) start-up sequence runs before our module initializer and is outside our control.
- Password fields in browsers and UWP/WinUI apps can't be detected with Win32 styles (documented to users).
- The self-contained build flavour was not re-tested after these changes.

## Keeping it secure

- [x] CodeQL on every push and weekly
- [x] Dependabot for NuGet and GitHub Actions
- [x] NuGet vulnerability audit fails the build
- [ ] Enable GitHub secret scanning and push protection (*Settings > Code security*); free for public repositories
- [ ] Code-sign releases
- [ ] Re-run this audit before each major release, and whenever the installer, hooks or settings import change

---

*A code review lowers risk but cannot prove an application is free of vulnerabilities.*
