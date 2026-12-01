using UnityEngine;

[DisallowMultipleComponent]
public sealed class MapDiceHoverBreath : MonoBehaviour
{
    public MapInteractionManager interactionManager;

    [Header("Breath")]
    [Range(0f, 0.2f)] public float scaleAmount = 0.04f;
    [Min(0.1f)] public float breathPeriod = 1.1f;
    [Min(0.01f)] public float responseDuration = 0.16f;

    private RectTransform _activeDiceRect;
    private Vector3 _baseScale;
    private float _hoverWeight;
    private float _phase;

    private void Update()
    {
        ResolveActiveDice();
        if (_activeDiceRect == null) return;

        bool hovering = IsMapDiceAtScreenPoint(Input.mousePosition);
        float responseStep = Time.unscaledDeltaTime / Mathf.Max(0.01f, responseDuration);
        _hoverWeight = Mathf.MoveTowards(_hoverWeight, hovering ? 1f : 0f, responseStep);

        if (hovering || _hoverWeight > 0f)
            _phase += Time.unscaledDeltaTime * Mathf.PI * 2f / Mathf.Max(0.1f, breathPeriod);

        float wave = 0.5f - 0.5f * Mathf.Cos(_phase);
        _activeDiceRect.localScale = _baseScale * (1f + scaleAmount * wave * _hoverWeight);

        if (!hovering && _hoverWeight <= 0f)
            _phase = 0f;
    }

    public bool IsMapDiceAtScreenPoint(Vector2 screenPosition)
    {
        return interactionManager != null
            && interactionManager.IsMapDiceStageActive
            && interactionManager.IsMapDiceAtScreenPoint(screenPosition);
    }

    private void ResolveActiveDice()
    {
        RectTransform current = interactionManager != null && interactionManager.MapDice != null
            ? interactionManager.MapDice.RectTransform
            : null;
        if (current == _activeDiceRect) return;

        RestoreBaseScale();
        _activeDiceRect = current;
        _baseScale = current != null ? current.localScale : Vector3.one;
        _hoverWeight = 0f;
        _phase = 0f;
    }

    private void OnDisable()
    {
        RestoreBaseScale();
        _activeDiceRect = null;
        _hoverWeight = 0f;
        _phase = 0f;
    }

    private void RestoreBaseScale()
    {
        if (_activeDiceRect != null)
            _activeDiceRect.localScale = _baseScale;
    }
}
