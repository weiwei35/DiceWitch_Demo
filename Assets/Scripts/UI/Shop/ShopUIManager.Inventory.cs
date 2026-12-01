using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ShopUIManager
{
    [Serializable]
    public class ProductCard
    {
        public Button buy;
        public Image icon;
        public TMP_Text title, price;
        public ShopHint hint;
    }

    [Serializable]
    public class InventorySlot
    {
        public Button button;
        public Image icon;
        public TMP_Text initial, label;
        public ShopHint hint;
    }

    [Serializable]
    public class InventoryArrow
    {
        public Button button;
        public Image available, unavailable;

        public void SetAvailable(bool enabled)
        {
            button.interactable = enabled;
            available.enabled = enabled;
            unavailable.enabled = !enabled;
        }
    }

    [Serializable]
    public class InventoryView
    {
        public TMP_Text mana, health;
        public ProductCard[] products;
        public Button openBag, closeBag;
        public InventorySlot[] quickSlots, detailSlots;
        public InventoryArrow quickPrevious, quickNext, detailPrevious, detailNext;
        public TMP_Text detailPage, emptyBag;
    }

    [Header("商品、生命、秘点和背包")]
    public InventoryView inventory;

    private struct BagEntry
    {
        public string name, detail;
        public int count;
        public Sprite icon;
    }

    private readonly List<BagEntry> _bagEntries = new List<BagEntry>();
    private int _quickPage, _detailPage;

    private void BindInventory()
    {
        for (int i = 0; i < inventory.products.Length; i++)
        {
            int index = i;
            inventory.products[i].buy.onClick.AddListener(() => OnBuy(index));
        }
        BindBagSlots(inventory.quickSlots, false);
        BindBagSlots(inventory.detailSlots, true);
        inventory.openBag.onClick.AddListener(ShowInventoryDetails);
        inventory.closeBag.onClick.AddListener(CloseModal);
        inventory.quickPrevious.button.onClick.AddListener(() => TurnInventoryPage(false, -1));
        inventory.quickNext.button.onClick.AddListener(() => TurnInventoryPage(false, 1));
        inventory.detailPrevious.button.onClick.AddListener(() => TurnInventoryPage(true, -1));
        inventory.detailNext.button.onClick.AddListener(() => TurnInventoryPage(true, 1));
    }

    private void BindBagSlots(InventorySlot[] slots, bool details)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            slots[i].button.onClick.AddListener(() =>
            {
                int index = (details ? _detailPage : _quickPage) * slots.Length + slot;
                if (index < 0 || index >= _bagEntries.Count) return;
                string description = DescribeItem(_bagEntries[index]);
                if (details) _modalDescription.text = description;
                else SetStatus(description, false);
            });
        }
    }

    private static string DescribeItem(BagEntry item)
    {
        return $"{item.name} ×{item.count}　{item.detail}";
    }

    private void ResetInventory()
    {
        _quickPage = 0;
        _detailPage = 0;
    }

    private void RefreshInventory(int money)
    {
        PlayerManager player = PlayerManager.Instance;
        inventory.mana.text = money.ToString();
        inventory.health.text = $"{player?.currentHp ?? 0}/{player?.maxHp ?? 0}";
        for (int i = 0; i < inventory.products.Length; i++)
        {
            ShopStockEntry entry = i < _session.Stock.Count ? _session.Stock[i] : null;
            ProductCard card = inventory.products[i];
            ShopProductDefinition product = entry?.Product;
            bool sold = entry != null && entry.IsSold;
            card.buy.image.overrideSprite = sold ? _art.Goods.SoldCard : null;
            card.buy.interactable = product != null && !sold && money >= product.Price;
            card.title.text = product != null ? product.Name : "暂无商品";
            card.price.text = product == null ? "" : sold ? "已售" : $"{product.Price} 秘点";
            SetIcon(card.icon, ProductIcon(product));
            string detail = product == null ? "此类商品暂未上架。" : $"{product.Name}　{product.Description}";
            if (product?.Material != null) detail += $" ×{product.MaterialCount}";
            if (product?.MapItem != null) detail += $" ×{product.MapItemCount}";
            if (product != null && sold) detail += "（已售出）";
            else if (product != null && money < product.Price) detail += "（秘点不足）";
            card.hint.text = detail;
        }
        ReadBagEntries();
        DrawInventoryPage(false);
        DrawInventoryPage(true);
    }

    private Sprite ProductIcon(ShopProductDefinition product)
    {
        if (product == null) return null;
        if (product.icon != null) return product.icon;
        if (product.Material != null) return product.Material.icon;
        if (product.MapItem != null)
            return product.MapItem.icon != null ? product.MapItem.icon : _art.DefaultDicePreview;
        return product.HealAmount > 0 ? _art.Health : null;
    }

    private void ReadBagEntries()
    {
        _bagEntries.Clear();
        ForgeManager forge = ForgeManager.Instance;
        if (forge != null)
        {
            var listed = new HashSet<ForgeResourceSO>();
            if (forge.allResources != null)
                foreach (ForgeResourceSO material in forge.allResources)
                    if (material != null && listed.Add(material))
                        AddHeldMaterial(material, forge.GetResourceCount(material));

            foreach (KeyValuePair<ForgeResourceSO, int> pair in forge.Inventory)
                if (pair.Key != null && !listed.Contains(pair.Key))
                    AddHeldMaterial(pair.Key, pair.Value);
        }
        foreach (KeyValuePair<ShopMapItemSO, int> pair in ShopRunState.MapItems)
        {
            ShopMapItemSO item = pair.Key;
            if (item == null || pair.Value <= 0) continue;
            _bagEntries.Add(new BagEntry { name = item.Name, detail = item.Description, count = pair.Value,
                icon = item.icon != null ? item.icon : _art.DefaultDicePreview });
        }
    }

    private void AddHeldMaterial(ForgeResourceSO material, int count)
    {
        if (count > 0)
            _bagEntries.Add(new BagEntry { name = material.resourceName, detail = material.description,
                count = count, icon = material.icon });
    }

    private void ShowInventoryDetails()
    {
        _detailPage = 0;
        OpenBagDialog();
        _modalTitle.text = "背包";
        _modalDescription.text = "选择物品查看说明。";
        DrawInventoryPage(true);
    }

    private void TurnInventoryPage(bool details, int delta)
    {
        if (details)
        {
            _detailPage += delta;
            _modalDescription.text = "选择物品查看说明。";
        }
        else _quickPage += delta;
        DrawInventoryPage(details);
    }

    private void DrawInventoryPage(bool details)
    {
        InventorySlot[] slots = details ? inventory.detailSlots : inventory.quickSlots;
        int pageCount = Mathf.Max(1, (_bagEntries.Count + slots.Length - 1) / slots.Length);
        int page = Mathf.Clamp(details ? _detailPage : _quickPage, 0, pageCount - 1);
        if (details)
        {
            _detailPage = page;
            inventory.detailPage.text = $"{page + 1} / {pageCount}";
            inventory.emptyBag.gameObject.SetActive(_bagEntries.Count == 0);
        }
        else _quickPage = page;
        (details ? inventory.detailPrevious : inventory.quickPrevious).SetAvailable(page > 0);
        (details ? inventory.detailNext : inventory.quickNext).SetAvailable(page + 1 < pageCount);
        for (int i = 0; i < slots.Length; i++)
        {
            int index = page * slots.Length + i;
            bool filled = index < _bagEntries.Count;
            InventorySlot slot = slots[i];
            BagEntry item = filled ? _bagEntries[index] : default;
            slot.button.interactable = filled;
            if (details) slot.button.gameObject.SetActive(filled);
            SetIcon(slot.icon, item.icon);
            slot.initial.text = filled && item.icon == null
                ? string.IsNullOrEmpty(item.name) ? "物" : item.name.Substring(0, 1) : "";
            slot.label.text = !filled ? "" : details ? $"{item.name}\n×{item.count}" : $"×{item.count}";
            slot.hint.text = filled ? DescribeItem(item) : "";
        }
    }
}
