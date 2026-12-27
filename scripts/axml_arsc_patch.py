import struct


def _encode_utf8_len16(n: int) -> bytes:
    if n < 0x80:
        return bytes((n,))
    return bytes(((n >> 8) | 0x80, n & 0xFF))


def _encode_utf16_len(n: int) -> bytes:
    if n < 0x8000:
        return struct.pack("<H", n)
    return struct.pack("<HH", (n >> 16) | 0x8000, n & 0xFFFF)


def parse_string_pool_strings(buf: bytes, off: int):
    ctype, hsz, csize = struct.unpack_from("<HHI", buf, off)
    if ctype != 0x0001:
        raise ValueError(f"Expected ResStringPool chunk (0x0001) at {off}, got {hex(ctype)}")
    str_cnt, style_cnt, flags, str_start, style_start = struct.unpack_from("<5I", buf, off + 8)
    if style_cnt != 0:
        raise ValueError(f"Styled StringPool not supported (styleCount={style_cnt})")
    is_utf8 = bool(flags & (1 << 8))
    offsets = struct.unpack_from(f"<{str_cnt}I", buf, off + hsz)
    base = off + str_start
    strings = []
    for rel in offsets:
        p = base + rel
        if is_utf8:
            v1 = buf[p]
            p += 1
            if v1 & 0x80:
                p += 1
            v2 = buf[p]
            p += 1
            if v2 & 0x80:
                v2 = ((v2 & 0x7F) << 8) | buf[p]
                p += 1
            strings.append(buf[p : p + v2].decode("utf-8"))
        else:
            clen = struct.unpack_from("<H", buf, p)[0]
            p += 2
            if clen & 0x8000:
                clen = ((clen & 0x7FFF) << 16) | struct.unpack_from("<H", buf, p)[0]
                p += 2
            strings.append(buf[p : p + clen * 2].decode("utf-16-le"))
    return hsz, csize, flags, strings


def rebuild_string_pool_chunk(hsz: int, flags: int, strings: list[str]) -> bytes:
    is_utf8 = bool(flags & (1 << 8))
    str_cnt = len(strings)
    offsets = []
    pool_data = bytearray()
    for s in strings:
        offsets.append(len(pool_data))
        if is_utf8:
            u16_len = len(s.encode("utf-16-le")) // 2
            raw_u8 = s.encode("utf-8")
            pool_data.extend(_encode_utf8_len16(u16_len))
            pool_data.extend(_encode_utf8_len16(len(raw_u8)))
            pool_data.extend(raw_u8)
            pool_data.append(0)
        else:
            raw_u16 = s.encode("utf-16-le")
            pool_data.extend(_encode_utf16_len(len(raw_u16) // 2))
            pool_data.extend(raw_u16)
            pool_data.extend(b"\x00\x00")

    while (hsz + str_cnt * 4 + len(pool_data)) % 4 != 0:
        pool_data.append(0)

    str_start = hsz + str_cnt * 4
    total_size = str_start + len(pool_data)

    out = bytearray(total_size)
    struct.pack_into("<HHI", out, 0, 0x0001, hsz, total_size)
    struct.pack_into("<5I", out, 8, str_cnt, 0, flags, str_start, 0)
    if str_cnt:
        struct.pack_into(f"<{str_cnt}I", out, hsz, *offsets)
    out[str_start:] = pool_data
    return bytes(out)


def patch_container_string_pool(buf: bytes, expected_root_type: int, repl_exact: dict[str, str] | None = None, repl_index: dict[int, str] | None = None) -> tuple[bytes, int]:
    root_type, root_hsz, root_size = struct.unpack_from("<HHI", buf, 0)
    if root_type != expected_root_type:
        raise ValueError(f"Expected root chunk {hex(expected_root_type)}, got {hex(root_type)}")
    if root_size != len(buf):
        raise ValueError(f"Root chunk size {root_size} != buffer len {len(buf)}")

    sp_off = root_hsz
    hsz, old_sp_size, flags, strings = parse_string_pool_strings(buf, sp_off)

    changed = 0
    for i, s in enumerate(strings):
        if repl_index and i in repl_index:
            strings[i] = repl_index[i]
            changed += 1
        elif repl_exact and s in repl_exact:
            strings[i] = repl_exact[s]
            changed += 1

    new_sp = rebuild_string_pool_chunk(hsz, flags, strings)
    delta = len(new_sp) - old_sp_size
    new_buf = bytearray(buf[:sp_off])
    new_buf.extend(new_sp)
    new_buf.extend(buf[sp_off + old_sp_size :])
    struct.pack_into("<I", new_buf, 4, root_size + delta)
    return bytes(new_buf), changed


def patch_axml(axml_bytes: bytes, repl_exact: dict[str, str] | None = None, repl_index: dict[int, str] | None = None) -> tuple[bytes, int]:
    return patch_container_string_pool(axml_bytes, 0x0003, repl_exact=repl_exact, repl_index=repl_index)


def patch_arsc_global_pool(arsc_bytes: bytes, repl_exact: dict[str, str] | None = None, repl_index: dict[int, str] | None = None) -> tuple[bytes, int]:
    return patch_container_string_pool(arsc_bytes, 0x0002, repl_exact=repl_exact, repl_index=repl_index)


def patch_arsc_package_names(arsc_bytes: bytes, new_pkg: str) -> tuple[bytes, int]:
    """Update fixed 256-byte UTF-16LE ResTable_package.name in every RES_TABLE_PACKAGE_TYPE (0x0200) chunk."""
    root_type, root_hsz, root_size = struct.unpack_from("<HHI", arsc_bytes, 0)
    if root_type != 0x0002:
        raise ValueError(f"Expected ResTable header (0x0002), got {hex(root_type)}")
    enc = new_pkg.encode("utf-16-le")
    if len(enc) + 2 > 256:
        raise ValueError(f"Package name too long for ResTable_package.name[128]: {new_pkg}")
    padded_name = enc + b"\x00" * (256 - len(enc))

    buf = bytearray(arsc_bytes)
    off = root_hsz
    count = 0
    while off < len(buf):
        ct, ch, csz = struct.unpack_from("<HHI", buf, off)
        if csz == 0:
            raise ValueError(f"Zero-sized chunk in resources.arsc at {off}")
        if ct == 0x0200:
            buf[off + 12 : off + 12 + 256] = padded_name
            count += 1
        off += csz
    return bytes(buf), count
