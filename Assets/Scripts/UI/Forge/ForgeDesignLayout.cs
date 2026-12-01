using UnityEngine;

/// <summary>按整个视口等比缩放冥想设计稿，保持手工节点坐标与背景对齐。</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class ForgeDesignLayout : MonoBehaviour
{
    public RectTransform designRoot;

    private void OnEnable() { RefreshLayout(); }
    private void OnRectTransformDimensionsChange() { RefreshLayout(); }

    public void RefreshLayout()
    {
        if (designRoot == null || !(transform is RectTransform viewport)) return;
        float scale = Mathf.Min(viewport.rect.width / 1920f, viewport.rect.height / 1080f);
        if (scale <= 0f) return;
        designRoot.localScale = new Vector3(scale, scale, 1f);
    }
}
