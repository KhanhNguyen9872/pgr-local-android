import hashlib
import io
import json
import os
import struct
import subprocess
import sys
import zipfile
import lz4.block

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from axml_arsc_patch import patch_axml, parse_string_pool_strings

WORK = os.environ.get("PGR_WORK_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "work")))
PATCHED = os.path.join(WORK, "patched")
RES_ROOT = os.path.join(WORK, "InfiniteLoop", "Resources")
ASC_BIN = os.path.join(WORK, "InfiniteLoop", "AscNet", "bin", "Release", "net8.0")

OUT_DIR = os.environ.get("PGR_OUT_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "out")))
SRC_APK = os.environ.get("PGR_SRC_HOST_APK", os.path.join(WORK, "base_host.apk"))
OUT_APK = os.path.join(OUT_DIR, "PGR_Local_Server_7.0.0_Global.apk")
OUT_SHA = OUT_APK + ".sha256"
SERVER_PACK_SHA_FILE = os.path.join(OUT_DIR, "server-pack-7.0.0.zip.sha256")
TESTKEY_DIR = os.environ.get("PGR_TESTKEY_DIR", os.path.join(OUT_DIR, "keystore", "aosp_testkey"))
TESTKEY_PK8 = os.path.join(TESTKEY_DIR, "testkey.pk8")
TESTKEY_CERT = os.path.join(TESTKEY_DIR, "testkey.x509.pem")
BUILD_TOOLS = os.environ.get("ANDROID_BUILD_TOOLS", os.path.join(os.environ.get("ANDROID_HOME", ""), "build-tools", "35.0.0"))
ZIPALIGN = os.path.join(BUILD_TOOLS, "zipalign.exe" if os.name == "nt" else "zipalign")
APKSIGNER = os.path.join(BUILD_TOOLS, "apksigner.bat" if os.name == "nt" else "apksigner")
NOTICE_NAME = "必读：资源免费，禁止倒卖！！！.txt"
NOTICE_SHA256 = "DF18C2D592A3FAD3E773A2F738162251D726468A6E31DCCCD85BFD72900E2567"

PC_SERVER_ZIP = os.path.join(PATCHED, "pc-server-7.0.0.zip")

SQL_CONFIG_JSON = json.dumps({
    "SkipCommonGuides": True,
    "Database": {
        "Provider": "SqlSugar",
        "Host": "127.0.0.1",
        "Port": 27017,
        "Name": "asc_net",
        "SqlSugarDbType": "Sqlite",
        "ConnectionString": "Data Source=asc_net.db",
        "DataPath": "../存档"
    },
    "GameServer": {
        "Host": "127.0.0.1",
        "Port": 2335
    }
}, indent=2, ensure_ascii=False) + "\n"


def is_sig_entry(name: str) -> bool:
    up = name.upper()
    return up.startswith("META-INF/") and (
        up.endswith(".SF")
        or up.endswith(".RSA")
        or up.endswith(".DSA")
        or up.endswith(".EC")
        or up == "META-INF/MANIFEST.MF"
    )


def patch_assembly_store(orig_elf: bytes, dll_overrides: dict[int, bytes]) -> bytes:
    e_shoff = struct.unpack_from("<Q", orig_elf, 40)[0]
    e_phentsize, e_phnum, e_shentsize, e_shnum, e_shstrndx = struct.unpack_from("<HHHHH", orig_elf, 54)
    sh_table = bytearray(orig_elf[e_shoff : e_shoff + e_shnum * e_shentsize])
    xaba_off = 0x4000
    desc_base = 0x6614
    local_cnt = 374
    descs = []
    blobs = []
    for i in range(local_cnt):
        fields = list(struct.unpack_from("<7I", orig_elf, desc_base + i * 28))
        doff, dsz = fields[0], fields[1]
        descs.append(fields)
        blob = orig_elf[xaba_off + doff : xaba_off + doff + dsz]
        if i in dll_overrides:
            new_dll = dll_overrides[i]
            magic, desc_idx, old_ulen = struct.unpack_from("<4sII", blob, 0)
            assert magic == b"XALZ", f"Expected XALZ at index {i}, got {magic!r}"
            comp = lz4.block.compress(new_dll, mode="high_compression", compression=12, store_size=False)
            blobs.append(struct.pack("<4sII", b"XALZ", desc_idx, len(new_dll)) + comp)
            print(f"  [XABA] idx={i} desc_idx={desc_idx} ulen {old_ulen} -> {len(new_dll)} (comp {len(comp)})")
        else:
            blobs.append(blob)
    xaba_buf = bytearray(orig_elf[xaba_off : xaba_off + descs[0][0]])
    rel_desc_base = desc_base - xaba_off
    for i in range(local_cnt):
        descs[i][0] = len(xaba_buf)
        descs[i][1] = len(blobs[i])
        struct.pack_into("<7I", xaba_buf, rel_desc_base + i * 28, *descs[i])
        xaba_buf.extend(blobs[i])
    new_elf = bytearray(orig_elf[:xaba_off])
    new_elf.extend(xaba_buf)
    while len(new_elf) % 8 != 0:
        new_elf.append(0)
    new_shoff = len(new_elf)
    struct.pack_into("<Q", sh_table, 10 * e_shentsize + 32, len(xaba_buf))
    new_elf.extend(sh_table)
    struct.pack_into("<Q", new_elf, 40, new_shoff)
    return bytes(new_elf)


def patch_xamarin_app(orig_xapp: bytes, new_store: bytes) -> bytes:
    buf = bytearray(orig_xapp)
    assert struct.unpack_from("<I", buf, 0xA514C)[0] == 0x7BB8988, "Unexpected uncompressed_assemblies_data_size"
    assert struct.unpack_from("<Q", buf, 0x520)[0] == 0x7BB8988, "Unexpected uncompressed_assemblies_data_buffer.st_size"
    assert struct.unpack_from("<Q", buf, 0x3F8)[0] == 0x7C7B598, "Unexpected assembly_image_cache.st_value"
    assert struct.unpack_from("<Q", buf, 0x308)[0] == 0x7C7C148, "Unexpected marshal_methods_class_cache.st_value"

    # Collect all 374 uncompressed lengths keyed by desc_idx from new_store
    ulens: dict[int, int] = {}
    for idx in range(374):
        doff, dsz = struct.unpack_from("<2I", new_store, 0x6614 + idx * 28)
        magic, desc_idx, ulen = struct.unpack_from("<4sII", new_store, 0x4000 + doff)
        assert magic == b"XALZ", f"Expected XALZ at idx={idx}"
        ulens[desc_idx] = ulen
    assert len(ulens) == 374, f"Expected 374 unique desc_idx, got {len(ulens)}"

    # Re-lay out all 374 uncompressed buffers sequentially (16-byte aligned, zero overlap)
    cursor = 0
    for didx in range(374):
        cursor = (cursor + 15) & ~15
        struct.pack_into("<3I", buf, 0xB6B30 + didx * 12, ulens[didx], 0, cursor)
        cursor += ulens[didx]
    new_buf_size = (cursor + 15) & ~15

    # Update ELF buffer size & trailing .bss symbols
    new_cache_vaddr = 0xC2C10 + new_buf_size
    new_end_vaddr = new_cache_vaddr + 0xBB0
    struct.pack_into("<I", buf, 0xA514C, new_buf_size)
    struct.pack_into("<Q", buf, 0x520, new_buf_size)
    struct.pack_into("<Q", buf, 0x3F8, new_cache_vaddr)
    struct.pack_into("<Q", buf, 0x308, new_end_vaddr)

    e_phoff, e_shoff = struct.unpack_from("<QQ", buf, 32)
    e_phentsize, e_phnum, e_shentsize, e_shnum, _ = struct.unpack_from("<HHHHH", buf, 54)
    sh19_off = e_shoff + 19 * e_shentsize
    sh19_addr = struct.unpack_from("<Q", buf, sh19_off + 16)[0]
    assert sh19_addr == 0xBFCB8, f"Unexpected SH[19].sh_addr: {hex(sh19_addr)}"
    struct.pack_into("<Q", buf, sh19_off + 32, new_end_vaddr - 0xBFCB8)

    ph3_off = e_phoff + 3 * e_phentsize
    ph3_vaddr = struct.unpack_from("<Q", buf, ph3_off + 16)[0]
    assert ph3_vaddr == 0xBE558, f"Unexpected PT_LOAD[3].p_vaddr: {hex(ph3_vaddr)}"
    struct.pack_into("<Q", buf, ph3_off + 40, new_end_vaddr - 0xBE558)

    print(f"  [xamarin-app] Re-laid out 374 descriptors: buf 0x7bb8988 -> {hex(new_buf_size)} ({new_buf_size:,} B), end={hex(new_end_vaddr)}")
    return bytes(buf)


def build_pc_server_zip(src_apk_zip: zipfile.ZipFile) -> bytes:
    print("[*] Building pc-server-7.0.0.zip ...")
    os.makedirs(PATCHED, exist_ok=True)
    orig_pc_bytes = src_apk_zip.read("assets/pc-server.zip")
    root_copies = {}
    with zipfile.ZipFile(io.BytesIO(orig_pc_bytes), "r") as zp:
        for fn in ("appsettings.json", "appsettings.Development.json", NOTICE_NAME):
            root_copies[fn] = zp.read(fn)
    notice_hash = hashlib.sha256(root_copies[NOTICE_NAME]).hexdigest().upper()
    assert notice_hash == NOTICE_SHA256, f"Notice SHA-256 mismatch: {notice_hash}"

    with zipfile.ZipFile(PC_SERVER_ZIP, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zout:
        # Copy Configs/, Data/, table/ (omit regions/)
        for sub in ("Configs", "Data", "table"):
            sub_dir = os.path.join(RES_ROOT, sub)
            for root, _, files in os.walk(sub_dir):
                for fn in sorted(files):
                    full = os.path.join(root, fn)
                    rel = os.path.relpath(full, RES_ROOT).replace("\\", "/")
                    if rel == "Configs/config.json" or rel.startswith("Configs/Notices/4."):
                        continue
                    zout.write(full, rel)
        zout.writestr("Configs/config.json", SQL_CONFIG_JSON.encode("utf-8"))
        if os.path.exists(SERVER_PACK_SHA_FILE):
            sp_hash = open(SERVER_PACK_SHA_FILE, "r", encoding="utf-8").read().strip().split()[0].lower()
            assert len(sp_hash) == 64 and all(c in "0123456789abcdef" for c in sp_hash), f"Bad server-pack sha256: {sp_hash!r}"
            zout.writestr("bundled_server_pack.sha256", (sp_hash + "\n").encode("utf-8"))
            print(f"  [OK] Embedded bundled_server_pack.sha256 = {sp_hash}")
        else:
            raise FileNotFoundError(f"Run build_server_pack_700.py first! Missing: {SERVER_PACK_SHA_FILE}")
        for fn, blob in root_copies.items():
            zout.writestr(fn, blob)

    with zipfile.ZipFile(PC_SERVER_ZIP, "r") as zchk:
        assert zchk.testzip() is None, "pc-server-7.0.0.zip testzip failed!"
        nh = hashlib.sha256(zchk.read(NOTICE_NAME)).hexdigest().upper()
        assert nh == NOTICE_SHA256
        vc = json.loads(zchk.read("Configs/version_config.json").decode("utf-8"))
        assert "com.kurogame.gplay.punishing.grayraven.en" in vc["7.0.0"]["Packages"]
        print(f"  [OK] pc-server-7.0.0.zip: {os.path.getsize(PC_SERVER_ZIP):,} B, entries={len(zchk.namelist())}, notice sha256 verified")
    return open(PC_SERVER_ZIP, "rb").read()


def main():
    dll_paths = {
        177: os.path.join(PATCHED, "PgrRuntime.dll"),
        179: os.path.join(WORK, r"InfiniteLoop\AscNet.Common\bin\Release\net8.0\AscNet.Common.dll"),
        180: os.path.join(ASC_BIN, "AscNet.dll"),
        181: os.path.join(WORK, r"InfiniteLoop\AscNet.GameServer\bin\Release\net8.0\AscNet.GameServer.dll"),
        182: os.path.join(WORK, r"InfiniteLoop\AscNet.Logging\bin\Release\net8.0\AscNet.Logging.dll"),
        183: os.path.join(WORK, r"InfiniteLoop\AscNet.SDKServer\bin\Release\net8.0\AscNet.SDKServer.dll"),
        352: os.path.join(PATCHED, "PgrPhoneHost.dll"),
    }
    dll_overrides = {}
    for idx, p in dll_paths.items():
        assert os.path.exists(p), f"Missing DLL: {p}"
        dll_overrides[idx] = open(p, "rb").read()
        print(f"  [DLL] idx={idx} {os.path.basename(p)}: {len(dll_overrides[idx]):,} B")

    raw_tmp = OUT_APK + ".raw.apk"
    aligned_tmp = OUT_APK + ".aligned.apk"
    signed_tmp = OUT_APK + ".signed.apk"

    with zipfile.ZipFile(SRC_APK, "r") as zin:
        pc_zip_bytes = build_pc_server_zip(zin)
        orig_store = zin.read("lib/arm64-v8a/libassembly-store.so")
        orig_xapp = zin.read("lib/arm64-v8a/libxamarin-app.so")

        print("[*] Patching libassembly-store.so and libxamarin-app.so ...")
        new_store = patch_assembly_store(orig_store, dll_overrides)
        new_xapp = patch_xamarin_app(orig_xapp, new_store)
        print(f"  [OK] libassembly-store.so: {len(orig_store):,} -> {len(new_store):,} B")

        print("[*] Patching AndroidManifest.xml (versionName 4.9.1 -> 7.0.0, index 73 -> REQUEST_INSTALL_PACKAGES) ...")
        orig_axml = zin.read("AndroidManifest.xml")
        _, _, _, orig_strs = parse_string_pool_strings(orig_axml, 8)
        assert orig_strs[73] == "android.permission.MANAGE_EXTERNAL_STORAGE", f"Expected idx 73 MANAGE_EXTERNAL_STORAGE, got {orig_strs[73]!r}"
        new_axml, n_changed = patch_axml(
            orig_axml,
            repl_exact={"4.9.1": "7.0.0"},
            repl_index={73: "android.permission.REQUEST_INSTALL_PACKAGES"},
        )
        assert n_changed >= 2, f"Expected >=2 replacements in AndroidManifest.xml, got {n_changed}"
        _, _, _, chk_strs = parse_string_pool_strings(new_axml, 8)
        assert "7.0.0" in chk_strs and "com.moan.moxiaohero.localhost.v49" in chk_strs
        assert "android.permission.REQUEST_INSTALL_PACKAGES" in chk_strs
        assert "android.permission.MANAGE_EXTERNAL_STORAGE" in chk_strs
        print(f"  [OK] AndroidManifest.xml patched ({n_changed} replacements)")

        kept_libs = []
        p2p_so_path = os.path.join(PATCHED, "libascnet_p2p.so")
        assert os.path.exists(p2p_so_path), f"Missing P2P sidecar binary: {p2p_so_path}"
        with zipfile.ZipFile(raw_tmp, "w") as zout:
            for info in zin.infolist():
                if is_sig_entry(info.filename):
                    continue
                name = info.filename
                if name == "lib/arm64-v8a/libassembly-store.so":
                    data = new_store
                elif name == "lib/arm64-v8a/libxamarin-app.so":
                    data = new_xapp
                elif name == "assets/pc-server.zip":
                    data = pc_zip_bytes
                elif name == "AndroidManifest.xml":
                    data = new_axml
                elif name == "assets/server-resources/Web/gm/index.html":
                    data = open(os.path.join(WORK, "WebGM", "index.html"), "rb").read()
                elif name == "assets/server-resources/Web/gm/gm.js":
                    data = open(os.path.join(WORK, "WebGM", "gm.js"), "rb").read()
                else:
                    data = zin.read(name)

                zi = zipfile.ZipInfo(name, info.date_time)
                zi.external_attr = info.external_attr
                zi.flag_bits = info.flag_bits & ~0x8
                if name.endswith(".so") or name == "resources.arsc":
                    ctype = zipfile.ZIP_STORED
                elif name == "assets/pc-server.zip":
                    ctype = zipfile.ZIP_STORED
                else:
                    ctype = info.compress_type
                zi.compress_type = ctype
                zout.writestr(zi, data, compress_type=ctype)
                if name.startswith("lib/arm64-v8a/"):
                    kept_libs.append(name)

            # Pack native arm64 P2P sidecar (ZIP_STORED, executable bit, 16 KiB aligned by zipalign)
            p2p_entry = "lib/arm64-v8a/libascnet_p2p.so"
            p2p_data = open(p2p_so_path, "rb").read()
            p2p_zi = zipfile.ZipInfo(p2p_entry, (2026, 1, 1, 0, 0, 0))
            p2p_zi.compress_type = zipfile.ZIP_STORED
            p2p_zi.external_attr = 0o100755 << 16
            zout.writestr(p2p_zi, p2p_data, compress_type=zipfile.ZIP_STORED)
            kept_libs.append(p2p_entry)

        assert len(kept_libs) == 12, f"Expected 12 arm64-v8a libs (incl. libascnet_p2p.so), got {len(kept_libs)}: {kept_libs}"
        print(f"  [OK] Packed {len(kept_libs)} arm64-v8a libs (incl. libascnet_p2p.so: {len(p2p_data):,} B) into raw APK")

    print("[*] Running zipalign -f -P 16 4 ...")
    subprocess.run([ZIPALIGN, "-f", "-P", "16", "4", raw_tmp, aligned_tmp], check=True)
    os.remove(raw_tmp)

    print("[*] Signing APK (AOSP testkey, ANDROID, v1+v2+v3) ...")
    subprocess.run([
        APKSIGNER, "sign",
        "--key", TESTKEY_PK8,
        "--cert", TESTKEY_CERT,
        "--v1-signer-name", "ANDROID",
        "--v1-signing-enabled", "true",
        "--v2-signing-enabled", "true",
        "--v3-signing-enabled", "true",
        "--v4-signing-enabled", "false",
        "--out", signed_tmp, aligned_tmp,
    ], check=True)
    os.remove(aligned_tmp)
    os.replace(signed_tmp, OUT_APK)
    apk_sha = hashlib.sha256(open(OUT_APK, "rb").read()).hexdigest().lower()
    with open(OUT_SHA, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"{apk_sha}  {os.path.basename(OUT_APK)}\n")
    print(f"[DONE] {OUT_APK}: {os.path.getsize(OUT_APK):,} B ({os.path.getsize(OUT_APK)/1048576:.2f} MiB) sha256={apk_sha}")
    print(f"[DONE] {OUT_SHA}")


if __name__ == "__main__":
    main()
