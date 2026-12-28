// Screen-space outlines, drawn by SelectionOutline.cs. Outlined objects keep their own materials.
//   Pass 0 (Mask):    each outline's silhouette into an R8 mask, as its index + 1. No depth test, so outlines show
//                     through walls.
//   Pass 1 (Outline): a full-screen pass that draws a line around each silhouette, in its own color.
Shader "Hidden/Espale/Selection Outline"
{
    Properties
    {
        // Sprite renderers put their own texture here. Meshes keep the white default and are drawn whole.
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Mask"
            ColorMask R

            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment MaskFrag

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _EspaleOutlineMaskValue; // (index + 1) / 255

            struct MaskAttributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct MaskVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            MaskVaryings MaskVert(MaskAttributes input)
            {
                MaskVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 MaskFrag(MaskVaryings input) : SV_Target
            {
                // Follow the picture of a sprite, not its mesh.
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a - 0.5);
                return _EspaleOutlineMaskValue;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag

            #define MAX_OUTLINES 64 // Keep in sync with SelectionOutline.MAX_OUTLINES.
            #define MAX_RADIUS 8
            #define DASH_GAP 0.7 // Length of the gaps, compared to the dashes.

            // Same size as the color target, so pixel coordinates line up without flipping anything.
            TEXTURE2D(_EspaleOutlineMask);
            float4 _EspaleOutlineMaskSize; // width, height
            float4 _EspaleOutlineColors64[MAX_OUTLINES];
            float _EspaleOutlineDashed64[MAX_OUTLINES]; // 1 for a dashed line
            float _EspaleOutlineDashLength; // in pixels at 1080p
            float _EspaleOutlinePixelScale; // height of the color target / 1080
            float _EspaleOutlineWidth; // in pixels of the color target

            struct OutlineVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            OutlineVaryings OutlineVert(uint vertexID : SV_VertexID)
            {
                OutlineVaryings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                return output;
            }

            float SampleMask(int2 pixel)
            {
                if (any(pixel < 0) || any(pixel >= int2(_EspaleOutlineMaskSize.xy))) return 0;
                return LOAD_TEXTURE2D(_EspaleOutlineMask, pixel).r;
            }

            // How much of a pixel the dashes of a line cover. Also evens out the steps in `dist`, the distance to the silhouette.
            half GetDashes(int2 pixel, float value, inout float dist)
            {
                // How much of a circle around the pixel the silhouette fills, and on which side.
                int radius = min((int)ceil(_EspaleOutlineWidth), MAX_RADIUS) + 3;
                float2 side = 0;
                float filled = 0;
                float total = 0;
                [loop] for (int y = -radius; y <= radius; y++)
                {
                    [loop] for (int x = -radius; x <= radius; x++)
                    {
                        if (x * x + y * y > radius * radius) continue;
                        total++;
                        if (abs(SampleMask(pixel + int2(x, y)) - value) > 0.5 / 255.0) continue;
                        filled++;
                        side += float2(x, y);
                    }
                }

                // The distance at which a straight edge fills that much, which has no steps. Corners stay close to `dist`.
                float empty = 1 - 2 * filled / total;
                float smoothDist = empty * (0.773 + 0.138 * empty * empty) * radius + 0.5;
                dist = clamp(smoothDist, dist - 0.7, dist + 0.7);

                // Measured along the screen axis that is closest to the line, so the dashes of a straight line are all alike.
                float along = (abs(side.x) > abs(side.y) ? pixel.y : pixel.x) + 0.5;
                float dash = max(2.0, _EspaleOutlineDashLength * _EspaleOutlinePixelScale);
                float period = dash * (1 + DASH_GAP);
                float toCenter = abs(frac(along / period) - 0.5) * period;
                return saturate(dash * 0.5 - toCenter + 0.5); // Soft ends, one pixel wide.
            }

            half4 OutlineFrag(OutlineVaryings input) : SV_Target
            {
                const float HALF_STEP = 0.5 / 255.0;
                int2 pixel = int2(input.positionCS.xy);

                // Inside a silhouette the object keeps its own colors, except next to a smaller one drawn over it (a higher
                // value), so touching objects stay apart.
                float own = SampleMask(pixel);

                int radius = min((int)ceil(_EspaleOutlineWidth), MAX_RADIUS);
                float maxDistSq = (_EspaleOutlineWidth + 0.5) * (_EspaleOutlineWidth + 0.5);

                // Closest silhouette pixel within the outline's width, and whose it is.
                float bestDistSq = 1e5;
                float bestValue = 0;
                [loop] for (int y = -radius; y <= radius; y++)
                {
                    [loop] for (int x = -radius; x <= radius; x++)
                    {
                        float distSq = x * x + y * y;
                        if (distSq >= bestDistSq || distSq >= maxDistSq) continue;

                        float value = SampleMask(pixel + int2(x, y));
                        if (value > own + HALF_STEP)
                        {
                            bestDistSq = distSq;
                            bestValue = value;
                        }
                    }
                }

                if (bestDistSq > 1e4) discard;

                int index = clamp((int)round(bestValue * 255.0) - 1, 0, MAX_OUTLINES - 1);
                half4 color = _EspaleOutlineColors64[index];

                float dist = sqrt(bestDistSq);
                if (_EspaleOutlineDashed64[index] > 0.5) color.a *= GetDashes(pixel, bestValue, dist);

                // Soft outer edge, one pixel wide.
                color.a *= saturate(_EspaleOutlineWidth + 0.5 - dist);
                return color;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
