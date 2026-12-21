"""Zero-dependency QR Code generator (Versions 1..4, Byte Mode, ECC Level L).

Supports UTF-8 payloads up to 78 bytes, ideal for Android 11+ wireless ADB
QR pairing: ``WIFI:T:ADB;S:<service>;P:<password>;;``
"""

from __future__ import annotations
from typing import List

_DATA_CODEWORDS = [0, 19, 34, 55, 80]
_ECC_CODEWORDS = [0, 7, 10, 15, 20]
_ALIGN_POS = [0, 0, 18, 22, 26]

_GF_EXP = [0] * 512
_GF_LOG = [0] * 256
_x = 1
for _i in range(255):
    _GF_EXP[_i] = _x
    _GF_LOG[_x] = _i
    _x <<= 1
    if _x & 0x100:
        _x ^= 0x11D
for _i in range(255, 512):
    _GF_EXP[_i] = _GF_EXP[_i - 255]


def _gf_mul(a: int, b: int) -> int:
    if a == 0 or b == 0:
        return 0
    return _GF_EXP[_GF_LOG[a] + _GF_LOG[b]]


def _rs_ecc(data: List[int], ecc_len: int) -> List[int]:
    gen = [0] * (ecc_len + 1)
    gen[0] = 1
    for i in range(ecc_len):
        factor = _GF_EXP[i]
        for j in range(i + 1, 0, -1):
            gen[j] ^= _gf_mul(gen[j - 1], factor)

    msg = list(data) + [0] * ecc_len
    for i in range(len(data)):
        coef = msg[i]
        if coef != 0:
            for j in range(len(gen)):
                msg[i + j] ^= _gf_mul(gen[j], coef)
    return msg[len(data):]


def encode_matrix(text: str) -> List[List[bool]]:
    payload = (text or "").encode("utf-8")
    version = 0
    for v in range(1, 5):
        if len(payload) + 2 <= _DATA_CODEWORDS[v]:
            version = v
            break
    if version == 0:
        raise ValueError("QR payload too long (max 78 UTF-8 bytes).")

    data_cap = _DATA_CODEWORDS[version]
    ecc_len = _ECC_CODEWORDS[version]

    bits: List[bool] = []

    def append_bits(val: int, count: int) -> None:
        for i in range(count - 1, -1, -1):
            bits.append(((val >> i) & 1) != 0)

    append_bits(0x4, 4)  # Byte mode
    append_bits(len(payload), 8)
    for b in payload:
        append_bits(b, 8)

    max_bits = data_cap * 8
    term = min(4, max_bits - len(bits))
    bits.extend([False] * term)
    while len(bits) % 8 != 0:
        bits.append(False)

    data: List[int] = []
    for i in range(0, len(bits), 8):
        val = 0
        for b in range(8):
            if bits[i + b]:
                val |= 1 << (7 - b)
        data.append(val)

    alt = True
    while len(data) < data_cap:
        data.append(0xEC if alt else 0x11)
        alt = not alt

    full = data + _rs_ecc(data, ecc_len)
    size = 17 + version * 4
    mod = [[False] * size for _ in range(size)]
    is_func = [[False] * size for _ in range(size)]

    def set_func(x: int, y: int, dark: bool) -> None:
        if 0 <= x < size and 0 <= y < size:
            mod[y][x] = dark
            is_func[y][x] = True

    def place_finder(x0: int, y0: int) -> None:
        for dy in range(7):
            for dx in range(7):
                border = dx in (0, 6) or dy in (0, 6)
                center = 2 <= dx <= 4 and 2 <= dy <= 4
                set_func(x0 + dx, y0 + dy, border or center)

    place_finder(0, 0)
    place_finder(size - 7, 0)
    place_finder(0, size - 7)

    for i in range(8):
        set_func(7, i, False)
        set_func(i, 7, False)
        set_func(size - 8, i, False)
        set_func(size - 1 - i, 7, False)
        set_func(7, size - 1 - i, False)
        set_func(i, size - 8, False)

    for i in range(8, size - 8):
        dark = (i % 2) == 0
        set_func(i, 6, dark)
        set_func(6, i, dark)

    ap = _ALIGN_POS[version]
    if ap > 0:
        for dy in range(-2, 3):
            for dx in range(-2, 3):
                set_func(ap + dx, ap + dy, max(abs(dx), abs(dy)) != 1)

    set_func(8, size - 8, True)
    for i in range(9):
        is_func[8][i] = True
        is_func[i][8] = True
    for i in range(8):
        is_func[8][size - 1 - i] = True
        is_func[size - 1 - i][8] = True

    bit_idx = 0
    total_bits = len(full) * 8
    up = True
    right = size - 1
    while right >= 1:
        if right == 6:
            right = 5
        for vert in range(size):
            y = (size - 1 - vert) if up else vert
            for j in range(2):
                x = right - j
                if is_func[y][x]:
                    continue
                dark = False
                if bit_idx < total_bits:
                    dark = ((full[bit_idx >> 3] >> (7 - (bit_idx & 7))) & 1) != 0
                    bit_idx += 1
                if ((x + y) & 1) == 0:
                    dark = not dark
                mod[y][x] = dark
        up = not up
        right -= 2

    # Format bits for ECC=L (01), Mask=0 (000) -> 0x77C4
    fmt = 0x77C4
    for i in range(6):
        mod[8][i] = ((fmt >> (14 - i)) & 1) != 0
    mod[8][7] = ((fmt >> 8) & 1) != 0
    mod[8][8] = ((fmt >> 7) & 1) != 0
    mod[7][8] = ((fmt >> 6) & 1) != 0
    for i in range(6):
        mod[5 - i][8] = ((fmt >> (5 - i)) & 1) != 0
    for i in range(7):
        mod[size - 1 - i][8] = ((fmt >> (14 - i)) & 1) != 0
    for i in range(8):
        mod[8][size - 8 + i] = ((fmt >> (7 - i)) & 1) != 0

    return mod
