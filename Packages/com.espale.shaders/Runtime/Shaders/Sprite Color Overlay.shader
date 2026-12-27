// A lit sprite that can be covered with a flat color, for damage flashes, combos and afterimages.
Shader "Espale/Sprite Color Overlay"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}

        [Header(Overlay)]
        [HDR] _OverlayColor ("Overlay Color", Color) = (1, 1, 1, 1)
        _OverlayStrength ("Overlay Strength", Range(0, 1)) = 0

        // Set by the sprite renderer.
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    half4 _OverlayColor;
    half _OverlayStrength;
    ENDHLSL

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        // 2D Renderer
        Pass
        {
            Name "Lit"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex SpriteEffectVert
            #pragma fragment SpriteEffectFrag
            #pragma target 3.0
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __

            #define ESPALE_SPRITE_LIT
            #include "Include/SpriteEffect.hlsl"

            half3 ApplySpriteEffect(half3 litColor, float2 uv)
            {
                return lerp(litColor, _OverlayColor.rgb, saturate(_OverlayStrength * _OverlayColor.a));
            }
            ENDHLSL
        }

        // Normal maps for 2D lights
        Pass
        {
            Name "Normals"
            Tags { "LightMode" = "NormalsRendering" }

            HLSLPROGRAM
            #pragma vertex SpriteNormalsVert
            #pragma fragment SpriteNormalsFrag

            #include "Include/SpriteNormals.hlsl"
            ENDHLSL
        }

        // Universal (3D) Renderer, unlit
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex SpriteEffectVert
            #pragma fragment SpriteEffectFrag
            #pragma target 3.0

            #include "Include/SpriteEffect.hlsl"

            half3 ApplySpriteEffect(half3 litColor, float2 uv)
            {
                return lerp(litColor, _OverlayColor.rgb, saturate(_OverlayStrength * _OverlayColor.a));
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
