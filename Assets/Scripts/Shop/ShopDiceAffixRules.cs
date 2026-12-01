using System.Collections.Generic;

/// <summary>学派变化和启迪重置共用的槽位清理规则。</summary>
public static class ShopDiceAffixRules
{
    public static bool CanChangeSchool(PlayerDice dice)
    {
        if (dice == null) return false;
        ForgeSession session = ForgeManager.Instance != null ? ForgeManager.Instance.CurrentSession : null;
        return session == null || session.targetDice != dice || session.ForgeCount == 0;
    }

    public static int RemoveIncompatible(PlayerDice dice)
    {
        if (dice == null || dice.forgeSlots == null) return 0;
        if (!CanChangeSchool(dice)) return 0;
        ForgeManager.Instance?.DiscardEmptySessionForDice(dice);

        int removed = 0;
        for (int i = 0; i < dice.forgeSlots.Count; i++)
        {
            ForgeSlot slot = dice.forgeSlots[i];
            if (slot == null || !slot.isForged || slot.affix == null || slot.affix.IsEligibleFor(dice)) continue;
            ClearSlot(dice, i);
            removed++;
        }
        return removed;
    }

    public static bool ClearSlot(PlayerDice dice, int slotIndex)
    {
        if (dice == null || dice.forgeSlots == null || slotIndex < 0 || slotIndex >= dice.forgeSlots.Count)
            return false;
        ForgeSlot slot = dice.forgeSlots[slotIndex];
        if (slot == null) return false;

        slot.affix = null;
        slot.isForged = false;
        slot.optionIndex = -1;
        slot.tier = slotIndex + 1;
        if (dice.forgeInspirations != null)
            dice.forgeInspirations.RemoveAll(inspiration => inspiration == null || inspiration.slotIndex == slotIndex);
        return true;
    }
}
