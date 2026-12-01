using System.Collections;
using UnityEngine;

/// <summary>卷轴轻柔落下。只管理展示，不在动画完成时修改材料或冥想状态。</summary>
public class ForgePanelMotion : MonoBehaviour
{
    public RectTransform scrollRoot;
    public CanvasGroup group;
    [SerializeField] private float duration = 0.55f;
    [SerializeField] private float dropDistance = 150f;
    private Vector2 _restPosition;
    private bool _initialized, _visible;
    private Coroutine _motion;

    private void CachePose()
    {
        if (_initialized || scrollRoot == null) return;
        _restPosition = scrollRoot.anchoredPosition;
        _initialized = true;
    }

    public void Show()
    {
        CachePose();
        if (_visible || scrollRoot == null) return;
        _visible = true;
        scrollRoot.gameObject.SetActive(true);
        if (_motion != null) StopCoroutine(_motion);
        _motion = StartCoroutine(Drop());
    }

    public void Hide()
    {
        CachePose();
        if (_motion != null) StopCoroutine(_motion);
        _motion = null;
        _visible = false;
        if (group != null) { group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false; }
        if (scrollRoot != null) { scrollRoot.anchoredPosition = _restPosition; scrollRoot.gameObject.SetActive(false); }
    }

    private IEnumerator Drop()
    {
        group.interactable = false;
        group.blocksRaycasts = true;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            scrollRoot.anchoredPosition = _restPosition + Vector2.up * (dropDistance * (1f - ease));
            group.alpha = Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        scrollRoot.anchoredPosition = _restPosition;
        group.alpha = 1f;
        group.interactable = true;
        _motion = null;
    }

    private void OnDisable() { Hide(); }
}
