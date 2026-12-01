using UnityEngine;

/// <summary>
/// 一种骰子的纯 2D 表现配置。数组索引表示物理面索引，不表示该面的数值。
/// 因此 1/1/2/2/3/3 等非标准骰子也能正确显示六个不同的物理面。
/// </summary>
[CreateAssetMenu(fileName = "NewDice2DVisualProfile", menuName = "Game/Dice 2D Visual Profile")]
public sealed class Dice2DVisualProfileSO : ScriptableObject
{
    [Tooltip("严格按六个物理面索引 0~5 配置，而不是按点数 1~6 配置。")]
    public Sprite[] physicalFaceSprites = new Sprite[6];

    [Tooltip("绑定到 UnityEngine.UI.Image.m_Sprite 的循环翻滚动画。")]
    public AnimationClip rollAnimation;

    [Tooltip("原始图片相对布局点击框的统一缩放。不同帧仍保留各自原始宽高。")]
    [Min(0.01f)] public float visualScale = 0.68f;

    public Sprite GetFaceSprite(int faceIndex)
    {
        return physicalFaceSprites != null
            && faceIndex >= 0
            && faceIndex < physicalFaceSprites.Length
            ? physicalFaceSprites[faceIndex]
            : null;
    }
}
