using System.Collections.Generic;

/// <summary>
/// 广告 / 小游戏配置常量 —— 微信与抖音两套值分开维护。
///
/// 使用方式（两种任选其一，推荐第二种）：
///   1. 直接在 AdManager 组件面板（Assets/Scenes/Game.unity 里挂着 AdManager 的节点）填 AppId 与三组广告位；
///   2. 或者填在本文件里 —— AdManager 面板留空时会自动回退到这里的值。
///
/// ⚠️ 两个平台的广告位 ID 完全不通用：
///      微信 → adunit- + 16 位十六进制，例如 adunit-1a2b3c4d5e6f7a8b
///      抖音 → 16 位小写字母数字
///    填错表现为「广告加载失败，错误码 1004」。
///
/// ── 微信广告位获取路径 ────────────────────────────────────────────────────
///   微信公众平台 → 流量主 → 广告位管理 → 新建广告位
///   前置条件：小游戏须完成主体认证并开通流量主；
///   插屏广告需在流量主后台「单独申请开通」，未开通时展示会失败。
///   微信 Banner 由 SDK 的 CreateFixedBottomMiddleBannerAd 创建，宽度自动满足 ≥300px。
///
/// ── 微信 AppID 说明 ───────────────────────────────────────────────────────
///   微信小游戏的 appid 由构建产物决定（wx-minigame/minigame/project.config.json），
///   WX.InitSDK 不读取本值。此处 WX_APP_ID 仅用于日志/埋点，可留空。
/// </summary>
public static class AdConstant
{
    // ==================== 微信小游戏 ====================

    /// <summary>微信小游戏 AppID（wx 开头），仅用于日志/埋点，可留空</summary>
    public const string WX_APP_ID = "";

    /// <summary>微信激励视频广告位，格式 adunit-xxxxxxxxxxxxxxxx</summary>
    public static readonly List<string> WX_VIDEO_AD_IDS = new List<string>
    {
    };

    /// <summary>微信插屏广告位（需流量主后台单独开通）</summary>
    public static readonly List<string> WX_INTER_AD_IDS = new List<string>
    {
    };

    /// <summary>微信 Banner 广告位</summary>
    public static readonly List<string> WX_BANNER_AD_IDS = new List<string>
    {
    };

    // ==================== 抖音小游戏 ====================

    /// <summary>抖音小游戏 AppID（tt 开头）</summary>
    public const string TT_APP_ID = "";

    /// <summary>抖音激励视频广告位</summary>
    public static readonly List<string> TT_VIDEO_AD_IDS = new List<string>
    {
    };

    /// <summary>抖音插屏广告位</summary>
    public static readonly List<string> TT_INTER_AD_IDS = new List<string>
    {
    };

    /// <summary>抖音 Banner 广告位</summary>
    public static readonly List<string> TT_BANNER_AD_IDS = new List<string>
    {
    };

    // ==================== 按平台取值 ====================

    /// <summary>是否为微信小游戏平台</summary>
    public static bool IsWeChat(AdPlatformType type) => type == AdPlatformType.WebChat;

    public static string GetAppId(AdPlatformType type)
        => IsWeChat(type) ? WX_APP_ID : TT_APP_ID;

    public static List<string> GetVideoAdIds(AdPlatformType type)
        => IsWeChat(type) ? WX_VIDEO_AD_IDS : TT_VIDEO_AD_IDS;

    public static List<string> GetInterAdIds(AdPlatformType type)
        => IsWeChat(type) ? WX_INTER_AD_IDS : TT_INTER_AD_IDS;

    public static List<string> GetBannerAdIds(AdPlatformType type)
        => IsWeChat(type) ? WX_BANNER_AD_IDS : TT_BANNER_AD_IDS;
}
