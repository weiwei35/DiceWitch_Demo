using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 按法阵顺序显示七个固定骰子槽。选择以骰子实例为单位，已完成冥想的骰子仍可查看。
/// </summary>
public class ForgeDiceSelectionPanel : MonoBehaviour
{
    private const int DiceSlotCount = 7;

    [Header("Fixed Dice Slots")]
    public ForgeDiceListSlot[] slots = new ForgeDiceListSlot[DiceSlotCount];

    [Header("Preview")]
    public Image spellIconImage;

    [SerializeField] private float iconBreathScale = 1.04f;
    [SerializeField] private float iconBreathDuration = 1.8f;
    [SerializeField] private float diceSwitchDuration = 0.22f;

    private readonly PlayerDice[] _slotDice = new PlayerDice[DiceSlotCount];
    private Func<bool> _canSwitch;
    private Action<PlayerDice> _onSelectedDiceChanged;
    private PlayerDice _selectedDice;
    private int _selectedDiceIndex = -1;
    private bool _navigationInteractable = true;

    public PlayerDice SelectedDice => _selectedDice;
    public int SelectedDiceIndex => _selectedDiceIndex;
    public Image SpellIconImage => spellIconImage;
    public Image CurrentDiceIcon => spellIconImage;
    public int AvailableDiceCount { get; private set; }

    public void Initialize(Func<bool> canSwitch, Action<PlayerDice> onSelectedDiceChanged)
    {
        _canSwitch = canSwitch;
        _onSelectedDiceChanged = onSelectedDiceChanged;
        for (int i = 0; i < slots.Length && i < DiceSlotCount; i++)
        {
            int index = i;
            if (slots[i] != null)
                slots[i].Initialize(() => OnSlotClicked(index));
        }
    }

    public void RefreshDiceList()
    {
        MagicCircleManager manager = MagicCircleManager.Instance;
        AvailableDiceCount = 0;
        for (int i = 0; i < DiceSlotCount; i++)
        {
            MagicCircleSlot slot = manager != null && manager.magicSlots != null && i < manager.magicSlots.Count
                ? manager.magicSlots[i]
                : null;
            _slotDice[i] = slot != null && slot.isUnlocked ? slot.currentDice : null;
            if (_slotDice[i] != null) AvailableDiceCount++;
        }

        // 槽位内容变化时不自动选中另一颗骰子。
        if (_selectedDiceIndex >= 0 && _slotDice[_selectedDiceIndex] != _selectedDice)
        {
            SelectByIndex(-1);
            return;
        }

        RefreshSlots();
        UpdatePreview();
    }

    /// <summary>由流程控制器指定固定槽位；-1 清空选择。</summary>
    public void SelectByIndex(int index)
    {
        _selectedDiceIndex = index >= 0 && index < DiceSlotCount && _slotDice[index] != null ? index : -1;
        _selectedDice = _selectedDiceIndex >= 0 ? _slotDice[_selectedDiceIndex] : null;
        TooltipSystem.Instance?.Hide();
        RefreshSlots();
        UpdatePreview();
        if (_selectedDice != null)
            ForgeUIEffects.PlayIconSwitch(spellIconImage, diceSwitchDuration, StartBreath);
        else
            StopBreath();
        _onSelectedDiceChanged?.Invoke(_selectedDice);
    }

    /// <summary>进入冥想时选中按槽位顺序排列的第一颗实际拥有的骰子。</summary>
    public void SelectFirstAvailableDice()
    {
        SelectByIndex(Array.FindIndex(_slotDice, dice => dice != null));
    }

    public void SelectDice(PlayerDice dice)
    {
        SelectByIndex(dice != null ? Array.IndexOf(_slotDice, dice) : -1);
    }

    public void StartBreath()
    {
        if (_selectedDice != null)
            ForgeUIEffects.StartBreath(spellIconImage, iconBreathScale, iconBreathDuration);
    }

    public void StopBreath()
    {
        ForgeUIEffects.StopIconTween(spellIconImage);
    }

    public void SetNavigationInteractable(bool interactable)
    {
        _navigationInteractable = interactable;
        RefreshSlots();
    }

    private void OnDisable()
    {
        StopBreath();
    }

    private void OnSlotClicked(int index)
    {
        if (!_navigationInteractable || _slotDice[index] == null || index == _selectedDiceIndex) return;
        if (_canSwitch != null && !_canSwitch())
        {
            TooltipSystem.Instance?.Show("请先刻印当前轮次的启迪，再切换骰子。", "暂时无法切换");
            return;
        }
        SelectByIndex(index);
    }

    private void RefreshSlots()
    {
        Sprite defaultIcon = MagicCircleManager.Instance != null ? MagicCircleManager.Instance.defaultDiceIcon : null;
        for (int i = 0; i < slots.Length && i < DiceSlotCount; i++)
            if (slots[i] != null)
                slots[i].Refresh(_slotDice[i], defaultIcon, i == _selectedDiceIndex, _navigationInteractable);
    }

    private void UpdatePreview()
    {
        if (spellIconImage == null) return;
        Sprite sprite = _selectedDice != null
            ? _selectedDice.icon != null ? _selectedDice.icon : _selectedDice.boundAbility?.icon
            : null;
        if (_selectedDice != null && sprite == null && MagicCircleManager.Instance != null)
            sprite = MagicCircleManager.Instance.defaultDiceIcon;

        spellIconImage.sprite = sprite;
        spellIconImage.enabled = sprite != null;
        ForgeDiceTooltipTarget tooltip = spellIconImage.GetComponent<ForgeDiceTooltipTarget>();
        if (tooltip != null) tooltip.Setup(_selectedDice);
    }
}
