using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance; // 单例方便调用

    public int maxHp = 50;
    public int currentHp;
    public int currentArmor;

    [Header("Level Rewards")]
    public LevelProgressionConfigSO levelProgression;
    [Min(1)] public int currentLevel = 1;
    [SerializeField, Min(0)] private int currentExperience;
    [SerializeField, Min(0)] private int pendingSpellSelections;
    public int CurrentExperience => currentExperience;
    public int ExperienceToNextLevel => levelProgression != null
        ? levelProgression.ExperienceForLevel(currentLevel) : LevelProgressionConfigSO.DefaultExperiencePerLevel;
    public int PendingSpellSelections => pendingSpellSelections;
    public event Action OnLevelRewardsChanged;

    // Kill rewards accumulate immediately; room completion owns opening the UI.
    public void AddExperience(int amount)
    {
        if (amount <= 0) return;
        long experience = (long)currentExperience + amount;
        while (experience >= ExperienceToNextLevel)
        {
            experience -= ExperienceToNextLevel;
            currentLevel++;
            pendingSpellSelections++;
        }
        currentExperience = (int)experience;
        UpdateUI();
        OnLevelRewardsChanged?.Invoke();
    }

    // Direct level grants remain available to room events and development tools.
    public void AddLevels(int count)
    {
        if (count <= 0) return;
        currentLevel += count;
        pendingSpellSelections += count;
        UpdateUI();
        OnLevelRewardsChanged?.Invoke();
    }

    public bool TryConsumeSpellSelection()
    {
        if (pendingSpellSelections <= 0) return false;
        pendingSpellSelections--;
        OnLevelRewardsChanged?.Invoke();
        return true;
    }

    [Header("Player Info UI")]
    [Min(1)] public int armorBarMaxValue = 20;
    public TMP_Text levelText;
    public bool hasBlockNextDamageShield = false; // 无敌护盾
    public int nextBattleArmorBonus = 0;          // 下场战斗额外护甲
    public int nextBattleDamageBonus = 0;         // 下场战斗额外伤害
    public int nextBattleFixedDiceValue = 0;      // 下场战斗必定掷出的点数
    
    public TMP_Text hpText; 
    public TMP_Text armorText;
    public Image levelFillImage;
    public Image hpFillImage;
    public Image armorFillImage;

    [Header("Map Player Info UI")]
    public TMP_Text mapLevelText;
    public TMP_Text mapHpText;
    public TMP_Text mapMaxHpText;
    public TMP_Text mapArmorText;

    void Awake()
    {
        Instance = this;
        currentHp = maxHp;
        // The start screen can hide the battle object before its Start runs.
        UpdateUI();
    }

    // 受伤逻辑：先扣护甲，再扣血
    public void TakeDamage(int dmg)
    {
        if (dmg <= 0) return; // 防止 0 伤害消耗护盾

        // 【新增】无敌护盾拦截
        if (hasBlockNextDamageShield)
        {
            Debug.Log("<color=cyan>【无敌护盾】成功抵消了本次受到的伤害！盾碎了！</color>");
            hasBlockNextDamageShield = false;
            UpdateUI(); // 刷新护盾消失的UI
            return;
        }

        int damageToHp = dmg;
        
        if (currentArmor > 0)
        {
            if (currentArmor >= dmg)
            {
                currentArmor -= dmg;
                damageToHp = 0;
            }
            else
            {
                damageToHp = dmg - currentArmor;
                currentArmor = 0;
            }
        }

        currentHp -= damageToHp;
        Debug.Log($"玩家受到 {dmg} 点伤害 (护甲抵挡后实际扣血: {damageToHp})");
        
        // 简单的屏幕震动反馈（可选）
        transform.DOShakePosition(0.5f, 100f);

        UpdateUI();
    }

    public IEnumerator AttackAnim()
    {
        // 播放攻击动画（这里用简单的位移模拟）
        Vector3 originalPos = transform.position;
        Vector3 targetPos = transform.position + Vector3.forward * 1.1f; // 往前冲一点

        // 冲出去
        float t = 0;
        while(t < 0.1f) { transform.position = Vector3.Lerp(originalPos, targetPos, t/0.1f); t+=Time.deltaTime; yield return null; }

        // 回来
        t = 0;
        while(t < 0.2f) { transform.position = Vector3.Lerp(targetPos, originalPos, t/0.2f); t+=Time.deltaTime; yield return null; }
    }

    public void AddArmor(int amount)
    {
        if (amount <= 0) return; // 防呆

        currentArmor += amount;
        UpdateUI();

        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.TriggerPlayerGainArmor(amount);
        }
    }

    public void ResetArmor()
    {
        currentArmor = 0;
        UpdateUI();
    }

    public void UpdateUI()
    {
        if (levelText) levelText.text = Mathf.Max(1, currentLevel).ToString();
        if (hpText) hpText.text = $"{currentHp}/{maxHp}";
        if (armorText) armorText.text = currentArmor.ToString();

        if (mapLevelText) mapLevelText.text = Mathf.Max(1, currentLevel).ToString();
        if (mapHpText) mapHpText.text = currentHp.ToString();
        if (mapMaxHpText) mapMaxHpText.text = maxHp.ToString();
        if (mapArmorText) mapArmorText.text = currentArmor.ToString();

        if (levelFillImage) levelFillImage.fillAmount = Mathf.Clamp01((float)currentExperience / ExperienceToNextLevel);
        if (hpFillImage)
            hpFillImage.fillAmount = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
        if (armorFillImage)
            armorFillImage.fillAmount = Mathf.Clamp01((float)currentArmor / Mathf.Max(1, armorBarMaxValue));
    }

    public void Heal(int healAmount)
    {
        currentHp += healAmount;
        if(currentHp > maxHp) currentHp = maxHp;
        UpdateUI();
    }
}
