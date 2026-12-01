using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>在商人的对白区显示当前控件的说明。</summary>
public sealed class ShopHint : MonoBehaviour, IPointerEnterHandler
{
    [TextArea] public string text;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!string.IsNullOrEmpty(text))
            GetComponentInParent<ShopUIManager>()?.SetStatus(text, false);
    }
}
