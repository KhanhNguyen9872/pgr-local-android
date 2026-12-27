# Architecture

`PGR Local Server (Android arm64)` packages a local HTTP/SDK server (`127.0.0.1:32750`) and game TCP server (`127.0.0.1:2335`) into a standalone non-root Android host app.

## Components

| Path | Role |
|------|------|
| `src/HostEnhancer/HostControls.cs` | UI enhancements woven into `PgrPhoneHost.dll`: 5-language switcher (`en`, `vi`, `id`, `zh`, `ja`), server stop/start, overlay keep-alive toggle, Resource CDN switcher (`7.0.0`), Event Schedule toggle, GitHub link, and Save Manager Reset (`CONFIRM`). |
| `src/PatchHost70/` | Mono.Cecil IL weaver that injects `HostControls` into `PgrPhoneHost.dll` and patches `PgrRuntime.dll` markers (`.ready-v72`, version string, `Session::get_player()` call). |
| `src/WebGM/` | Local browser GM panel served at `http://127.0.0.1:32750/gm`. |
| `scripts/` | Python Local Server APK packaging, AXML string-pool patching, and verification scripts. |
