#if WEIXINMINIGAME || UNITY_WEBGL || UNITY_EDITOR
using System;
using UnityEngine;
using WeChatWASM;

/*
 * WeChat Mini Game platform adapter.
 * Keep all WeChat SDK calls here so gameplay scripts stay platform-neutral.
 */
public class WeChatPlatform : IAdPlatform
{
    private const float InterstitialWarmupSeconds = 30f;
    private const float InterstitialIntervalSeconds = 60f;

    private readonly string miniAppId;
    private readonly string defaultVideoAdId;
    private readonly string defaultInterstitialAdId;
    private readonly string defaultBannerAdId;

    private WXRewardedVideoAd rewardedVideoAd;
    private WXInterstitialAd interstitialAd;
    private WXBannerAd bannerAd;

    private Action onRewardSuccess;
    private Action<string> onRewardFail;
    private float moduleStartTime;
    private float lastInterstitialShowTime = -InterstitialIntervalSeconds;
    private bool sdkInitialized;

    public WeChatPlatform(string appId, string videoAdId, string interAdId, string bannerAdId)
    {
        miniAppId = appId;
        defaultVideoAdId = videoAdId;
        defaultInterstitialAdId = interAdId;
        defaultBannerAdId = bannerAdId;
        moduleStartTime = Time.realtimeSinceStartup;

        InitSdk();
    }

    private void InitSdk()
    {
        WX.InitSDK(result =>
        {
            sdkInitialized = result == 0;
            Debug.Log($"WX.InitSDK result: {result}");

            if (!sdkInitialized)
            {
                return;
            }

            WX.ReportGameStart();
            RegisterShareMenu();
            CheckForUpdates();
            RequirePrivacyAuthorization();
            CheckSession();
            CreateRewardedVideoAd(defaultVideoAdId);
            CreateInterstitialAd(defaultInterstitialAdId);
        });
    }

    public override void NavigateToScene(Action onSuccess, Action<string> onFail)
    {
        ShareGame(success =>
        {
            if (success)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onFail?.Invoke("WeChat does not support Douyin sidebar navigation; share fallback failed or was cancelled.");
            }
        });
    }

    public override void ShowRewardedVideoAd(string adId, Action onSuccess, Action<string> onFail)
    {
        if (!EnsureReady(onFail))
        {
            return;
        }

        string unitId = ResolveAdId(adId, defaultVideoAdId);
        if (string.IsNullOrEmpty(unitId))
        {
            onFail?.Invoke("WeChat rewarded video adUnitId is empty.");
            return;
        }

        onRewardSuccess = onSuccess;
        onRewardFail = onFail;
        Time.timeScale = 0;

        if (rewardedVideoAd == null || unitId != defaultVideoAdId)
        {
            CreateRewardedVideoAd(unitId);
        }

        rewardedVideoAd.Load(
            _ => rewardedVideoAd.Show(
                _ => Debug.Log("WeChat rewarded video shown."),
                res => HandleRewardError(res != null ? res.errMsg : "show failed")),
            res => HandleRewardError(res != null ? res.errMsg : "load failed"));
    }

    public override void ShowInterstitialAd(string adId)
    {
        if (!sdkInitialized)
        {
            Debug.LogWarning("WeChat SDK is not initialized; skip interstitial ad.");
            return;
        }

        string unitId = ResolveAdId(adId, defaultInterstitialAdId);
        if (string.IsNullOrEmpty(unitId))
        {
            Debug.LogWarning("WeChat interstitial adUnitId is empty.");
            return;
        }

        float now = Time.realtimeSinceStartup;
        if (now - moduleStartTime < InterstitialWarmupSeconds)
        {
            Debug.LogWarning("Skip WeChat interstitial: game just started.");
            return;
        }

        if (now - lastInterstitialShowTime < InterstitialIntervalSeconds)
        {
            Debug.LogWarning("Skip WeChat interstitial: interval limit.");
            return;
        }

        if (interstitialAd == null || unitId != defaultInterstitialAdId)
        {
            CreateInterstitialAd(unitId);
        }

        interstitialAd.Load(
            _ => interstitialAd.Show(
                _ =>
                {
                    lastInterstitialShowTime = Time.realtimeSinceStartup;
                    Debug.Log("WeChat interstitial shown.");
                },
                res => Debug.LogWarning($"WeChat interstitial show failed: {GetErrMsg(res)}")),
            res => Debug.LogWarning($"WeChat interstitial load failed: {GetErrMsg(res)}"));
    }

    public override void ShareGame(Action<bool> callBack)
    {
        if (!sdkInitialized)
        {
            Debug.LogWarning("WeChat SDK is not initialized; skip share.");
            callBack?.Invoke(false);
            return;
        }

        WX.ShareAppMessage(new ShareAppMessageOption
        {
            title = "快来挑战这款分类闯关小游戏",
            imageUrl = "",
            query = "from=share"
        });

        callBack?.Invoke(true);
    }

    public override void ShowBannerAd(string adId)
    {
        if (!sdkInitialized)
        {
            Debug.LogWarning("WeChat SDK is not initialized; skip banner ad.");
            return;
        }

        string unitId = ResolveAdId(adId, defaultBannerAdId);
        if (string.IsNullOrEmpty(unitId))
        {
            Debug.LogWarning("WeChat banner adUnitId is empty.");
            return;
        }

        if (bannerAd == null)
        {
            bannerAd = WX.CreateFixedBottomMiddleBannerAd(unitId, 30, 80);
            bannerAd.OnError(res => Debug.LogWarning($"WeChat banner error: {GetErrMsg(res)}"));
        }

        bannerAd.Show(
            _ => Debug.Log("WeChat banner shown."),
            res => Debug.LogWarning($"WeChat banner show failed: {GetErrMsg(res)}"));
    }

    public override void HideBannerAd()
    {
        bannerAd?.Hide();
    }

    public override void CheckSession(bool callShow = false, Action callback = null)
    {
        if (!sdkInitialized)
        {
            if (callShow)
            {
                callback?.Invoke();
            }
            return;
        }

        WX.CheckSession(new CheckSessionOption
        {
            success = _ =>
            {
                if (callShow)
                {
                    callback?.Invoke();
                }
            },
            fail = _ => Login(callShow, callback)
        });
    }

    public override void UploadScore(int score, string zoneId = "default")
    {
        if (!sdkInitialized)
        {
            Debug.LogWarning("WeChat SDK is not initialized; skip cloud score upload.");
            return;
        }

        CheckSession(true, () =>
        {
            WX.SetUserCloudStorage(new SetUserCloudStorageOption
            {
                KVDataList = new[]
                {
                    new KVData { key = zoneId, value = score.ToString() }
                },
                success = _ => Debug.Log($"WeChat cloud score uploaded: {zoneId}={score}"),
                fail = res => Debug.LogWarning($"WeChat cloud score upload failed: {GetErrMsg(res)}")
            });
        });
    }

    public override void ShowRankList(string zoneId = "default", int rankType = 1)
    {
        Debug.Log($"WeChat rank display requires an open data context. Score key: {zoneId}, relationType: {rankType}.");
    }

    public override void VibrateShort()
    {
        if (!sdkInitialized)
        {
            return;
        }

        WX.VibrateShort(new VibrateShortOption
        {
            type = "light",
            fail = res => Debug.LogWarning($"WeChat vibrate failed: {GetErrMsg(res)}")
        });
    }

    private void Login(bool callShow = false, Action callback = null)
    {
        WX.Login(new LoginOption
        {
            success = res =>
            {
                Debug.Log($"WeChat login success. code empty: {string.IsNullOrEmpty(res.code)}");
                if (callShow)
                {
                    callback?.Invoke();
                }
            },
            fail = res => Debug.LogWarning($"WeChat login failed: {GetErrMsg(res)}")
        });
    }

    private void RegisterShareMenu()
    {
        WX.ShowShareMenu(new ShowShareMenuOption
        {
            withShareTicket = true,
            menus = new[] { "shareAppMessage" }
        });

        WX.OnShareAppMessage(new WXShareAppMessageParam
        {
            title = "快来挑战这款分类闯关小游戏",
            imageUrl = "",
            query = "from=menu"
        });
    }

    private void CheckForUpdates()
    {
        WXUpdateManager updateManager = WX.GetUpdateManager();
        updateManager.OnCheckForUpdate(res => Debug.Log($"WeChat update check. hasUpdate: {res.hasUpdate}"));
        updateManager.OnUpdateReady(_ =>
        {
            Debug.Log("WeChat update ready, applying update.");
            updateManager.ApplyUpdate();
        });
        updateManager.OnUpdateFailed(_ => Debug.LogWarning("WeChat update failed."));
    }

    private void RequirePrivacyAuthorization()
    {
        WX.RequirePrivacyAuthorize(new RequirePrivacyAuthorizeOption
        {
            success = _ => Debug.Log("WeChat privacy authorization passed."),
            fail = res => Debug.LogWarning($"WeChat privacy authorization failed: {GetErrMsg(res)}")
        });
    }

    private void CreateRewardedVideoAd(string adUnitId)
    {
        if (string.IsNullOrEmpty(adUnitId))
        {
            return;
        }

        rewardedVideoAd?.Destroy();
        rewardedVideoAd = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam
        {
            adUnitId = adUnitId,
            multiton = true
        });
        rewardedVideoAd.OnClose(OnRewardedVideoClosed);
        rewardedVideoAd.OnError(res => HandleRewardError(GetErrMsg(res)));
    }

    private void OnRewardedVideoClosed(WXRewardedVideoAdOnCloseResponse res)
    {
        Time.timeScale = 1;
        if (res != null && res.isEnded)
        {
            onRewardSuccess?.Invoke();
        }
        else
        {
            onRewardFail?.Invoke("Rewarded video was not completed.");
        }
    }

    private void HandleRewardError(string message)
    {
        Time.timeScale = 1;
        Debug.LogWarning($"WeChat rewarded video failed: {message}");
        onRewardFail?.Invoke(message);
    }

    private void CreateInterstitialAd(string adUnitId)
    {
        if (string.IsNullOrEmpty(adUnitId))
        {
            return;
        }

        interstitialAd?.Destroy();
        interstitialAd = WX.CreateInterstitialAd(new WXCreateInterstitialAdParam { adUnitId = adUnitId });
        interstitialAd.OnClose(() =>
        {
            Debug.Log("WeChat interstitial closed.");
            CreateInterstitialAd(adUnitId);
        });
        interstitialAd.OnError(res => Debug.LogWarning($"WeChat interstitial error: {GetErrMsg(res)}"));
    }

    private static string ResolveAdId(string adId, string defaultAdId)
    {
        return string.IsNullOrEmpty(adId) ? defaultAdId : adId;
    }

    private static string GetErrMsg(object res)
    {
        if (res == null)
        {
            return "unknown error";
        }

        var field = res.GetType().GetField("errMsg");
        return field?.GetValue(res) as string ?? res.ToString();
    }

    private bool EnsureReady(Action<string> onFail)
    {
        if (sdkInitialized)
        {
            return true;
        }

        onFail?.Invoke("WeChat SDK is not initialized.");
        return false;
    }
}
#endif
