#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace DiceWitch.EditorTools
{
    [FilePath("ProjectSettings/Spine3875CompatibilitySettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class Spine3875CompatibilitySettings : ScriptableSingleton<Spine3875CompatibilitySettings>
    {
        [SerializeField] private bool automaticConversionEnabled = true;
        [SerializeField] private List<string> monitoredFolders = new List<string> { "Assets/Animation" };
        [SerializeField] private bool logSuccessfulConversions = true;
        [SerializeField] private bool validateAfterConversion = true;
        [SerializeField] private bool automaticLinearAlphaConversion = true;

        public bool AutomaticConversionEnabled => automaticConversionEnabled;
        public bool LogSuccessfulConversions => logSuccessfulConversions;
        public bool ValidateAfterConversion => validateAfterConversion;
        public bool AutomaticLinearAlphaConversion => automaticLinearAlphaConversion;

        public bool IsMonitored(string assetPath)
        {
            string normalizedAssetPath = NormalizeAssetPath(assetPath);
            if (string.IsNullOrEmpty(normalizedAssetPath) || monitoredFolders == null)
                return false;

            foreach (string configuredFolder in monitoredFolders)
            {
                string folder = NormalizeAssetPath(configuredFolder).TrimEnd('/');
                if (!folder.Equals("Assets", StringComparison.OrdinalIgnoreCase)
                    && !folder.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (normalizedAssetPath.Equals(folder, StringComparison.OrdinalIgnoreCase)
                    || normalizedAssetPath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public string[] GetValidMonitoredFolders()
        {
            if (monitoredFolders == null)
                return Array.Empty<string>();

            return monitoredFolders
                .Select(NormalizeAssetPath)
                .Select(path => path.TrimEnd('/'))
                .Where(path => path.Equals("Assets", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public void SaveSettings()
        {
            Save(true);
        }

        private static string NormalizeAssetPath(string path)
        {
            return string.IsNullOrWhiteSpace(path) ? string.Empty : path.Trim().Replace('\\', '/');
        }
    }

    internal enum Spine3875ConversionStatus
    {
        NotApplicable,
        AlreadyCompatible,
        Converted,
        Failed
    }

    internal readonly struct Spine3875ConversionResult
    {
        public Spine3875ConversionResult(Spine3875ConversionStatus status, string message = null)
        {
            Status = status;
            Message = message;
        }

        public Spine3875ConversionStatus Status { get; }
        public string Message { get; }
    }

    internal static class Spine3875JsonCompatibility
    {
        public const string SourceVersion = "3.8.75";
        public const string CompatibleVersion = "3.8.99";

        private static readonly Regex SourceVersionPattern = new Regex(
            "(?<prefix>\\\"spine\\\"\\s*:\\s*\\\")3\\.8\\.75(?<suffix>\\\")",
            RegexOptions.CultureInvariant);

        private static readonly Regex CompatibleVersionPattern = new Regex(
            "\\\"spine\\\"\\s*:\\s*\\\"3\\.8\\.99\\\"",
            RegexOptions.CultureInvariant);

        public static bool IsJsonAsset(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        }

        public static Spine3875ConversionResult ConvertAsset(string assetPath)
        {
            if (!IsJsonAsset(assetPath))
                return new Spine3875ConversionResult(Spine3875ConversionStatus.NotApplicable);

            string absolutePath = GetAbsolutePath(assetPath);
            if (!File.Exists(absolutePath))
            {
                return new Spine3875ConversionResult(
                    Spine3875ConversionStatus.Failed,
                    $"找不到文件：{assetPath}");
            }

            try
            {
                bool hasUtf8Bom = HasUtf8Bom(absolutePath);
                string json;
                using (StreamReader reader = new StreamReader(absolutePath, Encoding.UTF8, true))
                    json = reader.ReadToEnd();

                if (CompatibleVersionPattern.IsMatch(json))
                    return new Spine3875ConversionResult(Spine3875ConversionStatus.AlreadyCompatible);

                if (!SourceVersionPattern.IsMatch(json))
                    return new Spine3875ConversionResult(Spine3875ConversionStatus.NotApplicable);

                string convertedJson = SourceVersionPattern.Replace(
                    json,
                    match => match.Groups["prefix"].Value + CompatibleVersion + match.Groups["suffix"].Value,
                    1);

                File.WriteAllText(absolutePath, convertedJson, new UTF8Encoding(hasUtf8Bom));
                return new Spine3875ConversionResult(Spine3875ConversionStatus.Converted);
            }
            catch (Exception exception)
            {
                return new Spine3875ConversionResult(
                    Spine3875ConversionStatus.Failed,
                    $"处理 {assetPath} 时发生异常：{exception.Message}");
            }
        }

        public static bool ContainsCompatibleVersion(string assetPath)
        {
            if (!IsJsonAsset(assetPath))
                return false;

            try
            {
                string absolutePath = GetAbsolutePath(assetPath);
                return File.Exists(absolutePath)
                    && CompatibleVersionPattern.IsMatch(File.ReadAllText(absolutePath));
            }
            catch
            {
                return false;
            }
        }

        private static string GetAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }

        private static bool HasUtf8Bom(string absolutePath)
        {
            using (FileStream stream = File.OpenRead(absolutePath))
            {
                return stream.Length >= 3
                    && stream.ReadByte() == 0xEF
                    && stream.ReadByte() == 0xBB
                    && stream.ReadByte() == 0xBF;
            }
        }
    }

    internal sealed class Spine3875CompatibilityImporter : AssetPostprocessor
    {
        private static readonly HashSet<string> PendingReimport =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> PendingValidation =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static bool reimportScheduled;
        private static bool validationScheduled;

        public override int GetPostprocessOrder()
        {
            return -1000;
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            Spine3875CompatibilitySettings settings = Spine3875CompatibilitySettings.instance;
            if (!settings.AutomaticConversionEnabled)
                return;

            foreach (string importedAsset in importedAssets)
            {
                if (!settings.IsMonitored(importedAsset)
                    || !Spine3875JsonCompatibility.IsJsonAsset(importedAsset))
                {
                    continue;
                }

                Spine3875ConversionResult result = Spine3875JsonCompatibility.ConvertAsset(importedAsset);
                switch (result.Status)
                {
                    case Spine3875ConversionStatus.Converted:
                        PendingReimport.Add(importedAsset);
                        if (settings.LogSuccessfulConversions)
                        {
                            Debug.Log(
                                $"[Spine 3.8.75 兼容] 已将版本标记转换为 "
                                + $"{Spine3875JsonCompatibility.CompatibleVersion}，正在自动重新导入：{importedAsset}");
                        }
                        break;

                    case Spine3875ConversionStatus.Failed:
                        Debug.LogError($"[Spine 3.8.75 兼容] {result.Message}");
                        break;
                }
            }

            if (PendingReimport.Count == 0 || reimportScheduled)
                return;

            reimportScheduled = true;
            EditorApplication.delayCall += ReimportConvertedAssets;
        }

        private static void ReimportConvertedAssets()
        {
            reimportScheduled = false;
            string[] assetsToReimport = PendingReimport.ToArray();
            PendingReimport.Clear();

            foreach (string assetPathToReimport in assetsToReimport)
            {
                AssetDatabase.ImportAsset(assetPathToReimport, ImportAssetOptions.ForceUpdate);
                PendingValidation.Add(assetPathToReimport);
            }

            if (!Spine3875CompatibilitySettings.instance.ValidateAfterConversion
                || PendingValidation.Count == 0
                || validationScheduled)
            {
                return;
            }

            validationScheduled = true;
            EditorApplication.delayCall += ValidatePendingAssets;
        }

        private static void ValidatePendingAssets()
        {
            validationScheduled = false;
            string[] assetsToValidate = PendingValidation.ToArray();
            PendingValidation.Clear();

            foreach (string assetPathToValidate in assetsToValidate)
            {
                bool valid = Spine3875CompatibilityTools.ValidateSkeletonAsset(assetPathToValidate, true);
                if (valid && Spine3875CompatibilitySettings.instance.AutomaticLinearAlphaConversion)
                    SpineLinearAlphaAtlasTools.NormalizeSkeletonJson(assetPathToValidate, true);
            }
        }
    }

    internal static class Spine3875CompatibilityTools
    {
        [MenuItem("DiceWitch/Spine 3.8.75 Compatibility/Reprocess Monitored Folders")]
        private static void ReprocessMonitoredFolders()
        {
            string[] monitoredFolders = Spine3875CompatibilitySettings.instance.GetValidMonitoredFolders();
            if (monitoredFolders.Length == 0)
            {
                Debug.LogError("[Spine 3.8.75 兼容] 没有有效的监听目录，请先在 Project Settings 中配置。");
                return;
            }

            int convertedCount = 0;
            int failedCount = 0;
            List<string> convertedAssets = new List<string>();

            foreach (string candidatePath in AssetDatabase.GetAllAssetPaths())
            {
                if (!Spine3875CompatibilitySettings.instance.IsMonitored(candidatePath)
                    || !Spine3875JsonCompatibility.IsJsonAsset(candidatePath))
                {
                    continue;
                }

                Spine3875ConversionResult result = Spine3875JsonCompatibility.ConvertAsset(candidatePath);
                if (result.Status == Spine3875ConversionStatus.Converted)
                {
                    convertedCount++;
                    convertedAssets.Add(candidatePath);
                }
                else if (result.Status == Spine3875ConversionStatus.Failed)
                {
                    failedCount++;
                    Debug.LogError($"[Spine 3.8.75 兼容] {result.Message}");
                }
            }

            if (convertedAssets.Count > 0)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                EditorApplication.delayCall += () =>
                {
                    foreach (string convertedAsset in convertedAssets)
                        ValidateSkeletonAsset(convertedAsset, true);
                };
            }

            Debug.Log(
                $"[Spine 3.8.75 兼容] 批量处理完成：转换 {convertedCount} 个，失败 {failedCount} 个。",
                null);
        }

        [MenuItem("DiceWitch/Spine 3.8.75 Compatibility/Validate Selected Skeleton JSON")]
        private static void ValidateSelectedSkeletonJson()
        {
            string selectedPath = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (!Spine3875JsonCompatibility.IsJsonAsset(selectedPath))
            {
                Debug.LogError("[Spine 3.8.75 兼容] 请先在 Project 窗口选择一个 Spine Skeleton JSON。");
                return;
            }

            ValidateSkeletonAsset(selectedPath, false);
        }

        [MenuItem("DiceWitch/Spine 3.8.75 Compatibility/Validate Selected Skeleton JSON", true)]
        private static bool CanValidateSelectedSkeletonJson()
        {
            return Spine3875JsonCompatibility.IsJsonAsset(AssetDatabase.GetAssetPath(Selection.activeObject));
        }

        [MenuItem("DiceWitch/Spine 3.8.75 Compatibility/Open Settings")]
        private static void OpenSettings()
        {
            SettingsService.OpenProjectSettings("Project/DiceWitch/Spine 3.8.75 Compatibility");
        }

        public static bool ValidateSkeletonAsset(string skeletonJsonPath, bool quietOnSuccess)
        {
            if (!Spine3875JsonCompatibility.ContainsCompatibleVersion(skeletonJsonPath))
            {
                Debug.LogError(
                    $"[Spine 3.8.75 兼容] JSON 尚未转换为兼容版本：{skeletonJsonPath}");
                return false;
            }

            string directory = Path.GetDirectoryName(skeletonJsonPath)?.Replace('\\', '/');
            string fileName = Path.GetFileNameWithoutExtension(skeletonJsonPath);
            string skeletonDataPath = $"{directory}/{fileName}_SkeletonData.asset";
            SkeletonDataAsset skeletonDataAsset =
                AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonDataPath);

            if (skeletonDataAsset == null)
            {
                Debug.LogError(
                    $"[Spine 3.8.75 兼容] 没有生成 SkeletonDataAsset。"
                    + $"请检查同目录的 .atlas.txt 和贴图：{skeletonJsonPath}");
                return false;
            }

            if (skeletonDataAsset.atlasAssets == null
                || skeletonDataAsset.atlasAssets.Length == 0
                || skeletonDataAsset.atlasAssets.Any(atlas => atlas == null))
            {
                Debug.LogError(
                    $"[Spine 3.8.75 兼容] SkeletonData 缺少 Atlas 引用：{skeletonDataPath}",
                    skeletonDataAsset);
                return false;
            }

            foreach (AtlasAssetBase atlasAsset in skeletonDataAsset.atlasAssets)
            {
                try
                {
                    if (atlasAsset.GetAtlas() == null)
                    {
                        Debug.LogError(
                            $"[Spine 3.8.75 兼容] Atlas 无法读取：{AssetDatabase.GetAssetPath(atlasAsset)}",
                            atlasAsset);
                        return false;
                    }

                    if (atlasAsset is SpineAtlasAsset spineAtlasAsset
                        && (spineAtlasAsset.materials == null
                            || spineAtlasAsset.materials.Length == 0
                            || spineAtlasAsset.materials.Any(material => material == null || material.mainTexture == null)))
                    {
                        Debug.LogError(
                            $"[Spine 3.8.75 兼容] Atlas 的材质或贴图引用不完整："
                            + AssetDatabase.GetAssetPath(atlasAsset),
                            atlasAsset);
                        return false;
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogError(
                        $"[Spine 3.8.75 兼容] Atlas 校验失败：{exception.Message}",
                        atlasAsset);
                    return false;
                }
            }

            skeletonDataAsset.Clear();
            Spine.SkeletonData skeletonData = skeletonDataAsset.GetSkeletonData(true);
            if (skeletonData == null)
            {
                Debug.LogError(
                    $"[Spine 3.8.75 兼容] 骨骼或动画数据无法由 Spine 3.8 Runtime 读取：{skeletonJsonPath}",
                    skeletonDataAsset);
                return false;
            }

            int animationCount = skeletonData.Animations?.Count ?? 0;
            if (animationCount == 0)
            {
                Debug.LogWarning(
                    $"[Spine 3.8.75 兼容] 数据读取成功，但没有找到动画：{skeletonJsonPath}",
                    skeletonDataAsset);
            }
            else if (!quietOnSuccess)
            {
                Debug.Log(
                    $"[Spine 3.8.75 兼容] 校验通过：{fileName}，共 {animationCount} 个动画。",
                    skeletonDataAsset);
            }

            return true;
        }

        [SettingsProvider]
        private static SettingsProvider CreateSettingsProvider()
        {
            Spine3875CompatibilitySettings settings = Spine3875CompatibilitySettings.instance;
            SerializedObject serializedSettings = new SerializedObject(settings);

            return new SettingsProvider(
                "Project/DiceWitch/Spine 3.8.75 Compatibility",
                SettingsScope.Project)
            {
                label = "Spine 3.8.75 Compatibility",
                keywords = new HashSet<string>(new[]
                {
                    "Spine", "3.8.75", "Animation", "JSON", "兼容", "动画"
                }),
                guiHandler = _ =>
                {
                    serializedSettings.Update();

                    EditorGUILayout.HelpBox(
                        "导入监听目录内的 Spine 3.8.75 JSON 时，只会把版本标记自动兼容为 3.8.99。"
                        + "骨骼、插槽、关键帧和动画曲线不会被修改。仅支持 JSON，不处理 .skel.bytes。",
                        MessageType.Info);

                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(
                        serializedSettings.FindProperty("automaticConversionEnabled"),
                        new GUIContent("启用自动兼容"));
                    EditorGUILayout.PropertyField(
                        serializedSettings.FindProperty("monitoredFolders"),
                        new GUIContent("监听目录"),
                        true);
                    EditorGUILayout.PropertyField(
                        serializedSettings.FindProperty("logSuccessfulConversions"),
                        new GUIContent("记录成功转换"));
                    EditorGUILayout.PropertyField(
                        serializedSettings.FindProperty("validateAfterConversion"),
                        new GUIContent("转换后自动校验"));
                    EditorGUILayout.PropertyField(
                        serializedSettings.FindProperty("automaticLinearAlphaConversion"),
                        new GUIContent("Linear 自动修复透明通道"));

                    if (EditorGUI.EndChangeCheck())
                    {
                        serializedSettings.ApplyModifiedProperties();
                        settings.SaveSettings();
                    }

                    EditorGUILayout.Space();
                    if (GUILayout.Button("立即重新处理监听目录"))
                        ReprocessMonitoredFolders();
                    if (GUILayout.Button("立即修复 Linear Atlas 透明通道"))
                        SpineLinearAlphaAtlasTools.NormalizeMonitoredAtlases(true);
                }
            };
        }
    }
}

#endif
