using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shared presentation for current school, candidates and before/after comparison.
public class DiceSchoolDisplay : MonoBehaviour
{
    public Image iconImage;
    public Image faceImage;
    public Sprite originalDiceIcon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descText;

    public static string SchoolName(DiceAbilitySO ability) => ability != null ? ability.abilityName : "原始以太";
    public static string SchoolDescription(DiceAbilitySO ability) => ability != null ? ability.description : "初始的魔法能量，简单直接。";
    public static Sprite SchoolIcon(DiceAbilitySO ability) => ability != null ? ability.icon : MagicCircleManager.Instance.defaultDiceIcon;

    public void ShowSchool(DiceAbilitySO ability)
    {
        nameText.text = SchoolName(ability);
        descText.text = SchoolDescription(ability);
        SetImage(iconImage, SchoolIcon(ability));
        var spell = ability as DiceSpellSO;
        SetImage(faceImage, spell != null ? spell.rewardDiceIcon : originalDiceIcon);
    }

    public void ShowSlot(MagicCircleSlot slot)
    {
        if (slot != null && slot.isUnlocked && slot.currentDice != null)
        {
            ShowSchool(slot.currentDice.boundAbility);
            return;
        }
        nameText.text = slot == null ? "尚未选择骰子" : !slot.isUnlocked ? "封印" : "空槽位";
        descText.text = "点击上方骰子，选择赋予目标。";
        SetImage(iconImage, null);
        SetImage(faceImage, null);
    }

    private static void SetImage(Image image, Sprite sprite)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.enabled = sprite != null;
    }
}
