using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// 将美术提供的 2660×1440 冥想布局构建为 1920×1080 UI。
/// 只替换 Canvas_Main/Forge/Content；保留流程管理器、材料库存和其他场景对象。
/// </summary>
public static class MeditationUIBuilder
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ArtPath = "Assets/Art/法术启迪界面/";
    private const string AffixArtPath = "Assets/Art/第一批法术启迪图标第二版/";
    private const string OptionPrefabPath = "Assets/Prefab/ForgeUI/OptionUI_Meditation.prefab";
    private const string ResourcePrefabPath = "Assets/Prefab/ForgeUI/ResUI_Meditation.prefab";
    private const string QualityConfigPath = "Assets/Data/Progression/ForgeQualityWeights.asset";
    private const string WhiteMaterialPath = "Assets/Art/Mat/ForgeWhiteSchoolIcons.mat";
    private const float ScaleX = 1920f / 2660f;
    private const float ScaleY = 1080f / 1440f;
    private static readonly Color Ink = new Color(0.08f, 0.045f, 0.065f, 1f);
    private static TMP_FontAsset _font;
    private static Material _whiteSchoolMaterial;
    private static bool _recordSceneUndo;

    [MenuItem("Tools/DiceWitch/Build Meditation UI")]
    private static void BuildFromMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        _recordSceneUndo = false;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请在非运行状态构建冥想界面。");
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("请先打开 SampleScene，再构建冥想界面。");

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Canvas_Main");
        Transform forgeRoot = canvas != null ? canvas.transform.Find("Forge") : null;
        ForgeUIManager ui = forgeRoot != null ? forgeRoot.GetComponent<ForgeUIManager>() : null;
        if (ui == null) throw new InvalidOperationException("场景缺少 Canvas_Main/Forge 上的 ForgeUIManager。");
        RectTransform content = ui.panelRoot != null ? ui.panelRoot.transform as RectTransform : forgeRoot.Find("Content") as RectTransform;
        if (content == null) throw new InvalidOperationException("冥想界面缺少 Content。");
        ForgeManager forge = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<ForgeManager>(true)).FirstOrDefault();
        if (forge == null) throw new InvalidOperationException("场景缺少 ForgeManager。");

        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Font/ChillHuoSong_F_Regular SDF.asset");
        if (_font == null)
            _font = content.GetComponentsInChildren<TextMeshProUGUI>(true).Select(text => text.font).FirstOrDefault(font => font != null);
        if (_font == null) throw new InvalidOperationException("找不到冥想界面的中文字体。");

        ImportSprites(ArtPath);
        ImportSprites(AffixArtPath);
        _whiteSchoolMaterial = CreateWhiteSchoolMaterial();
        GameObject optionPrefab = CreateOptionPrefab();
        GameObject resourcePrefab = CreateResourcePrefab();
        List<ForgeAffixSO> affixes = CreateAffixAssets();
        ForgeQualityWeightsConfigSO weights = LoadOrCreate<ForgeQualityWeightsConfigSO>(QualityConfigPath, out bool newWeights);
        if (newWeights)
            weights.round1 = weights.round2 = weights.round3 = ForgeQualityWeights.Default;
        EditorUtility.SetDirty(weights);

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Meditation UI");
        Undo.RegisterFullObjectHierarchyUndo(forgeRoot.gameObject, "Build Meditation UI");
        Undo.RecordObject(forge, "Configure Meditation Affixes");
        DisableTooltipRaycasts(scene);
        bool wasActive = content.gameObject.activeSelf;
        content.gameObject.SetActive(false);
        for (int i = content.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(content.GetChild(i).gameObject);
        Component[] previousComponents = content.GetComponents<Component>();
        for (int i = previousComponents.Length - 1; i >= 0; i--)
            if (previousComponents[i] != null && !(previousComponents[i] is RectTransform))
                Undo.DestroyObjectImmediate(previousComponents[i]);
        Stretch(content);
        content.localScale = Vector3.one;
        content.localRotation = Quaternion.identity;
        ui.panelRoot = content.gameObject;
        _recordSceneUndo = true;
        Image viewportBackdrop = Add<Image>(content.gameObject);
        viewportBackdrop.color = new Color(0.065f, 0.025f, 0.10f, 1f);
        viewportBackdrop.raycastTarget = true;
        RectTransform design = RectAt(content, "DesignRoot", 0, 0, 2660, 1440);
        design.anchorMin = design.anchorMax = new Vector2(0.5f, 0.5f);
        design.anchoredPosition = Vector2.zero;
        ForgeDesignLayout designLayout = Add<ForgeDesignLayout>(content.gameObject);
        designLayout.designRoot = design;

        Image background = ImageAt(design, "Background", Sprite("背景.png"), 1330, 720, 2660, 1440);
        Stretch(background.rectTransform);
        background.raycastTarget = true;

        ForgeDiceSelectionPanel diceSelection = BuildDiceList(design);
        RectTransform lines = StretchChild(design, "InspirationLines");
        RectTransform anchors = StretchChild(design, "InspirationAnchors");
        RectTransform spellRoot = RectAt(design, "SelectedSpell", 1135, 650, 174, 164);
        ImageAt(spellRoot, "Frame", Sprite("有法术框.png"), 87, 82, 174, 164);
        Image spellIcon = ImageAt(spellRoot, "Icon", null, 87, 82, 83, 83);
        spellIcon.material = _whiteSchoolMaterial;
        Add<ForgeDiceTooltipTarget>(spellIcon.gameObject);
        spellIcon.raycastTarget = true;
        spellIcon.enabled = false;
        diceSelection.spellIconImage = spellIcon;
        spellRoot.gameObject.SetActive(false);
        RectTransform options = StretchChild(design, "InspirationOptions");
        ForgeInspirationPanel inspiration = Add<ForgeInspirationPanel>(options.gameObject);
        inspiration.optionsContainer = options;
        inspiration.linesContainer = lines;
        inspiration.spellAnchor = spellIcon.rectTransform;
        inspiration.optionButtonPrefab = optionPrefab;
        Vector2[] coordinates =
        {
            new Vector2(1135, 410), new Vector2(850, 810), new Vector2(1420, 810),
            new Vector2(1345, 300), new Vector2(615, 740), new Vector2(1575, 960),
            new Vector2(1135, 150), new Vector2(400, 1000), new Vector2(1835, 1010)
        };
        inspiration.optionAnchors = new RectTransform[coordinates.Length];
        for (int i = 0; i < coordinates.Length; i++)
            inspiration.optionAnchors[i] = RectAt(anchors, "Round" + (i / 3 + 1) + "_Option" + (i % 3 + 1),
                coordinates[i].x, coordinates[i].y, 176, 176);

        ImageAt(design, "ChoicePromptBrackets", Sprite("选择强化支线（括号）.png"), 1135, 1120, 775, 64);
        TextMeshProUGUI stepText = TextAt(design, "StepText", "请先选择法术", 1135, 1117, 600, 56, 38, Color.white);
        TextMeshProUGUI statusText = TextAt(design, "StatusText", "", 1135, 1170, 1350, 44, 24, new Color(0.84f, 0.79f, 0.86f));
        Button confirm = ButtonAt(design, "MeditateButton", Sprite("冥想（不可点击）.png"), 1135, 1290, 800, 200);
        TextAt(confirm.transform, "Label", "冥想", 400, 100, 420, 120, 82, Color.black);
        confirm.interactable = false;

        RectTransform scroll = RectAt(design, "EnlightenmentScroll", 2006 + 327, 63 + 688.5f, 654, 1377);
        ImageAt(scroll, "ScrollArtwork", Sprite("启迪区域底图.png"), 327, 688.5f, 654, 1377);
        CanvasGroup scrollGroup = Add<CanvasGroup>(scroll.gameObject);
        ForgePanelMotion motion = Add<ForgePanelMotion>(scroll.gameObject);
        motion.scrollRoot = scroll;
        motion.group = scrollGroup;
        TextAt(scroll, "MaterialsTitle", "选择强化的材料", 327, 180, 510, 64, 38, Ink);
        ForgeMaterialInputPanel material = Add<ForgeMaterialInputPanel>(scroll.gameObject);
        BuildMaterialInputs(scroll, material);
        RectTransform preview = RectAt(scroll, "PossibleResults", 327, 456, 176, 158);
        Image previewFrame = ImageAt(preview, "Frame", Sprite("有法术框.png"), 88, 79, 176, 158);
        previewFrame.color = new Color(0.22f, 0.12f, 0.19f, 0.85f);
        TextAt(preview, "QuestionMark", "？", 88, 75, 100, 100, 68, Ink);
        Image hit = Add<Image>(preview.gameObject);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        ForgePossibleResultsTooltip previewTooltip = Add<ForgePossibleResultsTooltip>(preview.gameObject);
        previewTooltip.content = "选择法术后可查看本轮全部启迪及概率。";
        TextAt(scroll, "PossibleResultsLabel", "可能的启迪 · 悬停查看", 327, 535, 370, 32, 23, Ink);
        Button enlighten = ButtonAt(scroll, "EnlightenButton", Sprite("启迪（不可点击）.png"), 327, 770, 420, 83);
        TextAt(enlighten.transform, "Label", "启迪", 210, 41.5f, 230, 65, 54, Color.black);
        enlighten.interactable = false;
        TextMeshProUGUI remaining = TextAt(scroll, "RemainingText", "剩余启迪次数：3/3", 327, 825, 480, 42, 29, Color.white);
        BuildBag(scroll, material, resourcePrefab);
        Button close = ButtonAt(design, "CloseButton", Sprite("退出.png"), 2580, 70, 115, 115);

        ui.closeButton = close;
        ui.diceSelection = diceSelection;
        ui.materialInput = material;
        ui.inspirationPanel = inspiration;
        ui.scrollMotion = motion;
        ui.selectedSpellRoot = spellRoot.gameObject;
        ui.enlightenButton = enlighten;
        ui.confirmButton = confirm;
        ui.enlightenEnabledSprite = Sprite("启迪（可点击）.png");
        ui.enlightenDisabledSprite = Sprite("启迪（不可点击）.png");
        ui.confirmEnabledSprite = Sprite("冥想（可点击）.png");
        ui.confirmDisabledSprite = Sprite("冥想（不可点击）.png");
        ui.stepText = stepText;
        ui.statusText = statusText;
        ui.remainingText = remaining;
        ui.previewTooltip = previewTooltip;
        forge.allAffixes = affixes;
        forge.qualityWeightsConfig = weights;
        EditorUtility.SetDirty(ui);
        EditorUtility.SetDirty(forge);
        scrollGroup.alpha = 0f;
        scrollGroup.interactable = false;
        scrollGroup.blocksRaycasts = false;
        MeditationBackgroundBuilder.Configure(ui);
        content.gameObject.SetActive(wasActive);
        Canvas.ForceUpdateCanvases();
        designLayout.RefreshLayout();
        _recordSceneUndo = false;
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("冥想界面已构建，但 SampleScene 保存失败。");
        return "Meditation UI built and saved: " + ScenePath + "\n" + OptionPrefabPath + "\n" + ResourcePrefabPath
            + "\n" + QualityConfigPath + "\n" + WhiteMaterialPath + "\n7 affixes: Assets/Scripts/Progression/Data_Affix/qidi_001.asset – qidi_007.asset";
    }

    private static void DisableTooltipRaycasts(Scene scene)
    {
        HashSet<Graphic> graphics = new HashSet<Graphic>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (TooltipSystem tooltip in root.GetComponentsInChildren<TooltipSystem>(true))
            {
                if (tooltip.tooltipText != null) graphics.Add(tooltip.tooltipText);
                if (tooltip.tooltipPanel != null)
                    foreach (Graphic graphic in tooltip.tooltipPanel.GetComponentsInChildren<Graphic>(true))
                        graphics.Add(graphic);
            }
        }
        foreach (Graphic graphic in graphics)
        {
            if (graphic == null || !graphic.raycastTarget) continue;
            Undo.RecordObject(graphic, "Disable Tooltip Raycasts");
            graphic.raycastTarget = false;
            EditorUtility.SetDirty(graphic);
        }
    }

    private static ForgeDiceSelectionPanel BuildDiceList(RectTransform parent)
    {
        RectTransform list = StretchChild(parent, "DiceSelection");
        ForgeDiceSelectionPanel panel = Add<ForgeDiceSelectionPanel>(list.gameObject);
        ImageAt(list, "ListArtwork", Sprite("法术选择框底部.png"), 132, 720, 222, 1367);
        panel.slots = new ForgeDiceListSlot[7];
        for (int i = 0; i < panel.slots.Length; i++)
        {
            Button button = ButtonAt(list, "DiceSlot_" + (i + 1), Sprite("无法术框.png"), 132, 175 + 175 * i, 174, 164);
            ForgeDiceListSlot slot = Add<ForgeDiceListSlot>(button.gameObject);
            slot.button = button;
            slot.backgroundImage = button.image;
            slot.occupiedSprite = Sprite("有法术框.png");
            slot.emptySprite = Sprite("无法术框.png");
            slot.selectionImage = ImageAt(button.transform, "Selected", Sprite("选中法术.png"), 87, 82, 174, 170);
            slot.selectionImage.enabled = false;
            slot.iconImage = ImageAt(button.transform, "SchoolIcon", null, 87, 82, 83, 83);
            slot.iconImage.material = _whiteSchoolMaterial;
            slot.iconImage.enabled = false;
            slot.completedIndicator = TextAt(button.transform, "Completed", "已完成", 87, 170, 150, 30, 20,
                new Color(0.91f, 0.83f, 0.55f)).gameObject;
            slot.completedIndicator.SetActive(false);
            Add<ForgeDiceTooltipTarget>(button.gameObject);
            panel.slots[i] = slot;
        }
        return panel;
    }

    private static void BuildMaterialInputs(RectTransform scroll, ForgeMaterialInputPanel panel)
    {
        RectTransform inputs = StretchChild(scroll, "MaterialInputs");
        panel.materialSlotBar = inputs.gameObject;
        panel.materialSlotButtons = new Button[3];
        panel.materialSlotIcons = new Image[3];
        Vector2[] centers = { new Vector2(156, 330), new Vector2(500, 330), new Vector2(327, 624) };
        for (int i = 0; i < centers.Length; i++)
        {
            Button button = ButtonAt(inputs, "MaterialSlot_" + (i + 1), null, centers[i].x, centers[i].y, 138, 140);
            button.image.color = Color.clear;
            Image icon = ImageAt(button.transform, "ResourceIcon", null, 69, 70, 111, 111);
            icon.enabled = false;
            panel.materialSlotButtons[i] = button;
            panel.materialSlotIcons[i] = icon;
        }
    }

    private static void BuildBag(RectTransform scroll, ForgeMaterialInputPanel panel, GameObject prefab)
    {
        RectTransform bag = RectAt(scroll, "MaterialBag", 330, 1121, 500, 450);
        panel.bagPanel = bag.gameObject;
        ScrollRect scrollRect = Add<ScrollRect>(bag.gameObject);
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 32f;
        RectTransform viewport = StretchChild(bag, "Viewport");
        RawImage backing = Add<RawImage>(viewport.gameObject);
        Texture2D paper = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath + "启迪区域底图.png");
        backing.texture = paper;
        // 复用卷轴的空白纸面，遮住底图的固定格线；真正的格子随背包内容滚动。
        backing.uvRect = new Rect(35f / 654f, (1377f - 820f) / 1377f, 545f / 654f, 110f / 1377f);
        backing.raycastTarget = true;
        Add<RectMask2D>(viewport.gameObject);
        RectTransform gridRect = StretchChild(viewport, "Cells");
        gridRect.anchorMin = new Vector2(0, 1);
        gridRect.anchorMax = new Vector2(1, 1);
        gridRect.pivot = new Vector2(0.5f, 1);
        gridRect.sizeDelta = new Vector2(0, 448 * ScaleY);
        GridLayoutGroup grid = Add<GridLayoutGroup>(gridRect.gameObject);
        grid.cellSize = new Vector2(138 * ScaleX, 140 * ScaleY);
        grid.spacing = new Vector2(25 * ScaleX, 14 * ScaleY);
        grid.padding = new RectOffset(Mathf.RoundToInt(6 * ScaleX), 0, 0, 0);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperLeft;
        ContentSizeFitter fitter = Add<ContentSizeFitter>(gridRect.gameObject);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        panel.bagItemContainer = gridRect;
        panel.resourceButtonPrefab = prefab;
        panel.bagSlots = new ForgeResourceButton[9];
        for (int i = 0; i < panel.bagSlots.Length; i++)
        {
            GameObject cell = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gridRect);
            cell.name = "BagCell_" + (i + 1);
            Undo.RegisterCreatedObjectUndo(cell, "Create Meditation Bag Cell");
            panel.bagSlots[i] = cell.GetComponent<ForgeResourceButton>();
            panel.bagSlots[i].SetupEmpty();
        }
        scrollRect.viewport = viewport;
        scrollRect.content = gridRect;
        RectTransform track = RectAt(scroll, "BagScrollTrack", 578, 1126.5f, 38, 461);
        Image trackHit = Add<Image>(track.gameObject);
        trackHit.color = Color.clear;
        trackHit.raycastTarget = true;
        ImageAt(track, "TrackArtwork", Sprite("滑动底条.png"), 19, 230.5f, 23, 461);
        Image diamond = ImageAt(track, "Diamond", Sprite("滑块.png"), 19, 18, 38, 36);
        diamond.rectTransform.anchorMin = diamond.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        diamond.rectTransform.anchoredPosition = new Vector2(0, -18 * ScaleY);
        ForgeBagScrollbar indicator = Add<ForgeBagScrollbar>(track.gameObject);
        indicator.scrollRect = scrollRect;
        indicator.track = track;
        indicator.thumb = diamond.rectTransform;
        scrollRect.verticalNormalizedPosition = 1f;
        indicator.RefreshThumb();
    }

    private static GameObject CreateOptionPrefab()
    {
        GameObject root = new GameObject("OptionUI_Meditation", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(ForgeOptionButton));
        root.layer = 5;
        RectTransform rect = (RectTransform)root.transform;
        rect.sizeDelta = new Vector2(176 * ScaleX, 176 * ScaleY);
        Image target = root.GetComponent<Image>();
        target.color = Color.clear;
        Button button = root.GetComponent<Button>();
        button.targetGraphic = target;
        button.transition = Selectable.Transition.None;
        ConfigureScaleOnlyInteraction(button);
        ForgeOptionButton view = root.GetComponent<ForgeOptionButton>();
        view.selectionImage = ImageAt(rect, "Selection", Sprite("选中法术.png"), 88, 88, 211, 211);
        view.selectionImage.enabled = false;
        view.iconImage = ImageAt(rect, "Icon", null, 88, 88, 176, 176);
        view.iconImage.enabled = false;
        view.attachButton = button;
        view.group = root.GetComponent<CanvasGroup>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, OptionPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateResourcePrefab()
    {
        GameObject root = new GameObject("ResUI_Meditation", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ForgeResourceButton));
        root.layer = 5;
        RectTransform rect = (RectTransform)root.transform;
        rect.sizeDelta = new Vector2(138 * ScaleX, 140 * ScaleY);
        Image target = root.GetComponent<Image>();
        target.sprite = Sprite("背包格（备用）.png");
        Button button = root.GetComponent<Button>();
        button.targetGraphic = target;
        button.transition = Selectable.Transition.None;
        ConfigureScaleOnlyInteraction(button);
        ForgeResourceButton view = root.GetComponent<ForgeResourceButton>();
        view.iconImage = ImageAt(rect, "Icon", null, 69, 63, 102, 102);
        view.countText = TextAt(rect, "Count", "", 94, 120, 73, 30, 24, Ink);
        view.countText.alignment = TextAlignmentOptions.BottomRight;
        view.SetupEmpty();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ResourcePrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static List<ForgeAffixSO> CreateAffixAssets()
    {
        const string portraitLore = "“灰帽子”王尔德的晚年开始沉迷于绘画，相较于他传奇的炼金法术，他的绘画技巧实在令人难以恭维。但炼金学派大师的称号让他的画作颇具收藏价值，其中一幅无名少年的肖像最为出名，画中一个衣着褴褛的少年在荒野上奔跑。";
        const string emeraldLore = "炼金大师王尔德撰写的第一份配方，原稿雕刻在一块硕大的翡翠上，其上没有什么高深莫测的语言，更多是关于如何吃饱，如何治病以及如何活着。";
        string[] names = { "无名少年肖像（一）", "无名少年肖像（二）", "翠玉录（一）", "翠玉录（二）", "矮人的锅炉经", "王尔德的贤者之石", "米莱狄的鸽卜" };
        string[] icons = { "无名少年的肖像/铜.png", "无名少年的肖像/铜.png", "翠玉录/银.png", "翠玉录/银.png", "矮人的锅炉经/金.png", "王尔德的贤者之石/金.png", "米莱迪的鸽子/银.png" };
        int[] qualities = { 1, 1, 2, 2, 3, 3, 2 };
        string[] lore =
        {
            portraitLore, portraitLore, emeraldLore, emeraldLore,
            "地下穴居矮人中流传的炼金书籍，没人知晓这本锅炉经真正的作者是谁。相传这是由坐在锅炉前的母亲们积攒下来的知识。",
            "炼金学派的传奇法术，传说中能够实现愿望的奇迹魔法造物，历史上最后一次出现是由“灰帽子”王尔德制作而出。",
            "在很长一段时间里，东部大陆最出名的占卜师是一名无师自通的少女。她豢养着大量的鸽子，每天都会打开鸽笼，通过群鸽飞翔的轨迹占卜今日的运势。"
        };
        List<ForgeAffixSO> affixes = new List<ForgeAffixSO>();
        for (int i = 0; i < names.Length; i++)
        {
            string id = "qidi_" + (i + 1).ToString("000");
            ForgeAffixSO affix = LoadOrCreate<ForgeAffixSO>("Assets/Scripts/Progression/Data_Affix/" + id + ".asset", out _);
            affix.id = id;
            affix.affixName = names[i];
            affix.tier = qualities[i];
            affix.bonus = i == 6 ? 1 : i + 1;
            affix.effectType = i == 6 ? ForgeAffixEffect.GainOnPhysicalChange : ForgeAffixEffect.FixedSettlement;
            affix.icon = AssetDatabase.LoadAssetAtPath<Sprite>(AffixArtPath + icons[i]);
            if (affix.icon == null) throw new InvalidOperationException("缺少启迪图标：" + icons[i]);
            affix.description = i == 6 ? "本回合每当该骰子的物理点数实际变化，结算效果 +1；每回合重置。"
                : "结算效果 +" + (i + 1) + "（同时影响伤害与护甲，不改变骰子物理点数）";
            affix.lore = lore[i];
            affix.schoolBackground = i == 6 ? "奥术学派" : "炼金学派";
            affix.allowedSpellTypes = new DiceSpellType[0];
            EditorUtility.SetDirty(affix);
            affixes.Add(affix);
        }
        return affixes;
    }

    private static Material CreateWhiteSchoolMaterial()
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/AllIn1SpriteShader/Resources/AllIn1SpriteShaderUiMask.shader");
        if (shader == null) throw new InvalidOperationException("找不到已有的 UI 图标材质着色器。");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(WhiteMaterialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, WhiteMaterialPath);
        }
        material.shader = shader;
        material.shaderKeywords = new[] { "HITEFFECT_ON" };
        material.SetColor("_Color", Color.white);
        material.SetColor("_HitEffectColor", Color.white);
        material.SetFloat("_HitEffectBlend", 1f);
        material.SetFloat("_HitEffectGlow", 1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ImportSprites(string directory)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { directory.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport();
        }
    }

    private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        created = asset == null;
        if (created)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    private static T Add<T>(GameObject gameObject) where T : Component
    {
        return _recordSceneUndo ? Undo.AddComponent<T>(gameObject) : gameObject.AddComponent<T>();
    }

    private static Sprite Sprite(string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + name);
        if (sprite == null) throw new InvalidOperationException("缺少冥想素材：" + name);
        return sprite;
    }

    private static RectTransform RectAt(Transform parent, string name, float x, float y, float width, float height)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = 5;
        RectTransform rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x * ScaleX, -y * ScaleY);
        rect.sizeDelta = new Vector2(width * ScaleX, height * ScaleY);
        if (_recordSceneUndo) Undo.RegisterCreatedObjectUndo(gameObject, "Create Meditation UI");
        return rect;
    }

    private static RectTransform StretchChild(Transform parent, string name)
    {
        RectTransform rect = RectAt(parent, name, 0, 0, 0, 0);
        Stretch(rect);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static Image ImageAt(Transform parent, string name, Sprite sprite, float x, float y, float width, float height)
    {
        RectTransform rect = RectAt(parent, name, x, y, width, height);
        Image image = Add<Image>(rect.gameObject);
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = false;
        return image;
    }

    /// <summary>冥想按钮保持图形朝向，仅以轻微缩放反馈悬浮、按下和点击。</summary>
    public static void ConfigureScaleOnlyInteraction(Button button)
    {
        JuicyButtonEffect effect = button.GetComponent<JuicyButtonEffect>();
        if (effect == null) effect = Add<JuicyButtonEffect>(button.gameObject);
        effect.hoverRotation = 0f;
        effect.hoverScale = 1.05f;
        effect.hoverDuration = 0.16f;
        effect.pressScale = 0.96f;
        effect.pressDuration = 0.08f;
        effect.clickPunchScale = 0.03f;
        effect.clickPunchDuration = 0.16f;
    }

    private static Button ButtonAt(Transform parent, string name, Sprite sprite, float x, float y, float width, float height)
    {
        Image image = ImageAt(parent, name, sprite, x, y, width, height);
        image.raycastTarget = true;
        Button button = Add<Button>(image.gameObject);
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        ConfigureScaleOnlyInteraction(button);
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        return button;
    }

    private static TextMeshProUGUI TextAt(Transform parent, string name, string value, float x, float y, float width, float height, float size, Color color)
    {
        RectTransform rect = RectAt(parent, name, x, y, width, height);
        TextMeshProUGUI text = Add<TextMeshProUGUI>(rect.gameObject);
        text.font = _font;
        text.text = value;
        text.fontSize = size * ScaleY;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
        return text;
    }
}
