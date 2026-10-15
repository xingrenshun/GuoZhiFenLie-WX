#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""解析 Unity WebGL 的 webgl.data(UnityWebData1.0) 容器，用 UnityPy 统计每个对象的构建体积。
用法: python analyze_webgl_data.py <webgl.data 路径> [--dump-dir 输出目录]
"""
import os
import struct
import sys
from collections import defaultdict

import UnityPy

SIG = b"UnityWebData1.0\0"


def extract_container(path, out_dir):
    """拆开 UnityWebData1.0 容器，返回 [(name, offset, size), ...]"""
    with open(path, "rb") as f:
        blob = f.read()
    if blob[:16] != SIG:
        raise SystemExit(f"不是 UnityWebData1.0 容器: {blob[:16]!r}")
    (header_end,) = struct.unpack_from("<I", blob, 16)
    entries = []
    pos = 20
    while pos < header_end:
        off, size, nlen = struct.unpack_from("<III", blob, pos)
        pos += 12
        name = blob[pos:pos + nlen].decode("utf-8", "replace")
        pos += nlen
        entries.append((name, off, size))

    os.makedirs(out_dir, exist_ok=True)
    out_paths = []
    for name, off, size in entries:
        safe = name.replace("/", "_").replace("\\", "_") or "unnamed"
        p = os.path.join(out_dir, safe)
        with open(p, "wb") as g:
            g.write(blob[off:off + size])
        out_paths.append((name, p, size))
    return out_paths


def main():
    data_path = sys.argv[1]
    dump_dir = None
    if "--dump-dir" in sys.argv:
        dump_dir = sys.argv[sys.argv.index("--dump-dir") + 1]
    if dump_dir is None:
        dump_dir = os.path.join(os.path.dirname(os.path.abspath(data_path)), "_data_extract")

    print(f"容器: {data_path}  ({os.path.getsize(data_path)/1048576:.2f} MiB)")
    files = extract_container(data_path, dump_dir)
    print("容器内成员:")
    for name, p, size in files:
        print(f"  {size/1048576:8.2f} MiB  {name}")

    bundles = [p for name, p, _ in files if name.endswith((".unity3d", ".bundle", ".assets"))]
    if not bundles:
        print("未发现可解析的 bundle")
        return

    totals = defaultdict(lambda: [0, 0])   # type -> [bytes, count]
    tex_rows = []
    others = []

    for b in bundles:
        env = UnityPy.load(b)
        for obj in env.objects:
            tn = obj.type.name
            try:
                bs = obj.byte_size
            except Exception:
                bs = 0
            totals[tn][0] += bs
            totals[tn][1] += 1
            if tn == "Texture2D":
                try:
                    d = obj.read()
                    tex_rows.append((bs, getattr(d, "m_Name", ""), getattr(d, "m_Width", 0),
                                     getattr(d, "m_Height", 0), str(getattr(d, "m_TextureFormat", "")),
                                     getattr(d, "m_MipCount", 0)))
                except Exception as e:
                    tex_rows.append((bs, f"<读取失败:{e}>", 0, 0, "", 0))
            elif tn in ("TextAsset", "Font", "Mesh", "AudioClip", "MonoBehaviour", "Sprite"):
                try:
                    d = obj.read()
                    nm = getattr(d, "m_Name", "")
                except Exception:
                    nm = ""
                if tn != "MonoBehaviour":
                    others.append((bs, tn, nm))

    print("\n=== 按对象类型统计（序列化体积，非最终压缩后体积） ===")
    print(f"{'体积(MiB)':>10} {'数量':>7}  类型")
    for tn, (bs, cnt) in sorted(totals.items(), key=lambda x: -x[1][0])[:20]:
        print(f"{bs/1048576:10.2f} {cnt:7d}  {tn}")

    print(f"\n=== Texture2D TOP 30（共 {len(tex_rows)} 张） ===")
    print(f"{'体积(MiB)':>9} {'尺寸':>12} {'格式':>18} {'Mip':>4}  名称")
    for bs, nm, w, h, fmt, mip in sorted(tex_rows, key=lambda x: -x[0])[:30]:
        print(f"{bs/1048576:9.2f} {f'{w}x{h}':>12} {fmt:>18} {mip:>4}  {nm}")

    print(f"\n=== 其它资源 TOP 25 ===")
    for bs, tn, nm in sorted(others, key=lambda x: -x[0])[:25]:
        print(f"{bs/1048576:9.2f}  {tn:<12} {nm}")

    non4 = [(bs, nm, w, h) for bs, nm, w, h, fmt, mip in tex_rows
            if w and h and (w % 4 or h % 4)]
    print(f"\n=== 尺寸非 4 倍数的 Texture2D：{len(non4)} 张，序列化合计 "
          f"{sum(x[0] for x in non4)/1048576:.2f} MiB ===")
    for bs, nm, w, h in sorted(non4, key=lambda x: -x[0])[:25]:
        print(f"{bs/1048576:9.2f}  {w}x{h:<6} {nm}")

    uncompressed = [r for r in tex_rows if any(k in r[4] for k in ("RGBA32", "RGB24", "Alpha8", "ARGB32"))]
    print(f"\n=== 未压缩格式(RGBA32/RGB24/Alpha8)的 Texture2D：{len(uncompressed)} 张，"
          f"序列化合计 {sum(x[0] for x in uncompressed)/1048576:.2f} MiB ===")
    for bs, nm, w, h, fmt, mip in sorted(uncompressed, key=lambda x: -x[0])[:25]:
        print(f"{bs/1048576:9.2f}  {w}x{h:<6} {fmt:<18} {nm}")


if __name__ == "__main__":
    main()
