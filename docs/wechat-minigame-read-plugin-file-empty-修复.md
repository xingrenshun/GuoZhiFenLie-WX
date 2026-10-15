# 微信小游戏 `read plugin file empty`（wasm 加载失败）诊断与修复

日期：2026-10-14
工程：`D:\WXgame\GuoZhiFenLie(2)`（微信小游戏适配版）

## 现象

资源包已经能正常下载（`loadDataPackageFromSubpackage: true` 生效），但卡在 wasm 代码包：

```
[PLUGIN ERROR] innerInstantiate: WXWebAssembly.instantiate failed,
  wasmFilePath=wasmcode/3c1c90637eee50e6.webgl.wasm.code.unityweb.wasm.br
  error= Error: Error: read plugin file empty
    at Function.fail (WAGame.js:1)
[PLUGIN ERROR] defaultInstantiateWasm: failed to instantiate wasm: ... read plugin file empty
```

wasm 文件本身**完好无损**（已验证）：

| 文件 | br 压缩 | 解压后 | 校验 |
| --- | --- | --- | --- |
| `wasmcode/3c1c90637eee50e6...wasm.br` | 5.64 MiB | 25.08 MiB | 魔数 `\x00asm` ✅ 合法 wasm |
| `data-package/ace2f00cb1038158...bin.br` | 19.73 MiB | 26.22 MiB | `UnityWebData1.0` ✅ |

所以**不是包体损坏，也不是路径问题**。

## 根因：`game.json` 声明了没有权限的 `Layout` 插件

构建出的 `game.json` 里有：

```json
"plugins" : {
  "UnityPlugin" : { "version" : "1.3.13", "provider" : "wxe5a48f1ed5f544b7", ... },
  "Layout"      : { "version" : "1.0.16", "provider" : "wx7a727ff7d940bb3f",
                    "contexts" : [ { "type" : "openDataContext" } ] }   ← 这里
}
```

`Layout` 是**开放数据域**用的插件。账号没有该插件使用权限时，小游戏启动阶段读该插件文件
得到空内容，抛 `read plugin file empty`，并**连带阻断 wasm 代码加载**。

佐证（两处独立来源描述同一修法：删掉 game.json 里 Layout 插件配置 → 清缓存重新打包）：

- <http://www.hqwc.cn/a/1774638.html>
- <https://www.cnblogs.com/wushiming/p/22959657/unity-wechat-minigame-build-to-review>
- 另有 CSDN 问答遇到**完全一致**的报错与场景（Unity 2022.3 + 本地加载 + 不用 CDN + 包体 <20M）

## 转换成器源码里的对应开关

`Library/PackageCache/com.qq.weixin.minigame@d288776c50/Editor/WXConvertCore.cs:1865-1882`：

```csharp
if (!config.SDKOptions.UseFriendRelation && gameJson.ContainsKey("openDataContext") && gameJson.ContainsKey("plugins"))
{
    gameJson.Remove("openDataContext");
    gameJson["plugins"].Remove("Layout");
    // 删除 open-data 相应的文件夹
    Directory.Delete(Path.Combine(dst, "open-data"), true);
}
```

即：**`SDKOptions.UseFriendRelation = 0` 时，转换器会自动移除 Layout 插件 + openDataContext + open-data 目录。**

## 本项目可以安全关掉它

| 检查项 | 结果 |
| --- | --- |
| 场景/预制体里的开放数据域组件 | **无** |
| `GetOpenDataContext` / `GetFriendCloudStorage` 调用 | **无** |
| `WeChatPlatform.ShowRankList()` | 只是一句 `Debug.Log`，**微信侧榜单 UI 未实现** |
| 唯一的微信云能力 | `WX.SetUserCloudStorage`（上传分数），不依赖开放数据域 |

结论：关掉 `UseFriendRelation` **不损失任何现有功能**。以后要做好友排行榜时再打开即可。

## 已执行的修复

1. **`Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset`**：`SDKOptions.UseFriendRelation: 1 → 0`
   → 以后重新构建不会再生成 Layout 插件。
2. **`wx-minigame/minigame/game.json`**（改产物，让你立刻能测，不用重建）：
   - 删除 `plugins.Layout`
   - 删除 `openDataContext` 字段
   - 备份：`wx-minigame/minigame/game.json.bak-beforeLayoutFix`
3. **`wx-minigame/minigame/open-data/`** → 移出为 `wx-minigame/_open-data.disabled`
   （转换器在 `UseFriendRelation=0` 时本来就会删掉这个目录；留着未声明的 js 里有
   `requirePlugin('Layout')`，可能被工具静态解析出问题，所以一并移走，可随时移回）

校验：`game.json` JSON 合法，`plugins` 只剩 `UnityPlugin`，`subpackages` 仍是 `wasmcode` + `data-package`。

## 你现在要做的（不用重新构建）

1. 微信开发者工具 → 顶部 **「清缓存」→「全部清除」**（缓存里还留着旧包的插件信息）
2. 点 **「编译」**
3. 观察 Console 是否还有 `read plugin file empty`

如果仍报错，再回 Unity 走一遍「生成并转换」（配置已改好，产物会自带修复）。

## 顺带：包体已经合格 ✅

| 项 | 大小 |
| --- | --- |
| 数据分包（brotli） | 19.73 MiB |
| wasm 分包（brotli） | 5.64 MiB |
| 主包（估） | 1.86 MiB |
| **合计** | **≈27.23 MiB** |

对比优化前：数据包未压缩 33.40 MiB → 现在未压缩 26.22 MiB（纹理压缩省了 **7.18 MiB**），
brotli 后再降到 19.73 MiB。**总包 27.23 MiB，距 30 MiB 限制还有约 2.8 MiB 余量。**

## 仍未解决的小问题（非阻塞）

Console 顶部两条：

```
TypeError: Cannot read properties of undefined (reading 'customVersion')
    at Object.getAccountInfoSync (WAGame.js:1)
    at d (plugin.js:93)
```

来自开发者工具插件子上下文对 `getAccountInfoSync` 的封装，**未阻断主流程**
（游戏已经跑到请求资源、下载 wasm 阶段）。若 wasm 修好后它仍影响启动，再单独排查。
