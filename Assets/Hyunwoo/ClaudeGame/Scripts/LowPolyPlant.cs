using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 저폴리 식물. 그림 방침(실사 로우폴리, 저장소 맨 위 AGENTS.md)에 따라 나무·덤불·풀을 RaycastMesh2D 입체로 만든다.
    // 빌보드와 달리 몸이 정해진 자리에만 있으므로, 벽이나 유리 바로 옆에 심어도 벽 너머로 삐져나오지 않는다.
    // 정점은 모두 로컬 상자(±radius) 안으로 줄여 넣는다. 빌더는 이 상자가 방 안에 들어가게만 놓으면 된다.
    //
    // 텍스처 한 장을 네 칸으로 나눠 쓴다 (각 칸은 정사각형):
    //   왼쪽 위 = 빽빽한 잎, 오른쪽 위 = 그늘진 잎, 왼쪽 아래 = 나무껍질, 오른쪽 아래 = 잎 가지(투명 바탕)
    // 풀(Grass)은 풀잎 그림(투명 바탕) 한 장을 통째로 쓴다.
    // 삼각형마다 법선을 따로 둬서 면이 각져 보인다(평면 음영). 정점은 처음 한 번(그리고 옮겨졌을 때만) 계산한다.
    [RequireComponent(typeof(RaycastMesh2D))]
    public sealed class LowPolyPlant : MonoBehaviour
    {
        public enum Kind
        {
            Bush, // 사람 키 안팎의 덤불
            Hedge, // 가로로 긴 생울타리 (로컬 x 방향으로 길다)
            Grass, // 풀 한 포기 (엇갈린 판 셋)
            YoungTree, // 가는 줄기의 어린 나무
            BigTree // 굵은 줄기, 넓은 잎 덩어리
        }

        [SerializeField] private Kind kind = Kind.Bush;
        [Tooltip("몸이 들어가는 상자의 반지름 (맵 단위, 로컬 x·y). 잎 하나도 이 밖으로 나가지 않는다.")]
        [SerializeField] private Vector2 radius = new(0.4f, 0.4f);
        [Tooltip("키 (맵 단위, 벽 높이 = 1)")]
        [SerializeField, Min(0.05f)] private float height = 1f;
        [Tooltip("바닥에서 띄운 높이 (화단 위 따위, 맵 단위)")]
        [SerializeField, Min(0f)] private float elevation;
        [SerializeField] private int seed = 1;
        [Tooltip("잎·껍질 그림 한 칸이 덮는 크기 (맵 단위)")]
        [SerializeField, Min(0.05f)] private float tile = 0.4f;

        private static readonly Rect LeafA = new(0f, 0.5f, 0.5f, 0.5f);
        private static readonly Rect LeafB = new(0.5f, 0.5f, 0.5f, 0.5f);
        private static readonly Rect Bark = new(0f, 0f, 0.5f, 0.5f);
        private static readonly Rect Spray = new(0.5f, 0f, 0.5f, 0.5f);
        private static readonly Rect Whole = new(0f, 0f, 1f, 1f);

        private readonly List<Vector3> _v = new();
        private readonly List<Vector3> _n = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<int> _tri = new();
        private RaycastMesh2D _mesh;
        private System.Random _rng;
        private float _inset;
        private bool _changed;

        public Kind Shape => kind;
        public Vector2 Radius => radius;
        public float Height => height;

        private float R() => (float)_rng.NextDouble();
        private float R(float min, float max) => min + (max - min) * R();

        private void OnEnable()
        {
            _mesh = GetComponent<RaycastMesh2D>();
            Build();
        }

        private void Update()
        {
            if (!transform.hasChanged && !_changed) return;
            _changed = false;
            transform.hasChanged = false;
            Build();
        }

        // 플레이 중에 인스펙터에서 모양 값을 바꾸면 다음 프레임에 다시 만든다.
        private void OnValidate() => _changed = true;

        private void Build()
        {
            if (_mesh == null) return;
            _v.Clear();
            _n.Clear();
            _uv.Clear();
            _tri.Clear();
            _rng = new System.Random(seed);
            Texture2D texture = _mesh.Texture;
            _inset = texture != null ? 0.75f / texture.width : 0.004f;

            switch (kind)
            {
                case Kind.Grass: GrassTuft(); break;
                case Kind.Hedge: HedgeShape(); break;
                case Kind.YoungTree: YoungTreeShape(); break;
                case Kind.BigTree: BigTreeShape(); break;
                default: BushShape(); break;
            }
            Upload();
            transform.hasChanged = false;
        }

        #region 모양

        private void BushShape()
        {
            float rx = radius.x, ry = radius.y, h = height;
            bool low = h < rx * 2.4f;
            if (low)
            {
                Blob(new Vector3(0f, 0f, h * 0.45f), new Vector3(rx * 0.95f, ry * 0.95f, h * 0.58f), 6, 4, 0.2f, LeafA);
                Blob(new Vector3(Side() * rx * 0.35f, Side() * ry * 0.25f, h * 0.38f), new Vector3(rx * 0.6f, ry * 0.6f, h * 0.42f), 5, 3, 0.2f, LeafB);
                Flaps(new Vector3(0f, 0f, h * 0.45f), new Vector3(rx, ry, h * 0.55f), 5, h * 0.42f, 0.45f, 0.95f);
                return;
            }
            // 키 큰 덤불: 아래는 넓고 위로 갈수록 좁아지는 잎 덩어리 셋
            Blob(new Vector3(0f, 0f, h * 0.3f), new Vector3(rx * 0.97f, ry * 0.97f, h * 0.34f), 7, 4, 0.18f, LeafB);
            Vector3 mid = new(Side() * rx * 0.15f, Side() * ry * 0.12f, h * 0.62f);
            Blob(mid, new Vector3(rx * 0.8f, ry * 0.8f, h * 0.3f), 6, 3, 0.2f, LeafA);
            Vector3 top = new(mid.x + Side() * rx * 0.15f, mid.y + Side() * ry * 0.1f, h * 0.84f);
            Blob(top, new Vector3(rx * 0.5f, ry * 0.5f, h * 0.17f), 5, 3, 0.22f, LeafA);
            Flaps(new Vector3(0f, 0f, h * 0.55f), new Vector3(rx, ry, h * 0.45f), 6, h * 0.26f, 0.2f, 1f);
        }

        private void HedgeShape()
        {
            float rx = radius.x, ry = radius.y, h = height;
            int n = Mathf.Clamp(Mathf.RoundToInt(rx / Mathf.Max(0.1f, ry * 0.8f)), 2, 5);
            float step = 2f * rx / n;
            for (int i = 0; i < n; i++)
            {
                float x = -rx + step * (i + 0.5f) + R(-0.1f, 0.1f) * step;
                float hz = h * R(0.82f, 1f);
                Blob(new Vector3(x, R(-0.1f, 0.1f) * ry, hz * 0.45f), new Vector3(step * 0.75f, ry * 0.95f, hz * 0.55f), 6, 3, 0.2f,
                    i % 2 == 0 ? LeafA : LeafB);
            }
            Flaps(new Vector3(0f, 0f, h * 0.5f), new Vector3(rx, ry, h * 0.5f), 3 + n, h * 0.3f, 0.25f, 1f);
        }

        private void GrassTuft()
        {
            float r = Mathf.Min(radius.x, radius.y);
            float turn = R() * 180f;
            for (int k = 0; k < 3; k++)
            {
                float a = (turn + k * 60f + R(-12f, 12f)) * Mathf.Deg2Rad;
                var along = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var across = new Vector3(-along.y, along.x, 0f);
                float h = height * R(0.82f, 1.05f);
                float w = r * R(1.6f, 2f);
                Vector3 baseAt = across * R(-0.25f, 0.25f) * r;
                // 위쪽은 조금 눕는다
                Vector3 lean = across * R(-0.25f, 0.25f) * h + along * R(-0.15f, 0.15f) * h;
                Vector3 a0 = baseAt - along * w * 0.5f, b0 = baseAt + along * w * 0.5f;
                Vector3 up = Vector3.forward * h;
                // 풀판은 위에서 빛을 받는 것처럼 법선을 위로 둔다. 한 장으로 앞뒤가 다 보인다.
                Quad(a0, b0, b0 + up + lean, a0 + up + lean, Whole, -1f, Vector3.forward, true);
            }
        }

        private void YoungTreeShape()
        {
            float rx = radius.x, ry = radius.y, h = height;
            var lean = new Vector3(Side() * rx * R(0.1f, 0.3f), Side() * ry * R(0.1f, 0.3f), 0f);
            Vector3 top = lean + Vector3.forward * h * 0.56f;
            Limb(Vector3.zero, top, 0.04f, 0.022f, 5, 3, 0.12f);
            Vector3 crown = lean + Vector3.forward * h * 0.74f;
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + R(-25f, 25f)) * Mathf.Deg2Rad;
                Vector3 end = crown + new Vector3(Mathf.Cos(a) * rx * 0.55f, Mathf.Sin(a) * ry * 0.55f, R(-0.05f, 0.08f) * h);
                Limb(lean + Vector3.forward * h * R(0.44f, 0.52f), end, 0.018f, 0.008f, 4, 1, 0f);
            }
            Blob(crown, new Vector3(rx * 0.78f, ry * 0.78f, h * 0.2f), 6, 4, 0.22f, LeafA);
            for (int i = 0; i < 2; i++)
            {
                float a = (i * 180f + R(0f, 90f)) * Mathf.Deg2Rad;
                Blob(crown + new Vector3(Mathf.Cos(a) * rx * 0.45f, Mathf.Sin(a) * ry * 0.45f, R(-0.08f, 0.06f) * h),
                    new Vector3(rx * 0.5f, ry * 0.5f, h * 0.14f), 5, 3, 0.22f, i == 0 ? LeafB : LeafA);
            }
            Flaps(crown, new Vector3(rx, ry, h * 0.22f), 7, h * 0.13f, -0.4f, 0.9f);
        }

        private void BigTreeShape()
        {
            float rx = radius.x, ry = radius.y, h = height;
            Vector3 top = new Vector3(R(-0.05f, 0.05f), R(-0.05f, 0.05f), h * 0.44f);
            Limb(Vector3.zero, top, 0.15f, 0.085f, 7, 4, 0.45f);
            Vector3 crown = top + Vector3.forward * h * 0.25f;

            // 가지 여섯: 줄기 위쪽에서 바깥 잎 덩어리 밑으로 뻗는다
            const int arms = 6;
            float turn = R() * 360f;
            var ends = new Vector3[arms];
            for (int i = 0; i < arms; i++)
            {
                float a = (turn + i * 360f / arms + R(-18f, 18f)) * Mathf.Deg2Rad;
                float d = R(0.5f, 0.66f);
                ends[i] = new Vector3(Mathf.Cos(a) * rx * d, Mathf.Sin(a) * ry * d, h * R(0.6f, 0.72f));
                Vector3 from = new(top.x * 0.8f, top.y * 0.8f, h * R(0.34f, 0.43f));
                Limb(from, ends[i], 0.055f, 0.022f, 4, 1, 0f);
            }

            // 잎 덩어리: 가지 끝마다 하나, 가운데 위에 둘
            for (int i = 0; i < arms; i++)
                Blob(ends[i] + Vector3.forward * h * 0.06f, new Vector3(rx * 0.42f, ry * 0.42f, h * 0.13f), 6, 3, 0.22f, i % 3 == 0 ? LeafB : LeafA);
            Blob(crown + Vector3.forward * h * 0.08f, new Vector3(rx * 0.62f, ry * 0.62f, h * 0.17f), 7, 4, 0.2f, LeafA);
            Blob(crown + new Vector3(R(-0.1f, 0.1f) * rx, R(-0.1f, 0.1f) * ry, h * 0.22f), new Vector3(rx * 0.42f, ry * 0.42f, h * 0.1f), 7, 3, 0.22f,
                LeafA);
            Flaps(crown + Vector3.forward * h * 0.05f, new Vector3(rx, ry, h * 0.22f), 14, h * 0.09f, -0.5f, 0.9f);
        }

        private float Side() => R() < 0.5f ? -1f : 1f;

        #endregion

        #region 조각

        // 울퉁불퉁한 타원 덩어리. 고리를 엇갈려 세워 삼각형 면이 불규칙하게 보인다.
        private void Blob(Vector3 c, Vector3 r, int seg, int rings, float lump, Rect region)
        {
            var grid = new Vector3[rings + 1, seg];
            float phase = R() * Mathf.PI * 2f;
            var bottom = new Vector3(c.x, c.y, Mathf.Max(0f, c.z - r.z * 0.85f));
            var top = new Vector3(c.x + R(-0.1f, 0.1f) * r.x, c.y + R(-0.1f, 0.1f) * r.y, c.z + r.z * R(0.9f, 1.08f));
            for (int i = 0; i <= rings; i++)
            {
                float th = Mathf.PI * i / rings;
                float sr = Mathf.Sin(th), sz = -Mathf.Cos(th);
                for (int j = 0; j < seg; j++)
                {
                    if (i == 0) { grid[i, j] = bottom; continue; }
                    if (i == rings) { grid[i, j] = top; continue; }
                    float ph = phase + Mathf.PI * 2f * (j + (i % 2) * 0.5f) / seg + R(-0.15f, 0.15f);
                    float k = 1f + R(-lump, lump);
                    grid[i, j] = new Vector3(c.x + Mathf.Cos(ph) * r.x * sr * k, c.y + Mathf.Sin(ph) * r.y * sr * k,
                        Mathf.Max(0f, c.z + sz * r.z * (1f + R(-lump, lump) * 0.6f)));
                }
            }
            for (int i = 0; i < rings; i++)
            for (int j = 0; j < seg; j++)
            {
                int j1 = (j + 1) % seg;
                Vector3 p00 = grid[i, j], p01 = grid[i, j1], p10 = grid[i + 1, j], p11 = grid[i + 1, j1];
                if (i == 0) Tri(p00, p11, p10, region, c);
                else if (i == rings - 1) Tri(p00, p01, p10, region, c);
                else
                {
                    Tri(p00, p01, p11, region, c);
                    Tri(p00, p11, p10, region, c);
                }
            }
        }

        // 가지·줄기: 비틀린 다각기둥. flare만큼 밑동이 넓어진다.
        private void Limb(Vector3 from, Vector3 to, float r0, float r1, int sides, int segments, float flare)
        {
            Vector3 axis = to - from;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.normalized.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
            Vector3 side2 = Vector3.Cross(axis, side).normalized;
            var rings = new Vector3[segments + 1, sides];
            var centers = new Vector3[segments + 1];
            float twist = R() * Mathf.PI * 2f;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 center = from + axis * t;
                if (i > 0 && i < segments) center += (side * R(-1f, 1f) + side2 * R(-1f, 1f)) * r0 * 0.2f;
                centers[i] = center;
                float rr = Mathf.Lerp(r0, r1, t) * (1f + flare * (1f - t) * (1f - t) * (i == 0 ? 1f : 0.5f));
                for (int j = 0; j < sides; j++)
                {
                    float a = twist + t * 0.6f + Mathf.PI * 2f * j / sides;
                    rings[i, j] = center + (side * Mathf.Cos(a) + side2 * Mathf.Sin(a)) * rr * R(0.9f, 1.1f);
                }
            }
            for (int i = 0; i < segments; i++)
            for (int j = 0; j < sides; j++)
            {
                int j1 = (j + 1) % sides;
                Vector3 mid = (centers[i] + centers[i + 1]) * 0.5f;
                Vector3 a = rings[i, j], b = rings[i, j1], c = rings[i + 1, j1], d = rings[i + 1, j];
                Vector3 outward = (a + b + c + d) * 0.25f - mid;
                Quad(a, b, c, d, Bark, tile * 0.6f, outward, false);
            }
        }

        // 잎 덩어리 겉에서 비스듬히 삐져나온 잎 가지(투명 바탕 판, 앞뒤 두 장). 덩어리의 둥근 윤곽을 깬다.
        // lift: 판이 위(+)로 서는지 아래(-)로 처지는지, minUp: 겉면의 어느 높이(-1 아래 ~ 1 위)부터 붙이는지.
        private void Flaps(Vector3 c, Vector3 r, int count, float size, float minUp, float lift)
        {
            for (int i = 0; i < count; i++)
            {
                float a = R() * Mathf.PI * 2f;
                float up = R(minUp, 1f);
                float around = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                var dir = new Vector3(Mathf.Cos(a) * around, Mathf.Sin(a) * around, up);
                Vector3 at = c + Vector3.Scale(dir, r) * R(0.72f, 0.92f);
                var flat = new Vector3(dir.x, dir.y, 0f);
                Vector3 outward = flat.sqrMagnitude > 0.0001f ? flat.normalized : new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var tangent = new Vector3(-outward.y, outward.x, 0f);
                Vector3 reach = (outward * R(0.5f, 0.9f) + Vector3.forward * lift * R(0.4f, 1f)).normalized;
                float w = size * R(0.8f, 1.25f), len = size * R(0.8f, 1.2f);
                Vector3 p0 = at - tangent * w * 0.5f - reach * len * 0.35f, p1 = at + tangent * w * 0.5f - reach * len * 0.35f;
                Vector3 p2 = p1 + reach * len, p3 = p0 + reach * len;
                Vector3 normal = Vector3.Cross(tangent, reach).normalized;
                Quad(p0, p1, p2, p3, Spray, -1f, normal, false);
                Quad(p0, p1, p2, p3, Spray, -1f, -normal, false);
            }
        }

        #endregion

        #region 면

        // 상자 밖으로 나간 점을 상자 안으로 줄인다 (로컬 x·y). 바닥 밑으로도 내려가지 않는다.
        private Vector3 Fit(Vector3 p) =>
            new(Mathf.Clamp(p.x, -radius.x, radius.x), Mathf.Clamp(p.y, -radius.y, radius.y), Mathf.Clamp(p.z, 0f, height * 1.1f));

        // 삼각형 하나. 텍스처는 삼각형의 실제 크기만큼(tile 기준) 칸 안의 아무 자리에서 떼어 붙인다.
        private void Tri(Vector3 a, Vector3 b, Vector3 c, Rect region, Vector3 center)
        {
            a = Fit(a);
            b = Fit(b);
            c = Fit(c);
            Vector3 e1 = b - a, e2 = c - a;
            Vector3 normal = Vector3.Cross(e1, e2);
            if (normal.sqrMagnitude < 1e-10f) return;
            normal.Normalize();
            if (Vector3.Dot(normal, (a + b + c) / 3f - center) < 0f) normal = -normal;

            float len = e1.magnitude;
            Vector3 x = e1 / len, y = Vector3.Cross(normal, x);
            Vector2 ua = Vector2.zero, ub = new(len, 0f), uc = new(Vector3.Dot(e2, x), Vector3.Dot(e2, y));
            Vector2 min = Vector2.Min(ua, Vector2.Min(ub, uc)), max = Vector2.Max(ua, Vector2.Max(ub, uc));
            Vector2 span = (max - min) / tile;
            float fit = Mathf.Max(1f, Mathf.Max(span.x, span.y));
            span /= fit;
            var offset = new Vector2(R() * (1f - span.x), R() * (1f - span.y));
            Vector2 Map(Vector2 p) => offset + (p - min) / (tile * fit);
            Add(a, normal, Region(region, Map(ua)));
            Add(b, normal, Region(region, Map(ub)));
            Add(c, normal, Region(region, Map(uc)));
            int i = _v.Count - 3;
            _tri.Add(i);
            _tri.Add(i + 1);
            _tri.Add(i + 2);
        }

        // 네 점 면 (a 왼쪽 아래, b 오른쪽 아래, c 오른쪽 위, d 왼쪽 위). texTile < 0이면 칸 전체를 늘여 붙인다.
        // keepNormal이면 normal을 그대로 쓰고, 아니면 면의 법선을 normal 쪽으로 맞춘다.
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect region, float texTile, Vector3 normal, bool keepNormal)
        {
            a = Fit(a);
            b = Fit(b);
            c = Fit(c);
            d = Fit(d);
            Vector3 n = normal.normalized;
            if (!keepNormal)
            {
                Vector3 face = Vector3.Cross(b - a, d - a);
                if (face.sqrMagnitude < 1e-10f) return;
                face.Normalize();
                n = Vector3.Dot(face, normal) < 0f ? -face : face;
            }
            Vector2 u0, u1;
            if (texTile < 0f)
            {
                u0 = Vector2.zero;
                u1 = Vector2.one;
            }
            else
            {
                var span = new Vector2(Mathf.Min(1f, (b - a).magnitude / texTile), Mathf.Min(1f, (d - a).magnitude / texTile));
                u0 = new Vector2(R() * (1f - span.x), R() * (1f - span.y));
                u1 = u0 + span;
            }
            Add(a, n, Region(region, new Vector2(u0.x, u0.y)));
            Add(b, n, Region(region, new Vector2(u1.x, u0.y)));
            Add(c, n, Region(region, new Vector2(u1.x, u1.y)));
            Add(d, n, Region(region, new Vector2(u0.x, u1.y)));
            int i = _v.Count - 4;
            _tri.Add(i);
            _tri.Add(i + 1);
            _tri.Add(i + 2);
            _tri.Add(i);
            _tri.Add(i + 2);
            _tri.Add(i + 3);
        }

        private Vector2 Region(Rect region, Vector2 t) =>
            new(region.x + _inset + Mathf.Clamp01(t.x) * (region.width - 2f * _inset),
                region.y + _inset + Mathf.Clamp01(t.y) * (region.height - 2f * _inset));

        private void Add(Vector3 p, Vector3 normal, Vector2 uv)
        {
            _v.Add(p);
            _n.Add(normal);
            _uv.Add(uv);
        }

        // 로컬 정점을 월드로 옮겨 RaycastMesh2D에 넣는다. 아래쪽은 그늘(정점 밝기)로 어둡게 한다.
        private void Upload()
        {
            int count = _v.Count;
            _mesh.Allocate(count, _tri.ToArray(), _uv.ToArray());
            Vector3 scale = transform.lossyScale;
            float sx = Mathf.Abs(scale.x), sy = Mathf.Abs(scale.y), sz = (sx + sy) * 0.5f;
            Vector2 right = transform.right, up = transform.up, origin = transform.position;
            float far = 0f, low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _v[i];
                Vector2 world = origin + right * (p.x * sx) + up * (p.y * sy);
                float z = elevation + p.z * sz;
                _mesh.Vertices[i] = new Vector3(world.x, world.y, z);
                low = Mathf.Min(low, z);
                high = Mathf.Max(high, z);
                Vector3 n = _n[i];
                Vector2 nw = right * n.x + up * n.y;
                _mesh.Normals[i] = new Vector3(nw.x, nw.y, n.z);
                // 입체 음영(0.5~1.2)이 빌보드보다 어두워서 정점 밝기를 1 넘게 올려 맞춘다. 화면 디더링은 아주 어두운 색을 검게 뭉갠다.
                float rise = Mathf.Clamp01(p.z / Mathf.Max(0.05f, height));
                _mesh.Tint[i] = kind == Kind.Grass ? Mathf.Lerp(0.75f, 1.3f, rise) : Mathf.Lerp(0.9f, 1.38f, Mathf.Sqrt(rise));
                far = Mathf.Max(far, (world - origin).magnitude);
            }
            _mesh.BoundsCenter = new Vector3(origin.x, origin.y, elevation + height * 0.5f);
            _mesh.BoundsRadius = far + 0.05f;
            _mesh.MinZ = count > 0 ? low : float.NegativeInfinity;
            _mesh.MaxZ = count > 0 ? high : float.PositiveInfinity;
        }

        #endregion
    }
}
