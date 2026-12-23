using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // ScreenBreak가 얼려 둔 화면을 조각(다각형)마다 따로 옮기고 돌려 그린다.
    // 꼭짓점은 캔버스 좌표(가운데가 0), UV는 그 조각이 원래 있던 화면 자리 그대로다.
    public sealed class ShardGraphic : MaskableGraphic
    {
        public sealed class Shard
        {
            public readonly Vector2[] Corners;
            public readonly Vector2[] Uv;
            public readonly Vector2 Center;
            public Vector2 Offset, Velocity;
            public float Spin, SpinRate, Scale = 1f, Grow;
            public Color32 Tint = new Color32(255, 255, 255, 255);

            public Shard(Vector2[] corners, Rect area)
            {
                Corners = corners;
                Uv = new Vector2[corners.Length];
                Vector2 sum = Vector2.zero;
                for (int i = 0; i < corners.Length; i++)
                {
                    sum += corners[i];
                    Uv[i] = new Vector2((corners[i].x - area.xMin) / area.width, (corners[i].y - area.yMin) / area.height);
                }
                Center = sum / corners.Length;
            }
        }

        public readonly List<Shard> Pieces = new();
        public Texture Source;

        public override Texture mainTexture => Source != null ? Source : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Shard s in Pieces)
            {
                int start = vh.currentVertCount;
                float cos = Mathf.Cos(s.Spin) * s.Scale, sin = Mathf.Sin(s.Spin) * s.Scale;
                for (int i = 0; i < s.Corners.Length; i++)
                {
                    Vector2 d = s.Corners[i] - s.Center;
                    Vector2 p = s.Center + s.Offset + new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
                    vh.AddVert(p, s.Tint, s.Uv[i]);
                }
                for (int i = 1; i < s.Corners.Length - 1; i++) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }
}
