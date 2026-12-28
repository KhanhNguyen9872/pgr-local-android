# PGR Local Server (Android arm64)

[![Platform](https://img.shields.io/badge/Platform-Android%20arm64--v8a-3DDC84?logo=android&logoColor=white)](https://github.com/KhanhNguyen9872/pgr-local-android/releases)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](src/PgrLocalAndroid.sln)
[![License](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Languages](https://img.shields.io/badge/UI-EN%20%7C%20VI%20%7C%20ID%20%7C%20ZH%20%7C%20JA-orange)](#features)

> [!IMPORTANT]
> **This is a fan-made, 100% free, non-commercial preservation project.**
> - There are **no fees, no paid keys, and no paywalls**. If anyone charged you to download, install, or play this project, you were scammed.
> - Source code for the **Local Server app** UI enhancements, IL weaver, web GM panel, **offline client patcher script (`4.9.1` & `7.0.0`)**, and packaging scripts is published in this repository with **no game assets or compiled binaries committed in git**.
> - **This project is NOT part of or affiliated with [InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** (nor Kuro Games). It is an independent fan-made Android project built on top of InfiniteLoop's upstream server (a branch of **[AscNet](https://github.com/rafi1212122/AscNet)**). Full credit for the upstream server goes to their respective authors and contributors.
> - Provided as-is for personal offline play and archival purposes.

![PGR Local Server](https://raw.githubusercontent.com/KhanhNguyen9872/pgr-local-android/media/preview.jpg)

## Features

- **Online P2P Multiplayer (`v7.0.0`, opt-in)** — bundles the cross-compiled arm64 `AscNet.P2P` (`libascnet_p2p.so`) sidecar (OFF by default). Toggle on to join the shared InfiniteLoop P2P network for World/Recruit chat, Friends, Guild, Rankings, BigWorld, and Relink Co-op.
- **In-App Updates & Thin Host (`v7.0.0`)** — the `v7.0.0` Local Server APK no longer bundles the InfiniteLoop Server Core (~87 MB host only); on first launch it automatically downloads `server-pack-7.0.0.zip` (~62 MB), verifies SHA-256, and starts cleanly without restarting. Both `v7.0.0` and `v4.9.1` support SHA-256 checked in-app APK self-updates.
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

## Patching Your Own Offline Client APK (`v4.9.1` & `v7.0.0`)

If you prefer to patch your own official **Punishing: Gray Raven Global** `.xapk` or `.apk` (`v4.9.1` or `v7.0.0`) instead of downloading a pre-patched client APK, use the open-source [`scripts/patch_offline_apk.py`](scripts/patch_offline_apk.py) script (full guide in [`docs/PATCHING_CLIENT.md`](docs/PATCHING_CLIENT.md)):

```bash
# Output a signed .xapk (install with SAI / Virtual Space, no Java needed)
python scripts/patch_offline_apk.py official_pgr.xapk -o PGR_Offline_Patched.xapk --mode xapk \
  --build-tools "$ANDROID_HOME/build-tools/35.0.0" \
  --key testkey.pk8 --cert testkey.x509.pem

# Or merge into a single standalone .apk (requires Java + APKEditor JAR)
python scripts/patch_offline_apk.py official_pgr.xapk -o PGR_Offline_Patched.apk --mode apk \
  --apkeditor tools/APKEditor-1.4.9.jar \
  --build-tools "$ANDROID_HOME/build-tools/35.0.0" \
  --key testkey.pk8 --cert testkey.x509.pem
```

You can also pass your own Java keystore using `--ks`, `--ks-pass`, and `--ks-key-alias`. The script dynamically finds and patches `kr_sdk_config.json`, `XUrlPerfixConfig`, and all 4 offline network-check DEX methods on both `v4.9.1` and `v7.0.0`, verifies DEX integrity with `dexdump -c`, aligns to 16 KiB (`zipalign -f -P 16 4`), and signs with `apksigner` (`v1+v2+v3`).

## Repository Structure

```text
pgr-local-android/
├── .github/ISSUE_TEMPLATE/   # Bug report & feature request templates
├── docs/
│   ├── ARCHITECTURE.md       # Local Server host app components
│   ├── BUILDING.md           # Build instructions & environment variables
│   ├── DUAL_INSTALL.md       # Running alongside the official Play Store app
│   └── PATCHING_CLIENT.md    # Self-patch guide for v4.9.1 & v7.0.0 client APKs
├── scripts/
│   ├── patch_offline_apk.py  # Open-source v4.9.1 / v7.0.0 offline APK/XAPK patcher
│   ├── axml_arsc_patch.py    # Binary AndroidManifest / resources.arsc patcher
│   ├── build_server_pack_700.py  # v7.0.0 OTA Server Core zip + SHA-256 packager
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

> **Independent project:** This repository is **not part of, endorsed by, or affiliated with [InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** or Kuro Games. Please do **not** report issues specific to this Android packaging or patcher script to the upstream InfiniteLoop maintainers.

- Upstream server base: **[InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** ([Releases](https://github.com/reiserFSs/InfiniteLoop/releases) · [Discord](https://discord.gg/UVzx3rRkdK))
- Original server lineage: **[AscNet](https://github.com/rafi1212122/AscNet)**
- This repo's source code is licensed under [MIT](LICENSE) (original tooling & enhancements only; upstream server and third-party game assets/trademarks remain with their respective owners).

> **InfiniteLoop is free.** If anyone charged you to download it, to play, or for server access, you were scammed. Please refer to the official [InfiniteLoop repository](https://github.com/reiserFSs/InfiniteLoop) and its [releases](https://github.com/reiserFSs/InfiniteLoop/releases).
