using UnityEditor;
using UnityEngine;
using WeChatWASM;

public static class WeChatMiniGameCommandLineBuild
{
    [MenuItem("Tools/WeChat Mini Game/Export")]
    public static void ExportFromMenu()
    {
        Export(false);
    }

    public static void ExportFromCommandLine()
    {
        Export(true);
    }

    private static void Export(bool exitWhenFinished)
    {
        WXConvertCore.RefreshEnableRenderThread();
        WXConvertCore.WXExportError result = WXConvertCore.DoExport(true);
        Debug.Log($"[WeChatMiniGameCommandLineBuild] Export result: {result}");

        if (exitWhenFinished)
        {
            EditorApplication.Exit(result == WXConvertCore.WXExportError.SUCCEED ? 0 : 1);
        }
    }
}
