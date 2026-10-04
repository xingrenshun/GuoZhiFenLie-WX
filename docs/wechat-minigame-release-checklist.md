# WeChat Mini Game Release Checklist

## Code Integration Done

- Added the official WeChat Unity/Tuanjie Mini Game package dependency:
  `com.qq.weixin.minigame` from `https://github.com/wechat-miniprogram/minigame-tuanjie-transform-sdk.git`.
- Added `WEIXINMINIGAME` to the WebGL scripting define symbols.
- Removed the Douyin `TTSDK_MIX_ENGINE` symbol from WebGL scripting define symbols.
- Isolated Douyin SDK assemblies behind the `TickTok` define so WeChat builds do not load `ttsdk.dll` or Douyin editor tooling.
- Added a command-line/menu export wrapper at `Assets/Editor/WeChatMiniGameCommandLineBuild.cs`.
- Set both `ProjectConf.DST` and `ProjectConf.relativeDST` to `wx-minigame`.
- Switched the scene `AdManager` platform to `WebChat`.
- Added `WeChatPlatform` with:
  - SDK initialization.
  - startup report with `WX.ReportGameStart`.
  - login/session refresh with `WX.Login` and `WX.CheckSession`.
  - privacy authorization flow with `WX.RequirePrivacyAuthorize`.
  - update manager with `WX.GetUpdateManager`.
  - share menu and active share with `WX.ShowShareMenu`, `WX.OnShareAppMessage`, and `WX.ShareAppMessage`.
  - rewarded video, interstitial, and banner ad wrappers.
  - score upload with `WX.SetUserCloudStorage`.
  - short vibration with `WX.VibrateShort`.
- Removed direct Douyin SDK calls from the leaderboard entry.
- Wrapped Douyin-only ad/sidebar code so WeChat builds do not require `TTSDK` calls from game scripts.

## Local Verification

- Unity batchmode script compilation passed on `2026-09-09`.
- Verification log: `Logs/wechat-sdk-final-compile-after-define.log`.
- Result: `Tundra build success`; no `error CS` entries.
- The export wrapper compiled successfully. A full command-line export was blocked because the project was already open in a normal Unity editor instance.
- Remaining warnings are pre-existing project warnings:
  - `Assets/Scripts/UI/UIBuyItem.cs`: `UIBuyItem.Hide()` hides `UIDialog.Hide()`.
  - `Assets/Scripts/Objects/SpecialElementModel.cs`: unused field `nextPlateIndex`.
  - `Assets/Scripts/CeBianLan.cs`: unused fallback field `isSideBarSupported`.

## Required Account-Side Setup

- Replace all placeholder/old Douyin IDs with the real WeChat Mini Game values:
  - `Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset` -> `ProjectConf.Appid`.
  - Scene `AdManager.AppId`.
  - Scene `AdManager.videoAdIdList`, `interAdIdList`, and `bannerAdIdList` with WeChat ad unit IDs such as `adunit-...`.
- In the WeChat Mini Game admin backend, complete:
  - game basic information,
  - category and qualification materials,
  - privacy protection guide,
  - server/domain configuration if remote assets, ranking server, analytics, or CDN are used,
  - ad unit creation if monetization is enabled.
- If the leaderboard must be visible in WeChat, implement/open the open data context UI. The current code uploads score data with `WX.SetUserCloudStorage`, but visual leaderboard rendering needs a WeChat open data context canvas.

## Build And Upload

1. Open the project in Unity `2022.3.48f1c1`.
2. Let Package Manager resolve `com.qq.weixin.minigame`.
3. Open `微信小游戏` settings in Unity.
4. Confirm:
   - AppID is the WeChat AppID.
   - output directory is `wx-minigame`.
   - orientation is portrait.
   - release build is selected.
5. Build/convert the mini game.
   - Unity menu: `Tools / WeChat Mini Game / Export`.
   - Command line, after closing any open Unity instance for this project:
     `& 'D:\Hub\Editor\2022.3.48f1c1\Editor\Unity.exe' -batchmode -quit -projectPath 'D:\WXgame\GuoZhiFenLie(2)' -executeMethod WeChatMiniGameCommandLineBuild.ExportFromCommandLine -logFile 'D:\WXgame\GuoZhiFenLie(2)\Logs\wechat-sdk-export.log'`
6. Open `wx-minigame/minigame` in WeChat Developer Tools.
7. Run real-device preview and check:
   - game starts,
   - share menu appears,
   - privacy authorization appears/passes,
   - rewarded video grants rewards only after completion,
   - interstitial and banner ad IDs are valid,
   - vibration works on device,
   - no console errors from `TTSDK` or `tt.*`.
8. Upload in WeChat Developer Tools and submit review from the WeChat Mini Game admin backend.
