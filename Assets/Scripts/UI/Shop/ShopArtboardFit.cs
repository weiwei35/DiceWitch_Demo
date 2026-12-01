using UnityEngine;

/// <summary>让商店的固定尺寸构图在不同窗口比例下完整可见。</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class ShopArtboardFit : MonoBehaviour
{
    public RectTransform content;

    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();

    public void Fit()
    {
        if (content == null) return;
        Vector2 size = content.rect.size;
        Vector2 available = ((RectTransform)transform).rect.size;
        if (size.x <= 0 || size.y <= 0 || available.x <= 0 || available.y <= 0) return;
        float scale = Mathf.Min(available.x / size.x, available.y / size.y);
        content.localScale = new Vector3(scale, scale, 1f);
    }
}
