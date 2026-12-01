using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Star Trail Artwork")]
[DisallowMultipleComponent]
public sealed class UIStarTrailArtwork : MaskableGraphic
{
    public StarTrailArtworkData artwork;
    public bool animateStrokes = true;
    [Range(0f, 0.05f)] public float scaleAmplitude = 0.018f;
    [Min(2f)] public float cycleDuration = 8f;
    [Range(0f, 3f)] public float rotationAmplitude = 0.65f;
    [Min(2f)] public float rotationDuration = 12f;
    [Min(4f)] public float strokeFadeCycle = 12f;
    [Min(0.1f)] public float strokeFadeDuration = 1.5f;

    private float _elapsed;

    public override Texture mainTexture => artwork != null && artwork.atlas != null
        ? artwork.atlas : Texture2D.whiteTexture;

    protected override void OnEnable()
    {
        _elapsed = 0f;
        base.OnEnable();
    }

    private void Update()
    {
        if (!Application.isPlaying || !animateStrokes || Time.deltaTime <= 0f)
            return;
        _elapsed += Time.deltaTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (artwork == null || artwork.atlas == null || artwork.strokes == null) return;

        Rect rect = rectTransform.rect;
        bool moving = Application.isPlaying && animateStrokes;
        // One affine transform preserves the complete original drawing and every
        // curved brush edge. No radial remapping, recycling or mesh deformation.
        float scale = moving ? 1f + scaleAmplitude
            * Mathf.Sin(_elapsed * (2f * Mathf.PI / Mathf.Max(2f, cycleDuration))) : 1f;
        float angle = moving ? rotationAmplitude * Mathf.Deg2Rad
            * Mathf.Sin(_elapsed * (2f * Mathf.PI / Mathf.Max(2f, rotationDuration))) : 0f;
        Vector2 rotation = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        for (int i = 0; i < artwork.strokes.Length; i++)
        {
            var stroke = artwork.strokes[i];
            Color ink = color;
            if (moving) ink.a *= GetStrokeOpacity(i);
            foreach (var cell in stroke.cells)
            {
                int start = vh.currentVertCount;
                AddCorner(vh, rect, cell, 0f, 0f, scale, rotation, ink);
                AddCorner(vh, rect, cell, 0f, 1f, scale, rotation, ink);
                AddCorner(vh, rect, cell, 1f, 1f, scale, rotation, ink);
                AddCorner(vh, rect, cell, 1f, 0f, scale, rotation, ink);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }

    private float GetStrokeOpacity(int index)
    {
        uint seed = (uint)(index + 1) * 747796405u;
        float interval = Mathf.Max(4f, strokeFadeCycle) * Mathf.Lerp(0.9f, 1.1f, Sample(seed));
        const float hiddenTime = 0.15f;
        float duration = Mathf.Clamp(strokeFadeDuration * Mathf.Lerp(0.9f, 1.1f, Sample(seed + 1u)),
            0.1f, (interval - hiddenTime) * 0.5f);
        // Spread every stroke across the cycle; none are skipped. Small fixed
        // timing variations keep the sequence from becoming a synchronized wave.
        float phase = Mathf.Repeat(0.23f + index * 0.61803398875f, 1f);
        float age = Mathf.Repeat(_elapsed + phase * interval, interval);
        float opacity = 1f;
        if (age < duration)
            opacity = 1f - Mathf.SmoothStep(0f, 1f, age / duration);
        else if (age < duration + hiddenTime)
            opacity = 0f;
        else if (age < 2f * duration + hiddenTime)
            opacity = Mathf.SmoothStep(0f, 1f, (age - duration - hiddenTime) / duration);

        float warmup = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / 1.5f));
        return Mathf.Lerp(1f, opacity, warmup);
    }

    private static float Sample(uint value)
    {
        // Local deterministic variation must not consume gameplay's Random state.
        unchecked
        {
            value ^= value >> 16;
            value *= 0x7feb352du;
            value ^= value >> 15;
            value *= 0x846ca68bu;
            value ^= value >> 16;
        }
        return (value & 0x00ffffffu) / 16777216f;
    }

    private void AddCorner(VertexHelper vh, Rect rect, StarTrailArtworkData.Cell cell,
        float x, float y, float scale, Vector2 rotation, Color ink)
    {
        Vector2 point = new Vector2(cell.source.x + x * cell.source.width,
            cell.source.y + y * cell.source.height);
        Vector2 offset = (point - artwork.radialCenter) * scale;
        point = artwork.radialCenter + new Vector2(
            offset.x * rotation.x - offset.y * rotation.y,
            offset.x * rotation.y + offset.y * rotation.x);

        Vector2 canvasUV = new Vector2(point.x / artwork.sourceSize.x, 1f - point.y / artwork.sourceSize.y);
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = new Vector3(rect.xMin + canvasUV.x * rect.width,
            rect.yMin + canvasUV.y * rect.height, 0f);
        vertex.uv0 = new Vector4((cell.atlas.x + x * cell.atlas.width) / artwork.atlas.width,
            1f - (cell.atlas.y + y * cell.atlas.height) / artwork.atlas.height,
            canvasUV.x, canvasUV.y);
        vertex.color = ink;
        vh.AddVert(vertex);
    }
}
