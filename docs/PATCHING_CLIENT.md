# Patching Your Own Offline Client APK (`v4.9.1` & `v7.0.0`)

Use [`scripts/patch_offline_apk.py`](../scripts/patch_offline_apk.py) if you want to patch your own official **Punishing: Gray Raven Global** `.xapk` or `.apk` (`v4.9.1` or `v7.0.0`) instead of downloading a pre-patched client APK.

The script resolves every patch dynamically (no hardcoded DEX file names or offsets), so the same script works for both `v4.9.1` and `v7.0.0`.

## What It Patches

1. **`assets/kr_sdk_config.json`** — redirects all 6 SDK host URLs to `--server-url` (default `http://127.0.0.1:32750`).
2. **`assets/bin/Data/7ab052c03f02aa3468e7e180f204d524` (`XUrlPerfixConfig`)** — points all 6 entries to `<server-url>/prod`.
3. **Offline network-check methods across `classes*.dex`** (then recalculates DEX SHA-1 & Adler32 and verifies via `dexdump -c`):
   - `Lcom/kr/libcommon/tools/CommonUtils;->isNetworkConnected` → returns `true`
   - `Lcom/kr/libcommon/tools/CpNetUtil;->getNetType` → returns `CpNetEnum.TYPE_WIFI`
   - `Lcom/unity3d/player/NetworkConnectivity;->b` → returns `2` (Wi-Fi)
   - `Lcom/unity3d/player/NetworkConnectivityNougat;->b` → returns `2` (Wi-Fi)
4. **Packaging & signing** — strips old signatures, skips non-`arm64-v8a` ABI splits, stores `.so` & `resources.arsc` uncompressed (`ZIP_STORED`), runs `zipalign -f -P 16 4` (Android 15/16 16 KiB page alignment), and signs with `apksigner` (`v1+v2+v3`).

## Prerequisites

- **Python 3.10+** (standard library only — no extra pip packages required)
- **Android SDK Build-Tools** (`zipalign`, `apksigner`, `dexdump`) — set `ANDROID_BUILD_TOOLS` or `ANDROID_HOME`, or pass `--build-tools`
- **Signing key** — either your own keystore (`--ks` + `--ks-pass`) or PK8 + X.509 PEM pair (`--key` + `--cert`, or set `PGR_TESTKEY_DIR`)
- **Java 17+ & APKEditor JAR** — *only* if you want to merge an `.xapk` into one standalone `.apk` (`--mode apk`)

## Usage

### Option 1: Output a Signed `.xapk` (No Java / APKEditor Needed)

Install the output `.xapk` on Android using **SAI (Split APKs Installer)** or your virtual space's split installer:

```bash
python scripts/patch_offline_apk.py official_pgr.xapk -o PGR_Offline_Patched.xapk --mode xapk \
  --build-tools "$ANDROID_HOME/build-tools/35.0.0" \
  --key testkey.pk8 --cert testkey.x509.pem
```

### Option 2: Merge an `.xapk` into One Standalone `.apk`

```bash
python scripts/patch_offline_apk.py official_pgr.xapk -o PGR_Offline_Patched.apk --mode apk \
  --apkeditor tools/APKEditor-1.4.9.jar \
  --build-tools "$ANDROID_HOME/build-tools/35.0.0" \
  --key testkey.pk8 --cert testkey.x509.pem
```

### Option 3: Patch a Standalone `.apk` Directly

```bash
python scripts/patch_offline_apk.py official_pgr.apk -o PGR_Offline_Patched.apk \
  --build-tools "$ANDROID_HOME/build-tools/35.0.0" \
  --ks my-release.jks --ks-pass pass:YOUR_PASSWORD --ks-key-alias mykey
```

## Verify Output

```bash
zipalign -c -P 16 4 PGR_Offline_Patched.apk
apksigner verify --min-sdk-version 24 -v PGR_Offline_Patched.apk
```

For `.xapk` outputs, unzip the `.xapk` and run the same checks on each inner `.apk` split.
