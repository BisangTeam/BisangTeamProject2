using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 뇌의 지도 (2026-12-04). 석민의 미니맵(TileMiniMap) 자리에 대신 그린다.
    //  · 가 본 곳만이 아니라 주변 평면 전체를 그린다. 가 본 곳(MiniMapFog)은 밝게, 아직 안 가 본 곳은 흐리게.
    //  · 뇌에 피가 많을수록 넓게 보인다 (MineMap.ViewSize, 0.6~3). 축척은 그대로 두고 보이는 둥근 범위만 넓어진다.
    //  · 뇌에 피가 더 차면 더 많은 것이 떠오른다: 문(잠긴 문은 붉게)과 환풍구 → 숨을 사물함 → 남은 혈액팩.
    //  · 환풍구(2026-12-05): 천장 덕트가 지나는 길을 호박색 띠로, 기어 들어갈 수 있는 입구를 노란 칸, 철창(내다보기만)을 주황 칸으로 그린다.
    //    입구는 어두운 테두리를 둘러 밝은 바닥 위에서도 보인다. 문과 같은 때(ventsFrom)부터 보인다.
    //  · 플레이어는 가운데 화살표. 북쪽이 위다. 피가 바닥나면 BrainModule이 미니맵째 끈다.
    // 덕트 안에서는 VentMap이 이 그래픽을 끄고 덕트 지도를 대신 그린다.
    public sealed class BrainMap : MaskableGraphic
    {
        [SerializeField] private MiniMapFog fog;
        [SerializeField] private MineMap zoom;
        [SerializeField] private Transform player;
        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap walls;
        [Tooltip("천장 덕트. 비워 두면 씬의 VentNetwork를 쓴다")]
        [SerializeField] private VentNetwork vents;

        [Header("보이는 범위")]
        [Tooltip("한 칸의 크기 (캔버스 단위). 게임 화면은 1/4로 줄어 그려진다")]
        [SerializeField, Min(4f)] private float cellSize = 16f;
        [Tooltip("보이는 반지름(칸) = base + ViewSize × perView")]
        [SerializeField, Min(0f)] private float baseRadius = 1.5f;
        [SerializeField, Min(0f)] private float perView = 2f;

        [Header("뇌의 피(ViewSize)가 이만큼 넘으면 보이는 것")]
        [SerializeField] private float doorsFrom = 0.6f;
        [Tooltip("환풍구 덕트와 입구")]
        [SerializeField] private float ventsFrom = 0.6f;
        [SerializeField] private float hidingFrom = 0.9f;
        [SerializeField] private float suppliesFrom = 1.5f;

        // 석민의 미니맵과 같은 색을 바탕으로, 안 가 본 곳은 어둡게. 반투명이면 디더링에서 뒤 화면 색과 섞여 보라색이 되므로 불투명으로 그린다.
        private static readonly Color32 FloorSeen = new(185, 199, 196, 255);
        private static readonly Color32 FloorUnseen = new(104, 118, 116, 255);
        private static readonly Color32 WallSeen = new(58, 68, 69, 255);
        private static readonly Color32 WallUnseen = new(30, 35, 36, 255);
        private static readonly Color32 DoorC = new(214, 196, 150, 245);
        private static readonly Color32 LockedC = new(176, 64, 52, 250);
        private static readonly Color32 HideC = new(110, 150, 220, 255);
        // 환풍구: 덕트 길은 호박색 띠(가 보지 않은 곳은 어둡게), 들어가는 입구는 노랑, 철창은 주황. 초록은 플레이어 칸이 쓴다.
        // 바닥(회청색)·벽(짙은 회색)·문(베이지)·잠긴 문(붉은 띠)·사물함(파랑) 어느 것과도 겹치지 않는 색이다.
        private static readonly Color32 DuctSeen = new(222, 160, 58, 255);
        private static readonly Color32 DuctUnseen = new(150, 108, 44, 255);
        private static readonly Color32 VentEdgeC = new(36, 26, 12, 255);
        private static readonly Color32 VentC = new(255, 222, 96, 255);
        private static readonly Color32 VentBarsC = new(255, 118, 64, 255);
        private static readonly Color32 BloodC = new(205, 40, 44, 255);
        private static readonly Color32 MeC = new(22, 62, 45, 255);
        // 석민의 미니맵처럼 플레이어 칸은 밝은 초록으로 깔고 그 위에 화살표
        private static readonly Color32 MeCellC = new(105, 255, 157, 255);

        private enum Kind : byte { Void, Floor, Wall }

        private Kind[] _cells;
        private BoundsInt _bounds;
        private readonly List<(Vector2 at, bool alongX, RaycastDoor2D door)> _doors = new();
        private readonly List<Vector2> _hides = new();
        private readonly List<(Vector2 at, VentMouth mouth)> _vents = new();
        // 덕트 칸 가운데 (타일 칸 좌표). 덕트 칸은 타일 반 칸이라 이어 그리면 한 줄 띠가 된다.
        private readonly List<Vector2> _ducts = new();
        private float _ductHalf;
        private readonly List<(Vector2 at, SupplyPickup supply)> _supplies = new();
        private Vector2 _me, _facing;
        private float _radius, _view, _nextRefresh;
        private bool _ready;

        // VentMap과 같은 까닭: CanvasRenderer 없이 씬에 들어 있으면 그리지 않는 일이 있었다.
        protected override void Awake()
        {
            if (!TryGetComponent(out CanvasRenderer _)) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            if (!Application.isPlaying) return;
            CacheGrid();
            CacheMarkers();
            _ready = _cells != null;
        }

        private void LateUpdate()
        {
            if (!_ready || player == null || zoom == null) return;
            Vector2 me = ToCell(player.position);
            Vector2 facing = ((Vector2)floor.transform.InverseTransformDirection(player.up)).normalized;
            float view = zoom.ViewSize;
            float radius = view <= 0f ? 0f : baseRadius + view * perView;
            bool due = Time.unscaledTime >= _nextRefresh;
            if (!due && (me - _me).sqrMagnitude < 0.0004f && (facing - _facing).sqrMagnitude < 0.0001f &&
                Mathf.Approximately(radius, _radius)) return;
            if (due) _nextRefresh = Time.unscaledTime + 0.2f;
            _me = me;
            _facing = facing;
            _radius = radius;
            _view = view;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_ready || _radius <= 0f) return;
            Vector2 centre = rectTransform.rect.center;
            int reach = Mathf.CeilToInt(_radius) + 1;
            var origin = new Vector2Int(Mathf.FloorToInt(_me.x), Mathf.FloorToInt(_me.y));

            for (int y = -reach; y <= reach; y++)
            for (int x = -reach; x <= reach; x++)
            {
                var cell = new Vector3Int(origin.x + x, origin.y + y, 0);
                Kind kind = KindAt(cell);
                if (kind == Kind.Void) continue;
                Vector2 mid = new(cell.x + 0.5f, cell.y + 0.5f);
                float edge = Edge(mid);
                if (edge <= 0f) continue;
                float seen = fog != null && fog.TryGetBrightness(cell, out float light) ? light : 0f;
                Color tint = kind == Kind.Wall
                    ? Color.Lerp(WallUnseen, WallSeen, seen)
                    : Color.Lerp(FloorUnseen, FloorSeen, seen);
                tint.a *= edge;
                Quad(mesh, Place(mid, centre), new Vector2(cellSize, cellSize) * 0.5f, 0f, tint);
            }

            // 덕트 길은 바닥·벽 위, 문 아래에 깐다 (천장 위를 지나는 길이라 문보다 흐린 자리에 둔다).
            if (_view >= ventsFrom)
                foreach (Vector2 at in _ducts)
                {
                    if (Mathf.Abs(at.x - _me.x) > _radius + 1f || Mathf.Abs(at.y - _me.y) > _radius + 1f) continue;
                    float edge = Edge(at);
                    if (edge <= 0f) continue;
                    var tile = new Vector3Int(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), 0);
                    float seen = fog != null && fog.TryGetBrightness(tile, out float light) ? light : 0f;
                    Color tint = Color.Lerp(DuctUnseen, DuctSeen, seen);
                    tint.a *= edge;
                    Quad(mesh, Place(at, centre), new Vector2(_ductHalf, _ductHalf), 0f, tint);
                }

            if (_view >= doorsFrom)
                foreach (var (at, alongX, door) in _doors)
                {
                    if (door == null || !door.isActiveAndEnabled || door.TargetOpen) continue;
                    float edge = Edge(at);
                    if (edge <= 0f) continue;
                    Color tint = door.CanToggle ? DoorC : LockedC;
                    tint.a *= edge;
                    var half = new Vector2(cellSize * 0.46f, cellSize * 0.16f);
                    Quad(mesh, Place(at, centre), alongX ? half : new Vector2(half.y, half.x), 0f, tint);
                }

            // 환풍구 입구: 어두운 테두리 위에 노란(들어가는 곳)·주황(철창) 칸. 문 위에 그려 가려지지 않게 한다.
            if (_view >= ventsFrom)
                foreach (var (at, mouth) in _vents)
                {
                    if (mouth == null) continue;
                    Marker(mesh, at, centre, VentEdgeC, 0.38f, 0f);
                    Marker(mesh, at, centre, mouth.Barred ? VentBarsC : VentC, 0.26f, 0f);
                }

            if (_view >= hidingFrom)
                foreach (Vector2 at in _hides) Marker(mesh, at, centre, HideC, 0.22f, 0f);

            if (_view >= suppliesFrom)
                foreach (var (at, supply) in _supplies)
                    if (supply != null && supply.CanInteract) Marker(mesh, at, centre, BloodC, 0.15f, 45f);

            DrawHeading(mesh, centre);
        }

        // 둥근 범위 가장자리에서 한 칸에 걸쳐 흐려진다
        private float Edge(Vector2 cellPoint)
        {
            float d = Vector2.Distance(cellPoint, _me);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d - (_radius - 1f)));
        }

        private Vector2 Place(Vector2 cellPoint, Vector2 centre) => centre + (cellPoint - _me) * cellSize;

        // 귀로 들은 자리(VentMap)를 이 지도 위에 얹을 때 쓴다. 지도 가운데(플레이어)에서 떨어진 캔버스 거리와,
        // 둥근 범위 가장자리에서 흐려지는 정도(0이면 범위 밖).
        public bool TryMapOffset(Vector3 world, out Vector2 offset, out float fade)
        {
            offset = default;
            fade = 0f;
            if (!_ready || floor == null || player == null || _radius <= 0f) return false;
            Vector2 cell = ToCell(world), me = ToCell(player.position);
            offset = (cell - me) * cellSize;
            float d = Vector2.Distance(cell, me);
            fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d - (_radius - 1f)));
            return fade > 0f;
        }

        // 한 칸(타일)의 캔버스 크기
        public float CellSize => cellSize;

        private void Marker(VertexHelper mesh, Vector2 at, Vector2 centre, Color32 color, float size, float angle)
        {
            float edge = Edge(at);
            if (edge <= 0f) return;
            Color tint = color;
            tint.a *= edge;
            Quad(mesh, Place(at, centre), new Vector2(cellSize, cellSize) * size, angle, tint);
        }

        private static void Quad(VertexHelper mesh, Vector2 mid, Vector2 half, float angle, Color tint)
        {
            Vector2 ax = Vector2.right, ay = Vector2.up;
            if (angle != 0f)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, angle);
                ax = q * ax;
                ay = q * ay;
            }
            ax *= half.x;
            ay *= half.y;
            int first = mesh.currentVertCount;
            mesh.AddVert(mid - ax - ay, tint, Vector2.zero);
            mesh.AddVert(mid - ax + ay, tint, Vector2.zero);
            mesh.AddVert(mid + ax + ay, tint, Vector2.zero);
            mesh.AddVert(mid + ax - ay, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void DrawHeading(VertexHelper mesh, Vector2 centre)
        {
            Vector2 facing = _facing.sqrMagnitude > 0.0001f ? _facing : Vector2.up;
            float size = cellSize;
            Quad(mesh, centre, new Vector2(size, size) * 0.42f, 0f, MeCellC);
            Vector2 nose = centre + facing * (size * 0.48f);
            Vector2 tail = centre - facing * (size * 0.3f);
            Vector2 wing = Vector2.Perpendicular(facing) * (size * 0.3f);
            int first = mesh.currentVertCount;
            mesh.AddVert(nose, MeC, Vector2.zero);
            mesh.AddVert(tail - wing, MeC, Vector2.zero);
            mesh.AddVert(tail + wing, MeC, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private Vector2 ToCell(Vector3 world)
        {
            Vector3 local = floor.WorldToLocal(world);
            Vector3 size = floor.cellSize;
            return new Vector2(local.x / size.x, local.y / size.y);
        }

        private Kind KindAt(Vector3Int cell)
        {
            if (!_bounds.Contains(cell)) return Kind.Void;
            return _cells[(cell.y - _bounds.yMin) * _bounds.size.x + (cell.x - _bounds.xMin)];
        }

        // 바닥·벽 타일은 움직이지 않으니 처음에 한 번 읽어 둔다
        private void CacheGrid()
        {
            if (floor == null || walls == null) return;
            floor.CompressBounds();
            walls.CompressBounds();
            BoundsInt a = floor.cellBounds, b = walls.cellBounds;
            var min = Vector3Int.Min(a.min, b.min);
            var max = Vector3Int.Max(a.max, b.max);
            _bounds = new BoundsInt(min.x, min.y, 0, max.x - min.x, max.y - min.y, 1);
            _cells = new Kind[_bounds.size.x * _bounds.size.y];
            for (int y = _bounds.yMin; y < _bounds.yMax; y++)
            for (int x = _bounds.xMin; x < _bounds.xMax; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                Kind kind = walls.HasTile(cell) ? Kind.Wall : floor.HasTile(cell) ? Kind.Floor : Kind.Void;
                _cells[(y - _bounds.yMin) * _bounds.size.x + (x - _bounds.xMin)] = kind;
            }
        }

        private void CacheMarkers()
        {
            if (floor == null) return;
            foreach (RaycastDoor2D door in FindObjectsByType<RaycastDoor2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Vector2 at = ToCell(door.transform.position);
                var cell = new Vector3Int(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y), 0);
                // 양옆(동서)이 벽이면 문은 동서로 놓인 벽 줄에 있다
                bool alongX = KindAt(cell + Vector3Int.left) == Kind.Wall || KindAt(cell + Vector3Int.right) == Kind.Wall;
                if (KindAt(cell + Vector3Int.up) == Kind.Wall && KindAt(cell + Vector3Int.down) == Kind.Wall) alongX = false;
                _doors.Add((new Vector2(cell.x + 0.5f, cell.y + 0.5f), alongX, door));
            }
            foreach (HidingSpot2D spot in FindObjectsByType<HidingSpot2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (spot.Type != HidingSpotType.Cabinet) continue;
                Transform body = spot.transform.parent != null ? spot.transform.parent : spot.transform;
                _hides.Add(ToCell(body.position));
            }
            foreach (VentMouth mouth in FindObjectsByType<VentMouth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                _vents.Add((ToCell(mouth.transform.position), mouth));
            CacheDucts();
            foreach (SupplyPickup supply in FindObjectsByType<SupplyPickup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                _supplies.Add((ToCell(supply.transform.position), supply));
        }

        // 덕트(철망 칸 포함, 입구 칸 제외: 입구는 따로 그린다) 칸 가운데를 타일 칸 좌표로 읽어 둔다.
        private void CacheDucts()
        {
            if (vents == null) vents = VentNetwork.Instance != null ? VentNetwork.Instance : FindAnyObjectByType<VentNetwork>();
            if (vents == null || !vents.Ready) return;
            Vector3 tile = floor.cellSize;
            _ductHalf = cellSize * 0.5f * vents.CellSize / Mathf.Max(0.01f, tile.x);
            for (int y = 0; y < vents.Height; y++)
            for (int x = 0; x < vents.Width; x++)
            {
                VentNetwork.Cell kind = vents.At(x, y);
                if (kind is VentNetwork.Cell.Duct or VentNetwork.Cell.Grate)
                    _ducts.Add(ToCell(vents.Center(new Vector2Int(x, y))));
            }
        }
    }
}
