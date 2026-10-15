# GuoZhiFenLie(1) 项目记忆

## 游戏名称（对外）
- 游戏对外名称现为「果汁调配师」（目录仍为 GuoZhiFenLie/果汁分类，用户已改名）。文案须严格按下方真实玩法写，勿写成三消。

## 游戏真实玩法（已核实源码，勿误写为三消）
- 类型：同色分拣/打包类超休闲游戏（类似 Goods Sort），不是 match-3 三消。
- 操作：玩家从待选区**拖动**带孔洞的彩色托盘到棋盘槽位（初始 4 槽，最多 7 槽）。
- 规则：顶部果汁杯队列自动把**同色杯**飞入对应颜色托盘；托盘装满同色杯即打包收走（纸盒+彩带特效）。
- 胜负：清空所有杯子即过关；**无时间、无步数限制**；唯一失败 = 槽位全满（OutOfSpace，可看广告复活）。
- 系统：金币（过关+90，PlayerPrefs）、红心生命（上限5，30分钟恢复1）、商店、道具（加槽/排序/撤销，分别第5/10/15关解锁）、关卡进度（每5关困难关）。
- 关键证据：BoardManager.cs（HandleTrayDrag/ProcessCupQueue/CheckLevelCompletion/CheckOutOfSpace）、PlaceModel.cs（CanAcceptCup: cup.colorIndex==this.colorIndex）、HeartManager.cs、TrayConfigSO.cs、BoosterButton.cs。
- 颜色：Green/Red/Orangle/Yellow/Brown/Pink/Purple/Blue/White。

## 包体超 30MB 问题
- 抖音小游戏上传限制 30MB，曾报 32.406MB 超限。图片资源约 16.7MB（294张png），最大 Main_bg.png 1.27MB。压缩 UI 图可降包体（待执行）。

## 代码仓库与分支（2026-10-05 建立）
- 远端：`https://github.com/all-of-games/guozhifenglei`（私有，原仓库名 `-` 已改名）。**默认分支 = `抖音适配版`**。
- 两个分支 = 同一游戏的两个平台适配版，不是两个不同游戏：
  - `抖音适配版`（提交 `6988ca5`）：只含 `tt-minigame/`。本地工作目录 `D:\GIT\Guozhifenlei`。
  - `微信小游戏适配版`（提交 `a8c9236`，基线为抖音版）：额外含 `wx-minigame/`、`Assets/WX-WASM-SDK-V2/`、`WeChatPlatform.cs`、`WeChatMiniGameCommandLineBuild.cs`。本地工作目录 `D:\WXgame\GuoZhiFenLie(2)`（**此目录已是 git 仓库**，可直接提交推送）。
- ⚠ `Assets/TextMesh Pro/Resources/Fonts & Materials/simhei SDF.asset`（128MB，TMP 中文字体图集）超 GitHub 100MB 限制，已在两分支的 `.gitignore` 中排除；**文件始终保留在本地磁盘**，禁止删除。需重建时用 `Assets/TextMesh Pro/Fonts/simhei.ttf` 重新生成。

## 微信小游戏包体规则与实测（2026-10-14）
- 官方限制：**主包+分包合计 ≤ 30M，主包 ≤ 4M，单个普通分包不限，独立分包 ≤ 4M**。
- 转换器面板「首包资源加载方式」=「小游戏包内」对应 `assetLoadType: 1`；`0` = CDN。
  `WXConvertCore.convertDataPackage()` 会在 `wasmcode br + 首资源包 > 29M` 时**把 assetLoadType 强制改回 0（CDN）并跳过拷贝资源包**，
  日志报 `资源文件过大，不适宜用放小游戏包内加载，请上传资源文件到CDN`。CDN 为空时运行时就是 `request fail invalid url`。
- 转换器配置在 `Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset`（不是 ProjectSettings）。
- Unity 侧 `webGLCompressionFormat: 2`（Disabled）是转换器要求的正确值，勿改。
- **包体大头排序（用 UnityPy 拆 `webgl.data` 实测）**：`simhei Atlas` 8192² Alpha8 = **64 MiB**（单张最大）
  > 99 张非 4 倍数纹理 32.10 MiB > Font 对象 17.65 MiB（含被 Dynamic 模式带进包的 simhei.ttf 9.3 MiB）。
- **最大坑：纹理宽高不是 4 的倍数 → DXT/Crunch 静默失效 → 回退未压缩 RGBA32（4 字节/像素，DXT5 的 4 倍）**，不报任何错。
- ⚠ **审计脚本必须按 Unity 的口径「四舍五入」算 maxTextureSize 缩放，不能用 `int()` 截断**：
  源 2029×3371 在 maxTextureSize=2048 下 Unity 得 1233（非4倍数），`int()` 得 1232（4倍数）→ 假阴性漏掉最大那张。
  源图超 maxTextureSize 时**补边也没用**（补完导入又算成非4倍数），必须直接把源图缩到 4 倍数尺寸。
- 拆包/审计脚本在 `.workbuddy/tools/`：`analyze_webgl_data.py`、`audit_textures_v2.py`、`pad_ui_textures.py`、`resize_oversized_textures.py`。
- 工程内 Unity 常开着（`UnityLockfile` 存在）：改 `.meta` 后**必须 sleep 10~20s 复验是否被写回**（本项目实测 260 个全部存活）。
- ⚠ **`read plugin file empty` / wasm 加载被阻断 = `game.json` 声明了没权限的 `Layout` 插件**。
  `Layout` 是开放数据域插件，账号无权限时启动读空 → 抛错并**阻断 wasm 加载**（wasm 文件本身是好的）。
  修法：`MiniGameConfig.asset` 里 `SDKOptions.UseFriendRelation: 1 → 0`，转换器会
  自动移除 `plugins.Layout` + `openDataContext` + 删 `open-data/` 目录（`WXConvertCore.cs:1865-1882`）。
  本项目无开放数据域、无好友关系链（`ShowRankList` 只是 Debug.Log），关掉零损失；以后做好友榜再打开。
  临时验证也可只手改 `wx-minigame/minigame/game.json`，免重建，然后工具「清缓存→编译」。
- 本工程实测包体：data 分包 brotli 19.73 MiB + wasm 分包 5.64 MiB + 主包 1.86 MiB ≈ **27.23 MiB**（限 30M）。

