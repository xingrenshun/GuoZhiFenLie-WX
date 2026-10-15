#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""UI 纹理压缩第一步：把「尺寸非 4 倍数」的 PNG 补齐到 4 的倍数，并同步修正九宫格 spriteBorder。
原因：DXT/Crunch 要求宽高均为 4 的倍数，不满足会**静默**回退为未压缩 RGBA32（无任何报错）。
用法:
  python pad_ui_textures.py plan     # 只列出目标
  python pad_ui_textures.py apply    # 备份并执行
"""
import os
import re
import shutil
import struct
import sys
from datetime import datetime

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))  # .workbuddy/tools -> 项目根
PROJECT = os.path.dirname(ROOT) if os.path.basename(ROOT) == ".workbuddy" else ROOT
PROJECT = r"D:/WXgame/GuoZhiFenLie(2)"
ASSETS = os.path.join(PROJECT, "Assets")

SKIP_DIR_PARTS = ("\\Editor", "/Editor", "OPS", "ByteGame", "DOTween", "WebGLTemplates",
                  "StarkSDK", "ExternalDependencyManager")


def pad4(v):
    return (v + 3) // 4 * 4


def png_size(path):
    with open(path, "rb") as f:
        head = f.read(26)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        return None
    return struct.unpack(">II", head[16:24])


def meta_maxsize(meta_path):
    try:
        txt = open(meta_path, encoding="utf-8", errors="ignore").read()
    except OSError:
        return 2048
    m = re.search(r"^\s*maxTextureSize:\s*(-?\d+)", txt, re.M)
    return int(m.group(1)) if m else 2048


def imported_size(w, h, mx):
    if mx and max(w, h) > mx:
        k = mx / float(max(w, h))
        return int(w * k), int(h * k)
    return w, h


def meta_sprite_mode(meta_path):
    try:
        txt = open(meta_path, encoding="utf-8", errors="ignore").read()
    except OSError:
        return 1
    m = re.search(r"^\s*spriteMode:\s*(-?\d+)", txt, re.M)
    return int(m.group(1)) if m else 1


def collect():
    rows, skipped_atlas = [], []
    for root, dirs, files in os.walk(ASSETS):
        if any(k in root for k in SKIP_DIR_PARTS):
            continue
        for f in files:
            if not f.lower().endswith(".png"):
                continue
            p = os.path.join(root, f)
            wh = png_size(p)
            if not wh:
                continue
            w, h = wh
            meta = p + ".meta"
            mx = meta_maxsize(meta)
            iw, ih = imported_size(w, h, mx)
            if iw % 4 == 0 and ih % 4 == 0:
                continue
            rec = {"path": p, "rel": os.path.relpath(p, PROJECT), "src": (w, h),
                   "imp": (iw, ih), "max": mx, "px": iw * ih,
                   "spriteMode": meta_sprite_mode(meta)}
            # spriteMode=2 是多切片雪碧图：补边会让子图 rect 整体位移，跳过
            if rec["spriteMode"] == 2:
                skipped_atlas.append(rec)
            else:
                rows.append(rec)
    return sorted(rows, key=lambda r: -r["px"]), sorted(skipped_atlas, key=lambda r: -r["px"])


def main():
    mode = sys.argv[1] if len(sys.argv) > 1 else "plan"
    rows, skipped_atlas = collect()
    total_px = sum(r["px"] for r in rows)
    print(f"尺寸非 4 倍数、且可安全补边的 PNG：{len(rows)} 张，导入像素 {total_px/1e6:.2f} Mpx")
    print(f"  当前按未压缩 RGBA32 ≈ {total_px*4/1048576:.2f} MiB")
    print(f"  补边后 DXT5        ≈ {total_px*1/1048576:.2f} MiB")
    print(f"  补边后 DXT5+Crunch ≈ {total_px*0.75/1048576:.2f} MiB")
    if skipped_atlas:
        px = sum(r["px"] for r in skipped_atlas)
        print(f"\n[跳过] spriteMode=2 多切片图 {len(skipped_atlas)} 张（补边会错位子图），"
              f"约 {px*4/1048576:.2f} MiB 未压缩：")
        for r in skipped_atlas:
            print(f"  {r['imp'][0]}x{r['imp'][1]:<6} {r['rel']}")
    print()

    if mode == "plan":
        for r in rows[:60]:
            print(f"  {r['imp'][0]}x{r['imp'][1]:<6} -> {pad4(r['imp'][0])}x{pad4(r['imp'][1]):<6} {r['rel']}")
        if len(rows) > 60:
            print(f"  ... 其余 {len(rows)-60} 张")
        return

    stamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    backup_root = os.path.join(PROJECT, f"Backup_PadUI_{stamp}")
    changed = border_fixed = 0
    for r in rows:
        p = r["path"]
        img = Image.open(p)
        w, h = img.size
        nw, nh = pad4(w), pad4(h)
        if (nw, nh) == (w, h):
            continue
        rel = os.path.relpath(p, PROJECT)
        bdir = os.path.join(backup_root, os.path.dirname(rel))
        os.makedirs(bdir, exist_ok=True)
        shutil.copy2(p, os.path.join(bdir, os.path.basename(p)))
        if os.path.exists(p + ".meta"):
            shutil.copy2(p + ".meta", os.path.join(bdir, os.path.basename(p) + ".meta"))

        ox, oy = (nw - w) // 2, (nh - h) // 2
        has_alpha = img.mode in ("RGBA", "LA", "P") and "transparency" in img.info or img.mode == "RGBA"
        rgba = img.convert("RGBA")
        canvas = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
        canvas.paste(rgba, (ox, oy))
        canvas.save(p, format="PNG", optimize=True)

        # 同步修正九宫格边框（内容整体偏移 ox/oy）
        meta = p + ".meta"
        if os.path.exists(meta):
            txt = open(meta, encoding="utf-8", errors="ignore").read()
            m = re.search(r"spriteBorder: \{x: (-?\d+), y: (-?\d+), z: (-?\d+), w: (-?\d+)\}", txt)
            if m:
                x, y, z, ww = (int(g) for g in m.groups())
                if any(v != 0 for v in (x, y, z, ww)):
                    new = (x + ox, y + oy, z + ox, ww + oy)
                    txt = txt.replace(m.group(0),
                                      f"spriteBorder: {{x: {new[0]}, y: {new[1]}, z: {new[2]}, w: {new[3]}}}")
                    with open(meta, "w", encoding="utf-8", newline="") as fh:
                        fh.write(txt)
                    border_fixed += 1
                    print(f"    [border] {rel}: {m.group(0)} -> {new}")
        changed += 1
        print(f"  {rel}: {w}x{h} -> {nw}x{nh}  (+{ox},{oy})")

    print(f"\n补齐 {changed} 张，修正九宫格 {border_fixed} 个")
    print(f"备份: {backup_root}")


if __name__ == "__main__":
    main()
