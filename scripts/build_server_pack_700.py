import hashlib
import os
import zipfile

WORK = os.environ.get("PGR_WORK_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "work")))
INFINITE_LOOP = os.path.join(WORK, "InfiniteLoop")
RES_ROOT = os.path.join(INFINITE_LOOP, "Resources")
OUT_DIR = os.environ.get("PGR_OUT_DIR", os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "out")))
OUT_ZIP = os.path.join(OUT_DIR, "server-pack-7.0.0.zip")
OUT_SHA = OUT_ZIP + ".sha256"

FIXED_DT = (2026, 1, 1, 0, 0, 0)

DLL_ENTRIES = [
    ("dlls/AscNet.Logging.dll", os.path.join(INFINITE_LOOP, "AscNet.Logging", "bin", "Release", "net8.0", "AscNet.Logging.dll")),
    ("dlls/AscNet.Common.dll", os.path.join(INFINITE_LOOP, "AscNet.Common", "bin", "Release", "net8.0", "AscNet.Common.dll")),
    ("dlls/AscNet.GameServer.dll", os.path.join(INFINITE_LOOP, "AscNet.GameServer", "bin", "Release", "net8.0", "AscNet.GameServer.dll")),
    ("dlls/AscNet.SDKServer.dll", os.path.join(INFINITE_LOOP, "AscNet.SDKServer", "bin", "Release", "net8.0", "AscNet.SDKServer.dll")),
    ("dlls/AscNet.dll", os.path.join(INFINITE_LOOP, "AscNet", "bin", "Release", "net8.0", "AscNet.dll")),
]

REQUIRED_TSVS = [
    "resources/table/manifest.json",
    "resources/table/share/bigworld/fuben/Stage.tsv",
    "resources/table/share/bigworld/fuben/bigworldmainline/teamsyspreset/BigWorldStageTeamPresetConfig.tsv",
    "resources/table/share/statussyncfight/gameplay/relink/Counter2Config.tsv",
    "resources/table/share/statussyncfight/gameplay/relink/Wrestle2Action.tsv",
    "resources/table/share/statussyncfight/gameplay/relink/Wrestle2Config.tsv",
    "resources/table/share/statussyncfight/level/BigWorldStageLevel.tsv",
]


REQUIRED_MIRROR_FILES = [
    "resources/Configs/OfflineMirror/pack_index.bin",
    "resources/Configs/OfflineMirror/pack_mirror.json",
    "resources/Configs/OfflineMirror/Client2Cdn.json",
    "resources/Configs/OfflineMirror/LastBuildVersion.json",
    "resources/Configs/OfflineMirror/launch/index",
]

EXCLUDED_OFFLINE_FLAGS = {"cdn_mode.txt", "force_open_events.txt"}


def _write_deterministic(zout: zipfile.ZipFile, arcname: str, data: bytes) -> None:
    zi = zipfile.ZipInfo(arcname, FIXED_DT)
    zi.compress_type = zipfile.ZIP_DEFLATED
    zi.external_attr = 0o644 << 16
    zout.writestr(zi, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=6)


def build_server_pack() -> tuple[str, str]:
    os.makedirs(OUT_DIR, exist_ok=True)
    tmp_zip = OUT_ZIP + ".tmp"

    for arcname, path in DLL_ENTRIES:
        assert os.path.exists(path), f"Missing compiled DLL: {path}"

    resource_files: list[tuple[str, str]] = []
    for sub in ("Configs", "Data", "table"):
        sub_dir = os.path.join(RES_ROOT, sub)
        for root, dirs, files in os.walk(sub_dir):
            dirs.sort()
            for fn in sorted(files):
                full = os.path.join(root, fn)
                rel = os.path.relpath(full, RES_ROOT).replace("\\", "/")
                if (
                    rel == "Configs/config.json"
                    or rel.startswith("Configs/Offline/")
                    or rel.startswith("Configs/Notices/4.")
                    or rel.startswith("regions/")
                ):
                    continue
                resource_files.append((f"resources/{rel}", full))
    # Ship static CDN mirror assets under Configs/OfflineMirror/ so already-installed thin APKs
    # (which skip resources/Configs/Offline/ to protect user flags) extract them cleanly.
    offline_dir = os.path.join(RES_ROOT, "Configs", "Offline")
    if os.path.isdir(offline_dir):
        for root, dirs, files in os.walk(offline_dir):
            dirs.sort()
            for fn in sorted(files):
                if fn.lower() in EXCLUDED_OFFLINE_FLAGS:
                    continue
                full = os.path.join(root, fn)
                sub_rel = os.path.relpath(full, offline_dir).replace("\\", "/")
                resource_files.append((f"resources/Configs/OfflineMirror/{sub_rel}", full))
    resource_files.sort(key=lambda pair: pair[0])

    with zipfile.ZipFile(tmp_zip, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zout:
        for arcname, full in DLL_ENTRIES:
            _write_deterministic(zout, arcname, open(full, "rb").read())
        for arcname, full in resource_files:
            _write_deterministic(zout, arcname, open(full, "rb").read())

    os.replace(tmp_zip, OUT_ZIP)

    with zipfile.ZipFile(OUT_ZIP, "r") as zchk:
        assert zchk.testzip() is None, "server-pack-7.0.0.zip testzip failed!"
        names = set(zchk.namelist())
        for arcname, _ in DLL_ENTRIES:
            assert arcname in names, f"Missing DLL in server-pack: {arcname}"
        for req in REQUIRED_TSVS:
            assert req in names, f"Missing required TSV in server-pack: {req}"
        for req in REQUIRED_MIRROR_FILES:
            assert req in names, f"Missing required mirror file in server-pack: {req}"
        assert "resources/Configs/config.json" not in names, "config.json must not be in server-pack!"
        bad_offline = [n for n in names if n.startswith("resources/Configs/Offline/")]
        assert not bad_offline, f"Configs/Offline must not be in server-pack: {bad_offline}"

    digest = hashlib.sha256(open(OUT_ZIP, "rb").read()).hexdigest().lower()
    with open(OUT_SHA, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"{digest}  server-pack-7.0.0.zip\n")

    print(
        f"[DONE] {OUT_ZIP}: {os.path.getsize(OUT_ZIP):,} B "
        f"({os.path.getsize(OUT_ZIP) / 1048576:.2f} MiB) "
        f"entries={len(DLL_ENTRIES) + len(resource_files)} sha256={digest}"
    )
    print(f"[DONE] {OUT_SHA}")
    return OUT_ZIP, digest


if __name__ == "__main__":
    build_server_pack()
