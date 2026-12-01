using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>只更新冥想背景与入场包装层，保留骰子、材料、启迪和手工节点坐标。</summary>
public static class MeditationBackgroundBuilder
{
    private const string ArtPath = "Assets/Art/法术启迪界面/法术启迪界面背景/";
    private const string UndoLabel = "Configure Meditation Background Motion";
    private const float ScaleX = 1920f / 2660f;
    private const float ScaleY = 1080f / 1440f;

    [MenuItem("Tools/DiceWitch/Update Meditation Background Motion")]
    public static void ApplyToCurrentScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出运行模式后更新冥想背景。");
        ForgeUIManager ui = UnityEngine.Object.FindObjectOfType<ForgeUIManager>(true);
        if (ui == null) throw new InvalidOperationException("当前场景中没有冥想界面。");
        Configure(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(ui.gameObject.scene))
            throw new InvalidOperationException("冥想背景已更新，但场景保存失败。");
    }

    public static void Configure(ForgeUIManager ui)
    {
        RectTransform content = (RectTransform)ui.panelRoot.transform;
        RectTransform design = content.Find("DesignRoot") as RectTransform;
        if (design == null) throw new InvalidOperationException("冥想界面缺少 DesignRoot。");

        // 裁剪层在原始 2660×1440 完整画布中的位置，保留原稿自带透明度和蜡笔笔触。
        string[] names = { "7背景", "6云朵", "5星星", "4渐隐线", "3小符号", "2圆环", "1大三角" };
        // 完整原稿是在 sRGB 中合成的；线性空间直接叠白线会明显增亮，压低装饰层以保留柔和层次。
        float[] linearOpacities = { 1f, 1f, 0.55f, 0.20f, 0.22f, 0.27f, 0.46f };
        Rect[] crops = {
            new Rect(0, 0, 2660, 1440), new Rect(0, 0, 2660, 1440),
            new Rect(0, 0, 2093, 1428), new Rect(91, 64, 1937, 1341),
            new Rect(558, 184, 1526, 1083), new Rect(604, 151, 1076, 1010),
            new Rect(388, 96, 1496, 962)
        };
        Sprite[] sprites = new Sprite[names.Length];
        for (int i = 0; i < names.Length; i++) sprites[i] = ImportSprite(names[i]);

        Undo.RegisterFullObjectHierarchyUndo(content.gameObject, UndoLabel);
        Transform oldBackground = design.Find("Background");
        if (oldBackground != null) Undo.DestroyObjectImmediate(oldBackground.gameObject);
        RectTransform background = StretchChild(design, "Background");
        background.SetAsFirstSibling();
        Undo.AddComponent<RectMask2D>(background.gameObject);

        LayeredSceneIntroAnimator intro = content.GetComponent<LayeredSceneIntroAnimator>();
        if (intro == null) intro = Undo.AddComponent<LayeredSceneIntroAnimator>(content.gameObject);
        Undo.RecordObject(intro, UndoLabel);
        intro.playOnEnable = true;
        intro.resetBeforePlay = true;
        intro.restoreOnDisable = true;
        intro.useUnscaledTime = true;
        intro.startDelay = 0f;
        intro.layerInterval = 0.075f;
        intro.layers = new List<LayeredSceneIntroAnimator.IntroLayer>();

        for (int i = 0; i < names.Length; i++)
        {
            Rect crop = crops[i];
            RectTransform layerRoot = StretchChild(background, names[i]);
            layerRoot.anchorMin = layerRoot.anchorMax = new Vector2(0f, 1f);
            layerRoot.anchoredPosition = new Vector2(crop.center.x * ScaleX, -crop.center.y * ScaleY);
            layerRoot.sizeDelta = new Vector2(crop.width * ScaleX, crop.height * ScaleY);
            if (i == 1) layerRoot.localScale = new Vector3(1.025f, 1.025f, 1f);
            RectTransform entrance = StretchChild(layerRoot, "Artwork");
            Image image = Undo.AddComponent<Image>(entrance.gameObject);
            image.sprite = sprites[i];
            image.color = new Color(1f, 1f, 1f,
                QualitySettings.activeColorSpace == ColorSpace.Linear ? linearOpacities[i] : 1f);
            image.raycastTarget = false;
            float duration = i == 0 ? 0.55f : 0.7f;
            var layer = AddLayer(intro, names[i], duration, i == 5 || i == 6 ? 0.98f : 1f);
            AddElement(layer, entrance, i == 1 || i == 3 || i == 6
                ? LayeredSceneIntroAnimator.SlideDirection.FromBottom
                : LayeredSceneIntroAnimator.SlideDirection.FadeOnly, i == 6 ? 18f : 10f);
        }
        ConfigureIdleEffects(background);
        ConfigureLineParallax(background);

        RectTransform dice = Wrap(design, "DiceEntrance", ui.diceSelection.transform);
        RectTransform center = Wrap(design, "CenterEntrance", ui.inspirationPanel.linesContainer,
            ui.inspirationPanel.optionAnchors[0].parent, ui.selectedSpellRoot.transform, ui.inspirationPanel.optionsContainer);
        RectTransform footer = Wrap(design, "ActionsEntrance", design.Find("ChoicePromptBrackets"),
            ui.stepText.transform, ui.statusText.transform, ui.confirmButton.transform);
        RectTransform scroll = Wrap(design, "ScrollEntrance", ui.scrollMotion.scrollRoot);
        RectTransform close = Wrap(design, "CloseEntrance", ui.closeButton.transform);
        dice.SetSiblingIndex(1);
        center.SetSiblingIndex(2);
        footer.SetSiblingIndex(3);
        scroll.SetSiblingIndex(4);
        close.SetSiblingIndex(5);

        var controls = AddLayer(intro, "骰子栏与法术", 0.5f);
        AddElement(controls, dice, LayeredSceneIntroAnimator.SlideDirection.FromLeft, 22f);
        AddElement(controls, center, LayeredSceneIntroAnimator.SlideDirection.FadeOnly, 0f);
        var actions = AddLayer(intro, "提示与冥想", 0.5f);
        AddElement(actions, footer, LayeredSceneIntroAnimator.SlideDirection.FromBottom, 14f);
        AddElement(actions, close, LayeredSceneIntroAnimator.SlideDirection.FadeOnly, 0f);
        var bag = AddLayer(intro, "材料卷轴", 0.55f);
        AddElement(bag, scroll, LayeredSceneIntroAnimator.SlideDirection.FromTop, 36f);

        RectTransform blocker = content.Find("IntroInputBlocker") as RectTransform;
        if (blocker == null) blocker = StretchChild(content, "IntroInputBlocker");
        blocker.SetAsLastSibling();
        Image hit = blocker.GetComponent<Image>();
        if (hit == null) hit = Undo.AddComponent<Image>(blocker.gameObject);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        blocker.gameObject.SetActive(false);
        intro.inputBlocker = blocker.gameObject;
        EditorUtility.SetDirty(intro);
    }

    public static void ConfigureIdleEffects(RectTransform background)
    {
        Transform clouds = background.Find("6云朵");
        Transform stars = background.Find("5星星");
        Transform cloudArtwork = clouds?.Find("Artwork") ?? clouds?.Find("Ambient/Artwork");
        Transform starArtwork = stars?.Find("Artwork") ?? stars?.Find("Ambient/Artwork");
        Shader cloudShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/UIMeditationCloudLoop.shader");
        if (cloudArtwork == null || starArtwork == null || cloudShader == null)
            throw new InvalidOperationException("冥想背景缺少云层、星图或云层材质。");

        Undo.RegisterFullObjectHierarchyUndo(background.gameObject, UndoLabel);
        foreach (Transform artwork in new[] { cloudArtwork, starArtwork })
        {
            var previousMotion = artwork.parent.GetComponent<UIAmbientWander>();
            if (previousMotion != null) Undo.DestroyObjectImmediate(previousMotion);
        }

        var loop = cloudArtwork.GetComponent<UICloudLoop>();
        if (loop == null) loop = Undo.AddComponent<UICloudLoop>(cloudArtwork.gameObject);
        Undo.RecordObject(loop, UndoLabel);
        loop.loopShader = cloudShader;
        EditorUtility.SetDirty(loop);

        RectTransform glows = starArtwork.Find("StarGlows") as RectTransform;
        if (glows == null) glows = StretchChild(starArtwork, "StarGlows");
        if (glows.GetComponent<CanvasRenderer>() == null) Undo.AddComponent<CanvasRenderer>(glows.gameObject);
        var twinkle = glows.GetComponent<UIStarFieldTwinkle>();
        if (twinkle == null) twinkle = Undo.AddComponent<UIStarFieldTwinkle>(glows.gameObject);
        Undo.RecordObject(twinkle, UndoLabel);
        twinkle.raycastTarget = false;
        twinkle.stars = MeditationStarPoints.ArtworkPoints;
        EditorUtility.SetDirty(twinkle);
    }

    public static void ConfigureLineParallax(RectTransform background)
    {
        var layers = new List<RectTransform>
        {
            background.Find("4渐隐线") as RectTransform,
            background.Find("3小符号") as RectTransform,
            background.Find("2圆环") as RectTransform,
            background.Find("1大三角") as RectTransform
        };
        if (layers.Contains(null))
            throw new InvalidOperationException("冥想背景缺少线稿层。");

        Undo.RegisterFullObjectHierarchyUndo(background.gameObject, UndoLabel);
        foreach (RectTransform layer in layers)
        {
            var previousMotion = layer.GetComponent<UIAmbientWander>();
            if (previousMotion == null) continue;
            Undo.DestroyObjectImmediate(previousMotion);
            var previousGroup = layer.GetComponent<CanvasGroup>();
            if (previousGroup != null) Undo.DestroyObjectImmediate(previousGroup);
        }

        // 只移动线稿父层，Artwork 继续独立负责入场。
        var parallax = background.GetComponent<MouseParallaxUI>();
        if (parallax == null) parallax = Undo.AddComponent<MouseParallaxUI>(background.gameObject);
        Undo.RecordObject(parallax, UndoLabel);
        parallax.backgroundLayers = layers;
        parallax.layerDepths = new List<float> { 0.08f, 0.25f, 0.5f, 1f };
        parallax.nearLayerMovement = new Vector2(24f, 12f);
        parallax.farLayerMultiplier = 0.08f;
        parallax.followSpeed = 3f;
        parallax.startDelay = 1.25f;
        parallax.useUnscaledTime = true;
        EditorUtility.SetDirty(parallax);
    }

    private static LayeredSceneIntroAnimator.IntroLayer AddLayer(LayeredSceneIntroAnimator intro,
        string name, float duration, float hiddenScale = 1f)
    {
        var layer = new LayeredSceneIntroAnimator.IntroLayer {
            layerName = name, duration = duration, fade = true, ease = Ease.OutCubic,
            popScale = hiddenScale < 1f, hiddenScale = hiddenScale
        };
        intro.layers.Add(layer);
        return layer;
    }

    private static void AddElement(LayeredSceneIntroAnimator.IntroLayer layer, RectTransform rect,
        LayeredSceneIntroAnimator.SlideDirection direction, float distance)
    {
        layer.elements.Add(new LayeredSceneIntroAnimator.LayerElement {
            image = rect, direction = direction, slideDistance = distance
        });
        if (rect.GetComponent<CanvasGroup>() == null) Undo.AddComponent<CanvasGroup>(rect.gameObject);
    }

    private static RectTransform Wrap(RectTransform design, string name, params Transform[] children)
    {
        RectTransform wrapper = design.Find(name) as RectTransform;
        if (wrapper == null) wrapper = StretchChild(design, name);
        foreach (Transform child in children)
        {
            if (child == null || child.parent == wrapper) continue;
            RectTransform rect = (RectTransform)child;
            Vector2 position = rect.anchoredPosition;
            Vector2 size = rect.sizeDelta;
            Vector3 scale = rect.localScale;
            Quaternion rotation = rect.localRotation;
            Undo.SetTransformParent(child, wrapper, UndoLabel);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = scale;
            rect.localRotation = rotation;
        }
        return wrapper;
    }

    private static RectTransform StretchChild(Transform parent, string name)
    {
        GameObject instance = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(instance, UndoLabel);
        RectTransform rect = (RectTransform)instance.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        return rect;
    }

    private static Sprite ImportSprite(string name)
    {
        string path = ArtPath + name + ".png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("找不到背景素材：" + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new InvalidOperationException("背景素材导入失败：" + path);
        return sprite;
    }
}
