# 微信小游戏 UI 纹理压缩报告

日期：2026-10-14
工程：`D:\WXgame\GuoZhiFenLie(2)`　分支：`微信小游戏适配版`
目的：缩小 `webgl.data`（当前 33.40 MiB），给微信小游戏包体降压

---

## 一、结论

UI 纹理这块的**根因不是图太大，而是「尺寸不是 4 的倍数」导致 Unity 的 DXT/Crunch 压缩静默失效**，
这些纹理被迫以**未压缩 RGBA32** 进包。

构建产物实测（用 UnityPy 拆 `webgl.data`）：

| 项目 | 数值 |
| --- | --- |
| 构建内纹理总数 | 170 张 |
| 其中导入尺寸非 4 倍数 | **99 张** |
| 这 99 张的序列化体积 | **32.10 MiB**（占纹理总量 101.96 MiB 的 31%） |
| 补边 + Crunch 后应降至 | **6.43 MiB**（序列化） |

**规则**：DXT/Crunch 要求宽高均为 4 的倍数。不满足时 Unity **不报任何错**，直接回退成未压缩
RGBA32（4 字节/像素），体积是 DXT5 的 4 倍、DXT5+Crunch 的 5.3 倍。

---

## 二、已执行的修改

### 1. 169 张 PNG 补齐到 4 的倍数

- 方式：四周对称补全透明像素，内容不缩放、不重采样
- 同步修正 **19 处九宫格 `spriteBorder`**（内容整体位移需同步）
- 已跳过 `spriteMode: 2`（多切片雪碧图）——本工程目标集内为 0 张
- 备份：`Backup_PadUI_20261014_184113`（169 个 PNG + 169 个 .meta）

### 2. 260 个 PNG 的 `.meta` 开启 Crunch 压缩

- `crunchedCompression: 0 → 1`（覆盖 DefaultTexturePlatform / Standalone / WebGL 等所有平台段）
- 脚本自身做过 **20 秒写回复验**：0 个被 Unity 写回 ✅
- 备份：`Backup_MetaCrunch_20261014_184202`

### 3. `弹窗.png` 源图缩放（这张特殊）

- 原状：源 **2029×3371**，超 `maxTextureSize: 2048` → Unity 导入时缩放
- 坑点：Unity 缩放后尺寸是 **1233×2048**（四舍五入），1233 不是 4 的倍数 → 依然未压缩
- 这**无法靠补边解决**：补边到 2032×3372 后，导入又会算成 1234，仍然非 4 倍数
- 处理：直接把源图等比缩放到 **1232×2048**（宽高均为 4 倍数），导入时不再二次缩放
- 备份：`Backup_ResizeUI_20261014_184455`

### 复验结果（修正口径后）

```
扫描 PNG 266 张；按 Unity 四舍五入口径，导入尺寸非 4 倍数 = 0 张
```

---

## 三、⚠️ 过程里踩到的一个假阴性（重要，别再犯）

第一版审计脚本用 `int()` **截断**计算导入尺寸，而 Unity 是**四舍五入**：

```
源 2029×3371, maxTextureSize=2048
  Unity   : round(2029 * 2048/3371) = 1233   ← 非 4 倍数，压缩失效
  我的脚本 : int(2029 * 2048/3371)   = 1232   ← 4 的倍数，被判"合格"跳过
```

结果第一轮复验报「0 张非 4 倍数」，**其实是假阴性**，漏掉了最大的一张（9.63 MiB）。
凡是**源图尺寸 > maxTextureSize 会触发缩放**的纹理都要用四舍五入口径核对。
修正后的审计脚本：`.workbuddy/tools/audit_textures_v2.py`

---

## 四、预计降幅（诚实口径）

**序列化体积**的下降是确定的：32.10 MiB → 6.43 MiB，省 **25.7 MiB**。

但**最终包体**降幅会小得多 —— RGBA32 的 UI 图（大面积纯色/透明）在打包时被 LZ4 压得很好，
而 DXT5 本身就是压缩格式、几乎不可再压。实测口径：

| 口径 | 数值 |
| --- | --- |
| 可测的 76 张：原始 RGBA32 | 22.76 MiB |
| 经 LZ4（≈当前包内实际占用） | 9.20 MiB |
| 补边+Crunch 后（序列化） | 4.27 MiB |
| 补边+Crunch 后（估包内） | ≈5.12 MiB |
| **这 76 张净省** | **≈4.08 MiB** |

加上 `弹窗`（未压缩 9.63 MiB → DXT5+Crunch 1.81 MiB，估净省 2~3 MiB），

> **预计 `webgl.data` 从 33.40 MiB 降到 约 26~28 MiB（省 5~7 MiB，约 15~20%）。**
> 精确数字需重建后用同一脚本实测确认。

附带收益：纹理上传到 GPU 的体积降为 1/4 ~ 1/5，**首屏加载和显存占用一起下降**。

---

## 五、下一步（必须做，否则白改）

1. **回到 Unity 按 `Ctrl+R` 触发重新导入。**
   ⚠️ 260 张纹理开 Crunch 后重新导入**会跑好几分钟**，属正常现象，别以为卡死。
2. **重新执行「生成并转换」**（`compressDataPackage` 已在此之前改为 1）。
3. 重建后我可以再用 `.workbuddy/tools/analyze_webgl_data.py` 实测确认纹理格式是否都变成 DXT。

---

## 六、比纹理更大的一块：字体

拆包时发现**字体才是真正的大头**，比纹理问题更值得优先处理：

| 对象 | 序列化体积 | 说明 |
| --- | --- | --- |
| `simhei Atlas` 纹理 | **64.00 MiB** | 8192×8192 Alpha8 —— 单张占全包最大 |
| `Font simhei` | 9.30 MiB | 源 ttf 被打进包 |
| `Font 汉仪蝶语体简 1` | 3.32 MiB | |
| `Font DroidSansFallback` | 3.04 MiB | |
| `Font SourceHanSansCN-Medium` | 0.76 MiB | |
| `Font SourceHanSansCN-Heavy` | 0.73 MiB | |
| `Font LiberationSans` | 0.34 MiB | |
| `Font Peace Sans Webfont` | 0.16 MiB | |
| **字体合计** | **17.65 MiB**（另有 8192² 图集 64 MiB） | |

关键设置：`Assets/TextMesh Pro/Resources/Fonts & Materials/simhei SDF.asset` 里
`m_AtlasPopulationMode: 1`（**Dynamic**），所以 `m_SourceFontFileGUID: edccb0c8fa4caf2408e58ba3b4ba4785`
指向的 simhei.ttf 整份进包。

优化方向（**不删除任何字体文件**，只做原地重烘焙/子集化）：
- 按实际用字 + GB2312 字库重新烘焙成小图集（8192² → 2048×2048 或 4096×2048）
- 切回 **Static** 模式并断开 `m_SourceFontFile` 引用，省掉 9.3 MiB 的 ttf
- 其余 ttf 用 fontTools 子集化（原地替换、GUID 不变、引用不断）

这块需要 Unity 侧操作（TMP 烘焙），你说动我再做。

---

## 七、备份与回滚

| 备份目录 | 内容 |
| --- | --- |
| `Backup_PadUI_20261014_184113` | 169 个原始 PNG + .meta |
| `Backup_MetaCrunch_20261014_184202` | 260 个原始 .meta |
| `Backup_ResizeUI_20261014_184455` | 原始 `弹窗.png`（2029×3371） |

回滚 = 把备份目录里的文件覆盖回原相对路径，然后在 Unity 里 Reimport All。

## 附：本次用到的脚本

| 脚本 | 用途 |
| --- | --- |
| `.workbuddy/tools/analyze_webgl_data.py` | 拆 `webgl.data`，按对象类型统计构建体积 |
| `.workbuddy/tools/audit_textures.py` | 纹理导入设置审计（**口径有截断缺陷，已被 v2 取代**） |
| `.workbuddy/tools/audit_textures_v2.py` | 修正版审计（Unity 四舍五入口径） |
| `.workbuddy/tools/pad_ui_textures.py` | 补边到 4 的倍数 + 同步九宫格边框 |
| `.workbuddy/tools/resize_oversized_textures.py` | 源图过大触发缩放时，直接缩到 4 倍数尺寸 |
