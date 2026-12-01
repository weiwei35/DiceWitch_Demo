using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 骰子弱引导的稳定 UI 代理。类名保留以维持既有场景脚本引用，但已不再做 3D 相机投影。
/// </summary>
[DisallowMultipleComponent]
public sealed class ProjectedDiceWeakGuide : MonoBehaviour
{
    [Min(0f)] public float padding = 18f;
    [Min(1f)] public float minimumSize = 72f;

    private PhysicsDice _dice;
    private RectTransform _overlayRect;
    private Image _overlayImage;
    public PhysicsDice Dice => _dice;
    public bool IsAvailable => _dice != null
        && _dice.RectTransform != null
        && _dice.gameObject.activeInHierarchy;

    public void Bind(PhysicsDice dice)
    {
        _dice = dice;
        EnsureOverlay();
        UpdateOverlay();
    }

    public bool Show(UnityEngine.Object owner, string guideId)
    {
        if (!IsAvailable || WeakGuideService.Instance == null)
            return false;

        EnsureOverlay();
        _overlayRect.gameObject.SetActive(true);
        UpdateOverlay();
        return WeakGuideService.Instance.ShowGuide(owner, guideId, _overlayRect, _overlayImage);
    }

    public Vector3 GetArrowStartWorldPosition()
    {
        return IsAvailable ? _dice.RectTransform.position : Vector3.zero;
    }

    public void Hide()
    {
        _dice = null;
        if (_overlayRect != null)
            _overlayRect.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (IsAvailable)
            UpdateOverlay();
        else if (_overlayRect != null)
            _overlayRect.gameObject.SetActive(false);
    }

    private void EnsureOverlay()
    {
        if (!IsAvailable) return;

        RectTransform diceRect = _dice.RectTransform;
        if (_overlayRect == null)
        {
            GameObject overlay = new GameObject(
                $"{name}_DiceGuide",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            _overlayRect = overlay.GetComponent<RectTransform>();
            _overlayImage = overlay.GetComponent<Image>();
            _overlayImage.sprite = WeakGuideEffect.GetHaloFrameSprite();
            _overlayImage.type = Image.Type.Sliced;
            _overlayImage.color = new Color(1f, 0.96f, 0.8f, 0.52f);
            _overlayImage.raycastTarget = false;
        }

        if (_overlayRect.parent != diceRect.parent)
            _overlayRect.SetParent(diceRect.parent, false);
        _overlayRect.anchorMin = diceRect.anchorMin;
        _overlayRect.anchorMax = diceRect.anchorMax;
        _overlayRect.pivot = diceRect.pivot;
        _overlayRect.SetAsLastSibling();
    }

    private void UpdateOverlay()
    {
        if (!IsAvailable) return;
        EnsureOverlay();
        RectTransform diceRect = _dice.RectTransform;
        RectTransform parentRect = diceRect.parent as RectTransform;
        if (parentRect == null) return;

        _overlayRect.anchoredPosition = parentRect.InverseTransformPoint(diceRect.position);
        _overlayRect.localRotation = Quaternion.identity;
        _overlayRect.localScale = Vector3.one;
        _overlayRect.sizeDelta = new Vector2(
            Mathf.Max(minimumSize, diceRect.rect.width + padding * 2f),
            Mathf.Max(minimumSize, diceRect.rect.height + padding * 2f));
    }

    private void OnDestroy()
    {
        if (_overlayRect != null)
            Destroy(_overlayRect.gameObject);
    }
}
