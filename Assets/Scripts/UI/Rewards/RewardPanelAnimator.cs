using System;
using DG.Tweening;
using UnityEngine;

// Owns presentation only. Reward choices and consumption remain in SpellDraftState.
public sealed class RewardPanelAnimator : MonoBehaviour
{
    [Serializable]
    public class Element
    {
        public RectTransform rect;
        public CanvasGroup fade;
        private Vector2 _position;
        private Vector3 _scale;
        private Quaternion _rotation;

        public void Capture()
        {
            _position = rect.anchoredPosition;
            _scale = rect.localScale;
            _rotation = rect.localRotation;
        }

        public void Restore()
        {
            rect.anchoredPosition = _position;
            rect.localScale = _scale;
            rect.localRotation = _rotation;
            fade.alpha = 1f;
        }

        public void HideBelow(float distance)
        {
            rect.anchoredPosition = _position + Vector2.down * distance;
            fade.alpha = 0f;
        }

        public void Rise(Sequence sequence, float start, float duration)
        {
            sequence.Insert(start, rect.DOAnchorPos(_position, duration).SetEase(Ease.OutCubic));
            sequence.Insert(start, fade.DOFade(1f, duration * .55f));
        }

        public void PreparePop()
        {
            rect.localScale = _scale * .05f;
            fade.alpha = 0f;
        }

        public void Pop(Sequence sequence, float start, float duration)
        {
            sequence.Insert(start, rect.DOScale(_scale, duration).SetEase(Ease.OutBack));
            sequence.Insert(start, fade.DOFade(1f, duration * .5f));
        }

        public void PrepareFlip()
        {
            HideBelow(30f);
            rect.localRotation = _rotation * Quaternion.Euler(0f, -88f, 0f);
        }

        public void Flip(Sequence sequence, float start, float duration)
        {
            Rise(sequence, start, duration);
            sequence.Insert(start, rect.DOLocalRotateQuaternion(_rotation, duration).SetEase(Ease.OutCubic));
        }
    }

    [Header("Authored layers")]
    public Element background;
    public RewardRayMotion backgroundRays;
    public Element moon;
    public Element[] slots;
    public Element[] cards;
    public CanvasGroup counters;
    public CanvasGroup starTrails;
    public RectTransform promptMask;
    public CanvasGroup promptFade;
    public CanvasGroup interaction;
    public GameObject inputBlocker;

    [Header("Idle motion (separate from button hover)")]
    public UIAmbientMotion[] cardIdle;
    public UIAmbientMotion[] comparisonIdle;
    public UIAmbientMotion promptIdle;

    [Header("Opening timing")]
    [Min(.01f)] public float backgroundDuration = .78f;
    [Min(0f)] public float backgroundDistance = 1050f;
    [Min(.01f)] public float moonDuration = .48f;
    [Min(0f)] public float moonDistance = 440f;
    [Min(.01f)] public float slotDuration = .3f;
    [Min(0f)] public float slotStagger = .075f;
    [Min(.01f)] public float cardDuration = .48f;
    [Min(0f)] public float cardStagger = .14f;
    [Min(.01f)] public float promptDuration = .42f;

    public bool IsBusy { get; private set; }
    private Sequence _sequence;
    private Vector2 _promptSize;
    private bool _initialized;
    private bool _opening;

    private void Initialize()
    {
        if (_initialized) return;
        background.Capture();
        moon.Capture();
        foreach (var slot in slots) slot.Capture();
        foreach (var card in cards) card.Capture();
        _promptSize = promptMask.sizeDelta;
        _initialized = true;
    }

    public void PrepareOpen()
    {
        Initialize();
        CancelAndRestore();
        _opening = true;
        SetBusy(true);
        background.HideBelow(backgroundDistance);
        backgroundRays?.PrepareOpen();
        moon.HideBelow(moonDistance);
        foreach (var slot in slots) slot.PreparePop();
        foreach (var card in cards) card.PrepareFlip();
        counters.alpha = starTrails.alpha = promptFade.alpha = 0f;
        promptMask.sizeDelta = new Vector2(0f, _promptSize.y);
    }

    // Full opening once per batch; later opportunities only deal new cards.
    public void RevealChoices()
    {
        Initialize();
        _sequence?.Kill();
        SetIdle(cardIdle, false);
        SetIdle(comparisonIdle, false);
        SetBusy(true);
        foreach (var card in cards) { card.Restore(); card.PrepareFlip(); }
        _sequence = DOTween.Sequence().SetTarget(this);
        float start = 0f;
        if (_opening)
        {
            backgroundRays?.Reveal();
            background.Rise(_sequence, start, backgroundDuration);
            _sequence.Insert(start, counters.DOFade(1f, backgroundDuration));
            start += backgroundDuration;
            moon.Rise(_sequence, start, moonDuration);
            start += moonDuration;
            for (int i = 0; i < slots.Length; i++)
                slots[i].Pop(_sequence, start + i * slotStagger, slotDuration);
            start += Mathf.Max(0, slots.Length - 1) * slotStagger + slotDuration;
            _sequence.Insert(start, starTrails.DOFade(1f, .7f));
        }
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].rect.gameObject.activeInHierarchy)
                cards[i].Flip(_sequence, start + i * cardStagger, cardDuration);
        start += Mathf.Max(0, cards.Length - 1) * cardStagger + cardDuration;
        if (_opening)
        {
            _sequence.Insert(start, promptMask.DOSizeDelta(_promptSize, promptDuration).SetEase(Ease.OutCubic));
            _sequence.Insert(start, promptFade.DOFade(1f, promptDuration));
        }
        _opening = false;
        _sequence.OnComplete(() =>
        {
            _sequence = null;
            SetBusy(false);
            SetIdle(cardIdle, true);
            promptIdle.enabled = true;
        });
    }

    public void ShowComparison()
    {
        SetIdle(cardIdle, false);
        SetIdle(comparisonIdle, true);
    }

    public void ReturnToChoices()
    {
        SetIdle(comparisonIdle, false);
        SetIdle(cardIdle, true);
    }

    public void CancelAndRestore()
    {
        if (!_initialized) return;
        _sequence?.Kill();
        _sequence = null;
        _opening = false;
        SetIdle(cardIdle, false);
        SetIdle(comparisonIdle, false);
        promptIdle.enabled = false;
        background.Restore();
        backgroundRays?.Restore();
        moon.Restore();
        foreach (var slot in slots) slot.Restore();
        foreach (var card in cards) card.Restore();
        counters.alpha = starTrails.alpha = promptFade.alpha = 1f;
        promptMask.sizeDelta = _promptSize;
        SetBusy(false);
    }

    private void SetBusy(bool busy)
    {
        IsBusy = busy;
        interaction.interactable = !busy;
        inputBlocker.SetActive(busy);
    }

    private static void SetIdle(UIAmbientMotion[] motions, bool enabled)
    {
        foreach (var motion in motions) motion.enabled = enabled;
    }

    private void OnDisable() { CancelAndRestore(); }
}
