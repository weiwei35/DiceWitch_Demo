using UnityEngine;

// Presentation only: this layer has its own pose and never moves the dice slots.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public sealed class RewardRayMotion : MonoBehaviour
{
    [Header("Opening")]
    [Min(0f)] public float entranceDelay = 0.12f;
    [Min(0.1f)] public float entranceDuration = 1.3f;
    [Range(0.9f, 1f)] public float entranceScale = 0.975f;

    [Header("Quiet idle")]
    [Range(0f, 0.03f)] public float scaleAmount = 0.006f;
    [Min(2f)] public float breathDuration = 8f;
    [Range(0f, 1f)] public float minimumOpacity = 0.8f;
    [Range(0f, 1f)] public float maximumOpacity = 1f;
    [Range(0f, 2f)] public float rotationAmount = 0.25f;
    [Min(2f)] public float rotationDuration = 12f;

    private RectTransform _rect;
    private CanvasGroup _fade;
    private Vector3 _scale;
    private Quaternion _rotation;
    private float _alpha;
    private float _elapsed;
    private bool _playing;

    private void Initialize()
    {
        if (_rect != null) return;
        _rect = (RectTransform)transform;
        _fade = GetComponent<CanvasGroup>();
        _scale = _rect.localScale;
        _rotation = _rect.localRotation;
        _alpha = _fade.alpha;
    }

    public void PrepareOpen()
    {
        Initialize();
        Restore();
        _fade.alpha = 0f;
        _rect.localScale = _scale * entranceScale;
    }

    public void Reveal()
    {
        Initialize();
        _elapsed = 0f;
        _playing = true;
        ApplyMotion();
    }

    private void Update()
    {
        if (!_playing || Time.deltaTime <= 0f) return;
        _elapsed += Time.deltaTime;
        ApplyMotion();
    }

    private void ApplyMotion()
    {
        float intro = Mathf.SmoothStep(0f, 1f,
            Mathf.Clamp01((_elapsed - entranceDelay) / Mathf.Max(0.1f, entranceDuration)));
        float breath = Mathf.Sin(_elapsed * 2f * Mathf.PI / Mathf.Max(2f, breathDuration));
        float angle = rotationAmount
            * Mathf.Sin(_elapsed * 2f * Mathf.PI / Mathf.Max(2f, rotationDuration));
        _rect.localScale = _scale * (Mathf.Lerp(entranceScale, 1f, intro) * (1f + scaleAmount * breath));
        _rect.localRotation = _rotation * Quaternion.Euler(0f, 0f, angle);
        _fade.alpha = _alpha * intro * Mathf.Lerp(minimumOpacity, maximumOpacity, 0.5f + 0.5f * breath);
    }

    public void Restore()
    {
        _playing = false;
        _elapsed = 0f;
        if (_rect == null) return;
        _rect.localScale = _scale;
        _rect.localRotation = _rotation;
        _fade.alpha = _alpha;
    }

    private void OnDisable() => Restore();
}
