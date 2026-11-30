# Security Policy

KeyPulse sees every key you press, so we treat security and privacy as features, not afterthoughts.

## How KeyPulse handles your input

- **Nothing leaves your PC.** KeyPulse has no network code: no telemetry, no analytics, no update pings, no accounts.
- **Nothing is written to disk.** Keystrokes are drawn on screen and then forgotten. The only file KeyPulse writes is your settings file, `%APPDATA%\KeyPulse\settings.json`, which holds colours and options, never what you typed.
- **Passwords are hidden.** With *Hide Passwords* on (the default), keys are not shown while you type in a classic Windows password box, in Windows sign-in, UAC and lock-screen prompts, or in any app on the *Private Apps* list (KeePass, KeePassXC, 1Password, Bitwarden and other password managers out of the box).
- **Shared profiles can't weaken your privacy.** Importing a profile changes only the look and behaviour. It can't switch off password hiding, edit your private-apps list or add KeyPulse to Windows startup.
- **Hardened against DLL planting.** KeyPulse and its installer load Windows system DLLs from `System32` only, even when run from the Downloads folder.
- **Safe uninstall.** The uninstaller deletes only the files it installed, and only removes the folder if nothing else is in it.

> **Limitation:** password fields inside web browsers and some modern apps don't tell Windows they are password fields. Before typing a password while recording or streaming, press the pause shortcut (**Shift + F10** by default) or add the app to *Private Apps*.

## Supported versions

| Version | Supported |
| ------- | --------- |
| 2.3.x   | Yes       |
| < 2.3   | No, please update |

## Reporting a vulnerability

**Please don't open a public issue for security problems.**

Report privately through GitHub: go to the repository's **Security** tab and click **Report a vulnerability**. Include:

- what the problem is and where (file and line if you know it),
- steps to reproduce, or a proof of concept,
- what an attacker could do with it.

What to expect:

- an acknowledgement within **3 days**,
- an assessment and a plan within **10 days**,
- a fix released as quickly as the severity requires, with credit to you in the release notes (unless you'd rather stay anonymous).

## Verifying downloads

Every release is built by GitHub Actions from a tagged commit, and ships with:

- `SHA256SUMS.txt`: compare with `Get-FileHash .\KeyPulseSetup.exe -Algorithm SHA256`
- a signed build-provenance attestation: `gh attestation verify .\KeyPulseSetup.exe --repo ankit-datatrainer/KeyPulse`

Only download KeyPulse from this repository's **Releases** page.

The latest security review is in [SECURITY-AUDIT.md](SECURITY-AUDIT.md).
