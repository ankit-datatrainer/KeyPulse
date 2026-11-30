# Contributing to KeyPulse

Thanks for wanting to help! KeyPulse is a community project, and every bug report, idea, translation, design tweak and pull request makes it better. You don't need to be a C# expert: plenty of useful work needs no code at all.

## Ways to help

- **Report a bug**: [open a bug report](../../issues/new?template=bug_report.yml). A screenshot or a short clip of the overlay helps a lot.
- **Suggest a feature**: [open a feature request](../../issues/new?template=feature_request.yml).
- **Improve the docs**: typos, clearer wording and better screenshots are always welcome.
- **Design**: new keycap styles, mouse skins, sound profiles and colour presets.
- **Code**: look for issues labelled [`good first issue`](../../labels/good%20first%20issue) or [`help wanted`](../../labels/help%20wanted).

Not sure where to start? Open a [discussion](../../discussions) or an issue and ask.

## Set up your machine

You need:

- Windows 10 or 11 (64-bit)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2022+, JetBrains Rider or VS Code with the C# Dev Kit (any of them)

```powershell
git clone https://github.com/<your-username>/KeyPulse.git
cd KeyPulse
dotnet build ShowKey.slnx
dotnet test tests/KeyPulse.Core.Tests/KeyPulse.Core.Tests.csproj
dotnet run --project src/KeyPulse.App
```

To build the release executables and the installer into `dist\`:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-release.ps1
```

## Project layout

| Folder | What lives there |
| --- | --- |
| `src/KeyPulse.Core` | Key engine, filters, smart captions, themes and settings (no Windows UI code, fully unit-tested) |
| `src/KeyPulse.Audio` | Procedural keyboard sounds and the low-latency mixer |
| `src/KeyPulse.Windows` | Win32 keyboard and mouse hooks, monitor detection, startup and process hardening |
| `src/KeyPulse.App` | WPF Studio window, on-screen overlays, keycap and mouse renderers, tray icon |
| `src/KeyPulse.Installer` | Per-user installer and uninstaller |
| `tests/KeyPulse.Core.Tests` | xUnit tests |

## Pull request checklist

1. **Fork** the repository and create a branch: `git checkout -b feat/short-description`.
2. Keep the change focused: one feature or fix per pull request.
3. `dotnet build` passes with **no warnings**, and `dotnet test` passes.
4. Add or update tests for engine and settings changes in `KeyPulse.Core`.
5. For visual changes, add a before/after screenshot or GIF to the pull request.
6. Write commit messages in the imperative: `Add dashed mouse skin`, `Fix overlay flicker on DPI change`.

## Ground rules for code

- **Privacy first.** KeyPulse must never send data over the network or write keystrokes to disk. Pull requests that add either will not be merged.
- **Battery matters.** No timers or animations running while nothing is on screen. Prefer event-driven updates.
- **Validate settings.** New settings need a safe default and a range in `SettingsSanitizer`, so a hand-edited or shared profile can't crash the app.
- **System DLLs from System32.** New `[DllImport]`s go in projects that carry `DefaultDllImportSearchPaths(System32)`.
- Follow the existing style (`.editorconfig`): file-scoped namespaces, nullable enabled, small focused methods.

## Security issues

Please **don't** report security problems in public issues. See [SECURITY.md](SECURITY.md).

## Code of conduct

Everyone taking part is expected to follow our [Code of Conduct](CODE_OF_CONDUCT.md). Be kind, be patient, assume good intent.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
