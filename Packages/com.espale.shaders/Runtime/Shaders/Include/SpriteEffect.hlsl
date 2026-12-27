#ifndef ESPALE_SPRITE_EFFECT_INCLUDED
#define ESPALE_SPRITE_EFFECT_INCLUDED

// Shared code of the lit sprite effects: draws a sprite like URP's Sprite-Lit-Default, then lets the shader change the
// lit color. The shader has to define this function:
//   half3 ApplySpriteEffect(half3 litColor, float2 uv);
// Define ESPALE_SPRITE_LIT to receive 2D lights. Without it the sprite is unlit.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// The 2D light includes are only checked against URP 14 to 16. Newer versions draw the sprite unlit.
#if defined(ESPALE_SPRITE_LIT) && UNITY_VERSION >= 60000000
    #undef ESPALE_SPRITE_LIT
#endif

struct SpriteAttributes
{
    float3 positionOS : POSITION;
    float4 color : COLOR;
    float2 uv : TEXCOORD0;
};

struct SpriteVaryings
{
    float4 positionCS : SV_POSITION;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    float2 lightingUV : TEXCOORD1;
};

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
float4 _MainTex_ST;
float4 _MainTex_TexelSize;
float4 _Color;
half4 _RendererColor;

#if defined(ESPALE_SPRITE_LIT)
    #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

    TEXTURE2D(_MaskTex);
    SAMPLER(sampler_MaskTex);

    #if USE_SHAPE_LIGHT_TYPE_0
    SHAPE_LIGHT(0)
    #endif
    #if USE_SHAPE_LIGHT_TYPE_1
    SHAPE_LIGHT(1)
    #endif
    #if USE_SHAPE_LIGHT_TYPE_2
    SHAPE_LIGHT(2)
    #endif
    #if USE_SHAPE_LIGHT_TYPE_3
    SHAPE_LIGHT(3)
    #endif

    #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
#endif

SpriteVaryings SpriteEffectVert(SpriteAttributes input)
{
    SpriteVaryings output;
    output.positionCS = TransformObjectToHClip(input.positionOS);
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    output.lightingUV = ComputeScreenPos(output.positionCS / output.positionCS.w).xy;
    output.color = input.color * _Color * _RendererColor;
    return output;
}

half3 ApplySpriteEffect(half3 litColor, float2 uv);

half4 SpriteEffectFrag(SpriteVaryings input) : SV_Target
{
    half4 color = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

    #if defined(ESPALE_SPRITE_LIT)
    half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);
    SurfaceData2D surfaceData;
    InputData2D inputData;
    InitializeSurfaceData(color.rgb, color.a, mask, surfaceData);
    InitializeInputData(input.uv, input.lightingUV, inputData);
    color = CombinedShapeLightShared(surfaceData, inputData);
    #endif

    // After the lighting, so the effect also shows in the dark.
    color.rgb = ApplySpriteEffect(color.rgb, input.uv);
    return color;
}

#endif
