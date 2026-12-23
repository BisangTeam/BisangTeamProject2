using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 금 간 유리의 금. 굵은 외곽선이 아니라 화면 한 픽셀 남짓한 빛 받은 날과 그 아래 그늘 한 줄이다 (ScreenBreak가 채운다).
    // 화면은 480×270으로 줄어들므로, 줄 폭은 그 한 픽셀(캔버스 높이/270)보다 가늘면 끊겨 보인다.
    public sealed class CrackLines : MaskableGraphic
    {
        private readonly List<(Vector2 a, Vector2 b, float width, Color32 color)> _segments = new();

        public void Clear()
        {
            _segments.Clear();
            SetVerticesDirty();
        }

        public void Add(Vector2 a, Vector2 b, float width, Color32 color) => _segments.Add((a, b, width, color));

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var (a, b, width, color) in _segments)
            {
                Vector2 d = b - a;
                if (d.sqrMagnitude < 0.01f) continue;
                Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
                int i = vh.currentVertCount;
                vh.AddVert(a - n, color, Vector2.zero);
                vh.AddVert(a + n, color, Vector2.zero);
                vh.AddVert(b + n, color, Vector2.zero);
                vh.AddVert(b - n, color, Vector2.zero);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
