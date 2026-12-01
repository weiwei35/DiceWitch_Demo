#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>在 Play 模式直接预览商店正式画面，不修改地图房间进度。</summary>
public static class ShopArtPreview
{
    [MenuItem("Tools/DiceWitch/Preview Shop Art")]
    private static void Preview()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("请先进入 Play 模式，再选择 Tools/DiceWitch/Preview Shop Art。");
            return;
        }
        ShopConfigSO config = AssetDatabase.LoadAssetAtPath<ShopConfigSO>(
            "Assets/Data/Shop/DefaultShopConfig.asset");
        if (config == null)
        {
            Debug.LogError("缺少商店配置：Assets/Data/Shop/DefaultShopConfig.asset");
            return;
        }
        var panel = GameFlowController.Instance?.shopUI;
        if (panel == null)
        {
            Debug.LogWarning("当前场景没有配置商店面板。");
            return;
        }
        if (panel.gameObject.activeInHierarchy) return;
        panel.ShowShop(new ShopSession(config), null);
    }
}
#endif
