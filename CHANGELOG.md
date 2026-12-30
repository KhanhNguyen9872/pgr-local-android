# Changelog

All notable player-facing changes to **PGR Local Server (Android arm64)** are documented here.

## v7.0.0 — Quiet Mode, SQLite Optimization, Guild P2P & CDN Mirror Fix

### Changed
- **Disabled all background logging** in the `7.0.0` Local Server host (`PgrRuntime.dll`, `PgrPhoneHost.dll`, `HostControls*.cs`): silenced `Android.Util.Log`, `Bridge.AndroidLog`, `LocalServerService.Trace`, set `ASCNET_FILE_LOG=0`, removed `bridge-error.txt` dumping, and defaulted `VerboseLevel` to `Silent` (also enforced on upgrade by the Android SQLite layer).
- **SQLite save optimization (`server-pack-7.0.0.zip`)**: enabled `WAL` + `synchronous=NORMAL` + `busy_timeout=5000`, added SHA-256 skip-unchanged writes, pooled JSON serialization buffers, and batched write-behind commits flushed on server stop, OTA restart, Save Manager actions, and process exit.
- **Removed eager startup mirror prewarming** in `PackStreamController` so offline launches do not issue 31 background HTTP probes.
- **Flush pending saves before Save Manager actions, server stop, and OTA restart** in `HostEnhancer`.

### Fixed
- **Custom CDN fresh-install fix:** shipped static CDN mirror assets under `resources/Configs/OfflineMirror/` in `server-pack-7.0.0.zip` (and updated `scripts/verify_700_apk.py` checks) so fresh installs of the thin APK work out of the box with the preserved mirror CDN without overwriting user flags.
- **Upstream sync (`d092a5e`)**: updated `server-pack-7.0.0.zip` and bundled `libascnet_p2p.so` with Relink co-op fixes, Guild P2P sync/dorm/invites/rankings, War Zone level-bracket & taint cleanup, and Phantom Pain Cage reconnect fixes.

## v7.0.0 — Unbundled Thin Local Server Host (~87 MB)

### Changed
- **Unbundled the InfiniteLoop Server Core from `PGR_Local_Server_7.0.0_Global.apk`** (APK shrunk from ~152 MB to ~87 MB): `assets/pc-server.zip` now contains only the 4 tiny host bootstrap files (`2.1 KB`) and `AscNet*.dll` slots in `libassembly-store.so` hold empty `1.5 KB` stubs.
- On first launch, the app automatically downloads `server-pack-7.0.0.zip` (~62 MB), verifies SHA-256, extracts to app storage, preloads all 5 assemblies, and hot-starts the server immediately without restarting.
- Upgrading the thin APK preserves the downloaded Server Core and user save data.

## v7.0.0 — Online P2P Multiplayer (Shared InfiniteLoop Network)

### Added
- **Online P2P (Multiplayer) card (`v7.0.0` only, OFF by default)** — bundles `libascnet_p2p.so` (arm64-v8a, 16 KiB aligned) built from `AscNet.P2P` to join the shared InfiniteLoop P2P network without root (World/Recruit chat, Friends, Guild, Rankings, BigWorld & Relink Co-op).
- Live P2P status line in **Server Status** (`Off` / `Connecting...` / `Connected (N)`), plus Node ID, synthetic UID, peer count, and automatic shutdown on disable/stop/reset/OTA restart.
- Added SQLite/SqlSugar persistence for P2P outbound friend, mentor, and guild applications in `P2PBridge.cs`.

## v7.0.0 & v4.9.1 — In-App Updates, Server Core OTA & Upstream Sync

### Added
- **App Updates card** with automatic SHA-256 checking and direct in-app APK self-update (using Android's `PackageInstaller`) on both `v7.0.0` and `v4.9.1`.
- **Two-tier Server Core OTA updates (`v7.0.0` only)** — downloads `server-pack-7.0.0.zip`, verifies SHA-256, updates server assemblies and tables while keeping saves and settings intact, and hot-loads them on next launch with automatic rollback on boot failure.
- Added `scripts/build_server_pack_700.py` and `.sha256` sidecar generation to release packaging.

### Updated
- Merged upstream InfiniteLoop `96c7d3a` into `v7.0.0` (Chaos affection story, Norman Revival Plan PreFight buffs, Relink co-op & loading improvements, and World/Recruit chat history replay) with SQLite/SqlSugar guards preserved.

## v7.0.0 & v4.9.1 — Multi-Language, Stability & Upstream Sync

### Added
- **Language selector** supporting English, Tiếng Việt, Bahasa Indonesia, 中文, and 日本語. Auto-detects the device language (with English fallback) and switches live without restarting the app.
- **Event Schedule toggle** to reopen expired 2026 events included in the version data (off by default; relogin in-game to apply).
- **Reset Current Save** inside **Save Manager** with typed `CONFIRM` prompt and automatic backup.
- **Resource CDN switcher** (`7.0.0` only) between the preserved mirror CDN and Kuro Official CDN.
- **Stop / Start Server**, **Hide / Show Floating Button** (with keep-alive warning dialog), **Open GM Web in Browser**, and GitHub link button.
- Published the **Local Server app** source code, IL weaver, web GM panel, and packaging scripts in a clean repository structure.

### Fixed
- Fixed an app freeze ("Not Responding") during startup caused by uncancelled UI refresh callbacks.
- Merged upstream InfiniteLoop `e9b1067` (PR #108) server improvements into `7.0.0` (Guild, Dorm, Chat, Friends, Mentor, and notice alias handling) with SQLite/SqlSugar guards.
- Fixed Stage 45-27 ("Tree of Life") and Chapter 45 progression on `7.0.0`.
- Fixed item max-grant limits, post-login blurry screen hang, Honor Level EXP cap, Simulated Battlefield sweep EXP, shop unlocks, Shard Shop tabs, Meta-Build presets, and the 7.0 Music Player.
- Fixed second-launch crash and reduced APK size by keeping `arm64-v8a` libraries only.
