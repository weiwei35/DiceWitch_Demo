using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

public sealed partial class ShopUIManager
{
    [Serializable]
    public sealed class ReelView
    {
        public RectTransform strip;
        [Tooltip("由上到下：上方补帧、上一行、中奖行、下一行")]
        public Image[] cells;
        public ShopReelHit hit;
        [NonSerialized] public Vector2 rest;
        [NonSerialized] public float pitch;
    }

    [Serializable]
    public sealed class LotteryView
    {
        public TMP_Text stageTitle;
        public TMP_Text roomCount;
        [FormerlySerializedAs("runCount")] public TMP_Text stageCaption;
        public Image[] roomLights;
        [FormerlySerializedAs("runLights")] public Image[] stageLights;
        public Button idleLever;
        public Button activeLever;
        public Button start;
        public TMP_Text startLabel;
        public Button push;
        public TMP_Text pushLabel;
        public Button collect;
        public Button done;
        public ReelView[] reels;
        public Sprite bombSprite;
        public Sprite materialFallbackSprite;
        public RectTransform tip;
        public TMP_Text tipText;
        [Min(.5f)] public float firstStopSeconds = 1.1f;
        [Min(.05f)] public float stopIntervalSeconds = .16f;
    }

    [Header("六轴老虎机")]
    public LotteryView lottery;

    // 视觉随机源独立于游戏随机数；帧率和动画时长都不会改变之后的奖励。
    private readonly System.Random reelArtRandom = new System.Random();
    private Coroutine reelAnimation;
    private ShopLotterySpin visibleSpin;
    private int tipReel = -1;

    private void BindLottery()
    {
        lottery.start.onClick.AddListener(RollLottery);
        lottery.idleLever.onClick.AddListener(RollLottery);
        lottery.push.onClick.AddListener(RollLottery);
        lottery.activeLever.onClick.AddListener(RollLottery);
        lottery.collect.onClick.AddListener(() =>
        {
            if (!_session.TryCollectLottery(out string error)) SetStatus(error, true);
        });
        lottery.done.onClick.AddListener(() => _session.AcknowledgeLotteryResult());

        for (int i = 0; i < lottery.reels.Length; i++)
        {
            var reel = lottery.reels[i];
            reel.rest = reel.strip.anchoredPosition;
            reel.pitch = reel.cells[2].rectTransform.anchoredPosition.y - reel.cells[3].rectTransform.anchoredPosition.y;
            reel.hit.Bind(this, i);
        }
        HideReelTip();
    }

    private void RollLottery()
    {
        if (!_session.TryBeginLotterySpin(out string error)) SetStatus(error, true);
    }

    private void RefreshLottery(int money)
    {
        ShopConfigSO config = _session.Config;
        int roomLeft = Mathf.Max(0, config.LotteryLimitPerRoom - _session.LotteryUsedInRoom);
        int runLeft = Mathf.Max(0, config.LotteryLimitPerRun - ShopRunState.LotteryUsedThisRun);
        bool spinning = _session.IsLotterySpinning;
        bool finished = _session.LotteryAwaitingResult;
        bool canPush = !spinning && !finished && _session.LotteryStage > 0;
        bool idle = !spinning && !finished && !canPush;
        var spin = _session.LotterySpin;
        int stage = spin?.Stage ?? 0;
        lottery.stageTitle.text = $"阶段 {stage}";
        lottery.roomCount.text = $"本店剩余可抽数 {roomLeft}";
        RefreshLotteryLights(lottery.roomLights, roomLeft, config.LotteryLimitPerRoom);
        int stageCount = lottery.stageLights.Length;
        RefreshLotteryLights(lottery.stageLights, stageCount - stage, stageCount);

        lottery.startLabel.text = roomLeft == 0 ? "本店已抽取" : runLeft == 0 ? "本局次数已用完" : $"开始抽奖\n{config.LotteryCost} 秘点";
        lottery.start.gameObject.SetActive(idle);
        lottery.start.interactable = roomLeft > 0 && runLeft > 0 && money >= config.LotteryCost;
        lottery.idleLever.gameObject.SetActive(idle || finished);
        lottery.idleLever.interactable = idle && lottery.start.interactable;
        lottery.activeLever.gameObject.SetActive(spinning || canPush);
        lottery.activeLever.interactable = canPush;
        if (canPush)
            lottery.pushLabel.text = $"追加\n成功率 {config.GetContinueChance(_session.LotteryStage):P0}";
        lottery.push.gameObject.SetActive(canPush);
        lottery.collect.gameObject.SetActive(canPush);
        lottery.done.gameObject.SetActive(finished);

        if (spinning)
        {
            if (reelAnimation == null && isActiveAndEnabled)
                reelAnimation = StartCoroutine(AnimateReels(_session, spin));
            return;
        }

        // 正常播放时周边符号已从最后一帧保留。重新显示已有会话时，从结果恢复中奖行。
        if (spin != visibleSpin || spin == null)
        {
            HideReelTip();
            for (int i = 0; i < lottery.reels.Length; i++)
            {
                var reel = lottery.reels[i];
                reel.strip.anchoredPosition = reel.rest;
                SetCell(reel.cells[0], null);
                SetCell(reel.cells[1], i % 2 == 0 ? _art.ManaDust : null);
                SetCell(reel.cells[2], spin != null ? ReelSprite(spin.Symbols[i]) : null);
                SetCell(reel.cells[3], i % 2 == 1 ? _art.ManaDust : null);
            }
            visibleSpin = spin;
        }
        for (int i = 0; i < lottery.reels.Length; i++)
            lottery.reels[i].hit.SetAvailable(spin != null && !spin.Failed && IsReward(spin.Symbols[i]));
    }

    private IEnumerator AnimateReels(ShopSession session, ShopLotterySpin spin)
    {
        HideReelTip();
        var previews = PreviewSymbols(session.Config, spin.Stage);
        var bands = new Sprite[lottery.reels.Length][];
        for (int i = 0; i < bands.Length; i++)
        {
            var reel = lottery.reels[i];
            reel.hit.SetAvailable(false);
            int steps = 9 + 2 * i;
            // 在终点还需要两格在上方、一格在下方，确保最后一帧滑入既定结果。
            var band = new Sprite[steps + 4];
            for (int j = 0; j < band.Length; j++)
                band[j] = previews[reelArtRandom.Next(previews.Count)];
            for (int c = 0; c < 4; c++)
                band[3 - c] = reel.cells[c].enabled ? reel.cells[c].sprite : null;
            if (spin.Stage >= 2) band[5 + i % 3] = lottery.bombSprite;
            band[steps + 1] = ReelSprite(spin.Symbols[i]);
            bands[i] = band;
        }
        float elapsed = 0f;
        float firstStop = Mathf.Max(.5f, lottery.firstStopSeconds);
        float interval = Mathf.Max(.05f, lottery.stopIntervalSeconds);
        float lastStop = firstStop + (bands.Length - 1) * interval;
        while (elapsed < lastStop)
        {
            yield return null;
            elapsed = Mathf.Min(lastStop, elapsed + Time.unscaledDeltaTime);
            for (int i = 0; i < bands.Length; i++)
            {
                float t = Mathf.Clamp01(elapsed / (firstStop + i * interval));
                float eased = t * t * (3f - 2f * t);
                DrawBand(lottery.reels[i], bands[i], eased * (bands[i].Length - 4));
            }
        }
        visibleSpin = spin;
        reelAnimation = null;
        session.CompleteLotterySpin(spin);
    }

    private static void DrawBand(ReelView reel, Sprite[] band, float travel)
    {
        int step = Mathf.FloorToInt(travel);
        reel.strip.anchoredPosition = reel.rest + Vector2.down * ((travel - step) * reel.pitch);
        for (int c = 0; c < 4; c++)
            SetCell(reel.cells[c], band[step + 3 - c]);
    }

    private static void SetCell(Image cell, Sprite sprite)
    {
        if (cell.sprite != sprite) cell.sprite = sprite;
        cell.enabled = sprite != null;
    }

    private List<Sprite> PreviewSymbols(ShopConfigSO config, int stage)
    {
        var pool = new List<Sprite> { null };
        var preview = config.GetStageRewardPreview(stage);
        if (preview.ManaDust > 0) pool.Add(_art.ManaDust);
        if (preview.HealAmount > 0) pool.Add(_art.Health);
        foreach (var entry in preview.Materials)
            if (entry.Resource != null) pool.Add(MaterialReelIcon(entry.Resource));
        var materials = ForgeManager.Instance != null ? ForgeManager.Instance.allResources : null;
        if (preview.RandomMaterialCount > 0 && materials != null)
            foreach (var material in materials)
                if (material != null) pool.Add(MaterialReelIcon(material));
        if (stage >= 2) pool.Add(lottery.bombSprite);
        return pool;
    }

    private Sprite MaterialReelIcon(ForgeResourceSO item)
    {
        return item != null && item.icon != null ? item.icon : lottery.materialFallbackSprite;
    }

    private Sprite ReelSprite(ShopReelSymbol symbol)
    {
        switch (symbol.Kind)
        {
            case ShopReelKind.ManaDust: return _art.ManaDust;
            case ShopReelKind.Heal: return _art.Health;
            case ShopReelKind.Material: return MaterialReelIcon(symbol.Material);
            case ShopReelKind.Bomb: return lottery.bombSprite;
            default: return null;
        }
    }

    private static bool IsReward(ShopReelSymbol symbol) =>
        symbol.Kind == ShopReelKind.ManaDust || symbol.Kind == ShopReelKind.Heal || symbol.Kind == ShopReelKind.Material;

    internal void ShowReelTip(int index)
    {
        if (_session == null || _session.IsLotterySpinning || dialog.activeSelf || visibleSpin == null || visibleSpin.Failed)
            return;
        var symbol = visibleSpin.Symbols[index];
        if (!IsReward(symbol)) return;

        string detail;
        switch (symbol.Kind)
        {
            case ShopReelKind.ManaDust: detail = $"秘点 ×{symbol.Amount}"; break;
            case ShopReelKind.Heal: detail = $"回复 {symbol.Amount} 点生命\n最多回复至生命上限"; break;
            default:
                detail = $"{symbol.Material.resourceName} ×{symbol.Amount}";
                if (!string.IsNullOrWhiteSpace(symbol.Material.description))
                    detail += "\n" + symbol.Material.description;
                break;
        }
        tipReel = index;
        lottery.tipText.text = detail;
        var anchor = (RectTransform)lottery.reels[index].hit.transform;
        var parent = (RectTransform)lottery.tip.parent;
        Vector3 anchorTop = anchor.TransformPoint(new Vector3(anchor.rect.center.x, anchor.rect.yMax));
        Vector3 pos = parent.InverseTransformPoint(anchorTop);
        Rect bounds = parent.rect;
        Rect box = lottery.tip.rect;
        pos.x = Mathf.Clamp(pos.x, bounds.xMin - box.xMin, bounds.xMax - box.xMax);
        pos.y = Mathf.Clamp(pos.y - box.yMin + 5f, bounds.yMin - box.yMin, bounds.yMax - box.yMax);
        pos.z = 0f;
        lottery.tip.localPosition = pos;
        lottery.tip.gameObject.SetActive(true);
    }

    internal void HideReelTip(int index)
    {
        if (tipReel == index) HideReelTip();
    }

    private void HideReelTip()
    {
        tipReel = -1;
        if (lottery?.tip != null) lottery.tip.gameObject.SetActive(false);
    }

    private void StopLotteryPresentation()
    {
        if (reelAnimation != null) StopCoroutine(reelAnimation);
        reelAnimation = null;
        HideReelTip();
        if (_session != null && _session.IsLotterySpinning)
            _session.CompleteLotterySpin(_session.LotterySpin);
        visibleSpin = null;
    }

    private void OnDisable() => StopLotteryPresentation();

    private void RefreshLotteryLights(Image[] lights, int remaining, int limit)
    {
        for (int i = 0; i < lights.Length; i++)
        {
            lights[i].gameObject.SetActive(i < limit);
            lights[i].overrideSprite = i < remaining ? _art.Lottery.PipAvailable : _art.Lottery.PipUnavailable;
        }
    }
}
