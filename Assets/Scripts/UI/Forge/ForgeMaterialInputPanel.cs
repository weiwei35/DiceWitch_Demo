using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 常驻材料背包与三个输入槽。放入时暂扣库存，移除、切换、关闭时退还；启迪成功后结算。
/// </summary>
public class ForgeMaterialInputPanel : MonoBehaviour
{
    private const int MaterialSlotCount = 3;
    private const int MinimumBagCellCount = 9;
    private const int BagColumnCount = 3;

    [Header("Embedded Panels")]
    public GameObject materialSlotBar;
    public GameObject bagPanel;

    [Header("Material Inputs")]
    public Button[] materialSlotButtons = new Button[MaterialSlotCount];
    public Image[] materialSlotIcons = new Image[MaterialSlotCount];

    [Header("Scrollable Bag")]
    public Transform bagItemContainer;
    public ForgeResourceButton[] bagSlots = new ForgeResourceButton[MinimumBagCellCount];
    public GameObject resourceButtonPrefab;

    [SerializeField] private float materialPopDuration = 0.18f;

    private readonly ForgeResourceSO[] _slotResources = new ForgeResourceSO[MaterialSlotCount];
    private readonly List<BagCell> _bagCells = new List<BagCell>();
    private Func<bool> _canEdit;
    private Action _onChanged;
    private bool _interactable = true;
    private bool _initialized;

    private sealed class BagCell
    {
        public ForgeResourceButton view;
        public Button button;
    }

    public bool AllSlotsFilled
    {
        get
        {
            for (int i = 0; i < MaterialSlotCount; i++)
                if (_slotResources[i] == null) return false;
            return true;
        }
    }

    public void Initialize(Func<bool> canEdit, Action onChanged)
    {
        _canEdit = canEdit;
        _onChanged = onChanged;
        if (_initialized) return;
        _initialized = true;

        for (int i = 0; i < materialSlotButtons.Length && i < MaterialSlotCount; i++)
        {
            int index = i;
            if (materialSlotButtons[i] != null)
                materialSlotButtons[i].onClick.AddListener(() => OnClickMaterialSlot(index));
        }
        foreach (ForgeResourceButton view in bagSlots)
            if (view != null) AddBagCell(view);
        RefreshInputSlots();
    }

    public void ResetPanel()
    {
        RefundAllSlots();
        if (materialSlotBar != null) materialSlotBar.SetActive(true);
        if (bagPanel != null) bagPanel.SetActive(true);
    }

    public List<ForgeResourceSO> GetSelectedResources()
    {
        return new List<ForgeResourceSO>(_slotResources);
    }

    public void SetInteractable(bool interactable)
    {
        _interactable = interactable;
        for (int i = 0; i < materialSlotButtons.Length && i < MaterialSlotCount; i++)
            if (materialSlotButtons[i] != null)
                materialSlotButtons[i].interactable = interactable;
        foreach (BagCell cell in _bagCells)
            if (cell.button != null)
                cell.button.interactable = interactable && cell.view.Resource != null;
    }

    public void RefreshBag()
    {
        ForgeManager manager = ForgeManager.Instance;
        List<ForgeResourceSO> resources = new List<ForgeResourceSO>();
        if (manager != null && manager.allResources != null)
            foreach (ForgeResourceSO resource in manager.allResources)
                if (resource != null && manager.GetResourceCount(resource) > 0 && !resources.Contains(resource))
                    resources.Add(resource);

        int cellCount = Mathf.Max(MinimumBagCellCount, Mathf.CeilToInt(resources.Count / (float)BagColumnCount) * BagColumnCount);
        while (_bagCells.Count < cellCount && bagItemContainer != null && resourceButtonPrefab != null)
        {
            GameObject instance = Instantiate(resourceButtonPrefab, bagItemContainer);
            ForgeResourceButton view = instance.GetComponent<ForgeResourceButton>();
            if (view == null)
            {
                Destroy(instance);
                Debug.LogError("冥想材料按钮预制体缺少 ForgeResourceButton。", this);
                break;
            }
            AddBagCell(view);
        }

        for (int i = 0; i < _bagCells.Count; i++)
        {
            BagCell cell = _bagCells[i];
            cell.view.gameObject.SetActive(i < cellCount);
            ForgeResourceSO resource = i < resources.Count ? resources[i] : null;
            if (resource != null)
                cell.view.Setup(resource, manager.GetResourceCount(resource));
            else
                cell.view.SetupEmpty();
            if (cell.button != null)
                cell.button.interactable = _interactable && resource != null;
        }
    }

    /// <summary>点击已放入的材料立即退还，再从背包选择新的材料。</summary>
    public void OnClickMaterialSlot(int index)
    {
        if (index < 0 || index >= MaterialSlotCount || !CanEdit() || _slotResources[index] == null) return;
        ForgeManager manager = ForgeManager.Instance;
        if (manager == null) return;

        manager.RefundResource(_slotResources[index]);
        _slotResources[index] = null;
        TooltipSystem.Instance?.Hide();
        RefreshInputSlot(index);
        RefreshBag();
        _onChanged?.Invoke();
    }

    /// <summary>背包点击总是填入第一个空槽；不会隐式替换已暂存的材料。</summary>
    public void ChooseResource(ForgeResourceSO resource)
    {
        if (resource == null || !CanEdit() || ForgeManager.Instance == null) return;
        int slotIndex = FindFirstEmptySlot();
        if (slotIndex < 0) return;
        if (!ForgeManager.Instance.TryConsumeResource(resource)) return;

        _slotResources[slotIndex] = resource;
        TooltipSystem.Instance?.Hide();
        RefreshInputSlot(slotIndex);
        Image image = GetInputIcon(slotIndex);
        if (image != null)
            ForgeUIEffects.PlayMaterialSlotChanged(image, false, materialPopDuration, materialPopDuration);
        RefreshBag();
        _onChanged?.Invoke();
    }

    public void ClearForDiceSwitch()
    {
        RefundAllSlots();
    }

    public void RefundAllSlots()
    {
        ClearSlots(true);
        RefreshBag();
    }

    public void ClearAfterMeditation()
    {
        ClearSlots(false);
        RefreshBag();
    }

    private void OnDisable()
    {
        // 父面板被直接关闭时，同样释放未用于启迪的暂存材料。
        ClearSlots(true);
    }

    private void AddBagCell(ForgeResourceButton view)
    {
        BagCell cell = new BagCell { view = view, button = view.GetComponent<Button>() };
        _bagCells.Add(cell);
        if (cell.button != null)
            cell.button.onClick.AddListener(() => ChooseResource(cell.view.Resource));
    }

    private int FindFirstEmptySlot()
    {
        for (int i = 0; i < MaterialSlotCount; i++)
            if (_slotResources[i] == null) return i;
        return -1;
    }

    private void ClearSlots(bool refund)
    {
        for (int i = 0; i < MaterialSlotCount; i++)
        {
            if (refund && _slotResources[i] != null && ForgeManager.Instance != null)
                ForgeManager.Instance.RefundResource(_slotResources[i]);
            _slotResources[i] = null;
            RefreshInputSlot(i);
        }
    }

    private void RefreshInputSlots()
    {
        for (int i = 0; i < MaterialSlotCount; i++) RefreshInputSlot(i);
    }

    private void RefreshInputSlot(int index)
    {
        Image image = GetInputIcon(index);
        if (image == null) return;
        ForgeUIEffects.StopIconTween(image);
        ForgeResourceSO resource = _slotResources[index];
        image.sprite = resource != null ? resource.icon : null;
        image.enabled = image.sprite != null;
    }

    private Image GetInputIcon(int index)
    {
        return materialSlotIcons != null && index < materialSlotIcons.Length ? materialSlotIcons[index] : null;
    }

    private bool CanEdit()
    {
        return _interactable && (_canEdit == null || _canEdit());
    }
}
