#ifndef ESPALE_EDGE_GLOW_INCLUDED
#define ESPALE_EDGE_GLOW_INCLUDED

// The effect of Sprite Edge Glow. Include it after SpriteEffect.hlsl.

#define MAX_GLOW_WIDTH 8

// Alpha of a texture pixel. Everything outside the texture is empty, so sprites that touch its border glow there too.
half SampleSpriteAlpha(float2 uv)
{
    if (any(uv < 0.0) || any(uv > 1.0)) return 0;
    return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a;
}

half3 ApplySpriteEffect(half3 litColor, float2 uv)
{
    const float2 DIRECTIONS[8] =
    {
        float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1),
        float2(0.7071, 0.7071), float2(-0.7071, 0.7071), float2(0.7071, -0.7071), float2(-0.7071, -0.7071)
    };

    // Work on whole texture pixels, so the glow follows the pixel grid of pixel art.
    float2 texel = _MainTex_TexelSize.xy;
    float2 center = (floor(uv * _MainTex_TexelSize.zw) + 0.5) * texel;
    int width = clamp((int)round(_GlowWidth), 1, MAX_GLOW_WIDTH);

    // The closer the nearest empty pixel, the stronger the glow.
    half glow = 0;
    [loop] for (int ring = 1; ring <= width; ring++)
    {
        half weight = lerp(1.0, 1.0 - (ring - 1.0) / width, _GlowSoftness);
        [loop] for (int i = 0; i < 8; i++)
            glow = max(glow, (1.0 - SampleSpriteAlpha(center + DIRECTIONS[i] * ring * texel)) * weight);
    }

    return lerp(litColor, _GlowColor.rgb, saturate(glow * _GlowStrength * _GlowColor.a));
}

#endif
