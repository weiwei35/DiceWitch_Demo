using System;
using UnityEngine;

// Baked from the original ink pixels; source coordinates use a top-left origin.
[CreateAssetMenu(menuName = "UI/Star Trail Artwork")]
public sealed class StarTrailArtworkData : ScriptableObject
{
    public Texture2D atlas;
    public Vector2 sourceSize;
    public Vector2 radialCenter;
    public float ellipse = 1.48f;
    public Stroke[] strokes;

    [Serializable]
    public sealed class Stroke
    {
        public string name;
        public float radius;
        public float minimumRadius;
        public Cell[] cells;
    }

    [Serializable]
    public struct Cell
    {
        public Rect source;
        public Rect atlas;
    }
}
