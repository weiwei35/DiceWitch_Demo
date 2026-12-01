using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>协调选骰、投入材料、生成启迪、选择并确认冥想；资源与抽取由业务模块管理。</summary>
public class ForgeUIManager : MonoBehaviour
{
    public static ForgeUIManager Instance;
    [Header("Panel")]
    public GameObject panelRoot;
    public Button closeButton;
    [Header("Modules")]
    public ForgeDiceSelectionPanel diceSelection;
    public ForgeMaterialInputPanel materialInput;
    public ForgeInspirationPanel inspirationPanel;
    public ForgePanelMotion scrollMotion;
    public GameObject selectedSpellRoot;
    [Header("Actions")]
    public Button enlightenButton;
    public Button confirmButton;
    public Sprite enlightenEnabledSprite, enlightenDisabledSprite;
    public Sprite confirmEnabledSprite, confirmDisabledSprite;
    public TextMeshProUGUI stepText, statusText, remainingText;
    public ForgePossibleResultsTooltip previewTooltip;

    private Action _onComplete;
    private PlayerDice _selectedDice;
    private ForgeInspiration _selectedInspiration;
    private bool _busy;
    private Coroutine _commitFeedback;
    private bool IsOpen => panelRoot != null && panelRoot.activeInHierarchy;
    private ForgeManager Manager => ForgeManager.Instance;

    private void Awake() { Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void ShowForge(Action onComplete)
    {
        _onComplete = onComplete;
        Bind(closeButton, OnCloseClicked);
        Bind(enlightenButton, OnEnlightenClicked);
        Bind(confirmButton, OnConfirmClicked);
        diceSelection.Initialize(CanSwitchDice, OnSelectedDiceChanged);
        materialInput.Initialize(CanEditMaterials, UpdateUI);
        panelRoot.SetActive(true);
        _busy = false;
        materialInput.ResetPanel();
        diceSelection.RefreshDiceList();
        // 外部状态中断后仍恢复未完成的会话，不丢弃已经消耗材料生成的节点。
        if (HasPendingOptions()) diceSelection.SelectDice(Manager.CurrentSession.targetDice);
        else diceSelection.SelectFirstAvailableDice();
        WeakGuideService.Instance?.ActivateScreen(this);
        UpdateUI();
    }

    public void Hide()
    {
        if (_commitFeedback != null) StopCoroutine(_commitFeedback);
        _commitFeedback = null;
        _busy = false;
        materialInput?.RefundAllSlots();
        diceSelection?.StopBreath();
        inspirationPanel?.Clear();
        scrollMotion?.Hide();
        WeakGuideService.Instance?.DeactivateScreen(this);
        TooltipSystem.Instance?.Hide();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void OnCloseClicked()
    {
        if (!IsOpen || _busy) return;
        if (HasPendingOptions())
        {
            TooltipSystem.Instance?.Show("请先选择一个启迪并完成冥想", "暂时无法退出");
            return;
        }
        Action continuation = _onComplete;
        _onComplete = null;
        Hide();
        continuation?.Invoke();
    }

    private static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private bool CanSwitchDice() => IsOpen && !_busy && !HasPendingOptions();
    private bool CanEditMaterials() => IsOpen && !_busy && _selectedDice != null
        && Manager != null && Manager.CanGenerateFor(_selectedDice);

    private void OnSelectedDiceChanged(PlayerDice dice)
    {
        materialInput.ClearForDiceSwitch();
        _selectedDice = dice;
        _selectedInspiration = null;
        selectedSpellRoot.SetActive(dice != null);
        if (dice == null) scrollMotion.Hide();
        else scrollMotion.Show();
        inspirationPanel.Refresh(dice, null, IsCurrentInspiration);
        inspirationPanel.Select(null);
        UpdateUI();
    }

    public void OnEnlightenClicked()
    {
        if (!CanEditMaterials() || !materialInput.AllSlotsFilled) return;
        int index = inspirationPanel.FindFreeOptionIndex(_selectedDice);
        if (index < 0) return;
        ForgeInspiration created = Manager.MeditateWithResources(_selectedDice, materialInput.GetSelectedResources(), index);
        if (created == null) return;
        // 槽内材料已经暂扣；仅在业务生成成功后把暂存变成永久消耗。
        materialInput.ClearAfterMeditation();
        TooltipSystem.Instance?.Hide();
        WeakGuideService.Instance?.CompleteGuide("forge.v2.enlighten");
        inspirationPanel.Refresh(_selectedDice, created, IsCurrentInspiration);
        UpdateUI();
    }

    public void OnOptionSelected(ForgeInspiration inspiration)
    {
        if (!IsOpen || _busy || !IsCurrentInspiration(inspiration)) return;
        _selectedInspiration = inspiration;
        inspirationPanel.Select(inspiration);
        TooltipSystem.Instance?.Hide();
        WeakGuideService.Instance?.CompleteGuide("forge.v2.select-inspiration");
        UpdateUI();
    }

    public void OnConfirmClicked()
    {
        if (!IsOpen || _busy || !IsCurrentInspiration(_selectedInspiration)) return;
        ForgeInspiration chosen = _selectedInspiration;
        Manager.CommitAffix(chosen);
        if (!chosen.isCommitted) return;
        // 先完成业务提交，再播放反馈；中途关闭或动画取消不会丢失刻印。
        materialInput.RefundAllSlots();
        _selectedInspiration = null;
        _busy = true;
        WeakGuideService.Instance?.CompleteGuide("forge.v2.confirm");
        diceSelection.RefreshDiceList();
        UpdateUI();
        _commitFeedback = StartCoroutine(FinishCommitFeedback(chosen));
    }

    private IEnumerator FinishCommitFeedback(ForgeInspiration chosen)
    {
        yield return inspirationPanel.PlayCommitFeedback(chosen);
        _busy = false;
        _commitFeedback = null;
        if (IsOpen)
        {
            inspirationPanel.Refresh(_selectedDice, null, IsCurrentInspiration);
            UpdateUI();
        }
    }

    private bool HasPendingOptions() => Manager != null && Manager.CurrentSession != null
        && Manager.CurrentSession.ForgeCount > 0;

    private bool IsCurrentInspiration(ForgeInspiration inspiration) => inspiration != null
        && !inspiration.isCommitted && Manager != null && Manager.CurrentSession != null
        && Manager.CurrentSession.targetDice == _selectedDice
        && Manager.CurrentSession.generatedInspirations.Contains(inspiration);

    private static int CompletedRounds(PlayerDice dice)
    {
        int count = 0;
        if (dice?.forgeSlots != null)
            foreach (ForgeSlot slot in dice.forgeSlots)
                if (slot != null && slot.isForged) count++;
        return count;
    }

    private void UpdateUI()
    {
        bool canEdit = CanEditMaterials();
        SetAction(enlightenButton, canEdit && materialInput.AllSlotsFilled, enlightenEnabledSprite, enlightenDisabledSprite);
        SetAction(confirmButton, !_busy && IsCurrentInspiration(_selectedInspiration), confirmEnabledSprite, confirmDisabledSprite);
        // 保持未选骰子可点击，受锁定时给出原因提示。
        diceSelection.SetNavigationInteractable(!_busy);
        materialInput.SetInteractable(canEdit);
        int completed = CompletedRounds(_selectedDice);
        int draws = HasPendingOptions() && Manager.CurrentSession.targetDice == _selectedDice ? Manager.CurrentSession.ForgeCount : 0;
        if (remainingText != null) remainingText.text = $"剩余启迪次数：{(completed >= 3 ? 0 : 3 - draws)}/3";
        if (stepText != null) stepText.text = _selectedDice == null ? "请选择左侧要强化的法术" :
            completed >= 3 ? "已完成三轮冥想" : "选择法术强化支线";
        if (statusText != null) statusText.text = _selectedDice == null ? "" :
            completed >= 3 ? "可查看已刻印的启迪" :
            _busy ? "冥想完成" : _selectedInspiration != null ? $"第 {completed + 1}/3 轮 · 点击冥想，刻印所选启迪" :
            draws >= 3 ? $"第 {completed + 1}/3 轮 · 本轮启迪已用完，请选择一个启迪完成冥想" :
            draws > 0 ? $"第 {completed + 1}/3 轮 · 请选择启迪，或继续投入材料" : $"第 {completed + 1}/3 轮 · 放入三个材料，获得启迪";
        UpdatePreview();
        RefreshGuide();
    }

    private static void SetAction(Button button, bool enabled, Sprite bright, Sprite dim)
    {
        if (button == null) return;
        button.interactable = enabled;
        if (button.targetGraphic is Image image) image.sprite = enabled ? bright : dim;
    }

    private void UpdatePreview()
    {
        if (previewTooltip == null) return;
        StringBuilder text = new StringBuilder();
        if (Manager != null && _selectedDice != null)
            foreach (ForgeOutcome outcome in Manager.GetPossibleOutcomes(_selectedDice))
                text.AppendLine($"{outcome.affix.affixName}  {outcome.probability:P0}");
        previewTooltip.content = text.Length > 0 ? text + "\n任意三个材料均可启迪，以上为可能结果。" : "该骰子已完成全部冥想。";
    }

    private void RefreshGuide()
    {
        WeakGuideService guide = WeakGuideService.Instance;
        if (guide == null || !IsOpen) return;
        Button target = null;
        string id = null;
        if (!_busy && _selectedInspiration != null) { target = confirmButton; id = "forge.v2.confirm"; }
        else if (!_busy && HasPendingOptions())
        {
            var items = Manager.CurrentSession.generatedInspirations;
            var obj = inspirationPanel.FindOptionObject(items[items.Count - 1]);
            if (obj != null) target = obj.GetComponent<Button>();
            id = "forge.v2.select-inspiration";
        }
        else if (enlightenButton != null && enlightenButton.interactable) { target = enlightenButton; id = "forge.v2.enlighten"; }
        if (target != null && !guide.IsCompleted(id))
            guide.ShowGuide(this, id, target.transform as RectTransform, target.targetGraphic);
        else guide.ClearGuide(this);
    }
}
