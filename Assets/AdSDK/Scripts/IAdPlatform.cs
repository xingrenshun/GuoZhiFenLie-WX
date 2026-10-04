using System;

public abstract class IAdPlatform
{
    /* Navigate to platform scene or a platform-specific fallback. */
    public abstract void NavigateToScene(Action onSuccess, Action<string> onFail);

    /* Rewarded video ad. */
    public abstract void ShowRewardedVideoAd(string adId, Action onSuccess, Action<string> onFail);

    /* Interstitial ad. */
    public abstract void ShowInterstitialAd(string adId);

    /* Game share. */
    public abstract void ShareGame(Action<bool> callBack);

    public virtual void ShowBannerAd(string adId) { }

    public virtual void HideBannerAd() { }

    public virtual void CheckSession(bool callShow = false, Action callback = null)
    {
        if (callShow)
        {
            callback?.Invoke();
        }
    }

    public virtual void UploadScore(int score, string zoneId = "default") { }

    public virtual void ShowRankList(string zoneId = "default", int rankType = 1) { }

    public virtual void VibrateShort() { }
}
