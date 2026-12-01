using System;
using System.Collections.Generic;
using UnityEngine;

public enum ShopProductKind
{
    Spice,
    Heal,
    MapItem
}

[Serializable]
public class ShopProductDefinition
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    [Min(0)] public int price = 20;
    [Min(0)] public int weight = 1;
    public ShopProductKind kind;
    public ForgeResourceSO material;
    [Min(1)] public int materialCount = 1;
    [Min(0)] public int healAmount;
    public ShopMapItemSO mapItem;
    [Min(1)] public int mapItemCount = 1;

    public string Name => displayName;
    public string Description => description;
    public int Price => Mathf.Max(0, price);
    public ForgeResourceSO Material => material;
    public int MaterialCount => materialCount;
    public int HealAmount => healAmount;
    public ShopMapItemSO MapItem => mapItem;
    public int MapItemCount => mapItemCount;
}

[Serializable]
public class ShopLotteryStageDefinition
{
    [Min(0)] public int manaDust;
    [Min(0)] public int healAmount;
    [Min(0)] public int randomMaterialCount;
    public ForgeResourceSO fixedMaterial;
    [Min(0)] public int fixedMaterialCount;
}

/// <summary>商品池和抽奖参数只存配置；每个房间的抽取结果由 ShopSession 单独保存。</summary>
[CreateAssetMenu(fileName = "ShopConfig", menuName = "DiceWitch/Shop/Config")]
public class ShopConfigSO : ScriptableObject
{
    [Header("每类商品各抽一件")]
    public List<ShopProductDefinition> spicePool = new List<ShopProductDefinition>();
    public List<ShopProductDefinition> healPool = new List<ShopProductDefinition>();
    public List<ShopProductDefinition> mapItemPool = new List<ShopProductDefinition>();

    [Header("抽奖")]
    [Min(1)] public int lotteryCost = 20;
    [Min(1)] public int lotteryLimitPerRun = 4;
    [Tooltip("从第 1/2/3/4 阶段继续成功的概率。")]
    public float[] continueChances = { 0.5f, 0.45f, 0.3f, 0.15f };
    [Tooltip("按 1-5 阶段排列；进入第五阶段立即结算。")]
    public ShopLotteryStageDefinition[] stages =
    {
        new ShopLotteryStageDefinition { manaDust = 20 },
        new ShopLotteryStageDefinition { manaDust = 35 },
        new ShopLotteryStageDefinition { manaDust = 50, randomMaterialCount = 1 },
        new ShopLotteryStageDefinition { manaDust = 100, fixedMaterialCount = 1, healAmount = 20 },
        new ShopLotteryStageDefinition { manaDust = 150, randomMaterialCount = 3, healAmount = 30 }
    };

    [Header("重置")]
    [Min(0)] public int schoolResetPrice = 70;
    [Min(0)] public int affixResetPrice = 30;

    public int LotteryCost => Mathf.Max(1, lotteryCost);
    // 每位商人只提供一局，局内追加阶段不额外占用开局次数。
    public int LotteryLimitPerRoom => 1;
    public int LotteryLimitPerRun => Mathf.Max(1, lotteryLimitPerRun);
    public int SchoolResetPrice => Mathf.Max(0, schoolResetPrice);
    public int AffixResetPrice => Mathf.Max(0, affixResetPrice);

    public float GetContinueChance(int fromStage)
    {
        if (fromStage < 1 || fromStage > 4) return 0f;
        float[] defaults = { 0.5f, 0.45f, 0.3f, 0.15f };
        return Mathf.Clamp01(continueChances != null && continueChances.Length >= fromStage
            ? continueChances[fromStage - 1] : defaults[fromStage - 1]);
    }

    public ShopLotteryReward GetStageRewardPreview(int stage)
    {
        if (stage < 1 || stage > 5) return null;
        ShopLotteryStageDefinition definition = GetStageDefinition(stage);
        var reward = new ShopLotteryReward
        {
            ManaDust = Mathf.Max(0, definition.manaDust),
            HealAmount = Mathf.Max(0, definition.healAmount),
            RandomMaterialCount = Mathf.Max(0, definition.randomMaterialCount)
        };
        if (definition.fixedMaterial != null && definition.fixedMaterialCount > 0)
            reward.Materials.Add(new ShopMaterialReward(definition.fixedMaterial, definition.fixedMaterialCount));
        return reward;
    }

    internal ShopLotteryStageDefinition GetStageDefinition(int stage)
    {
        if (stages != null && stages.Length >= stage && stages[stage - 1] != null)
            return stages[stage - 1];
        switch (stage)
        {
            case 1: return new ShopLotteryStageDefinition { manaDust = 20 };
            case 2: return new ShopLotteryStageDefinition { manaDust = 35 };
            case 3: return new ShopLotteryStageDefinition { manaDust = 50, randomMaterialCount = 1 };
            case 4: return new ShopLotteryStageDefinition { manaDust = 100, fixedMaterialCount = 1, healAmount = 20 };
            default: return new ShopLotteryStageDefinition { manaDust = 150, randomMaterialCount = 3, healAmount = 30 };
        }
    }

    public static ShopConfigSO CreateRuntimeDefault()
    {
        var config = CreateInstance<ShopConfigSO>();
        config.hideFlags = HideFlags.HideAndDontSave;
        ForgeManager forge = ForgeManager.Instance;
        if (forge != null && forge.allResources != null)
        {
            foreach (ForgeResourceSO material in forge.allResources)
            {
                if (material == null) continue;
                config.spicePool.Add(new ShopProductDefinition
                {
                    id = "spice_" + config.spicePool.Count,
                    displayName = material.resourceName,
                    description = material.description,
                    icon = material.icon,
                    kind = ShopProductKind.Spice,
                    price = 15,
                    weight = 1,
                    material = material,
                    materialCount = 1
                });
            }
        }
        config.healPool.Add(new ShopProductDefinition
        {
            id = "heal_20", displayName = "恢复生命", description = "恢复 20 点生命，满血时仍可购买。",
            kind = ShopProductKind.Heal, price = 25, weight = 1, healAmount = 20
        });
        var item = CreateInstance<ShopMapItemSO>();
        item.hideFlags = HideFlags.HideAndDontSave;
        item.itemId = "test_map_item";
        item.displayName = "地图骰道具（测试）";
        item.description = "已入库；地图使用效果将在后续制作。";
        config.mapItemPool.Add(new ShopProductDefinition
        {
            id = "test_map_item", displayName = item.displayName, description = item.description,
            kind = ShopProductKind.MapItem, price = 25, weight = 1, mapItem = item, mapItemCount = 1
        });
        if (forge != null && forge.allResources != null && forge.allResources.Count > 0)
            config.stages[3].fixedMaterial = forge.allResources.Find(material => material != null);
        return config;
    }
}
