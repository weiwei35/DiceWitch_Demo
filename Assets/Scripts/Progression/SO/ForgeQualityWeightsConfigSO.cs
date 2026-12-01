using UnityEngine;

/// <summary>
/// 一轮冥想的品质权重。权重按本轮实际可用的品质池归一化。
/// </summary>
[System.Serializable]
public struct ForgeQualityWeights
{
    [InspectorName("铜权重"), Min(0f)] public float bronze;
    [InspectorName("银权重"), Min(0f)] public float silver;
    [InspectorName("金权重"), Min(0f)] public float gold;

    public static ForgeQualityWeights Default => new ForgeQualityWeights
    {
        bronze = 6f,
        silver = 3f,
        gold = 1f
    };

    public float GetWeight(int quality)
    {
        float weight = quality == 1 ? bronze : quality == 2 ? silver : quality == 3 ? gold : 0f;
        return float.IsNaN(weight) || float.IsInfinity(weight) || weight <= 0f ? 0f : weight;
    }
}

/// <summary>
/// 三轮冥想各自独立的铜、银、金品质权重；开始一轮后不随配置改动变化。
/// </summary>
[CreateAssetMenu(menuName = "Forge/Quality Weights Config")]
public class ForgeQualityWeightsConfigSO : ScriptableObject
{
    [Header("第一轮")]
    public ForgeQualityWeights round1 = ForgeQualityWeights.Default;
    [Header("第二轮")]
    public ForgeQualityWeights round2 = ForgeQualityWeights.Default;
    [Header("第三轮")]
    public ForgeQualityWeights round3 = ForgeQualityWeights.Default;

    public ForgeQualityWeights GetWeightsForRound(int roundIndex)
    {
        switch (roundIndex)
        {
            case 0: return round1;
            case 1: return round2;
            case 2: return round3;
            default: return default;
        }
    }
}
