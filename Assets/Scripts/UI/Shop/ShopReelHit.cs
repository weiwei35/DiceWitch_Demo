using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>只有中奖线的图标能打开当前轴的奖品说明。</summary>
[RequireComponent(typeof(Image))]
public sealed class ShopReelHit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private ShopUIManager owner;
    private int reelIndex;
    private Image target;

    public void Bind(ShopUIManager shop, int index)
    {
        owner = shop;
        reelIndex = index;
        target = GetComponent<Image>();
        SetAvailable(false);
    }

    public void SetAvailable(bool available)
    {
        target.raycastTarget = available;
        enabled = available;
    }

    public void OnPointerEnter(PointerEventData eventData) => owner.ShowReelTip(reelIndex);
    public void OnPointerExit(PointerEventData eventData) => owner.HideReelTip(reelIndex);
}
