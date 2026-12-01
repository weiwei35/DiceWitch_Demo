using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Abilities/Clone Dice")]
public class Ability_Clone : DiceAbilitySO
{
    [Header("Clone Settings")]
    [HideInInspector] public GameObject minionDicePrefab; // 旧 3D 预制体引用，仅用于资产兼容
    public DiceDataSO minionDiceData;   // 小骰子的数据 (6面全是1)
    
    // 【更好的方案】新增一个钩子：OnRollFinished(PhysicsDice source)
    // 请去 DiceAbilitySO.cs 加这个虚方法
    public override void OnRollFinished(PhysicsDice sourceDice)
    {
        DiceThrower thrower = DiceThrower.Instance;
        // 只有点数 > 1 才分裂，不然没意义
        int count = sourceDice.currentResultData.TotalValue;
        if (count <= 1) return;
        PlayerDice parentSource = sourceDice.sourceDataRef;
        Debug.Log($"分身骰触发！分裂成 {count} 个！");

        // 1. 创建小队控制器
        GameObject groupObj = new GameObject($"Squad_{sourceDice.name}");
        DiceSquadGroup squad = groupObj.AddComponent<DiceSquadGroup>();

        List<DiceDragger> spawnedMinions = new List<DiceDragger>();
        Vector3 centerPos = sourceDice.transform.position;

        // 2. 生成 X 个小骰子
        for (int i = 0; i < count; i++)
        {
            if (thrower == null) continue;
            Vector2 scatter = Random.insideUnitCircle * 18f;
            RectTransform parentRect = sourceDice.RectTransform != null
                ? sourceDice.RectTransform.parent as RectTransform
                : null;
            Vector3 spawnPos = parentRect != null
                ? parentRect.TransformPoint((Vector2)parentRect.InverseTransformPoint(centerPos) + scatter)
                : centerPos + (Vector3)Random.insideUnitCircle * 0.1f;

            PhysicsDice pDice = thrower.SpawnSettledDice(
                RuntimeDiceData.FromSO(minionDiceData),
                parentSource,
                spawnPos,
                thrower.elementMiniScale);
            if (pDice != null)
            {
                thrower.InheritBattleLayoutSlot(sourceDice, pDice);
                spawnedMinions.Add(pDice.GetComponent<DiceDragger>());
            }
        }

        // 3. 编队
        squad.Initialize(spawnedMinions);
        if (thrower != null)
        {
            thrower.TryOrganizeDiceLayout();
        }

        // 4. 销毁本体 (大骰子)
        Destroy(sourceDice.gameObject);
    }
}
