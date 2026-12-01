using UnityEngine;
using UnityEngine.UI;

/// <summary>在同一 Canvas 中绘制白色直线和柔光，不参与射线检测。</summary>
public class ForgeLinkGraphic : MaskableGraphic
{
    [SerializeField] private float coreWidth = 2f;
    [SerializeField] private float glowWidth = 14f;

    private float _revealProgress = 1f;
    public float RevealProgress => _revealProgress;

    public void SetRevealProgress(float progress)
    {
        _revealProgress = Mathf.Clamp01(progress);
        SetVerticesDirty();
    }

    private RectTransform _startAnchor;
    private RectTransform _endAnchor;
    private Vector2 _lastStart;
    private Vector2 _lastEnd;
    private Vector2 _lastVisibleStart;

    public void SetAnchors(RectTransform startAnchor, RectTransform endAnchor)
    {
        _startAnchor = startAnchor;
        _endAnchor = endAnchor;
        color = Color.white;
        raycastTarget = false;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (!TryGetEndpoints(out Vector2 start, out Vector2 end)) return;
        if (start != _lastStart || end != _lastEnd || GetVisibleStart(end) != _lastVisibleStart)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        if (!TryGetEndpoints(out Vector2 start, out Vector2 end)) return;
        _lastStart = start;
        _lastEnd = end;
        _lastVisibleStart = GetVisibleStart(end);
        if (_revealProgress <= 0f) return;
        end = Vector2.Lerp(start, end, _revealProgress);
        if ((end - start).sqrMagnitude <= (_lastVisibleStart - start).sqrMagnitude) return;
        start = _lastVisibleStart;
        Vector2 direction = (end - start).normalized;
        Vector2 normal = new Vector2(-direction.y, direction.x);
        float halfCore = Mathf.Max(0.25f, coreWidth * 0.5f);
        float halfGlow = Mathf.Max(halfCore * 3f, glowWidth * 0.5f);
        float[] widths = { -halfGlow, -halfCore * 2f, -halfCore, halfCore, halfCore * 2f, halfGlow };
        float[] opacities = { 0f, 0.18f, 0.95f, 0.95f, 0.18f, 0f };
        Vector2[] lengthPoints = { start, start, end, end + direction * coreWidth * 2f };
        float[] endOpacities = { 0f, 1f, 1f, 0f };

        for (int row = 0; row < lengthPoints.Length; row++)
        {
            for (int column = 0; column < widths.Length; column++)
            {
                Color vertexColor = color;
                vertexColor.a *= opacities[column] * endOpacities[row];
                vertices.AddVert(lengthPoints[row] + normal * widths[column], vertexColor, Vector2.zero);
            }
        }
        for (int row = 0; row < lengthPoints.Length - 1; row++)
        {
            for (int column = 0; column < widths.Length - 1; column++)
            {
                int index = row * widths.Length + column;
                vertices.AddTriangle(index, index + widths.Length, index + 1);
                vertices.AddTriangle(index + 1, index + widths.Length, index + widths.Length + 1);
            }
        }
    }

    private Vector2 GetVisibleStart(Vector2 end)
    {
        // 层级本就在图标下；遮住图标内部的透明镂空，避免白线从法术图案中透出。
        // 只按实际图标轮廓的椭圆范围遮挡，不裁到外层装饰框，保持视觉连接。
        Rect iconRect = _startAnchor.rect;
        Vector2 localEnd = _startAnchor.InverseTransformPoint(rectTransform.TransformPoint(end));
        Vector2 delta = localEnd - iconRect.center;
        Vector2 halfSize = iconRect.size * 0.5f;
        float distance = Mathf.Sqrt(delta.x * delta.x / Mathf.Max(0.0001f, halfSize.x * halfSize.x)
            + delta.y * delta.y / Mathf.Max(0.0001f, halfSize.y * halfSize.y));
        Vector2 edge = iconRect.center + delta / Mathf.Max(1f, distance);
        return rectTransform.InverseTransformPoint(_startAnchor.TransformPoint(edge));
    }

    private bool TryGetEndpoints(out Vector2 start, out Vector2 end)
    {
        start = Vector2.zero;
        end = Vector2.zero;
        if (_startAnchor == null || _endAnchor == null) return false;
        start = rectTransform.InverseTransformPoint(_startAnchor.TransformPoint(_startAnchor.rect.center));
        end = rectTransform.InverseTransformPoint(_endAnchor.TransformPoint(_endAnchor.rect.center));
        // 生长进度仍从中心计算，图标内部部分由 GetVisibleStart 遮挡。
        return (end - start).sqrMagnitude > 0.0001f;
    }
}
