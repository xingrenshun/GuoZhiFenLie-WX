#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把「源图过大触发 maxTextureSize 缩放、且缩放后尺寸非 4 倍数」的纹理，
直接把源图等比缩放到 4 倍数尺寸，使导入后不再发生二次缩放。"""
import os
import shutil
from datetime import datetime

from PIL import Image

ROOT = r"D:/WXgame/GuoZhiFenLie(2)"
TARGETS = [
    # (相对路径, 目标宽, 目标高)
    (r"Assets/AdSDK/Resources/弹窗.png", 1232, 2048),
]

stamp = datetime.now().strftime("%Y%m%d_%H%M%S")
broot = os.path.join(ROOT, f"Backup_ResizeUI_{stamp}")

for rel, tw, th in TARGETS:
    p = os.path.join(ROOT, rel)
    if not os.path.exists(p):
        print(f"[跳过] 不存在: {rel}")
        continue
    bdir = os.path.join(broot, os.path.dirname(rel))
    os.makedirs(bdir, exist_ok=True)
    shutil.copy2(p, os.path.join(bdir, os.path.basename(p)))
    img = Image.open(p).convert("RGBA")
    ow, oh = img.size
    out = img.resize((tw, th), Image.LANCZOS)
    out.save(p, format="PNG", optimize=True)
    print(f"{rel}: {ow}x{oh} -> {tw}x{th}  "
          f"（宽高均为 4 的倍数: {tw%4==0 and th%4==0}）")
    print(f"   体积 {os.path.getsize(os.path.join(bdir, os.path.basename(p)))/1024:.0f} KB "
          f"-> {os.path.getsize(p)/1024:.0f} KB")

print(f"\n备份: {broot}")
