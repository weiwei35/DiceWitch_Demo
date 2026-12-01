using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;

public class PhysicsDice : MonoBehaviour
{
    private static readonly int HandDrawSettledId = Shader.PropertyToID("_HandDrawSettled");

    public DiceVisualManager visualManager;
    public Renderer diceRenderer;
    [SerializeField] private Dice2DView view2D;
    private Rigidbody rb;
    public bool isRolling = false;
    public int finalValue = 0;

    // 存储计算出来的结果数据
    private RuntimeDiceData _sourceData;
    public DiceFaceData currentResultData; 
    private List<DiceAbilitySO> myAbilities = new List<DiceAbilitySO>(); // 运行时缓存能力
    private int _forcedResultValue = 0;
    private bool _forcedResultApplied = false;
    private int _currentResultIndex = -1;
    private bool _hasPreparedRollResult;
    private bool _hasSettledPhysicalResult;
    private int _lastSettledPhysicalValue;
    private int _appliedForgeSettlementBonus;
    private Coroutine _inPlaceRollCoroutine;
    private bool _usesBattleHandDraw;
    
    public PlayerDice sourceDataRef; 
    public bool HasPendingForcedResult => _forcedResultValue > 0 && !_forcedResultApplied;
    public int CurrentResultIndex => _currentResultIndex;
    public int PhysicalValue => currentResultData != null ? currentResultData.value : 0;
    public int PhysicalValueChangeCount { get; private set; }
    public DiceSpellSO Spell => _sourceData != null ? _sourceData.spell : null;
    public RuntimeDiceData RuntimeData => _sourceData;
    public Dice2DView View2D => view2D;
    public RectTransform RectTransform => transform as RectTransform;
    private DiceFaceData[] FaceDatas => _sourceData != null ? _sourceData.faces : visualManager?.faceDatas;
    [System.NonSerialized] public MiniDiceCluster miniCluster;
    
    // 当骰子停下并算出结果时触发的事件
    public event Action<int> OnDiceSettled;
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (view2D == null) view2D = GetComponent<Dice2DView>();
    }

    public void Initialize(
        RuntimeDiceData data,
        PlayerDice sourceRef = null,
        int forcedResultValue = 0,
        Dice2DVisualProfileSO visualProfileOverride = null)
    {
        if (data == null)
        {
            Debug.LogError($"{name} 缺少 RuntimeDiceData，无法初始化。", this);
            return;
        }

        // 1. (可选) 修改骰子本体颜色，方便区分
        if (!_usesBattleHandDraw && diceRenderer != null)
            diceRenderer.material.color = data.bodyColor;

        // 2. 将数据传给 VisualManager 去更新显示的文字和图标
        if (visualManager != null)
        {
            // 也就是把你配置的 data.faces 赋值给骰子的 6 个面
            visualManager.InitDice(data.faces);
        }

        _sourceData = data;
        myAbilities = data.abilities;
        sourceDataRef = sourceRef; // 记录引用
        _forcedResultValue = forcedResultValue;
        _forcedResultApplied = false;
        _currentResultIndex = -1;
        _hasPreparedRollResult = false;
        // 每个玩家回合会重新创建骰子；重用实例时也从新的计数开始。
        _hasSettledPhysicalResult = false;
        _lastSettledPhysicalValue = 0;
        PhysicalValueChangeCount = 0;
        _appliedForgeSettlementBonus = 0;
        currentResultData = null;
        finalValue = 0;

        if (view2D == null) view2D = GetComponent<Dice2DView>();
        view2D?.Configure(data, DiceThrower.Instance != null ? DiceThrower.Instance.defaultDice2DProfile : null, visualProfileOverride);
    }

    public void EnableBattleHandDraw(Material bodyMaterial, Material faceMaterial)
    {
        _usesBattleHandDraw = bodyMaterial != null || faceMaterial != null;

        if (diceRenderer != null && bodyMaterial != null)
            diceRenderer.sharedMaterial = bodyMaterial;

        visualManager?.SetFaceTextureMaterial(faceMaterial);
        SetHandDrawSettled(false);
    }

    public void SetHandDrawSettled(bool settled)
    {
        if (diceRenderer != null)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            diceRenderer.GetPropertyBlock(properties);
            properties.SetFloat(HandDrawSettledId, settled ? 1f : 0f);
            diceRenderer.SetPropertyBlock(properties);
        }

        visualManager?.SetHandDrawSettled(settled);
    }

    public void StopMotionAndSetKinematic(bool isKinematic)
    {
        if (rb == null) return;

        // Unity only allows velocity writes while the Rigidbody is dynamic.
        if (!isKinematic)
            rb.isKinematic = false;

        if (!rb.isKinematic)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = isKinematic;
    }

    public int DetermineRollResultFaceIndex()
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces == null || faces.Length == 0)
        {
            Debug.LogError($"{name} 的骰面数据未初始化，无法决定投掷结果。", this);
            return 0;
        }

        if (HasPendingForcedResult)
        {
            int forcedIndex = FindFaceIndexForValue(_forcedResultValue);
            if (forcedIndex < 0)
            {
                Debug.LogError($"{name} 找不到点数为 {_forcedResultValue} 的骰子面，请检查骰子数据配置。", this);
                return 0;
            }

            return forcedIndex;
        }

        return UnityEngine.Random.Range(0, faces.Length);
    }

    public int GetMaxValueFaceIndex()
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces == null || faces.Length == 0)
            return 0;

        int bestIndex = 0;
        int bestValue = int.MinValue;
        for (int i = 0; i < faces.Length; i++)
        {
            DiceFaceData data = faces[i];
            if (data == null) continue;

            if (data.TotalValue > bestValue)
            {
                bestValue = data.TotalValue;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public void SnapFaceUp(int faceIndex)
    {
        if (view2D != null)
        {
            view2D.ShowFace(faceIndex);
            return;
        }

        if (visualManager == null || visualManager.faceTransforms == null) return;

        faceIndex = Mathf.Clamp(faceIndex, 0, visualManager.faceTransforms.Length - 1);
        transform.rotation = GetOrganizedRotationWithFaceUp(faceIndex);
    }

    public Quaternion GetCurrentResultRotation()
    {
        if (_currentResultIndex < 0) return transform.rotation;
        return GetOrganizedRotationWithFaceUp(_currentResultIndex);
    }

    public Quaternion GetFaceUpRotation(int faceIndex)
    {
        return GetOrganizedRotationWithFaceUp(faceIndex);
    }

    public void RollInPlace(int resultFaceIndex, float totalDuration, float settleDuration, float spinSpeed)
    {
        StartInPlaceRoll(resultFaceIndex, totalDuration, settleDuration, spinSpeed, true);
    }

    public void RollPhysicalInPlace(int resultFaceIndex, float totalDuration, float settleDuration, float spinSpeed)
    {
        StartInPlaceRoll(resultFaceIndex, totalDuration, settleDuration, spinSpeed, false);
    }

    /// <summary>
    /// Selects and displays a result face without running settlement hooks yet.
    /// Used by the player-round launch presentation so the die already shows its
    /// result throughout the flight while gameplay reactions remain deferred.
    /// </summary>
    public bool PrepareRollResult(int resultFaceIndex, bool showVisual = true)
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces == null || faces.Length == 0)
        {
            Debug.LogError($"{name} 的骰面数据未初始化，无法准备投掷结果。", this);
            return false;
        }

        resultFaceIndex = Mathf.Clamp(resultFaceIndex, 0, faces.Length - 1);
        DiceFaceData resultData = faces[resultFaceIndex];
        if (resultData == null)
        {
            Debug.LogError($"{name} 的目标骰子面为空，无法准备投掷结果。", this);
            return false;
        }

        _currentResultIndex = resultFaceIndex;
        currentResultData = CopyResultData(resultData, resultData.bonusValue);
        finalValue = resultData.TotalValue;
        _appliedForgeSettlementBonus = 0;
        _hasPreparedRollResult = true;

        if (HasPendingForcedResult)
            _forcedResultApplied = true;

        if (showVisual)
            UpdateResultVisual(resultFaceIndex, resultData);
        return true;
    }

    /// <summary>
    /// Commits a result prepared by PrepareRollResult. All roll/forge hooks and
    /// the settled notification run here, after every opening die has landed.
    /// </summary>
    public void CompletePreparedRoll()
    {
        if (!_hasPreparedRollResult || _currentResultIndex < 0 || currentResultData == null)
            return;

        DiceFaceData resultData = currentResultData;
        int resultIndex = _currentResultIndex;
        _hasPreparedRollResult = false;

        FinalizeRollResult(resultData, resultIndex);
        TriggerRollFinished();
        OnDiceSettled?.Invoke(finalValue);
    }

    private void StartInPlaceRoll(int resultFaceIndex, float totalDuration, float settleDuration, float spinSpeed, bool applyRollHooks)
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces == null || faces.Length == 0)
        {
            Debug.LogError($"{name} 的骰面数据未初始化，无法原地投掷。", this);
            return;
        }

        resultFaceIndex = Mathf.Clamp(resultFaceIndex, 0, faces.Length - 1);
        _hasPreparedRollResult = false;
        if (_inPlaceRollCoroutine != null) StopCoroutine(_inPlaceRollCoroutine);
        transform.DOKill();

        StopMotionAndSetKinematic(true);

        _inPlaceRollCoroutine = view2D != null
            ? StartCoroutine(RollInPlace2DRoutine(resultFaceIndex, totalDuration, applyRollHooks))
            : StartCoroutine(RollInPlaceRoutine(resultFaceIndex, totalDuration, settleDuration, spinSpeed, applyRollHooks));
    }

    private IEnumerator RollInPlace2DRoutine(int resultFaceIndex, float totalDuration, bool applyRollHooks)
    {
        isRolling = true;
        DiceFaceData resultData = FaceDatas[resultFaceIndex];
        _currentResultIndex = resultFaceIndex;
        if (HasPendingForcedResult)
            _forcedResultApplied = true;

        yield return view2D.PlayRoll(Mathf.Max(0.01f, totalDuration), resultFaceIndex);

        if (applyRollHooks)
            FinalizeRollResult(resultData, resultFaceIndex);
        else
            SetPhysicalResultByFaceIndex(resultFaceIndex);

        isRolling = false;
        _inPlaceRollCoroutine = null;
        if (applyRollHooks)
            TriggerRollFinished();
        OnDiceSettled?.Invoke(finalValue);
    }

    public void BeginVisualRoll(float duration, int resultFaceIndex)
    {
        view2D?.BeginRoll(duration, resultFaceIndex);
    }

    public IEnumerator PlayVisualRoll(float duration, int resultFaceIndex)
    {
        if (view2D == null)
            yield break;
        yield return view2D.PlayRoll(duration, resultFaceIndex);
    }

    private IEnumerator RollInPlaceRoutine(int resultFaceIndex, float totalDuration, float settleDuration, float spinSpeed, bool applyRollHooks)
    {
        isRolling = true;

        float safeSettleDuration = Mathf.Clamp(settleDuration, 0.05f, Mathf.Max(0.05f, totalDuration));
        float randomSpinDuration = Mathf.Max(0f, totalDuration - safeSettleDuration);
        float axisTimer = 0f;
        Vector3 spinAxis = UnityEngine.Random.onUnitSphere;
        if (spinAxis.sqrMagnitude <= 0.0001f) spinAxis = Vector3.up;

        float elapsed = 0f;
        while (elapsed < randomSpinDuration)
        {
            elapsed += Time.deltaTime;
            axisTimer -= Time.deltaTime;
            if (axisTimer <= 0f)
            {
                spinAxis = UnityEngine.Random.onUnitSphere;
                if (spinAxis.sqrMagnitude <= 0.0001f) spinAxis = Vector3.up;
                axisTimer = UnityEngine.Random.Range(0.06f, 0.14f);
            }

            float speedPulse = Mathf.Lerp(0.75f, 1.25f, UnityEngine.Random.value);
            transform.Rotate(spinAxis, spinSpeed * speedPulse * Time.deltaTime, Space.World);
            yield return null;
        }

        DiceFaceData resultData = FaceDatas[resultFaceIndex];
        _currentResultIndex = resultFaceIndex;
        if (HasPendingForcedResult)
        {
            _forcedResultApplied = true;
        }

        Quaternion targetRotation = GetOrganizedRotationWithFaceUp(resultFaceIndex);
        bool tweenFinished = false;
        transform
            .DORotateQuaternion(targetRotation, safeSettleDuration)
            .SetEase(Ease.OutCubic)
            .OnComplete(() => tweenFinished = true);

        yield return new WaitUntil(() => tweenFinished);

        if (applyRollHooks)
            FinalizeRollResult(resultData, resultFaceIndex);
        else
            SetPhysicalResult(resultData.value);
        Debug.Log($"原地投掷结束 -> 目标面索引: {resultFaceIndex}, 最终结果: {finalValue}");

        isRolling = false;
        _inPlaceRollCoroutine = null;
        if (applyRollHooks)
            TriggerRollFinished();
        OnDiceSettled?.Invoke(finalValue);
    }

    private void FinalizeRollResult(DiceFaceData resultData, int resultIndex)
    {
        RecordSettledPhysicalValue(resultData.value);
        // 结算副本与物理骰面分开，重复落定不会把上次的启迪加值再加一次。
        currentResultData = CopyResultData(resultData, resultData.bonusValue);
        finalValue = resultData.TotalValue;

        // ---> 触发钩子：OnRollEnd <---
        // 让所有能力有机会修改最终点数
        foreach (var ability in myAbilities)
        {
            finalValue = ability.OnRollEnd(finalValue, this);
        }
        ApplyForgeSettlementBonus();

        currentResultData.bonusValue = finalValue - currentResultData.value;
        UpdateResultVisual(resultIndex, currentResultData);
    }

    private void ApplyForgeSettlementBonus()
    {
        int valueBeforeForge = finalValue;
        foreach (var slot in GetActiveForgeSlots())
        {
            int before = finalValue;
            finalValue = slot.affix.OnRollEnd(finalValue, this);
            Debug.Log($"<color=#FF8800>【骰子结算】词条 [{slot.affix.affixName}] OnRollEnd: {before} → {finalValue} (bonus={slot.affix.bonus})</color>");
        }
        _appliedForgeSettlementBonus = finalValue - valueBeforeForge;
    }

    private void RecordSettledPhysicalValue(int value)
    {
        if (_hasSettledPhysicalResult && _lastSettledPhysicalValue != value)
            PhysicalValueChangeCount++;

        _lastSettledPhysicalValue = value;
        _hasSettledPhysicalResult = true;
    }

    private static DiceFaceData CopyResultData(DiceFaceData source, int bonusValue)
    {
        return new DiceFaceData
        {
            value = source.value,
            bonusValue = bonusValue,
            icon = source.icon,
            color = source.color,
            effectDescription = source.effectDescription
        };
    }

    private void TriggerRollFinished()
    {
        foreach (var ability in myAbilities)
        {
            ability.OnRollFinished(this);
        }
    }

    public int FindFaceIndexForValue(int value)
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces == null) return -1;

        for (int i = 0; i < faces.Length; i++)
        {
            if (faces[i] != null && faces[i].value == value)
                return i;
        }

        return -1;
    }

    private Quaternion GetOrganizedRotationWithFaceUp(int faceIndex)
    {
        if (view2D != null) return Quaternion.identity;
        Transform[] faces = visualManager.faceTransforms;
        if (faces == null || faceIndex < 0 || faceIndex >= faces.Length || faces[faceIndex] == null)
            return transform.rotation;

        Vector3 snappedEuler = transform.eulerAngles;
        snappedEuler.x = Mathf.Round(snappedEuler.x / 90f) * 90f;
        snappedEuler.y = Mathf.Round(snappedEuler.y / 90f) * 90f;
        snappedEuler.z = Mathf.Round(snappedEuler.z / 90f) * 90f;
        Quaternion snappedRotation = Quaternion.Euler(snappedEuler);

        Transform face = faces[faceIndex];
        Vector3 localFaceDir = face.localPosition.sqrMagnitude > 0.0001f ? face.localPosition.normalized : face.localRotation * Vector3.forward;
        Quaternion target = Quaternion.FromToRotation(snappedRotation * localFaceDir, Vector3.up) * snappedRotation;

        Camera cam = Camera.main;
        if (cam == null) return target;

        Vector3 faceWorldUp = target * face.localRotation * Vector3.up;
        Vector3 faceUpXZ = new Vector3(faceWorldUp.x, 0, faceWorldUp.z);
        Vector3 toCamera = cam.transform.position - transform.position;
        Vector3 toCameraXZ = new Vector3(toCamera.x, 0, toCamera.z);

        if (faceUpXZ.sqrMagnitude < 0.0001f || toCameraXZ.sqrMagnitude < 0.0001f)
            return target;

        float angle = Vector3.SignedAngle(faceUpXZ.normalized, toCameraXZ.normalized, Vector3.up);
        float yAdjust = Mathf.Round(angle / 90f) * 90f - 90f;
        return Quaternion.AngleAxis(yAdjust, Vector3.up) * target;
    }
    // 供外部调用的接口
    public DiceFaceData GetCurrentData()
    {
        return currentResultData;
    }
    // 提供给外部获取能力的接口
    public List<DiceAbilitySO> GetAbilities()
    {
        return myAbilities;
    }

    public List<ForgeSlot> GetActiveForgeSlots()
    {
        var result = new List<ForgeSlot>();
        if (sourceDataRef?.forgeSlots != null)
        {
            foreach (var slot in sourceDataRef.forgeSlots)
                if (slot.isForged && slot.affix != null)
                    result.Add(slot);
        }
        return result;
    }
    // 供法术等战斗效果给所有面增加临时点数。
    public void ApplyTemporaryBonus(int bonusAmount)
    {
        if (bonusAmount == 0) return;

        DiceFaceData[] faces = FaceDatas;
        if (faces != null)
        {
            for (int i = 0; i < faces.Length; i++)
            {
                if (faces[i] != null)
                    faces[i].bonusValue += bonusAmount;
            }
        }

        if (_currentResultIndex >= 0 && currentResultData != null)
        {
            currentResultData.bonusValue += bonusAmount;
            finalValue = currentResultData.TotalValue;
            UpdateResultVisual(_currentResultIndex, currentResultData);
        }
    }
    // 生成最终的提示文本
    public string GetFullDescription()
    {
        StringBuilder sb = new StringBuilder();
        if (currentResultData != null)
        {
            // 只有当点数大于0时才显示（防止刚生成没扔时显示0）
            if (currentResultData.TotalValue > 0)
            {
                // 如果有加成值
                if (currentResultData.bonusValue != 0)
                {
                    string sign = currentResultData.bonusValue > 0 ? "+" : "";
                    string color = currentResultData.bonusValue > 0 ? "#00FF00" : "#FF5555";
                    // 格式： 3 + 1 = 4 (用富文本上色)
                    // 基础值(白) + 加成(绿) = 总值(黄/大)
                    sb.AppendLine($"点数: <color=white>{currentResultData.value}</color> <color={color}>{sign}{currentResultData.bonusValue}</color> = <size=120%><color=yellow><b>{currentResultData.TotalValue}</b></color></size>");
                }
                else
                {
                    // 没有加成，直接显示大大的数字
                    sb.AppendLine($"点数: <size=120%><b>{currentResultData.value}</b></size>");
                }
                
                // 加个分割线或者空行，把数值和下面的技能描述分开
                sb.AppendLine("<color=#666666>----------------</color>"); 
            }
        }
        // 1. 遍历所有能力
        bool hasProperty = false;
        if (myAbilities != null && myAbilities.Count > 0)
        {
            hasProperty = true;
            foreach (var ability in myAbilities)
            {
                sb.AppendLine($"<color=yellow>★ {ability.abilityName}</color>");
                sb.AppendLine($"{ability.GetDynamicDescription(this)}");
                sb.AppendLine(); // 空一行
            }
        }
        // 2. 遍历所有锻造词条
        var forgeSlots = GetActiveForgeSlots();
        if (forgeSlots != null && forgeSlots.Count > 0)
        {
            hasProperty = true;
            foreach (var slot in forgeSlots)
            {
                sb.AppendLine($"<color=#FF8800>◆ {slot.affix.affixName}</color>");
                if (!string.IsNullOrEmpty(slot.affix.description))
                    sb.AppendLine($"{slot.affix.description}");
                sb.AppendLine();
            }
        }
        if (!hasProperty)
        {
            sb.Append("<i>没有任何特殊属性</i>");
        }

        return sb.ToString();
    }

    public string GetDiceName()
    {
        return _sourceData != null ? _sourceData.diceName : "未知骰子";
    }

    public void ForceSetValue(int faceIndex)
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces != null && faces.Length > 0)
        {
            faceIndex = Mathf.Clamp(faceIndex, 0, faces.Length - 1);
            DiceFaceData data = faces[faceIndex];
            
            // 3. 赋值给当前结果，并走完整 OnRollEnd 管线，确保锻造词条等加成同步生效
            _currentResultIndex = faceIndex;
            FinalizeRollResult(data, faceIndex);
            
            // 4. (可选) 视觉上强制让这一面朝上
            // 如果你想让它掉在地上时正好是 1 点朝上，可以设置 rotation
            // 这里为了简单，暂不修改 transform，因为蛇形跟随会覆盖位置
        }
    }

    public void SetPhysicalResult(int value)
    {
        int faceIndex = FindFaceIndexForValue(value);
        if (faceIndex < 0)
        {
            Debug.LogError($"{name} 找不到点数为 {value} 的物理面。", this);
            return;
        }

        SetPhysicalResultByFaceIndex(faceIndex);
    }

    public void SetPhysicalResultByFaceIndex(int faceIndex)
    {
        DiceFaceData[] faces = FaceDatas;
        if (faces == null || faceIndex < 0 || faceIndex >= faces.Length || faces[faceIndex] == null)
        {
            Debug.LogError($"{name} 找不到物理面索引 {faceIndex}。", this);
            return;
        }

        DiceFaceData data = faces[faceIndex];
        int preservedBonus = currentResultData != null
            ? currentResultData.bonusValue - _appliedForgeSettlementBonus
            : data.bonusValue;
        RecordSettledPhysicalValue(data.value);
        _currentResultIndex = faceIndex;
        currentResultData = CopyResultData(data, preservedBonus);
        finalValue = currentResultData.TotalValue;
        ApplyForgeSettlementBonus();
        currentResultData.bonusValue = finalValue - currentResultData.value;
        UpdateResultVisual(faceIndex, currentResultData);
    }

    public DiceFaceData GetFaceData(int faceIndex)
    {
        DiceFaceData[] faces = FaceDatas;
        return faces != null && faceIndex >= 0 && faceIndex < faces.Length ? faces[faceIndex] : null;
    }

    public void SetHighlighted2D(bool highlighted, Color tint)
    {
        view2D?.SetHighlighted(highlighted, tint);
    }

    private void UpdateResultVisual(int faceIndex, DiceFaceData data)
    {
        if (view2D != null)
            view2D.ShowFace(faceIndex);
        else
            visualManager?.UpdateFaceVisual(faceIndex, data);
    }

    private void OnDestroy()
    {
        transform.DOKill();
    }
}
