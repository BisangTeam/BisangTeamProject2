using System.Collections.Generic;
using Hyunwoo.HumanBodySystem;
using Jun.Enemies;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 환풍구 안에서 쓰는 뇌의 지도. 덕트에 들어가면 평소 미니맵(석민의 TileMiniMap) 자리에 대신 그린다.
    //  · 뇌에 피가 많을수록 넓게 보인다 (평소 미니맵과 같은 MineMap.ViewSize). 피가 없으면 BrainModule이 미니맵째 끈다.
    //  · 아래층 방 벽은 흐리게, 덕트는 밝게, 철망은 노랗게, 방으로 내려가는 구멍은 초록 점, 내다보기만 하는 철창은 주황 점으로.
    //  · 귀: 07이 걷거나 으르렁대면 그 자리에서 붉은 고리가 퍼진다. 귀에 피가 적으면 들리는 거리가 줄고 자리가 흐트러진다.
    public sealed class VentMap : MaskableGraphic
    {
        [SerializeField] private VentNetwork network;
        [SerializeField] private Transform player;
        [SerializeField] private MineMap zoom;
        [Tooltip("덕트에 있는 동안 숨기는 평소 미니맵")]
        [SerializeField] private Graphic normalMap;
        [SerializeField] private Tilemap walls;

        [Header("귀로 듣는 07")]
        [SerializeField] private EarModule ear;
        [SerializeField] private TemporaryMonsterAI monster;
        [Tooltip("귀에 피가 넉넉할 때 07의 걸음이 들리는 거리 (유닛)")]
        [SerializeField, Min(1f)] private float hearRange = 9f;
        [Tooltip("귀의 피가 이만큼 이상이면 다 들린다")]
        [SerializeField, Min(1f)] private float fullEarBlood = 40f;

        private struct Ping
        {
            public Vector2 At;
            public float Born, Strength;
        }

        // 평소 미니맵(TileMiniMap)과 같은 벽 색. 덕트 밑 방은 어둡게 깔아 덕트가 도드라지게 한다.
        private static readonly Color32 WallC = new(97, 113, 114, 245);
        private static readonly Color32 RoomC = new(24, 30, 32, 245);
        private static readonly Color32 DuctC = new(185, 199, 196, 235);
        private static readonly Color32 GrateC = new(226, 205, 130, 240);
        private static readonly Color32 MouthC = new(105, 255, 157, 255);
        // 철창 (내려가지 못하고 내다보기만 하는 구멍)
        private static readonly Color32 BarsC = new(255, 150, 92, 255);
        private static readonly Color32 MeC = new(22, 62, 45, 255);
        private static readonly Color32 PingC = new(255, 72, 60, 255);

        private readonly List<Ping> _pings = new();
        private Vector2 _lastMonster;
        private float _stepDue;
        private bool _wasInside;

        // CanvasRenderer 없이 씬에 들어 있으면 Graphic이 나중에 붙이려다 죽은 참조를 쥔 채로 남아
        // 그 뒤로 그리지 않았다 (뇌에 피를 채워도 덕트 지도가 안 뜨던 까닭). Graphic이 찾기 전에 미리 붙여 둔다.
        protected override void Awake()
        {
            if (!TryGetComponent(out CanvasRenderer _)) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            if (monster != null) monster.StateChanged += OnMonsterState;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (monster != null) monster.StateChanged -= OnMonsterState;
        }

        private void LateUpdate()
        {
            bool inside = VentCrawler.Inside;
            if (inside != _wasInside)
            {
                _wasInside = inside;
                if (normalMap != null) normalMap.enabled = !inside;
                _pings.Clear();
                SetVerticesDirty();
            }
            if (!inside) return;
            ListenForSteps();
            for (int i = _pings.Count - 1; i >= 0; i--)
                if (Time.time - _pings[i].Born > 1.6f) _pings.RemoveAt(i);
            SetVerticesDirty();
        }

        // 07의 걸음. 걷는 동안 걸음마다 한 번씩 들린다.
        private void ListenForSteps()
        {
            if (monster == null || !monster.isActiveAndEnabled)
            {
                _stepDue = 0f;
                return;
            }
            Vector2 at = monster.transform.position;
            float moved = (at - _lastMonster).magnitude;
            _lastMonster = at;
            if (moved > 1f || Time.deltaTime <= 0f) return;
            float speed = moved / Time.deltaTime;
            if (speed < 0.15f) return;
            _stepDue += Time.deltaTime;
            float interval = monster.Hunting ? 0.3f : 0.62f;
            if (_stepDue < interval) return;
            _stepDue = 0f;
            Hear(at, monster.Hunting ? 1.2f : 0.8f);
        }

        private void OnMonsterState(TemporaryMonsterAI.State before, TemporaryMonsterAI.State after)
        {
            if (!VentCrawler.Inside || monster == null) return;
            // 으르렁거림·포효는 더 멀리서도 들린다.
            if (after is TemporaryMonsterAI.State.Chase or TemporaryMonsterAI.State.Notice or TemporaryMonsterAI.State.Search)
                Hear(monster.transform.position, 1.8f);
        }

        private void Hear(Vector2 at, float loudness)
        {
            if (player == null) return;
            float earShare = ear != null ? Mathf.Clamp01(ear.BloodGauge / fullEarBlood) : 1f;
            if (earShare <= 0.02f) return;
            float range = hearRange * earShare * loudness;
            if (Vector2.Distance(at, player.position) > range) return;
            // 귀가 흐릴수록 들린 자리가 어긋난다.
            Vector2 blur = Random.insideUnitCircle * (1f - earShare) * 1.6f;
            _pings.Add(new Ping { At = at + blur, Born = Time.time, Strength = Mathf.Lerp(0.35f, 1f, earShare) });
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!VentCrawler.Inside || network == null || !network.Ready || player == null) return;
            Rect rect = rectTransform.rect;
            float reach = Mathf.Clamp(zoom != null ? zoom.ViewSize * 2f : 4f, 1.5f, 12f) + 0.5f;
            float scale = Mathf.Min(rect.width, rect.height) / (2f * reach);
            Vector2 me = player.position;

            // 아래층: 어두운 바닥을 빈틈없이 깔고 그 위에 벽을 평소 미니맵 색으로. 덕트 안 화면이 밝아도 지도가 묻히지 않는다.
            if (walls != null)
            {
                int r = Mathf.CeilToInt(reach);
                var c = new Vector2Int(Mathf.FloorToInt(me.x), Mathf.FloorToInt(me.y));
                for (int pass = 0; pass < 2; pass++)
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    var cell = new Vector3Int(c.x + x, c.y + y, 0);
                    var at = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
                    if (pass == 0) Quad(mesh, rect, scale, me, at, 0.5f, RoomC, 1.04f);
                    else if (walls.HasTile(cell)) Quad(mesh, rect, scale, me, at, 0.5f, WallC);
                }
            }

            // 덕트
            float size = network.CellSize;
            int vr = Mathf.CeilToInt(reach / size);
            Vector2Int vc = network.CellOf(me);
            for (int y = -vr; y <= vr; y++)
            for (int x = -vr; x <= vr; x++)
            {
                var cell = new Vector2Int(vc.x + x, vc.y + y);
                VentNetwork.Cell kind = network.At(cell);
                if (kind == VentNetwork.Cell.Solid) continue;
                Vector2 at = network.Center(cell);
                if (Mathf.Abs(at.x - me.x) > reach || Mathf.Abs(at.y - me.y) > reach) continue;
                Quad(mesh, rect, scale, me, at, size * 0.5f, kind == VentNetwork.Cell.Grate ? GrateC : DuctC);
                if (kind != VentNetwork.Cell.Mouth) continue;
                VentMouth mouth = network.MouthAt(cell);
                Quad(mesh, rect, scale, me, at, size * 0.26f, mouth != null && mouth.Barred ? BarsC : MouthC);
            }

            // 들린 07
            foreach (Ping ping in _pings)
            {
                float age = Time.time - ping.Born;
                Color32 color = PingC;
                color.a = (byte)(255 * ping.Strength * Mathf.Clamp01(1f - age / 1.6f));
                Ring(mesh, rect, scale, me, ping.At, 0.15f + age * 0.75f, Mathf.Max(1.2f, scale * 0.06f), color);
                if (age < 0.4f) Quad(mesh, rect, scale, me, ping.At, 0.12f, color);
            }

            // 나
            Vector2 forward = player.up;
            Vector2 centre = rect.center;
            float s = Mathf.Max(3f, scale * 0.45f);
            Vector2 nose = centre + forward * s, tail = centre - forward * (s * 0.6f);
            Vector2 wing = Vector2.Perpendicular(forward) * (s * 0.55f);
            int first = mesh.currentVertCount;
            mesh.AddVert(nose, MeC, Vector2.zero);
            mesh.AddVert(tail - wing, MeC, Vector2.zero);
            mesh.AddVert(tail + wing, MeC, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private static Vector2 ToRect(Rect rect, float scale, Vector2 me, Vector2 world) => rect.center + (world - me) * scale;

        private static void Quad(VertexHelper mesh, Rect rect, float scale, Vector2 me, Vector2 world, float half, Color32 color,
            float fill = 0.94f)
        {
            Vector2 mid = ToRect(rect, scale, me, world);
            float h = half * scale * fill;
            // 지도 테두리 밖으로 넘치는 부분은 잘라 낸다.
            float x0 = Mathf.Max(mid.x - h, rect.xMin), x1 = Mathf.Min(mid.x + h, rect.xMax);
            float y0 = Mathf.Max(mid.y - h, rect.yMin), y1 = Mathf.Min(mid.y + h, rect.yMax);
            if (x0 >= x1 || y0 >= y1) return;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x0, y0), color, Vector2.zero);
            mesh.AddVert(new Vector2(x0, y1), color, Vector2.zero);
            mesh.AddVert(new Vector2(x1, y1), color, Vector2.zero);
            mesh.AddVert(new Vector2(x1, y0), color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private static void Ring(VertexHelper mesh, Rect rect, float scale, Vector2 me, Vector2 world, float radius, float thickness,
            Color32 color)
        {
            Vector2 mid = ToRect(rect, scale, me, world);
            float outer = radius * scale, inner = Mathf.Max(0f, outer - thickness);
            const int sides = 14;
            int first = mesh.currentVertCount;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                mesh.AddVert(mid + d * outer, color, Vector2.zero);
                mesh.AddVert(mid + d * inner, color, Vector2.zero);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i * 2, b = first + ((i + 1) % sides) * 2;
                mesh.AddTriangle(a, b, b + 1);
                mesh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}
