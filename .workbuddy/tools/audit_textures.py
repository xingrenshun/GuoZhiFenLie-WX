#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""扫描工程内 PNG：读源尺寸 + .meta 导入设置，定位「非4倍数导致压缩静默失效」的纹理。
用法: python audit_textures.py <项目根> [--top N]
"""
import os
import re
import struct
import sys
from collections import defaultdict

ROOT = sys.argv[1] if len(sys.argv) > 1 else "."

TEXFMT = {1: "Alpha8", 2: "ARGB4444", 3: "RGB24", 4: "RGBA32", 5: "ARGB32",
          7: "RGB565", 10: "DXT1", 12: "DXT5", 13: "RGBA4444", 14: "BGRA32",
          17: "RGB565_2", 30: "ASTC6x6", 47: "ETC2_RGBA8"}


def png_size(path):
    """只读 PNG 头拿宽高"""
    with open(path, "rb") as f:
        head = f.read(26)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        return None
    w, h = struct.unpack(">II", head[16:24])
    return w, h


def meta_settings(meta_path):
    if not os.path.exists(meta_path):
        return {}
    txt = open(meta_path, encoding="utf-8", errors="ignore").read()
    s = {}
    for key, rx, cast in [
        ("maxTextureSize", r"^\s*maxTextureSize:\s*(-?\d+)", int),
        ("nPOTScale", r"^\s*nPOTScale:\s*(-?\d+)", int),
        ("enableMipMap", r"^\s*enableMipMap:\s*(-?\d+)", int),
        ("isReadable", r"^\s*isReadable:\s*(-?\d+)", int),
        ("spriteMode", r"^\s*spriteMode:\s*(-?\d+)", int),
        ("textureType", r"^\s*textureType:\s*(-?\d+)", int),
        ("textureFormat", r"^\s*textureFormat:\s*(-?\d+)", int),
        ("crunchedCompression", r"^\s*crunchedCompression:\s*(-?\d+)", int),
        ("streamingMipmaps", r"^\s*streamingMipmaps:\s*(-?\d+)", int),
        ("alphaIsTransparency", r"^\s*alphaIsTransparency:\s*(-?\d+)", int),
    ]:
        m = re.search(rx, txt, re.M)
        if m:
            try:
                s[key] = cast(m.group(1))
            except Exception:
                pass
    # 平台覆盖里的 format / crunchedCompression / compressionQuality
    plat = re.findall(r"platformSettings:.*?(?=\n  [a-zA-Z]|\Z)", txt, re.S)
    s["platforms"] = re.findall(r"buildTarget:\s*(\w+)\s*\n\s*textureFormat:\s*(-?\d+)[\s\S]*?"
                                r"maxTextureSize:\s*(-?\d+)[\s\S]*?crunchedCompression:\s*(-?\d+)", txt)
    return s


rows = []
for root, dirs, files in os.walk(os.path.join(ROOT, "Assets")):
    if any(k in root for k in ("\\Editor", "/Editor", "OPS", "ByteGame", "DOTween", "WebGLTemplates")):
        continue
    for f in files:
        if not f.lower().endswith(".png"):
            continue
        p = os.path.join(root, f)
        rel = os.path.relpath(p, ROOT)
        wh = png_size(p)
        if not wh:
            continue
        w, h = wh
        st = meta_settings(p + ".meta")
        mx = st.get("maxTextureSize", 2048) or 2048
        iw, ih = w, h
        if max(w, h) > mx:
            k = mx / float(max(w, h))
            iw, ih = int(w * k), int(h * k)
        rows.append({
            "rel": rel, "src": (w, h), "imp": (iw, ih), "bytes": os.path.getsize(p),
            "max": mx, "npot": st.get("nPOTScale", 0), "mip": st.get("enableMipMap", 1),
            "readable": st.get("isReadable", 0), "crunched": st.get("crunchedCompression", 0),
            "fmt": st.get("textureFormat", -1), "type": st.get("textureType", 0),
            "mul4": (iw % 4 == 0 and ih % 4 == 0),
        })

bad = [r for r in rows if not r["mul4"]]
print(f"扫描 PNG {len(rows)} 张；其中导入尺寸非 4 倍数 = {len(bad)} 张\n")

print("=== 非 4 倍数（DXT/Crunch 会静默失效，包内按未压缩 RGBA32 存）===")
print(f"{'导入尺寸':>12} {'源尺寸':>12} {'源KB':>7} {'maxSize':>7} {'nPOT':>5} {'mip':>4} {'crunch':>7} {'fmt':>5}  路径")
tot_px = 0
for r in sorted(bad, key=lambda x: -(x["imp"][0] * x["imp"][1])):
    iw, ih = r["imp"]
    tot_px += iw * ih
    print(f"{f'{iw}x{ih}':>12} {f'{r[chr(115)+chr(114)+chr(99)][0]}x{r['src'][1]}':>12} "
          f"{r['bytes']/1024:7.0f} {r['max']:>7} {r['npot']:>5} {r['mip']:>4} {r['crunched']:>7} {r['fmt']:>5}  {r['rel']}")
print(f"\n非 4 倍数纹理导入像素合计 {tot_px/1e6:.2f} Mpx")
print(f"  · 按未压缩 RGBA32 存储 ≈ {tot_px*4/1048576:.2f} MiB")
print(f"  · 补边后 DXT5         ≈ {tot_px*1/1048576:.2f} MiB")
print(f"  · 补边后 DXT5+Crunch  ≈ {tot_px*0.75/1048576:.2f} MiB")

print("\n=== 汇总：全部纹理按导入尺寸估算 ===")
allpx = sum(r["imp"][0] * r["imp"][1] for r in rows)
print(f"导入像素合计 {allpx/1e6:.2f} Mpx → RGBA32 {allpx*4/1048576:.2f} MiB / DXT5+Crunch {allpx*0.75/1048576:.2f} MiB")
print(f"源 PNG 磁盘占用 {sum(r['bytes'] for r in rows)/1048576:.2f} MiB")

print("\n=== 开了 mipmap 的纹理（UI 图没意义，关掉省 25~33%）===")
mip = [r for r in rows if r["mip"]]
print(f"共 {len(mip)} 张")
for r in sorted(mip, key=lambda x: -(x["imp"][0] * x["imp"][1]))[:15]:
    print(f"  {r['imp'][0]}x{r['imp'][1]:<6} {r['rel']}")

print("\n=== isReadable=1 的纹理（包内多存一份可读副本）===")
rd = [r for r in rows if r["readable"]]
print(f"共 {len(rd)} 张")
for r in rd[:15]:
    print(f"  {r['imp'][0]}x{r['imp'][1]:<6} {r['rel']}")
