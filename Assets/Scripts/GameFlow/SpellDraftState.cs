using System;
using System.Collections.Generic;
using UnityEngine;

// One state owns the entire mandatory reward batch, including preview and target selection.
public class SpellDraftState : IGameState
{
    private Action _onComplete;
    private List<DiceAbilitySO> _choices;
    private bool _applying;
    private bool _finished;

    public SpellDraftState(Action onComplete) { _onComplete = onComplete; }

    public void Enter()
    {
        GameFlowController.MapPanel?.SetActive(false);
        GameFlowController.RoomUIRoot?.SetActive(true);
        GameFlowController.SetBattleUIVisible(false);
        SpellDraftPanel.Instance.ShowDraft(OnConfirmed);
        ShowNextChoice();
    }

    public void Exit() { SpellDraftPanel.Instance?.Hide(); }
    public void OnSlotClicked(MagicCircleSlot slotData, Vector3 uiPos) { }

    private void ShowNextChoice()
    {
        if (PlayerManager.Instance.PendingSpellSelections <= 0)
        {
            _finished = true;
            Action continuation = _onComplete;
            _onComplete = null;
            continuation?.Invoke();
            return;
        }

        _choices = MagicCircleManager.Instance.GetRandomAbilities(3);
        SpellDraftPanel.Instance.ShowChoices(_choices);
    }

    private void OnConfirmed(MagicCircleSlot slot, DiceAbilitySO spell)
    {
        if (_applying || _finished || PlayerManager.Instance.PendingSpellSelections <= 0
            || _choices == null || !_choices.Contains(spell)
            || slot == null || !slot.isUnlocked || slot.currentDice == null
            || !MagicCircleManager.Instance.magicSlots.Contains(slot)) return;

        if (!ShopDiceAffixRules.CanChangeSchool(slot.currentDice))
        {
            Debug.LogWarning("这颗骰子有尚未完成的冥想，请先完成冥想再更换学派。");
            return;
        }

        _applying = true;
        // Keep the die and compatible meditation rounds; the new school reopens any incompatible rounds.
        MagicCircleManager.Instance.ImprintAbilityToDice(slot.currentDice, spell);
        ShopDiceAffixRules.RemoveIncompatible(slot.currentDice);
        PlayerManager.Instance.TryConsumeSpellSelection();
        MagicCircleDisplay.Instance?.RefreshAll();
        ShowNextChoice();
        _applying = false;
    }
}
