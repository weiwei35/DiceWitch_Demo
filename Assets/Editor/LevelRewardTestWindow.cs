using UnityEditor;
using UnityEngine;

public class LevelRewardTestWindow : EditorWindow
{
    private int _levels = 1;
    private int _experience = 5;

    [MenuItem("Tools/DiceWitch/Level Rewards/Test Upgrades")]
    private static void Open() => GetWindow<LevelRewardTestWindow>("升级奖励测试");

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("击杀经验由敌人配置，升级需求由 LevelProgression 配置。战斗或事件期间升级只积累次数，房间结束后自动结算。下方可手动验证经验与跨级。", MessageType.Info);
        _levels = Mathf.Max(1, EditorGUILayout.IntField("提升等级数", _levels));
        _experience = Mathf.Max(1, EditorGUILayout.IntField("获得经验", _experience));
        var player = PlayerManager.Instance;
        bool canTest = Application.isPlaying && player != null;
        using (new EditorGUI.DisabledScope(!canTest))
        {
            if (GUILayout.Button("添加经验")) player.AddExperience(_experience);
            if (GUILayout.Button("提升等级，积累待选次数")) player.AddLevels(_levels);
        }
        if (canTest)
            EditorGUILayout.LabelField($"当前等级 {player.currentLevel} · 经验 {player.CurrentExperience}/{player.ExperienceToNextLevel} · 待选 {player.PendingSpellSelections} 次");
        using (new EditorGUI.DisabledScope(!canTest || GameFlowController.Instance == null || !GameFlowController.Instance.IsOnMap))
        {
            if (GUILayout.Button("在地图立即结算待选次数")) GameFlowController.Instance.CompleteRoom();
        }
    }
}
