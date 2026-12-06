Shader "JUN/UI/Capture TV Snow"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        [HideInInspector] _SnowFrame ("Noise frame", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _SnowFrame;
            CBUFFER_END
            float _LowResPixelGrid;

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float Noise(float2 cell, float frame)
            {
                float3 p = frac(float3(cell, frame) * float3(.1031, .1030, .0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_SnowFrame < 0) return half4(0, 0, 0, input.color.a);
                float frame = floor(_SnowFrame);
                float2 pixel = floor(input.positionCS.xy / max(1.0, _LowResPixelGrid));
                float grain = Noise(pixel, frame);
                float streak = Noise(float2(floor(pixel.x / 3.0), pixel.y), frame + 19.0);
                float row = Noise(float2(0, pixel.y), frame);
                float band = abs(frac(input.uv.y - frame / 73.0 + .5) - .5);
                float luma = saturate(.39 + .51 * (grain - .5) + .55 * (streak - .5) + .20 * (row - .5));
                luma *= lerp(.42, 1.0, smoothstep(.004, .024, band));
                #ifndef UNITY_COLORSPACE_GAMMA
                    luma = SRGBToLinear(luma);
                #endif
                return half4(luma.xxx, input.color.a);
            }
            ENDHLSL
        }
    }
}

