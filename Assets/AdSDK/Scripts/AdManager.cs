using System;
using System.Collections.Generic;
using UnityEngine;

// 广告平台类型枚举
public enum AdPlatformType
{
    [InspectorName("抖音广告")]
    TickTok,
    [InspectorName("TopOn广告")]
    TopOn,
    [InspectorName("微信广告")]
    WebChat,
}


/// <summary>
/// 广告入口
/// </summary>
public class AdManager : MonoBehaviour
{
    public static AdManager Instance;
    [Header("平台")]
    public AdPlatformType adPlatformType = AdPlatformType.TickTok;
    [Header("小游戏ID")]
    public string AppId;
    [Header("激励广告位")]
    public List<string> videoAdIdList = new();
    [Header("插屏广告位")]

    public List<string> interAdIdList = new();
    [Header("Banner广告位")]
    public List<string> bannerAdIdList = new();
    private IAdPlatform platFormIns = null;
    private float lastAdClickTime;

     void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // 面板留空时回退到 AdConstant.cs 中的配置（两个地方改一处即可）
        this.ResolveConfig();

        string platformName = this.adPlatformType == AdPlatformType.WebChat ? "微信" : "抖音";

        if (this.videoAdIdList.Count == 0)
        {
            Debug.LogWarning($"[AdManager] 未配置{platformName}激励视频广告位，激励视频将不可用。请在 AdManager 面板或 AdConstant.cs 中填写。");
        }
        if (this.interAdIdList.Count == 0)
        {
            Debug.LogWarning($"[AdManager] 未配置{platformName}插屏广告位，插屏将不可用（微信插屏需在流量主后台单独开通）。");
        }
        if (this.bannerAdIdList.Count == 0)
        {
            Debug.LogWarning($"[AdManager] 未配置{platformName}Banner广告位，Banner 将不可用。");
        }

        Debug.Log($"[AdManager] 平台={platformName} 激励视频={this.videoAdIdList.Count}个 插屏={this.interAdIdList.Count}个 Banner={this.bannerAdIdList.Count}个");

        switch (adPlatformType)
        {
            case AdPlatformType.TickTok:
#if TickTok
                platFormIns = new TikTokPlatform(this.AppId, this.GetRandVideoAdId(), this.GetRandScreenAdId());
#endif
                break;
            case AdPlatformType.TopOn:

                break;
            case AdPlatformType.WebChat:
#if WEIXINMINIGAME || UNITY_WEBGL || UNITY_EDITOR
                platFormIns = new WeChatPlatform(this.AppId, this.GetRandVideoAdId(), this.GetRandScreenAdId(), this.GetRandBannerAdId());
#else
                Debug.LogWarning("当前构建未启用微信小游戏平台符号 WEIXINMINIGAME");
#endif
                break;
        }
        this.lastAdClickTime = Time.time;
    }

    /// <summary>
    /// 解析最终生效的广告配置：Inspector 面板填了就用面板值，留空则回退到 AdConstant.cs。
    /// 同时过滤掉面板里占位的空字符串项。
    /// </summary>
    private void ResolveConfig()
    {
        if (string.IsNullOrEmpty(this.AppId))
        {
            this.AppId = AdConstant.GetAppId(this.adPlatformType);
        }

        this.videoAdIdList = MergeWithConstant(this.videoAdIdList, AdConstant.GetVideoAdIds(this.adPlatformType));
        this.interAdIdList = MergeWithConstant(this.interAdIdList, AdConstant.GetInterAdIds(this.adPlatformType));
        this.bannerAdIdList = MergeWithConstant(this.bannerAdIdList, AdConstant.GetBannerAdIds(this.adPlatformType));
    }

    /// <summary>面板值优先；面板无有效值时才使用常量配置</summary>
    private static List<string> MergeWithConstant(List<string> inspectorList, List<string> constantList)
    {
        List<string> result = new List<string>();

        if (inspectorList != null)
        {
            foreach (string id in inspectorList)
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    result.Add(id.Trim());
                }
            }
        }

        if (result.Count == 0 && constantList != null)
        {
            foreach (string id in constantList)
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    result.Add(id.Trim());
                }
            }
        }

        return result;
    }

    /// <summary>
    /// 播放插屏广告
    /// </summary>
    public void ShowInterstitialAd()
    {
        this.platFormIns?.ShowInterstitialAd(this.GetRandScreenAdId());
    }

    /// <summary>
    /// 唤起侧边栏
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void NavigateToScene(Action onSuccess = null, Action<string> onFail = null)
    {
        this.platFormIns?.NavigateToScene(onSuccess, onFail);
    }

    //分享游戏
    public void ShareGame(Action<bool> callBack = null)
    {
        this.platFormIns?.ShareGame(callBack);
    }

    public void ShowBannerAd()
    {
        this.platFormIns?.ShowBannerAd(this.GetRandBannerAdId());
    }

    public void HideBannerAd()
    {
        this.platFormIns?.HideBannerAd();
    }

    public void CheckSession(bool callShow = false, Action callback = null)
    {
        this.platFormIns?.CheckSession(callShow, callback);
    }

    public void UploadScore(int score, string zoneId = "default")
    {
        this.platFormIns?.UploadScore(score, zoneId);
    }

    public void ShowRankList(string zoneId = "default", int rankType = 1)
    {
        this.platFormIns?.ShowRankList(zoneId, rankType);
    }

    public void VibrateShort()
    {
        this.platFormIns?.VibrateShort();
    }

    /// <summary>
    /// 激励视频广告
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void ShowRewardedVideoAd(Action onSuccess, Action<string> onFail)
    {
        if (!this.CheckTimeLimit())
            return;
        this.platFormIns?.ShowRewardedVideoAd(this.GetRandVideoAdId(), onSuccess, onFail);
    }


    // 获取随机激励广告ID
    private string GetRandVideoAdId()
    {
        if (this.videoAdIdList == null || this.videoAdIdList.Count == 0)
            return "";
        int index = UnityEngine.Random.Range(0, this.videoAdIdList.Count);
        return this.videoAdIdList[index];
    }

    // 获取随机的插屏广告ID
    private string GetRandScreenAdId()
    {
        if (this.interAdIdList == null || this.interAdIdList.Count == 0)
            return "";
        int index = UnityEngine.Random.Range(0, this.interAdIdList.Count);
        return this.interAdIdList[index];
    }

    private string GetRandBannerAdId()
    {
        if (this.bannerAdIdList == null || this.bannerAdIdList.Count == 0)
            return "";
        int index = UnityEngine.Random.Range(0, this.bannerAdIdList.Count);
        return this.bannerAdIdList[index];
    }

    // 限制x秒内广告只允许点击一次
    private bool CheckTimeLimit()
    {
        if (Time.time - lastAdClickTime < 1f)
        {
            Debug.LogWarning("请勿频繁点击广告，请稍后再试。");
            return false;
        }
        lastAdClickTime = Time.time;
        return true;
    }
}
