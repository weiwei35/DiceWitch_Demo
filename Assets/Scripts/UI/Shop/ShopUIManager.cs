using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>将商店会话显示在 SampleScene 的 Shop 面板上。所有控件均在场景中配置。</summary>
public sealed partial class ShopUIManager : MonoBehaviour
{
    [Header("场景面板")]
    [SerializeField] private ShopArtCatalogSO _art;
    [SerializeField] private Button leaveShop;
    [SerializeField] private CanvasGroup shopControls;
    [SerializeField] private TMP_Text statusText;
    [Header("背包与交易确认弹窗")]
    [SerializeField] private GameObject dialog;
    [SerializeField] private GameObject bagPage;
    [SerializeField] private GameObject confirmationPage;
    [SerializeField] private TMP_Text _modalTitle;
    [SerializeField] private TMP_Text _modalDescription;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private ShopSession _session;
    private Action _onExit;
    private Action pendingConfirmation;
    private bool bound;
    private string greeting;
    private Color dialogueColor;
    private GameObject previousSelection;
    private static int Money => ResourceManager.Instance != null ? ResourceManager.Instance.manaDust : 0;

    private void Awake()
    {
        // 可在编辑模式显示商店；开始游戏时仅在进入商店房间后显示。
        if (_session == null) gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_session != null) _session.OnChanged -= Refresh;
        StopLotteryPresentation();
    }

    public void ShowShop(ShopSession session, Action onExit)
    {
        if (session == null) throw new ArgumentNullException(nameof(session));
        if (_session != null) _session.OnChanged -= Refresh;
        StopLotteryPresentation();
        _session = session;
        _onExit = onExit;
        if (!bound)
        {
            greeting = statusText.text;
            dialogueColor = statusText.color;
            leaveShop.onClick.AddListener(OnExitClicked);
            confirmButton.onClick.AddListener(ApplyConfirmation);
            cancelButton.onClick.AddListener(CloseModal);
            BindInventory();
            BindServices();
            BindLottery();
            bound = true;
        }

        CloseModal();
        ResetServices();
        ResetInventory();
        _session.OnChanged += Refresh;
        gameObject.SetActive(true);
        Refresh();
        SetStatus(greeting, false);
    }

    public void Hide()
    {
        if (_session != null) _session.OnChanged -= Refresh;
        StopLotteryPresentation();
        _session = null;
        _onExit = null;
        CloseModal();
        gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (_session == null) return;
        int money = Money;
        RefreshInventory(money);
        RefreshLottery(money);
        RefreshServices(money);
    }

    private void OnBuy(int index)
    {
        bool success = _session.TryBuy(index, out string message);
        SetStatus(message, !success);
    }

    private void OnExitClicked()
    {
        if (_session == null) return;
        if (_session.IsExitBlocked)
        {
            if (_session.IsLotterySpinning)
            {
                SetStatus("请等待滚轴停稳。", true);
                return;
            }
            SetStatus(_session.LotteryAwaitingResult ? "请先点击“完成”结束本次结算。" : "请先选择“收手”或“追加”，完成这次抽奖。", true);
            return;
        }
        var callback = _onExit;
        Hide();
        callback?.Invoke();
    }

    private void OpenBagDialog()
    {
        pendingConfirmation = null;
        confirmationPage.SetActive(false);
        bagPage.SetActive(true);
        OpenModal(inventory.closeBag);
    }

    private void Confirm(string title, string description, Action action)
    {
        pendingConfirmation = action;
        _modalTitle.text = title;
        _modalDescription.text = description;
        bagPage.SetActive(false);
        confirmationPage.SetActive(true);
        OpenModal(cancelButton);
    }

    private void OpenModal(Button firstButton)
    {
        HideReelTip();
        var events = EventSystem.current;
        previousSelection = events != null ? events.currentSelectedGameObject : null;
        dialog.SetActive(true);
        shopControls.interactable = false;
        events?.SetSelectedGameObject(firstButton.gameObject);
    }

    private void ApplyConfirmation()
    {
        var action = pendingConfirmation;
        CloseModal();
        action?.Invoke();
    }

    private void CloseModal()
    {
        pendingConfirmation = null;
        dialog.SetActive(false);
        shopControls.interactable = true;
        if (previousSelection != null && previousSelection.activeInHierarchy)
            EventSystem.current?.SetSelectedGameObject(previousSelection);
        previousSelection = null;
    }

    internal void SetStatus(string message, bool error)
    {
        statusText.text = message;
        statusText.color = error ? new Color(0.47f, 0.07f, 0.11f) : dialogueColor;
    }

    private static void SetIcon(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }
}
