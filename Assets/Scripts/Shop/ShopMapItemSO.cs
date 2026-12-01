using UnityEngine;

/// <summary>地图骰道具的数据条目；使用效果后续在地图系统实现。</summary>
[CreateAssetMenu(fileName = "MapItem", menuName = "DiceWitch/Shop/Map Item")]
public class ShopMapItemSO : ScriptableObject
{
    public string itemId;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    public string Name => displayName;
    public string Description => description;
}
