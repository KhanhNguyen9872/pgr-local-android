# Packaging & Verification Scripts

All scripts are configured via environment variables (see [`docs/BUILDING.md`](../docs/BUILDING.md)).

| Script | Purpose |
|--------|---------|
| `patch_offline_apk.py` | Open-source offline client patcher for official PGR Global **v4.9.1 & v7.0.0** `.xapk` / `.apk` (see [`docs/PATCHING_CLIENT.md`](../docs/PATCHING_CLIENT.md)). |
| `axml_arsc_patch.py` | Minimal binary Android XML (`AndroidManifest.xml`) and `resources.arsc` string-pool patcher. |
| `build_700_apk.py` | Packages, patches `AndroidManifest.xml` (`versionName=7.0.0`), embeds server DLLs & resources, aligns (`-P 16 4`), and signs `PGR_Local_Server_7.0.0_Global.apk`. |
| `build_491_iconfix_apk.py` | Backports `HostControls` (5 languages, Event Schedule, Save Reset, notification icon fix) onto the `4.9.1` Local Server APK. |
| `verify_700_apk.py` | Verifies outer/inner ZIP integrity, `arm64-v8a` libs, `374/374 XALZ` descriptors, `libxamarin-app.so` layout (zero overlaps), `zipalign -c -P 16 4`, `apksigner`, and `aapt2 badging`. |
