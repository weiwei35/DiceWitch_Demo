using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine.UI;

public class DiceThrower : MonoBehaviour
{
    public static DiceThrower Instance;

    [Header("Dice Prefab")]
    [Tooltip("新的纯 2D UI 骰子预制体。运行时战斗与地图只使用它。")]
    public GameObject dice2DPrefab;
    [Tooltip("战斗骰子所在的固定 UI 容器。")]
    public RectTransform battleDiceContainer;
    [Tooltip("任何骰子未配置专属样式时使用的六面与翻滚动画。")]
    public Dice2DVisualProfileSO defaultDice2DProfile;

    [HideInInspector] public GameObject dicePrefab;
    [HideInInspector] public Transform spawnPoint;

    [Header("In-place Roll Settings")]
    public float rollSpinDuration = 1.1f;
    public float rollSettleDuration = 0.32f;
    public float rollStopInterval = 0.16f;
    public float randomSpinSpeed = 1260f;

    [Header("Player Round Launch Presentation")]
    [Tooltip("骰子从手部飞向排列位置所需时间。")]
    [Min(0.01f)] public float launchFlightDuration = 0.24f;
    [Tooltip("相邻骰子开始飞出的时间间隔；小于飞行时间时会形成连续飞出的节奏。")]
    [Min(0f)] public float launchInterval = 0.07f;
    [Tooltip("骰子生成时相对正常尺寸的比例。")]
    [Range(0.001f, 1f)] public float launchStartScale = 0.06f;
    [HideInInspector] public float launchArcHeight = 0.055f;
    [Tooltip("抵达前放大的轻微过冲倍数，用于产生回弹感。")]
    [Range(1f, 1.3f)] public float launchScaleOvershoot = 1.07f;
    [Tooltip("2D 飞行弧线高度（UI 像素）。")]
    [Min(0f)] public float launchArcHeightPixels = 48f;
    [Tooltip("玩家将骰子投向目标的飞行时间。")]
    [Min(0.01f)] public float diceUseFlightDuration = 0.35f;
    [Tooltip("玩家将骰子投向目标时的 2D 弧线高度（UI 像素）。")]
    [Min(0f)] public float diceUseArcHeightPixels = 90f;

    [Header("Layout Settings (整理排版)")]
    [HideInInspector] public Transform layoutCenter;
    [HideInInspector] public float diceSpacing = 0.16f;
    public float layoutTweenDuration = 0.4f;

    [Header("Battle Arc Layout (左手弧形排布)")]
    [Tooltip("弧线中心相对 Battle Dice Container 的偏移，不跟随左手动画。")]
    public Vector2 arcCenterOffsetPixels = new Vector2(-20f, -300f);
    [Tooltip("弧线的水平、垂直半径。骰面始终保持正向。")]
    public Vector2 arcRadiusPixels = new Vector2(285f, 210f);
    [Tooltip("相邻位置的角度间隔。少量骰子居中，多颗骰子向左右展开。")]
    [Range(5f, 60f)] public float arcSlotAngleDegrees = 30f;
    [HideInInspector] public float diceSize = 0.1f;
    [Tooltip("2D 骰子的稳定布局/点击框尺寸。")]
    [Min(1f)] public float diceHitboxSizePixels = 148f;

    [Header("Elemental Split")]
    [HideInInspector] public GameObject elementMiniDicePrefab;
    [HideInInspector] public float miniDiceColumnSpacing = 0.07f;
    [HideInInspector] public float miniDiceRowSpacing = 0.07f;
    [Min(1f)] public float miniDiceColumnSpacingPixels = 48f;
    [Min(1f)] public float miniDiceRowSpacingPixels = 48f;
    [Range(0.1f, 1f)] public float elementMiniScale = 0.46f;
    [Min(0.05f)] public float splitAnimationDuration = 0.3f;
    [Tooltip("元素小骰消耗后，剩余小骰在同一格内重新紧凑排列的时间。")]
    [Min(0f)] public float elementVolleyRepackDuration = 0.12f;
    [Tooltip("本次并行法术响应完成后，到下一颗元素小骰发射前的节奏间隔。")]
    [Min(0f)] public float elementVolleyInterval = 0.06f;

    [Header("Spell Response Animation")]
    [HideInInspector] public float flipDuration = 0.35f;
    [Tooltip("法术改变物理面时播放 2D 翻滚动画的时长；默认约为完整炼金动画的一半。")]
    [Min(0.05f)] public float spellRollDuration = 0.34f;
    [Tooltip("炼金学派在翻滚前额外抖动的时长。")]
    [Min(0f)] public float alchemyShakeDuration = 0.12f;
    [Min(0f)] public float responseInterval = 0.08f;
    [HideInInspector] public float alchemyShakeStrength = 0.035f;
    [Tooltip("任意学派响应特效的自动销毁时间。")]
    [Min(0f)] public float spellVfxLifetime = 1.2f;
    [HideInInspector] public float arcaneSpinSpeed = 900f;
    [Tooltip("2D 炼金响应抖动幅度（UI 像素）。")]
    [Min(0f)] public float alchemyShakeStrengthPixels = 8f;

    [HideInInspector] public Material battleDiceBodyMaterial;
    [HideInInspector] public Material battleDiceFaceMaterial;

    void Awake() { Instance = this; }

    private Transform _container;
    private List<PhysicsDice> _highlightedDiceList = new List<PhysicsDice>();
    private Dictionary<PhysicsDice, Color> _highlightOriginalColors = new Dictionary<PhysicsDice, Color>();
    private List<PhysicsDice> activeDiceList = new List<PhysicsDice>();

    // Positions survive consumption for the entire round. Split members share
    // their source's slot, even when a squad later loses members or regroups.
    private readonly List<float> _battleArcOffsets = new List<float>();
    private readonly Dictionary<PhysicsDice, int> _battleArcSlotByDice = new Dictionary<PhysicsDice, int>();

    private struct LayoutSlot
    {
        public PhysicsDice dice;
        public DiceSquadGroup squad;
        public MiniDiceCluster miniCluster;
    }
    
    private int _settledDiceCount = 0;
    private int _totalDiceExpected = 0; 
    private Coroutine _throwCoroutine;
    private Coroutine _readyCoroutine;
    private Animator _activeHandRollAnimator;
    private bool _diceReadyForInput;
    private bool _roundOpeningPrepared;
    private bool _isSpellResponding;
    private bool _deferSettlementLayout;
    private Coroutine _spellResponseCoroutine;
    private Coroutine _elementVolleyCoroutine;
    private readonly List<Coroutine> _parallelSpellResponseCoroutines = new List<Coroutine>();
    private bool _battleDiceVisualsActive;
    private bool _standaloneDiceMode;

    public bool AreDiceReadyForInput => _diceReadyForInput && !IsAnyDiceRolling();
    public IReadOnlyList<PhysicsDice> ActiveDice => activeDiceList;

    public void RegisterDice(PhysicsDice dice)
    {
        if (!activeDiceList.Contains(dice))
        {
            ApplyBattleHandDraw(dice);
            AttachDiceToContainer(dice);
            activeDiceList.Add(dice);
            dice.OnDiceSettled += HandleSingleDiceSettled;
            _totalDiceExpected++;
        }
    }

    public void RegisterSettledDice(PhysicsDice dice)
    {
        if (dice == null || activeDiceList.Contains(dice)) return;

        ApplyBattleHandDraw(dice);
        AttachDiceToContainer(dice);
        activeDiceList.Add(dice);
        dice.OnDiceSettled += HandleSingleDiceSettled;
        _totalDiceExpected++;
        _settledDiceCount++;
    }

    public void TryOrganizeDiceLayout()
    {
        if (_deferSettlementLayout) return;

        if (_settledDiceCount >= _totalDiceExpected && _totalDiceExpected > 0 && !IsAnyDiceRolling())
        {
            OrganizeDiceLayout();
        }
    }

    public bool IsAnyDiceRolling()
    {
        foreach (var dice in activeDiceList)
            if (dice != null && dice.isRolling) return true;
        return false;
    }

    private void AttachDiceToContainer(PhysicsDice dice)
    {
        if (dice == null) return;

        if (_container == null)
            _container = battleDiceContainer != null ? battleDiceContainer : new GameObject("--- Dice Container ---").transform;

        if (dice.transform.parent == null || dice.View2D == null)
            dice.transform.SetParent(_container, dice.View2D == null);

        if (dice.View2D == null && dicePrefab != null)
            SetLayerRecursively(dice.gameObject, dicePrefab.layer);
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null) return;

        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    public void SpawnAndThrow(
        List<BattleDiceEntry> diceEntries,
        Animator handRollAnimator,
        string handRollStateName,
        RectTransform launchAnchor)
    {
        ClearOldDice();
        ResetBattleArcSlots(diceEntries.Count);
        _standaloneDiceMode = false;
        _battleDiceVisualsActive = true;
        _diceReadyForInput = false;
        _roundOpeningPrepared = false;
        BattleManager.Instance?.SetDiceSpellResponseActive(true);

        _totalDiceExpected = diceEntries.Count; 
        _container = battleDiceContainer != null
            ? battleDiceContainer
            : _container != null ? _container : new GameObject("--- Dice Container ---").transform;

        if (_throwCoroutine != null) StopCoroutine(_throwCoroutine);
        _throwCoroutine = StartCoroutine(CinematicThrowSequence(
            diceEntries,
            handRollAnimator,
            handRollStateName,
            launchAnchor));
    }

    // =========================================================
    // 【核心演出】手部摇骰 -> 结果面朝上生成 -> 依次弧线飞到排列位置
    // =========================================================
    private IEnumerator CinematicThrowSequence(
        List<BattleDiceEntry> diceEntries,
        Animator handRollAnimator,
        string handRollStateName,
        RectTransform launchAnchor)
    {
        int count = diceEntries.Count;
        if (count == 0)
        {
            _roundOpeningPrepared = true;
            _diceReadyForInput = true;
            BattleManager.Instance?.SetDiceSpellResponseActive(false);
            _throwCoroutine = null;
            yield break;
        }

        yield return PlayHandRollOnce(handRollAnimator, handRollStateName);

        Vector3 fallbackLaunchPosition = spawnPoint != null
            ? spawnPoint.position
            : GetLayoutSlotPos(0, count);
        Vector3 launchPosition = launchAnchor != null ? launchAnchor.position : fallbackLaunchPosition;
        Vector3 arcOffset = GetCanvasVector(Vector2.up * launchArcHeightPixels);
        List<PhysicsDice> launchedDice = new List<PhysicsDice>(count);
        int completedFlights = 0;

        for (int i = 0; i < count; i++)
        {
            var entry = diceEntries[i];
            Vector3 targetPos = GetLayoutSlotPos(i, count);

            PhysicsDice pDice = CreateDiceInstance(entry.combatData, entry.sourceRef, entry.forcedResultValue, _container, launchPosition);
            GameObject newDiceObj = pDice != null ? pDice.gameObject : null;
            if (pDice != null)
            {
                ApplyBattleHandDraw(pDice);

                int resultFaceIndex = pDice.DetermineRollResultFaceIndex();
                if (!pDice.PrepareRollResult(resultFaceIndex, false))
                {
                    Destroy(newDiceObj);
                    continue;
                }

                activeDiceList.Add(pDice);
                _battleArcSlotByDice[pDice] = i;
                launchedDice.Add(pDice);
                pDice.OnDiceSettled += HandleSingleDiceSettled;
                pDice.StopMotionAndSetKinematic(true);

                Vector3 finalScale = pDice.transform.localScale;
                pDice.transform.localScale = finalScale * launchStartScale;
                pDice.BeginVisualRoll(launchFlightDuration, resultFaceIndex);
                StartLaunchTween(
                    pDice,
                    launchPosition,
                    targetPos,
                    arcOffset,
                    finalScale,
                    () =>
                    {
                        if (pDice != null) pDice.SnapFaceUp(resultFaceIndex);
                        completedFlights++;
                    });
            }
            else
            {
                Debug.LogError("2D 骰子预制体缺少 PhysicsDice，无法播放玩家回合投骰演出。", newDiceObj);
                if (newDiceObj != null) Destroy(newDiceObj);
            }

            if (launchInterval > 0f && i < count - 1)
                yield return new WaitForSeconds(launchInterval);
        }

        _totalDiceExpected = launchedDice.Count;
        if (_totalDiceExpected == 0)
        {
            _roundOpeningPrepared = true;
            _diceReadyForInput = true;
            BattleManager.Instance?.SetDiceSpellResponseActive(false);
            _throwCoroutine = null;
            yield break;
        }

        yield return new WaitUntil(() => completedFlights >= launchedDice.Count);

        // 所有骰子到达后才提交游戏结算，避免飞行途中触发分裂或其他连锁。
        _deferSettlementLayout = true;
        try
        {
            foreach (PhysicsDice dice in launchedDice)
            {
                if (dice != null)
                    dice.CompletePreparedRoll();
            }
        }
        finally
        {
            _deferSettlementLayout = false;
        }

        bool topologyChanged = activeDiceList.Count != launchedDice.Count
            || activeDiceList.Any(dice => dice == null || !launchedDice.Contains(dice));

        if (topologyChanged)
        {
            OrganizeDiceLayout();
        }
        else
        {
            ScheduleDiceReady(0f);
        }

        _throwCoroutine = null;
    }

    private IEnumerator PlayHandRollOnce(Animator animator, string stateName)
    {
        if (animator == null
            || animator.runtimeAnimatorController == null
            || !animator.gameObject.activeInHierarchy)
        {
            yield break;
        }

        int stateHash = Animator.StringToHash(stateName);
        if (string.IsNullOrWhiteSpace(stateName) || !animator.HasState(0, stateHash))
        {
            Debug.LogWarning($"PlayerHand_Left Animator 找不到状态：{stateName}，本回合将跳过手部摇骰动画。", animator);
            yield break;
        }

        _activeHandRollAnimator = animator;
        animator.enabled = true;
        animator.Play(stateHash, 0, 0f);
        animator.Update(0f);
        yield return null;

        while (animator != null
            && animator.isActiveAndEnabled
            && animator.gameObject.activeInHierarchy
            && (animator.IsInTransition(0)
                || animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f))
        {
            yield return null;
        }

        // 禁用 Animator 以保持作者制作的最后一帧，下一回合会从第 0 帧重新播放。
        if (animator != null)
            animator.enabled = false;
        if (_activeHandRollAnimator == animator)
            _activeHandRollAnimator = null;
    }

    private void StartLaunchTween(
        PhysicsDice dice,
        Vector3 startPosition,
        Vector3 targetPosition,
        Vector3 arcOffset,
        Vector3 finalScale,
        TweenCallback onComplete)
    {
        float duration = Mathf.Max(0.01f, launchFlightDuration);
        float progress = 0f;
        Transform diceTransform = dice.transform;

        Tween moveTween = DOTween.To(
                () => progress,
                value =>
                {
                    progress = value;
                    if (diceTransform == null) return;

                    Vector3 linearPosition = Vector3.LerpUnclamped(startPosition, targetPosition, value);
                    float arc = 4f * value * (1f - value);
                    diceTransform.position = linearPosition + arcOffset * arc;
                },
                1f,
                duration)
            .SetEase(Ease.OutCubic)
            .SetTarget(diceTransform);

        Sequence scaleTween = DOTween.Sequence()
            .Append(diceTransform.DOScale(finalScale * launchScaleOvershoot, duration * 0.8f).SetEase(Ease.OutCubic))
            .Append(diceTransform.DOScale(finalScale, duration * 0.2f).SetEase(Ease.InOutSine));

        DOTween.Sequence()
            .Join(moveTween)
            .Join(scaleTween)
            .SetTarget(diceTransform)
            .OnComplete(onComplete);
    }

    private Vector3 GetCanvasVector(Vector2 localVector)
    {
        RectTransform container = _container as RectTransform;
        return container != null ? container.TransformVector(localVector) : (Vector3)localVector;
    }

    public PhysicsDice SpawnSingleDice(RuntimeDiceData data, PlayerDice sourceRef = null)
    {
        _standaloneDiceMode = false;
        _battleDiceVisualsActive = true;
        _diceReadyForInput = false;
        _container = battleDiceContainer != null ? battleDiceContainer : _container;
        PruneBattleArcOwners();
        Vector3 targetPos = GetLayoutSlotPos(0, 1);
        PhysicsDice pDice = CreateDiceInstance(data, sourceRef, 0, _container, targetPos);
        if (pDice != null)
        {
            ApplyBattleHandDraw(pDice);
            pDice.SnapFaceUp(pDice.GetMaxValueFaceIndex());
            activeDiceList.Add(pDice);
            pDice.transform.position = GetBattleArcSlotWorld(GetOrAssignBattleArcSlot(pDice));
            pDice.OnDiceSettled += HandleSingleDiceSettled;
            _totalDiceExpected++;

            RollDiceInPlace(pDice, 0);

            return pDice;
        }
        return null;
    }

    public PhysicsDice SpawnIdleSingleDice(
        RuntimeDiceData data,
        PlayerDice sourceRef = null,
        RectTransform container = null,
        Dice2DVisualProfileSO visualProfileOverride = null,
        int initialFaceIndex = -1)
    {
        _battleDiceVisualsActive = false;
        _standaloneDiceMode = true;
        _container = container != null ? container : battleDiceContainer != null ? battleDiceContainer : _container;
        Vector3 targetPos = _container != null ? _container.position : transform.position;
        PhysicsDice pDice = CreateDiceInstance(data, sourceRef, 0, _container, targetPos, visualProfileOverride);
        if (pDice == null) return null;

        int faceIndex = initialFaceIndex >= 0 ? initialFaceIndex : pDice.GetMaxValueFaceIndex();
        pDice.ForceSetValue(Mathf.Clamp(faceIndex, 0, 5));
        pDice.SnapFaceUp(Mathf.Clamp(faceIndex, 0, 5));
        RegisterDice(pDice);

        pDice.StopMotionAndSetKinematic(true);

        _settledDiceCount = 0;
        _totalDiceExpected = 1;
        _diceReadyForInput = true;
        return pDice;
    }

    public void RollExistingSingleDice(PhysicsDice dice)
    {
        if (dice == null) return;

        if (!activeDiceList.Contains(dice))
        {
            RegisterDice(dice);
        }

        _settledDiceCount = 0;
        _totalDiceExpected = 1;
        _diceReadyForInput = false;
        RollDiceInPlace(dice, 0);
    }

    public void RollDiceInPlace(PhysicsDice dice, int stopOrderIndex = 0)
    {
        if (dice == null) return;

        dice.SetHandDrawSettled(false);
        int resultFaceIndex = dice.DetermineRollResultFaceIndex();
        float duration = Mathf.Max(rollSettleDuration, rollSpinDuration + Mathf.Max(0, stopOrderIndex) * rollStopInterval);
        dice.RollInPlace(resultFaceIndex, duration, rollSettleDuration, randomSpinSpeed);
    }

    public bool TryBeginPlayerDiceUse(PhysicsDice dice)
    {
        if (dice == null || !AreDiceReadyForInput || !activeDiceList.Contains(dice))
            return false;

        _diceReadyForInput = false;
        BattleManager.Instance?.SetDiceSpellResponseActive(true);
        return true;
    }

    public PhysicsDice SpawnSettledDice(
        RuntimeDiceData data,
        PlayerDice sourceRef,
        Vector3 worldPosition,
        float scale = 1f)
    {
        _container = battleDiceContainer != null ? battleDiceContainer : _container;
        PhysicsDice dice = CreateDiceInstance(data, sourceRef, 0, _container, worldPosition);
        if (dice == null) return null;
        dice.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
        dice.ForceSetValue(0);
        RegisterSettledDice(dice);
        return dice;
    }

    private PhysicsDice CreateDiceInstance(
        RuntimeDiceData data,
        PlayerDice sourceRef,
        int forcedResultValue,
        Transform parent,
        Vector3 worldPosition,
        Dice2DVisualProfileSO visualProfileOverride = null)
    {
        GameObject instance;
        if (dice2DPrefab != null)
        {
            instance = Instantiate(dice2DPrefab, parent, false);
        }
        else
        {
            instance = CreateRuntimeDice2DObject(parent);
            Debug.LogWarning("DiceThrower 未配置 Dice2D Prefab，已使用运行时后备对象。", this);
        }

        instance.transform.position = worldPosition;
        instance.transform.localRotation = Quaternion.identity;
        PhysicsDice dice = instance.GetComponent<PhysicsDice>();
        if (dice == null)
        {
            Destroy(instance);
            return null;
        }

        dice.Initialize(data, sourceRef, forcedResultValue, visualProfileOverride);
        return dice;
    }

    private GameObject CreateRuntimeDice2DObject(Transform parent)
    {
        GameObject root = new GameObject("Dice2D(Runtime)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.SetParent(parent, false);
        rootRect.sizeDelta = Vector2.one * diceHitboxSizePixels;
        Image hit = root.GetComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0.001f);

        GameObject visualObject = new GameObject("Visual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform visualRect = visualObject.GetComponent<RectTransform>();
        visualRect.SetParent(rootRect, false);
        visualRect.anchorMin = visualRect.anchorMax = visualRect.pivot = new Vector2(0.5f, 0.5f);
        Image visual = visualObject.GetComponent<Image>();
        visual.raycastTarget = false;

        root.AddComponent<Dice2DView>();
        root.AddComponent<PhysicsDice>();
        root.AddComponent<DiceDragger>();
        root.AddComponent<DiceHover>();
        return root;
    }

    // ---------------------------------------------------------
    // 阶段 3：落地静止后，重新吸附排队
    // ---------------------------------------------------------
    private void HandleSingleDiceSettled(int value)
    {
        if (_isSpellResponding) return;
        _settledDiceCount++;
        if (_standaloneDiceMode)
        {
            _diceReadyForInput = true;
            return;
        }
        TryOrganizeDiceLayout();
    }

    private void OrganizeDiceLayout(bool scheduleReady = true)
    {
        if (_standaloneDiceMode) return;

        // 清理已被外部销毁的骰子引用
        activeDiceList.RemoveAll(d => d == null);
        PruneBattleArcOwners();

        List<LayoutSlot> layoutSlots = BuildLayoutSlots();

        int count = layoutSlots.Count;
        if (count == 0) return;
        if (_battleArcOffsets.Count == 0)
            ResetBattleArcSlots(count);

        SetAllHandDrawSettled(false);

        for (int i = 0; i < count; i++)
        {
            LayoutSlot slot = layoutSlots[i];

            // 再次冻结物理，让动画接管整理
            Vector3 targetPos = GetBattleArcSlotWorld(GetOrAssignBattleArcSlot(slot.dice));

            if (slot.squad != null)
            {
                slot.squad.ArrangeAt(targetPos, layoutTweenDuration);
                continue;
            }

            if (slot.miniCluster != null)
            {
                slot.miniCluster.ArrangeAt(targetPos, 3, miniDiceColumnSpacingPixels, miniDiceRowSpacingPixels, layoutTweenDuration);
                continue;
            }

            PhysicsDice dice = slot.dice;
            if (dice == null) continue;

            dice.StopMotionAndSetKinematic(true);

            dice.transform.DOMove(targetPos, layoutTweenDuration).SetEase(Ease.OutQuad);
        }

        if (scheduleReady)
        {
            ScheduleDiceReady(layoutTweenDuration);
        }
    }

    private void ScheduleDiceReady(float delay)
    {
        if (_readyCoroutine != null)
            StopCoroutine(_readyCoroutine);
        _readyCoroutine = StartCoroutine(MarkDiceReadyAfterPresentation(delay));
    }

    private IEnumerator MarkDiceReadyAfterPresentation(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (!_roundOpeningPrepared)
        {
            _roundOpeningPrepared = true;
            yield return ProcessRoundOpening();
        }

        SetAllHandDrawSettled(true);
        _diceReadyForInput = true;
        BattleManager.Instance?.SetDiceSpellResponseActive(false);
        _readyCoroutine = null;
    }

    private List<LayoutSlot> BuildLayoutSlots()
    {
        List<LayoutSlot> slots = new List<LayoutSlot>();
        HashSet<DiceSquadGroup> addedSquads = new HashSet<DiceSquadGroup>();
        HashSet<MiniDiceCluster> addedMiniClusters = new HashSet<MiniDiceCluster>();

        foreach (var dice in activeDiceList)
        {
            if (dice == null) continue;

            DiceDragger dragger = dice.GetComponent<DiceDragger>();
            DiceSquadGroup squad = dragger != null ? dragger.squadGroup : null;

            if (dice.miniCluster != null)
            {
                if (addedMiniClusters.Add(dice.miniCluster))
                    slots.Add(new LayoutSlot { dice = dice, miniCluster = dice.miniCluster });
                continue;
            }

            if (squad != null)
            {
                if (addedSquads.Add(squad))
                    slots.Add(new LayoutSlot { dice = dice, squad = squad });
            }
            else
            {
                slots.Add(new LayoutSlot { dice = dice });
            }
        }

        return slots;
    }

    // ---------------------------------------------------------
    // Round opening is centered; later layout uses the reserved slot per die.
    // ---------------------------------------------------------
    public Vector3 GetLayoutSlotPos(int index, int count)
    {
        return ArcLocalToWorld(GetArcLocalPosition(index - (Mathf.Max(1, count) - 1) * 0.5f));
    }

    public void InheritBattleLayoutSlot(PhysicsDice source, PhysicsDice replacement)
    {
        if (_standaloneDiceMode || source == null || replacement == null) return;
        _battleArcSlotByDice[replacement] = GetOrAssignBattleArcSlot(source);
    }

    private void ResetBattleArcSlots(int count)
    {
        _battleArcOffsets.Clear();
        _battleArcSlotByDice.Clear();
        for (int i = 0; i < count; i++)
            _battleArcOffsets.Add(i - (count - 1) * 0.5f);
    }

    private void PruneBattleArcOwners()
    {
        foreach (PhysicsDice dice in _battleArcSlotByDice.Keys.ToArray())
            if (dice == null || !activeDiceList.Contains(dice))
                _battleArcSlotByDice.Remove(dice);
    }

    private int GetOrAssignBattleArcSlot(PhysicsDice dice)
    {
        if (_battleArcSlotByDice.TryGetValue(dice, out int existing))
            return existing;

        int available = -1;
        for (int i = 0; i < _battleArcOffsets.Count; i++)
        {
            if (_battleArcSlotByDice.ContainsValue(i)) continue;
            if (available < 0 || Mathf.Abs(_battleArcOffsets[i]) < Mathf.Abs(_battleArcOffsets[available]))
                available = i;
        }

        if (available < 0)
        {
            float offset = 0f;
            if (_battleArcOffsets.Count > 0)
            {
                float left = _battleArcOffsets.Min();
                float right = _battleArcOffsets.Max();
                offset = Mathf.Abs(left) <= Mathf.Abs(right) ? left - 1f : right + 1f;
            }
            available = _battleArcOffsets.Count;
            _battleArcOffsets.Add(offset);
        }

        _battleArcSlotByDice.Add(dice, available);
        return available;
    }

    private Vector3 GetBattleArcSlotWorld(int slot)
    {
        return ArcLocalToWorld(GetArcLocalPosition(_battleArcOffsets[slot]));
    }

    private Vector2 GetArcLocalPosition(float offset)
    {
        float step = Mathf.Clamp(arcSlotAngleDegrees, 5f, 60f);
        float angle = offset * step;
        float radians = Mathf.Clamp(angle, -90f, 90f) * Mathf.Deg2Rad;
        Vector2 position = arcCenterOffsetPixels + new Vector2(
            Mathf.Sin(radians) * Mathf.Max(1f, arcRadiusPixels.x),
            Mathf.Cos(radians) * Mathf.Max(1f, arcRadiusPixels.y));

        // Overflow continues outwards at the ends, never wrapping under the hand.
        float overflow = Mathf.Max(0f, Mathf.Abs(angle) - 90f) / step;
        float spacing = Mathf.Max(diceHitboxSizePixels, miniDiceColumnSpacingPixels * 2f + diceHitboxSizePixels * elementMiniScale);
        position.x += Mathf.Sign(offset) * overflow * spacing;
        return position;
    }

    private Vector3 ArcLocalToWorld(Vector2 position)
    {
        if (battleDiceContainer != null)
            return battleDiceContainer.TransformPoint(position);

        Vector3 center = layoutCenter != null ? layoutCenter.position
            : spawnPoint != null ? spawnPoint.position : transform.position;
        float scale = diceSpacing / Mathf.Max(1f, diceHitboxSizePixels);
        return center + new Vector3(position.x, 0f, position.y) * scale;
    }

    // Include reserved holes, so consuming a die never changes the tray's bounds.
    public Vector2 GetLayoutBoundsSize(int count)
    {
        Bounds bounds = GetArcLocalBounds(count);
        float width = Mathf.Max(diceHitboxSizePixels, miniDiceColumnSpacingPixels * 2f + diceHitboxSizePixels * elementMiniScale);
        float height = Mathf.Max(diceHitboxSizePixels, miniDiceRowSpacingPixels + diceHitboxSizePixels * elementMiniScale);
        Vector2 size = (Vector2)bounds.size + new Vector2(width, height);
        return battleDiceContainer != null ? size : size * (diceSpacing / Mathf.Max(1f, diceHitboxSizePixels));
    }

    private Bounds GetArcLocalBounds(int count)
    {
        int slots = _battleArcOffsets.Count > 0 ? _battleArcOffsets.Count : Mathf.Max(1, count);
        Bounds bounds = new Bounds();
        for (int i = 0; i < slots; i++)
        {
            float offset = _battleArcOffsets.Count > 0 ? _battleArcOffsets[i] : i - (slots - 1) * 0.5f;
            Vector2 position = GetArcLocalPosition(offset);
            if (i == 0) bounds = new Bounds(position, Vector3.zero);
            else bounds.Encapsulate(position);
        }
        return bounds;
    }

    public Vector3 GetLayoutCenterWorld()
    {
        return ArcLocalToWorld(GetArcLocalBounds(1).center);
    }

    public Vector3 GetOrganizedEuler(PhysicsDice dice, Camera cam, int forcedUpFaceIndex = -1)
    {
        Vector3 euler = dice.transform.eulerAngles;
        euler.x = Mathf.Round(euler.x / 90f) * 90f;
        euler.y = Mathf.Round(euler.y / 90f) * 90f;
        euler.z = Mathf.Round(euler.z / 90f) * 90f;

        if (forcedUpFaceIndex >= 0)
            return OrientFaceToCamera(dice, euler, forcedUpFaceIndex, cam);

        return OrientUpFaceToCamera(dice, euler, cam);
    }

    private Vector3 OrientFaceToCamera(PhysicsDice dice, Vector3 snappedEuler, int faceIndex, Camera cam)
    {
        Transform[] faces = dice.visualManager?.faceTransforms;
        if (faces == null || faceIndex < 0 || faceIndex >= faces.Length || faces[faceIndex] == null)
            return snappedEuler;

        Quaternion snappedRot = Quaternion.Euler(snappedEuler);
        Transform face = faces[faceIndex];
        Vector3 localFaceDir = face.localPosition.sqrMagnitude > 0.0001f ? face.localPosition.normalized : face.localRotation * Vector3.forward;
        Quaternion target = Quaternion.FromToRotation(snappedRot * localFaceDir, Vector3.up) * snappedRot;

        if (cam == null) return target.eulerAngles;

        Vector3 faceWorldUp = target * face.localRotation * Vector3.up;
        Vector3 faceUpXZ = new Vector3(faceWorldUp.x, 0, faceWorldUp.z);
        Vector3 toCamera = cam.transform.position - dice.transform.position;
        Vector3 toCameraXZ = new Vector3(toCamera.x, 0, toCamera.z);

        if (faceUpXZ.sqrMagnitude < 0.0001f || toCameraXZ.sqrMagnitude < 0.0001f)
            return target.eulerAngles;

        float angle = Vector3.SignedAngle(faceUpXZ.normalized, toCameraXZ.normalized, Vector3.up);
        float yAdjust = Mathf.Round(angle / 90f) * 90f - 90f;
        return (Quaternion.AngleAxis(yAdjust, Vector3.up) * target).eulerAngles;
    }

    private Vector3 OrientUpFaceToCamera(PhysicsDice dice, Vector3 snappedEuler, Camera cam)
    {
        if (cam == null) return snappedEuler;

        Transform[] faces = dice.visualManager?.faceTransforms;
        if (faces == null || faces.Length == 0) return snappedEuler;

        Quaternion snappedRot = Quaternion.Euler(snappedEuler);

        float maxY = -999f;
        int upFaceIndex = -1;
        for (int i = 0; i < faces.Length; i++)
        {
            Vector3 worldPos = dice.transform.position + snappedRot * faces[i].localPosition;
            if (worldPos.y > maxY)
            {
                maxY = worldPos.y;
                upFaceIndex = i;
            }
        }

        if (upFaceIndex < 0) return snappedEuler;

        Transform upFace = faces[upFaceIndex];

        Vector3 faceWorldUp = snappedRot * upFace.localRotation * Vector3.up;
        Vector3 faceUpXZ = new Vector3(faceWorldUp.x, 0, faceWorldUp.z);
        if (faceUpXZ.sqrMagnitude < 0.0001f) return snappedEuler;
        faceUpXZ.Normalize();

        Vector3 toCamera = cam.transform.position - dice.transform.position;
        Vector3 toCameraXZ = new Vector3(toCamera.x, 0, toCamera.z);
        if (toCameraXZ.sqrMagnitude < 0.0001f) return snappedEuler;
        toCameraXZ.Normalize();

        float angle = Vector3.SignedAngle(faceUpXZ, toCameraXZ, Vector3.up);
        float yAdjust = Mathf.Round(angle / 90f) * 90f - 90f;

        snappedEuler.y = (snappedEuler.y + yAdjust) % 360f;
        if (snappedEuler.y < 0) snappedEuler.y += 360f;

        return snappedEuler;
    }

    public void ClearOldDice()
    {
        if (_throwCoroutine != null) StopCoroutine(_throwCoroutine);
        if (_readyCoroutine != null) StopCoroutine(_readyCoroutine);
        if (_spellResponseCoroutine != null) StopCoroutine(_spellResponseCoroutine);
        if (_elementVolleyCoroutine != null) StopCoroutine(_elementVolleyCoroutine);
        foreach (Coroutine responseCoroutine in _parallelSpellResponseCoroutines)
            if (responseCoroutine != null) StopCoroutine(responseCoroutine);
        _parallelSpellResponseCoroutines.Clear();

        // 战斗在摇骰演出中被中断时，不能让手部 Animator 在隐藏界面后继续运行。
        if (_activeHandRollAnimator != null)
            _activeHandRollAnimator.enabled = false;
        _activeHandRollAnimator = null;

        StopHighlight();
        _throwCoroutine = null;
        _readyCoroutine = null;
        _spellResponseCoroutine = null;
        _elementVolleyCoroutine = null;
        _roundOpeningPrepared = false;
        _isSpellResponding = false;
        _deferSettlementLayout = false;
        _diceReadyForInput = false;
        _battleDiceVisualsActive = false;
        _standaloneDiceMode = false;
        _settledDiceCount = 0; 
        _totalDiceExpected = 0;

        for (int i = activeDiceList.Count - 1; i >= 0; i--)
        {
            if (activeDiceList[i] != null) Destroy(activeDiceList[i].gameObject);
        }
        activeDiceList.Clear();
        ResetBattleArcSlots(0);

        var allSquads = FindObjectsOfType<DiceSquadGroup>();
        foreach (var squad in allSquads) Destroy(squad.gameObject);
        var allMiniClusters = FindObjectsOfType<MiniDiceCluster>();
        foreach (var cluster in allMiniClusters) Destroy(cluster.gameObject);

        BattleManager.Instance?.SetDiceSpellResponseActive(false);
    }

    public int GetValidDiceCount()
    {
        int count = 0;
        foreach (var dice in activeDiceList)
            if (dice != null && dice.gameObject != null) count++;
        return count;
    }

    public void HandlePlayerDiceResolved(PhysicsDice usedDice, int usedPhysicalValue)
    {
        if (usedDice == null) return;

        activeDiceList.Remove(usedDice);
        _battleArcSlotByDice.Remove(usedDice);
        RemoveFromMiniCluster(usedDice);
        if (BattleManager.Instance != null && !BattleManager.Instance.IsBattleActive)
            return;
        _diceReadyForInput = false;

        if (_spellResponseCoroutine != null) StopCoroutine(_spellResponseCoroutine);
        _spellResponseCoroutine = StartCoroutine(ProcessUsedDiceResponses(usedPhysicalValue));
    }

    public void ConsumePlayerDiceWithoutResponse(PhysicsDice usedDice)
    {
        if (usedDice == null) return;

        activeDiceList.Remove(usedDice);
        _battleArcSlotByDice.Remove(usedDice);
        RemoveFromMiniCluster(usedDice, false);
    }

    public bool TryStartElementVolley(MiniDiceCluster cluster, BattleTarget target)
    {
        if (cluster == null
            || target == null
            || _elementVolleyCoroutine != null
            || !AreDiceReadyForInput)
        {
            return false;
        }

        _diceReadyForInput = false;
        _isSpellResponding = true;
        SetAllHandDrawSettled(false);
        BattleManager.Instance?.SetDiceSpellResponseActive(true);
        _elementVolleyCoroutine = StartCoroutine(ProcessElementVolley(cluster, target));
        return true;
    }

    private IEnumerator ProcessElementVolley(MiniDiceCluster cluster, BattleTarget target)
    {
        while (cluster != null && cluster.HasMembers && !IsElementVolleyTargetUnavailable(target))
        {
            PhysicsDice miniDice = cluster.FirstMember;
            DiceDragger attacker = miniDice != null ? miniDice.GetComponent<DiceDragger>() : null;
            if (miniDice == null || attacker == null)
            {
                if (miniDice != null)
                    cluster.RemoveMember(miniDice);
                continue;
            }

            int usedPhysicalValue = miniDice.PhysicalValue;
            DiceFaceData data = miniDice.GetCurrentData();
            BattleManager.Instance?.TriggerPlayerUseDice();
            int usedOrder = BattleManager.Instance != null ? BattleManager.Instance.diceUsedThisTurn : 1;
            int remainingAtThrow = GetValidDiceCount();

            yield return attacker.StartCoroutine(attacker.FlyAndHit(
                target,
                data,
                usedOrder,
                remainingAtThrow,
                false));

            if (cluster != null && cluster.HasMembers)
                cluster.RearrangeMembers(elementVolleyRepackDuration);

            // 每颗元素小骰都算一次骰子使用；同一次触发的其他法术并行响应。
            List<SpellResponse> responses = BuildResponses(usedPhysicalValue);
            yield return PlayResponsesInParallel(responses);

            if (elementVolleyInterval > 0f
                && cluster != null
                && cluster.HasMembers
                && !IsElementVolleyTargetUnavailable(target))
            {
                yield return new WaitForSeconds(elementVolleyInterval);
            }
        }

        if (cluster != null)
        {
            cluster.CompleteVolley();
            if (!cluster.HasMembers)
                Destroy(cluster.gameObject);
        }

        _parallelSpellResponseCoroutines.Clear();
        _elementVolleyCoroutine = null;
        _isSpellResponding = false;

        if (BattleManager.Instance != null && !BattleManager.Instance.IsBattleActive)
            yield break;

        activeDiceList.RemoveAll(dice => dice == null);
        if (activeDiceList.Count > 0)
        {
            OrganizeDiceLayout();
        }
        else
        {
            SetAllHandDrawSettled(true);
            _diceReadyForInput = true;
            BattleManager.Instance?.SetDiceSpellResponseActive(false);
        }
    }

    private static bool IsElementVolleyTargetUnavailable(BattleTarget target)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return true;

        return target.team == GameEnums.TargetTeam.Enemy
            && target is EnemyTarget enemy
            && enemy.currentHp <= 0;
    }

    private IEnumerator ProcessRoundOpening()
    {
        _isSpellResponding = true;
        BattleManager.Instance?.SetDiceSpellResponseActive(true);

        List<PhysicsDice> elementDice = activeDiceList.FindAll(dice => IsSpell(dice, DiceSpellType.Elemental));
        foreach (PhysicsDice dice in elementDice)
        {
            if (dice == null) continue;
            yield return SplitElementDice(dice);
        }

        if (elementDice.Count > 0)
        {
            OrganizeDiceLayout(false);
            if (layoutTweenDuration > 0f)
                yield return new WaitForSeconds(layoutTweenDuration);
        }

        List<SpellResponse> blackCoffinResponses = BuildResponses(0, DiceSpellType.BlackCoffin);
        yield return PlayResponses(blackCoffinResponses);
        _isSpellResponding = false;
    }

    private IEnumerator ProcessUsedDiceResponses(int usedPhysicalValue)
    {
        _isSpellResponding = true;
        SetAllHandDrawSettled(false);
        BattleManager.Instance?.SetDiceSpellResponseActive(true);

        List<SpellResponse> responses = BuildResponses(usedPhysicalValue);
        yield return PlayResponses(responses);

        activeDiceList.RemoveAll(dice => dice == null);
        if (activeDiceList.Count > 0)
        {
            OrganizeDiceLayout();
        }
        else
        {
            _diceReadyForInput = true;
            BattleManager.Instance?.SetDiceSpellResponseActive(false);
        }

        _spellResponseCoroutine = null;
        _isSpellResponding = false;
    }

    private struct SpellResponse
    {
        public PhysicsDice dice;
        public DiceSpellSO spell;
        public int targetValue;
    }

    private List<SpellResponse> BuildResponses(int usedPhysicalValue, DiceSpellType? onlyType = null)
    {
        activeDiceList.RemoveAll(dice => dice == null);
        int remainingCount = activeDiceList.Count;
        List<SpellResponse> result = new List<SpellResponse>();

        foreach (PhysicsDice dice in activeDiceList)
        {
            DiceSpellSO spell = dice != null ? dice.Spell : null;
            if (spell == null || (onlyType.HasValue && spell.spellType != onlyType.Value)) continue;

            bool responds = onlyType.HasValue
                ? spell.spellType == onlyType.Value
                : spell.spellType == DiceSpellType.Nature
                    || spell.spellType == DiceSpellType.Alchemy
                    || spell.spellType == DiceSpellType.BlackCoffin
                    || spell.spellType == DiceSpellType.Arcane;
            if (!responds) continue;

            result.Add(new SpellResponse
            {
                dice = dice,
                spell = spell,
                targetValue = DiceSpellRules.GetTargetValue(spell.spellType, dice.PhysicalValue, usedPhysicalValue, remainingCount)
            });
        }

        return result;
    }

    private IEnumerator PlayResponses(List<SpellResponse> responses)
    {
        foreach (SpellResponse response in responses)
        {
            if (response.dice == null) continue;
            yield return PlayResponse(response);
            if (responseInterval > 0f)
                yield return new WaitForSeconds(responseInterval);
        }
    }

    private IEnumerator PlayResponsesInParallel(List<SpellResponse> responses)
    {
        int pendingResponses = 0;
        List<Coroutine> currentBatch = new List<Coroutine>();

        foreach (SpellResponse response in responses)
        {
            if (response.dice == null) continue;

            pendingResponses++;
            Coroutine coroutine = StartCoroutine(PlayResponseAndSignal(
                response,
                () => pendingResponses--));
            currentBatch.Add(coroutine);
            _parallelSpellResponseCoroutines.Add(coroutine);
        }

        while (pendingResponses > 0)
            yield return null;

        foreach (Coroutine coroutine in currentBatch)
            _parallelSpellResponseCoroutines.Remove(coroutine);
    }

    private IEnumerator PlayResponseAndSignal(SpellResponse response, System.Action onComplete)
    {
        try
        {
            yield return PlayResponse(response);
        }
        finally
        {
            onComplete?.Invoke();
        }
    }

    private IEnumerator PlayResponse(SpellResponse response)
    {
        PhysicsDice dice = response.dice;
        SpawnSpellVfx(response.spell, dice);

        switch (response.spell.spellType)
        {
            case DiceSpellType.Alchemy:
                RectTransform diceRect = dice.RectTransform;
                if (alchemyShakeDuration > 0f && diceRect != null)
                    yield return diceRect.DOShakeAnchorPos(alchemyShakeDuration, alchemyShakeStrengthPixels, 12, 45f).WaitForCompletion();
                else if (alchemyShakeDuration > 0f)
                    yield return dice.transform.DOShakePosition(alchemyShakeDuration, alchemyShakeStrength, 12, 45f).WaitForCompletion();
                yield return FlipToValue(dice, response.targetValue, spellRollDuration);
                break;
            case DiceSpellType.Arcane:
                dice.RollPhysicalInPlace(dice.FindFaceIndexForValue(response.targetValue), spellRollDuration, spellRollDuration * 0.35f, arcaneSpinSpeed);
                yield return new WaitUntil(() => dice == null || !dice.isRolling);
                break;
            default:
                yield return FlipToValue(dice, response.targetValue, spellRollDuration);
                break;
        }
    }

    private IEnumerator FlipToValue(PhysicsDice dice, int value, float duration)
    {
        int faceIndex = dice.FindFaceIndexForValue(value);
        if (faceIndex < 0) yield break;

        if (dice.View2D != null)
        {
            yield return dice.PlayVisualRoll(Mathf.Max(0.05f, duration), faceIndex);
            dice.SetPhysicalResultByFaceIndex(faceIndex);
            yield break;
        }

        Quaternion target = dice.GetFaceUpRotation(faceIndex);
        Quaternion raised = Quaternion.AngleAxis(180f, Vector3.right) * target;
        yield return dice.transform.DORotateQuaternion(raised, duration * 0.55f).SetEase(Ease.InOutQuad).WaitForCompletion();
        dice.SetPhysicalResult(value);
        yield return dice.transform.DORotateQuaternion(target, duration * 0.45f).SetEase(Ease.OutCubic).WaitForCompletion();
    }

    private IEnumerator SplitElementDice(PhysicsDice source)
    {
        int count = Mathf.Clamp(source.PhysicalValue, 1, 6);
        Vector3 center = source.transform.position;
        PlayerDice parentSource = source.sourceDataRef;
        DiceSpellSO sourceSpell = source.Spell;
        Dice2DVisualProfileSO sourceProfile = source.RuntimeData != null ? source.RuntimeData.visualProfile : null;
        SpawnSpellVfx(source.Spell, source);

        yield return source.transform.DOScale(Vector3.zero, splitAnimationDuration).SetEase(Ease.InBack).WaitForCompletion();

        int sourceSlot = GetOrAssignBattleArcSlot(source);
        int sourceIndex = activeDiceList.IndexOf(source);
        activeDiceList.Remove(source);
        _battleArcSlotByDice.Remove(source);
        Destroy(source.gameObject);

        GameObject clusterObject = new GameObject($"ElementMiniCluster_{Time.frameCount}");
        clusterObject.transform.SetParent(_container);
        MiniDiceCluster cluster = clusterObject.AddComponent<MiniDiceCluster>();

        for (int i = 0; i < count; i++)
        {
            RuntimeDiceData data = BuildOnePointMiniData(sourceSpell, sourceProfile);
            PhysicsDice mini = CreateDiceInstance(data, i == 0 ? parentSource : null, 0, _container, center);
            if (mini == null)
            {
                continue;
            }

            ApplyBattleHandDraw(mini);
            mini.ForceSetValue(0);
            mini.SnapFaceUp(0);
            mini.StopMotionAndSetKinematic(true);
            mini.miniCluster = cluster;
            _battleArcSlotByDice[mini] = sourceSlot;
            cluster.members.Add(mini);
            activeDiceList.Insert(Mathf.Clamp(sourceIndex + i, 0, activeDiceList.Count), mini);

            mini.transform.localScale = Vector3.zero;
            mini.transform.DOScale(Vector3.one * elementMiniScale, splitAnimationDuration).SetEase(Ease.OutBack);
        }

        yield return new WaitForSeconds(splitAnimationDuration);
    }

    private static RuntimeDiceData BuildOnePointMiniData(DiceSpellSO sourceSpell, Dice2DVisualProfileSO sourceProfile)
    {
        RuntimeDiceData data = new RuntimeDiceData
        {
            diceName = "元素小骰",
            bodyColor = sourceSpell != null ? sourceSpell.diceColor : Color.white,
            visualProfile = sourceProfile
        };
        for (int i = 0; i < 6; i++)
            data.faces[i] = new DiceFaceData
            {
                value = 1,
                color = Color.black,
                icon = sourceSpell != null ? sourceSpell.GetFaceSprite(1) : null
            };
        return data;
    }

    private void SpawnSpellVfx(DiceSpellSO spell, PhysicsDice dice)
    {
        if (spell == null || spell.triggerVfx == null || dice == null) return;

        RectTransform vfxPrefabRect = spell.triggerVfx.transform as RectTransform;
        GameObject instance;
        if (dice.View2D != null && vfxPrefabRect != null && dice.transform.parent != null)
        {
            instance = Instantiate(spell.triggerVfx, dice.transform.parent, false);
            instance.transform.position = dice.transform.position;
            instance.transform.SetAsLastSibling();
        }
        else
        {
            Vector3 position = dice.transform.position;
            if (dice.View2D != null && Camera.main != null)
            {
                RectTransform rect = dice.RectTransform;
                Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
                Camera canvasCamera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvasCamera, position);
                Ray ray = Camera.main.ScreenPointToRay(screen);
                Plane plane = new Plane(-Camera.main.transform.forward, Vector3.zero);
                if (plane.Raycast(ray, out float distance))
                    position = ray.GetPoint(distance);
            }
            instance = Instantiate(spell.triggerVfx, position, Quaternion.identity);
        }

        Destroy(instance, Mathf.Max(0.05f, spellVfxLifetime));
    }

    private static bool IsSpell(PhysicsDice dice, DiceSpellType type)
    {
        return dice != null && dice.Spell != null && dice.Spell.spellType == type;
    }

    private void ApplyBattleHandDraw(PhysicsDice dice)
    {
        if (!_battleDiceVisualsActive || dice == null) return;
        dice.EnableBattleHandDraw(battleDiceBodyMaterial, battleDiceFaceMaterial);
    }

    private void SetAllHandDrawSettled(bool settled)
    {
        if (!_battleDiceVisualsActive) return;
        foreach (PhysicsDice dice in activeDiceList)
            if (dice != null) dice.SetHandDrawSettled(settled);
    }

    private static void RemoveFromMiniCluster(PhysicsDice dice, bool destroyEmptyCluster = true)
    {
        MiniDiceCluster cluster = dice.miniCluster;
        if (cluster == null) return;
        cluster.RemoveMember(dice);
        if (destroyEmptyCluster && !cluster.HasMembers) Destroy(cluster.gameObject);
    }

    public PhysicsDice GetFirstAvailableBattleDice()
    {
        if (!AreDiceReadyForInput) return null;

        foreach (PhysicsDice dice in activeDiceList)
        {
            if (dice == null || !dice.gameObject.activeInHierarchy || dice.isRolling)
                continue;

            DiceDragger dragger = dice.GetComponent<DiceDragger>();
            if (dragger != null && dragger.enabled)
                return dice;
        }

        return null;
    }

    public void HighlightDice(PlayerDice targetData)
    {
        StopHighlight();
        foreach (var dice in activeDiceList)
        {
            if (dice == null) continue;
            if (dice.sourceDataRef == targetData)
            {
                _highlightedDiceList.Add(dice);
                if (dice.View2D != null)
                    dice.SetHighlighted2D(true, Color.yellow);
                if (dice.diceRenderer != null)
                {
                    Color originalColor = dice.diceRenderer.material.color;
                    _highlightOriginalColors[dice] = originalColor;
                    dice.diceRenderer.material.color = Color.Lerp(originalColor, Color.yellow, 0.45f);
                }
            }
        }
    }

    public void StopHighlight()
    {
        if (_highlightedDiceList.Count > 0)
        {
            foreach (var dice in _highlightedDiceList)
            {
                if (dice != null)
                {
                    if (dice.View2D != null)
                        dice.SetHighlighted2D(false, Color.yellow);
                    if (dice.diceRenderer != null && _highlightOriginalColors.TryGetValue(dice, out Color originalColor))
                    {
                        dice.diceRenderer.material.color = originalColor;
                    }
                }
            }
            _highlightedDiceList.Clear();
            _highlightOriginalColors.Clear();
        }
    }
}
