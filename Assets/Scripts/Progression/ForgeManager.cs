using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 冥想/锻造系统的业务管理器。
/// 负责材料库存、三轮冥想会话、品质抽取、启迪记录与词条刻印。
/// </summary>
public class ForgeManager : MonoBehaviour
{
    public static ForgeManager Instance;

    [Header("Affix Library")]
    public List<ForgeAffixSO> allAffixes = new List<ForgeAffixSO>();

    [Header("Quality Weights")]
    public ForgeQualityWeightsConfigSO qualityWeightsConfig;

    [Header("Resource Library")]
    public List<ForgeResourceSO> allResources = new List<ForgeResourceSO>();
    public List<ResourceInventoryEntry> initialInventory = new List<ResourceInventoryEntry>();

    private Dictionary<ForgeResourceSO, int> _inventory = new Dictionary<ForgeResourceSO, int>();

    public IReadOnlyDictionary<ForgeResourceSO, int> Inventory => _inventory;

    public ForgeSession CurrentSession { get; private set; }
    public bool CanForgeMore => CurrentSession != null && CanGenerateFor(CurrentSession.targetDice);

    /// <summary>外部换学派/重置槽位时丢弃没有消耗材料的空会话，避免沿用旧候选池。</summary>
    public void DiscardEmptySessionForDice(PlayerDice dice)
    {
        if (CurrentSession != null && CurrentSession.targetDice == dice && CurrentSession.ForgeCount == 0)
            CurrentSession = null;
    }

    /// <summary>
    /// 初始化单例和 Inspector 配置的初始材料库存。
    /// </summary>
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            foreach (var entry in initialInventory)
                if (entry.resource != null && entry.count > 0)
                    _inventory[entry.resource] = entry.count;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // =========================================================
    // 库存接口
    // =========================================================

    /// <summary>
    /// 获得材料，通常由地图奖励、事件或战斗奖励调用。
    /// </summary>
    /// <param name="res">要获得的材料配置。</param>
    /// <param name="amount">获得数量。</param>
    public void GainResource(ForgeResourceSO res, int amount)
    {
        if (res == null || amount <= 0) return;
        if (!_inventory.ContainsKey(res)) _inventory[res] = 0;
        _inventory[res] += amount;
        Debug.Log($"<color=#88FF88>获得材料: {res.resourceName} x{amount} (当前: {_inventory[res]})</color>");
    }

    /// <summary>
    /// 查询某种材料当前库存数量。
    /// </summary>
    /// <param name="res">要查询的材料配置。</param>
    /// <returns>当前库存数量；材料为空或未拥有时返回 0。</returns>
    public int GetResourceCount(ForgeResourceSO res)
    {
        if (res == null) return 0;
        return _inventory.TryGetValue(res, out int count) ? count : 0;
    }

    /// <summary>
    /// 尝试从库存中扣除指定数量的材料。
    /// </summary>
    /// <param name="res">要扣除的材料配置。</param>
    /// <param name="amount">扣除数量。</param>
    /// <returns>扣除成功返回 true；库存不足或参数无效时返回 false。</returns>
    public bool TryConsumeResource(ForgeResourceSO res, int amount = 1)
    {
        if (res == null || amount <= 0) return false;
        if (!_inventory.TryGetValue(res, out int count) || count < amount) return false;
        _inventory[res] = count - amount;
        return true;
    }

    /// <summary>
    /// 将材料返还到库存。
    /// </summary>
    /// <param name="res">要返还的材料配置。</param>
    /// <param name="amount">返还数量。</param>
    public void RefundResource(ForgeResourceSO res, int amount = 1)
    {
        if (res == null || amount <= 0) return;
        if (!_inventory.ContainsKey(res)) _inventory[res] = 0;
        _inventory[res] += amount;
    }

    // =========================================================
    // 冥想会话
    // =========================================================

    /// <summary>
    /// 为目标骰子的第一空槽开启一轮。已有启迪的会话必须先刻印，不能被替换。
    /// </summary>
    public void StartForgeSession(PlayerDice dice)
    {
        if (dice == null) return;
        if (CurrentSession != null && CurrentSession.targetDice == dice) return;
        if (HasPendingInspirations())
        {
            Debug.LogWarning("请先刻印当前轮次的启迪，再切换骰子。");
            return;
        }

        int roundIndex = GetNextRoundIndex(dice);
        if (roundIndex < 0) return;

        List<ForgeQualityPool> pools = BuildQualityPools(dice, roundIndex);
        if (pools.Count == 0)
        {
            Debug.LogWarning("当前骰子没有可抽取的启迪，请检查词条池与品质权重配置。");
            return;
        }

        ForgeSession session = new ForgeSession
        {
            targetDice = dice,
            currentTier = roundIndex
        };
        session.qualityPools.AddRange(pools);
        CurrentSession = session;
        Debug.Log($"<color=cyan>开始冥想: {dice.diceName} — 第 {roundIndex + 1} 轮</color>");
    }

    /// <summary>
    /// 判断目标骰子现在能否启迪。材料暂存状态由材料面板负责。
    /// </summary>
    public bool CanGenerateFor(PlayerDice dice)
    {
        int roundIndex = GetNextRoundIndex(dice);
        if (roundIndex < 0) return false;

        if (CurrentSession != null && CurrentSession.targetDice == dice)
            return CurrentSession.currentTier == roundIndex
                && CurrentSession.CanForgeMore
                && CurrentSession.qualityPools.Count > 0;

        return !HasPendingInspirations() && BuildQualityPools(dice, roundIndex).Count > 0;
    }

    /// <summary>
    /// 返回所有实际可抽结果与概率。当前轮次使用固定快照，未开始时使用对应轮次配置。
    /// </summary>
    public List<ForgeOutcome> GetPossibleOutcomes(PlayerDice dice)
    {
        int roundIndex = GetNextRoundIndex(dice);
        if (roundIndex < 0) return new List<ForgeOutcome>();

        List<ForgeQualityPool> pools = CurrentSession != null
            && CurrentSession.targetDice == dice
            && CurrentSession.currentTier == roundIndex
                ? CurrentSession.qualityPools
                : BuildQualityPools(dice, roundIndex);

        double totalWeight = GetTotalWeight(pools);
        List<ForgeOutcome> outcomes = new List<ForgeOutcome>();
        if (totalWeight <= 0d) return outcomes;

        foreach (ForgeQualityPool pool in pools)
        {
            float probability = (float)(pool.weight / totalWeight / pool.affixes.Count);
            foreach (ForgeAffixSO affix in pool.affixes)
                outcomes.Add(new ForgeOutcome { affix = affix, probability = probability });
        }
        return outcomes;
    }

    /// <summary>
    /// 以恰好三份已暂存材料生成一个启迪；失败不锁定骰子，也不记录材料投入。
    /// </summary>
    public ForgeInspiration MeditateWithResources(PlayerDice dice, List<ForgeResourceSO> resources, int optionIndex = -1)
    {
        if (dice == null || resources == null || resources.Count != 3)
        {
            Debug.LogWarning("启迪需要选择目标骰子，并放满 3 个材料槽。");
            return null;
        }
        foreach (ForgeResourceSO resource in resources)
            if (resource == null) return null;

        if (!CanGenerateFor(dice)) return null;
        if (CurrentSession == null || CurrentSession.targetDice != dice)
            StartForgeSession(dice);

        ForgeSession session = CurrentSession;
        if (session == null || session.targetDice != dice || !session.CanForgeMore) return null;

        ForgeAffixSO affix = GenerateAffix(session.qualityPools);
        if (affix == null) return null;

        ForgeInspiration inspiration = new ForgeInspiration
        {
            affix = affix,
            optionIndex = optionIndex,
            slotIndex = session.currentTier
        };
        if (dice.forgeInspirations == null)
            dice.forgeInspirations = new List<ForgeInspiration>();
        dice.forgeInspirations.Add(inspiration);
        session.generatedInspirations.Add(inspiration);
        session.generatedOptions.Add(affix);
        session.investedResources.AddRange(resources);
        session.diceLocked = true;

        Debug.Log($"<color=yellow>启迪完成: {affix.affixName} — 第 {session.currentTier + 1} 轮，{session.ForgeCount}/3 次</color>");
        return inspiration;
    }

    /// <summary>
    /// 仅允许刻印当前骰子、当前轮次实际生成且尚未刻印的启迪。
    /// </summary>
    public void CommitAffix(ForgeInspiration inspiration)
    {
        ForgeSession session = CurrentSession;
        if (session == null || inspiration == null || inspiration.affix == null || inspiration.isCommitted)
            return;

        PlayerDice dice = session.targetDice;
        int roundIndex = session.currentTier;
        if (GetNextRoundIndex(dice) != roundIndex
            || inspiration.slotIndex != roundIndex
            || !session.generatedInspirations.Contains(inspiration)
            || dice.forgeInspirations == null
            || !dice.forgeInspirations.Contains(inspiration))
            return;

        ForgeSlot slot = dice.forgeSlots[roundIndex];
        slot.affix = inspiration.affix;
        slot.isForged = true;
        slot.tier = roundIndex + 1;
        slot.optionIndex = inspiration.optionIndex;
        inspiration.isCommitted = true;
        CurrentSession = null;

        Debug.Log($"<color=green>冥想完成！{dice.diceName} 第 {roundIndex + 1} 轮刻印: {inspiration.affix.affixName}</color>");
    }

    public List<ForgeAffixSO> GetCurrentOptions()
    {
        return CurrentSession != null
            ? new List<ForgeAffixSO>(CurrentSession.generatedOptions)
            : new List<ForgeAffixSO>();
    }

    public List<ForgeInspiration> GetCurrentInspirations()
    {
        return CurrentSession != null
            ? new List<ForgeInspiration>(CurrentSession.generatedInspirations)
            : new List<ForgeInspiration>();
    }

    private bool HasPendingInspirations()
    {
        return CurrentSession != null && CurrentSession.ForgeCount > 0;
    }

    private static int GetNextRoundIndex(PlayerDice dice)
    {
        if (dice == null || dice.forgeSlots == null || dice.forgeSlots.Count < 3) return -1;
        for (int i = 0; i < 3; i++)
            if (dice.forgeSlots[i] == null) return -1;
        for (int i = 0; i < 3; i++)
            if (!dice.forgeSlots[i].isForged) return i;
        return -1;
    }

    // =========================================================
    // 品质抽取：先抽品质，再在该品质的适用词条中等概率抽取
    // =========================================================

    private List<ForgeQualityPool> BuildQualityPools(PlayerDice dice, int roundIndex)
    {
        ForgeQualityWeights weights = qualityWeightsConfig != null
            ? qualityWeightsConfig.GetWeightsForRound(roundIndex)
            : ForgeQualityWeights.Default;
        List<ForgeQualityPool> pools = new List<ForgeQualityPool>();
        if (allAffixes == null) return pools;

        for (int quality = 1; quality <= 3; quality++)
        {
            float weight = weights.GetWeight(quality);
            if (weight <= 0f) continue;

            List<ForgeAffixSO> affixes = new List<ForgeAffixSO>();
            foreach (ForgeAffixSO affix in allAffixes)
                if (affix != null && affix.tier == quality && affix.IsEligibleFor(dice) && !affixes.Contains(affix))
                    affixes.Add(affix);

            if (affixes.Count > 0)
                pools.Add(new ForgeQualityPool(weight, affixes));
        }
        return pools;
    }

    private static double GetTotalWeight(List<ForgeQualityPool> pools)
    {
        double totalWeight = 0d;
        foreach (ForgeQualityPool pool in pools)
            totalWeight += pool.weight;
        return totalWeight;
    }

    private static ForgeAffixSO GenerateAffix(List<ForgeQualityPool> pools)
    {
        double totalWeight = GetTotalWeight(pools);
        if (totalWeight <= 0d || pools.Count == 0) return null;

        double roll = Random.value * totalWeight;
        double cumulative = 0d;
        ForgeQualityPool chosenPool = pools[pools.Count - 1];
        foreach (ForgeQualityPool pool in pools)
        {
            cumulative += pool.weight;
            if (roll < cumulative)
            {
                chosenPool = pool;
                break;
            }
        }
        return chosenPool.affixes[Random.Range(0, chosenPool.affixes.Count)];
    }
}
