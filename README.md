# PGR 4.9.1 Local Server (Android arm64)

Standalone local server and Android (`arm64-v8a`) client build for offline play.

![PGR 4.9.1 Local Server](https://raw.githubusercontent.com/KhanhNguyen9872/pgr-local-android/media/preview.jpg)

## Requirements

- Android `arm64-v8a` device (Android 7.0 or newer, no root required)
- ~45 GB free storage

## Downloads

Download both APK files from [Releases](https://github.com/KhanhNguyen9872/pgr-local-android/releases/latest):

- `PGR_Local_Server_4.9.1_Global.apk` (Local Server & GM panel, `arm64-v8a`)
- `PGR_Global_4.9.1_arm64_Offline.apk` (Standalone game client, `arm64-v8a`)

## Setup

1. Uninstall any existing Play Store version of `com.kurogame.gplay.punishing.grayraven.en` before installing.
2. Install `PGR_Local_Server_4.9.1_Global.apk`.
3. Install `PGR_Global_4.9.1_arm64_Offline.apk` directly.
4. Set the Local Server app battery usage to **Unrestricted** and allow **Display over other apps** (optional, for the floating GM button).
5. Open the Local Server app and start the server (`127.0.0.1:32750` / `127.0.0.1:2335`).
6. Keep internet ON for the first launch only to download game data (~42 GB). Once finished, sign in via Guest or any username/password.
7. After the initial data download is complete, the game works offline or online without further downloads.

## Troubleshooting

- If your device installer (such as Vivo / OriginOS / FuntouchOS V-Appstore) blocks an APK opened from Chrome with a missing developer certificate or security warning, open the APK from your device's built-in **Files** app instead of the browser, disable cloud/security install checks, or turn off **Play Protect**.
- If the system package installer still rejects self-signed APKs on Android 15/16 devices, install via **ADB** (`adb install`) or via **Shizuku** using **Install with Options** or **ZArchiver** (set to **Shizuku** mode). Avoid legacy `SAI 4.5` on Android 16 (may fail with `INSTALL_FAILED_CONTAINER_ERROR` `res=-18`).
- On Android 11+, allow "Install unknown apps" for the File Manager you use to open the `.apk` files.

## GM Panel & Save Backup

- Tap the floating GM button in-game or open `http://127.0.0.1:32750/gm` in a browser.
- Use `/help` in chat for in-game commands.
- Use the Save Export/Import option inside the Local Server app to back up your progress.
