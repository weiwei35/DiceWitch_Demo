using System;
using UnityEngine;

// Positions are authored directly in the prefab, in magic-slot order.
public class RewardDiceSelectionPanel : MonoBehaviour
{
    public RewardDiceSlotButton[] slots;

    private Action _onSelectionChanged;
    private int _selectedIndex = -1;
    public MagicCircleSlot SelectedSlot => _selectedIndex >= 0 && _selectedIndex < slots.Length
        ? slots[_selectedIndex].Slot : null;

    public void Show(Action onSelectionChanged)
    {
        Hide();
        _onSelectionChanged = onSelectionChanged;
        var data = MagicCircleManager.Instance.magicSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].Setup(i < data.Count ? data[i] : null, () => Select(index));
        }
        RefreshSlots();
        _onSelectionChanged?.Invoke();
    }

    public void RefreshSlots()
    {
        for (int i = 0; i < slots.Length; i++) slots[i].Refresh(i == _selectedIndex);
    }

    public void Hide()
    {
        _selectedIndex = -1;
        _onSelectionChanged = null;
        foreach (var slot in slots)
        {
            slot.ClearHover();
            slot.Refresh(false);
        }
    }

    private void OnDisable() { Hide(); }

    private void Select(int index)
    {
        if (!slots[index].button.IsInteractable()) return;
        var slot = slots[index].Slot;
        if (slot == null || !slot.isUnlocked || slot.currentDice == null || index == _selectedIndex) return;
        _selectedIndex = index;
        RefreshSlots();
        _onSelectionChanged?.Invoke();
    }
}
