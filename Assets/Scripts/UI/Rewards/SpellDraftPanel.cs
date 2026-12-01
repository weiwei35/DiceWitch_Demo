using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

public class SpellDraftPanel : MonoBehaviour
{
    public static SpellDraftPanel Instance;
    [Header("Panel")]
    public GameObject panelRoot;
    public GameObject choicesRoot;
    public GameObject previewRoot;
    [FormerlySerializedAs("diceCarousel")]
    public RewardDiceSelectionPanel diceSelection;
    public RewardPanelAnimator panelAnimator;
    [Header("School displays")]
    public DiceSchoolDisplay previousSchool;
    public DiceSchoolDisplay nextSchool;
    public SpellDraftCard[] choiceCards;
    [Header("Controls")]
    public Button confirmButton;
    public Button backButton;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI remainingText;
    public TextMeshProUGUI previewHint;
    public TextMeshProUGUI instructionText;

    private Action<MagicCircleSlot, DiceAbilitySO> _onConfirmed;
    private DiceAbilitySO _previewSpell;
    private PlayerManager _player;

    private void Awake()
    {
        Instance = this;
        confirmButton.onClick.AddListener(Confirm);
        backButton.onClick.AddListener(BackToChoices);
        panelRoot.SetActive(false);
    }

    public void ShowDraft(Action<MagicCircleSlot, DiceAbilitySO> onConfirmed)
    {
        Hide();
        _onConfirmed = onConfirmed;
        _player = PlayerManager.Instance;
        _player.OnLevelRewardsChanged += RefreshCounters;
        panelRoot.transform.SetAsLastSibling();
        panelRoot.SetActive(true);
        diceSelection.Show(RefreshSelectedDice);
        RefreshCounters();
        panelAnimator.PrepareOpen();
    }

    // Called only once per reward opportunity, never by switching dice or backing out.
    public void ShowChoices(List<DiceAbilitySO> choices)
    {
        _previewSpell = null;
        previewRoot.SetActive(false);
        choicesRoot.SetActive(true);
        for (int i = 0; i < choiceCards.Length; i++)
        {
            bool visible = i < choices.Count;
            choiceCards[i].gameObject.SetActive(visible);
            if (visible) choiceCards[i].Setup(choices[i], Preview);
        }
        if (choices.Count == 0) Debug.LogError("法术库没有可选学派，请配置 DiceSpellSO；待选次数未扣除。", this);
        diceSelection.RefreshSlots();
        RefreshSelectedDice();
        RefreshCounters();
        panelAnimator.RevealChoices();
    }

    public void Hide()
    {
        if (_player != null) _player.OnLevelRewardsChanged -= RefreshCounters;
        _player = null;
        _onConfirmed = null;
        _previewSpell = null;
        panelAnimator.CancelAndRestore();
        diceSelection.Hide();
        panelRoot.SetActive(false);
        TooltipSystem.Instance?.Hide();
    }

    private void OnDestroy()
    {
        if (_player != null) _player.OnLevelRewardsChanged -= RefreshCounters;
        if (Instance == this) Instance = null;
    }

    private void RefreshCounters()
    {
        if (_player == null) return;
        levelText.text = _player.currentLevel.ToString();
        remainingText.text = _player.PendingSpellSelections.ToString();
    }

    private void Preview(DiceAbilitySO spell)
    {
        if (panelAnimator.IsBusy) return;
        _previewSpell = spell;
        choicesRoot.SetActive(false);
        previewRoot.SetActive(true);
        nextSchool.ShowSchool(spell);
        RefreshSelectedDice();
        panelAnimator.ShowComparison();
    }

    private void BackToChoices()
    {
        if (panelAnimator.IsBusy) return;
        _previewSpell = null;
        previewRoot.SetActive(false);
        choicesRoot.SetActive(true);
        panelAnimator.ReturnToChoices();
    }

    private void RefreshSelectedDice()
    {
        MagicCircleSlot slot = diceSelection.SelectedSlot;
        previousSchool.ShowSlot(slot);
        bool valid = slot != null && slot.isUnlocked && slot.currentDice != null;
        confirmButton.interactable = valid && _previewSpell != null;
        instructionText.text = valid ? "选择赋予该骰子新的学派" : "请选择上方需要赋予学派的骰子";
        previewHint.text = valid
            ? $"将赋予点位 {slot.slotID + 1} 的骰子 · 消耗 1 次机会"
            : "请先点击上方骰子，选择赋予目标";
    }

    private void Confirm()
    {
        if (panelAnimator.IsBusy || _previewSpell == null || !confirmButton.interactable) return;
        var spell = _previewSpell;
        _previewSpell = null; // Close the confirmation gate before any callbacks.
        confirmButton.interactable = false;
        _onConfirmed?.Invoke(diceSelection.SelectedSlot, spell);
    }
}
