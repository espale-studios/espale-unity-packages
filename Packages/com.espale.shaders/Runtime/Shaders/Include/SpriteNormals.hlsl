#ifndef ESPALE_SPRITE_NORMALS_INCLUDED
#define ESPALE_SPRITE_NORMALS_INCLUDED

// Draws a sprite's normal map for 2D lights, the same way as URP's Sprite-Lit-Default.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl"

struct SpriteNormalsAttributes
{
    float3 positionOS : POSITION;
    float4 color : COLOR;
    float2 uv : TEXCOORD0;
    float4 tangent : TANGENT;
};

struct SpriteNormalsVaryings
{
    float4 positionCS : SV_POSITION;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    half3 tangentWS : TEXCOORD2;
    half3 bitangentWS : TEXCOORD3;
};

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
TEXTURE2D(_NormalMap);
SAMPLER(sampler_NormalMap);
float4 _MainTex_ST;

SpriteNormalsVaryings SpriteNormalsVert(SpriteNormalsAttributes input)
{
    SpriteNormalsVaryings output;
    output.positionCS = TransformObjectToHClip(input.positionOS);
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    output.color = input.color;
    output.normalWS = -GetViewForwardDir();
    output.tangentWS = TransformObjectToWorldDir(input.tangent.xyz);
    output.bitangentWS = cross(output.normalWS, output.tangentWS) * input.tangent.w;
    return output;
}

half4 SpriteNormalsFrag(SpriteNormalsVaryings input) : SV_Target
{
    half4 color = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
    half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
    return NormalsRenderingShared(color, normalTS, input.tangentWS, input.bitangentWS, input.normalWS);
}

#endif
