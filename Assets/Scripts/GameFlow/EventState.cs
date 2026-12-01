using UnityEngine;

public class EventState : IGameState
{
    private EventRoomSO _roomData;

    public EventState(EventRoomSO roomData)
    {
        _roomData = roomData;
    }

    public void Enter()
    {
        if (EventUIManager.Instance == null)
        {
            Debug.LogError("EventUIManager 未找到！");
            GameFlowController.Instance.CompleteRoom();
            return;
        }

        GameFlowController.MapPanel?.SetActive(false);
        GameFlowController.RoomUIRoot?.SetActive(true);
        GameFlowController.SetBattleUIVisible(false);

        if (_roomData.possibleEvents.Count > 0)
        {
            int randomIndex = Random.Range(0, _roomData.possibleEvents.Count);
            RandomEventSO randomEvent = _roomData.possibleEvents[randomIndex];

            EventUIManager.Instance.ShowEvent(randomEvent, nextRoom =>
            {
                if (nextRoom != null)
                    GameFlowController.Instance.CompleteRoom(() => GameFlowController.Instance.EnterRoom(nextRoom));
                else
                    GameFlowController.Instance.CompleteRoom();
            });
        }
        else
        {
            Debug.LogWarning("这个事件房间没有配置任何事件！直接无事发生返回。");
            GameFlowController.Instance.CompleteRoom();
        }
    }

    public void Exit() { EventUIManager.Instance?.Hide(); }

    public void OnSlotClicked(MagicCircleSlot slotData, Vector3 uiPos) { }
}
