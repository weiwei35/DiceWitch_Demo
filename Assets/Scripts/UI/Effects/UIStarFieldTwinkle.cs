using UnityEngine;
using UnityEngine.UI;

/// <summary>在星图原有星点上绘制独立、柔边的光晕。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UIStarFieldTwinkle : MaskableGraphic
{
    [System.Serializable]
    public struct Star
    {
        public Vector2 uv;
        public float radius;
        public Color tint;
    }

    public Star[] stars;
    private static Texture2D _glowTexture;
    private float _elapsed;

    public override Texture mainTexture => GetGlowTexture();

    protected override void OnEnable()
    {
        _elapsed = 0f;
        base.OnEnable();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        _elapsed += Time.unscaledDeltaTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        if (stars == null) return;

        Rect bounds = rectTransform.rect;
        for (int i = 0; i < stars.Length; i++)
        {
            Star star = stars[i];
            Vector2 center = bounds.min + Vector2.Scale(bounds.size, star.uv);
            float period = 2.6f + Mathf.Repeat(i * 0.75487767f, 1f) * 3.8f;
            float phase = Mathf.Repeat(_elapsed / period + i * 0.618034f, 1f);
            float pulse = Mathf.Pow(Mathf.Sin(Mathf.PI * phase), 4f);
            Color tint = star.tint * color;
            tint.a *= Mathf.Lerp(0.065f, 0.40f, pulse);
            float radius = star.radius * Mathf.Lerp(0.85f, 1.08f, pulse);
            AddGlow(vertices, center, radius, tint);
        }
    }

    private static void AddGlow(VertexHelper vertices, Vector2 center, float radius, Color32 tint)
    {
        int first = vertices.currentVertCount;
        vertices.AddVert(center + new Vector2(-radius, -radius), tint, Vector2.zero);
        vertices.AddVert(center + new Vector2(-radius, radius), tint, Vector2.up);
        vertices.AddVert(center + new Vector2(radius, radius), tint, Vector2.one);
        vertices.AddVert(center + new Vector2(radius, -radius), tint, Vector2.right);
        vertices.AddTriangle(first, first + 1, first + 2);
        vertices.AddTriangle(first + 2, first + 3, first);
    }

    private static Texture2D GetGlowTexture()
    {
        if (_glowTexture != null) return _glowTexture;
        const int size = 32;
        _glowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Meditation Star Soft Glow",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 uv = new Vector2(x, y) / (size - 1f) * 2f - Vector2.one;
            float radius = uv.magnitude;
            float alpha = Mathf.Exp(-6f * radius * radius) * (1f - Mathf.SmoothStep(0f, 1f, radius));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
        }
        _glowTexture.SetPixels32(pixels);
        _glowTexture.Apply(false, true);
        return _glowTexture;
    }
}
