import hashlib
import io
import json
import os
import struct
import subprocess
import zipfile
import lz4.block

OUT_DIR = os.environ.get("PGR_OUT_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "out")))
OUT_APK = os.path.join(OUT_DIR, "PGR_Local_Server_7.0.0_Global.apk")
OUT_SHA = OUT_APK + ".sha256"
SERVER_PACK_SHA = os.path.join(OUT_DIR, "server-pack-7.0.0.zip.sha256")
OLD_APK = r"./work/base_host.apk"
OLD_BAK = r".\Output\asc_net.db.bak"
EXTRACT_DIR = r"./work\verify_extracted"
BUILD_TOOLS = os.environ.get("ANDROID_BUILD_TOOLS", os.path.join(os.environ.get("ANDROID_HOME", ""), "build-tools", "35.0.0"))
ZIPALIGN = os.path.join(BUILD_TOOLS, "zipalign.exe" if os.name == "nt" else "zipalign")
APKSIGNER = os.path.join(BUILD_TOOLS, "apksigner.bat" if os.name == "nt" else "apksigner")
AAPT2 = os.path.join(BUILD_TOOLS, "aapt2.exe" if os.name == "nt" else "aapt2")
NOTICE_NAME = "必读：资源免费，禁止倒卖！！！.txt"
NOTICE_SHA256 = "DF18C2D592A3FAD3E773A2F738162251D726468A6E31DCCCD85BFD72900E2567"

os.makedirs(EXTRACT_DIR, exist_ok=True)

print("=== 1. File Integrity & Untouched Originals ===")
new_sz = os.path.getsize(OUT_APK)
new_sha = hashlib.sha256(open(OUT_APK, "rb").read()).hexdigest()
print(f"7.0.0 APK: {new_sz:,} B ({new_sz/1048576:.2f} MiB) sha256={new_sha}")

old_sz = os.path.getsize(OLD_APK)
old_sha = hashlib.sha256(open(OLD_APK, "rb").read()).hexdigest()
print(f"4.9.1 APK (untouched): {old_sz:,} B sha256={old_sha}")
assert old_sha.startswith("0da470d9"), f"4.9.1 APK hash changed unexpectedly: {old_sha}"

bak_sz = os.path.getsize(OLD_BAK)
print(f"asc_net.db.bak (untouched): {bak_sz:,} B")
assert bak_sz == 2715648, f"asc_net.db.bak size changed: {bak_sz}"

print("\n=== 2. ZIP & Inner pc-server.zip Checks ===")
with zipfile.ZipFile(OUT_APK, "r") as z:
    assert z.testzip() is None, "Outer APK testzip failed!"
    # Check stored alignment
    so_bad = [i.filename for i in z.infolist() if (i.filename.endswith(".so") or i.filename == "resources.arsc") and i.compress_type != zipfile.ZIP_STORED]
    assert not so_bad, f"Non-STORED .so/arsc: {so_bad}"
    arm64_libs = [n for n in z.namelist() if n.startswith("lib/arm64-v8a/")]
    x86_libs = [n for n in z.namelist() if n.startswith("lib/x86_64/")]
    assert len(arm64_libs) == 12 and x86_libs == [], f"arm64={len(arm64_libs)}, x86={len(x86_libs)}"
    assert "lib/arm64-v8a/libascnet_p2p.so" in z.namelist(), "Missing lib/arm64-v8a/libascnet_p2p.so!"
    print(f"Outer APK testzip=OK | arm64_libs={len(arm64_libs)} (incl. libascnet_p2p.so) | x86_libs=0 | all .so/arsc ZIP_STORED")

    gm_html = z.read("assets/server-resources/Web/gm/index.html").decode("utf-8")
    assert "PGR Local Server 7.0.0 · Mod by KhanhNguyen9872" in gm_html
    print("GM HTML title verified: 7.0.0")

    pc_bytes = z.read("assets/pc-server.zip")
    assert len(pc_bytes) < 100_000, f"Expected thin pc-server.zip (<100 KB), got {len(pc_bytes):,} B"
    with zipfile.ZipFile(io.BytesIO(pc_bytes), "r") as zp:
        assert zp.testzip() is None, "Inner pc-server.zip testzip failed!"
        nh = hashlib.sha256(zp.read(NOTICE_NAME)).hexdigest().upper()
        assert nh == NOTICE_SHA256, f"Notice SHA-256 mismatch: {nh}"
        cfg = json.loads(zp.read("Configs/config.json").decode("utf-8"))
        assert cfg["Database"]["Provider"] == "SqlSugar" and cfg["Database"]["SqlSugarDbType"] == "Sqlite"
        names = zp.namelist()
        assert not any(n.startswith("table/") for n in names), "Thin pc-server.zip must NOT contain table/!"
        assert not any(n.startswith("Data/") for n in names), "Thin pc-server.zip must NOT contain Data/!"
        assert "bundled_server_pack.sha256" not in names, "Thin pc-server.zip must NOT contain bundled_server_pack.sha256!"
        print(f"Inner THIN pc-server.zip testzip=OK | size={len(pc_bytes):,} B | entries={len(names)} | notice SHA256=OK | config=SqlSugar/Sqlite | table/Data=0")

    print("\n=== 3. Assembly Store 374/374 XALZ + libxamarin-app.so ===")
    store = z.read("lib/arm64-v8a/libassembly-store.so")
    xam = z.read("lib/arm64-v8a/libxamarin-app.so")
    xaba = 0x4000
    desc_base = 0x6614
    xam_base = 0xb6b30
    target_indices = {177, 179, 180, 181, 182, 183, 352}
    intervals = []
    for didx in range(374):
        u, loaded, d_off = struct.unpack_from("<3I", xam, xam_base + didx * 12)
        intervals.append((d_off, d_off + u, didx, u))
    intervals.sort()
    for (s1, e1, d1, _), (s2, e2, d2, _) in zip(intervals, intervals[1:]):
        assert e1 <= s2, f"OVERLAP in libxamarin-app.so! didx={d1} [{hex(s1)}..{hex(e1)}) overlaps didx={d2} [{hex(s2)}..{hex(e2)})"
    buf_sz = struct.unpack_from("<I", xam, 0xA514C)[0]
    cache_vaddr = struct.unpack_from("<Q", xam, 0x3F8)[0]
    assert intervals[-1][1] <= buf_sz, f"Buffer overflow: {intervals[-1][1]} > {buf_sz}"
    assert 0xC2C10 + buf_sz == cache_vaddr, f"cache_vaddr mismatch: {hex(0xC2C10 + buf_sz)} != {hex(cache_vaddr)}"
    print(f"libxamarin-app.so ZERO OVERLAPS across 374 descriptors! buf_sz={hex(buf_sz)} ({buf_sz:,} B), cache={hex(cache_vaddr)}")
    for i in range(374):
        doff, dsz, *_ = struct.unpack_from("<7I", store, desc_base + i * 28)
        blob = store[xaba + doff : xaba + doff + dsz]
        assert blob[:4] == b"XALZ", f"Non-XALZ at {i}"
        d_idx, ulen = struct.unpack_from("<II", blob, 4)
        x_ulen = struct.unpack_from("<I", xam, xam_base + d_idx * 12)[0]
        assert x_ulen == ulen, f"xamarin-app mismatch at idx={i} desc_idx={d_idx}: {x_ulen} != {ulen}"
        dec = lz4.block.decompress(blob[12:], uncompressed_size=ulen)
        assert len(dec) == ulen, f"decompressed len mismatch at {i}"
        if i in (179, 180, 181, 182, 183):
            assert len(dec) < 16384, f"Expected stub AscNet DLL at idx={i}, got {len(dec):,} B!"
        if i == 177:
            assert ".ready-v73".encode("utf-16le") in dec, "Missing .ready-v73 marker in idx 177!"
            assert ".ready-vb".encode("utf-16le") not in dec, "Old .ready-vb still present in idx 177!"
            assert ".ready-v72".encode("utf-16le") not in dec, "Old .ready-v72 still present in idx 177!"
        if i == 352:
            old_icon = struct.pack("<I", 0x7f030000)
            new_icon = struct.pack("<I", 0x7f010000)
            assert dec.count(old_icon) == 0, f"Old icon 0x7f030000 still found in idx 352 ({dec.count(old_icon)}x)!"
            assert dec.count(new_icon) >= 2, f"Expected >=2 new icon 0x7f010000 in idx 352, got {dec.count(new_icon)}!"
        if i in target_indices:
            open(os.path.join(EXTRACT_DIR, f"{i}.dll"), "wb").write(dec)
    print("ALL 374/374 XALZ assemblies decompressed cleanly & match libxamarin-app.so! idx 179..183 are stubs, idx 177 has .ready-v73, idx 352 has icon 0x7f010000!")

# Verify standalone server-pack-7.0.0.zip on disk still holds full core
sp_zip = SERVER_PACK_SHA[:-7]
assert os.path.exists(sp_zip) and os.path.exists(SERVER_PACK_SHA), "Missing server-pack-7.0.0.zip or .sha256 on disk!"
disk_sp_sha = open(SERVER_PACK_SHA, "r", encoding="utf-8").read().strip().split()[0].lower()
actual_sp_sha = hashlib.sha256(open(sp_zip, "rb").read()).hexdigest().lower()
assert disk_sp_sha == actual_sp_sha, f"server-pack sha256 mismatch: {disk_sp_sha} != {actual_sp_sha}"
with zipfile.ZipFile(sp_zip, "r") as zsp:
    assert zsp.testzip() is None
    for req in (
        "dlls/AscNet.Logging.dll", "dlls/AscNet.Common.dll", "dlls/AscNet.GameServer.dll",
        "dlls/AscNet.SDKServer.dll", "dlls/AscNet.dll",
        "resources/table/manifest.json",
        "resources/table/share/bigworld/fuben/Stage.tsv",
        "resources/table/share/statussyncfight/gameplay/relink/Wrestle2Action.tsv",
        "resources/Configs/OfflineMirror/pack_index.bin",
        "resources/Configs/OfflineMirror/pack_mirror.json",
        "resources/Configs/OfflineMirror/Client2Cdn.json",
        "resources/Configs/OfflineMirror/LastBuildVersion.json",
        "resources/Configs/OfflineMirror/launch/index",
    ):
        assert req in zsp.namelist(), f"Missing {req} in server-pack-7.0.0.zip!"
print(f"Standalone server-pack-7.0.0.zip OK: {os.path.getsize(sp_zip):,} B sha256={actual_sp_sha}")

print("\n=== 4. zipalign / apksigner / aapt2 ===")
subprocess.run([ZIPALIGN, "-c", "-P", "16", "4", OUT_APK], check=True)
print("zipalign -c -P 16 4: OK")

EXPECTED_CERT_SHA256 = "a40da80a59d170caa950cf15c18c454d47a39b26989d8b640ecd745ba71bf5dc"
v = subprocess.run([APKSIGNER, "verify", "--min-sdk-version", "21", "--print-certs", "-v", OUT_APK], capture_output=True, text=True, check=True)
for ln in v.stdout.splitlines():
    if any(k in ln for k in ("Verifies", "Verified using", "Signer #1 certificate DN", "SHA-256")):
        print(" ", ln)
assert "Verified using v1 scheme (JAR signing): true" in v.stdout, "v1 signing missing!"
assert "Verified using v2 scheme (APK Signature Scheme v2): true" in v.stdout, "v2 signing missing!"
assert "Verified using v3 scheme (APK Signature Scheme v3): true" in v.stdout, "v3 signing missing!"
assert f"Signer #1 certificate SHA-256 digest: {EXPECTED_CERT_SHA256}" in v.stdout, "Unexpected signer cert SHA-256!"

rb = subprocess.run([AAPT2, "dump", "badging", OUT_APK], capture_output=True, text=True, check=True)
for ln in rb.stdout.splitlines():
    if any(k in ln for k in ("package:", "application-label:", "native-code:", "sdkVersion:", "targetSdkVersion:")):
        print(" ", ln)

rp = subprocess.run([AAPT2, "dump", "permissions", OUT_APK], capture_output=True, text=True, check=True)
assert "android.permission.REQUEST_INSTALL_PACKAGES" in rp.stdout, "Missing REQUEST_INSTALL_PACKAGES!"
assert "android.permission.MANAGE_EXTERNAL_STORAGE" in rp.stdout, "Missing MANAGE_EXTERNAL_STORAGE!"
print("  permissions: REQUEST_INSTALL_PACKAGES + MANAGE_EXTERNAL_STORAGE OK")

assert os.path.exists(OUT_SHA), f"Missing {OUT_SHA}"
sha_line = open(OUT_SHA, "r", encoding="utf-8").read().strip().split()[0].lower()
assert sha_line == new_sha.lower(), f".sha256 mismatch: {sha_line} != {new_sha}"
print(f"  .sha256 sidecar OK: {sha_line}")
