using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Platform-neutral leaderboard and share entry.
/// </summary>
public class PaiHangBang : MonoBehaviour
{
    public Button btn_UploadScore;
    public GameObject rankPanel;
    public Button btn_Share;

    private int testScore = 100;

    private void Start()
    {
        if (btn_UploadScore != null)
        {
            btn_UploadScore.onClick.AddListener(() => UploadScore(testScore++));
        }

        if (btn_Share != null)
        {
            btn_Share.onClick.AddListener(ShareGame);
        }
    }

    public void OpenRankPanel()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.clickSfx);
        ShowRankList();
    }

    public void CheckSession(bool callShow = false, System.Action callback = null)
    {
        AdManager.Instance?.CheckSession(callShow, callback);
    }

    public void UploadScore(int score, string zoneId = "default")
    {
        AdManager.Instance?.UploadScore(score, zoneId);
    }

    public void ShowRankList(string zoneId = "default", int rankType = 1)
    {
        AdManager.Instance?.ShowRankList(zoneId, rankType);
    }

    public void ShareGame()
    {
        AdManager.Instance?.ShareGame(success =>
        {
            Debug.Log(success ? "Share game success." : "Share game failed or cancelled.");
        });
    }
}
