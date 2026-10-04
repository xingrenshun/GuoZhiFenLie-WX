using System;
using System.Collections;
using UnityEngine;
#if TickTok
using TTSDK;
using TTSDK.UNBridgeLib.LitJson;
#endif

public class GuangGao : Singleton<GuangGao>
{
#if TickTok
    private static string XPId = "30u39wcguxb1ibakof";
    private static string BannerId = "f1cco0fbmg5a88hgf1";
    private static string rewardId = "1mwmluaskx66h8bb73";

    TTInterstitialAd m_InterAdIns = null;
    TTBannerAd m_bannerAdIns = null;
    TTRewardedVideoAd m_rewardAdIns = null;
    Action rewardAction;
    private float gameStartTime; // 游戏启动时间
    private float showXPTime;//插屏广告显示时间
    private float showRewardTime;//激励广告显示时间
    protected override void Awake()
    {
        base.Awake();
        gameStartTime = Time.time; // 记录游戏启动时间
        TT.InitSDK();
        if (XPId != null)
            CreateXP();
        if (BannerId != null)
            CreatBanner();
        if (rewardId != null)
            CreateReward();

    }
    /// <summary>
    /// 检查游戏启动是否已经超过30秒
    /// </summary>
    /// <returns>如果游戏启动时间超过30秒返回true，否则返回false</returns>
    public bool IsGameStartedOver30Seconds()
    {
        return Time.time - gameStartTime >= 30f;
    }
    public bool IsShowXPStartedOver60Seconds()
    {
        if (showXPTime == 0) return true;
        return Time.time - showXPTime >= 60f;
    }
    public bool IsShowRewardStartedOver60Seconds()
    {
        if (showRewardTime == 0) return true;
        return Time.time - showRewardTime >= 60;
    }
    public void CreateXP()
    {
        var param = new CreateInterstitialAdParam { InterstitialAdId = XPId };
        m_InterAdIns = TT.CreateInterstitialAd(param);
        m_InterAdIns.OnClose += () => Debug.Log("插屏广告关闭");
        m_InterAdIns.OnLoad += () => Debug.Log("插屏广告加载");
        m_InterAdIns.OnError += (code, message) => Debug.Log($"错误 ： {code}  {message}");
    }
    public IEnumerator WaitShowXP()
    {
        yield return new WaitForSeconds(0.5f);
        GuangGao.Instance.ShowXP();

    }
    public void ShowXP()
    {
        if (IsGameStartedOver30Seconds())
        {
            if (IsShowRewardStartedOver60Seconds())
            {
                if (IsShowXPStartedOver60Seconds())
                {
                    m_InterAdIns.Show();
                    showXPTime = Time.time;
                }
                else
                {
                    Debug.Log("离打开插屏广告没到60s");
                }
            }
            else
            {
                Debug.Log("离打开激励广告没到60s");
            }
        }
        else
        {
            Debug.Log("30s没到");
        }
    }

    public void CreatBanner()
    {
        var param = new CreateBannerAdParam { BannerAdId = BannerId };
        m_bannerAdIns = TT.CreateBannerAd(param);
    }
    public void ShowBanner()
    {
        m_bannerAdIns.Show();
    }
    public void CloseBanner()
    {
        m_bannerAdIns.Hide();
    }
    public void CreateReward()
    {
        var param = new CreateRewardedVideoAdParam { AdUnitId = rewardId };
        m_rewardAdIns = TT.CreateRewardedVideoAd(param);
        m_rewardAdIns.OnClose += (b, i) =>
        {
            if (b)
            {
                rewardAction?.Invoke();
            }
            else
            {
                //
            }
        };
        m_rewardAdIns.OnError += (b, i) =>
        {
            m_rewardAdIns.Show();

        };
    }
    public void ShowReward(Action action)
    {
        m_rewardAdIns.Load();
        m_rewardAdIns.Show();
        rewardAction = action;
        showRewardTime = Time.time;
    }
    /// <summary>
    /// 上传分数
    /// </summary>
    /// <param name="score"></param>
    /// <param name="zoneId"></param>
    public void UploadScore(int score, string zoneId = "default")
    {
        try
        {
            JsonData data = new JsonData()
            {
                ["dataType"] = 0,
                ["value"] = score.ToString(),
                ["priority"] = 0,
                ["zoneId"] = zoneId
            };
            CheckSession(true, () =>
            {
                TT.SetImRankData(data, (b, a) =>
                {
                    if (b)
                    {
                        Debug.Log("上传数据");
                    }
                    else
                    {
                        Debug.Log("上传数据");
                    }
                });
            });
        }
        catch (Exception e)
        {
            Debug.LogError($"上传分数时发生错误：{e.Message}");
        }
    }
    /// <summary>
    /// 登录
    /// </summary>
    public void CheckSession(Boolean callShow = false, Action callback = null)
    {
        TT.CheckSession(() =>
        {
            if (callShow)
            {
                callback?.Invoke();
            }
        }, (err) =>
        {
            TT.Login((code, anonymousCode, isLogin) =>
            {
                if (callShow)
                {
                    callback?.Invoke();
                }
            },
        (msg) => { Debug.Log($"TestLogin: {msg}"); }, true);
        });
    }
#else
    private float gameStartTime;
    private float showXPTime;
    private float showRewardTime;

    protected override void Awake()
    {
        base.Awake();
        gameStartTime = Time.time;
    }

    public bool IsGameStartedOver30Seconds()
    {
        return Time.time - gameStartTime >= 30f;
    }

    public bool IsShowXPStartedOver60Seconds()
    {
        if (showXPTime == 0)
            return true;
        return Time.time - showXPTime >= 60f;
    }

    public bool IsShowRewardStartedOver60Seconds()
    {
        if (showRewardTime == 0)
            return true;
        return Time.time - showRewardTime >= 60f;
    }

    public void CreateXP() { }

    public IEnumerator WaitShowXP()
    {
        yield return new WaitForSeconds(0.5f);
        ShowXP();
    }

    public void ShowXP()
    {
        if (!IsGameStartedOver30Seconds())
        {
            Debug.Log("Interstitial skipped: game has not run for 30 seconds.");
            return;
        }

        if (!IsShowRewardStartedOver60Seconds())
        {
            Debug.Log("Interstitial skipped: rewarded video was shown recently.");
            return;
        }

        if (!IsShowXPStartedOver60Seconds())
        {
            Debug.Log("Interstitial skipped: interstitial was shown recently.");
            return;
        }

        AdManager.Instance?.ShowInterstitialAd();
        showXPTime = Time.time;
    }

    public void CreatBanner() { }

    public void ShowBanner()
    {
        AdManager.Instance?.ShowBannerAd();
    }

    public void CloseBanner()
    {
        AdManager.Instance?.HideBannerAd();
    }

    public void CreateReward() { }

    public void ShowReward(Action action)
    {
        showRewardTime = Time.time;
        AdManager.Instance?.ShowRewardedVideoAd(action, error => Debug.LogWarning($"Rewarded video failed: {error}"));
    }

    public void UploadScore(int score, string zoneId = "default")
    {
        AdManager.Instance?.UploadScore(score, zoneId);
    }

    public void CheckSession(Boolean callShow = false, Action callback = null)
    {
        AdManager.Instance?.CheckSession(callShow, callback);
    }
#endif

}
