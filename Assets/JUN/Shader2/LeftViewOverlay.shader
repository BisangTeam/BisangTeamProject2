Shader "JUN/UI/Left View CRT Overlay"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _MainTex ("Grain", 2D) = "white" {}
        [NoScaleOffset] _ScanlineTex ("Horizontal Scanlines", 2D) = "white" {}
        _DistortionStrength ("Frame Curvature", Range(0, 1)) = 0.043
        _DistortionSmoothing ("Frame Softness", Range(0, 0.1)) = 0.0022
        _ScanlineStrength ("Scanline Strength", Range(0, 1)) = 0.135
        _Brightness ("Grain Brightness", Range(0.5, 1.5)) = 1.025
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend DstColor Zero
        ColorMask RGB

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ScanlineTex);
            SAMPLER(sampler_ScanlineTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float _DistortionStrength;
                float _DistortionSmoothing;
                float _ScanlineStrength;
                float _Brightness;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv - 0.5;
                float2 uv = centered * (1 + _DistortionStrength * dot(centered, centered)) + 0.5;
                float2 edge = min(uv, 1 - uv);
                float frame = smoothstep(0, max(_DistortionSmoothing, 0.00001), min(edge.x, edge.y));
                half grain = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).r;
                // The pack's horizontal mask varies only along Y.
                float lineY = uv.y * _MainTex_TexelSize.w * 0.5;
                half stripe = SAMPLE_TEXTURE2D(_ScanlineTex, sampler_ScanlineTex, float2(0.5, lineY)).r;
                half transmission = frame * saturate(grain * _Brightness) * lerp(1, stripe, _ScanlineStrength);
                return half4(transmission.xxx, 1);
            }
            ENDHLSL
        }
    }
}
