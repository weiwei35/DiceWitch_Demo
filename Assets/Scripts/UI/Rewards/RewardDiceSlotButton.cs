using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RewardDiceSlotButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image backgroundImage;
    public Sprite unlockedSprite;
    public Sprite lockedSprite;
    public Image glowImage;
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public Button button;

    public MagicCircleSlot Slot { get; private set; }
    private bool _selected;
    private bool _hovered;
    private bool Available => Slot != null && Slot.isUnlocked && Slot.currentDice != null;

    public void Setup(MagicCircleSlot slot, Action onSelected)
    {
        ClearHover();
        Slot = slot;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => { if (Available) onSelected?.Invoke(); });
    }

    public void Refresh(bool selected)
    {
        _selected = selected && Available;
        button.interactable = Available;
        backgroundImage.sprite = Slot != null && Slot.isUnlocked ? unlockedSprite : lockedSprite;
        nameText.gameObject.SetActive(Slot != null && Slot.isUnlocked);
        nameText.text = Available ? DiceSchoolDisplay.SchoolName(Slot.currentDice.boundAbility) : "空槽位";
        iconImage.sprite = Available ? DiceSchoolDisplay.SchoolIcon(Slot.currentDice.boundAbility) : null;
        iconImage.enabled = iconImage.sprite != null;
        RefreshGlow();
        if (_hovered && Available) ShowTooltip();
    }

    private void RefreshGlow() { glowImage.enabled = Available && (_selected || _hovered); }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Available || !button.IsInteractable()) return;
        _hovered = true;
        RefreshGlow();
        ShowTooltip();
    }

    private void ShowTooltip()
    {
        if (TooltipSystem.Instance == null) return;
        var dice = Slot.currentDice;
        var text = new StringBuilder(DiceSchoolDisplay.SchoolDescription(dice.boundAbility));
        foreach (var forge in dice.forgeSlots)
            if (forge != null && forge.isForged && forge.affix != null)
                text.Append($"\n\n<color=#FFBB77>{forge.affix.affixName}</color>\n{forge.affix.description}");
        TooltipSystem.Instance.Show(text.ToString(), DiceSchoolDisplay.SchoolName(dice.boundAbility));
    }

    public void ClearHover()
    {
        if (_hovered) TooltipSystem.Instance?.Hide();
        _hovered = false;
        RefreshGlow();
    }

    public void OnPointerExit(PointerEventData eventData) { ClearHover(); }
    private void OnDisable() { ClearHover(); }
}
