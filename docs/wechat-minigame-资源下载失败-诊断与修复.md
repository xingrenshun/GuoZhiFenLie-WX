# 微信小游戏「资源下载失败 request fail invalid url」诊断与修复

日期：2026-10-14
工程：`D:\WXgame\GuoZhiFenLie(2)`（微信小游戏适配版）
现象：Unity 转换导出后在微信开发者工具打开，弹窗 `资源下载失败 / request fail invalid url "f064e1eb95ff1af7.webgl.data.unityweb.bin.txt"`，游戏起不来。

---

## 一、结论（一句话）

**不是配置填错，而是包体超限触发了转换器的自动降级**：
工具本来按「小游戏包内」处理首资源包，但检测到 `首资源包 + wasm代码分包 > 29M`，
于是**自动把加载方式改成 CDN**，并**跳过了把资源包拷进小游戏目录这一步**；
而 CDN 地址是空的 → 运行时用空前缀去请求一个相对文件名 → `invalid url` → 资源下载失败。

---

## 二、证据链

### 1. Unity 构建日志里转换器自己打的错误（决定性证据）

`%LOCALAPPDATA%\Unity\Editor\Editor.log` 第 36595 行：

```
资源文件过大，不适宜用放小游戏包内加载，请上传资源文件到CDN
  WeChatWASM.WXConvertCore:convertDataPackage (bool) (at .../WXConvertCore.cs:1503)
  WeChatWASM.WXConvertCore:finishExport () (at .../WXConvertCore.cs:1417)
```

### 2. 转换器源码里的这条分支（`WXConvertCore.cs` 1489-1510 行）

```csharp
// 用小游戏分包加载时，需要计算是否未超过20M
if (config.ProjectConf.assetLoadType == 1) {
    var brcodeSize = /* wasmcode br 大小 */;
    var tempFileSize = /* 首资源包大小 */;
    // 胶水层及sdk可能占一定大小，粗略按照1M来算，则剩余29M
    if (brcodeSize + int.Parse(tempFileSize) > (30 - 1) * 1024 * 1024) {
        config.ProjectConf.assetLoadType = 0;          // ← 被强制改成 CDN
        Debug.LogError("资源文件过大，不适宜用放小游戏包内加载，请上传资源文件到CDN");
    } else {
        File.Copy(tempDataPath, .../minigame/data-package/..., true);   // ← 这一步被跳过了
    }
}
```

### 3. 体积实测（超出 10.04 MiB）

| 文件 | 路径 | 大小 |
| --- | --- | --- |
| 首资源包（未压缩） | `wx-minigame/webgl/f064e1eb95ff1af7.webgl.data.unityweb.bin.txt` | 35,020,100 B = **33.40 MiB** |
| wasm 代码分包（brotli） | `wx-minigame/minigame/wasmcode/f99124d92b01e8c5.webgl.wasm.code.unityweb.wasm.br` | 5,912,160 B = **5.64 MiB** |
| 合计 | | **39.04 MiB** |
| 阈值 | | 29 MiB |
| **超出** | | **10.04 MiB** |

### 4. 产物被改坏的三处痕迹（都指向 CDN 模式）

| 位置 | 当前值 | 正常「小游戏包内」应为 |
| --- | --- | --- |
| `minigame/game.js` → `loadDataPackageFromSubpackage` | `false` | `true` |
| `minigame/game.js` → `DATA_CDN` | `''`（空） | 由 `CDN` 配置写入 |
| `minigame/game.json` → `parallelPreloadSubpackages` | 只剩 `wasmcode`（`data-package` 被删） | 含 `wasmcode` + `data-package` |
| `minigame/data-package/` | **只有 0 字节占位 game.js** | 内有资源包 |

对比转换器模板 `Runtime/wechat-default/game.json`（原本两项都在）可确认 `data-package` 是被 CDN 分支删掉的。

### 5. 配置留档（`Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset`）

```yaml
Appid: wx2d88a48adf8fb8b0
CDN:                       # ← 空
assetLoadType: 1           # ← 面板选的是「小游戏包内」
compressDataPackage: 0     # ← brotli 压缩没开（关键）
```

### 6. Unity WebGL 构建侧：`webGLCompressionFormat: 2`（Disabled）

未压缩 → 原始 `.data` 就有 33.4 MiB，这也是 brotli 压缩收益大的前提。

---

## 三、运行时的报错为什么长这样

空 CDN 时，适配层拼出的 URL 就是裸文件名，`wx.request` 无法解析 → `request fail invalid url`。
若走的是「小游戏包内」模式，适配层会用本地包路径读取，报错形态完全不同。

---

## 四、修复方案

### 方案 A（推荐，不需要 CDN）：打开 brotli 压缩 + 重新导出

已代为修改：`MiniGameConfig.asset` 的 `compressDataPackage: 0 → 1`。

- 面板对应项：**「压缩首包资源(?)」勾选**。
- 预期：未压缩资源经 brotli q11 一般可压到原体积的 20%~40%，即 33.4 MiB → 约 7~13 MiB。
  则 `5.64 + ~10 = ~16 MiB ≤ 29 MiB` → 工具会走「小游戏包内」，把资源包自动拷进 `minigame/data-package/`，
  `game.js` 的 `loadDataPackageFromSubpackage` 会变 `true`、`compressDataPackage` 变 `true`。
- 操作：Unity 面板 →「生成并转换」。brotli q11 对 33MB 文件耗时可能数分钟，**不要中途关掉**。
- 注意：Unity WebGL 的 Compression Format 需保持 **Disabled**（当前已是），否则二次压缩无收益。

### 方案 B（体积压不下来时的正解）：上 CDN / 微信云托管

1. 把 `wx-minigame/webgl/f064e1eb95ff1af7.webgl.data.unityweb.bin.txt` 上传到 CDN（文件名保持不变）。
2. 转换面板「游戏资源CDN」填 https 目录地址（如 `https://cdn.example.com/yingliaotiao/`）。
3. 微信公众平台 → 开发管理 → 开发设置 → 服务器域名：把该域名加入 **request 合法域名** 与 **downloadFile 合法域名**。
4. 重新导出。此时资源包不进包体，整包只剩 `主包 + wasmcode(5.64M) ≈ 7M`。
5. 本地模拟器若域名未生效，用「详情 → 本地设置 → 不校验合法域名」先跑通。

### 方案 C（只是想马上在模拟器里验证游戏逻辑）：本地临时解锁

已完成（**下次导出会被覆盖，属于临时手段**）：

1. 复制 `webgl/f064e1eb95ff1af7.webgl.data.unityweb.bin.txt` → `minigame/data-package/`
2. `minigame/game.js`：`loadDataPackageFromSubpackage: false → true`
3. `minigame/game.json`：`parallelPreloadSubpackages` 补回 `{"name":"data-package"}`

校验通过：文件 md5 前 16 位 = `f064e1eb95ff1af7`（与文件名一致）；`game.json` JSON 合法。

> ⚠ 此状态包体 ≈ 40M，**无法上传**（官方限制：主包+分包合计 ≤ 30M，主包 ≤ 4M，单个普通分包不限），
> 仅用于开发者工具里验证玩法/广告/登录等逻辑。

---

## 五、平台包体限制（官方）

- 整个小游戏所有**主包 + 分包合计 ≤ 30M**
- **主包 ≤ 4M**
- 单个普通分包不限制大小；单个独立分包 ≤ 4M
- 参考：<https://developers.weixin.qq.com/minigame/dev/guide/base-ability/subPackage/useSubPackage.html>

---

## 六、次要报错（非阻塞，先不用管）

控制台另两条：

- `TypeError: Cannot read properties of undefined (reading 'customVersion')` at `Object.getAccountInfoSync`
- `[minigamefe] warn : 当前插件不支持 snapshotTransfer`

第二条是开发者工具插件框架的已知提示，无害。
第一条来自开发者工具插件子上下文里对 `getAccountInfoSync` 的封装（`plugin.js`），
发生在 `UnityPlugin` 处于 `isolatedContext` 时，**未阻塞主流程**（游戏仍走到了请求资源阶段）。
若资源加载修好后仍复现且影响启动，再单独查 AppID 账号侧是否已开通「快适配 / Unity 插件」能力
（mp 后台 → 能力地图 → 开发提效包 → 快适配）。
