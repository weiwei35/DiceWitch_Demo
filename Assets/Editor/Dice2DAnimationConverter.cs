#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 将作者在 SpriteRenderer 上制作的骰子翻滚 .anim 复制为 UI Image 可用版本。
/// 原动画不会被修改或删除。
/// </summary>
public static class Dice2DAnimationConverter
{
    private const string MenuPath = "Tools/DiceWitch/Dice 2D/Convert Selected Roll Clip To UI Image";

    [MenuItem(MenuPath, true)]
    private static bool ValidateConvertSelected()
    {
        return Selection.activeObject is AnimationClip;
    }

    [MenuItem(MenuPath)]
    private static void ConvertSelected()
    {
        AnimationClip source = Selection.activeObject as AnimationClip;
        if (source == null) return;

        EditorCurveBinding[] sourceBindings = AnimationUtility.GetObjectReferenceCurveBindings(source);
        EditorCurveBinding spriteBinding = default;
        bool found = false;
        foreach (EditorCurveBinding binding in sourceBindings)
        {
            if (binding.propertyName == "m_Sprite")
            {
                spriteBinding = binding;
                found = true;
                break;
            }
        }

        if (!found)
        {
            EditorUtility.DisplayDialog("Dice 2D", "所选动画没有 Sprite 的关键帧。", "确定");
            return;
        }

        string sourcePath = AssetDatabase.GetAssetPath(source);
        string directory = Path.GetDirectoryName(sourcePath)?.Replace('\\', '/');
        string outputPath = $"{directory}/{Path.GetFileNameWithoutExtension(sourcePath)}_UI.anim";
        AnimationClip output = AssetDatabase.LoadAssetAtPath<AnimationClip>(outputPath);
        if (output == null)
        {
            output = new AnimationClip { name = source.name + "_UI", frameRate = source.frameRate };
            AssetDatabase.CreateAsset(output, outputPath);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(output))
            AnimationUtility.SetObjectReferenceCurve(output, binding, null);

        ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, spriteBinding);
        EditorCurveBinding uiBinding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(output, uiBinding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(output, settings);
        EditorUtility.SetDirty(output);
        AssetDatabase.SaveAssets();
        Selection.activeObject = output;
        EditorGUIUtility.PingObject(output);
        Debug.Log($"已生成 UI 骰子动画：{outputPath}", output);
    }
}
#endif
