# PGR Local Server (Android arm64)

> [!IMPORTANT]
> **This is a fan-made, 100% free, open-source, and strictly non-commercial project.**
> - There are **no fees, no paid keys, and no paywalls**. If anyone charged you to download, install, or play this project, you were scammed.
> - This is a fan-made Android packaging and offline preservation project built on top of **[InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** (a branch of **[AscNet](https://github.com/rafi1212122/AscNet)**). Full credit for the upstream server goes to their respective authors and contributors.
> - Provided as-is for personal offline play and archival purposes, with no affiliation to Kuro Games.

Standalone local server and Android (`arm64-v8a`) client builds for offline play and **long-term preservation**.

![PGR Local Server](https://raw.githubusercontent.com/KhanhNguyen9872/pgr-local-android/media/preview.jpg)

## About & Purpose

This repository exists for **long-term archival and preservation** of specific game versions alongside their matching resource sets.

When newer game updates are released, older client versions are often no longer served or stop working against updated resources and servers. Each release here pairs a standalone local server APK, its matching client APK, and archived versioned resource data so older builds remain installable and playable offline long after updates move on.

This is a **free, non-commercial fan archival project**.

## Based On & References

This project is based on **[InfiniteLoop](https://github.com/reiserFSs/InfiniteLoop)** ([Releases](https://github.com/reiserFSs/InfiniteLoop/releases) · [Discord](https://discord.gg/UVzx3rRkdK)), which is a branch of **[AscNet](https://github.com/rafi1212122/AscNet)**.

> **InfiniteLoop is free.** If anyone charged you to download it, to play, or for server access, you were scammed. Please refer to the official [InfiniteLoop repository](https://github.com/reiserFSs/InfiniteLoop) and its [releases](https://github.com/reiserFSs/InfiniteLoop/releases).

## Requirements

- Android `arm64-v8a` device (Android 7.0 or newer, no root required)
- ~50 GB free storage for `v7.0.0` (~45 GB for `v4.9.1`)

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

1. Uninstall any existing Play Store version of `com.kurogame.gplay.punishing.grayraven.en` before installing (or see [Running Alongside the Official Game](#running-alongside-the-official-game-dual-install) if you want to keep both installed).
2. Install `PGR_Local_Server_7.0.0_Global.apk`.
3. Install `PGR_Global_7.0.0_arm64_Offline.apk` directly.
4. Set the Local Server app battery usage to **Unrestricted** and allow **Display over other apps** (optional, for the floating GM button).
5. Open the Local Server app and start the server (`127.0.0.1:32750` / `127.0.0.1:2335`).
6. Keep internet ON for the first launch only to download game data. Once finished, sign in via Guest or any username/password.
7. After the initial data download is complete, the game works completely offline or online without further downloads.

## Running Alongside the Official Game (Dual Install)

Because the offline client keeps the original package name (`com.kurogame.gplay.punishing.grayraven.en`), Android will not let you install it directly next to the Play Store version in the same user space.

If you want to keep your official game and account untouched while playing the offline version:

- **Virtual Space / Android Sandbox (64-bit / `arm64-v8a`):** Install both `PGR_Local_Server_*.apk` and `PGR_Global_*_Offline.apk` inside a virtual space app (such as **Virtual Master**, **VMOS**, **Parallel Space (64-bit)**, or similar `arm64` sandbox). Keep both APKs inside the same virtual environment so the game can reach the local server on `127.0.0.1`.
- **Work Profile / Second Space / Multiple Users:** Alternatively, use your phone's built-in **Second Space**, **Secure Folder** (Samsung), **Multiple Users**, or a Work Profile manager (**Island** / **Shelter**) to install the offline client in a separate profile without uninstalling the Play Store version.

> Make sure the profile or virtual environment has enough free storage (~50 GB for `v7.0.0` / ~45 GB for `v4.9.1`).

## Troubleshooting

- If your device installer (such as Vivo / OriginOS / FuntouchOS V-Appstore) blocks an APK opened from Chrome with a missing developer certificate or security warning, open the APK from your device's built-in **Files** app instead of the browser, disable cloud/security install checks, or turn off **Play Protect**.
- If the system package installer still rejects self-signed APKs on Android 15/16 devices, install via **ADB** (`adb install`) or via **Shizuku** using **Install with Options** or **ZArchiver** (set to **Shizuku** mode). Avoid legacy `SAI 4.5` on Android 16 (may fail with `INSTALL_FAILED_CONTAINER_ERROR` `res=-18`).
- On Android 11+, allow "Install unknown apps" for the File Manager you use to open the `.apk` files.

## GM Panel & Save Backup

- Tap the floating GM button in-game or open `http://127.0.0.1:32750/gm` in a browser.
- Use `/help` in chat for in-game commands.
- Use the Save Export/Import option inside the Local Server app to back up your progress.
