using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plain C# runtime dice data. Replaces ScriptableObject.CreateInstance&lt;DiceDataSO&gt;()
/// to avoid native-object memory leaks. Use RuntimeDiceData.FromSO() to convert static SO assets.
/// </summary>
public class RuntimeDiceData
{
    public string diceName = "基础攻击骰";
    public Color bodyColor = Color.white;
    public DiceFaceData[] faces = new DiceFaceData[6];
    public List<DiceAbilitySO> abilities = new List<DiceAbilitySO>();
    public DiceSpellSO spell;
    public Dice2DVisualProfileSO visualProfile;

    public static RuntimeDiceData FromSO(DiceDataSO so)
    {
        if (so == null) return null;
        return new RuntimeDiceData
        {
            diceName = so.diceName,
            bodyColor = so.bodyColor,
            faces = CloneFaces(so.faces),
            abilities = so.abilities != null ? new List<DiceAbilitySO>(so.abilities) : new List<DiceAbilitySO>()
        };
    }

    public static DiceFaceData[] CloneFaces(DiceFaceData[] source)
    {
        DiceFaceData[] result = new DiceFaceData[6];
        for (int i = 0; i < result.Length; i++)
        {
            DiceFaceData face = source != null && i < source.Length ? source[i] : null;
            result[i] = face == null ? new DiceFaceData() : new DiceFaceData
            {
                value = face.value,
                icon = face.icon,
                color = face.color,
                effectDescription = face.effectDescription,
                bonusValue = face.bonusValue
            };
        }
        return result;
    }
}
