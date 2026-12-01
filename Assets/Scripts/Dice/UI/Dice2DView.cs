using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 骰子的纯 2D 表现层。根节点 RectTransform 是稳定的布局/点击框，Visual 子节点
/// 始终使用当前 Sprite 的原生尺寸，避免旋转帧因画布尺寸不同而被拉伸。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class Dice2DView : MonoBehaviour
{
    [SerializeField] private Image hitTarget;
    [SerializeField] private Image visualImage;
    [SerializeField] private RectTransform visualRect;
    [SerializeField] private Animator rollAnimator;
    [SerializeField] private RuntimeAnimatorController baseRollController;

    private RuntimeDiceData _data;
    private Dice2DVisualProfileSO _profile;
    private Dice2DVisualProfileSO _fallbackProfile;
    private Coroutine _rollCoroutine;
    private Sprite _lastSizedSprite;
    private Color _baseColor = Color.white;

    public RectTransform RectTransform => transform as RectTransform;
    public Image TargetGraphic => hitTarget != null ? hitTarget : visualImage;
    public bool IsRolling => _rollCoroutine != null;

    private void Awake()
    {
        ResolveReferences();
    }

    private void LateUpdate()
    {
        // 动画片段会直接替换 Image.sprite；每次帧图变化后恢复该图片的原始宽高。
        if (visualImage != null && visualImage.sprite != _lastSizedSprite)
            ApplyNativeVisualSize();
    }

    public void Configure(
        RuntimeDiceData data,
        Dice2DVisualProfileSO fallbackProfile,
        Dice2DVisualProfileSO overrideProfile = null)
    {
        ResolveReferences();
        _data = data;
        _fallbackProfile = fallbackProfile;
        _profile = overrideProfile != null
            ? overrideProfile
            : data != null && data.visualProfile != null ? data.visualProfile : fallbackProfile;

        float scale = ActiveProfile != null ? ActiveProfile.visualScale : 1f;
        if (visualRect != null)
            visualRect.localScale = Vector3.one * Mathf.Max(0.01f, scale);

        if (visualImage != null)
        {
            _baseColor = Color.white;
            visualImage.color = _baseColor;
        }

        ConfigureAnimator();
    }

    public void ShowFace(int faceIndex)
    {
        ResolveReferences();
        StopRoll(false);
        Sprite sprite = ResolveFaceSprite(faceIndex);
        if (visualImage != null && sprite != null)
            visualImage.sprite = sprite;
        ApplyNativeVisualSize();
    }

    public IEnumerator PlayRoll(float duration, int resultFaceIndex)
    {
        ResolveReferences();
        StopRoll(false);
        _rollCoroutine = StartCoroutine(RollRoutine(Mathf.Max(0.01f, duration), resultFaceIndex));
        yield return _rollCoroutine;
    }

    public void BeginRoll(float duration, int resultFaceIndex)
    {
        ResolveReferences();
        StopRoll(false);
        _rollCoroutine = StartCoroutine(RollRoutine(Mathf.Max(0.01f, duration), resultFaceIndex));
    }

    public void StopRoll(bool restoreCurrentFace)
    {
        if (_rollCoroutine != null)
        {
            StopCoroutine(_rollCoroutine);
            _rollCoroutine = null;
        }

        if (rollAnimator != null)
            rollAnimator.enabled = false;

        if (restoreCurrentFace)
        {
            PhysicsDice dice = GetComponent<PhysicsDice>();
            if (dice != null && dice.CurrentResultIndex >= 0)
                ShowFace(dice.CurrentResultIndex);
        }
    }

    public void SetHighlighted(bool highlighted, Color tint)
    {
        if (visualImage == null) return;
        visualImage.color = highlighted ? Color.Lerp(_baseColor, tint, 0.45f) : _baseColor;
    }

    private IEnumerator RollRoutine(float duration, int resultFaceIndex)
    {
        AnimationClip clip = ActiveProfile != null ? ActiveProfile.rollAnimation : null;
        float elapsed = 0f;
        int fallbackFrame = -1;

        bool useAnimator = clip != null
            && rollAnimator != null
            && rollAnimator.runtimeAnimatorController != null;
        if (useAnimator)
        {
            rollAnimator.enabled = true;
            rollAnimator.speed = 1f;
            rollAnimator.Play("Roll", 0, 0f);
            rollAnimator.Update(0f);
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (!useAnimator)
            {
                // 未配置动画时仍提供明确的翻滚反馈，不阻塞游戏流程。
                int frame = Mathf.FloorToInt(elapsed * 15f) % 6;
                if (frame != fallbackFrame)
                {
                    fallbackFrame = frame;
                    Sprite sprite = ResolveFaceSprite(frame);
                    if (sprite != null && visualImage != null)
                        visualImage.sprite = sprite;
                }
            }

            ApplyNativeVisualSize();
            yield return null;
        }

        _rollCoroutine = null;
        if (rollAnimator != null)
            rollAnimator.enabled = false;
        Sprite resultSprite = ResolveFaceSprite(resultFaceIndex);
        if (visualImage != null && resultSprite != null)
            visualImage.sprite = resultSprite;
        ApplyNativeVisualSize();
    }

    private Dice2DVisualProfileSO ActiveProfile => _profile != null ? _profile : _fallbackProfile;

    private Sprite ResolveFaceSprite(int faceIndex)
    {
        Sprite sprite = ActiveProfile != null ? ActiveProfile.GetFaceSprite(faceIndex) : null;
        if (sprite != null) return sprite;

        return _data != null
            && _data.faces != null
            && faceIndex >= 0
            && faceIndex < _data.faces.Length
            && _data.faces[faceIndex] != null
            ? _data.faces[faceIndex].icon
            : null;
    }

    private void ApplyNativeVisualSize()
    {
        if (visualImage == null || visualImage.sprite == null) return;
        if (visualRect == null) visualRect = visualImage.rectTransform;
        visualImage.SetNativeSize();
        _lastSizedSprite = visualImage.sprite;
    }

    private void ResolveReferences()
    {
        if (hitTarget == null)
            hitTarget = GetComponent<Image>();
        if (visualImage == null)
        {
            Transform visual = transform.Find("Visual");
            visualImage = visual != null ? visual.GetComponent<Image>() : GetComponentInChildren<Image>(true);
        }
        if (visualRect == null && visualImage != null)
            visualRect = visualImage.rectTransform;
        if (rollAnimator == null && visualImage != null)
            rollAnimator = visualImage.GetComponent<Animator>();
    }

    private void ConfigureAnimator()
    {
        ResolveReferences();
        AnimationClip clip = ActiveProfile != null ? ActiveProfile.rollAnimation : null;
        if (rollAnimator == null || baseRollController == null || clip == null)
            return;

        AnimatorOverrideController overrides = new AnimatorOverrideController(baseRollController);
        AnimationClip[] baseClips = baseRollController.animationClips;
        if (baseClips != null && baseClips.Length > 0)
            overrides[baseClips[0]] = clip;
        rollAnimator.runtimeAnimatorController = overrides;
        rollAnimator.enabled = false;
    }

    private void OnDestroy()
    {
        StopRoll(false);
    }
}
