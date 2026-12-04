using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 저폴리 소품. 그림 방침(실사 로우폴리, 저장소 맨 위 AGENTS.md)에 따라, 상자(RaycastBox2D)로 만들 수 없는 것
    // (둥근 것, 기운 것, 아래에서 밑면이 보여야 하는 것)을 RaycastMesh2D 입체로 만든다. 빌보드 대신 쓴다.
    //
    // 크기와 높이는 미터로 적는다. 텍스처 한 장을 네 칸으로 나눠 쓴다 (각 칸은 늘여 붙인다):
    //   왼쪽 아래 = 몸통(옆면), 오른쪽 아래 = 뚜껑·꼭지, 왼쪽 위 = 앞 그림(표지판 면, 빛나는 판), 오른쪽 위 = 테두리·어깨
    // 앞 그림 칸에는 glow를 곱한다. 형광등 판처럼 빛나는 면은 1보다 크게 둔다.
    [RequireComponent(typeof(RaycastMesh2D))]
    public sealed class LowPolyProp : MonoBehaviour
    {
        public enum Kind
        {
            CeilingLight, // 천장에 붙인 형광등 상자: 밑면 가운데가 빛나는 판, 둘레는 테
            Cylinder, // 산소통·가스통·물통: 원기둥에 좁아지는 어깨와 목, 꼭지
            AFrame, // 접어 세우는 표지판: 기운 판 두 장
            Shade // 아래가 넓은 등갓: 바깥은 몸통, 안쪽은 빛나는 앞 그림
        }

        [SerializeField] private Kind kind = Kind.CeilingLight;
        [Tooltip("크기 (m). 형광등: 길이·폭·두께 / 원기둥: 지름·(안 씀)·키 / 표지판: 폭·벌린 너비·키 / 등갓: 아래 지름·위 지름·키")]
        [SerializeField] private Vector3 size = new(1.2f, 0.3f, 0.08f);
        [Tooltip("바닥에서 밑면까지 높이 (m)")]
        [SerializeField, Min(0f)] private float elevation;
        [Tooltip("옆면 수 (원기둥, 등갓)")]
        [SerializeField, Range(3, 16)] private int sides = 8;
        [Tooltip("원기둥: 어깨가 시작하는 높이 비율(x)과 목 굵기 비율(y)")]
        [SerializeField] private Vector2 shoulder = new(0.82f, 0.3f);
        [Tooltip("앞 그림 칸 밝기")]
        [SerializeField, Min(0f)] private float glow = 1f;
        [Tooltip("한쪽 끝(-x 쪽 윗모서리)을 축으로 기울인 각도. 한쪽이 떨어져 매달린 등 따위")]
        [SerializeField, Range(-85f, 85f)] private float tilt;

        private const float Mpu = 2.1f; // 맵 한 칸 = 2.1 m, 벽 높이도 같다
        private const float BodyTint = 1.18f; // 입체 음영이 빌보드보다 어두워서 조금 올린다
        private static readonly Rect Body = new(0f, 0f, 0.5f, 0.5f);
        private static readonly Rect Lid = new(0.5f, 0f, 0.5f, 0.5f);
        private static readonly Rect Face = new(0f, 0.5f, 0.5f, 0.5f);
        private static readonly Rect Trim = new(0.5f, 0.5f, 0.5f, 0.5f);

        private readonly List<Vector3> _v = new();
        private readonly List<Vector3> _n = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<float> _tint = new();
        private readonly List<int> _tri = new();
        private RaycastMesh2D _mesh;
        private float _inset;
        private bool _changed;

        public Kind Shape => kind;
        public Vector3 Size => size;
        public float Elevation => elevation;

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

        private void OnValidate() => _changed = true;

        private void Build()
        {
            if (_mesh == null) return;
            _v.Clear();
            _n.Clear();
            _uv.Clear();
            _tint.Clear();
            _tri.Clear();
            Texture2D texture = _mesh.Texture;
            _inset = texture != null ? 0.5f / texture.width : 0.004f;
            switch (kind)
            {
                case Kind.Cylinder: CylinderShape(); break;
                case Kind.AFrame: AFrameShape(); break;
                case Kind.Shade: ShadeShape(); break;
                default: CeilingLightShape(); break;
            }
            if (Mathf.Abs(tilt) > 0.01f) Tilt();
            Upload();
            transform.hasChanged = false;
        }

        #region 모양

        private void CeilingLightShape()
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, d = size.z;
            float rim = Mathf.Min(0.035f, size.y * 0.15f);
            var down = new Vector3(0f, 0f, -1f);
            // 밑면: 가운데 빛나는 판과 둘레 테
            QuadUv(new Vector3(hx - rim, hy - rim, 0f), new Vector3(-hx + rim, hy - rim, 0f), new Vector3(-hx + rim, -hy + rim, 0f),
                new Vector3(hx - rim, -hy + rim, 0f), Face, 0f, 1f, 0f, 1f, down, glow);
            QuadUv(new Vector3(hx, hy, 0f), new Vector3(-hx, hy, 0f), new Vector3(-hx, hy - rim, 0f), new Vector3(hx, hy - rim, 0f), Trim, 0f, 1f, 0f, 0.1f, down);
            QuadUv(new Vector3(hx, -hy + rim, 0f), new Vector3(-hx, -hy + rim, 0f), new Vector3(-hx, -hy, 0f), new Vector3(hx, -hy, 0f), Trim, 0f, 1f, 0f, 0.1f, down);
            QuadUv(new Vector3(hx, hy - rim, 0f), new Vector3(hx - rim, hy - rim, 0f), new Vector3(hx - rim, -hy + rim, 0f), new Vector3(hx, -hy + rim, 0f), Trim, 0f, 0.1f, 0f, 1f, down);
            QuadUv(new Vector3(-hx + rim, hy - rim, 0f), new Vector3(-hx, hy - rim, 0f), new Vector3(-hx, -hy + rim, 0f), new Vector3(-hx + rim, -hy + rim, 0f), Trim, 0f, 0.1f, 0f, 1f, down);
            // 옆면
            Side(new Vector3(-hx, hy, 0f), new Vector3(hx, hy, 0f), d, Vector3.up);
            Side(new Vector3(hx, -hy, 0f), new Vector3(-hx, -hy, 0f), d, Vector3.down);
            Side(new Vector3(hx, hy, 0f), new Vector3(hx, -hy, 0f), d, Vector3.right);
            Side(new Vector3(-hx, -hy, 0f), new Vector3(-hx, hy, 0f), d, Vector3.left);
        }

        private void Side(Vector3 a, Vector3 b, float height, Vector3 normal) =>
            QuadUv(a, b, b + Vector3.forward * height, a + Vector3.forward * height, Body, 0f, 1f, 0f, 1f, normal);

        private void CylinderShape()
        {
            float r = size.x * 0.5f, h = size.z;
            float hb = h * Mathf.Clamp01(shoulder.x), hs = Mathf.Lerp(hb, h, 0.72f), rn = r * Mathf.Clamp(shoulder.y, 0.05f, 1f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides, am = (a0 + a1) * 0.5f;
                Vector3 d0 = new(Mathf.Cos(a0), Mathf.Sin(a0), 0f), d1 = new(Mathf.Cos(a1), Mathf.Sin(a1), 0f), dm = new(Mathf.Cos(am), Mathf.Sin(am), 0f);
                float u0 = i / (float)sides, u1 = (i + 1) / (float)sides;
                // 몸통
                QuadUv(d0 * r, d1 * r, d1 * r + Vector3.forward * hb, d0 * r + Vector3.forward * hb, Body, u0, u1, 0f, 1f, dm);
                // 어깨: 바깥과 위를 같이 본다
                Vector3 slope = new Vector3(dm.x * (hs - hb), dm.y * (hs - hb), r - rn).normalized;
                QuadUv(d0 * r + Vector3.forward * hb, d1 * r + Vector3.forward * hb, d1 * rn + Vector3.forward * hs, d0 * rn + Vector3.forward * hs,
                    Trim, u0, u1, 0f, 1f, slope);
                // 목과 꼭지
                QuadUv(d0 * rn + Vector3.forward * hs, d1 * rn + Vector3.forward * hs, d1 * rn + Vector3.forward * h, d0 * rn + Vector3.forward * h,
                    Lid, u0, u1, 0f, 0.6f, dm);
                TriUv(Vector3.forward * h, d0 * rn + Vector3.forward * h, d1 * rn + Vector3.forward * h,
                    Lid, new Vector2(0.5f, 0.8f), new Vector2(u0, 0.65f), new Vector2(u1, 0.65f), Vector3.forward);
            }
        }

        private void AFrameShape()
        {
            float hx = size.x * 0.5f, foot = size.y * 0.5f, top = Mathf.Min(0.02f, foot * 0.3f), h = size.z;
            // 앞판: 앞(+y)에서 보면 왼쪽이 +x
            Vector3 a = new(hx, foot, 0f), b = new(-hx, foot, 0f), c = new(-hx, top, h), d = new(hx, top, h);
            Vector3 front = Vector3.Cross(b - a, d - a).normalized;
            if (front.y < 0f) front = -front;
            QuadUv(a, b, c, d, Face, 0f, 1f, 0f, 1f, front, glow);
            QuadUv(b, a, d, c, Body, 0f, 1f, 0f, 1f, -front);
            // 뒤판: 뒤(-y)에서 보면 왼쪽이 -x
            a = new Vector3(-hx, -foot, 0f);
            b = new Vector3(hx, -foot, 0f);
            c = new Vector3(hx, -top, h);
            d = new Vector3(-hx, -top, h);
            Vector3 back = new(front.x, -front.y, front.z);
            QuadUv(a, b, c, d, Face, 0f, 1f, 0f, 1f, back, glow);
            QuadUv(b, a, d, c, Body, 0f, 1f, 0f, 1f, -back);
            // 꼭대기 손잡이
            QuadUv(new Vector3(hx, top, h), new Vector3(-hx, top, h), new Vector3(-hx, -top, h), new Vector3(hx, -top, h), Trim, 0f, 1f, 0f, 1f, Vector3.forward);
        }

        private void ShadeShape()
        {
            float rb = size.x * 0.5f, rt = size.y * 0.5f, h = size.z;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides, am = (a0 + a1) * 0.5f;
                Vector3 d0 = new(Mathf.Cos(a0), Mathf.Sin(a0), 0f), d1 = new(Mathf.Cos(a1), Mathf.Sin(a1), 0f), dm = new(Mathf.Cos(am), Mathf.Sin(am), 0f);
                float u0 = i / (float)sides, u1 = (i + 1) / (float)sides;
                Vector3 outward = new Vector3(dm.x * h, dm.y * h, rb - rt).normalized;
                Vector3 p0 = d0 * rb, p1 = d1 * rb, p2 = d1 * rt + Vector3.forward * h, p3 = d0 * rt + Vector3.forward * h;
                QuadUv(p0, p1, p2, p3, Body, u0, u1, 0f, 1f, outward);
                QuadUv(p1, p0, p3, p2, Face, u1, u0, 0f, 1f, -outward, glow);
                TriUv(Vector3.forward * h, p3, p2, Lid, new Vector2(0.5f, 0.5f), new Vector2(u0, 1f), new Vector2(u1, 1f), Vector3.forward);
            }
        }

        #endregion

        #region 면

        // 네 점 면 (a 왼쪽 아래, b 오른쪽 아래, c 오른쪽 위, d 왼쪽 위). 칸 안의 [u0,u1]×[v0,v1]을 붙인다.
        private void QuadUv(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect region, float u0, float u1, float v0, float v1, Vector3 normal,
            float tint = BodyTint)
        {
            Vector3 n = normal.normalized;
            int i = _v.Count;
            Add(a, n, Region(region, u0, v0), tint);
            Add(b, n, Region(region, u1, v0), tint);
            Add(c, n, Region(region, u1, v1), tint);
            Add(d, n, Region(region, u0, v1), tint);
            _tri.Add(i);
            _tri.Add(i + 1);
            _tri.Add(i + 2);
            _tri.Add(i);
            _tri.Add(i + 2);
            _tri.Add(i + 3);
        }

        private void TriUv(Vector3 a, Vector3 b, Vector3 c, Rect region, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 normal)
        {
            int i = _v.Count;
            Add(a, normal, Region(region, ua.x, ua.y), BodyTint);
            Add(b, normal, Region(region, ub.x, ub.y), BodyTint);
            Add(c, normal, Region(region, uc.x, uc.y), BodyTint);
            _tri.Add(i);
            _tri.Add(i + 1);
            _tri.Add(i + 2);
        }

        private Vector2 Region(Rect region, float u, float v) =>
            new(region.x + _inset + Mathf.Clamp01(u) * (region.width - 2f * _inset),
                region.y + _inset + Mathf.Clamp01(v) * (region.height - 2f * _inset));

        private void Add(Vector3 p, Vector3 normal, Vector2 uv, float tint)
        {
            _v.Add(p);
            _n.Add(normal);
            _uv.Add(uv);
            _tint.Add(tint);
        }

        // -x 쪽 윗모서리를 축(로컬 y)으로 돌린다.
        private void Tilt()
        {
            var pivot = new Vector3(-size.x * 0.5f, 0f, size.z);
            Quaternion turn = Quaternion.AngleAxis(tilt, Vector3.up);
            // 로컬 y축(가로)을 축으로 돌리면 x와 z(높이)가 섞인다.
            for (int i = 0; i < _v.Count; i++)
            {
                _v[i] = pivot + turn * (_v[i] - pivot);
                _n[i] = turn * _n[i];
            }
        }

        // 로컬 정점(미터)을 월드로 옮겨 RaycastMesh2D에 넣는다.
        private void Upload()
        {
            int count = _v.Count;
            _mesh.Allocate(count, _tri.ToArray(), _uv.ToArray());
            Vector3 scale = transform.lossyScale;
            float sx = Mathf.Abs(scale.x) / Mpu, sy = Mathf.Abs(scale.y) / Mpu, sz = (Mathf.Abs(scale.x) + Mathf.Abs(scale.y)) * 0.5f / Mpu;
            Vector2 right = transform.right, up = transform.up, origin = transform.position;
            Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _v[i];
                Vector2 world = origin + right * (p.x * sx) + up * (p.y * sy);
                float z = elevation / Mpu + p.z * sz;
                _mesh.Vertices[i] = new Vector3(world.x, world.y, z);
                Vector3 n = _n[i];
                Vector2 nw = right * n.x + up * n.y;
                _mesh.Normals[i] = new Vector3(nw.x, nw.y, n.z);
                _mesh.Tint[i] = _tint[i];
                min = Vector2.Min(min, world);
                max = Vector2.Max(max, world);
                low = Mathf.Min(low, z);
                high = Mathf.Max(high, z);
            }
            Vector2 center = (min + max) * 0.5f;
            _mesh.BoundsCenter = new Vector3(center.x, center.y, (low + high) * 0.5f);
            _mesh.BoundsRadius = (max - min).magnitude * 0.5f + 0.02f;
            _mesh.MinZ = low;
            _mesh.MaxZ = high;
        }

        #endregion
    }
}
