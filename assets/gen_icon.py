#!/usr/bin/env python3
"""Generate VpnWifiShare icon.png, AppIcon.ico and design candidates (pure stdlib)."""
import math
import os
import struct
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
SIZE = 256
SUP = 3
R = 58.0


def clamp(v, lo, hi):
    return lo if v < lo else (hi if v > hi else v)


def smooth(edge, d):
    t = clamp((edge - d) / (2.0 * edge), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def seg_dist(px, py, x1, y1, x2, y2):
    dx, dy = x2 - x1, y2 - y1
    l2 = dx * dx + dy * dy
    t = clamp(((px - x1) * dx + (py - y1) * dy) / l2, 0.0, 1.0) if l2 else 0.0
    return math.hypot(px - (x1 + t * dx), py - (y1 + t * dy))


def glyph_a(px, py):
    """Relay chevrons: forward flow, no Wi-Fi cliche."""
    d = 1e9
    for ox in (-26.0, 26.0):
        ax, ay = 112.0 + ox, 82.0
        mx, my = 154.0 + ox, 128.0
        bx, by = 112.0 + ox, 174.0
        d = min(d, seg_dist(px, py, ax, ay, mx, my) - 12.0,
                   seg_dist(px, py, mx, my, bx, by) - 12.0)
    return d


def glyph_b(px, py):
    """Two nodes joined by a bridge: VPN -> device."""
    x1, y1, x2, y2 = 94.0, 92.0, 162.0, 164.0
    d = seg_dist(px, py, x1, y1, x2, y2) - 15.0
    d = min(d, math.hypot(px - x1, py - y1) - 25.0,
               math.hypot(px - x2, py - y2) - 25.0)
    # hollow center of each node for a refined link feel
    d = max(d, -(math.hypot(px - x1, py - y1) - 9.5))
    d = max(d, -(math.hypot(px - x2, py - y2) - 9.5))
    return d


def glyph_c(px, py):
    """Geometric T monogram with a terminal node."""
    d = min(seg_dist(px, py, 74.0, 84.0, 182.0, 84.0) - 14.0,
            seg_dist(px, py, 128.0, 84.0, 128.0, 162.0) - 14.0,
            math.hypot(px - 128.0, py - 176.0) - 18.0)
    return d


def box_dist(px, py, x1, y1, x2, y2):
    qx = max(x1 - px, 0.0, px - x2)
    qy = max(y1 - py, 0.0, py - y2)
    return math.hypot(qx, qy)


def key_signal_shapes(px, py, ox=0.0, oy=0.0):
    """Returns (ring_cov, key_cov, hole_cov) for a VPN-hotspot key + signal ring."""
    x, y = px - ox, py - oy
    cx, cy = 112.0, 128.0
    # C-shaped signal ring, open toward the key shaft (lower right)
    ang = math.degrees(math.atan2(cy - y, x - cx))
    a = clamp(ang, 22.0, 315.0)
    ar = math.radians(a)
    qx, qy = cx + 68.0 * math.cos(ar), cy - 68.0 * math.sin(ar)
    ring = smooth(0.8, math.hypot(x - qx, y - qy) - 11.0)
    # key head + shaft + notch (flat geometric, like the reference)
    head = smooth(0.8, math.hypot(x - cx, y - cy) - 42.0)
    shaft = smooth(0.8, box_dist(x, y, cx + 32.0, cy - 14.0, 214.0, cy + 14.0) - 1.0)
    notch = smooth(0.8, box_dist(x, y, 182.0, cy + 14.0, 208.0, cy + 44.0) - 1.0)
    key = max(head, shaft, notch)
    hole = smooth(0.8, math.hypot(x - cx, y - cy) - 15.0)
    return ring, key, hole


def glyph_d(px, py):
    """Keyhole broadcasting signal arcs: VPN access + hotspot in one mark."""
    cx, cy = 128.0, 176.0
    d = 1e9
    for rad, half in ((66.0, 11.0), (40.0, 11.0)):
        ang = math.degrees(math.atan2(cy - py, px - cx))
        a = clamp(ang, 28.0, 152.0)
        ar = math.radians(a)
        qx, qy = cx + rad * math.cos(ar), cy - rad * math.sin(ar)
        d = min(d, math.hypot(px - qx, py - qy) - half)
    d = min(d, math.hypot(px - cx, py - cy) - 19.0,
               seg_dist(px, py, cx, cy, cx, 214.0) - 10.0)
    return d


def glyph_d_hole(px, py):
    return math.hypot(px - 128.0, py - 176.0) - 8.0


def glyph_e(px, py):
    """Rounded hexagon silhouette (signal arcs are punched out in render)."""
    cx, cy = 128.0, 128.0
    d = -1e9
    for k in range(6):
        a = math.radians(60.0 * k)
        nx, ny = math.cos(a), math.sin(a)
        d = max(d, (px - cx) * nx + (py - cy) * ny - 68.0)
    return d - 6.0


def glyph_e_cut(px, py):
    cx, cy = 128.0, 154.0
    d = 1e9
    for rad, half in ((44.0, 8.0), (22.0, 8.0)):
        ang = math.degrees(math.atan2(cy - py, px - cx))
        a = clamp(ang, 28.0, 152.0)
        ar = math.radians(a)
        qx, qy = cx + rad * math.cos(ar), cy - rad * math.sin(ar)
        d = min(d, math.hypot(px - qx, py - qy) - half)
    d = min(d, math.hypot(px - cx, py - cy) - 8.0)
    return d


def glyph_f(px, py):
    """Vertical rounded key: a quieter nod to VPN Hotspot, own geometry."""
    cx, cy = 128.0, 86.0
    d = min(math.hypot(px - cx, py - cy) - 34.0,
            seg_dist(px, py, cx, cy, cx, 196.0) - 12.0,
            box_dist(px, py, cx, 152.0, 168.0, 166.0) - 1.0,
            box_dist(px, py, cx, 180.0, 168.0, 194.0) - 1.0)
    return d


def glyph_f_hole(px, py):
    return math.hypot(px - 128.0, py - 86.0) - 12.0


def glyph_g_lock_body(px, py):
    """Open padlock body (rounded rect)."""
    return box_dist(px, py, 80.0, 134.0, 176.0, 208.0) - 18.0


def glyph_g_shackle(px, py):
    """Open shackle concentric with the lock body: left leg seated, right leg lifted."""
    cx, cy = 128.0, 116.0
    ang = math.degrees(math.atan2(cy - py, px - cx))
    a = clamp(ang, 32.0, 200.0)
    ar = math.radians(a)
    qx, qy = cx + 42.0 * math.cos(ar), cy - 42.0 * math.sin(ar)
    return math.hypot(px - qx, py - qy) - 10.5


def glyph_g_signal(px, py):
    """Signal arc + dot punched into the padlock body."""
    cx, cy = 128.0, 186.0
    ang = math.degrees(math.atan2(cy - py, px - cx))
    a = clamp(ang, 28.0, 152.0)
    ar = math.radians(a)
    qx, qy = cx + 26.0 * math.cos(ar), cy - 26.0 * math.sin(ar)
    return min(math.hypot(px - qx, py - qy) - 7.0,
               math.hypot(px - cx, py - cy) - 6.5)


def glyph_h(px, py):
    """Vertical signal-key: a Wi-Fi arc head + shaft + teeth."""
    cx, cy = 128.0, 88.0
    ang = math.degrees(math.atan2(cy - py, px - cx))
    a = clamp(ang, 24.0, 156.0)
    ar = math.radians(a)
    qx, qy = cx + 38.0 * math.cos(ar), cy - 38.0 * math.sin(ar)
    arc = math.hypot(px - qx, py - qy) - 10.0
    head = math.hypot(px - cx, py - cy) - 16.0
    shaft = box_dist(px, py, 117.0, cy, 139.0, 202.0) - 1.0
    t1 = box_dist(px, py, 128.0, 156.0, 168.0, 170.0) - 1.0
    t2 = box_dist(px, py, 128.0, 182.0, 168.0, 196.0) - 1.0
    return min(arc, head, shaft, t1, t2)


def glyph_h_hole(px, py):
    return math.hypot(px - 128.0, py - 88.0) - 6.0


def poly_sdf(px, py, pts):
    """Signed distance to a convex polygon (negative inside)."""
    d = -1e9
    n = len(pts)
    for i in range(n):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % n]
        ex, ey = x2 - x1, y2 - y1
        length = math.hypot(ex, ey)
        # outward normal for clockwise polygon in screen coords (y down)
        nx, ny = ey / length, -ex / length
        d = max(d, (px - x1) * nx + (py - y1) * ny)
    return d


SHIELD = [(80.0, 144.0), (176.0, 144.0), (176.0, 178.0), (128.0, 224.0), (80.0, 178.0)]


def glyph_m_arcs(px, py):
    cx, cy = 128.0, 116.0
    best = 1e9
    for rad, half in ((84.0, 10.0), (60.0, 10.0), (36.0, 10.0)):
        ang = math.degrees(math.atan2(cy - py, px - cx))
        a = clamp(ang, 26.0, 154.0)
        ar = math.radians(a)
        qx, qy = cx + rad * math.cos(ar), cy - rad * math.sin(ar)
        best = min(best, math.hypot(px - qx, py - qy) - half)
    return best


def glyph_m_shield(px, py):
    return poly_sdf(px, py, SHIELD) - 3.0


def glyph_m_keyhole(px, py):
    return min(math.hypot(px - 128.0, py - 178.0) - 13.0,
               box_dist(px, py, 122.0, 178.0, 134.0, 204.0) - 1.0)


GLYPHS = {'a': glyph_a, 'b': glyph_b, 'c': glyph_c}


def render(variant='b', size=SIZE, sup=SUP):
    n = size * sup
    scale = size / float(SIZE)
    buf = bytearray(n * n * 4)
    fn = GLYPHS.get(variant)
    rad = R * scale
    for iy in range(n):
        py = ((iy + 0.5) / sup) / scale
        for ix in range(n):
            px = ((ix + 0.5) / sup) / scale
            qx = abs(px - SIZE / 2) - (SIZE / 2 - rad)
            qy = abs(py - SIZE / 2) - (SIZE / 2 - rad)
            d = math.hypot(max(qx, 0.0), max(qy, 0.0)) + min(max(qx, qy), 0.0) - rad
            cov = smooth(0.7 * scale, d)
            if cov <= 0.0:
                continue
            if variant in ('m', 'n'):
                # Deep navy-indigo square + cyan Wi-Fi arcs + white shield/keyhole:
                # "securely unlock VPN sharing"; geometry drawn independently.
                t = clamp((px * 0.40 + py * 0.60) / SIZE, 0.0, 1.0)
                if variant == 'm':
                    r = 26.0 + (64.0 - 26.0) * t
                    g = 34.0 + (58.0 - 34.0) * t
                    b = 92.0 + (186.0 - 92.0) * t
                else:
                    r = 24.0 + (88.0 - 24.0) * t
                    g = 30.0 + (48.0 - 30.0) * t
                    b = 86.0 + (192.0 - 86.0) * t
                arc = smooth(0.8 * scale, glyph_m_arcs(px, py))
                r += (56.0 - r) * arc
                g += (214.0 - g) * arc
                b += (245.0 - b) * arc
                shield = smooth(0.8 * scale, glyph_m_shield(px, py))
                hole = smooth(0.8 * scale, glyph_m_keyhole(px, py))
                sw = max(0.0, shield - hole)
                r += (245.0 - r) * sw
                g += (250.0 - g) * sw
                b += (255.0 - b) * sw
            elif variant in ('g', 'h', 'k'):
                if variant == 'k':
                    # Forest green + lime: closer to VPN Hotspot's palette, own "unlocked" mark.
                    r, g, b = 46.0, 125.0, 50.0
                    fg = (198.0, 255.0, 0.0)
                else:
                    t = clamp((px * 0.35 + py * 0.65) / SIZE, 0.0, 1.0)
                    r = 22.0 + (12.0 - 22.0) * t
                    g = 163.0 + (118.0 - 163.0) * t
                    b = 74.0 + (95.0 - 74.0) * t
                    fg = (255.0, 255.0, 255.0)
                if variant in ('g', 'k'):
                    body = smooth(0.8 * scale, glyph_g_lock_body(px, py))
                    shackle = smooth(0.8 * scale, glyph_g_shackle(px, py))
                    cut = smooth(0.8 * scale, glyph_g_signal(px, py))
                    gc = max(0.0, max(body, shackle) - cut)
                else:
                    gc = smooth(0.8 * scale, glyph_h(px, py))
                    hole = smooth(0.8 * scale, glyph_h_hole(px, py))
                    gc = max(0.0, gc - hole)
                r += (fg[0] - r) * gc
                g += (fg[1] - g) * gc
                b += (fg[2] - b) * gc
            elif variant in ('d', 'e', 'f'):
                # Emerald / teal family: secure sharing, distinct from upstream's key logo.
                t = clamp((px * 0.35 + py * 0.65) / SIZE, 0.0, 1.0)
                r = 22.0 + (12.0 - 22.0) * t
                g = 163.0 + (118.0 - 163.0) * t
                b = 74.0 + (95.0 - 74.0) * t
                if variant == 'd':
                    gc = smooth(0.8 * scale, glyph_d(px, py))
                    gh = smooth(0.8 * scale, glyph_d_hole(px, py))
                    gc = max(0.0, gc - gh)
                elif variant == 'e':
                    gc = smooth(0.8 * scale, glyph_e(px, py))
                    cut = smooth(0.8 * scale, glyph_e_cut(px, py))
                    gc = max(0.0, gc - cut)
                else:
                    gc = smooth(0.8 * scale, glyph_f(px, py))
                    gh = smooth(0.8 * scale, glyph_f_hole(px, py))
                    gc = max(0.0, gc - gh)
                r += (255.0 - r) * gc
                g += (255.0 - g) * gc
                b += (255.0 - b) * gc
            elif variant == 'vpn':
                # Deep green rounded square with a subtle diagonal shadow facet.
                dark = 1.0 if (px + py * 1.05) > 340.0 else 0.0
                r, g, b = (45.0 - 7.0 * dark, 125.0 - 11.0 * dark, 50.0 - 8.0 * dark)
                sring, skey, shole = key_signal_shapes(px, py, 7.0, 9.0)
                shadow = max(sring, skey) * (1.0 - shole)
                r += (26.0 - r) * shadow * 0.45
                g += (82.0 - g) * shadow * 0.45
                b += (28.0 - b) * shadow * 0.45
                ring, key, hole = key_signal_shapes(px, py)
                # soft signal-ring green, then bright lime key
                r += (102.0 - r) * ring
                g += (187.0 - g) * ring
                b += (106.0 - b) * ring
                r += (198.0 - r) * key
                g += (255.0 - g) * key
                b += (0.0 - b) * key
                r += (45.0 - r) * hole
                g += (125.0 - g) * hole
                b += (50.0 - b) * hole
            else:
                t = clamp((px * 0.30 + py * 0.70) / SIZE, 0.0, 1.0)
                r = 59.0 + (22.0 - 59.0) * t
                g = 158.0 + (119.0 - 158.0) * t
                b = 255.0 + (255.0 - 255.0) * t
                sheen = max(0.0, 1.0 - py / 76.0) * 0.10
                r += (255.0 - r) * sheen
                g += (255.0 - g) * sheen
                b += (255.0 - b) * sheen
                depth = max(0.0, (py - 176.0) / 80.0) * 0.07
                r += (12.0 - r) * depth
                g += (78.0 - g) * depth
                b += (198.0 - b) * depth
                gc = smooth(0.7 * scale, fn(px, py))
                if gc > 0.0:
                    r += (255.0 - r) * gc
                    g += (255.0 - g) * gc
                    b += (255.0 - b) * gc
            o = (iy * n + ix) * 4
            buf[o] = int(clamp(r, 0, 255) + 0.5)
            buf[o + 1] = int(clamp(g, 0, 255) + 0.5)
            buf[o + 2] = int(clamp(b, 0, 255) + 0.5)
            buf[o + 3] = int(clamp(cov * 255.0, 0, 255) + 0.5)
    return downsample(buf, n, size)


def downsample(buf, src_n, dst_n):
    out = bytearray(dst_n * dst_n * 4)
    f = src_n / dst_n
    for y in range(dst_n):
        y0, y1 = int(y * f), int((y + 1) * f)
        for x in range(dst_n):
            x0, x1 = int(x * f), int((x + 1) * f)
            ar = ag = ab = aa = cnt = 0
            for sy in range(y0, y1):
                for sx in range(x0, x1):
                    o = (sy * src_n + sx) * 4
                    a = buf[o + 3]
                    ar += buf[o] * a
                    ag += buf[o + 1] * a
                    ab += buf[o + 2] * a
                    aa += a
                    cnt += 1
            o = (y * dst_n + x) * 4
            if aa > 0:
                out[o] = min(255, ar // aa)
                out[o + 1] = min(255, ag // aa)
                out[o + 2] = min(255, ab // aa)
                out[o + 3] = aa // cnt
    return out


def chunk(tag, data):
    return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)


def png_bytes(rgba, w, h):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        raw.extend(rgba[y * w * 4:(y + 1) * w * 4])
    return (b'\x89PNG\r\n\x1a\n'
            + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(bytes(raw), 9))
            + chunk(b'IEND', b''))


def write_icon(base, variant_tag):
    png = png_bytes(base, SIZE, SIZE)
    with open(os.path.join(HERE, 'icon.png'), 'wb') as f:
        f.write(png)
    sizes = [16, 32, 48, 64, 128, 256]
    frames = []
    for s in sizes:
        rgba = base if s == SIZE else downsample(base, SIZE, s)
        frames.append((s, png_bytes(rgba, s, s)))
    ico = bytearray(struct.pack('<HHH', 0, 1, len(frames)))
    offset = 6 + 16 * len(frames)
    for s, data in frames:
        ico.extend(struct.pack('<BBBBHHII', s % 256, s % 256, 0, 0, 1, 32, len(data), offset))
        offset += len(data)
    for _, data in frames:
        ico.extend(data)
    with open(os.path.join(HERE, 'AppIcon.ico'), 'wb') as f:
        f.write(ico)
    print('applied variant', variant_tag, 'icon.png', len(png), 'AppIcon.ico', len(ico))


def main():
    root = os.path.dirname(HERE)
    # candidate sheet: A relay, B link nodes, C monogram
    sheet = bytearray(256 * 3 * 256 * 4)
    for i, v in enumerate(('m', 'n', 'g')):
        base = render(v)
        with open(os.path.join(root, '_icon_candidate_' + v + '.png'), 'wb') as f:
            f.write(png_bytes(base, SIZE, SIZE))
        for y in range(SIZE):
            src = y * SIZE * 4
            dst = (y * (SIZE * 3) + i * SIZE) * 4
            sheet[dst:dst + SIZE * 4] = base[src:src + SIZE * 4]
    with open(os.path.join(root, '_icon_candidates.png'), 'wb') as f:
        f.write(png_bytes(sheet, SIZE * 3, SIZE))
    # default applied variant can be overridden via env/arg
    import sys
    chosen = sys.argv[1] if len(sys.argv) > 1 else 'd'
    write_icon(render(chosen), chosen)


if __name__ == '__main__':
    main()
