using System.Collections.Generic;

/// <summary>本局商店共用的抽奖次数和地图道具背包；重开一局时清空。</summary>
public static class ShopRunState
{
    private static readonly Dictionary<ShopMapItemSO, int> mapItems = new Dictionary<ShopMapItemSO, int>();
    public static int LotteryUsedThisRun { get; private set; }
    public static IReadOnlyDictionary<ShopMapItemSO, int> MapItems => mapItems;

    public static void ResetRun()
    {
        LotteryUsedThisRun = 0;
        mapItems.Clear();
    }

    internal static void RecordLotteryStart() => LotteryUsedThisRun++;

    internal static void AddMapItem(ShopMapItemSO item, int count)
    {
        if (item == null || count <= 0) return;
        mapItems.TryGetValue(item, out int current);
        mapItems[item] = current + count;
    }

    public static int GetMapItemCount(ShopMapItemSO item)
    {
        if (item == null) return 0;
        return mapItems.TryGetValue(item, out int count) ? count : 0;
    }
}
