using UnityEngine;

/// <summary>背景独立待机层：在有限范围内随机缓漂，可选柔和明暗变化，不占用玩法随机源。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public sealed class UIAmbientWander : MonoBehaviour
{
    [Header("Drift")]
    public Vector2 movementRadius = new Vector2(8f, 4f);
    public Vector2 movementDuration = new Vector2(10f, 18f);
    public int randomSeed = 601;

    [Header("Soft Twinkle")]
    [Range(0f, 0.3f)] public float opacityVariation;
    public Vector2 opacityDuration = new Vector2(2.8f, 4.2f);

    private RectTransform _rect;
    private CanvasGroup _group;
    private Vector2 _basePosition, _fromOffset, _toOffset;
    private float _baseAlpha, _fromAlpha, _toAlpha;
    private float _moveElapsed, _moveDuration, _alphaElapsed, _alphaDuration;
    private bool _brightening;
    private System.Random _random;

    private void OnEnable()
    {
        _rect = (RectTransform)transform;
        _group = GetComponent<CanvasGroup>();
        _basePosition = _rect.anchoredPosition;
        _baseAlpha = _group.alpha;
        _random = new System.Random(randomSeed);
        _fromOffset = Vector2.zero;
        _fromAlpha = _baseAlpha;
        _brightening = false;
        NextMove();
        NextOpacity();
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        _moveElapsed += deltaTime;
        float moveT = Mathf.SmoothStep(0f, 1f, _moveElapsed / _moveDuration);
        _rect.anchoredPosition = _basePosition + Vector2.Lerp(_fromOffset, _toOffset, moveT);
        if (_moveElapsed >= _moveDuration)
        {
            _fromOffset = _toOffset;
            NextMove();
        }

        if (opacityVariation <= 0f) return;
        _alphaElapsed += deltaTime;
        float alphaT = Mathf.SmoothStep(0f, 1f, _alphaElapsed / _alphaDuration);
        _group.alpha = Mathf.Lerp(_fromAlpha, _toAlpha, alphaT);
        if (_alphaElapsed >= _alphaDuration)
        {
            _fromAlpha = _toAlpha;
            _brightening = !_brightening;
            NextOpacity();
        }
    }

    private void NextMove()
    {
        _moveElapsed = 0f;
        _moveDuration = Duration(movementDuration);
        _toOffset = new Vector2(Range(-Mathf.Abs(movementRadius.x), Mathf.Abs(movementRadius.x)),
            Range(-Mathf.Abs(movementRadius.y), Mathf.Abs(movementRadius.y)));
    }

    private void NextOpacity()
    {
        _alphaElapsed = 0f;
        _alphaDuration = Duration(opacityDuration);
        float variation = Mathf.Clamp01(opacityVariation);
        float multiplier = _brightening
            ? Range(1f - variation * 0.25f, 1f)
            : Range(1f - variation, 1f - variation * 0.75f);
        _toAlpha = _baseAlpha * multiplier;
    }

    private float Duration(Vector2 range)
    {
        float minimum = Mathf.Max(0.1f, range.x);
        return Range(minimum, Mathf.Max(minimum, range.y));
    }

    private float Range(float minimum, float maximum)
    {
        return Mathf.Lerp(minimum, maximum, (float)_random.NextDouble());
    }

    private void OnDisable()
    {
        if (_rect != null) _rect.anchoredPosition = _basePosition;
        if (_group != null) _group.alpha = _baseAlpha;
    }
}
