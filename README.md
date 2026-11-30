<div align="center">

<img src="docs/images/logo.png" alt="KeyPulse logo" width="112" height="112">

# KeyPulse

### Show your keystrokes and mouse clicks on screen. Free and open source, for Windows.

The keystroke visualizer for **screencasts, coding tutorials, live streams, presentations and pair programming**.
Every shortcut you press appears as a clean on-screen keycap, so your audience never has to ask *"what did you just press?"*

[![Latest release](https://img.shields.io/github/v/release/ankit-datatrainer/KeyPulse?style=flat-square&color=FFC700&label=release)](https://github.com/ankit-datatrainer/KeyPulse/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ankit-datatrainer/KeyPulse/total?style=flat-square&color=5CF1A4)](https://github.com/ankit-datatrainer/KeyPulse/releases)
[![CI](https://img.shields.io/github/actions/workflow/status/ankit-datatrainer/KeyPulse/ci.yml?branch=main&style=flat-square&label=build)](https://github.com/ankit-datatrainer/KeyPulse/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/ankit-datatrainer/KeyPulse/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/ankit-datatrainer/KeyPulse/actions/workflows/codeql.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-69D3FA?style=flat-square)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows)](#-download)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com)
[![Stars](https://img.shields.io/github/stars/ankit-datatrainer/KeyPulse?style=flat-square&color=EF6B32)](https://github.com/ankit-datatrainer/KeyPulse/stargazers)

[**Download**](#-download) · [Features](#-features) · [Quick start](#-quick-start) · [Privacy](#-privacy--security) · [Build from source](#-build-from-source) · [Contributing](#-contributing)

<img src="docs/images/studio-dashboard.png" alt="KeyPulse Studio showing a live preview of Ctrl + Shift + P with the Command Palette caption" width="860">

</div>

---

## ✨ Why KeyPulse?

- 🎹 **Every key, beautifully.** Keyboard shortcuts, mouse clicks, scrolls and drags shown as crisp keycaps in a horizontal row.
- 🧠 **Smart captions.** `Ctrl + Shift + P` becomes *Command Palette*, `Win + Shift + S` becomes *Snipping Tool*. 40+ built-in captions, plus your own per app.
- 🖱️ **Mouse highlight skins.** Ring, Spotlight, Solid, Double Ring, Target, Squircle and Dashed, with click ripples and a separate right-click colour.
- 🎨 **13 keycap styles.** Elevated, Plastic, Outlined, Minimal Pill, Color Block, Isometric, Laptop, Low-Profile, PBT, Ergonomic, Mechanical, RGB and more, with adjustable transparency.
- 🔊 **Mechanical keyboard sounds.** Cherry MX Blue, Brown and Red, Holy Panda, Typewriter, ASMR. All synthesized, nothing to download.
- 🖥️ **Multi-monitor and high-DPI ready.** Choose a screen, follow the cursor, follow the active window, or show on all displays.
- 🔒 **Private by design.** No internet access, no telemetry, nothing saved. Passwords are hidden automatically.
- 🪶 **Tiny and battery friendly.** About 1 MB download. Uses no CPU while you're not typing.

## 📥 Download

1. Go to the [**latest release**](https://github.com/ankit-datatrainer/KeyPulse/releases/latest).
2. Download **`KeyPulseSetup.exe`** and run it. No admin rights needed; it installs for your user only.
3. Press any key. That's it.

Prefer no installer? Download **`KeyPulse.exe`** and run it from any folder.

> **Requirements:** Windows 10 or 11 (64-bit) and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). If the runtime is missing, Windows offers to install it the first time you start KeyPulse.

<details>
<summary><b>Windows says "Windows protected your PC". Is that safe?</b></summary>

KeyPulse is new and not yet code-signed, so Microsoft SmartScreen doesn't recognise it. Click **More info**, then **Run anyway**.
You can check that your copy is genuine first: every release lists SHA-256 checksums and a build-provenance attestation that proves it was built from this repository by GitHub Actions. See [Verifying downloads](SECURITY.md#verifying-downloads).
</details>

## 🚀 Quick start

| Action | How |
| --- | --- |
| Pause or resume the overlay | **Shift + F10** (change it in *Dashboard*) |
| Open KeyPulse Studio | Double-click the tray icon |
| Pick a ready-made look | *Dashboard > One-click presets* |
| Keys go vertical instead of horizontal | *Filters & History > History Layout Direction* |
| Show only shortcuts, not every letter | *Filters & History > Hotkeys only* |
| Make keys more or less see-through | *Keycaps & Styles > Transparency* |
| Highlight the mouse cursor | *Mouse & Cursor > Always Highlight Cursor* |
| Share your look with others | *Profiles & Diagnostics > Export* |

**Recording with OBS?** Use a **Display Capture** source. The overlay is a transparent window on top of everything, so it is captured with your screen. Window Capture of a single app won't include it.

## 🎛️ Features

<table>
<tr>
<td width="50%" valign="top">

### Keystrokes
- Every key: modifiers, F1-F24, numpad, media keys
- Combos grouped into one card, with a ×2 / ×3 repeat counter
- Row or column history of up to 12 recent combos
- Filters: everything, hotkeys only, or a custom key picker
- Smart captions with app-specific rules (`code.exe`, `chrome.exe`, ...)
- Icon, short or full key names, with shift symbols (`! @ #`)

</td>
<td width="50%" valign="top">

### Mouse
- 7 highlight skins with size, opacity and line thickness
- Separate colours for left and right click
- Click ripple, drag and scroll indicators
- 5 animated click indicators
- Clicks can join the key stream (`Ctrl + Click`)
- Pixel-exact on every monitor and display scale

</td>
</tr>
<tr>
<td valign="top">

### Style
- 13 keycap styles, 14 colour palettes and a randomizer
- 6 entrance animations, including Popcorn and Blur
- Keycap and backdrop opacity, rounded corners, borders
- Light and dark Studio themes
- 9 positions on screen with custom margins

</td>
<td valign="top">

### System
- Per-monitor targeting with an interactive monitor map
- Global pause shortcut and system-tray controls
- Launch on startup, start minimized
- Import and export profiles as JSON
- Mechanical keyboard sounds with volume and pitch variation

</td>
</tr>
</table>

<div align="center">
<img src="docs/images/studio-mouse.png" alt="Mouse highlight skins in KeyPulse Studio" width="49%">
<img src="docs/images/studio-keycaps.png" alt="Keycap styles in KeyPulse Studio" width="49%">
</div>

## 🔒 Privacy & security

A keystroke visualizer sees everything you type, so KeyPulse is built to deserve that trust:

- **Offline, always.** KeyPulse contains no network code: no telemetry, no analytics, no accounts, no update checks.
- **Nothing is recorded.** Keys are drawn and then forgotten. Only your settings (colours and options) are saved.
- **Passwords stay hidden.** Keys aren't shown in Windows password boxes, sign-in, UAC and lock-screen prompts, or password managers (KeePass, KeePassXC, 1Password, Bitwarden and more). Add your own apps under *Dashboard > Private Apps*.
- **Shared profiles are safe.** Imported profiles are validated and can't turn off password hiding or add KeyPulse to startup.
- **Hardened builds.** Protected against DLL planting, built and checksummed by GitHub Actions, scanned by CodeQL, with dependencies kept current by Dependabot.

> Password fields inside web browsers don't identify themselves to Windows. Press **Shift + F10** to pause before typing a password while recording.

Read the full [Security Policy](SECURITY.md) and the latest [security audit](SECURITY-AUDIT.md). Found a problem? Please [report it privately](https://github.com/ankit-datatrainer/KeyPulse/security/advisories/new).

## 🛠️ Build from source

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/ankit-datatrainer/KeyPulse.git
cd KeyPulse
dotnet run --project src/KeyPulse.App
```

Build the release executables and installer into `dist\` (runs the tests first):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-release.ps1
```

Add `-SelfContained` to bundle the .NET runtime (about 75 MB, runs on a PC with nothing installed).

<details>
<summary><b>Project structure</b></summary>

| Project | Purpose |
| --- | --- |
| `src/KeyPulse.Core` | Key engine, filters, smart captions, themes and settings (unit-tested) |
| `src/KeyPulse.Audio` | Procedural keyboard sounds and the low-latency mixer |
| `src/KeyPulse.Windows` | Win32 keyboard and mouse hooks, monitor detection, process hardening |
| `src/KeyPulse.App` | WPF Studio, transparent overlays, keycap and mouse renderers, tray icon |
| `src/KeyPulse.Installer` | Per-user installer and uninstaller |
| `tests/KeyPulse.Core.Tests` | xUnit tests |

Built with .NET 10, WPF and [NAudio](https://github.com/naudio/NAudio).
</details>

## 🤝 Contributing

Contributions of every size are welcome: bug reports, ideas, docs, new keycap styles, sound profiles and code.

1. Read the [Contributing guide](CONTRIBUTING.md).
2. Pick an issue labelled [`good first issue`](https://github.com/ankit-datatrainer/KeyPulse/labels/good%20first%20issue) or open your own.
3. Fork, branch, and open a pull request.

Please follow our [Code of Conduct](CODE_OF_CONDUCT.md).

**If KeyPulse helps you, please give it a ⭐ star.** It helps other people find the project.

## ❓ FAQ

<details>
<summary><b>How do I show my keystrokes on screen in Windows?</b></summary>

Install KeyPulse and press any key. Your keystrokes and shortcuts appear at the bottom of the screen, on top of every app. Change the position, size and style in KeyPulse Studio.
</details>

<details>
<summary><b>Does KeyPulse work with OBS, Streamlabs, Zoom, Teams or PowerPoint?</b></summary>

Yes. Anything that captures or shares your whole screen shows the overlay. In OBS, use *Display Capture*. In Zoom or Teams, share your entire screen rather than a single window.
</details>

<details>
<summary><b>Is KeyPulse a keylogger?</b></summary>

No. It uses the same Windows keyboard hook as any shortcut or overlay app, but it never saves, sends or logs what you type. The code is open, so you can check: there is no network or file-writing code for keystrokes anywhere.
</details>

<details>
<summary><b>Is it free? Is there a Pro version?</b></summary>

KeyPulse is completely free and open source under the MIT License. Every feature is included.
</details>

<details>
<summary><b>How do I uninstall it?</b></summary>

Use *Windows Settings > Apps > Installed apps > KeyPulse > Uninstall*. Your settings stay in `%APPDATA%\KeyPulse` in case you come back; delete that folder to remove them too.
</details>

<details>
<summary><b>Does it slow down my PC or drain my battery?</b></summary>

No. KeyPulse does nothing at all between keystrokes: no timers, no animations, no CPU use. The audio device is only open while a sound is playing.
</details>

## 📄 License

[MIT](LICENSE) © KeyPulse contributors. Free for personal and commercial use.

<div align="center">
<sub>Keywords: keystroke visualizer, show keys on screen, key display, keyboard overlay, screencast keys, mouse click highlighter, cursor highlight, key viewer for Windows, Carnac / KeyCastr / Keyviz alternative, OBS keyboard overlay.</sub>
</div>
