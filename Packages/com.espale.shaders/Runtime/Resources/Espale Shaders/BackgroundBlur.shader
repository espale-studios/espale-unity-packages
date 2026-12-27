// Blurs the camera's picture for the Espale/UI/Frosted Glass shader. Used by BackgroundBlur.cs.
// Pass 0 shrinks and blurs, pass 1 grows and blurs (dual Kawase blur).
Shader "Hidden/Espale/Background Blur"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        // xy = half a pixel of the target, times the spread.
        float4 _EspaleBackgroundBlurOffset;

        half3 Tap(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
        }

        half4 DownsampleFrag(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            float2 h = _EspaleBackgroundBlurOffset.xy;

            half3 sum = Tap(uv) * 4.0;
            sum += Tap(uv - h);
            sum += Tap(uv + h);
            sum += Tap(uv + float2(h.x, -h.y));
            sum += Tap(uv - float2(h.x, -h.y));
            return half4(sum / 8.0, 1.0);
        }

        half4 UpsampleFrag(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            float2 h = _EspaleBackgroundBlurOffset.xy;

            half3 sum = Tap(uv + float2(-h.x * 2.0, 0.0));
            sum += Tap(uv + float2(-h.x, h.y)) * 2.0;
            sum += Tap(uv + float2(0.0, h.y * 2.0));
            sum += Tap(uv + float2(h.x, h.y)) * 2.0;
            sum += Tap(uv + float2(h.x * 2.0, 0.0));
            sum += Tap(uv + float2(h.x, -h.y)) * 2.0;
            sum += Tap(uv + float2(0.0, -h.y * 2.0));
            sum += Tap(uv + float2(-h.x, -h.y)) * 2.0;
            return half4(sum / 12.0, 1.0);
        }
        ENDHLSL

        Pass
        {
            Name "Downsample"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DownsampleFrag
            ENDHLSL
        }

        Pass
        {
            Name "Upsample"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment UpsampleFrag
            ENDHLSL
        }
    }

    Fallback Off
}
