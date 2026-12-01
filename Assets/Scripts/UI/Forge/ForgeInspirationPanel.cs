using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 将骰子的启迪历史放在九个手工锚点周围。选择仅高亮，刻印后按轮次串联已选节点。
/// </summary>
public class ForgeInspirationPanel : MonoBehaviour
{
    private const int OptionsPerRound = 3;
    private const int RoundCount = 3;
    private const float LinkRevealDuration = 0.5f;
    private const float CommitPulseDuration = 0.32f;

    public Transform optionsContainer;
    public Transform linesContainer;
    public RectTransform spellAnchor;
    public RectTransform[] optionAnchors = new RectTransform[OptionsPerRound * RoundCount];
    public GameObject optionButtonPrefab;

    [SerializeField] private float optionAppearDuration = 0.35f;

    private readonly Dictionary<ForgeInspiration, NodeView> _nodes = new Dictionary<ForgeInspiration, NodeView>();
    private PlayerDice _dice;
    private ForgeInspiration _selected;
    private int _visualVersion;

    private sealed class NodeView
    {
        public ForgeInspiration inspiration;
        public ForgeOptionButton button;
        public RectTransform root;
        public ForgeNodeMotion motion;
        public ForgeLinkGraphic link;
        public Coroutine appearance;
        public bool appearing;
        public bool feedbackActive;
        public bool selectable;
        public float targetAlpha = 1f;
    }

    public void Refresh(PlayerDice dice, ForgeInspiration newest, Func<ForgeInspiration, bool> canSelect)
    {
        if (_dice != dice) Clear();
        _dice = dice;
        if (dice == null || optionsContainer == null || optionButtonPrefab == null) return;

        int currentRound = GetCurrentRound(dice);
        HashSet<ForgeInspiration> visible = new HashSet<ForgeInspiration>();
        if (dice.forgeInspirations != null)
        {
            foreach (ForgeInspiration inspiration in dice.forgeInspirations)
            {
                if (inspiration == null || inspiration.affix == null || !HasAnchor(inspiration.optionIndex)) continue;
                visible.Add(inspiration);
                bool dimmed = !inspiration.isCommitted && inspiration.slotIndex < currentRound;
                bool created = !_nodes.TryGetValue(inspiration, out NodeView view);
                if (created)
                {
                    view = CreateNode(inspiration, dimmed);
                    if (view == null) continue;
                    _nodes.Add(inspiration, view);
                }

                view.selectable = !inspiration.isCommitted
                    && inspiration.slotIndex == currentRound
                    && canSelect != null && canSelect(inspiration);
                view.button.Setup(inspiration, view.selectable);
                view.motion.SetSubdued(dimmed);
                view.targetAlpha = dimmed ? 0.38f : 1f;
                if (!view.appearing && !view.feedbackActive) view.button.SetDimmed(dimmed);
                if (created && inspiration == newest)
                    view.appearance = StartCoroutine(Appear(view, _visualVersion));
            }
        }

        List<ForgeInspiration> removed = new List<ForgeInspiration>();
        foreach (KeyValuePair<ForgeInspiration, NodeView> pair in _nodes)
            if (!visible.Contains(pair.Key)) removed.Add(pair.Key);
        foreach (ForgeInspiration inspiration in removed)
        {
            DestroyNode(_nodes[inspiration]);
            _nodes.Remove(inspiration);
        }

        if (_selected != null && (!_nodes.ContainsKey(_selected)
            || _selected.isCommitted || _selected.slotIndex != currentRound))
            _selected = null;
        RefreshSelection();
    }

    public void Select(ForgeInspiration inspiration)
    {
        if (inspiration != null && (!_nodes.TryGetValue(inspiration, out NodeView view) || !view.selectable)) return;
        _selected = inspiration;
        RefreshSelection();
    }

    /// <summary>业务刻印成功后调用；连线长到节点，再播放独立于按钮悬停反馈的小幅放大。</summary>
    public IEnumerator PlayCommitFeedback(ForgeInspiration chosen)
    {
        if (chosen == null || !chosen.isCommitted || !_nodes.TryGetValue(chosen, out NodeView view)
            || !isActiveAndEnabled || view.feedbackActive) yield break;

        int version = _visualVersion;
        StopAppearance(view);
        _selected = null;
        view.selectable = false;
        view.feedbackActive = true;
        view.targetAlpha = 1f;
        view.button.Setup(chosen, false);
        view.button.SetDimmed(false);
        if (view.link != null)
        {
            view.link.SetRevealProgress(0f);
        }
        RefreshSelection();

        try
        {
            for (float elapsed = 0f; elapsed < LinkRevealDuration; elapsed += Time.unscaledDeltaTime)
            {
                if (!IsVisualActive(view, version)) yield break;
                if (view.link != null)
                    view.link.SetRevealProgress(Mathf.SmoothStep(0f, 1f, elapsed / LinkRevealDuration));
                yield return null;
            }
            if (!IsVisualActive(view, version)) yield break;
            if (view.link != null) view.link.SetRevealProgress(1f);

            for (float elapsed = 0f; elapsed < CommitPulseDuration; elapsed += Time.unscaledDeltaTime)
            {
                if (!IsVisualActive(view, version)) yield break;
                float pulse = Mathf.Sin(Mathf.PI * elapsed / CommitPulseDuration);
                view.root.localScale = Vector3.one * (1f + 0.13f * pulse);
                yield return null;
            }
        }
        finally
        {
            view.feedbackActive = false;
            if (view.root != null) view.root.localScale = Vector3.one;
            if (view.link != null) view.link.SetRevealProgress(1f);
        }
    }

    public void Clear()
    {
        _visualVersion++;
        StopAllCoroutines();
        foreach (NodeView view in _nodes.Values) DestroyNode(view);
        _nodes.Clear();
        _selected = null;
        _dice = null;
    }

    public int FindFreeOptionIndex(PlayerDice dice)
    {
        int round = GetCurrentRound(dice);
        if (round < 0 || round >= RoundCount) return -1;
        int count = 0;
        if (dice.forgeInspirations != null)
            foreach (ForgeInspiration inspiration in dice.forgeInspirations)
                if (inspiration != null && inspiration.slotIndex == round) count++;
        return count < OptionsPerRound ? round * OptionsPerRound + count : -1;
    }

    public GameObject FindOptionObject(ForgeInspiration inspiration)
    {
        return inspiration != null && _nodes.TryGetValue(inspiration, out NodeView view)
            ? view.button.gameObject : null;
    }

    private NodeView CreateNode(ForgeInspiration inspiration, bool dimmed)
    {
        GameObject motionObject = new GameObject("InspirationMotion_" + inspiration.optionIndex,
            typeof(RectTransform), typeof(ForgeNodeMotion));
        RectTransform root = (RectTransform)motionObject.transform;
        root.SetParent(optionsContainer, false);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.position = optionAnchors[inspiration.optionIndex].position;

        GameObject instance = Instantiate(optionButtonPrefab, root);
        ForgeOptionButton button = instance.GetComponent<ForgeOptionButton>();
        RectTransform buttonRect = instance.transform as RectTransform;
        if (button == null || buttonRect == null)
        {
            motionObject.SetActive(false);
            Destroy(motionObject);
            Debug.LogError("启迪节点预制体需要 ForgeOptionButton 和 RectTransform。", this);
            return null;
        }
        root.sizeDelta = buttonRect.sizeDelta;
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = Vector2.zero;
        NodeView view = new NodeView
        {
            inspiration = inspiration,
            button = button,
            root = root,
            motion = motionObject.GetComponent<ForgeNodeMotion>()
        };
        view.motion.Initialize(root.anchoredPosition, GetMotionSeed(_dice.uid, inspiration.optionIndex), dimmed);
        if (linesContainer != null && spellAnchor != null)
        {
            GameObject lineObject = new GameObject("InspirationLink_" + inspiration.optionIndex,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(ForgeLinkGraphic));
            RectTransform lineRect = (RectTransform)lineObject.transform;
            lineRect.SetParent(linesContainer, false);
            lineRect.anchorMin = Vector2.zero;
            lineRect.anchorMax = Vector2.one;
            lineRect.offsetMin = lineRect.offsetMax = Vector2.zero;
            view.link = lineObject.GetComponent<ForgeLinkGraphic>();
            view.link.SetRevealProgress(inspiration.isCommitted ? 1f : 0f);
            // 所有节点创建完成后再绑定上一轮，避免历史列表顺序影响连线。
            lineObject.SetActive(false);
        }
        return view;
    }

    private IEnumerator Appear(NodeView view, int version)
    {
        view.appearing = true;
        float duration = Mathf.Max(0.01f, optionAppearDuration);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (!IsVisualActive(view, version)) yield break;
            float t = Mathf.Clamp01(elapsed / duration);
            view.root.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, 1f - Mathf.Pow(1f - t, 3f));
            if (view.button.group != null)
                view.button.group.alpha = Mathf.SmoothStep(0f, 1f, t) * view.targetAlpha;
            yield return null;
        }
        ResetAppearance(view);
    }

    private void StopAppearance(NodeView view)
    {
        if (view.appearance != null) StopCoroutine(view.appearance);
        ResetAppearance(view);
    }

    private static void ResetAppearance(NodeView view)
    {
        view.appearance = null;
        view.appearing = false;
        if (view.root != null) view.root.localScale = Vector3.one;
        if (view.button != null && view.button.group != null) view.button.group.alpha = view.targetAlpha;
    }

    private void RefreshSelection()
    {
        foreach (KeyValuePair<ForgeInspiration, NodeView> pair in _nodes)
        {
            NodeView view = pair.Value;
            bool committed = pair.Key.isCommitted;
            view.button.SetSelected(committed || pair.Key == _selected);
            if (view.link == null) continue;
            RectTransform source = GetLinkSource(pair.Key);
            view.link.SetAnchors(source, GetIconAnchor(view));
            if (!view.feedbackActive) view.link.SetRevealProgress(committed ? 1f : 0f);
            view.link.gameObject.SetActive(committed && source != null);
        }
    }

    private RectTransform GetLinkSource(ForgeInspiration inspiration)
    {
        if (inspiration.slotIndex == 0) return spellAnchor;
        foreach (KeyValuePair<ForgeInspiration, NodeView> pair in _nodes)
            if (pair.Key.isCommitted && pair.Key.slotIndex == inspiration.slotIndex - 1)
                return GetIconAnchor(pair.Value);
        return null;
    }

    private static RectTransform GetIconAnchor(NodeView view)
    {
        return view.button.iconImage != null
            ? view.button.iconImage.rectTransform
            : (RectTransform)view.button.transform;
    }

    private bool IsVisualActive(NodeView view, int version)
    {
        return version == _visualVersion && isActiveAndEnabled
            && view.root != null && view.root.gameObject.activeInHierarchy;
    }

    private bool HasAnchor(int index)
    {
        return optionAnchors != null && index >= 0 && index < optionAnchors.Length && optionAnchors[index] != null;
    }

    private static int GetMotionSeed(string diceUid, int optionIndex)
    {
        unchecked
        {
            uint hash = 2166136261u;
            if (diceUid != null)
                foreach (char character in diceUid) hash = (hash ^ character) * 16777619u;
            return (int)(hash ^ ((uint)optionIndex * 2654435761u));
        }
    }

    private static int GetCurrentRound(PlayerDice dice)
    {
        if (dice?.forgeSlots == null || dice.forgeSlots.Count < RoundCount) return -1;
        for (int i = 0; i < RoundCount; i++)
            if (dice.forgeSlots[i] == null) return -1;
        for (int i = 0; i < RoundCount; i++)
            if (!dice.forgeSlots[i].isForged) return i;
        return RoundCount;
    }

    private void OnEnable()
    {
        foreach (NodeView view in _nodes.Values) view.motion.Resume();
        RefreshSelection();
    }

    private void OnDisable()
    {
        _visualVersion++;
        StopAllCoroutines();
        foreach (NodeView view in _nodes.Values) CancelVisuals(view);
    }

    private void CancelVisuals(NodeView view)
    {
        StopAppearance(view);
        view.feedbackActive = false;
        if (view.motion != null) view.motion.Pause();
        if (view.link != null) view.link.SetRevealProgress(view.inspiration.isCommitted ? 1f : 0f);
    }

    private void DestroyNode(NodeView view)
    {
        CancelVisuals(view);
        if (view.root != null)
        {
            view.root.gameObject.SetActive(false);
            Destroy(view.root.gameObject);
        }
        if (view.link != null)
        {
            view.link.gameObject.SetActive(false);
            Destroy(view.link.gameObject);
        }
    }
}
