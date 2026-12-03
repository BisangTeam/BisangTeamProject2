// 장기·의료 도구 이미지의 실루엣 바깥에 한 픽셀짜리 선을 그린다.
// UI는 화면 크기로 그린 뒤 480x270 저해상도 텍스처로 점 샘플링해 줄인다(LowResCameraOutput). 화면 픽셀 1개 두께의 선은
// 이때 네 칸에 한 칸만 살아남아 점선이 되므로, 선을 저해상도 격자(_LowResPixelGrid) 한 칸 단위로 계산해 칸 전체를 같은 색으로 칠한다.
// 칸 하나가 그림에 얼마나 덮이는지는 칸을 3x3으로 나눠 평균 내서 구한다. 밉맵 없는 큰 원본 텍스처를 작게 그려도 가장자리가 흔들리지 않는다.
// 메시는 HoverOutlineMesh가 바깥으로 넓혀 주고, 원래 스프라이트 UV 범위는 TEXCOORD1(최소)과 TEXCOORD2(최대)에 담겨 온다.
Shader "Hyunwoo/UI/HoverOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Thickness ("Line Thickness (low-res px)", Range(1, 2)) = 1
        _Threshold ("Silhouette Threshold", Range(0.05, 0.95)) = 0.5

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 uvMin    : TEXCOORD1;
                float2 uvMax    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 uv            : TEXCOORD0;
                float4 uvRect        : TEXCOORD1;
                float4 worldPosition : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Thickness;
            float _Threshold;
            float4 _ClipRect;
            float _LowResPixelGrid; // LowResCameraOutput가 넣는다. 없으면 0이고 1로 본다.

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.uvRect = float4(v.uvMin, v.uvMax);
                o.color = v.color * _Color;
                return o;
            }

            // 격자 한 칸이 스프라이트에 얼마나 덮이는지(0~1). 스프라이트 범위 밖은 비어 있다고 본다.
            float Coverage(float2 uv, float2 cellX, float2 cellY, float4 rect)
            {
                float sum = 0;
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    [unroll] for (int j = -1; j <= 1; j++)
                    {
                        float2 p = uv + cellX * (i / 3.0) + cellY * (j / 3.0);
                        float inside = step(rect.x, p.x) * step(p.x, rect.z) * step(rect.y, p.y) * step(p.y, rect.w);
                        sum += tex2Dlod(_MainTex, float4(p, 0, 0)).a * inside;
                    }
                }
                return sum / 9.0;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float grid = max(1.0, _LowResPixelGrid);
                float2 dx = ddx(IN.uv);
                float2 dy = ddy(IN.uv);

                // 이 화면 픽셀이 속한 격자 칸의 가운데로 옮겨서 칸 안의 모든 픽셀이 같은 답을 내게 한다.
                float2 cellCenter = (floor(IN.vertex.xy / grid) + 0.5) * grid;
                float2 shift = cellCenter - IN.vertex.xy;
                float2 uv = IN.uv + dx * shift.x + dy * shift.y;
                float2 cellX = dx * grid;
                float2 cellY = dy * grid;

                float own = Coverage(uv, cellX, cellY, IN.uvRect);
                if (own >= _Threshold) discard;

                // 두께 1이면 둘레 8칸, 2이면 반지름 2 안의 칸을 본다.
                float reach = _Thickness * _Thickness + 1.0;
                float nearby = 0;
                [unroll] for (int i = -2; i <= 2; i++)
                {
                    [unroll] for (int j = -2; j <= 2; j++)
                    {
                        float d = i * i + j * j;
                        if (d == 0 || d > reach) continue;
                        nearby = max(nearby, Coverage(uv + cellX * i + cellY * j, cellX, cellY, IN.uvRect));
                    }
                }
                if (nearby < _Threshold) discard;

                half4 color = IN.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
