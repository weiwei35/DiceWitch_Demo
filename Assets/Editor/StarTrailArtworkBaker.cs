using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class StarTrailArtworkBaker
{
    private const string Menu = "Tools/UI/Rebuild Original Star Trail Artwork";
    private const string Folder = "Assets/Data/UI/StarTrailArtwork/";

    [MenuItem(Menu)]
    public static void Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before rebuilding star-trail artwork.");

        var draft = ScriptableObject.CreateInstance<StarTrailArtworkData>();
        try
        {
            JsonUtility.FromJsonOverwrite(File.ReadAllText("Tools/Art/StarTrails/StarTrailArtworkBake.json"), draft);
            if (draft.sourceSize.x <= 0 || draft.sourceSize.y <= 0 || draft.ellipse <= 0
                || draft.strokes == null || draft.strokes.Length == 0)
                throw new InvalidDataException("Star-trail bake has no valid source geometry.");

            int cells = 0;
            foreach (var stroke in draft.strokes)
            {
                if (stroke == null || stroke.cells == null)
                    throw new InvalidDataException("Star-trail bake contains a missing stroke.");
                foreach (var cell in stroke.cells)
                {
                    if (cell.source.width <= 0 || cell.source.height <= 0
                        || cell.source.size != cell.atlas.size)
                        throw new InvalidDataException("Invalid cell Rect; preserve its serializedVersion marker.");
                    cells++;
                }
            }
            if (cells == 0 || cells * 4 >= 65000)
                throw new InvalidDataException("Star-trail bake exceeds the supported UI mesh size.");

            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "StarTrailInkAtlas.png");
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            draft.atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "StarTrailInkAtlas.png");
            if (draft.atlas == null || draft.atlas.width != 2048 || draft.atlas.height != 4096)
                throw new InvalidDataException("The original ink atlas must import at 2048 × 4096.");

            string path = Folder + "OriginalStarTrailArtwork.asset";
            var data = AssetDatabase.LoadAssetAtPath<StarTrailArtworkData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<StarTrailArtworkData>();
                AssetDatabase.CreateAsset(data, path);
            }
            draft.name = data.name;
            EditorUtility.CopySerialized(draft, data);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log($"Rebuilt original star-trail artwork: {draft.strokes.Length} strokes, {cells} cells.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(draft);
        }
    }
}
