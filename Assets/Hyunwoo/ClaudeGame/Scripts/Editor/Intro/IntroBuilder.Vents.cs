using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 천장 위 환풍구 덕트를 깐다. 메인 홀과 1구역 위를 지나고, 도입부에는 없다.
    //  · 덕트는 설계 칸 가운데를 잇는 한 줄 통로다 (덕트 한 칸 0.5유닛 = 1.05m, 설계 한 칸에 덕트 두 칸).
    //  · 입구는 방 벽 아래쪽 환기구 철망이다. 덕트 쪽 구멍 칸은 그 벽 칸 가운데에 있다 (벽 속으로 내려가는 수직 통로).
    //  · 철망 칸은 덕트 바닥에 철망을 깐 곳이다. 덕트에서는 아래 방이 내려다보이고, 방에서는 천장에 철망이 보인다.
    //    07이 그 밑에 서면 철망을 뜯고 끌어내린다 (VentStalker).
    // 지켜야 할 것: 중정(x 10~16, y -3~2) 위로는 지나가지 않는다 (하늘이다). 정원 복도 위(y -5)는 x 18에서 끊는다.
    //   x 19~20으로 이으면 철문 S1(19,-5)을 건너뛰는 길이 된다. 꺾인 복도 끝 y -8은 x 28까지만 (2구역 문 앞).
    // 런타임: VentNetwork(덕트 칸·그리기), VentMouth(입구), VentCrawler(기어가기), VentMap(뇌 지도), VentStalker(07).
    public static partial class IntroBuilder
    {
        private const float VentCellSize = 0.5f;
        // 설계 칸 (x, y)의 가운데가 덕트 칸 (2x+3, 31-2y)의 가운데에 오도록 잡은 원점 (유니티 월드)
        private static readonly Vector2 VentOrigin = new(-1.25f, 4.75f);
        private const int VentW = 76, VentH = 70;
        private const string VentMapName = "Vent Map (환풍구 안 뇌 지도)";
        private const string Organs = "Right/PlayerUI/Player Panel/Player/";
        private const string MonsterSkinPath = "Assets/JUN/Asset/Monster_Sprite/Monster3_default.png";

        // 덕트 (설계 칸을 잇는 꺾은선)
        private static readonly Vector2Int[][] VentDucts =
        {
            // ── 메인 홀 ──
            Run((17, 7), (28, 7)),                 // A: 홀 위쪽 띠를 따라
            Run((28, 7), (28, 11)),                // A1: 남자 화장실 서쪽 벽(세면대 쪽, 칸막이 앞)으로
            Run((19, 7), (19, 14)),                // A2: 홀 남쪽 벽 아래 환기구로
            Run((20, 7), (20, 2)),                 // A3: 1구역 입구 문 위를 지나 간호사실로

            // ── 1구역 남쪽: 정원 복도 아래 · 간호사실 · 간호사 휴게실 ──
            Run((8, 4), (20, 4)),                  // B: 정원 복도(아래)
            Run((20, 2), (28, 2)),                 // N1: 간호사실 → 간호사 휴게실
            Run((28, 2), (28, 5)),                 // 휴게실 남쪽 벽으로 (탁자 반대편, 소파 옆)
            Run((28, 2), (28, -3), (26, -3)),      // 간호사 탈의실 천장을 지나 서쪽 벽으로 (벤치·사물함 반대편)
            Run((8, 2), (7, 2)),                   // 물리치료실로

            // ── 중정 둘레 ──
            Run((18, 4), (18, -5)),                // C: 정원 복도(동)
            Run((18, -3), (19, -3)),               // 투약 준비실로
            Run((8, 4), (8, -5)),                  // E: 정원 복도(서)
            Run((1, -5), (18, -5)),                // D: 정원 복도(위). x 18에서 끝난다
            Run((4, -5), (4, -2)),                 // 처치실과 상담실 사이 벽 속으로 내려가 처치실로
            Run((4, -5), (4, -7)),                 // 104호 천장 철망까지 (벽마다 침대·옷장이라 내려가는 곳은 없다)
            Run((8, -5), (8, -7)),                 // 105호 천장 철망까지
            Run((16, -5), (16, -6)),               // 샤워·목욕실로

            // ── 병실 복도 ──
            Run((1, -5), (1, -11)),                // 서쪽 연결 복도
            Run((1, -11), (17, -11)),              // W: 병실 복도
            Run((3, -11), (3, -12)),               // 환자 휴게실로
            Run((11, -11), (11, -14)),             // 102호 천장 철망까지 (내려가는 곳은 없다)

            // ── 꺾인 복도 ──
            Run((17, -11), (17, -13), (23, -13), (23, -8), (28, -8)),
            Run((17, -13), (17, -17)),             // 린넨실 위를 지나 안쪽 벽으로
            Run((23, -12), (26, -12)),             // 장비 보관실로
            Run((28, -8), (28, -9))                // 병동 창고로 (2구역 문 바로 앞에서 꺾는다)
        };

        // 방으로 내려가는 곳: 벽 칸, 철망이 바라보는 쪽(방 쪽, 설계 N/S/E/W), 방 이름.
        // 침대·세면대·사물함이 막지 않고 기어 나와 설 자리가 있는 벽만 골랐다
        // (101~106호는 벽마다 침대·옷장이 붙어 있어 내지 않고, 104·105호는 천장 철망만 둔다).
        private static readonly (int x, int y, char face, string room)[] VentMouthSpecs =
        {
            (28, 11, 'E', "남자 화장실"),
            (19, 14, 'N', "메인 홀"),
            (28, 5, 'N', "간호사 휴게실"),
            (26, -3, 'E', "간호사 탈의실"),
            (7, 2, 'W', "물리치료실"),
            (19, -3, 'E', "투약 준비실"),
            (4, -2, 'W', "처치실"),
            (16, -6, 'N', "샤워·목욕실"),
            (3, -12, 'N', "환자 휴게실"),
            (17, -17, 'S', "린넨실"),
            (26, -12, 'N', "장비 보관실"),
            (28, -9, 'N', "병동 창고")
        };

        // 철망 칸 (설계 칸). 덕트 위에 있어야 한다.
        private static readonly (int x, int y)[] VentGrateCells =
        {
            (25, 7), (19, 11), (22, 2), (12, 4), (18, 0), (8, -1), (6, -5), (14, -5),
            (5, -11), (9, -11), (13, -11), (1, -8), (20, -13), (23, -10), (26, -8), (11, -14), (4, -7), (8, -7)
        };

        private static Vector2Int[] Run(params (int x, int y)[] points) => points.Select(p => new Vector2Int(p.x, p.y)).ToArray();

        // 설계 칸 가운데가 들어가는 덕트 칸
        private static Vector2Int VentCellOf(Vector2Int design)
        {
            Vector2 world = P(design.x + 0.5f, design.y + 0.5f);
            return new Vector2Int(Mathf.FloorToInt((world.x - VentOrigin.x) / VentCellSize),
                Mathf.FloorToInt((world.y - VentOrigin.y) / VentCellSize));
        }

        private static bool VentIn(Vector2Int v) => v.x >= 0 && v.y >= 0 && v.x < VentW && v.y < VentH;

        private static void BuildVents(Ctx c)
        {
            Transform root = Go("Vents (환풍구)", c.Level, Vector2.zero).transform;
            var cells = new byte[VentW * VentH];

            foreach (Vector2Int[] duct in VentDucts)
                for (int i = 1; i < duct.Length; i++)
                    MarkDuct(cells, duct[i - 1], duct[i]);

            foreach (var (x, y) in VentGrateCells)
            {
                Vector2Int v = VentCellOf(new Vector2Int(x, y));
                if (!VentIn(v) || cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                {
                    Report.AppendLine($"환풍구: 철망 ({x},{y})이 덕트 위에 있지 않다.");
                    continue;
                }
                cells[v.y * VentW + v.x] = (byte)VentNetwork.Cell.Grate;
            }

            var mouths = new List<VentMouth>();
            foreach (var spec in VentMouthSpecs)
            {
                Vector2Int v = VentCellOf(new Vector2Int(spec.x, spec.y));
                if (!VentIn(v) || cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                {
                    Report.AppendLine($"환풍구: 입구 ({spec.x},{spec.y}) {spec.room}에 덕트가 닿지 않는다.");
                    continue;
                }
                cells[v.y * VentW + v.x] = (byte)VentNetwork.Cell.Mouth;
                mouths.Add(BuildVentMouth(c, root, spec.x, spec.y, spec.face, spec.room));
            }

            var network = root.gameObject.AddComponent<VentNetwork>();
            network.Setup(c.View, VentOrigin, VentCellSize, VentW, VentH, cells, mouths);
            network.SetTextures(T("duct_wall"), T("duct_floor"), T("duct_ceiling"), T("duct_grate"), T("duct_shaft"), T("ceiling_grate"));
            EditorUtility.SetDirty(network);

            WireVentCrawler(c, network);
            WireVentMap(c, network);
            WireVentStalker(c.Scene);
            CheckVents(c, cells, mouths);
            VentAscii(c, cells);
        }

        // 두 설계 칸 가운데 사이를 덕트로 잇는다 (가로나 세로로만).
        private static void MarkDuct(byte[] cells, Vector2Int from, Vector2Int to)
        {
            if (from.x != to.x && from.y != to.y)
            {
                Report.AppendLine($"환풍구: 덕트 {from}-{to}가 비스듬하다. 가로나 세로로만 잇는다.");
                return;
            }
            Vector2Int a = VentCellOf(from), b = VentCellOf(to);
            Vector2Int step = new(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
            for (Vector2Int v = a;; v += step)
            {
                if (VentIn(v) && cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                    cells[v.y * VentW + v.x] = (byte)VentNetwork.Cell.Duct;
                if (v == b || step == Vector2Int.zero) break;
            }
        }

        // 방 벽 아래 환기구 철망. 처음에는 선호 님의 루버 환풍구 그림, 뜯고 나면 검은 구멍과 바닥에 떨어진 철망.
        private static VentMouth BuildVentMouth(Ctx c, Transform root, int x, int y, char face, string room)
        {
            Vector2Int u = Cell(x, y);
            Vector2Int n = face switch { 'N' => Vector2Int.up, 'S' => Vector2Int.down, 'E' => Vector2Int.right, _ => Vector2Int.left };
            var wallCenter = new Vector2(u.x + 0.5f, u.y + 0.5f);
            float angle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;

            GameObject go = Go($"Vent {room} ({x},{y})", root, wallCenter + (Vector2)n * 0.56f, angle);
            var mouth = go.AddComponent<VentMouth>();
            Transform roomPoint = Go("Room Point", go.transform, wallCenter + (Vector2)n * 0.85f, angle).transform;

            // 바닥에서 3cm 위, 너비 0.88m · 높이 0.44m
            GameObject closed = Decor(c, SeonhoArt("vent"), x, y, face, 0f, 0.03f, 0.42f, 0.21f, go.transform, "Grille (닫힘)");
            GameObject open = Go("Opened (뜯김)", go.transform, wallCenter, angle);
            Decor(c, T("vent_mouth_open"), x, y, face, 0f, 0.03f, 0.42f, 0.21f, open.transform, "Hole");

            // 뜯어 낸 철망은 구멍 옆 바닥에 비스듬히 놓인다. 방 안쪽으로 칸이 더 있는 쪽에 둔다.
            Vector2Int dn = face switch { 'N' => new(0, -1), 'S' => new(0, 1), 'E' => new(1, 0), _ => new(-1, 0) };
            var dt = new Vector2Int(Mathf.Abs(dn.y), Mathf.Abs(dn.x));
            Vector2Int roomCell = new(x + dn.x, y + dn.y);
            Vector2Int beside = Cell(roomCell.x + dt.x, roomCell.y + dt.y);
            int side = IsFloor(c.Grid, beside.x, beside.y) ? 1 : -1;
            Vector2 lying = new Vector2(x + 0.5f, y + 0.5f) + (Vector2)dn * 0.98f + (Vector2)dt * (0.3f * side);
            FloorDecal(c, SeonhoArt("vent"), lying.x, lying.y, angle + 17f * side, 0.88f, 0.44f, open.transform);
            open.SetActive(false);

            mouth.Setup(wallCenter, roomPoint, closed, open, room);
            EditorUtility.SetDirty(mouth);
            return mouth;
        }

        // Map Player에 붙이는 기어가기
        private static void WireVentCrawler(Ctx c, VentNetwork network)
        {
            var crawler = Add<VentCrawler>(c.Player);
            S(crawler, "network", network);
            S(crawler, "view", c.View);
            S(crawler, "move", c.Player.GetComponent<PlayerMove>());
            S(crawler, "interactor", c.Player.GetComponent<PlayerInteractor>());
            GameObject hand = Find(c.Scene, Organs + "Hand");
            S(crawler, "hand", hand != null ? hand.GetComponent<HandModule>() : null);
            S(crawler, "hud", c.Hud);
            S(crawler, "bodyCollider", c.Player.GetComponent<CircleCollider2D>());

            // 덕트 안에서는 숨기·문 열기·벽에 손자국 내기를 멈춘다.
            var pause = new List<Object>();
            foreach (Behaviour b in new Behaviour[]
                         { c.Player.GetComponent<HidingController2D>(), c.Player.GetComponent<RaycastDoorInteractor2D>() })
                if (b != null) pause.Add(b);
            pause.AddRange(c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<WallMarker2D>(true)));
            SArray(crawler, "pauseInside", pause);
        }

        // 덕트 안에서 평소 미니맵(석민의 TileMiniMap) 대신 그리는 뇌 지도. 미니맵의 자식으로 둬서 뇌에 피가 없으면 같이 꺼진다.
        private static void WireVentMap(Ctx c, VentNetwork network)
        {
            TileMiniMap mini = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TileMiniMap>(true)).FirstOrDefault();
            if (mini == null)
            {
                Report.AppendLine("환풍구: TileMiniMap을 못 찾아 덕트 안 뇌 지도를 못 붙였다.");
                return;
            }
            Transform old = mini.transform.Find(VentMapName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject(VentMapName, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = mini.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(mini.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var map = go.AddComponent<VentMap>();
            map.raycastTarget = false;

            var miniSo = new SerializedObject(mini);
            S(map, "network", network);
            S(map, "player", c.Player.transform);
            S(map, "zoom", miniSo.FindProperty("zoom").objectReferenceValue);
            S(map, "normalMap", mini);
            S(map, "walls", miniSo.FindProperty("walls").objectReferenceValue);
            GameObject ear = Find(c.Scene, Organs + "Ear");
            S(map, "ear", ear != null ? ear.GetComponent<EarModule>() : null);
            S(map, "monster", c.H != null ? c.H.Monster : null);
        }

        // 07이 아래층에서 덕트 속 소리를 쫓는다. 07 감각 연결(MonsterSenses)에서도 부른다.
        private static void WireVentStalker(Scene scene)
        {
            GameObject enemy = Find(scene, "Left/Enemy");
            GameObject player = Find(scene, "Left/Map Player");
            if (enemy == null || player == null) return;
            var stalker = Add<VentStalker>(enemy);
            S(stalker, "ai", enemy.GetComponent<TemporaryMonsterAI>());
            S(stalker, "capture", enemy.GetComponent<MonsterCapture>());
            S(stalker, "model", enemy.GetComponentInChildren<MonsterModel3D>(true));
            S(stalker, "crawler", player.GetComponent<VentCrawler>());
        }

        // 07의 입체 몸 (JUN의 Monster3_default 그림을 입힌 저폴리 몸). 빌보드는 그대로 두고 눈 맞춤 검사에만 쓴다.
        private static void WireMonsterModel(Scene scene, GameObject enemy, GameObject player, TemporaryMonsterAI monster)
        {
            Transform visual = enemy.transform.Find("Visual");
            var sprite = visual != null ? visual.GetComponent<RaycastSprite2D>() : null;
            if (sprite == null)
            {
                Report.AppendLine("Left/Enemy/Visual(RaycastSprite2D)을 못 찾아 07 입체 몸을 못 붙였다.");
                return;
            }
            var skin = AssetDatabase.LoadAssetAtPath<Texture2D>(MonsterSkinPath);
            if (skin == null) Report.AppendLine(MonsterSkinPath + "가 없다. 07 입체 몸에 그림이 없다.");
            var mesh = Add<RaycastMesh2D>(visual.gameObject);
            S(mesh, "pickAs", sprite);
            var model = Add<MonsterModel3D>(visual.gameObject);
            S(model, "skin", skin);
            S(model, "mesh", mesh);
            S(model, "billboard", sprite);
            S(model, "ai", monster);
            S(model, "player", player != null ? player.transform : null);
            S(model, "spriteHeight", new SerializedObject(sprite).FindProperty("height").floatValue);
        }

        // 다 이어졌는지, 입구 앞이 막히지 않았는지 본다. 걸린 것은 Report에 적는다.
        private static void CheckVents(Ctx c, byte[] cells, List<VentMouth> mouths)
        {
            // 덕트가 한 덩어리인지
            int open = cells.Count(v => v != (byte)VentNetwork.Cell.Solid);
            if (mouths.Count > 0)
            {
                Vector2 start = mouths[0].VentPoint;
                var first = new Vector2Int(Mathf.FloorToInt((start.x - VentOrigin.x) / VentCellSize),
                    Mathf.FloorToInt((start.y - VentOrigin.y) / VentCellSize));
                var seen = new HashSet<Vector2Int> { first };
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(first);
                while (queue.Count > 0)
                {
                    Vector2Int v = queue.Dequeue();
                    foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Vector2Int w = v + d;
                        if (!VentIn(w) || cells[w.y * VentW + w.x] == (byte)VentNetwork.Cell.Solid || !seen.Add(w)) continue;
                        queue.Enqueue(w);
                    }
                }
                if (seen.Count != open) Report.AppendLine($"환풍구: 덕트가 끊겨 있다 (이어진 칸 {seen.Count} / 전체 {open}).");
            }

            // 철망 앞(벽면에서 ClearDepth까지, 철망 너비)에 가구·소품·다른 벽 장식이 없는지, 서서 철망을 볼 수 있는지.
            // 기어 나온 플레이어가 서는 자리(벽면에서 0.35)와 몸 둘레까지 본다.
            // 손으로 옮긴 소품도 이 자리에서 본다. 바닥 얼룩(높이가 거의 없는 상자)은 괜찮다.
            const float ClearDepth = 0.75f;
            Physics2D.SyncTransforms();
            Collider2D playerCollider = c.Player.GetComponent<Collider2D>();
            RaycastBox2D[] boxes = c.Level.GetComponentsInChildren<RaycastBox2D>(false);
            RaycastSprite2D[] sprites = c.Level.GetComponentsInChildren<RaycastSprite2D>(false);
            RaycastWallDecoration2D[] decor = c.Level.GetComponentsInChildren<RaycastWallDecoration2D>(false);
            foreach (VentMouth mouth in mouths)
            {
                Vector2Int design = DesignCell(Mathf.FloorToInt(mouth.RoomPoint.x), Mathf.FloorToInt(mouth.RoomPoint.y));
                Vector2Int u = Cell(design.x, design.y);
                if (!IsFloor(c.Grid, u.x, u.y)) Report.AppendLine($"환풍구: {mouth.name} 앞 ({design.x},{design.y})이 바닥이 아니다.");

                Vector2 n = mouth.transform.up;
                var tangent = new Vector2(Mathf.Abs(n.y), Mathf.Abs(n.x));
                Vector2 face = mouth.VentPoint + n * 0.5f;
                Vector2 zone = face + n * (ClearDepth * 0.5f);
                var blockers = new HashSet<string>();
                foreach (Collider2D hit in Physics2D.OverlapBoxAll(zone, new Vector2(0.5f, ClearDepth), mouth.transform.eulerAngles.z))
                {
                    if (hit.isTrigger || hit == playerCollider || hit.transform.IsChildOf(mouth.transform)) continue;
                    if (hit.gameObject.layer == WallLayer || hit.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>() != null) continue;
                    blockers.Add(hit.name);
                }
                foreach (RaycastBox2D box in boxes)
                    if (box.Elevation < 0.3f && box.Height > 0.02f && BoxInZone(box, zone, n, tangent, ClearDepth * 0.5f)) blockers.Add(box.name);
                foreach (RaycastSprite2D sprite in sprites)
                {
                    Vector2 off = (Vector2)sprite.transform.position - zone;
                    if (Mathf.Abs(Vector2.Dot(off, tangent)) < 0.35f && Mathf.Abs(Vector2.Dot(off, n)) < ClearDepth * 0.5f + 0.1f) blockers.Add(sprite.name);
                }
                foreach (RaycastWallDecoration2D d in decor)
                {
                    if (d.transform.IsChildOf(mouth.transform)) continue;
                    if (Vector2.Distance(d.transform.position, face) < 0.4f && Vector2.Dot(d.transform.up, n) > 0.9f) blockers.Add(d.name);
                }
                foreach (string blocker in blockers) Report.AppendLine($"환풍구: {mouth.name} 앞을 {blocker}이(가) 막는다.");
                if (Physics2D.Linecast(mouth.RoomPoint, mouth.FocusPoint, 1 << WallLayer))
                    Report.AppendLine($"환풍구: {mouth.name} 앞에서 철망이 벽에 가려 보이지 않는다.");
            }
            int grates = cells.Count(v => v == (byte)VentNetwork.Cell.Grate);
            Report.AppendLine($"환풍구: 덕트 {open}칸 (철망 {grates}, 내려가는 곳 {mouths.Count}). 평면은 Logs/vent_map.txt");
        }

        // 상자 바닥면이 철망 앞 구역(가로 0.54, 깊이 halfDepth*2)과 겹치는가
        private static bool BoxInZone(RaycastBox2D box, Vector2 zone, Vector2 n, Vector2 tangent, float halfDepth)
        {
            Transform t = box.transform;
            Vector2 half = box.Size * 0.5f * Mathf.Max(t.lossyScale.x, t.lossyScale.y);
            Vector2 c = t.position;
            Vector2 ax = t.right, ay = t.up;
            Vector2[] corners = { c, c + ax * half.x + ay * half.y, c - ax * half.x + ay * half.y, c + ax * half.x - ay * half.y, c - ax * half.x - ay * half.y };
            foreach (Vector2 p in corners)
            {
                Vector2 d = p - zone;
                if (Mathf.Abs(Vector2.Dot(d, tangent)) < 0.27f && Mathf.Abs(Vector2.Dot(d, n)) < halfDepth) return true;
            }
            Vector2 z = zone - c;
            return Mathf.Abs(Vector2.Dot(z, ax)) < half.x + 0.05f && Mathf.Abs(Vector2.Dot(z, ay)) < half.y + 0.05f;
        }

        // 덕트 평면을 글자로 (덕트 칸 하나가 한 글자). 벽 #, 바닥 ., 덕트 =, 철망 G, 내려가는 곳 M.
        private static void VentAscii(Ctx c, byte[] cells)
        {
            var sb = new StringBuilder();
            for (int vy = VentH - 1; vy >= 0; vy--)
            {
                for (int vx = 0; vx < VentW; vx++)
                {
                    var kind = (VentNetwork.Cell)cells[vy * VentW + vx];
                    Vector2 world = VentOrigin + new Vector2(vx + 0.5f, vy + 0.5f) * VentCellSize;
                    int ux = Mathf.FloorToInt(world.x), uy = Mathf.FloorToInt(world.y);
                    char ch = kind switch
                    {
                        VentNetwork.Cell.Duct => '=',
                        VentNetwork.Cell.Grate => 'G',
                        VentNetwork.Cell.Mouth => 'M',
                        _ => IsWall(c.Grid, ux, uy) ? '#' : IsFloor(c.Grid, ux, uy) ? '.' : ' '
                    };
                    sb.Append(ch);
                }
                sb.AppendLine();
            }
            // Temp는 배치 모드가 끝나면 지워지므로 Logs에 둔다 (git에 올라가지 않는다).
            string logs = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Logs");
            Directory.CreateDirectory(logs);
            File.WriteAllText(Path.Combine(logs, "vent_map.txt"), sb.ToString());
        }
    }
}
