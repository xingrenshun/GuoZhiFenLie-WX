using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BarHeartManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI heartValueText;
    [SerializeField] private GameObject timerObject;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject fullText;

    private void Start()
    {
        UpdateHeartUI();
        InvokeRepeating(nameof(UpdateTimer), 1f, 1f);
    }

    /// <summary>
    /// Update UI Heart on status bar
    /// </summary>
    public void UpdateHeartUI()
    {
        int currentHeart = HeartManager.Instance.GetHeart();
        heartValueText.text = currentHeart.ToString() + "/5";

        if (currentHeart >= 5)
        {
            timerObject.SetActive(false);
        }
        else
        {
            timerObject.SetActive(HeartManager.Instance.HasHeartTimer());

            if (timerObject.activeSelf)
            {
                UpdateTimer();
            }
        }
    }

    private void UpdateTimer()
    {
        int remainingTime = HeartManager.Instance.GetHeartTimer();
        timerText.text = FormatTime(remainingTime);

        if (remainingTime <= 0)
        {
            HeartManager.Instance.AddHeart();
            UpdateHeartUI();
        }
    }

    private string FormatTime(int seconds)
    {
        int minutes = seconds / 60;
        int sec = seconds % 60;
        return $"{minutes:D2}:{sec:D2}";
    }
}