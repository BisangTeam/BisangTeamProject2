using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.BloodPack
{
    // HoverOutline 셰이더가 실루엣 바깥에 선을 그릴 자리를 만든다.
    // 이미지 사각형을 화면 몇 픽셀만큼 넓히고, UV도 같은 비율로 늘린 뒤 원래 UV 범위를 TEXCOORD1·2에 넣어 준다.
    [RequireComponent(typeof(Graphic))]
    public sealed class HoverOutlineMesh : BaseMeshEffect
    {
        [Tooltip("사각형을 바깥으로 넓히는 정도(저해상도 화면 픽셀). 선 두께보다 넉넉하면 된다")]
        [SerializeField, Min(1f)] private float paddingPixels = 3f;

        private static readonly List<UIVertex> Stream = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            Stream.Clear();
            vh.GetUIVertexStream(Stream);
            Vector2 pMin = new(float.MaxValue, float.MaxValue), pMax = new(float.MinValue, float.MinValue);
            Vector2 uMin = pMin, uMax = pMax;
            foreach (UIVertex v in Stream)
            {
                pMin = Vector2.Min(pMin, v.position);
                pMax = Vector2.Max(pMax, v.position);
                uMin = Vector2.Min(uMin, v.uv0);
                uMax = Vector2.Max(uMax, v.uv0);
            }

            Vector2 size = pMax - pMin;
            if (size.x <= 0f || size.y <= 0f) return;
            float pad = Padding();
            Vector2 uvPad = new((uMax.x - uMin.x) / size.x * pad, (uMax.y - uMin.y) / size.y * pad);
            Color32 color = Stream[0].color;

            vh.Clear();
            Vector4 rectMin = new(uMin.x, uMin.y, 0f, 0f);
            Vector4 rectMax = new(uMax.x, uMax.y, 0f, 0f);
            Add(vh, new Vector2(pMin.x - pad, pMin.y - pad), new Vector2(uMin.x - uvPad.x, uMin.y - uvPad.y), color, rectMin, rectMax);
            Add(vh, new Vector2(pMin.x - pad, pMax.y + pad), new Vector2(uMin.x - uvPad.x, uMax.y + uvPad.y), color, rectMin, rectMax);
            Add(vh, new Vector2(pMax.x + pad, pMax.y + pad), new Vector2(uMax.x + uvPad.x, uMax.y + uvPad.y), color, rectMin, rectMax);
            Add(vh, new Vector2(pMax.x + pad, pMin.y - pad), new Vector2(uMax.x + uvPad.x, uMin.y - uvPad.y), color, rectMin, rectMax);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        private static void Add(VertexHelper vh, Vector2 position, Vector2 uv, Color32 color, Vector4 rectMin, Vector4 rectMax)
        {
            vh.AddVert(new UIVertex
            {
                position = position,
                color = color,
                uv0 = new Vector4(uv.x, uv.y, 0f, 0f),
                uv1 = rectMin,
                uv2 = rectMax,
                normal = Vector3.back,
                tangent = new Vector4(1f, 0f, 0f, -1f)
            });
        }

        // 로컬 1 단위가 카메라 화면에서 몇 픽셀인지 재서 넓힐 양을 로컬 단위로 바꾼다. UI를 화면 크기로 그릴 때는 저해상도 한 칸이 여러 픽셀이다.
        private float Padding()
        {
            Canvas canvas = graphic.canvas;
            if (canvas == null) return paddingPixels;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, transform.TransformPoint(Vector3.zero));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, transform.TransformPoint(Vector3.right));
            float pixelsPerUnit = Vector2.Distance(a, b);
            float pixels = paddingPixels * LowResCameraOutput.PixelGrid;
            return pixelsPerUnit > 1e-5f ? pixels / pixelsPerUnit : pixels;
        }
    }
}
