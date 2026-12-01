using UnityEngine;

public enum ForgeAffixEffect
{
    FixedSettlement = 0,
    GainOnPhysicalChange = 1
}

/// <summary>
/// 冥想可生成的启迪/词条配置。
/// 词条被刻印到骰子后，增加结算值，不改变法术读取的物理面值。
/// </summary>
[CreateAssetMenu(menuName = "Forge/Affix")]
public class ForgeAffixSO : ScriptableObject
{
    [Header("Basic")]
    public string id;
    public string affixName;
    [InspectorName("品质（1 铜 / 2 银 / 3 金）"), Range(1, 3)] public int tier = 1;
    public Sprite icon;

    [TextArea]
    public string description;

    [TextArea]
    public string lore;
    public string schoolBackground;

    [Header("Effects")]
    [InspectorName("结算规则")] public ForgeAffixEffect effectType = ForgeAffixEffect.FixedSettlement;
    [InspectorName("结算加值")] public int bonus; // 固定结算加值，或每次物理面值变化获得的结算加值

    [Tooltip("为空时所有骰子均可获得，包括普通骰子。配置后仅允许指定法术骰子。")]
    [InspectorName("适用学派（空则不限）")] public DiceSpellType[] allowedSpellTypes = new DiceSpellType[0];

    public bool IsEligibleFor(PlayerDice dice)
    {
        if (dice == null) return false;
        if (allowedSpellTypes == null || allowedSpellTypes.Length == 0) return true;

        DiceSpellSO spell = dice.boundAbility as DiceSpellSO;
        if (spell == null) return false;
        foreach (DiceSpellType allowedType in allowedSpellTypes)
            if (spell.spellType == allowedType) return true;
        return false;
    }

    // ---- 战斗钩子 ----

    /// <summary>
    /// 结果落定后修正结算值。变化次数保存在运行时骰子上，不写入共享配置。
    /// </summary>
    /// <param name="primitiveValue">骰子原始面值。</param>
    /// <param name="sourceDice">触发该词条的物理骰子，可为空。</param>
    /// <returns>修正后的骰子点数。</returns>
    public virtual int OnRollEnd(int primitiveValue, PhysicsDice sourceDice = null)
    {
        int settlementBonus = effectType == ForgeAffixEffect.GainOnPhysicalChange
            ? bonus * (sourceDice != null ? sourceDice.PhysicalValueChangeCount : 0)
            : bonus;
        return primitiveValue + settlementBonus;
    }

    /// <summary>
    /// 计算攻击伤害时提供额外修正入口。
    /// </summary>
    /// <param name="baseDamage">进入词条计算前的基础伤害。</param>
    /// <param name="target">本次攻击的目标。</param>
    /// <param name="sourceDice">触发该词条的物理骰子，可为空。</param>
    /// <returns>修正后的伤害。</returns>
    public virtual int OnCalculateDamage(int baseDamage, BattleTarget target, PhysicsDice sourceDice = null)
    {
        return baseDamage; // 结算值已包含启迪加成，伤害和护甲均使用同一结果，此处不重复叠加
    }

    /// <summary>
    /// 攻击命中并造成最终伤害后触发的后处理钩子。
    /// </summary>
    /// <param name="target">被命中的目标。</param>
    /// <param name="finalDamage">最终造成的伤害。</param>
    /// <param name="sourceDice">触发该词条的物理骰子，可为空。</param>
    public virtual void OnPostHit(BattleTarget target, int finalDamage, PhysicsDice sourceDice = null)
    {
    }
}
