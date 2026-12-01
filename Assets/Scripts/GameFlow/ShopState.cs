using UnityEngine;

public sealed class ShopState : IGameState
{
    private readonly ShopRoomSO _roomData;
    private ShopSession _session;
    private bool _leaving;

    public ShopState(ShopRoomSO roomData)
    {
        _roomData = roomData;
    }

    public void Enter()
    {
        GameFlowController.MapPanel?.SetActive(false);
        GameFlowController.RoomUIRoot?.SetActive(true);
        GameFlowController.SetBattleUIVisible(false);

        if (_roomData == null)
        {
            Debug.LogError("商店房间数据为空，返回地图。");
            LeaveShop();
            return;
        }

        if (GameFlowController.Instance.shopUI == null)
        {
            Debug.LogError("商店房间缺少场景面板引用。");
            LeaveShop();
            return;
        }
        _session = new ShopSession(_roomData.shopConfig);
        GameFlowController.Instance.shopUI.ShowShop(_session, LeaveShop);
    }

    public void Exit()
    {
        GameFlowController.Instance.shopUI?.Hide();
    }

    public void OnSlotClicked(MagicCircleSlot slotData, Vector3 uiPos) { }

    private void LeaveShop()
    {
        if (_leaving || (_session != null && _session.IsExitBlocked)) return;
        _leaving = true;
        GameFlowController.Instance.CompleteRoom();
    }
}
