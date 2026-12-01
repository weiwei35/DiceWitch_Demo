using System;
using System.Collections;
using DG.Tweening;
using Spine;
using Spine.Unity;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemySpineAnimationDriver : MonoBehaviour
{
    [Header("Spine References")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private CanvasGroup enemyUiCanvasGroup;

    [Header("Animation Names")]
    [SerializeField] private string idleAnimationName = "idle";
    [SerializeField] private string attackAnimationName = "attack";
    [SerializeField] private string hurtAnimationName = "hurt";

    [Header("Rendering")]
    [Tooltip("可选。用于隐藏 Spine 中仅供拼接参考的完整本体插槽，避免它与分层部件同时显示造成重影。")]
    [SpineSlot(dataField: "skeletonAnimation", includeNone: true)]
    [SerializeField] private string referenceCompositeSlotName;

    [Header("Playback")]
    [Min(0.01f)] [SerializeField] private float playbackSpeed = 1f;
    [Min(0f)] [SerializeField] private float transitionDuration = 0.08f;

    [Header("Death Presentation")]
    [Min(0f)] [SerializeField] private float deathFadeDuration = 0.45f;
    [Range(0.1f, 1f)] [SerializeField] private float deathEndScale = 0.88f;

    private int _hurtRequestVersion;
    private bool _deathSequenceStarted;
    private Vector3 _visualBaseScale = Vector3.one;

    public bool IsConfigured => skeletonAnimation != null && skeletonAnimation.SkeletonDataAsset != null;
    public SkeletonAnimation SkeletonAnimation => skeletonAnimation;

    private void Reset()
    {
        AutoAssignReferences();
    }

    private void OnValidate()
    {
        AutoAssignReferences();
        playbackSpeed = Mathf.Max(0.01f, playbackSpeed);
        transitionDuration = Mathf.Max(0f, transitionDuration);
        deathFadeDuration = Mathf.Max(0f, deathFadeDuration);
    }

    private void Awake()
    {
        AutoAssignReferences();
        if (visualRoot != null)
            _visualBaseScale = visualRoot.localScale;

        InitializeSpine();
    }

    private void Start()
    {
        PlayIdle();
    }

    private void OnDisable()
    {
        _hurtRequestVersion++;
        DOTween.Kill(this);
    }

    public IEnumerator PlayAttackAndWait()
    {
        if (_deathSequenceStarted)
            yield break;

        _hurtRequestVersion++;
        TrackEntry entry = SetAnimation(attackAnimationName, false);
        if (entry == null)
            yield break;

        bool completed = false;
        yield return WaitForTrack(entry, value => completed = value);

        if (completed && !_deathSequenceStarted)
            PlayIdle();
    }

    public void PlayHurt()
    {
        if (_deathSequenceStarted)
            return;

        int requestVersion = ++_hurtRequestVersion;
        StartCoroutine(PlayHurtRoutine(requestVersion, false, null));
    }

    public void PlayLethalHurtAndFade(Action onComplete)
    {
        if (_deathSequenceStarted)
            return;

        _deathSequenceStarted = true;
        int requestVersion = ++_hurtRequestVersion;

        if (enemyUiCanvasGroup != null)
        {
            enemyUiCanvasGroup.interactable = false;
            enemyUiCanvasGroup.blocksRaycasts = false;
        }

        StartCoroutine(PlayHurtRoutine(requestVersion, true, onComplete));
    }

    private IEnumerator PlayHurtRoutine(int requestVersion, bool lethal, Action onComplete)
    {
        TrackEntry entry = SetAnimation(hurtAnimationName, false);
        bool completed = entry == null;

        if (entry != null)
            yield return WaitForTrack(entry, value => completed = value);

        // A later hit restarted hurt. Only the final, uninterrupted request may continue.
        if (requestVersion != _hurtRequestVersion || (!completed && entry != null))
            yield break;

        if (!lethal)
        {
            if (!_deathSequenceStarted)
                PlayIdle();
            yield break;
        }

        yield return PlayDeathFade();
        onComplete?.Invoke();
    }

    private IEnumerator PlayDeathFade()
    {
        DOTween.Kill(this);

        if (deathFadeDuration <= 0f)
        {
            SetVisualAlpha(0f);
            if (visualRoot != null)
                visualRoot.localScale = _visualBaseScale * deathEndScale;
            yield break;
        }

        float startSpineAlpha = GetSpineAlpha();
        float startUiAlpha = enemyUiCanvasGroup != null ? enemyUiCanvasGroup.alpha : 1f;
        Sequence sequence = DOTween.Sequence().SetTarget(this);

        sequence.Join(DOTween.To(
            () => startSpineAlpha,
            value => SetSpineAlpha(value),
            0f,
            deathFadeDuration));

        if (enemyUiCanvasGroup != null)
        {
            sequence.Join(DOTween.To(
                () => startUiAlpha,
                value => enemyUiCanvasGroup.alpha = value,
                0f,
                deathFadeDuration));
        }

        if (visualRoot != null)
        {
            sequence.Join(visualRoot
                .DOScale(_visualBaseScale * deathEndScale, deathFadeDuration)
                .SetEase(Ease.InQuad));
        }

        yield return sequence.WaitForCompletion();
    }

    private IEnumerator WaitForTrack(TrackEntry entry, Action<bool> setCompleted)
    {
        bool completed = false;
        bool interrupted = false;
        Spine.AnimationState.TrackEntryDelegate completeHandler = _ => completed = true;
        Spine.AnimationState.TrackEntryDelegate interruptHandler = _ => interrupted = true;

        entry.Complete += completeHandler;
        entry.Interrupt += interruptHandler;

        try
        {
            while (!completed && !interrupted)
                yield return null;
        }
        finally
        {
            entry.Complete -= completeHandler;
            entry.Interrupt -= interruptHandler;
        }

        setCompleted?.Invoke(completed && !interrupted);
    }

    private TrackEntry SetAnimation(string animationName, bool loop)
    {
        if (!InitializeSpine())
            return null;

        if (string.IsNullOrWhiteSpace(animationName)
            || skeletonAnimation.Skeleton.Data.FindAnimation(animationName) == null)
        {
            Debug.LogWarning($"{name} 的 Spine 动画中找不到 '{animationName}'。", this);
            return null;
        }

        return skeletonAnimation.AnimationState.SetAnimation(0, animationName, loop);
    }

    private void PlayIdle()
    {
        if (_deathSequenceStarted)
            return;

        SetAnimation(idleAnimationName, true);
    }

    private bool InitializeSpine()
    {
        if (!IsConfigured)
            return false;

        skeletonAnimation.Initialize(false);
        if (skeletonAnimation.Skeleton == null || skeletonAnimation.AnimationState == null)
            return false;

        HideReferenceComposite();
        skeletonAnimation.timeScale = playbackSpeed;
        skeletonAnimation.AnimationState.Data.DefaultMix = transitionDuration;
        return true;
    }

    private void HideReferenceComposite()
    {
        if (string.IsNullOrWhiteSpace(referenceCompositeSlotName))
            return;

        Slot referenceSlot = skeletonAnimation.Skeleton.FindSlot(referenceCompositeSlotName);
        if (referenceSlot != null)
            referenceSlot.Attachment = null;
    }

    private float GetSpineAlpha()
    {
        return skeletonAnimation != null && skeletonAnimation.Skeleton != null
            ? skeletonAnimation.Skeleton.A
            : 1f;
    }

    private void SetSpineAlpha(float alpha)
    {
        if (skeletonAnimation != null && skeletonAnimation.Skeleton != null)
            skeletonAnimation.Skeleton.A = alpha;
    }

    private void SetVisualAlpha(float alpha)
    {
        SetSpineAlpha(alpha);
        if (enemyUiCanvasGroup != null)
            enemyUiCanvasGroup.alpha = alpha;
    }

    private void AutoAssignReferences()
    {
        if (skeletonAnimation == null)
            skeletonAnimation = GetComponentInChildren<SkeletonAnimation>(true);

        if (visualRoot == null && skeletonAnimation != null)
            visualRoot = skeletonAnimation.transform;

        if (enemyUiCanvasGroup == null)
        {
            Transform enemyUi = transform.Find("EnemyUI");
            if (enemyUi != null)
                enemyUiCanvasGroup = enemyUi.GetComponent<CanvasGroup>();
        }
    }
}
