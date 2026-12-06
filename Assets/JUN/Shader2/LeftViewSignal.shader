Shader "JUN/UI/Left View Signal"
{
    Properties
    {
        [PerRendererData] _MainTex ("View", 2D) = "white" {}
        _PreviousField ("Previous field", 2D) = "black" {}
        _TrackingRamp ("VHS tracking ramp", 2D) = "gray" {}
        [HideInInspector] _Signal ("Signal state", Vector) = (-1,0,0,-1)
        [HideInInspector] _CaptureRect ("Capture viewport", Vector) = (0,0,1,1)
        [HideInInspector] _CapturePhase ("Face animation progress", Float) = 0
        [HideInInspector] _StencilComp ("Stencil comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil write mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil read mask", Float) = 255
        [HideInInspector] _ColorMask ("Color mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex, _PreviousField, _TrackingRamp;
            float4 _MainTex_TexelSize, _Signal, _ClipRect;
            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float2 local : TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                o.local = v.position.xy;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                float2 uv = i.uv;
                float row = floor(uv.y * _MainTex_TexelSize.w);
                half gain = 1;
                if (_Signal.x >= 0)
                {
                    float distance = abs(uv.y - lerp(-.08, 1.08, _Signal.x));
                    float band = saturate(1 - distance * 16);
                    float ramp = tex2D(_TrackingRamp, float2(frac(uv.y * 2 + _Signal.x), .5)).r;
                    uv.x += band * (2 + 3 * ramp) * _MainTex_TexelSize.x;
                    gain -= .32 * band;
                }
                if (_Signal.y > 0)
                {
                    float jitter = frac(frac(row * .1031 + _Signal.z * .137) * (row + 33.33));
                    uv.x += (jitter - .5) * 3 * _Signal.y * _MainTex_TexelSize.x;
                }
                uv = saturate(uv);
                half4 col;
                if (_Signal.w >= 0 && fmod(row + _Signal.w, 2) >= 1)
                    col = tex2D(_PreviousField, uv);
                else
                    col = tex2D(_MainTex, uv);
                col *= i.color;
                col.rgb *= gain;
                #ifdef UNITY_UI_CLIP_RECT
                    col.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }

        Pass
        {
            Name "CaptureTracking"
            Tags { "LightMode"="JunCaptureTracking" }
            Cull Off ZWrite Off ZTest Always
            Blend Off
            ColorMask RGBA
            Stencil { Ref 0 Comp Always Pass Keep }
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Capture
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _CaptureRect;
            float _CapturePhase;

            half4 Capture(v2f_img i) : SV_Target
            {
                float2 size = _CaptureRect.zw - _CaptureRect.xy;
                float2 p = (i.uv - _CaptureRect.xy) / size;
                if (any(p < 0) || any(p >= 1)) return tex2D(_MainTex, i.uv);

                float t = saturate(_CapturePhase);
                float pull = smoothstep(.045, .38, t);
                float strength = lerp(.25, 1, pull);
                float y = p.y;
                // One downward tracking slip: the mouth and eye lines travel in opposite directions.
                float center = lerp(.58, .26, smoothstep(.10, .88, t));
                float mouth = 1 - smoothstep(.075, .145, abs(y - center));
                float brow = 1 - smoothstep(.055, .125, abs(y - center - .29));
                float row = floor(i.uv.y * abs(_MainTex_TexelSize.w) * .5);
                float field = frac(row * .5) * 2;
                float skew = sin(y * 13 - 3.5 * t) * .067;
                p.x = .5 + (p.x - .5) * lerp(1, .81, pull);
                p.x += strength * (.33 * mouth - .235 * brow + skew + (field - .5) * .036);
                p.y += strength * (.067 * mouth - .037 * brow);

                float2 halfPixel = .5 * abs(_MainTex_TexelSize.xy);
                float2 uv = clamp(_CaptureRect.xy + p * size, _CaptureRect.xy + halfPixel, _CaptureRect.zw - halfPixel);
                half4 color = tex2D(_MainTex, uv);
                if (any(p < 0) || any(p > 1)) return half4(0, 0, 0, 1);

                float glint = 1 - smoothstep(.08, .38, length((p - float2(.43,.70)) * float2(1.1,1.7)));
                float gain = lerp(.41 + .37 * glint, .24 + .23 * mouth + .08 * brow, pull);
                gain *= lerp(1, .72, field * strength) * (1 - .986 * smoothstep(.56, .985, t));
                color.rgb = max(0, color.rgb - .012 * strength) * gain;
                return color;
            }
            ENDCG
        }
    }
}
