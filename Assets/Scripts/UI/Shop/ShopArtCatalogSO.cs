using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 商店界面的美术引用。场景面板直接引用此配置，用于切换商品、骰子和抽奖的显示状态。
/// 预览图包含示例内容，不参与实际界面拼装。
/// </summary>
[CreateAssetMenu(menuName = "Dice Witch/Shop Art Catalog", fileName = "ShopArtCatalog")]
public sealed class ShopArtCatalogSO : ScriptableObject
{
    [Header("Scene")]
    public Sprite Background;
    public Sprite Cart;
    public Sprite Foreground;
    public Sprite Merchant;
    public Sprite Close;
    public Sprite ManaDust;
    public Sprite Health;
    public Sprite BackpackBar;
    public Sprite BackpackSlot;
    public Sprite ArrowRight;
    public Sprite ArrowLeftDisabled;
    public Sprite DefaultDicePreview;
    public TMP_FontAsset Font;

    [Header("Sections")]
    public ShopGoodsSprites Goods = new ShopGoodsSprites();
    public ShopLotterySprites Lottery = new ShopLotterySprites();
    public ShopDiceSelectionSprites DiceSelection = new ShopDiceSelectionSprites();
    public ShopResetSchoolSprites ResetSchool = new ShopResetSchoolSprites();
    public ShopResetAffixSprites ResetAffix = new ShopResetAffixSprites();
}

[Serializable]
public sealed class ShopGoodsSprites
{
    public Sprite LargeFrame;
    public Sprite Card;
    public Sprite SoldCard;
    public Sprite ServicePanel;
}

[Serializable]
public sealed class ShopLotterySprites
{
    public Sprite Machine;
    public Sprite LeverIdle;
    public Sprite LeverActive;
    public Sprite StartButton;
    public Sprite CashOutButton;
    public Sprite PushButton;
    public Sprite RewardStrip;
    public Sprite PipAvailable;
    public Sprite PipUnavailable;
}

[Serializable]
public sealed class ShopDiceSelectionSprites
{
    public Sprite CenterCircle;
    public Sprite AffixBar;
    public Sprite OwnedSlot;
    public Sprite EmptySlot;
    public Sprite SelectionGlow;
    public Sprite ResetSchoolArrow;
    public Sprite ResetAffixArrow;
    public Sprite DiceNamePlate;
}

[Serializable]
public sealed class ShopResetSchoolSprites
{
    public Sprite BackButton;
    public Sprite Slot;
    public Sprite SelectionGlow;
    public Sprite Divider;
}

[Serializable]
public sealed class ShopResetAffixSprites
{
    public Sprite BackButton;
    public Sprite CenterCircle;
    public Sprite Divider;
    public Sprite ConfirmButton;
    public Sprite ConfirmDisabledButton;
    public Sprite SelectionGlow;
    public Sprite SelectionArrow;
}
