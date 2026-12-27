# Building From Source

This repository contains only the **Local Server app** source code, packaging scripts, and documentation — no game APKs, assets, or compiled binaries are committed.

## Prerequisites

- **.NET 8 SDK** (`dotnet --version`)
- **Python 3.10+** with `lz4` (`pip install lz4`)
- **Android SDK Build-Tools** (`zipalign`, `apksigner`, `aapt2`)
- A local clone of the server fork (**InfiniteLoop** Android branch, built in `Release` mode)
- Base Android host APK (`PgrPhoneHost.dll`, `PgrRuntime.dll`, and extracted `apk_asms/` reference DLLs)
- Signing key pair (`testkey.pk8` and `testkey.x509.pem`, e.g., the public AOSP testkey, or your own keystore)

## Environment Variables

All scripts read paths from environment variables so no machine-specific paths are hardcoded:

| Variable | Default | Purpose |
|----------|---------|---------|
| `PGR_WORK_DIR` | `./work` | Working folder containing `apk_asms/`, `InfiniteLoop/`, `patched/` |
| `PGR_OUT_DIR` | `./out` | Output directory for signed APKs |
| `PGR_SRC_HOST_APK` | `<PGR_WORK_DIR>/base_host.apk` | Base host APK input |
| `PGR_TESTKEY_DIR` | `<PGR_OUT_DIR>/keystore/aosp_testkey` | Directory containing `testkey.pk8` and `testkey.x509.pem` |
| `ANDROID_BUILD_TOOLS` | `$ANDROID_HOME/build-tools/35.0.0` | Path to Android build-tools (`zipalign`, `apksigner`, `aapt2`) |

## 1. Build `HostEnhancer` & Weave `PgrPhoneHost.dll`

Pass `PgrApkAsmsDir` pointing to the directory containing the reference assemblies extracted from the base host APK:

```bash
# v7.0.0 (includes Resource CDN switcher)
dotnet build src/HostEnhancer/HostEnhancer.csproj -c Release -p:PgrApkAsmsDir="$PGR_WORK_DIR/apk_asms"

# v4.9.1 (without 7.0.0 Resource CDN switcher)
dotnet build src/HostEnhancer/HostEnhancer.csproj -c Release -p:NoCdnCard=true -p:PgrApkAsmsDir="$PGR_WORK_DIR/apk_asms"

# Weave into PgrPhoneHost.dll / PgrRuntime.dll
dotnet run --project src/PatchHost70/PatchHost70.csproj -c Release -- --work-root "$PGR_WORK_DIR"
dotnet run --project src/PatchHost70/PatchHost70.csproj -c Release -- --mode 491-icon-only --work-root "$PGR_WORK_DIR"
```

## 2. Package & Verify Signed Server APKs

```bash
python scripts/build_700_apk.py
python scripts/verify_700_apk.py
python scripts/build_491_iconfix_apk.py
```

Both scripts enforce `ZIP_STORED` + 16 KiB alignment (`zipalign -f -P 16 4`), sign with v1+v2+v3 schemes, and verify all 374 assembly-store descriptors.
