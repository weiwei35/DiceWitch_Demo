using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>一个预制体中固定摆放的法阵骰子槽，只更新显示与点击回调。</summary>
public class ForgeDiceListSlot : MonoBehaviour
{
    public Button button;
    public Image iconImage;
    public Image backgroundImage;
    public Image selectionImage;
    public Sprite occupiedSprite;
    public Sprite emptySprite;
    public GameObject completedIndicator;

    private Action _onClicked;

    public void Initialize(Action onClicked)
    {
        _onClicked = onClicked;
        if (button == null) return;
        button.onClick.RemoveListener(OnClicked);
        button.onClick.AddListener(OnClicked);
    }

    public void Refresh(PlayerDice dice, Sprite defaultIcon, bool selected, bool interactable)
    {
        bool occupied = dice != null;
        Sprite icon = occupied ? dice.icon != null ? dice.icon : dice.boundAbility?.icon : null;
        if (occupied && icon == null) icon = defaultIcon;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = occupied && icon != null;
        }
        if (backgroundImage != null)
            backgroundImage.sprite = occupied ? occupiedSprite : emptySprite;
        if (selectionImage != null)
            selectionImage.enabled = occupied && selected;
        if (button != null)
            button.interactable = occupied && interactable;
        if (completedIndicator != null)
            completedIndicator.SetActive(IsFullyForged(dice));

        ForgeDiceTooltipTarget tooltip = GetComponent<ForgeDiceTooltipTarget>();
        if (tooltip != null) tooltip.Setup(dice);
    }

    private void OnClicked()
    {
        _onClicked?.Invoke();
    }

    private static bool IsFullyForged(PlayerDice dice)
    {
        if (dice?.forgeSlots == null || dice.forgeSlots.Count < 3) return false;
        for (int i = 0; i < 3; i++)
            if (dice.forgeSlots[i] == null || !dice.forgeSlots[i].isForged) return false;
        return true;
    }
}
