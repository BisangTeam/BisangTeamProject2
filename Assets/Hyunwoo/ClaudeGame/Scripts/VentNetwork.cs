using System.Collections.Generic;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame
{
    // 천장 위를 지나는 환풍구 덕트. 맵과 같은 자리 위에 따로 있는 좁은 공간이다.
    //  · 한 칸은 0.5유닛(1.05m), 덕트 높이는 0.42유닛(0.88m). 바닥은 방 천장보다 조금 위(1.05)에 있다.
    //  · 칸 종류: 막힘 / 덕트 / 철망(바닥에 철망이 깔려 아래 방이 내려다보인다) / 구멍(방 벽 아래 환기구로 내려가는 곳).
    //  · 플레이어가 안에 들어오면 RaycastRenderer2D.SceneOverride로 방 대신 이 공간을 그린다.
    //    덕트 안은 거의 깜깜하다. 아래 방의 전등 빛이 철망과 구멍으로 새어 들어와 그 언저리만 보인다.
    //    철망 구멍으로는 아래 방 바닥이 보이고, 07이 그 밑을 지나가면 07도 보인다 (JUN의 07 그림을 덕트 바닥 깊이로 가린다).
    //  · 철창이 박힌 구멍(VentMouth.Barred)은 내려가는 통로가 없어 덕트 바닥 그대로 그리고, 그 앞에서 방을 내다본다 (VentCrawler).
    //  · 덕트 바닥에 쪽지·핏자국(VentNote)을 그린다.
    //  · 방에서 올려다보면 철망 칸 자리의 천장에 철망이 보인다 (RaycastRenderer2D.CeilingOverlay).
    // 칸 배열과 구멍 목록은 IntroBuilder.Vents가 굽는다.
    [DefaultExecutionOrder(-30)]
    public sealed class VentNetwork : MonoBehaviour, IRaycastSceneOverride, IRaycastCeilingOverlay
    {
        public enum Cell : byte
        {
            Solid,
            Duct,
            Grate,
            Mouth
        }

        [SerializeField] private RaycastRenderer2D view;

        [Header("칸 (빌더가 굽는다)")]
        [SerializeField] private Vector2 origin;
        [SerializeField, Min(0.1f)] private float cellSize = 0.5f;
        [SerializeField] private int width, height;
        [SerializeField, HideInInspector] private byte[] cells;
        [SerializeField] private List<VentMouth> mouths = new();
        [Tooltip("덕트 바닥에 놓인 쪽지·핏자국")]
        [SerializeField] private List<VentNote> notes = new();
        [Tooltip("철망 구멍 너머로 보이는 아래 방의 빌보드 (07)")]
        [SerializeField] private List<RaycastSprite2D> seenBelow = new();

        [Header("높이 (방 바닥 기준, 벽 높이 1)")]
        [SerializeField] private float floorHeight = 1.05f;
        [SerializeField] private float ductHeight = 0.42f;
        [Tooltip("덕트 바닥에서 눈까지 (엎드려 기는 높이)")]
        [SerializeField] private float eyeHeight = 0.19f;

        [Header("그림 (Read/Write 켜야 한다)")]
        [SerializeField] private Texture2D wallTexture;
        [SerializeField] private Texture2D floorTexture;
        [SerializeField] private Texture2D ceilingTexture;
        [Tooltip("위에서 내려다본 바닥 철망. 알파 0인 곳이 구멍이다")]
        [SerializeField] private Texture2D grateTexture;
        [Tooltip("방 벽 환기구로 내려가는 구멍 (위에서 본 모습)")]
        [SerializeField] private Texture2D shaftTexture;
        [Tooltip("방에서 올려다본 천장 철망")]
        [SerializeField] private Texture2D grateFromBelow;

        [Header("빛")]
        [Tooltip("눈에 피가 없을 때 덕트 안 기본 밝기. 철망·구멍 언저리 말고는 거의 안 보인다")]
        [SerializeField, Range(0f, 0.5f)] private float ambient = 0.08f;
        [Tooltip("눈에 피가 가득할 때 덕트 안 기본 밝기. 눈의 피만큼 ambient에서 이 값으로 밝아진다 (어둠에 눈이 익는다)")]
        [SerializeField, Range(0f, 1f)] private float eyeAmbient = 0.7f;
        [Tooltip("눈에 피가 하나도 없어도 덕트 안에서는 눈의 피가 이 비율만큼 있는 것처럼 보인다. " +
                 "0.4면 앞쪽 바닥과 덕트 윤곽만 희미하게 보인다 (0.35는 거의 깜깜, 0.45는 바닥이 또렷하다. 2026-12-06 게임 화면으로 맞춤)")]
        [SerializeField, Range(0f, 0.6f)] private float blindSight = 0.4f;
        [Tooltip("아래 방 빛이 철망·구멍으로 새어 드는 세기")]
        [SerializeField, Range(0f, 3f)] private float leak = 1.1f;
        [SerializeField, Min(0.1f)] private float leakRadius = 1.4f;
        [Tooltip("철망 구멍으로 내려다보이는 방 바닥 밝기 배율")]
        [SerializeField, Range(0f, 2f)] private float roomBelowBrightness = 0.9f;
        [Tooltip("철망 구멍 너머 바닥을 구멍에서 얼마나 비껴 보이게 할지. 실제 시선대로면 바닥이 너무 멀어 어둠에 묻힌다")]
        [SerializeField, Range(0f, 2f)] private float holeParallax = 0.35f;
        [SerializeField, Min(1f)] private float maxDistance = 9f;

        private struct Source
        {
            public Vector2 At;
            public Cell Kind;
            public VentMouth Mouth;
        }

        private readonly List<Source> _sources = new();
        private readonly List<(Vector2 at, float strength)> _lit = new();
        private float _ambientNow;

        // EyeModule: 눈의 피가 0이면 EyeVisibility 0.27, 가득이면 1 (MinimumVisionRatio)
        private const float EyeVisibilityEmpty = 0.27f;
        private readonly RaycastMeshRenderer2D _meshes = new();
        private Color32[] _belowPixels;
        private int _grates;
        private Scene _wallScene;
        private PhysicsScene2D _wallPhysics;

        public static VentNetwork Instance { get; private set; }

        public bool Ready => cells != null && width > 0 && height > 0 && cells.Length == width * height;
        public float CellSize => cellSize;
        public float FloorHeight => floorHeight;
        public float DuctHeight => ductHeight;
        public float EyeHeight => eyeHeight;
        public IReadOnlyList<VentMouth> Mouths => mouths;
        public IReadOnlyList<VentNote> Notes => notes;
        public Vector2 Origin => origin;
        public int Width => width;
        public int Height => height;

        // 기어가는 몸짓이 넣는다. 눈높이를 조금 흔든다.
        public float Bob { get; set; }

        #region 굽기 (에디터)

        public void Setup(RaycastRenderer2D renderer, Vector2 gridOrigin, float size, int w, int h, byte[] data, List<VentMouth> list)
        {
            view = renderer;
            origin = gridOrigin;
            cellSize = size;
            width = w;
            height = h;
            cells = data;
            mouths = list ?? new List<VentMouth>();
        }

        public void SetTextures(Texture2D wall, Texture2D floor, Texture2D ceiling, Texture2D grate, Texture2D shaft, Texture2D below)
        {
            wallTexture = wall;
            floorTexture = floor;
            ceilingTexture = ceiling;
            grateTexture = grate;
            shaftTexture = shaft;
            grateFromBelow = below;
        }

        public void SetExtras(List<VentNote> floorItems, List<RaycastSprite2D> below)
        {
            notes = floorItems ?? new List<VentNote>();
            seenBelow = below ?? new List<RaycastSprite2D>();
        }

        #endregion

        private void Awake()
        {
            Instance = this;
            CollectSources();
        }

        private void OnEnable()
        {
            if (view != null && _grates > 0) view.CeilingOverlay = this;
        }

        private void OnDisable()
        {
            if (view == null) return;
            if (ReferenceEquals(view.CeilingOverlay, this)) view.CeilingOverlay = null;
            if (ReferenceEquals(view.SceneOverride, this)) view.SceneOverride = null;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_wallScene.IsValid() && _wallScene.isLoaded)
                SceneManager.UnloadSceneAsync(_wallScene);
        }

        private void CollectSources()
        {
            _sources.Clear();
            _grates = 0;
            _noteCount = 0;
            if (notes != null)
                foreach (VentNote note in notes)
                    if (note != null && note.Image != null) _noteCount++;
            if (!Ready) return;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var kind = (Cell)cells[y * width + x];
                if (kind != Cell.Grate) continue;
                _grates++;
                _sources.Add(new Source { At = Center(new Vector2Int(x, y)), Kind = Cell.Grate });
            }
            _windows.Clear();
            _mouthByCell.Clear();
            foreach (VentMouth mouth in mouths)
            {
                if (mouth == null) continue;
                _sources.Add(new Source { At = mouth.VentPoint, Kind = Cell.Mouth, Mouth = mouth });
                _mouthByCell.TryAdd(CellOf(mouth.VentPoint), mouth);
                // 철창 구멍: 방 쪽 덕트 끝 벽에 창살과 그 너머 방 불빛을 그린다.
                if (mouth.Barred) _windows[CellOf(mouth.VentPoint + (Vector2)mouth.transform.up * cellSize)] = mouth;
            }
            if (grateFromBelow != null && grateFromBelow.isReadable) _belowPixels = grateFromBelow.GetPixels32();
        }

        private readonly Dictionary<Vector2Int, VentMouth> _windows = new();
        private readonly Dictionary<Vector2Int, VentMouth> _mouthByCell = new();

        // 덕트 끝 벽에 보이는 철창. u, v는 벽면 안의 0~1. 창살 사이로 방 불빛이 보인다 (lit).
        private static bool BarsWindow(float u, float v, out Color32 color, out bool lit)
        {
            lit = false;
            color = default;
            if (v < 0.12f || v > 0.9f || u < 0.08f || u > 0.92f)
            {
                // 테두리
                if (v < 0.06f || v > 0.96f || u < 0.03f || u > 0.97f) return false;
                color = new Color32(44, 40, 36, 255);
                return true;
            }
            float k = (u - 0.08f) / 0.84f * 6f;
            float f = k - Mathf.Floor(k);
            if (f < 0.2f)
            {
                // 창살 (방 불빛을 등져 검게 보이고 한쪽 끝만 희미하게 빛난다)
                byte rim = (byte)(f < 0.05f ? 70 : 28);
                color = new Color32(rim, (byte)(rim - 3), (byte)(rim - 6), 255);
                lit = f < 0.05f;
                return true;
            }
            // 창살 사이: 아래 방 (멀리 바닥이 비친다)
            float glow = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(1f - Mathf.Abs(v - 0.45f) * 1.6f));
            color = new Color32((byte)(178 * glow), (byte)(168 * glow), (byte)(150 * glow), 255);
            lit = true;
            return true;
        }

        #region 칸 묻기

        public Vector2Int CellOf(Vector2 world) =>
            new(Mathf.FloorToInt((world.x - origin.x) / cellSize), Mathf.FloorToInt((world.y - origin.y) / cellSize));

        public Vector2 Center(Vector2Int cell) => origin + ((Vector2)cell + new Vector2(0.5f, 0.5f)) * cellSize;

        public Cell At(int x, int y) =>
            !Ready || x < 0 || y < 0 || x >= width || y >= height ? Cell.Solid : (Cell)cells[y * width + x];

        public Cell At(Vector2Int cell) => At(cell.x, cell.y);
        public Cell At(Vector2 world) => At(CellOf(world));
        public bool Open(Vector2 world) => At(world) != Cell.Solid;

        // 반지름 radius인 몸이 이 자리에 들어가는가 (네 모서리와 가운데가 모두 덕트 안)
        public bool Fits(Vector2 p, float radius) =>
            Open(p) && Open(p + new Vector2(radius, radius)) && Open(p + new Vector2(-radius, radius)) &&
            Open(p + new Vector2(radius, -radius)) && Open(p + new Vector2(-radius, -radius));

        public VentMouth NearestMouth(Vector2 p, float within)
        {
            VentMouth best = null;
            float bestDistance = within;
            foreach (VentMouth mouth in mouths)
            {
                if (mouth == null) continue;
                float d = Vector2.Distance(mouth.VentPoint, p);
                if (d > bestDistance) continue;
                bestDistance = d;
                best = mouth;
            }
            return best;
        }

        // 이 덕트 칸에 있는 구멍 (없으면 null)
        public VentMouth MouthAt(Vector2Int cell)
        {
            _mouthByCell.TryGetValue(cell, out VentMouth mouth);
            return mouth;
        }

        // 기록이 있는 쪽지 중 가장 가까운 것
        public VentNote NearestNote(Vector2 p, float within)
        {
            VentNote best = null;
            float bestDistance = within;
            foreach (VentNote note in notes)
            {
                if (note == null || note.Record == null) continue;
                float d = Vector2.Distance(note.At, p);
                if (d > bestDistance) continue;
                bestDistance = d;
                best = note;
            }
            return best;
        }

        // 구멍 칸에서 덕트가 이어지는 쪽 (들어온 직후 바라볼 방향)
        public Vector2 OpenDirection(Vector2 world)
        {
            Vector2Int c = CellOf(world);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            foreach (Vector2Int step in steps)
                if (At(c + step) != Cell.Solid) return step;
            return Vector2.up;
        }

        #endregion

        #region 방에서 올려다본 천장 철망

        public bool TryCeiling(Vector2 worldPoint, out Color32 color)
        {
            color = default;
            if (_belowPixels == null || _grates == 0) return false;
            float gx = (worldPoint.x - origin.x) / cellSize, gy = (worldPoint.y - origin.y) / cellSize;
            int x = Mathf.FloorToInt(gx), y = Mathf.FloorToInt(gy);
            if (x < 0 || y < 0 || x >= width || y >= height || cells[y * width + x] != (byte)Cell.Grate) return false;
            int tw = grateFromBelow.width, th = grateFromBelow.height;
            int tx = Mathf.Min((int)((gx - x) * tw), tw - 1);
            int ty = Mathf.Min((int)((gy - y) * th), th - 1);
            color = _belowPixels[ty * tw + tx];
            // 플레이어가 바로 위에 엎드려 있으면 철망 틈이 더 어둡다 (몸이 빛을 막는다)
            if (VentCrawler.Inside && VentCrawler.Instance != null &&
                (VentCrawler.Instance.Position - Center(new Vector2Int(x, y))).sqrMagnitude < cellSize * cellSize * 0.5f &&
                color.r + color.g + color.b < 120)
                color = new Color32((byte)(color.r / 3), (byte)(color.g / 3), (byte)(color.b / 3), 255);
            return color.a > 0;
        }

        #endregion

        #region 덕트 안 그리기

        public void Render(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting)
        {
            resources.Clear();
            if (!Ready) return;
            if (!_wallScene.IsValid()) BuildWalls();

            Color32[] wall = resources.GetTexturePixels(wallTexture);
            Color32[] floor = resources.GetTexturePixels(floorTexture);
            Color32[] ceiling = resources.GetTexturePixels(ceilingTexture);
            Color32[] grate = resources.GetTexturePixels(grateTexture);
            Color32[] shaft = resources.GetTexturePixels(shaftTexture);
            RaycastSurfaceMap roomMap = this.view != null ? this.view.FloorMap : null;
            roomMap?.Resolve(resources);
            Texture2D roomTexture = this.view != null ? this.view.FloorTexture : null;
            Color32[] roomPixels = resources.GetTexturePixels(roomTexture);
            float roomTile = this.view != null ? Mathf.Max(0.01f, this.view.SurfaceTileSize) : 1f;

            // 환풍구는 눈에 피를 대지 않아도 다닐 수 있게 만든 길이다 (기획). 눈의 피가 없어도 blindSight만큼은 보인다.
            float sight = this.view != null ? Mathf.InverseLerp(EyeVisibilityEmpty, 1f, this.view.EyeVisibility) : 1f;
            sight = Mathf.Max(sight, blindSight);
            lighting = lighting.WithEyeVisibilityAtLeast(Mathf.Lerp(EyeVisibilityEmpty, 1f, blindSight));

            LightSources(view.Origin, lighting);
            // 눈에 피가 찰수록 어둠 속 덕트가 보인다. 먼 곳은 방에서처럼 눈의 어둠 세기(DistanceShade)가 따로 가린다.
            // 화면은 어두운 색을 디더링으로 검게 눌러서, 눈에 피가 조금만 들어도 먼저 크게 밝아지게 한다.
            // 눈의 피 0(=blindSight 0.4): 앞쪽 바닥만 겨우, 50: 덕트가 읽힌다, 100: 또렷하다.
            _ambientNow = Mathf.Lerp(ambient, Mathf.Max(ambient, eyeAmbient), Mathf.Pow(sight, 0.4f));

            int w = view.Width, h = view.Height;
            float eye = Mathf.Clamp(eyeHeight + Bob, 0.04f, ductHeight - 0.04f);
            float pixelLength = view.PixelLength;
            float horizon = view.Horizon;
            float far = Mathf.Min(maxDistance, view.MaxDistance);
            Vector2 eyeAt = view.Origin;
            float roomEye = floorHeight + eye;

            for (int x = 0; x < w; x++)
            {
                float screenX = ((x + 0.5f) / w * 2f - 1f) * view.HalfPlaneWidth;
                Vector2 ray = view.Forward + view.Right * screenX;

                // ── 벽 ──
                bool hit = Cast(eyeAt, ray, far, out float depth, out bool sideX, out Vector2 at, out Vector2Int hitCell);
                int wallFirst = h, wallEnd = h;
                if (hit)
                {
                    float scale = pixelLength / depth;
                    float bottom = horizon - eye * scale;
                    float top = horizon + (ductHeight - eye) * scale;
                    wallFirst = Mathf.Clamp(Mathf.CeilToInt(bottom - 0.5f), 0, h);
                    wallEnd = Mathf.Clamp(Mathf.CeilToInt(top - 0.5f), 0, h);
                    float along = sideX ? (at.y - origin.y) / cellSize : (at.x - origin.x) / cellSize;
                    float u = along - Mathf.Floor(along);
                    if (sideX ? ray.x < 0f : ray.y > 0f) u = 1f - u;
                    float brightness = Light(at) * lighting.DistanceShade(depth) * (sideX ? 0.78f : 1f);
                    _windows.TryGetValue(hitCell, out VentMouth window);
                    float roomLight = window != null ? lighting.PlaceBrightness(window.RoomPoint) * lighting.DistanceShade(depth) : 0f;
                    for (int y = wallFirst; y < wallEnd; y++)
                    {
                        float v = (y + 0.5f - bottom) / (top - bottom);
                        if (window != null && BarsWindow(u, v, out Color32 bars, out bool lit))
                        {
                            Put(resources, y * w + x, bars, lit ? Mathf.Max(roomLight, brightness) : brightness, depth);
                            continue;
                        }
                        Color32 c = Sample(wall, wallTexture, u, v, new Color32(70, 74, 74, 255));
                        Put(resources, y * w + x, c, brightness, depth);
                    }
                }
                else wallFirst = wallEnd = Mathf.Clamp(Mathf.CeilToInt(horizon - 0.5f), 0, h);

                // ── 바닥 (벽 아래 줄들) ──
                for (int y = 0; y < wallFirst; y++)
                {
                    float fromHorizon = horizon - (y + 0.5f);
                    if (fromHorizon <= 0.0001f) continue;
                    float d = eye * pixelLength / fromHorizon;
                    if (d > far) continue;
                    Vector2 p = eyeAt + ray * d;
                    Vector2Int cell = CellOf(p);
                    Cell kind = At(cell);
                    float gu = (p.x - origin.x) / cellSize - cell.x, gv = (p.y - origin.y) / cellSize - cell.y;
                    int index = y * w + x;

                    if (kind == Cell.Grate && grate != null)
                    {
                        Color32 g = Sample(grate, grateTexture, gu, gv, default);
                        if (g.a < 128)
                        {
                            // 철망 구멍: 아래 방 바닥. 덕트 안 눈높이에서 비스듬히 보면 시선이 닿는 바닥은 몇 칸 너머라
                            // 거리 어둠에 묻혀 구멍이 까맣게 된다. 구멍 바로 밑에서 조금만 비낀 자리를 그려 방의 불빛이 올라오게 한다.
                            // 깊이는 실제 시선 거리로 둬서 아래를 지나는 07이 구멍으로만 보이게 한다.
                            float d2 = roomEye * pixelLength / fromHorizon;
                            float seen = Mathf.Min(d2, d + holeParallax);
                            Vector2 q = eyeAt + ray * seen;
                            Color32 room = RoomFloor(roomMap, roomTexture, roomPixels, roomTile, q);
                            float b = lighting.PlaceBrightness(q) * lighting.DistanceShade(seen) * roomBelowBrightness;
                            Put(resources, index, room, b, d2);
                            continue;
                        }
                        Put(resources, index, g, Light(p) * lighting.DistanceShade(d), d);
                        continue;
                    }
                    Color32 c = kind == Cell.Mouth && shaft != null && !Barred(cell)
                        ? Sample(shaft, shaftTexture, gu, gv, new Color32(20, 20, 20, 255))
                        : Sample(floor, floorTexture, gu, gv, new Color32(80, 82, 80, 255));
                    if (_noteCount > 0) c = OnFloor(resources, p, c);
                    Put(resources, index, c, Light(p) * lighting.DistanceShade(d), d);
                }

                // ── 천장 (벽 위 줄들) ──
                for (int y = wallEnd; y < h; y++)
                {
                    float fromHorizon = y + 0.5f - horizon;
                    if (fromHorizon <= 0.0001f) continue;
                    float d = (ductHeight - eye) * pixelLength / fromHorizon;
                    if (d > far) continue;
                    Vector2 p = eyeAt + ray * d;
                    Vector2Int cell = CellOf(p);
                    float gu = (p.x - origin.x) / cellSize - cell.x, gv = (p.y - origin.y) / cellSize - cell.y;
                    Color32 c = Sample(ceiling, ceilingTexture, gu, gv, new Color32(60, 62, 62, 255));
                    Put(resources, y * w + x, c, Light(p) * lighting.DistanceShade(d) * 0.85f, d);
                }
            }

            // 아래 방을 지나는 07: 덕트 바닥에 가려지고 철망 구멍으로만 보인다.
            if (RaycastMesh2D.Active.Count > 0)
                _meshes.Draw(resources, view.WithHeights(view.WallHeight, roomEye), lighting);
            DrawBelow(resources, view, lighting, roomEye);
        }

        private int _noteCount;

        private bool Barred(Vector2Int cell)
        {
            VentMouth mouth = MouthAt(cell);
            return mouth != null && mouth.Barred;
        }

        // 덕트 바닥에 놓인 쪽지·핏자국
        private Color32 OnFloor(RaycastRenderResources resources, Vector2 p, Color32 floorColor)
        {
            foreach (VentNote note in notes)
            {
                if (note == null || note.Image == null) continue;
                if ((note.At - p).sqrMagnitude > 0.09f) continue;
                if (!note.Sample(resources.GetTexturePixels(note.Image), p, out Color32 c)) continue;
                if (c.a >= 250) return c;
                floorColor.r = (byte)((c.r * c.a + floorColor.r * (255 - c.a)) / 255);
                floorColor.g = (byte)((c.g * c.a + floorColor.g * (255 - c.a)) / 255);
                floorColor.b = (byte)((c.b * c.a + floorColor.b * (255 - c.a)) / 255);
            }
            return floorColor;
        }

        // 아래 방의 빌보드(JUN의 07 그림). 아래 방 눈높이(덕트 바닥 + 눈)에서 그려 덕트 바닥 깊이에 가려지고 철망 구멍으로만 보인다.
        private void DrawBelow(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting, float eyeZ)
        {
            if (seenBelow == null) return;
            foreach (RaycastSprite2D sprite in seenBelow)
            {
                if (sprite == null || !sprite.isActiveAndEnabled || sprite.Image == null) continue;
                Texture2D image = sprite.Image;
                Color32[] colors = resources.GetTexturePixels(image);
                if (colors == null) continue;
                Vector2 offset = (Vector2)sprite.transform.position - view.Origin;
                float depth = Vector2.Dot(offset, view.Forward);
                if (depth <= 0.05f || depth > maxDistance) continue;
                float scale = view.PixelLength / depth;
                float height = Mathf.Max(0.01f, sprite.Height) * scale;
                float width = height * image.width / image.height;
                float left = view.Width * 0.5f + Vector2.Dot(offset, view.Right) * scale - width * 0.5f;
                float bottom = view.Horizon + (sprite.Elevation - eyeZ) * scale;
                int firstX = Mathf.Clamp(Mathf.CeilToInt(left - 0.5f), 0, view.Width);
                int endX = Mathf.Clamp(Mathf.CeilToInt(left + width - 0.5f), 0, view.Width);
                int firstY = Mathf.Clamp(Mathf.CeilToInt(bottom - 0.5f), 0, view.Height);
                int endY = Mathf.Clamp(Mathf.CeilToInt(bottom + height - 0.5f), 0, view.Height);
                float shade = lighting.DistanceShade(depth) * lighting.PlaceBrightness(sprite.transform.position) * roomBelowBrightness;
                for (int x = firstX; x < endX; x++)
                {
                    int tx = Mathf.Clamp((int)((x + 0.5f - left) / width * image.width), 0, image.width - 1);
                    for (int y = firstY; y < endY; y++)
                    {
                        int index = y * view.Width + x;
                        if (depth >= resources.Depths[index]) continue;
                        int ty = Mathf.Clamp((int)((y + 0.5f - bottom) / height * image.height), 0, image.height - 1);
                        Color32 c = colors[ty * image.width + tx];
                        if (c.a < 128) continue;
                        resources.Pixels[index] = RaycastLighting2D.Shade(c, Mathf.Clamp01(shade));
                        resources.Depths[index] = depth;
                        resources.Sprites[index] = sprite;
                    }
                }
            }
        }

        // 환풍구는 방과 같은 좌표에 있다. 덕트 벽은 별도 물리 씬에 두어 아래층 이동과 충돌하지 않는다.
        private void BuildWalls()
        {
            _wallScene = SceneManager.CreateScene("Vent walls " + GetInstanceID(), new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            _wallPhysics = _wallScene.GetPhysicsScene2D();
            var walls = new GameObject("Duct walls");
            SceneManager.MoveGameObjectToScene(walls, _wallScene);
            walls.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var shapes = new PhysicsShapeGroup2D();

            for (int y = -1; y <= height; y++)
            {
                for (int x = -1; x <= width; x++)
                {
                    if (!IsWallEdge(x, y)) continue;
                    int first = x;
                    while (x < width && IsWallEdge(x + 1, y)) x++;
                    Vector2 size = new Vector2(x - first + 1, 1f) * cellSize;
                    Vector2 center = origin + new Vector2((first + x + 1) * 0.5f, y + 0.5f) * cellSize;
                    shapes.AddBox(center, size);
                }
            }
            walls.AddComponent<CustomCollider2D>().SetCustomShapes(shapes);
            Physics2D.SyncTransforms();
        }

        private bool IsWallEdge(int x, int y)
        {
            return At(x, y) == Cell.Solid && (At(x - 1, y) != Cell.Solid || At(x + 1, y) != Cell.Solid ||
                At(x, y - 1) != Cell.Solid || At(x, y + 1) != Cell.Solid);
        }

        private bool Cast(Vector2 from, Vector2 ray, float far, out float depth, out bool sideX, out Vector2 at, out Vector2Int cell)
        {
            float rayLength = ray.magnitude;
            RaycastHit2D hit = _wallPhysics.Raycast(from, ray, far * rayLength);
            at = hit.point;
            depth = hit.distance / rayLength;
            sideX = Mathf.Abs(hit.normal.x) > 0.5f;
            cell = CellOf(at - hit.normal * (cellSize * 0.001f));
            return hit.collider != null && depth > 0.0001f;
        }

        // 이번 프레임에 가까운 빛 구멍(철망·환기구)의 세기
        private void LightSources(Vector2 eye, RaycastLighting2D lighting)
        {
            _lit.Clear();
            float reach = maxDistance + leakRadius;
            float reachSq = reach * reach;
            foreach (Source source in _sources)
            {
                if ((source.At - eye).sqrMagnitude > reachSq) continue;
                float strength = source.Kind == Cell.Mouth && source.Mouth != null
                    ? lighting.PlaceBrightness(source.Mouth.RoomPoint) * 0.75f
                    : lighting.PlaceBrightness(source.At);
                _lit.Add((source.At, strength * leak));
            }
        }

        private float Light(Vector2 p)
        {
            float light = _ambientNow;
            float r = leakRadius, rSq = r * r;
            for (int i = 0; i < _lit.Count; i++)
            {
                float dx = p.x - _lit[i].at.x, dy = p.y - _lit[i].at.y;
                float dSq = dx * dx + dy * dy;
                if (dSq >= rSq) continue;
                float k = 1f - Mathf.Sqrt(dSq) / r;
                light += _lit[i].strength * k * k;
            }
            return Mathf.Min(1f, light);
        }

        private static Color32 Sample(Color32[] pixels, Texture2D texture, float u, float v, Color32 fallback)
        {
            if (pixels == null || texture == null) return fallback;
            int tw = texture.width, th = texture.height;
            int tx = Mathf.Clamp((int)(u * tw), 0, tw - 1);
            int ty = Mathf.Clamp((int)(v * th), 0, th - 1);
            return pixels[ty * tw + tx];
        }

        private static Color32 RoomFloor(RaycastSurfaceMap map, Texture2D fallback, Color32[] fallbackPixels, float tile, Vector2 p)
        {
            Texture2D texture = fallback;
            Color32[] pixels = fallbackPixels;
            if (map != null && map.TryGet(p, out Texture2D t, out Color32[] px))
            {
                texture = t;
                pixels = px;
            }
            if (pixels == null || texture == null) return new Color32(90, 86, 78, 255);
            float u = Mathf.Repeat(p.x / tile, 1f), v = Mathf.Repeat(p.y / tile, 1f);
            return pixels[Mathf.Min((int)(v * texture.height), texture.height - 1) * texture.width +
                          Mathf.Min((int)(u * texture.width), texture.width - 1)];
        }

        private static void Put(RaycastRenderResources resources, int index, Color32 color, float brightness, float depth)
        {
            resources.Pixels[index] = RaycastLighting2D.Shade(color, Mathf.Clamp01(brightness));
            resources.Depths[index] = depth;
        }

        #endregion
    }
}
