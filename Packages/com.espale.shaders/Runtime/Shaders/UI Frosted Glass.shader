// Frosted glass for UI graphics. Shows the blurred camera picture that BackgroundBlur.cs makes once per frame.
// Add a FrostedGlass component next to the Image to keep that blur running.
Shader "Espale/UI/Frosted Glass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (shape only)", 2D) = "white" {}

        [Header(Glass)]
        _TintColor ("Tint (multiplies what is behind)", Color) = (0.8, 0.88, 1, 1)
        _TintStrength ("Tint Strength", Range(0, 1)) = 0.5
        _FogColor ("Fog Color (mixed over what is behind)", Color) = (1, 1, 1, 1)
        _Fog ("Fog Amount", Range(0, 1)) = 0.1
        _Saturation ("Background Saturation", Range(0, 2)) = 1.1

        [Header(Frost)]
        _Frost ("Frost Scatter", Range(0, 12)) = 3
        _Grain ("Grain", Range(0, 0.1)) = 0.015

        [Header(Light)]
        _SheenColor ("Sheen Color", Color) = (1, 1, 1, 1)
        _Sheen ("Sheen From Above", Range(0, 0.5)) = 0.04

        [Header(Graphic)]
        [Toggle] _UseGraphicAlpha ("Follow Graphic Alpha (for fades)", Float) = 1

        // Needed by UI masks.
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "FrostedGlass"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _ClipRect;

            // Set by BackgroundBlur.cs.
            sampler2D _EspaleBackgroundBlurTex;
            float4 _EspaleBackgroundBlurTex_TexelSize;
            float _EspaleBackgroundBlurAvailable;

            fixed4 _TintColor;
            fixed4 _FogColor;
            fixed4 _SheenColor;
            float _TintStrength;
            float _Fog;
            float _Saturation;
            float _Frost;
            float _Grain;
            float _Sheen;
            float _UseGraphicAlpha;

            float2 Hash22(float2 p)
            {
                float3 p3 = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color;
                o.screenPos = ComputeScreenPos(o.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screenPos.xy / i.screenPos.w;

                // Every pixel looks through the glass in a slightly different direction.
                float2 rnd = Hash22(floor(uv * _ScreenParams.xy));
                float2 frostUv = uv + (rnd - 0.5) * _Frost * 0.35 * _EspaleBackgroundBlurTex_TexelSize.xy;

                float3 behind = tex2D(_EspaleBackgroundBlurTex, frostUv).rgb;
                float grey = dot(behind, float3(0.299, 0.587, 0.114));
                behind = max(lerp(grey.xxx, behind, _Saturation), 0);

                float3 glass = behind * lerp(float3(1, 1, 1), _TintColor.rgb, _TintStrength);
                glass = lerp(glass, _FogColor.rgb, _Fog);

                // Without the blur (edit mode, Scene view, no FrostedGlass component) draw a see-through tinted panel.
                float hasBlur = step(0.5, _EspaleBackgroundBlurAvailable);
                float3 plain = lerp(_TintColor.rgb * 0.45, _FogColor.rgb, _Fog);
                float3 col = lerp(plain, glass, hasBlur);

                col += _SheenColor.rgb * _Sheen * smoothstep(0.25, 1.0, uv.y);
                // The grain scales with the brightness, so dark glass doesn't show speckles.
                col *= 1.0 + (rnd.x - 0.5) * _Grain * 2.0;

                float alpha = tex2D(_MainTex, i.texcoord).a;
                alpha *= lerp(1.0, i.color.a, step(0.5, _UseGraphicAlpha));
                alpha *= lerp(lerp(0.45, 0.92, _TintStrength), 1.0, hasBlur);

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                return fixed4(saturate(col), alpha);
            }
            ENDCG
        }
    }
}
