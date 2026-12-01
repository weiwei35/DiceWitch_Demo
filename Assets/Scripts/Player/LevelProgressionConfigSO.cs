using UnityEngine;

[CreateAssetMenu(fileName = "LevelProgression", menuName = "Game/Level Progression")]
public class LevelProgressionConfigSO : ScriptableObject
{
    public const int DefaultExperiencePerLevel = 10;

    [Min(1)] public int experiencePerLevel = DefaultExperiencePerLevel;
    [Tooltip("可选的逐级经验表：第 1 项为 1→2 级。未配置的等级使用上方统一值，后续配置表可写入这里。")]
    public int[] experienceByLevel = new int[0];

    public int ExperienceForLevel(int level)
    {
        int index = level - 1;
        int value = experienceByLevel != null && index >= 0 && index < experienceByLevel.Length
            ? experienceByLevel[index] : experiencePerLevel;
        return Mathf.Max(1, value);
    }
}
