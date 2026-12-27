#!/usr/bin/env python3
"""
Open-source offline client patcher for Punishing: Gray Raven Global (v4.9.1 & v7.0.0).

Supports:
  - Official .xapk split bundles (outputs either a signed .xapk or a merged single .apk via APKEditor)
  - Standalone .apk files (outputs a patched, aligned, signed .apk)

All DEX patches are resolved dynamically by class descriptor, method name, shorty,
and return type (no hardcoded DEX file names or code offsets).
"""

import argparse
import hashlib
import json
import os
import shutil
import struct
import subprocess
import sys
import tempfile
import zipfile
import zlib

SDK_CFG_ENTRY = "assets/kr_sdk_config.json"
XURL_ENTRY = "assets/bin/Data/7ab052c03f02aa3468e7e180f204d524"
NSC_ENTRY = "res/xml/network_security_config.xml"
COPY_BUF = 4 * 1024 * 1024


def is_sig_entry(name: str) -> bool:
    up = name.upper()
    return up.startswith("META-INF/") and (
        up.endswith(".SF")
        or up.endswith(".RSA")
        or up.endswith(".DSA")
        or up.endswith(".EC")
        or up == "META-INF/MANIFEST.MF"
    )


def should_skip_abi_split(name: str) -> bool:
    low = name.lower()
    if not (low.startswith("config.") and low.endswith(".apk")):
        return False
    return any(tok in low for tok in ("armeabi_v7a", "armeabi-v7a", "x86_64", "x86"))


def find_tool(name: str, build_tools: str | None) -> str | None:
    exts = (".bat", ".exe", "") if os.name == "nt" else ("",)
    candidates: list[str] = []
    if build_tools:
        for ext in exts:
            candidates.append(os.path.join(build_tools, name + ext))
    android_home = os.environ.get("ANDROID_HOME") or os.environ.get("ANDROID_SDK_ROOT")
    if android_home:
        bt_root = os.path.join(android_home, "build-tools")
        if os.path.isdir(bt_root):
            for ver in sorted(os.listdir(bt_root), reverse=True):
                for ext in exts:
                    candidates.append(os.path.join(bt_root, ver, name + ext))
    for path in candidates:
        if os.path.isfile(path):
            return path
    return shutil.which(name)


def patch_sdk_config(raw: bytes, server_url: str) -> bytes:
    base = server_url.rstrip("/")
    cfg = json.loads(raw.decode("utf-8"))
    overrides = {
        "KR_HOST": base,
        "KR_HOST_STANDBY": base,
        "KR_DATA_HOST": base,
        "KR_TE_HOST": base + "/",
        "KR_PRIVACY_HOST": base + "/pro",
        "KR_PRIVACY_HOST_STANDBY": base + "/pro",
    }
    for k, v in overrides.items():
        if k not in cfg:
            raise ValueError(f"Missing expected key '{k}' in {SDK_CFG_ENTRY}")
        cfg[k] = v
    return json.dumps(cfg, separators=(",", ":"), ensure_ascii=False).encode("utf-8")


def patch_xurl_config(orig: bytes, server_url: str) -> bytes:
    if len(orig) < 0x110:
        raise ValueError(f"XUrlPerfixConfig too small: {len(orig)} bytes")
    be_total = struct.unpack_from(">Q", orig, 0x18)[0]
    be_data_off = struct.unpack_from(">Q", orig, 0x20)[0]
    if be_total != len(orig):
        raise ValueError(f"XUrlPerfixConfig total mismatch: header={be_total} actual={len(orig)}")
    if be_data_off != 0xE0:
        raise ValueError(f"Unexpected XUrlPerfixConfig data offset: {hex(be_data_off)}")
    if orig[0xFC:0x110] != b"\x10\x00\x00\x00XUrlPerfixConfig":
        raise ValueError(f"Unexpected XUrlPerfixConfig signature at 0xFC: {orig[0xFC:0x110]!r}")

    url_bytes = (server_url.rstrip("/") + "/prod").encode("ascii")
    raw_len = len(url_bytes)
    padded_len = (raw_len + 1 + 3) & ~3  # NUL-terminated and 4-byte aligned
    url_padded = url_bytes + b"\x00" * (padded_len - raw_len)
    entry = struct.pack("<II", 1, raw_len) + url_padded

    out = bytearray(orig[:0x110])
    out.extend(entry * 6)
    new_total = len(out)
    new_obj_sz = new_total - be_data_off
    struct.pack_into(">Q", out, 0x18, new_total)
    struct.pack_into("<I", out, 0x84, new_obj_sz)
    print(f"  [XUrlPerfixConfig] {len(orig)} B -> {new_total} B (obj_sz={new_obj_sz}, url={server_url.rstrip('/')}/prod)")
    return bytes(out)


def read_uleb128(data: bytes, pos: int) -> tuple[int, int]:
    res = 0
    shift = 0
    while True:
        b = data[pos]
        pos += 1
        res |= (b & 0x7F) << shift
        if (b & 0x80) == 0:
            return res, pos
        shift += 7


def dex_get_string(d: bytes, string_ids_off: int, sid: int) -> str:
    off = struct.unpack_from("<I", d, string_ids_off + sid * 4)[0]
    _, p = read_uleb128(d, off)
    end = d.index(b"\x00", p)
    return d[p:end].decode("utf-8", "replace")


def dex_get_type(d: bytes, string_ids_off: int, type_ids_off: int, tid: int) -> str:
    sid = struct.unpack_from("<I", d, type_ids_off + tid * 4)[0]
    return dex_get_string(d, string_ids_off, sid)


def dex_find_field_index(
    d: bytes,
    string_ids_off: int,
    type_ids_off: int,
    field_ids_cnt: int,
    field_ids_off: int,
    owner_desc: str,
    field_type_desc: str,
    field_name: str,
) -> int:
    for i in range(field_ids_cnt):
        fc, ft, fn = struct.unpack_from("<HHI", d, field_ids_off + i * 8)
        if (
            dex_get_string(d, string_ids_off, fn) == field_name
            and dex_get_type(d, string_ids_off, type_ids_off, fc) == owner_desc
            and dex_get_type(d, string_ids_off, type_ids_off, ft) == field_type_desc
        ):
            return i
    return -1


def write_dex_body(buf: bytearray, code_off: int, new_insns: bytes, label: str) -> None:
    tries_size = struct.unpack_from("<H", buf, code_off + 6)[0]
    insns_units = struct.unpack_from("<I", buf, code_off + 12)[0]
    total_bytes = insns_units * 2
    if tries_size != 0:
        raise ValueError(f"{label}: tries_size={tries_size} != 0")
    if len(new_insns) > total_bytes or (len(new_insns) % 2) != 0:
        raise ValueError(f"{label}: replacement ({len(new_insns)} B) does not fit ({total_bytes} B)")
    insns_off = code_off + 16
    buf[insns_off : insns_off + total_bytes] = new_insns + b"\x00" * (total_bytes - len(new_insns))
    print(f"  [DEX] Patched {label} @ {hex(code_off)} ({len(new_insns)//2} units + {(total_bytes - len(new_insns))//2} nops)")


def finalize_dex(buf: bytearray) -> bytes:
    buf[12:32] = hashlib.sha1(buf[32:]).digest()
    adler = zlib.adler32(buf[12:]) & 0xFFFFFFFF
    struct.pack_into("<I", buf, 8, adler)
    return bytes(buf)


def patch_dex_bytes(dex_name: str, raw: bytes, mask: int) -> tuple[bytes, int, bool]:
    if len(raw) < 112 or raw[:4] != b"dex\n":
        return raw, mask, False

    buf = bytearray(raw)
    string_ids_off = struct.unpack_from("<I", buf, 0x3C)[0]
    type_ids_off = struct.unpack_from("<I", buf, 0x44)[0]
    proto_ids_off = struct.unpack_from("<I", buf, 0x4C)[0]
    field_ids_cnt, field_ids_off = struct.unpack_from("<II", buf, 0x50)
    method_ids_off = struct.unpack_from("<I", buf, 0x5C)[0]
    class_defs_cnt, class_defs_off = struct.unpack_from("<II", buf, 0x60)

    target_classes = {
        "Lcom/kr/libcommon/tools/CommonUtils;",
        "Lcom/kr/libcommon/tools/CpNetUtil;",
        "Lcom/unity3d/player/NetworkConnectivity;",
        "Lcom/unity3d/player/NetworkConnectivityNougat;",
    }
    modified = False
    type_wifi_idx = -1

    for i in range(class_defs_cnt):
        cls_idx, _, _, _, _, _, cdata_off, _ = struct.unpack_from("<IIIIIIII", buf, class_defs_off + i * 32)
        if not cdata_off:
            continue
        cls_desc = dex_get_type(buf, string_ids_off, type_ids_off, cls_idx)
        if cls_desc not in target_classes:
            continue

        pos = cdata_off
        sf, pos = read_uleb128(buf, pos)
        inf, pos = read_uleb128(buf, pos)
        dm, pos = read_uleb128(buf, pos)
        vm, pos = read_uleb128(buf, pos)
        for _ in range(sf + inf):
            _, pos = read_uleb128(buf, pos)
            _, pos = read_uleb128(buf, pos)

        for count in (dm, vm):
            mid = 0
            for _ in range(count):
                diff, pos = read_uleb128(buf, pos)
                mid += diff
                _, pos = read_uleb128(buf, pos)
                code_off, pos = read_uleb128(buf, pos)
                if not code_off:
                    continue
                _, pidx, nidx = struct.unpack_from("<HHI", buf, method_ids_off + mid * 8)
                mname = dex_get_string(buf, string_ids_off, nidx)
                sidx, ridx, _ = struct.unpack_from("<III", buf, proto_ids_off + pidx * 12)
                shorty = dex_get_string(buf, string_ids_off, sidx)
                ret = dex_get_type(buf, string_ids_off, type_ids_off, ridx)

                if cls_desc == "Lcom/kr/libcommon/tools/CommonUtils;" and mname == "isNetworkConnected" and shorty == "ZL" and ret == "Z":
                    write_dex_body(buf, code_off, bytes.fromhex("12100f00"), f"{dex_name}:CommonUtils.isNetworkConnected")
                    mask |= 1
                    modified = True
                elif cls_desc == "Lcom/kr/libcommon/tools/CpNetUtil;" and mname == "getNetType" and shorty == "L" and ret == "Lcom/kr/libcommon/tools/CpNetEnum;":
                    if type_wifi_idx < 0:
                        type_wifi_idx = dex_find_field_index(
                            buf,
                            string_ids_off,
                            type_ids_off,
                            field_ids_cnt,
                            field_ids_off,
                            "Lcom/kr/libcommon/tools/CpNetEnum;",
                            "Lcom/kr/libcommon/tools/CpNetEnum;",
                            "TYPE_WIFI",
                        )
                    if type_wifi_idx < 0:
                        raise ValueError(f"{dex_name}: CpNetEnum.TYPE_WIFI field not found")
                    ins = bytes.fromhex("6200") + struct.pack("<H", type_wifi_idx) + bytes.fromhex("1100")
                    write_dex_body(buf, code_off, ins, f"{dex_name}:CpNetUtil.getNetType (TYPE_WIFI={hex(type_wifi_idx)})")
                    mask |= 2
                    modified = True
                elif cls_desc == "Lcom/unity3d/player/NetworkConnectivity;" and mname == "b" and shorty == "I" and ret == "I":
                    write_dex_body(buf, code_off, bytes.fromhex("12200f00"), f"{dex_name}:NetworkConnectivity.b")
                    mask |= 4
                    modified = True
                elif cls_desc == "Lcom/unity3d/player/NetworkConnectivityNougat;" and mname == "b" and shorty == "I" and ret == "I":
                    write_dex_body(buf, code_off, bytes.fromhex("12200f00"), f"{dex_name}:NetworkConnectivityNougat.b")
                    mask |= 8
                    modified = True

    return (finalize_dex(buf) if modified else raw), mask, modified


def verify_dex(dexdump: str | None, dex_bytes: bytes, label: str) -> None:
    if not dexdump:
        print(f"  [dexdump] skipped for {label} (dexdump not found)")
        return
    with tempfile.NamedTemporaryFile(suffix=".dex", delete=False) as tmp:
        tmp.write(dex_bytes)
        tmp_path = tmp.name
    try:
        res = subprocess.run([dexdump, "-c", tmp_path], capture_output=True, text=True)
        if res.returncode != 0:
            raise RuntimeError(f"dexdump -c FAILED on {label} (rc={res.returncode}):\n{res.stdout}\n{res.stderr}")
        print(f"  [dexdump -c] {label}: OK")
    finally:
        if os.path.exists(tmp_path):
            os.remove(tmp_path)


def repack_stored_aligned(in_apk: str, out_unsigned_apk: str) -> None:
    so_cnt = 0
    with zipfile.ZipFile(in_apk, "r") as zin, zipfile.ZipFile(out_unsigned_apk, "w") as zout:
        for info in zin.infolist():
            name = info.filename
            if is_sig_entry(name):
                continue
            if name.startswith("lib/arm64-v8a/") and name.endswith(".so"):
                so_cnt += 1
            ctype = zipfile.ZIP_STORED if (name.endswith(".so") or name == "resources.arsc") else info.compress_type
            zi = zipfile.ZipInfo(name, info.date_time)
            zi.compress_type = ctype
            zi.external_attr = info.external_attr
            zi.flag_bits = info.flag_bits & ~0x8
            with zin.open(info, "r") as sf, zout.open(zi, "w") as df:
                shutil.copyfileobj(sf, df, COPY_BUF)
    print(f"  [repack] {os.path.basename(out_unsigned_apk)}: {os.path.getsize(out_unsigned_apk):,} B (arm64 .so={so_cnt})")


def align_and_sign(
    raw_apk: str,
    out_signed_apk: str,
    zipalign: str,
    apksigner: str,
    sign_args: list[str],
) -> None:
    aligned = raw_apk + ".aligned.apk"
    try:
        subprocess.run([zipalign, "-f", "-P", "16", "4", raw_apk, aligned], check=True)
        os.makedirs(os.path.dirname(os.path.abspath(out_signed_apk)), exist_ok=True)
        subprocess.run(
            [
                apksigner,
                "sign",
                *sign_args,
                "--v1-signing-enabled", "true",
                "--v2-signing-enabled", "true",
                "--v3-signing-enabled", "true",
                "--v4-signing-enabled", "false",
                "--out", out_signed_apk,
                aligned,
            ],
            check=True,
        )
    finally:
        if os.path.exists(aligned):
            os.remove(aligned)


def patch_base_apk(
    base_in: str,
    base_out: str,
    server_url: str,
    dexdump: str | None,
    skip_dex_verify: bool,
) -> int:
    repls: dict[str, bytes] = {}
    dex_mask = 0
    with zipfile.ZipFile(base_in, "r") as zin:
        names = set(zin.namelist())
        if SDK_CFG_ENTRY not in names:
            raise ValueError(f"Missing {SDK_CFG_ENTRY} in base APK")
        if XURL_ENTRY not in names:
            raise ValueError(f"Missing {XURL_ENTRY} in base APK")
        if NSC_ENTRY in names:
            nsc = zin.read(NSC_ENTRY)
            if b"cleartextTrafficPermitted" not in nsc:
                print(f"  [WARN] {NSC_ENTRY} does not contain cleartextTrafficPermitted")
            else:
                print(f"  [OK] {NSC_ENTRY} allows cleartext traffic")

        repls[SDK_CFG_ENTRY] = patch_sdk_config(zin.read(SDK_CFG_ENTRY), server_url)
        print(f"  [SDK] {SDK_CFG_ENTRY} -> {server_url.rstrip('/')} ({len(repls[SDK_CFG_ENTRY])} B)")

        repls[XURL_ENTRY] = patch_xurl_config(zin.read(XURL_ENTRY), server_url)

        dex_names = sorted(n for n in names if n.startswith("classes") and n.endswith(".dex") and "/" not in n)
        for dn in dex_names:
            new_dex, dex_mask, changed = patch_dex_bytes(dn, zin.read(dn), dex_mask)
            if changed:
                repls[dn] = new_dex
                if not skip_dex_verify:
                    verify_dex(dexdump, new_dex, f"patched {dn}")

        if dex_mask != 0xF:
            raise RuntimeError(f"Incomplete DEX offline patch: mask=0x{dex_mask:X} (expected 0xF)")

        with zipfile.ZipFile(base_out, "w") as zout:
            for info in zin.infolist():
                if is_sig_entry(info.filename):
                    continue
                ctype = (
                    zipfile.ZIP_STORED
                    if (info.filename.endswith(".so") or info.filename == "resources.arsc")
                    else info.compress_type
                )
                zi = zipfile.ZipInfo(info.filename, info.date_time)
                zi.compress_type = ctype
                zi.external_attr = info.external_attr
                zi.flag_bits = info.flag_bits & ~0x8
                if info.filename in repls:
                    zout.writestr(zi, repls[info.filename], compress_type=ctype)
                else:
                    with zin.open(info, "r") as sf, zout.open(zi, "w") as df:
                        shutil.copyfileobj(sf, df, COPY_BUF)

    return dex_mask


def build_sign_args(args: argparse.Namespace) -> list[str]:
    if args.ks:
        sargs = ["--ks", args.ks]
        if args.ks_pass:
            sargs.extend(["--ks-pass", args.ks_pass])
        if args.ks_key_alias:
            sargs.extend(["--ks-key-alias", args.ks_key_alias])
        return sargs

    key = args.key
    cert = args.cert
    if not (key and cert):
        tk_dir = os.environ.get("PGR_TESTKEY_DIR")
        if tk_dir:
            key = key or os.path.join(tk_dir, "testkey.pk8")
            cert = cert or os.path.join(tk_dir, "testkey.x509.pem")
    if not (key and cert and os.path.isfile(key) and os.path.isfile(cert)):
        raise SystemExit(
            "ERROR: Provide signing credentials via (--key & --cert), (--ks & --ks-pass), "
            "or set PGR_TESTKEY_DIR pointing to testkey.pk8 + testkey.x509.pem."
        )
    return ["--key", key, "--cert", cert, "--v1-signer-name", "ANDROID"]


def is_xapk_file(path: str) -> bool:
    with zipfile.ZipFile(path, "r") as z:
        return any(n.lower().endswith(".apk") and "/" not in n for n in z.namelist())


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Patch official Punishing: Gray Raven Global v4.9.1 / v7.0.0 APK or XAPK for offline local server play."
    )
    parser.add_argument("input", help="Path to official PGR Global .xapk or .apk")
    parser.add_argument("-o", "--output", required=True, help="Output .apk or .xapk path")
    parser.add_argument(
        "--mode",
        choices=("auto", "apk", "xapk"),
        default="auto",
        help="Output format for XAPK inputs: 'apk' merges via APKEditor, 'xapk' keeps signed splits (default: auto)",
    )
    parser.add_argument("--server-url", default="http://127.0.0.1:32750", help="Local HTTP server base URL (default: http://127.0.0.1:32750)")
    parser.add_argument("--apkeditor", default=os.environ.get("PGR_APKEDITOR_JAR"), help="Path to APKEditor JAR (needed only to merge XAPK into a single APK)")
    parser.add_argument("--build-tools", default=os.environ.get("ANDROID_BUILD_TOOLS"), help="Path to Android SDK build-tools directory")
    parser.add_argument("--key", help="PKCS#8 private key (.pk8)")
    parser.add_argument("--cert", help="X.509 certificate (.x509.pem)")
    parser.add_argument("--ks", help="Java keystore path (.jks / .keystore)")
    parser.add_argument("--ks-pass", help="Keystore password argument for apksigner (e.g. pass:android)")
    parser.add_argument("--ks-key-alias", help="Key alias inside keystore")
    parser.add_argument("--skip-dex-verify", action="store_true", help="Skip dexdump -c verification on patched DEX files")
    args = parser.parse_args()

    if not os.path.isfile(args.input):
        raise SystemExit(f"ERROR: Input file not found: {args.input}")

    zipalign = find_tool("zipalign", args.build_tools)
    apksigner = find_tool("apksigner", args.build_tools)
    dexdump = None if args.skip_dex_verify else find_tool("dexdump", args.build_tools)
    if not zipalign or not apksigner:
        raise SystemExit("ERROR: zipalign and apksigner not found. Pass --build-tools or set ANDROID_BUILD_TOOLS / ANDROID_HOME.")

    sign_args = build_sign_args(args)
    input_is_xapk = is_xapk_file(args.input)

    if input_is_xapk:
        mode = args.mode
        if mode == "auto":
            mode = "apk" if (args.apkeditor and os.path.isfile(args.apkeditor)) else "xapk"
        if mode == "apk" and (not args.apkeditor or not os.path.isfile(args.apkeditor)):
            raise SystemExit("ERROR: --mode apk requires --apkeditor <APKEditor.jar> (or PGR_APKEDITOR_JAR).")
    else:
        mode = "apk"

    with tempfile.TemporaryDirectory(prefix="pgr_offline_patch_") as work:
        if not input_is_xapk:
            print("=== Patching standalone APK ===")
            patched_raw = os.path.join(work, "patched_raw.apk")
            mask = patch_base_apk(args.input, patched_raw, args.server_url, dexdump, args.skip_dex_verify)
            print(f"  [OK] DEX offline patch complete (mask=0x{mask:X})")
            print("=== Aligning & signing APK ===")
            align_and_sign(patched_raw, args.output, zipalign, apksigner, sign_args)
            print(f"[DONE] {args.output} ({os.path.getsize(args.output):,} B)")
            return 0

        splits_in = os.path.join(work, "splits_in")
        splits_patched = os.path.join(work, "splits_patched")
        splits_signed = os.path.join(work, "splits_signed")
        os.makedirs(splits_in)
        os.makedirs(splits_patched)
        os.makedirs(splits_signed)

        manifest_path = None
        split_names: list[str] = []
        print("=== Step 1: Extracting arm64 splits from XAPK ===")
        with zipfile.ZipFile(args.input, "r") as zx:
            for info in zx.infolist():
                n = info.filename
                if n == "manifest.json":
                    manifest_path = os.path.join(splits_in, "manifest.json")
                    with zx.open(info, "r") as sf, open(manifest_path, "wb") as df:
                        shutil.copyfileobj(sf, df, COPY_BUF)
                elif n.lower().endswith(".apk") and "/" not in n:
                    if should_skip_abi_split(n):
                        print(f"  [skip] non-arm64 ABI split: {n}")
                        continue
                    dst = os.path.join(splits_in, n)
                    print(f"  Extracting {n} ...")
                    with zx.open(info, "r") as sf, open(dst, "wb") as df:
                        shutil.copyfileobj(sf, df, COPY_BUF)
                    split_names.append(n)

        base_name = None
        for n in split_names:
            with zipfile.ZipFile(os.path.join(splits_in, n), "r") as zchk:
                if SDK_CFG_ENTRY in zchk.namelist():
                    base_name = n
                    break
        if not base_name:
            raise SystemExit(f"ERROR: Could not locate base APK containing {SDK_CFG_ENTRY} inside XAPK.")

        print(f"=== Step 2: Patching base APK ({base_name}) ===")
        mask = patch_base_apk(
            os.path.join(splits_in, base_name),
            os.path.join(splits_patched, base_name),
            args.server_url,
            dexdump,
            args.skip_dex_verify,
        )
        print(f"  [OK] DEX offline patch complete (mask=0x{mask:X})")

        for n in split_names:
            if n == base_name:
                continue
            repack_stored_aligned(os.path.join(splits_in, n), os.path.join(splits_patched, n))

        if mode == "apk":
            merged_raw = os.path.join(work, "merged_raw.apk")
            merged_stored = os.path.join(work, "merged_stored.apk")
            print("=== Step 3: Merging splits with APKEditor ===")
            subprocess.run(["java", "-Xmx4g", "-jar", args.apkeditor, "m", "-i", splits_patched, "-o", merged_raw, "-f"], check=True)
            repack_stored_aligned(merged_raw, merged_stored)
            print("=== Step 4: Aligning & signing merged APK ===")
            align_and_sign(merged_stored, args.output, zipalign, apksigner, sign_args)
        else:
            print("=== Step 3: Aligning & signing each split for XAPK ===")
            signed_files: list[tuple[str, str]] = []
            for n in split_names:
                out_sp = os.path.join(splits_signed, n)
                print(f"  Signing {n} ...")
                align_and_sign(os.path.join(splits_patched, n), out_sp, zipalign, apksigner, sign_args)
                signed_files.append((n, out_sp))
            if manifest_path and os.path.isfile(manifest_path):
                signed_files.append(("manifest.json", manifest_path))
            os.makedirs(os.path.dirname(os.path.abspath(args.output)), exist_ok=True)
            with zipfile.ZipFile(args.output, "w", compression=zipfile.ZIP_STORED) as zout:
                for arcname, fp in signed_files:
                    zout.write(fp, arcname=arcname)

    print(f"[DONE] {args.output} ({os.path.getsize(args.output):,} B)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
