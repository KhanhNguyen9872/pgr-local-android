import hashlib
import os
import struct
import subprocess
import sys
import zipfile
import lz4.block

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from axml_arsc_patch import patch_axml, parse_string_pool_strings

WORK = os.environ.get("PGR_WORK_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "work")))
PATCHED_HOST = os.path.join(WORK, "patched", "PgrPhoneHost_491.dll")
OUT_DIR = os.environ.get("PGR_OUT_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "out")))
SRC_APK = os.environ.get("PGR_SRC_HOST_APK", os.path.join(WORK, "base_host.apk"))
OUT_APK = os.path.join(OUT_DIR, "PGR_Local_Server_4.9.1_Global.apk")
OUT_SHA = OUT_APK + ".sha256"
TESTKEY_DIR = os.environ.get("PGR_TESTKEY_DIR", os.path.join(OUT_DIR, "keystore", "aosp_testkey"))
TESTKEY_PK8 = os.path.join(TESTKEY_DIR, "testkey.pk8")
TESTKEY_CERT = os.path.join(TESTKEY_DIR, "testkey.x509.pem")
BUILD_TOOLS = os.environ.get("ANDROID_BUILD_TOOLS", os.path.join(os.environ.get("ANDROID_HOME", ""), "build-tools", "35.0.0"))
ZIPALIGN = os.path.join(BUILD_TOOLS, "zipalign.exe" if os.name == "nt" else "zipalign")
APKSIGNER = os.path.join(BUILD_TOOLS, "apksigner.bat" if os.name == "nt" else "apksigner")
AAPT2 = os.path.join(BUILD_TOOLS, "aapt2.exe" if os.name == "nt" else "aapt2")
EXPECTED_CERT_SHA256 = "a40da80a59d170caa950cf15c18c454d47a39b26989d8b640ecd745ba71bf5dc"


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

    ulens: dict[int, int] = {}
    for idx in range(374):
        doff, dsz = struct.unpack_from("<2I", new_store, 0x6614 + idx * 28)
        magic, desc_idx, ulen = struct.unpack_from("<4sII", new_store, 0x4000 + doff)
        assert magic == b"XALZ", f"Expected XALZ at idx={idx}"
        ulens[desc_idx] = ulen
    assert len(ulens) == 374

    cursor = 0
    for didx in range(374):
        cursor = (cursor + 15) & ~15
        struct.pack_into("<3I", buf, 0xB6B30 + didx * 12, ulens[didx], 0, cursor)
        cursor += ulens[didx]
    new_buf_size = (cursor + 15) & ~15

    new_cache_vaddr = 0xC2C10 + new_buf_size
    new_end_vaddr = new_cache_vaddr + 0xBB0
    struct.pack_into("<I", buf, 0xA514C, new_buf_size)
    struct.pack_into("<Q", buf, 0x520, new_buf_size)
    struct.pack_into("<Q", buf, 0x3F8, new_cache_vaddr)
    struct.pack_into("<Q", buf, 0x308, new_end_vaddr)

    e_phoff, e_shoff = struct.unpack_from("<QQ", buf, 32)
    e_phentsize, e_phnum, e_shentsize, e_shnum, _ = struct.unpack_from("<HHHHH", buf, 54)
    sh19_off = e_shoff + 19 * e_shentsize
    assert struct.unpack_from("<Q", buf, sh19_off + 16)[0] == 0xBFCB8
    struct.pack_into("<Q", buf, sh19_off + 32, new_end_vaddr - 0xBFCB8)

    ph3_off = e_phoff + 3 * e_phentsize
    assert struct.unpack_from("<Q", buf, ph3_off + 16)[0] == 0xBE558
    struct.pack_into("<Q", buf, ph3_off + 40, new_end_vaddr - 0xBE558)

    print(f"  [xamarin-app] Re-laid out 374 descriptors: buf 0x7bb8988 -> {hex(new_buf_size)} ({new_buf_size:,} B)")
    return bytes(buf)


def verify(out_apk: str) -> None:
    print("\n=== Verifying 4.9.1 Icon-Fixed Server APK ===")
    sz = os.path.getsize(out_apk)
    sha = hashlib.sha256(open(out_apk, "rb").read()).hexdigest()
    print(f"4.9.1 APK: {sz:,} B ({sz/1048576:.2f} MiB) sha256={sha}")

    with zipfile.ZipFile(out_apk, "r") as z:
        assert z.testzip() is None, "Outer APK testzip failed!"
        so_bad = [
            i.filename
            for i in z.infolist()
            if (i.filename.endswith(".so") or i.filename == "resources.arsc")
            and i.compress_type != zipfile.ZIP_STORED
        ]
        assert not so_bad, f"Non-STORED .so/arsc: {so_bad}"
        assert "META-INF/ANDROID.SF" in z.namelist() and "META-INF/ANDROID.RSA" in z.namelist()

        store = z.read("lib/arm64-v8a/libassembly-store.so")
        xam = z.read("lib/arm64-v8a/libxamarin-app.so")
        intervals = []
        for didx in range(374):
            u, _, d_off = struct.unpack_from("<3I", xam, 0xB6B30 + didx * 12)
            intervals.append((d_off, d_off + u, didx))
        intervals.sort()
        for (s1, e1, d1), (s2, e2, d2) in zip(intervals, intervals[1:]):
            assert e1 <= s2, f"Overlap didx={d1} vs didx={d2}"
        buf_sz = struct.unpack_from("<I", xam, 0xA514C)[0]
        assert intervals[-1][1] <= buf_sz
        for i in range(374):
            doff, dsz, *_ = struct.unpack_from("<7I", store, 0x6614 + i * 28)
            blob = store[0x4000 + doff : 0x4000 + doff + dsz]
            assert blob[:4] == b"XALZ"
            d_idx, ulen = struct.unpack_from("<II", blob, 4)
            assert struct.unpack_from("<I", xam, 0xB6B30 + d_idx * 12)[0] == ulen
            dec = lz4.block.decompress(blob[12:], uncompressed_size=ulen)
            assert len(dec) == ulen
            if i == 352:
                old_cnt = dec.count(struct.pack("<I", 0x7F030000))
                new_cnt = dec.count(struct.pack("<I", 0x7F010000))
                assert old_cnt == 0, f"Old icon 0x7f030000 still present: {old_cnt}"
                assert new_cnt == 2, f"Expected 2x 0x7f010000 in idx 352, got {new_cnt}"
                print(f"  idx=352 PgrPhoneHost.dll: 0x7f030000={old_cnt}, 0x7f010000={new_cnt} OK")
        print("  testzip=OK | 374/374 XALZ OK | libxamarin-app.so zero overlaps | ANDROID.{SF,RSA} OK")

    subprocess.run([ZIPALIGN, "-c", "-P", "16", "4", out_apk], check=True)
    v = subprocess.run([APKSIGNER, "verify", "--min-sdk-version", "21", "--print-certs", "-v", out_apk], capture_output=True, text=True, check=True)
    assert "Verified using v1 scheme (JAR signing): true" in v.stdout
    assert "Verified using v2 scheme (APK Signature Scheme v2): true" in v.stdout
    assert "Verified using v3 scheme (APK Signature Scheme v3): true" in v.stdout
    assert EXPECTED_CERT_SHA256 in v.stdout
    print(f"  zipalign -c -P 16 4: OK | apksigner v1+v2+v3 OK ({EXPECTED_CERT_SHA256[:16]}...)")

    rb = subprocess.run([AAPT2, "dump", "badging", out_apk], capture_output=True, text=True, check=True)
    first = rb.stdout.splitlines()[0]
    assert "versionName='4.9.1'" in first, f"Unexpected badging: {first}"
    print("  badging:", first)
    rp = subprocess.run([AAPT2, "dump", "permissions", out_apk], capture_output=True, text=True, check=True)
    assert "android.permission.REQUEST_INSTALL_PACKAGES" in rp.stdout, "Missing REQUEST_INSTALL_PACKAGES permission!"
    assert "android.permission.MANAGE_EXTERNAL_STORAGE" in rp.stdout, "Missing MANAGE_EXTERNAL_STORAGE permission!"
    print("  permissions: REQUEST_INSTALL_PACKAGES + MANAGE_EXTERNAL_STORAGE OK")


def main() -> None:
    assert os.path.exists(SRC_APK), f"Missing backup source APK: {SRC_APK}"
    assert os.path.exists(PATCHED_HOST), f"Missing patched host DLL: {PATCHED_HOST}"
    host_bytes = open(PATCHED_HOST, "rb").read()
    print(f"  [DLL] idx=352 PgrPhoneHost_491.dll: {len(host_bytes):,} B")

    raw_tmp = OUT_APK + ".raw.apk"
    aligned_tmp = OUT_APK + ".aligned.apk"
    signed_tmp = OUT_APK + ".signed.apk"

    with zipfile.ZipFile(SRC_APK, "r") as zin:
        new_store = patch_assembly_store(zin.read("lib/arm64-v8a/libassembly-store.so"), {352: host_bytes})
        new_xapp = patch_xamarin_app(zin.read("lib/arm64-v8a/libxamarin-app.so"), new_store)

        print("[*] Patching AndroidManifest.xml (index 73 -> REQUEST_INSTALL_PACKAGES) ...")
        orig_axml = zin.read("AndroidManifest.xml")
        _, _, _, orig_strs = parse_string_pool_strings(orig_axml, 8)
        assert orig_strs[73] == "android.permission.MANAGE_EXTERNAL_STORAGE", f"Expected idx 73 MANAGE_EXTERNAL_STORAGE, got {orig_strs[73]!r}"
        new_axml, n_changed = patch_axml(orig_axml, repl_index={73: "android.permission.REQUEST_INSTALL_PACKAGES"})
        assert n_changed == 1, f"Expected 1 replacement in AndroidManifest.xml, got {n_changed}"
        _, _, _, chk_strs = parse_string_pool_strings(new_axml, 8)
        assert "android.permission.REQUEST_INSTALL_PACKAGES" in chk_strs
        assert "android.permission.MANAGE_EXTERNAL_STORAGE" in chk_strs
        print("  [OK] AndroidManifest.xml patched (REQUEST_INSTALL_PACKAGES added)")

        with zipfile.ZipFile(raw_tmp, "w") as zout:
            for info in zin.infolist():
                if is_sig_entry(info.filename):
                    continue
                name = info.filename
                if name == "lib/arm64-v8a/libassembly-store.so":
                    data = new_store
                elif name == "lib/arm64-v8a/libxamarin-app.so":
                    data = new_xapp
                elif name == "AndroidManifest.xml":
                    data = new_axml
                else:
                    data = zin.read(name)

                zi = zipfile.ZipInfo(name, info.date_time)
                zi.external_attr = info.external_attr
                zi.flag_bits = info.flag_bits & ~0x8
                if name.endswith(".so") or name == "resources.arsc" or name == "assets/pc-server.zip":
                    ctype = zipfile.ZIP_STORED
                else:
                    ctype = info.compress_type
                zi.compress_type = ctype
                zout.writestr(zi, data, compress_type=ctype)

    print("[*] Running zipalign -f -P 16 4 ...")
    subprocess.run([ZIPALIGN, "-f", "-P", "16", "4", raw_tmp, aligned_tmp], check=True)
    os.remove(raw_tmp)

    print("[*] Signing 4.9.1 APK (AOSP testkey, ANDROID, v1+v2+v3) ...")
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
    verify(OUT_APK)
    print(f"[DONE] {OUT_SHA} ({apk_sha})")


if __name__ == "__main__":
    main()
