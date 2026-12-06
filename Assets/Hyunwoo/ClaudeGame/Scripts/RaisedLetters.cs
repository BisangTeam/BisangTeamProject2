using System.Collections.Generic;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 벽에서 튀어나온 입체 글자 (병원 이름 간판 따위). 그림 방침(실사 로우폴리, AGENTS.md)에 따라 글자 그림 한 장을 벽에 붙이지 않고
    // 두께가 있는 판으로 세운다.
    //
    // 글자 모양은 mask(가로 maskWidth, 아래 줄부터 '1'이 글자)로 받는다. 빌더가 글꼴을 줄인 그림(Intro/Source~)에서 채운다.
    //   앞면: 글자 영역 전체를 덮는 네모 한 장. 텍스처의 알파가 0인 곳은 렌더러가 뚫으므로 글자 모양만 남는다.
    //   옆면: 글자 둘레(칸과 빈칸 사이 경계)를 줄마다 이어 붙인 네모들. 위·아래·왼쪽·오른쪽을 본다.
    // 텍스처 아래 두 줄은 옆면 색(어두운 쇠), 그 위가 앞면 글자 그림이다 (빌더가 같이 만든다).
    // 로컬 좌표: x = 벽을 따라 오른쪽, y = 벽에서 앞으로, z = 높이. 단위는 m (저장할 때 맵 단위로 바꾼다).
    [RequireComponent(typeof(RaycastMesh2D))]
    public sealed class RaisedLetters : BakedPropGeometry
    {
        public const int SideRows = 2;

        [SerializeField, HideInInspector] private int maskWidth;
        [SerializeField, HideInInspector] private string mask = "";
        [Tooltip("글자 그림 한 칸의 크기 (m)")]
        [SerializeField, Min(0.001f)] private float pixelSize = 0.0167f;
        [Tooltip("벽에서 튀어나온 두께 (m)")]
        [SerializeField, Min(0.001f)] private float depth = 0.05f;
        [Tooltip("벽과 글자 뒷면 사이 띄움 (m). 볼트로 띄워 단 글자")]
        [SerializeField, Min(0f)] private float standoff = 0.012f;
        [Tooltip("바닥에서 글자 아래끝까지 높이 (m)")]
        [SerializeField, Min(0f)] private float elevation = 1.45f;

        private const float Mpu = 2.1f;
        protected override float FloorOffset => elevation / Mpu;

        public int MaskWidth => maskWidth;
        public int MaskHeight => maskWidth > 0 ? mask.Length / maskWidth : 0;

        public void Setup(int width, bool[] filled, float pixelMeters, float depthMeters, float elevationMeters, float standoffMeters)
        {
            maskWidth = width;
            var chars = new char[filled.Length];
            for (int i = 0; i < filled.Length; i++) chars[i] = filled[i] ? '1' : '0';
            mask = new string(chars);
            pixelSize = pixelMeters;
            depth = depthMeters;
            elevation = elevationMeters;
            standoff = standoffMeters;
        }

#if UNITY_EDITOR
        private const float SideTint = 0.9f;

        private readonly List<Vector3> _v = new();
        private readonly List<Vector3> _n = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<float> _tint = new();
        private readonly List<int> _tri = new();

        private bool Filled(int x, int y)
        {
            int h = MaskHeight;
            if (x < 0 || y < 0 || x >= maskWidth || y >= h) return false;
            return mask[y * maskWidth + x] == '1';
        }

        public override void Bake()
        {
            _v.Clear();
            _n.Clear();
            _uv.Clear();
            _tint.Clear();
            _tri.Clear();
            int w = maskWidth, h = MaskHeight;
            if (w <= 0 || h <= 0)
            {
                StoreShape(System.Array.Empty<Vector3>(), System.Array.Empty<Vector3>(), System.Array.Empty<Vector2>(), System.Array.Empty<float>(),
                    System.Array.Empty<int>());
                return;
            }

            float halfW = w * pixelSize * 0.5f;
            float back = standoff, front = standoff + depth;
            float texH = h + SideRows;
            float faceV0 = SideRows / texH;
            float sideV = 0.5f * SideRows / texH;

            // 앞면: 한 장 (알파로 뚫린다)
            Quad(new Vector3(-halfW, front, 0f), new Vector3(halfW, front, 0f), new Vector3(halfW, front, h * pixelSize),
                new Vector3(-halfW, front, h * pixelSize), new Vector2(0f, faceV0), new Vector2(1f, faceV0), new Vector2(1f, 1f),
                new Vector2(0f, 1f), Vector3.up, 1f);

            // 왼쪽·오른쪽 옆면: 칸 경계 열마다 세로로 이어 붙인다
            for (int bx = 0; bx <= w; bx++)
            {
                float x = bx * pixelSize - halfW;
                float u = Mathf.Clamp01(bx / (float)w);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int run = -1;
                    for (int y = 0; y <= h; y++)
                    {
                        bool edge = y < h && (sign > 0 ? Filled(bx - 1, y) && !Filled(bx, y) : Filled(bx, y) && !Filled(bx - 1, y));
                        if (edge && run < 0) run = y;
                        if (edge || run < 0) continue;
                        float z0 = run * pixelSize, z1 = y * pixelSize;
                        var normal = new Vector3(sign, 0f, 0f);
                        Quad(new Vector3(x, back, z0), new Vector3(x, front, z0), new Vector3(x, front, z1), new Vector3(x, back, z1),
                            new Vector2(u, sideV), new Vector2(u, sideV), new Vector2(u, sideV), new Vector2(u, sideV), normal, SideTint);
                        run = -1;
                    }
                }
            }

            // 위·아래 옆면: 칸 경계 줄마다 가로로 이어 붙인다
            for (int by = 0; by <= h; by++)
            {
                float z = by * pixelSize;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int run = -1;
                    for (int x = 0; x <= w; x++)
                    {
                        bool edge = x < w && (sign > 0 ? Filled(x, by - 1) && !Filled(x, by) : Filled(x, by) && !Filled(x, by - 1));
                        if (edge && run < 0) run = x;
                        if (edge || run < 0) continue;
                        float x0 = run * pixelSize - halfW, x1 = x * pixelSize - halfW;
                        float u0 = run / (float)w, u1 = x / (float)w;
                        var normal = new Vector3(0f, 0f, sign);
                        Quad(new Vector3(x0, back, z), new Vector3(x1, back, z), new Vector3(x1, front, z), new Vector3(x0, front, z),
                            new Vector2(u0, sideV), new Vector2(u1, sideV), new Vector2(u1, sideV), new Vector2(u0, sideV), normal,
                            sign > 0 ? 1f : SideTint);
                        run = -1;
                    }
                }
            }

            // 벽을 보고 선 물체의 로컬 +x는 보는 사람의 왼쪽이다. 글자가 거울처럼 뒤집히지 않게 x를 뒤집는다.
            Vector3[] points = _v.ToArray();
            Vector3[] normals = _n.ToArray();
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3(-points[i].x, points[i].y, points[i].z) / Mpu;
                normals[i] = new Vector3(-normals[i].x, normals[i].y, normals[i].z);
            }
            StoreShape(points, normals, _uv.ToArray(), _tint.ToArray(), _tri.ToArray());
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 normal, float tint)
        {
            int i = _v.Count;
            Add(a, normal, ua, tint);
            Add(b, normal, ub, tint);
            Add(c, normal, uc, tint);
            Add(d, normal, ud, tint);
            _tri.Add(i);
            _tri.Add(i + 1);
            _tri.Add(i + 2);
            _tri.Add(i);
            _tri.Add(i + 2);
            _tri.Add(i + 3);
        }

        private void Add(Vector3 p, Vector3 normal, Vector2 uv, float tint)
        {
            _v.Add(p);
            _n.Add(normal);
            _uv.Add(uv);
            _tint.Add(tint);
        }
#endif
    }
}
