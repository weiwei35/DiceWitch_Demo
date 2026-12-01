using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ShopStockEntry
{
    public ShopProductDefinition Product { get; internal set; }
    public bool IsSold { get; internal set; }
}

public sealed class ShopMaterialReward
{
    public ForgeResourceSO Resource { get; private set; }
    public int Count { get; private set; }

    public ShopMaterialReward(ForgeResourceSO resource, int count)
    {
        Resource = resource;
        Count = count;
    }

    internal void Add(int count) => Count += count;
}

public sealed class ShopLotteryReward
{
    public int ManaDust;
    public int HealAmount;
    // A preview uses this count; the current pending reward instead has concrete Materials.
    public int RandomMaterialCount;
    public readonly List<ShopMaterialReward> Materials = new List<ShopMaterialReward>();

    internal void AddMaterial(ForgeResourceSO resource, int count)
    {
        if (resource == null || count <= 0) return;
        ShopMaterialReward existing = Materials.Find(entry => entry.Resource == resource);
        if (existing != null) existing.Add(count);
        else Materials.Add(new ShopMaterialReward(resource, count));
    }
}

public sealed class ShopLotteryOutcome
{
    public int Stage { get; internal set; }
    public bool Failed { get; internal set; }
    public ShopLotteryReward Reward { get; internal set; }
}

/// <summary>一间商店的一次进店会话。商品及抽奖待领奖励在建立时/到达阶段时固定。</summary>
public sealed class ShopSession
{
    private readonly List<ShopStockEntry> stock = new List<ShopStockEntry>(3);
    private readonly Dictionary<string, List<DiceSpellSO>> schoolChoices = new Dictionary<string, List<DiceSpellSO>>();
    private bool mutating;

    public ShopConfigSO Config { get; }
    public IReadOnlyList<ShopStockEntry> Stock => stock;
    public int LotteryUsedInRoom { get; private set; }
    public int LotteryStage { get; private set; }
    public ShopLotteryReward CurrentLotteryReward { get; private set; }
    public bool LotteryAwaitingResult { get; private set; }
    public bool IsLotterySpinning { get; private set; }
    public ShopLotterySpin LotterySpin { get; private set; }
    public ShopLotteryOutcome LastLotteryOutcome { get; private set; }
    public bool SchoolResetUsed { get; private set; }
    public bool AffixResetUsed { get; private set; }
    public bool IsExitBlocked => IsLotterySpinning || LotteryStage > 0 || LotteryAwaitingResult;
    public event Action OnChanged;

    public ShopSession(ShopConfigSO config)
    {
        Config = config != null ? config : ShopConfigSO.CreateRuntimeDefault();
        stock.Add(DrawStock(Config.spicePool, ShopProductKind.Spice));
        stock.Add(DrawStock(Config.healPool, ShopProductKind.Heal));
        stock.Add(DrawStock(Config.mapItemPool, ShopProductKind.MapItem));
    }

    public bool TryBuy(int slotIndex, out string message)
    {
        message = "";
        if (mutating) return Fail("操作进行中", out message);
        if (slotIndex < 0 || slotIndex >= stock.Count) return Fail("商品位无效", out message);
        ShopStockEntry entry = stock[slotIndex];
        ShopProductDefinition product = entry.Product;
        if (entry.IsSold || product == null) return Fail("该商品已售出", out message);
        if (!IsValidProduct(product)) return Fail("商品配置不完整", out message);
        ResourceManager currency = ResourceManager.Instance;
        if (currency == null) return Fail("秘点数据未就绪", out message);
        int price = Mathf.Max(0, product.price);
        if (currency.manaDust < price) return Fail("秘点不足", out message);

        mutating = true;
        try
        {
            if (!currency.TrySpendManaDust(price)) return Fail("秘点不足", out message);
            entry.IsSold = true;
            switch (product.kind)
            {
                case ShopProductKind.Spice:
                    ForgeManager.Instance.GainResource(product.material, product.materialCount);
                    break;
                case ShopProductKind.Heal:
                    // 满血时依然售出并扣款，实际回复量由 PlayerManager.Heal 上限裁剪。
                    PlayerManager.Instance.Heal(product.healAmount);
                    break;
                case ShopProductKind.MapItem:
                    ShopRunState.AddMapItem(product.mapItem, product.mapItemCount);
                    break;
            }
            message = "购买成功";
            OnChanged?.Invoke();
            return true;
        }
        finally { mutating = false; }
    }

    public bool TryBeginLotterySpin(out string message)
    {
        return TrySpin(LotteryStage + 1, false, out message);
    }

    // 无滚轴表现的调用者可立即揭晓。两种入口共用扣费、结果和发奖。
    public bool TryStartLottery(out string message)
    {
        return TrySpin(1, true, out message);
    }

    public bool TryContinueLottery(out string message)
    {
        if (LotteryStage == 0) return Fail("当前不能继续抽奖", out message);
        return TrySpin(LotteryStage + 1, true, out message);
    }

    private bool TrySpin(int targetStage, bool revealImmediately, out string message)
    {
        if (mutating || IsLotterySpinning) return Fail("滚轴正在转动", out message);
        if (LotteryAwaitingResult || targetStage != LotteryStage + 1 || targetStage > 5)
            return Fail("请先完成当前抽奖", out message);

        mutating = true;
        try
        {
            if (targetStage == 1)
            {
                if (LotteryUsedInRoom >= Config.LotteryLimitPerRoom) return Fail("本店抽奖次数已用完", out message);
                if (ShopRunState.LotteryUsedThisRun >= Config.LotteryLimitPerRun) return Fail("本局抽奖次数已用完", out message);
                ResourceManager currency = ResourceManager.Instance;
                if (currency == null || !currency.TrySpendManaDust(Config.LotteryCost)) return Fail("秘点不足", out message);
                LotteryUsedInRoom++;
                ShopRunState.RecordLotteryStart();
            }

            float chance = Config.GetContinueChance(LotteryStage);
            bool success = targetStage == 1 || chance >= 1f || UnityEngine.Random.value < chance;
            LotterySpin = new ShopLotterySpin(targetStage, success ? BuildReward(targetStage) : null);
            IsLotterySpinning = true;
            message = revealImmediately ? RevealSpin() : "滚轴转动中";
            OnChanged?.Invoke();
            return true;
        }
        finally { mutating = false; }
    }

    // 较早的动画回调不能揭晓下一次拉杆；重复回调也不会重复发奖。
    public bool CompleteLotterySpin(ShopLotterySpin spin)
    {
        if (!IsLotterySpinning || mutating || spin != LotterySpin) return false;
        mutating = true;
        try
        {
            RevealSpin();
            OnChanged?.Invoke();
            return true;
        }
        finally { mutating = false; }
    }

    private string RevealSpin()
    {
        IsLotterySpinning = false;
        ShopLotterySpin spin = LotterySpin;
        if (spin.Failed)
        {
            FinishLottery(new ShopLotteryOutcome { Stage = spin.Stage, Failed = true });
            return "抽奖失败，待领奖励已失去";
        }
        if (spin.Stage == 5)
        {
            GrantReward(spin.Reward);
            FinishLottery(new ShopLotteryOutcome { Stage = spin.Stage, Reward = spin.Reward });
            return "到达第 5 阶段，奖励已发放";
        }
        LotteryStage = spin.Stage;
        CurrentLotteryReward = spin.Reward;
        return $"进入第 {spin.Stage} 阶段";
    }

    public bool TryCollectLottery(out string message)
    {
        message = "";
        if (mutating) return Fail("操作进行中", out message);
        if (IsLotterySpinning || LotteryStage < 1 || LotteryStage >= 5 || LotteryAwaitingResult)
            return Fail("当前没有可收手的奖励", out message);

        mutating = true;
        try
        {
            int collectedStage = LotteryStage;
            ShopLotteryReward reward = CurrentLotteryReward;
            GrantReward(reward);
            FinishLottery(new ShopLotteryOutcome { Stage = collectedStage, Reward = reward });
            message = "奖励已发放";
            OnChanged?.Invoke();
            return true;
        }
        finally { mutating = false; }
    }

    public void AcknowledgeLotteryResult()
    {
        if (!LotteryAwaitingResult || mutating) return;
        LotteryAwaitingResult = false;
        // 本店只开一局。关闭结算提示后仍保留终盘，供玩家查看中奖行。
        OnChanged?.Invoke();
    }

    public IReadOnlyList<DiceSpellSO> GetSchoolResetChoices(PlayerDice dice)
    {
        if (!IsOwnedDice(dice) || !(dice.boundAbility is DiceSpellSO current))
            return Array.Empty<DiceSpellSO>();
        string key = DiceKey(dice);
        if (schoolChoices.TryGetValue(key, out List<DiceSpellSO> cached)) return cached;

        var pool = new List<DiceSpellSO>();
        var seen = new HashSet<DiceSpellType> { current.spellType };
        MagicCircleManager circle = MagicCircleManager.Instance;
        if (circle != null && circle.allAbilitiesLibrary != null)
            foreach (DiceAbilitySO ability in circle.allAbilitiesLibrary)
                if (ability is DiceSpellSO spell && seen.Add(spell.spellType)) pool.Add(spell);

        var choices = new List<DiceSpellSO>(3);
        if (pool.Count < 3)
        {
            schoolChoices[key] = choices;
            return choices;
        }
        while (choices.Count < 3 && pool.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            choices.Add(pool[index]);
            pool.RemoveAt(index);
        }
        schoolChoices[key] = choices;
        return choices;
    }

    public bool TryResetSchool(PlayerDice dice, DiceSpellSO choice, out string message)
    {
        message = "";
        if (mutating) return Fail("操作进行中", out message);
        if (SchoolResetUsed) return Fail("本店的学派重置次数已用完", out message);
        if (!IsOwnedDice(dice) || !(dice.boundAbility is DiceSpellSO current))
            return Fail("请选择已有学派的骰子", out message);
        if (choice == null || choice.spellType == current.spellType
            || !ContainsSchoolChoice(GetSchoolResetChoices(dice), choice))
            return Fail("请选择本次提供的新学派", out message);
        if (!ShopDiceAffixRules.CanChangeSchool(dice))
            return Fail("该骰子尚有未完成的冥想，请先刻印", out message);
        ResourceManager currency = ResourceManager.Instance;
        if (currency == null || currency.manaDust < Config.SchoolResetPrice)
            return Fail("秘点不足", out message);

        mutating = true;
        try
        {
            if (!currency.TrySpendManaDust(Config.SchoolResetPrice)) return Fail("秘点不足", out message);
            SchoolResetUsed = true;
            MagicCircleManager.Instance.ImprintAbilityToDice(dice, choice);
            int removed = ShopDiceAffixRules.RemoveIncompatible(dice);
            MagicCircleDisplay.Instance?.RefreshAll();
            message = removed > 0 ? "学派已重置，移除了 " + removed + " 个不适用启迪" : "学派已重置";
            OnChanged?.Invoke();
            return true;
        }
        finally { mutating = false; }
    }

    public bool TryResetAffix(PlayerDice dice, int slotIndex, out string message)
    {
        message = "";
        if (mutating) return Fail("操作进行中", out message);
        if (AffixResetUsed) return Fail("本店的启迪重置次数已用完", out message);
        if (!IsOwnedDice(dice) || dice.forgeSlots == null || slotIndex < 0 || slotIndex >= dice.forgeSlots.Count)
            return Fail("请选择已有启迪的骰子与槽位", out message);
        ForgeSlot slot = dice.forgeSlots[slotIndex];
        if (slot == null || !slot.isForged || slot.affix == null)
            return Fail("该槽位没有可移除的启迪", out message);
        if (!ShopDiceAffixRules.CanChangeSchool(dice))
            return Fail("该骰子尚有未完成的冥想，请先刻印", out message);
        ResourceManager currency = ResourceManager.Instance;
        if (currency == null || currency.manaDust < Config.AffixResetPrice)
            return Fail("秘点不足", out message);

        mutating = true;
        try
        {
            if (!currency.TrySpendManaDust(Config.AffixResetPrice)) return Fail("秘点不足", out message);
            AffixResetUsed = true;
            ForgeManager.Instance?.DiscardEmptySessionForDice(dice);
            ShopDiceAffixRules.ClearSlot(dice, slotIndex);
            MagicCircleDisplay.Instance?.RefreshAll();
            message = "启迪已移除，第 " + (slotIndex + 1) + " 轮可以再次冥想";
            OnChanged?.Invoke();
            return true;
        }
        finally { mutating = false; }
    }

    private ShopStockEntry DrawStock(List<ShopProductDefinition> pool, ShopProductKind kind)
    {
        var valid = new List<ShopProductDefinition>();
        long weightSum = 0;
        if (pool != null)
            foreach (ShopProductDefinition product in pool)
            {
                if (product == null || product.kind != kind || product.weight <= 0 || !IsValidProduct(product)) continue;
                valid.Add(product);
                weightSum += product.weight;
            }
        if (weightSum <= 0) return new ShopStockEntry { IsSold = true };
        double roll = UnityEngine.Random.value * weightSum;
        foreach (ShopProductDefinition product in valid)
        {
            roll -= product.weight;
            if (roll < 0d) return new ShopStockEntry { Product = product };
        }
        return new ShopStockEntry { Product = valid[valid.Count - 1] };
    }

    private static bool IsValidProduct(ShopProductDefinition product)
    {
        if (product == null || product.price < 0) return false;
        switch (product.kind)
        {
            case ShopProductKind.Spice:
                return product.material != null && product.materialCount > 0 && ForgeManager.Instance != null;
            case ShopProductKind.Heal:
                return product.healAmount > 0 && PlayerManager.Instance != null;
            case ShopProductKind.MapItem:
                return product.mapItem != null && product.mapItemCount > 0;
            default: return false;
        }
    }

    private ShopLotteryReward BuildReward(int stage)
    {
        ShopLotteryStageDefinition definition = Config.GetStageDefinition(stage);
        var reward = new ShopLotteryReward
        {
            ManaDust = Mathf.Max(0, definition.manaDust),
            HealAmount = Mathf.Max(0, definition.healAmount)
        };
        ForgeResourceSO fixedMaterial = definition.fixedMaterial;
        if (fixedMaterial == null && definition.fixedMaterialCount > 0)
            fixedMaterial = FirstAvailableMaterial();
        reward.AddMaterial(fixedMaterial, definition.fixedMaterialCount);

        int materialSlots = ShopLotterySpin.ReelCount;
        if (reward.ManaDust > 0) materialSlots--;
        if (reward.HealAmount > 0) materialSlots--;
        var resources = ForgeManager.Instance?.allResources;
        var pool = resources?.FindAll(item => item != null);
        for (int i = 0; pool != null && pool.Count > 0 && i < definition.randomMaterialCount; i++)
        {
            // 配置大量香料时，已占满六轴后将其余数量叠加在已有香料上。
            ForgeResourceSO material = reward.Materials.Count < materialSlots
                ? pool[UnityEngine.Random.Range(0, pool.Count)]
                : reward.Materials[UnityEngine.Random.Range(0, reward.Materials.Count)].Resource;
            reward.AddMaterial(material, 1);
        }
        return reward;
    }

    private static ForgeResourceSO FirstAvailableMaterial()
    {
        ForgeManager forge = ForgeManager.Instance;
        return forge != null && forge.allResources != null
            ? forge.allResources.Find(material => material != null) : null;
    }

    private static void GrantReward(ShopLotteryReward reward)
    {
        if (reward == null) return;
        if (reward.ManaDust > 0) ResourceManager.Instance?.AddManaDust(reward.ManaDust);
        if (reward.HealAmount > 0) PlayerManager.Instance?.Heal(reward.HealAmount);
        if (ForgeManager.Instance != null)
            foreach (ShopMaterialReward material in reward.Materials)
                ForgeManager.Instance.GainResource(material.Resource, material.Count);
    }

    private void FinishLottery(ShopLotteryOutcome outcome)
    {
        LotteryStage = 0;
        CurrentLotteryReward = null;
        LastLotteryOutcome = outcome;
        LotteryAwaitingResult = true;
    }

    private static bool IsOwnedDice(PlayerDice dice)
    {
        MagicCircleManager circle = MagicCircleManager.Instance;
        return dice != null && circle != null && circle.allOwnedDice != null
            && circle.allOwnedDice.Contains(dice);
    }

    private static string DiceKey(PlayerDice dice)
    {
        return !string.IsNullOrEmpty(dice.uid) ? dice.uid : dice.GetHashCode().ToString();
    }

    private static bool ContainsSchoolChoice(IReadOnlyList<DiceSpellSO> choices, DiceSpellSO choice)
    {
        foreach (DiceSpellSO candidate in choices)
            if (candidate == choice) return true;
        return false;
    }

    private static bool Fail(string reason, out string message)
    {
        message = reason;
        return false;
    }
}
