using System.Collections.Generic;

/// <summary>
/// 材料展示分类；当前任意三份材料均可启迪，不影响品质或词条概率。
/// </summary>
public enum ForgeResourceType
{
    Blank,
    Fire,
    Ice,
    Poison,
    Special
}

/// <summary>
/// 记录一次启迪生成的节点及其所属轮次；只有当前会话生成的节点可以刻印。
/// </summary>
[System.Serializable]
public class ForgeInspiration
{
    public ForgeAffixSO affix;
    public int optionIndex = -1;
    public bool isCommitted;
    public int slotIndex = -1;
}

/// <summary>
/// 骰子上最终刻印的词条。三个槽位对应三轮冥想，与词条的铜银金品质无关。
/// </summary>
[System.Serializable]
public class ForgeSlot
{
    public int tier; // 轮次 1-3，保留序列化字段名
    public ForgeAffixSO affix;
    public bool isForged;
    public int optionIndex = -1;
}

/// <summary>
/// 一个可抽取词条及其最终概率；供卷轴预览使用。
/// </summary>
public struct ForgeOutcome
{
    public ForgeAffixSO affix;
    public float probability;
}

/// <summary>
/// 一轮正在进行的冥想。首次启迪后锁定骰子，最多生成三个节点，再选择一个刻印。
/// </summary>
public class ForgeSession
{
    public PlayerDice targetDice;
    public int currentTier; // 0-based 轮次，不是词条品质
    public List<ForgeResourceSO> investedResources = new List<ForgeResourceSO>();
    public List<ForgeAffixSO> generatedOptions = new List<ForgeAffixSO>();
    public List<ForgeInspiration> generatedInspirations = new List<ForgeInspiration>();
    public bool diceLocked;

    internal readonly List<ForgeQualityPool> qualityPools = new List<ForgeQualityPool>();

    public bool CanForgeMore => ForgeCount < 3;
    public int ForgeCount => generatedInspirations.Count;
}

/// <summary>
/// 会话开始时固定的品质权重和候选池，预览与抽取共用这份快照。
/// </summary>
internal sealed class ForgeQualityPool
{
    internal readonly float weight;
    internal readonly List<ForgeAffixSO> affixes;

    internal ForgeQualityPool(float weight, List<ForgeAffixSO> affixes)
    {
        this.weight = weight;
        this.affixes = affixes;
    }
}

/// <summary>
/// Inspector 中配置初始材料库存的键值结构。
/// </summary>
[System.Serializable]
public struct ResourceInventoryEntry
{
    public ForgeResourceSO resource;
    public int count;
}
