# PGR Local Server (Android arm64)

[![Platform](https://img.shields.io/badge/Platform-Android%20arm64--v8a-3DDC84?logo=android&logoColor=white)](https://github.com/KhanhNguyen9872/pgr-local-android/releases)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](src/PgrLocalAndroid.sln)
[![License](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Languages](https://img.shields.io/badge/UI-EN%20%7C%20VI%20%7C%20ID%20%7C%20ZH%20%7C%20JA-orange)](#features)

> [!IMPORTANT]
> **This is a fan-made, 100% free, non-commercial preservation project.**
> - There are **no fees, no paid keys, and no paywalls**. If anyone charged you to download, install, or play this project, you were scammed.
> - Source code for the **Local Server app** UI enhancements, IL weaver, web GM panel, and packaging scripts is published in this repository with **no game assets or compiled binaries committed in git**.
> - Built on top of **[InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** (a branch of **[AscNet](https://github.com/rafi1212122/AscNet)**). Full credit for the upstream server goes to their respective authors and contributors.
> - Provided as-is for personal offline play and archival purposes, with no affiliation to Kuro Games.

![PGR Local Server](https://raw.githubusercontent.com/KhanhNguyen9872/pgr-local-android/media/preview.jpg)

## Features

- **5-Language UI** — English, Tiếng Việt, Bahasa Indonesia, 中文, and 日本語. Auto-detects device language (English fallback) and switches live without restarting.
- **Server Controls** — Start/Stop local server (`127.0.0.1:32750` / `127.0.0.1:2335`), Hide/Show floating keep-alive button, Open GM Web in Browser, and quick GitHub link.
- **Event Schedule Toggle** — optionally reopen expired 2026 events included in the game data (off by default).
- **Save Manager** — import/export PC `asc_net.db` saves, switch login character, export pre-import backup, and reset current save with typed `CONFIRM` prompt.
- **Resource CDN Switcher (`v7.0.0`)** — toggle between the preserved mirror CDN and Kuro Official CDN.

## Downloads & Archived Versions

### Latest (`v7.0.0`)

Download both APK files from [Latest Release](https://github.com/KhanhNguyen9872/pgr-local-android/releases/latest):

- `PGR_Local_Server_7.0.0_Global.apk` (Local Server & GM panel, `arm64-v8a`)
- `PGR_Global_7.0.0_arm64_Offline.apk` (Standalone game client, `arm64-v8a`)

### Archived (`v4.9.1`)

Download from [v4.9.1 Release](https://github.com/KhanhNguyen9872/pgr-local-android/releases/tag/v4.9.1):

- `PGR_Local_Server_4.9.1_Global.apk`
- `PGR_Global_4.9.1_arm64_Offline.apk`

> **Upgrading from `4.9.1` to `7.0.0`:** Back up your save first via **Save Manager**, then install both `7.0.0` APKs directly over `4.9.1`. Your existing local save is preserved and only new/updated version data is downloaded.

## Setup

1. Uninstall any existing Play Store version of `com.kurogame.gplay.punishing.grayraven.en` before installing (or see [`docs/DUAL_INSTALL.md`](docs/DUAL_INSTALL.md) if you want to keep both installed).
2. Install `PGR_Local_Server_7.0.0_Global.apk`.
3. Install `PGR_Global_7.0.0_arm64_Offline.apk` directly.
4. Set the Local Server app battery usage to **Unrestricted** and allow **Display over other apps** (optional, for the floating GM button and keep-alive).
5. Open the Local Server app and start the server (`127.0.0.1:32750` / `127.0.0.1:2335`).
6. Keep internet ON for the first launch only to download game data. Once finished, sign in via Guest or any username/password.
7. After the initial data download is complete, the game works completely offline or online without further downloads.

## Repository Structure

```text
pgr-local-android/
├── .github/ISSUE_TEMPLATE/   # Bug report & feature request templates
├── docs/
│   ├── ARCHITECTURE.md       # Local Server host app components
│   ├── BUILDING.md           # Build instructions & environment variables
│   └── DUAL_INSTALL.md       # Running alongside the official Play Store app
├── scripts/
│   ├── axml_arsc_patch.py    # Binary AndroidManifest / resources.arsc patcher
│   ├── build_700_apk.py      # v7.0.0 Local Server APK packager & signer
│   ├── build_491_iconfix_apk.py  # v4.9.1 Local Server APK backport packager
│   └── verify_700_apk.py     # Integrity, XALZ, zipalign & apksigner checks
├── src/
│   ├── PgrLocalAndroid.sln   # Visual Studio / .NET 8 solution
│   ├── HostEnhancer/         # UI enhancements & 5-language switcher
│   ├── PatchHost70/          # Mono.Cecil IL weaver for PgrPhoneHost / PgrRuntime
│   └── WebGM/                # Local browser GM panel (http://127.0.0.1:32750/gm)
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE
└── README.md
```

## Requirements

- Android `arm64-v8a` device (Android 7.0 or newer, no root required)
- ~50 GB free storage for `v7.0.0` (~45 GB for `v4.9.1`)

## Building From Source

See [`docs/BUILDING.md`](docs/BUILDING.md) for instructions on building `HostEnhancer`, `PatchHost70`, and packaging the Local Server APKs.

## Based On & References

- Upstream server base: **[InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** ([Releases](https://github.com/reiserFSs/InfiniteLoop/releases) · [Discord](https://discord.gg/UVzx3rRkdK))
- Original server lineage: **[AscNet](https://github.com/rafi1212122/AscNet)**
- This repo's source code is licensed under [MIT](LICENSE) (original tooling & enhancements only; upstream server and third-party game assets/trademarks remain with their respective owners).

> **InfiniteLoop is free.** If anyone charged you to download it, to play, or for server access, you were scammed. Please refer to the official [InfiniteLoop repository](https://github.com/reiserFSs/InfiniteLoop) and its [releases](https://github.com/reiserFSs/InfiniteLoop/releases).
