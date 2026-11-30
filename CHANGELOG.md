# Changelog

All notable changes to KeyPulse are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/).

## [2.3.0] - 2026-11-30

First open-source release.

### Added
- Mouse highlight skins: Ring, Spotlight, Solid, Double Ring, Target, Squircle and Dashed, with opacity, line thickness, a right-click colour and click ripples.
- Transparency controls: keycap opacity, backdrop opacity and an option to stop older keys fading.
- *Private Apps* list: keys typed in password managers (KeePass, KeePassXC, 1Password, Bitwarden and more) are never shown.
- Classic Windows password boxes are detected automatically and hidden.
- New app icon and a redesigned Studio and installer with light and dark themes.

### Changed
- Key history flows horizontally by default.
- Overlay animations are smooth: keys stay on screen between updates instead of being redrawn on every event.
- Much smaller download (about 1 MB) and no CPU use while idle.

### Fixed
- The mouse highlight now stays centred on the pointer on every monitor and display scale.

### Security
- The uninstaller only deletes the files it installed and never removes a folder that holds anything else.
- Installing into a drive root or a Windows system folder is refused; KeyPulse always gets its own folder.
- Imported profiles are validated, size-limited and can no longer switch off password hiding or enable startup.
- Damaged or hand-edited settings files can no longer crash KeyPulse on start.
- The app and installer load system DLLs from System32 only (DLL-planting protection).
- The installer only closes KeyPulse processes running from the install folder.
- Releases are built by GitHub Actions with SHA-256 checksums and build-provenance attestations.

See [SECURITY-AUDIT.md](SECURITY-AUDIT.md) for details.

[2.3.0]: https://github.com/ankit-datatrainer/KeyPulse/releases/tag/v2.3.0
