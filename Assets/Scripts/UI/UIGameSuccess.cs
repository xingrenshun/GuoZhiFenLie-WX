using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class UIGameSuccess : UIDialog
{
    [SerializeField] private TextMeshProUGUI uiLevel;
    [SerializeField] private TextMeshProUGUI uiTextReward;
    [SerializeField] private Button btnContinue;
    [SerializeField] private int rewardCoins = 90;

    public void InitUI()
    {
        uiLevel.text = GameManager.Instance.GetCurrentLevel() + string.Empty ;
        uiTextReward.text = "+" + rewardCoins.ToString()+"½ð±Ò";
        GuangGao.Instance.UploadScore(GameManager.Instance.GetCurrentLevel());
    }

    private void Start()
    {
        btnContinue.onClick.AddListener(OnContinueClicked);
    }

    public void ShowSuccess(int level)
    {
        uiLevel.text = "Level " + level;
        uiTextReward.text = "+" + rewardCoins.ToString();

    }

    private void OnContinueClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.clickSfx);
        GameManager.Instance.AddCoins(rewardCoins);
        GameManager.Instance.LoadNextLevel();
        Hide();
    }
}
