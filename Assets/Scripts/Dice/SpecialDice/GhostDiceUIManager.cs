using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public struct GhostRequest
{
    public RuntimeDiceData data; // 幽灵的基础模板
    public int bonusValue;          // 要继承的临时额外点数
}
public class GhostDiceUIManager : MonoBehaviour
{
    public static GhostDiceUIManager Instance;

    [Header("UI Settings")]
    public Transform iconContainer; 
    public GameObject ghostIconPrefab; 
    public float releaseDelay = 0.3f; 

    [Header("References")]
    public DiceThrower diceThrower; 

    private Queue<GhostRequest> _ghostQueue = new Queue<GhostRequest>();

    void Awake() { Instance = this; }

    void Start()
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.OnEnemyKilledEvent += OnEnemyKilled;
    }

    void OnDestroy()
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.OnEnemyKilledEvent -= OnEnemyKilled;
    }

    public void AddGhost(RuntimeDiceData template, int bonus)
    {
        if (template == null) return;

        GhostRequest req = new GhostRequest 
        { 
            data = template, 
            bonusValue = bonus 
        };
        _ghostQueue.Enqueue(req);

        // UI 生成图标逻辑
        if (iconContainer != null && ghostIconPrefab != null) Instantiate(ghostIconPrefab, iconContainer);
    }

    private void OnEnemyKilled()
    {
        if (_ghostQueue.Count > 0)
        {
            StartCoroutine(ReleaseGhostsRoutine());
        }
    }

    IEnumerator ReleaseGhostsRoutine()
    {
        yield return new WaitForSeconds(0.2f);

        while (_ghostQueue.Count > 0)
        {
            GhostRequest req = _ghostQueue.Dequeue();

            // 移除 UI
            if (iconContainer.childCount > 0)
            {
                Destroy(iconContainer.GetChild(0).gameObject);
            }

            // 生成实体
            SpawnAndThrowGhost(req);

            yield return new WaitForSeconds(releaseDelay);
        }
    }

    // 【修改】生成实体并注入属性
    private void SpawnAndThrowGhost(GhostRequest req)
    {
        if (diceThrower == null) return;

        PhysicsDice pDice = diceThrower.SpawnSingleDice(req.data, null);
        if (pDice != null)
        {
            // 投掷结算前注入继承的临时点数。
            pDice.ApplyTemporaryBonus(req.bonusValue);
        }
    }
    public void ClearAllGhosts()
    {
        // 1. 清空队列
        _ghostQueue.Clear();

        // 2. 停止正在进行的发射协程
        StopAllCoroutines();

        // 3. 清空 UI 图标
        foreach (Transform child in iconContainer)
        {
            Destroy(child.gameObject);
        }
        
        Debug.Log("幽灵 UI 已重置");
    }
}
