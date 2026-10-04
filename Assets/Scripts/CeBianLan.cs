using System.Collections;
using System.Collections.Generic;
#if TickTok
using TTSDK;
using TTSDK.UNBridgeLib.LitJson;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CeBianLan : MonoBehaviour
{
    public bool IsDeleteData;
    //鍓嶅線鎸夐挳
    public Button btn_Go;
    //渚ц竟鏍?
    public GameObject ceBianLan;
    //渚ц竟鏍忔敮鎸佺姸鎬?
    private bool isSideBarSupported = false;
#if UNITY_EDITOR && TickTok

    private void Awake()
    {
        if (IsDeleteData)
        {
            TT.PlayerPrefs.DeleteAll();
            TT.PlayerPrefs.Save();
        }
    }
#endif
    public void OpenCBL()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.clickSfx);
        ceBianLan.gameObject.SetActive(true);
    }
    private void Start()
    {
        //妫€鏌ユ槸鍚︽敮鎸佷晶杈规爮鍔熻兘
        //CheckSideBarSupport();
        btn_Go.onClick.AddListener(NavigateToSideBar);
    }

    /// <summary>
    /// 璺宠浆鍒颁晶杈规爮
    /// </summary>
    public void NavigateToSideBar()
    {
        try
        {
#if TickTok
            var data = new JsonData
            {
                ["scene"] = "sidebar",
            };
            TT.NavigateToScene(data, () =>
            {
                Debug.Log("navigate to scene success");
            }, () =>
            {
                Debug.Log("navigate to scene complete");
            }, (errCode, errMsg) =>
            {
                Debug.Log($"navigate to scene error, errCode:{errCode}, errMsg:{errMsg}");
            });
#else
            AdManager.Instance?.NavigateToScene(() =>
            {
                Debug.Log("WeChat share fallback success.");
                if (ceBianLan != null)
                {
                    ceBianLan.SetActive(false);
                }
            }, errMsg =>
            {
                Debug.LogWarning($"WeChat share fallback failed: {errMsg}");
            });
#endif
        }
        catch (System.Exception e)
        {
            Debug.LogError("璺宠浆鍒颁晶杈规爮寮傚父: " + e.Message);
        }
    }

}
