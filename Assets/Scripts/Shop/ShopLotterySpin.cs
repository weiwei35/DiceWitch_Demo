using System;
using System.Collections.Generic;
using UnityEngine;

public enum ShopReelKind { Empty, ManaDust, Heal, Material, Bomb }

public readonly struct ShopReelSymbol
{
    public ShopReelKind Kind { get; }
    public int Amount { get; }
    public ForgeResourceSO Material { get; }

    public ShopReelSymbol(ShopReelKind kind, int amount = 0, ForgeResourceSO material = null)
    {
        Kind = kind;
        Amount = amount;
        Material = material;
    }
}

/// <summary>拉动把手时确定的中线结果。显示、收手与结算均使用同一次抽取。</summary>
public sealed class ShopLotterySpin
{
    public const int ReelCount = 6;
    public int Stage { get; }
    public bool Failed { get; }
    public IReadOnlyList<ShopReelSymbol> Symbols { get; }
    internal ShopLotteryReward Reward { get; }

    internal ShopLotterySpin(int stage, ShopLotteryReward reward)
    {
        Stage = stage;
        Reward = reward;
        Failed = reward == null;

        var line = new ShopReelSymbol[ReelCount];
        if (Failed)
        {
            line[0] = new ShopReelSymbol(ShopReelKind.Bomb);
        }
        else
        {
            int index = 0;
            if (reward.ManaDust > 0)
                line[index++] = new ShopReelSymbol(ShopReelKind.ManaDust, reward.ManaDust);
            if (reward.HealAmount > 0)
                line[index++] = new ShopReelSymbol(ShopReelKind.Heal, reward.HealAmount);
            foreach (ShopMaterialReward item in reward.Materials)
                line[index++] = new ShopReelSymbol(ShopReelKind.Material, item.Count, item.Resource);
        }

        for (int i = line.Length - 1; i > 0; i--)
        {
            int other = UnityEngine.Random.Range(0, i + 1);
            ShopReelSymbol swap = line[i];
            line[i] = line[other];
            line[other] = swap;
        }
        Symbols = Array.AsReadOnly(line);
    }
}
