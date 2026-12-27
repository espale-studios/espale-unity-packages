// A lit sprite with a colored glow on the inside of its edges, for states like being spotted, hovered or powered up.
Shader "Espale/Sprite Edge Glow"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}

        [Header(Edge Glow)]
        [HDR] _GlowColor ("Glow Color", Color) = (1, 0.15, 0.1, 1)
        _GlowStrength ("Glow Strength", Range(0, 1)) = 1
        [IntRange] _GlowWidth ("Glow Width (texture pixels)", Range(1, 8)) = 1
        _GlowSoftness ("Glow Softness (fades towards the inside)", Range(0, 1)) = 0

        // Set by the sprite renderer.
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    half4 _GlowColor;
    half _GlowStrength;
    float _GlowWidth;
    half _GlowSoftness;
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
            #include "Include/EdgeGlow.hlsl"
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
            #include "Include/EdgeGlow.hlsl"
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
