#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""修正版审计：按 Unity 的「四舍五入」计算导入尺寸（此前用 int() 截断导致假阴性）。
用法: python audit_textures_v2.py [项目根]
"""
import os
import re
import struct
import sys

ROOT = r"D:/WXgame/GuoZhiFenLie(2)"
ASSETS = os.path.join(ROOT, "Assets")
SKIP = ("\\Editor", "/Editor", "OPS", "ByteGame", "DOTween", "WebGLTemplates",
        "StarkSDK", "ExternalDependencyManager")


def pad4(v):
    return (v + 3) // 4 * 4


def png_size(path):
    with open(path, "rb") as f:
        head = f.read(26)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        return None
    return struct.unpack(">II", head[16:24])


def meta_field(meta_path, field, default):
    try:
        txt = open(meta_path, encoding="utf-8", errors="ignore").read()
    except OSError:
        return default
    m = re.search(r"^\s*%s:\s*(-?\d+)" % field, txt, re.M)
    return int(m.group(1)) if m else default


def unity_import_size(w, h, mx):
    """Unity 的行为：最长边超过 maxTextureSize 时按比例缩放，尺寸四舍五入"""
    if mx and max(w, h) > mx:
        k = mx / float(max(w, h))
        return max(4, int(round(w * k))), max(4, int(round(h * k)))
    return w, h


def main():
    rows = []
    for root, dirs, files in os.walk(ASSETS):
        if any(k in root for k in SKIP):
            continue
        for f in files:
            if not f.lower().endswith(".png"):
                continue
            p = os.path.join(root, f)
            wh = png_size(p)
            if not wh:
                continue
            w, h = wh
            mx = meta_field(p + ".meta", "maxTextureSize", 2048)
            iw, ih = unity_import_size(w, h, mx)
            rows.append({"rel": os.path.relpath(p, ROOT), "src": (w, h), "imp": (iw, ih),
                         "mx": mx, "px": iw * ih, "path": p})

    bad = [r for r in rows if r["imp"][0] % 4 or r["imp"][1] % 4]
    scaled = [r for r in bad if r["src"] != r["imp"]]
    plain = [r for r in bad if r["src"] == r["imp"]]

    print(f"扫描 PNG {len(rows)} 张；按 Unity 四舍五入口径，导入尺寸非 4 倍数 = {len(bad)} 张")
    print(f"  其中「源图未缩放」型 {len(plain)} 张（补边源图即可解决）")
    print(f"  其中「源图被 maxTextureSize 缩放」型 {len(scaled)} 张（须直接把源图缩到 4 倍数尺寸）")
    if bad:
        px = sum(r["px"] for r in bad)
        print(f"  合计 {px/1e6:.2f} Mpx → 未压缩 RGBA32 ≈ {px*4/1048576:.2f} MiB "
              f"/ DXT5+Crunch ≈ {px*0.75/1048576:.2f} MiB")
    print("\n=== 需要「缩放到 4 倍数」的（源图过大触发 maxTextureSize 缩放）===")
    for r in sorted(scaled, key=lambda x: -x["px"]):
        tw, th = pad4(r["imp"][0]), pad4(r["imp"][1])
        print(f"  源 {r['src'][0]}x{r['src'][1]:<6} 导入 {r['imp'][0]}x{r['imp'][1]:<6} "
              f"-> 目标 {tw}x{th:<6} maxSize={r['mx']}  {r['rel']}")
    print("\n=== 仍需补边的（源图未缩放）前 20 ===")
    for r in sorted(plain, key=lambda x: -x["px"])[:20]:
        print(f"  源 {r['src'][0]}x{r['src'][1]:<6} {r['rel']}")


if __name__ == "__main__":
    main()
