using UnityEngine;

[CreateAssetMenu(fileName = "New Shop Room", menuName = "Map/Room/Shop Room")]
public class ShopRoomSO : RoomDataSO
{
    protected override GameEnums.RoomType FixedRoomType => GameEnums.RoomType.Shop;

    [Header("商店配置")]
    [Tooltip("商品池、抽奖和重置服务的配置。未指定时使用运行时默认值。")]
    public ShopConfigSO shopConfig;
}
