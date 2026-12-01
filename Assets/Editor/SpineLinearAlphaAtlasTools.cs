#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace DiceWitch.EditorTools
{
    internal static class SpineLinearAlphaAtlasTools
    {
        private const string GeneratedSuffix = "_straight";

        [MenuItem("DiceWitch/Spine 3.8.75 Compatibility/Normalize Atlases For Linear Color Space")]
        private static void NormalizeMonitoredAtlasesMenu()
        {
            NormalizeMonitoredAtlases(true);
        }

        public static int NormalizeMonitoredAtlases(bool logSummary)
        {
            if (QualitySettings.activeColorSpace != ColorSpace.Linear)
            {
                if (logSummary)
                    Debug.Log("[Spine Linear Alpha] 当前项目不是 Linear 色彩空间，无需转换 Atlas。");
                return 0;
            }

            string[] folders = Spine3875CompatibilitySettings.instance.GetValidMonitoredFolders();
            if (folders.Length == 0)
                return 0;

            int changedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:SkeletonDataAsset", folders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                SkeletonDataAsset skeletonData = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(path);
                if (skeletonData != null)
                    changedCount += NormalizeSkeletonData(skeletonData, false);
            }

            AssetDatabase.SaveAssets();
            if (logSummary)
            {
                Debug.Log(
                    $"[Spine Linear Alpha] 处理完成，更新 {changedCount} 个 Atlas 材质。"
                    + "原始 PMA 贴图已保留，材质改用自动生成的 *_straight.png。");
            }

            return changedCount;
        }

        public static int NormalizeSkeletonJson(string skeletonJsonPath, bool logResult)
        {
            string directory = Path.GetDirectoryName(skeletonJsonPath)?.Replace('\\', '/');
            string fileName = Path.GetFileNameWithoutExtension(skeletonJsonPath);
            string skeletonDataPath = $"{directory}/{fileName}_SkeletonData.asset";
            SkeletonDataAsset skeletonData =
                AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonDataPath);

            if (skeletonData == null)
                return 0;

            int changed = NormalizeSkeletonData(skeletonData, logResult);
            AssetDatabase.SaveAssets();
            return changed;
        }

        public static int NormalizeSkeletonData(SkeletonDataAsset skeletonData, bool logResult)
        {
            if (skeletonData == null || QualitySettings.activeColorSpace != ColorSpace.Linear)
                return 0;

            int changedCount = 0;
            IEnumerable<Material> materials = skeletonData.atlasAssets
                .Where(atlas => atlas != null)
                .SelectMany(atlas => atlas.Materials ?? Array.Empty<Material>())
                .Where(material => material != null)
                .Distinct();

            foreach (Material material in materials)
            {
                if (NormalizeMaterial(material))
                    changedCount++;
            }

            if (changedCount > 0)
            {
                foreach (AtlasAssetBase atlas in skeletonData.atlasAssets.Where(atlas => atlas != null))
                    atlas.Clear();
                skeletonData.Clear();
            }

            if (logResult && changedCount > 0)
            {
                Debug.Log(
                    $"[Spine Linear Alpha] 已修复 {skeletonData.name} 的 {changedCount} 个 Atlas 材质。",
                    skeletonData);
            }

            return changedCount;
        }

        private static bool NormalizeMaterial(Material material)
        {
            if (material == null || !(material.mainTexture is Texture2D sourceTexture))
                return false;

            string sourcePath = AssetDatabase.GetAssetPath(sourceTexture);
            if (string.IsNullOrEmpty(sourcePath) || !sourcePath.StartsWith("Assets/", StringComparison.Ordinal))
                return false;

            // Earlier tool versions generated sibling files named *_straight.png. Spine resolves
            // atlas pages by texture name, so that naming breaks the material lookup. Migrate from
            // the untouched PMA source into a subfolder while keeping the texture name identical.
            bool usesLegacyGeneratedName = Path.GetFileNameWithoutExtension(sourcePath)
                .EndsWith(GeneratedSuffix, StringComparison.OrdinalIgnoreCase);
            if (usesLegacyGeneratedName)
            {
                string originalPath = GetOriginalPathFromLegacyGenerated(sourcePath);
                Texture2D originalTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(originalPath);
                if (originalTexture != null)
                {
                    sourceTexture = originalTexture;
                    sourcePath = originalPath;
                }
            }

            TextureImporter sourceImporter = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
            bool materialAlreadyStraight = material.HasProperty("_StraightAlphaInput")
                && material.GetInt("_StraightAlphaInput") == 1;
            bool textureAlreadyStraight = sourceImporter != null
                && sourceImporter.sRGBTexture
                && sourceImporter.alphaIsTransparency;

            if (materialAlreadyStraight && textureAlreadyStraight && !usesLegacyGeneratedName)
                return false;

            Texture2D targetTexture = sourceTexture;
            if (!IsLikelyStraightAlpha(sourcePath))
            {
                string targetPath = GetGeneratedStraightPath(sourcePath);
                GenerateStraightAlphaCopy(sourcePath, targetPath);
                CopyStraightAlphaImportSettings(sourceImporter, targetPath);
                targetTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(targetPath);
            }
            else
            {
                ApplyStraightAlphaImportSettings(sourceImporter);
                targetTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            }

            if (targetTexture == null)
                throw new InvalidOperationException($"无法加载 Straight Alpha Atlas：{sourcePath}");

            material.mainTexture = targetTexture;
            MaterialChecks.EnablePMAAtMaterial(material, false);
            EditorUtility.SetDirty(material);
            return true;
        }

        private static bool IsLikelyStraightAlpha(string assetPath)
        {
            Texture2D readableTexture = LoadPngPixels(assetPath);
            try
            {
                Color32[] pixels = readableTexture.GetPixels32();
                int partialAlphaCount = 0;
                int straightEvidenceCount = 0;

                foreach (Color32 pixel in pixels)
                {
                    if (pixel.a == 0)
                    {
                        if (pixel.r != 0 || pixel.g != 0 || pixel.b != 0)
                            straightEvidenceCount++;
                        continue;
                    }

                    if (pixel.a == 255)
                        continue;

                    partialAlphaCount++;
                    if (Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)) > pixel.a + 2)
                        straightEvidenceCount++;
                }

                if (partialAlphaCount == 0)
                    return true;

                int evidenceThreshold = Mathf.Max(8, partialAlphaCount / 10000);
                return straightEvidenceCount >= evidenceThreshold;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(readableTexture);
            }
        }

        private static void GenerateStraightAlphaCopy(string sourcePath, string targetPath)
        {
            Texture2D readableTexture = LoadPngPixels(sourcePath);
            try
            {
                Color32[] pixels = readableTexture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    if (pixel.a == 0)
                    {
                        pixel.r = 0;
                        pixel.g = 0;
                        pixel.b = 0;
                    }
                    else if (pixel.a < 255)
                    {
                        pixel.r = Unpremultiply(pixel.r, pixel.a);
                        pixel.g = Unpremultiply(pixel.g, pixel.a);
                        pixel.b = Unpremultiply(pixel.b, pixel.a);
                    }

                    pixels[i] = pixel;
                }

                readableTexture.SetPixels32(pixels);
                readableTexture.Apply(false, false);
                string absoluteTargetPath = GetAbsolutePath(targetPath);
                File.WriteAllBytes(absoluteTargetPath, readableTexture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(readableTexture);
            }

            AssetDatabase.ImportAsset(
                targetPath,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        private static Texture2D LoadPngPixels(string assetPath)
        {
            byte[] bytes = File.ReadAllBytes(GetAbsolutePath(assetPath));
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!ImageConversion.LoadImage(texture, bytes, false))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidOperationException($"无法读取 Atlas PNG：{assetPath}");
            }

            return texture;
        }

        private static byte Unpremultiply(byte color, byte alpha)
        {
            return (byte)Mathf.Clamp((color * 255 + alpha / 2) / alpha, 0, 255);
        }

        private static void CopyStraightAlphaImportSettings(
            TextureImporter sourceImporter,
            string targetPath)
        {
            TextureImporter targetImporter = AssetImporter.GetAtPath(targetPath) as TextureImporter;
            if (targetImporter == null)
                throw new InvalidOperationException($"找不到生成贴图的 TextureImporter：{targetPath}");

            if (sourceImporter != null)
            {
                TextureImporterSettings settings = new TextureImporterSettings();
                sourceImporter.ReadTextureSettings(settings);
                targetImporter.SetTextureSettings(settings);
            }

            ApplyStraightAlphaImportSettings(targetImporter);
        }

        private static void ApplyStraightAlphaImportSettings(TextureImporter importer)
        {
            if (importer == null)
                return;

            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static string GetGeneratedStraightPath(string sourcePath)
        {
            string directory = Path.GetDirectoryName(sourcePath)?.Replace('\\', '/');
            if (directory.EndsWith("/LinearAlpha", StringComparison.OrdinalIgnoreCase))
                return sourcePath;

            string generatedDirectory = $"{directory}/LinearAlpha";
            EnsureAssetFolder(generatedDirectory);
            return $"{generatedDirectory}/{Path.GetFileName(sourcePath)}";
        }

        private static string GetOriginalPathFromLegacyGenerated(string legacyPath)
        {
            string directory = Path.GetDirectoryName(legacyPath)?.Replace('\\', '/');
            string extension = Path.GetExtension(legacyPath);
            string fileName = Path.GetFileNameWithoutExtension(legacyPath);
            string originalName = fileName.Substring(0, fileName.Length - GeneratedSuffix.Length);
            return $"{directory}/{originalName}{extension}";
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder))
                return;

            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetFolder);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folderName))
                throw new InvalidOperationException($"无效的生成目录：{assetFolder}");

            if (!AssetDatabase.IsValidFolder(parent))
                EnsureAssetFolder(parent);

            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static string GetAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName
                ?? Directory.GetCurrentDirectory();
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }
    }
}

#endif
