using UnityEngine;

internal static class MeditationStarPoints
{
    // Alpha-weighted centers and colors sampled from 5星星.png, measured from bottom left.
    internal static readonly UIStarFieldTwinkle.Star[] ArtworkPoints =
    {
        MakeStar(0.882186f, 0.980613f, 6.08f, 144, 113, 154),
        MakeStar(0.26532f, 0.972423f, 6.58f, 140, 102, 154),
        MakeStar(0.683696f, 0.964399f, 4.03f, 176, 144, 140),
        MakeStar(0.79175f, 0.951897f, 7.65f, 172, 118, 154),
        MakeStar(0.841793f, 0.947635f, 8.46f, 147, 122, 167),
        MakeStar(0.628083f, 0.94133f, 4.44f, 128, 117, 171),
        MakeStar(0.156382f, 0.928697f, 6.56f, 158, 144, 189),
        MakeStar(0.729359f, 0.923511f, 4.58f, 172, 130, 135),
        MakeStar(0.914381f, 0.901478f, 6.46f, 163, 106, 158),
        MakeStar(0.262941f, 0.868855f, 4.51f, 170, 133, 132),
        MakeStar(0.884409f, 0.833755f, 4.11f, 157, 120, 126),
        MakeStar(0.117286f, 0.833302f, 5.86f, 150, 112, 146),
        MakeStar(0.687681f, 0.813555f, 7.98f, 159, 140, 177),
        MakeStar(0.059962f, 0.811192f, 5.86f, 164, 119, 134),
        MakeStar(0.835696f, 0.784576f, 7.78f, 120, 102, 149),
        MakeStar(0.635477f, 0.782138f, 4.69f, 151, 125, 158),
        MakeStar(0.095944f, 0.763356f, 6.48f, 143, 118, 165),
        MakeStar(0.257731f, 0.748185f, 3.83f, 157, 117, 136),
        MakeStar(0.800674f, 0.718863f, 7.38f, 165, 120, 171),
        MakeStar(0.060488f, 0.718525f, 4.82f, 170, 118, 170),
        MakeStar(0.629505f, 0.702729f, 4.75f, 163, 109, 130),
        MakeStar(0.66185f, 0.651315f, 5.05f, 126, 102, 150),
        MakeStar(0.020741f, 0.647265f, 6.46f, 138, 114, 154),
        MakeStar(0.602332f, 0.645953f, 4.11f, 148, 129, 174),
        MakeStar(0.626089f, 0.556371f, 5.61f, 137, 120, 166),
        MakeStar(0.702813f, 0.553444f, 4.72f, 163, 115, 165),
        MakeStar(0.52783f, 0.45545f, 5.38f, 164, 131, 141),
        MakeStar(0.57704f, 0.442915f, 3.91f, 157, 130, 168),
        MakeStar(0.028323f, 0.392416f, 5.75f, 174, 127, 139),
        MakeStar(0.556832f, 0.380924f, 5.92f, 162, 120, 124),
        MakeStar(0.551388f, 0.309253f, 7.25f, 154, 113, 149),
        MakeStar(0.39645f, 0.305899f, 5.05f, 165, 113, 159),
        MakeStar(0.822163f, 0.266849f, 4.98f, 128, 133, 179),
        MakeStar(0.130889f, 0.253153f, 4.85f, 113, 126, 161),
        MakeStar(0.880756f, 0.243283f, 6.1f, 167, 132, 145),
        MakeStar(0.467697f, 0.225479f, 6.13f, 131, 112, 157),
        MakeStar(0.422063f, 0.214104f, 5.7f, 132, 129, 165),
        MakeStar(0.330682f, 0.200589f, 7.05f, 151, 121, 162),
        MakeStar(0.193987f, 0.185811f, 4.3f, 166, 114, 116),
        MakeStar(0.834528f, 0.172666f, 5.84f, 128, 120, 168),
        MakeStar(0.544591f, 0.167579f, 5.92f, 176, 114, 122),
        MakeStar(0.264229f, 0.163091f, 6.05f, 129, 130, 164),
        MakeStar(0.480025f, 0.133407f, 5.44f, 167, 127, 165),
        MakeStar(0.130551f, 0.123981f, 5.61f, 105, 142, 160),
        MakeStar(0.300922f, 0.091782f, 6.05f, 181, 121, 164),
        MakeStar(0.188831f, 0.074816f, 4.03f, 160, 126, 153),
        MakeStar(0.47889f, 0.065877f, 4.58f, 166, 134, 176),
        MakeStar(0.85836f, 0.055282f, 5.14f, 172, 117, 166),
    };

    private static UIStarFieldTwinkle.Star MakeStar(float u, float v, float sourceRadius, byte r, byte g, byte b)
    {
        return new UIStarFieldTwinkle.Star
        {
            uv = new Vector2(u, v),
            radius = sourceRadius * (1920f / 2660f) * 3.1f,
            tint = Color.Lerp(new Color32(r, g, b, 255), Color.white, 0.58f)
        };
    }
}
