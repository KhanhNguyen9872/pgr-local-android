# PGR 4.9.1 Local Server (Android arm64)

Standalone local server and Android (`arm64-v8a`) client build for offline play.

![PGR 4.9.1 Local Server](https://raw.githubusercontent.com/KhanhNguyen9872/pgr-local-android/media/preview.jpg)

## Requirements

- Android `arm64-v8a` device (Android 7.0 or newer, no root required)
- ~45 GB free storage
- ZArchiver or SAI (to install `.xapk`)

## Downloads

Download both files from [Releases](https://github.com/KhanhNguyen9872/pgr-local-android/releases/latest):

- `PGR_Local_Server_4.9.1_Global_EN_Signed.apk` (Local Server & GM panel)
- `PGR_Global_4.9.1_arm64_Offline_Signed.xapk` (Game client, `arm64-v8a`)

## Setup

1. Uninstall any existing Play Store version of `com.kurogame.gplay.punishing.grayraven.en` before installing.
2. Install `PGR_Local_Server_4.9.1_Global_EN_Signed.apk`.
3. Install `PGR_Global_4.9.1_arm64_Offline_Signed.xapk` using ZArchiver or SAI.
4. Set the Local Server app battery usage to **Unrestricted** and allow **Display over other apps** (optional, for the floating GM button).
5. Open the Local Server app and start the server (`127.0.0.1:32750` / `127.0.0.1:2335`).
6. Keep internet ON for the first launch only to download game data (~42 GB). Once finished, sign in via Guest or any username/password.
7. After the initial data download is complete, the game works offline or online without further downloads.

## GM Panel & Save Backup

- Tap the floating GM button in-game or open `http://127.0.0.1:32750/gm` in a browser.
- Use `/help` in chat for in-game commands.
- Use the Save Export/Import option inside the Local Server app to back up your progress.
