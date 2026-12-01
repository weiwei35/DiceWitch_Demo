using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>以固定大小的菱形滑块表示背包滚动位置；不会把美术滑块拉伸成比例条。</summary>
[DisallowMultipleComponent]
public class ForgeBagScrollbar : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public ScrollRect scrollRect;
    public RectTransform track;
    public RectTransform thumb;

    private void OnEnable()
    {
        if (scrollRect != null) scrollRect.onValueChanged.AddListener(OnScrolled);
        RefreshThumb();
    }

    private void OnDisable()
    {
        if (scrollRect != null) scrollRect.onValueChanged.RemoveListener(OnScrolled);
    }

    private void OnScrolled(Vector2 position) { RefreshThumb(); }

    public void RefreshThumb()
    {
        if (scrollRect == null || track == null || thumb == null) return;
        float range = Mathf.Max(0f, track.rect.height - thumb.rect.height);
        float position = CanScroll() ? Mathf.Clamp01(scrollRect.verticalNormalizedPosition) : 1f;
        thumb.anchoredPosition = new Vector2(0f, -(1f - position) * range - thumb.rect.height * 0.5f);
    }

    public void OnPointerDown(PointerEventData eventData) { MoveToPointer(eventData); }
    public void OnDrag(PointerEventData eventData) { MoveToPointer(eventData); }

    private void MoveToPointer(PointerEventData eventData)
    {
        if (!CanScroll() || track == null || thumb == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position,
            eventData.pressEventCamera, out Vector2 localPoint)) return;
        float range = track.rect.height - thumb.rect.height;
        if (range <= 0f) return;
        float value = (localPoint.y - track.rect.yMin - thumb.rect.height * 0.5f) / range;
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(value);
        RefreshThumb();
    }

    private bool CanScroll()
    {
        return scrollRect != null && scrollRect.content != null && scrollRect.viewport != null
            && scrollRect.content.rect.height > scrollRect.viewport.rect.height + 0.5f;
    }
}
