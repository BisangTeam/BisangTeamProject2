Shader "JUN/UI/Left View Signal"
{
    Properties
    {
        [PerRendererData] _MainTex ("View", 2D) = "white" {}
        _PreviousField ("Previous field", 2D) = "black" {}
        _TrackingRamp ("VHS tracking ramp", 2D) = "gray" {}
        [HideInInspector] _Signal ("Signal state", Vector) = (-1,0,0,-1)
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
    }
}
