using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Save;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo._Scripts.Write;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // JUN 씬(Assets/JUN/Scene/RealHyunzun_Main.unity)의 2구역을 Docs/ZonePlan/plans/1-2구역.txt 평면대로 새로 짓는다.
    // 메뉴: Tools/Claude Game/2구역 새로 짓기 (JUN Main · ZonePlan). 다시 눌러도 같은 결과가 나온다.
    //  · 평면([평면] [환풍구] [이름])은 실행할 때마다 문서에서 읽는다. 타일, 문, 잠긴 문, 철창, 유리창, 환풍구는 문서를 따라온다.
    //    방 꾸미기(IntroBuilder.NewZone2Rooms.cs)는 방 이름과 칸 좌표로 적었으니, 방을 옮기면 그쪽도 고친다.
    //  · 2구역 = 설계 칸 {x 26~50, y -17~4} ∪ {x 34~50, y 5~18}. 그 안의 타일과 오브젝트는 지우고 새로 깐다.
    //    1구역(x 0~25, 환자 이송 통로 포함)·메인 홀·도입부·3구역(x 96~)은 건드리지 않는다.
    //    메인 홀 북쪽 벽의 2구역 문 (31,5)은 홀 빌더가 세운 문을 그대로 쓰고, 2구역 쪽에 빗장만 단다.
    //  · 2026-12-07 평면 (JUN): 1구역 → (26,0) 특수검사실 → 바닥 환풍구 → 화장실 → 검사·수술부 → 중환자실 → 처치부·안치실 →
    //    제어실. 제어실 동쪽 벽 (29,-14~-12)은 유리가 아니라 고정 철창이고, 그 너머 격리실 안 칸에 07이 갇혀 있다.
    //    스위치를 올리면 원격 문 (48,-11)이 열리고 전용 승강기를 부른다. 곧 격리실 문 (36,-12)이 열리고 07이 나온다 (UndergroundFlow 첫 추격).
    //  · 기록물은 놓지 않는다 (2026-12-07 사용자 요청).
    // 그림 방침 (AGENTS.md, 예외 없음): 실사 로우폴리. 가구·장치는 RaycastBox2D·LowPolyProp 입체, 새 문표는 PhotoSurface 사진 판 위에 쓴다.
    public static partial class IntroBuilder
    {
        public const string Z2ScenePath = "Assets/JUN/Scene/RealHyunzun_Main.unity";
        private const string Z2PlanFile = "Docs/ZonePlan/plans/1-2구역.txt";
        private const string Z2RootName = "Zone 2 · 검사·처치부 (ZonePlan)";
        private const string Z2NavMeshPath = "Assets/JUN/Map/NavMesh-JUN.asset";
        private const string Z2VentRootName = "Vents (환풍구)";
        private const string Z2HallDoorName = "Door 2구역 (메인 홀 동쪽)";

        [MenuItem("Tools/Claude Game/2구역 새로 짓기 (JUN Main · ZonePlan)")]
        public static void RebuildZone2FromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(RebuildZone2());
        }

        public static void RebuildZone2Batch() => Debug.Log(RebuildZone2());

        public static string RebuildZone2()
        {
            Report.Clear();
            Z2Plan plan = ReadZ2Plan();
            if (plan == null) return Report.ToString();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Z2ScenePath) scene = EditorSceneManager.OpenScene(Z2ScenePath, OpenSceneMode.Single);

            var c = new Ctx { Scene = scene, Tiles = LoadIntroTiles() };
            var z = new Z2(plan);
            Z2FindRooms(z);

            PendingTextures.Clear();
            Z2Art();
            ImportPending();

            Z2Context(c);
            int[,] before = ReadGrid(scene, c.Tiles);
            Z2ClearObjects(c);
            Z2PaintTiles(c, z, before);
            c.Grid = ReadGrid(scene, c.Tiles);

            Z2BuildDoors(c, z);
            Z2Bolts(c, z);
            Z2DoorSigns(c, z);
            Z2Windows(c, z);
            Z2Furnish(c, z);
            Z2ControlRoom(c, z);
            Z2Elevator(c, z);
            Z2Vents(c, z);
            Z2WallSkins(c, z);
            Z2Wire(c, z);
            Z2Areas(c, z);
            Z2Checks(c, z);
            BakeHospitalNavMesh(c, Z2NavMeshPath);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "JUN RealHyunzun_Main 2구역(ZonePlan 2026-12-07 평면) 새로 짓기 완료\n");
            return Report.ToString();
        }

        #region 평면

        private sealed class Z2Plan
        {
            public readonly Dictionary<Vector2Int, char> Map = new();
            public readonly Dictionary<Vector2Int, char> Vent = new();
            public readonly List<(Vector2Int at, string name)> Names = new();
            public char At(int x, int y) => Map.TryGetValue(new Vector2Int(x, y), out char ch) ? ch : ' ';
            public char VentAt(int x, int y) => Vent.TryGetValue(new Vector2Int(x, y), out char ch) ? ch : ' ';
            public bool Door(int x, int y) => IsDoorChar(At(x, y));
            public bool Open(int x, int y) => At(x, y) == '.' || Door(x, y);
        }

        // 문 글자: D 보통 문 · L 잠긴 문 · ^ > v < 빗장 문 (그쪽에서만 연다) · 8 6 2 4 비밀번호 문 · R 원격 문
        private static bool IsDoorChar(char ch) => "DL^>v<8642R".IndexOf(ch) >= 0;

        private sealed class Z2Room
        {
            public string Name;
            public IntroZone Zone;
            public bool Corridor; // 문서에 이름이 없는 복도 (방 이름 띄우기·문표에서 뺀다)
            public readonly List<Vector2Int> Cells = new();
        }

        // 한 번 짓는 동안 쓰는 2구역 정보
        private sealed class Z2
        {
            public readonly Z2Plan Plan;
            public readonly Dictionary<Vector2Int, Z2Room> RoomAt = new();
            public readonly Dictionary<string, Z2Room> Rooms = new();
            public readonly Dictionary<Vector2Int, (string a, Vector2Int ca, string b, Vector2Int cb)> DoorRooms = new();
            public readonly Dictionary<Vector2Int, StoryGate> Gates = new();
            public readonly List<VentMouth> Mouths = new();
            public ElevatorArrival Lift;
            public UseSpot Switch;
            public ConsoleScreen SwitchScreen, RestrictedLamp;
            public GameObject IsoBreath;
            public Transform IsoFrom, ControlPoint, BreakBlocker;
            public Z2(Z2Plan plan) => Plan = plan;
            public StoryGate Gate(int x, int y) => Gates.TryGetValue(new Vector2Int(x, y), out StoryGate g) ? g : null;
        }

        private static Z2Plan ReadZ2Plan()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, Z2PlanFile);
            if (!File.Exists(path))
            {
                Report.AppendLine("평면 문서가 없다: " + Z2PlanFile);
                return null;
            }
            var plan = new Z2Plan();
            string section = null;
            var nameLine = new Regex(@"^\s*(-?\d+)\s*,\s*(-?\d+)\s+(.+?)\s*$");
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.TrimEnd('\r');
                string trimmed = line.Trim();
                if (trimmed is "[평면]" or "[환풍구]" or "[이름]" or "[메모]")
                {
                    section = trimmed;
                    continue;
                }
                if (section is "[평면]" or "[환풍구]")
                {
                    // " -17 ####" : 앞 네 글자가 y, 다섯째 글자부터 x 0, 1, 2 ...
                    if (line.Length < 6 || line[4] != ' ' || !int.TryParse(line.Substring(0, 4).Trim(), out int y)) continue;
                    Dictionary<Vector2Int, char> target = section == "[평면]" ? plan.Map : plan.Vent;
                    string row = line.Substring(5);
                    for (int x = 0; x < row.Length; x++) target[new Vector2Int(x, y)] = row[x];
                }
                else if (section == "[이름]")
                {
                    Match m = nameLine.Match(line);
                    if (m.Success)
                        plan.Names.Add((new Vector2Int(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)), m.Groups[3].Value));
                }
            }
            if (plan.Map.Count == 0) Report.AppendLine("평면 문서에서 [평면]을 읽지 못했다.");
            return plan.Map.Count == 0 ? null : plan;
        }

        // 2구역 설계 칸. x 25 줄은 1구역(환자 이송 통로) 몫이라 넣지 않는다.
        private static bool Z2Cell(int x, int y) => (x >= 26 && x <= 50 && y >= -17 && y <= 4) || (x >= 34 && x <= 50 && y >= 5 && y <= 18);

        // 옛 2구역(중앙진료부·증축 구역·엘리베이터 홀)이 있던 자리. 3구역(x 96~)은 남긴다.
        private static bool Z2DebrisCell(int x, int y) => (x >= 51 && x < 96) || (y < -17 && x >= 26 && x < 96);

        private static bool Z2Gone(Vector2 world)
        {
            int x = Mathf.FloorToInt(world.x), y = Mathf.FloorToInt(Top + 1 - world.y);
            return Z2Cell(x, y) || Z2DebrisCell(x, y);
        }

        private static IEnumerable<Vector2Int> Z2Cells()
        {
            for (int y = -17; y <= 18; y++)
            for (int x = 26; x <= 50; x++)
                if (Z2Cell(x, y))
                    yield return new Vector2Int(x, y);
        }

        // 방 구역 (벽·바닥 그림). 이름은 문서 [이름]과 같다.
        private static readonly Dictionary<string, IntroZone> Z2Zones = new()
        {
            ["제어실"] = IntroZone.Control, ["격리실"] = IntroZone.Holding,
            ["기밀문서실"] = IntroZone.Office, ["연구책임자실"] = IntroZone.Office,
            ["전용 승강기"] = IntroZone.Restricted, ["엘리베이터 전실"] = IntroZone.Restricted, ["제한구역 통로"] = IntroZone.Restricted,
            ["안치실"] = IntroZone.Exam, ["화장로실"] = IntroZone.Annex,
            ["약품 보관실"] = IntroZone.Care, ["특수 처치실"] = IntroZone.Surgery, ["특수검사실"] = IntroZone.Exam,
            ["중환자실"] = IntroZone.Care, ["환자 인계실"] = IntroZone.Transfer, ["화장실"] = IntroZone.Restroom,
            ["주사실"] = IntroZone.Clinic, ["제3수술실"] = IntroZone.Surgery, ["제2수술실"] = IntroZone.Surgery, ["제1수술실"] = IntroZone.Surgery,
            ["X선 촬영실"] = IntroZone.Exam, ["응급실"] = IntroZone.Clinic, ["CT 검사실"] = IntroZone.Exam, ["채혈실"] = IntroZone.Exam
        };

        // 문서에 이름이 없는 복도. (칸 하나, 부를 이름, 구역). 이 칸에서 바닥을 따라 퍼진 덩어리가 그 복도다.
        private static readonly (int x, int y, string name, IntroZone zone)[] Z2CorridorSeeds =
        {
            (28, -9, "격리 구역 복도", IntroZone.Transfer),
            (40, -12, "연구동 복도", IntroZone.Restricted),
            (32, -5, "처치부 복도", IntroZone.Care),
            (33, 3, "검사·수술부 복도", IntroZone.Clinic)
        };

        // 두 구역 사이 벽은 어느 쪽 그림을 따를지 (앞이 먼저)
        private static readonly IntroZone[] Z2WallOrder =
        {
            IntroZone.Surgery, IntroZone.Exam, IntroZone.Restroom, IntroZone.Control, IntroZone.Holding, IntroZone.Annex, IntroZone.Restricted,
            IntroZone.Office, IntroZone.Care, IntroZone.Transfer, IntroZone.Clinic
        };

        // 제어실 동쪽 고정 철창 칸 (평면에서는 유리 ~). 바닥으로 칠하고 철창을 세운다 (사용자: "제어실 앞 유리벽은 철창").
        private static bool Z2Bars(int x, int y) => x == 29 && y >= -14 && y <= -12;

        // 맑은 유리창 칸 (철창이 아닌 ~). 수술실 동쪽 관찰창.
        private static bool Z2Glass(Z2Plan plan, int x, int y) => plan.At(x, y) == '~' && !Z2Bars(x, y);

        // 문 칸이 가로 벽(남북으로 드나듦)에 있는지
        private static bool Z2Across(Z2Plan plan, Vector2Int p) => plan.Open(p.x, p.y - 1) && plan.Open(p.x, p.y + 1);

        private static void Z2FindRooms(Z2 z)
        {
            void Flood(Vector2Int at, Z2Room room)
            {
                var open = new Queue<Vector2Int>();
                open.Enqueue(at);
                z.RoomAt[at] = room;
                while (open.Count > 0)
                {
                    Vector2Int p = open.Dequeue();
                    room.Cells.Add(p);
                    foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Vector2Int q = p + d;
                        if (!Z2Cell(q.x, q.y) || z.Plan.At(q.x, q.y) != '.' || z.RoomAt.ContainsKey(q)) continue;
                        z.RoomAt[q] = room;
                        open.Enqueue(q);
                    }
                }
                z.Rooms[room.Name] = room;
            }

            foreach (var (at, name) in z.Plan.Names)
            {
                if (!Z2Cell(at.x, at.y)) continue;
                if (z.Plan.At(at.x, at.y) != '.')
                {
                    Report.AppendLine($"평면: 방 이름 {name} ({at.x},{at.y})이 바닥 칸에 있지 않다.");
                    continue;
                }
                if (z.RoomAt.ContainsKey(at)) continue;
                if (!Z2Zones.TryGetValue(name, out IntroZone zone))
                {
                    zone = IntroZone.Clinic;
                    Report.AppendLine("평면: 구역을 모르는 방 " + name + " (진료동 그림으로 칠한다)");
                }
                Flood(at, new Z2Room { Name = name, Zone = zone });
            }
            foreach (var (x, y, name, zone) in Z2CorridorSeeds)
            {
                var at = new Vector2Int(x, y);
                if (z.Plan.At(x, y) != '.' || z.RoomAt.ContainsKey(at)) continue;
                Flood(at, new Z2Room { Name = name, Zone = zone, Corridor = true });
            }
            int loose = Z2Cells().Count(p => z.Plan.At(p.x, p.y) == '.' && !z.RoomAt.ContainsKey(p));
            if (loose > 0) Report.AppendLine($"평면: 이름 없는 바닥 칸 {loose}개 (이웃 방 그림으로 칠한다)");

            // 문 칸마다 양쪽 방 (a = 북쪽·서쪽, b = 남쪽·동쪽)
            foreach (Vector2Int p in Z2Cells().Concat(new[] { new Vector2Int(31, 5) }))
            {
                if (!z.Plan.Door(p.x, p.y)) continue;
                bool across = Z2Across(z.Plan, p);
                Vector2Int a = across ? new Vector2Int(p.x, p.y - 1) : new Vector2Int(p.x - 1, p.y);
                Vector2Int b = across ? new Vector2Int(p.x, p.y + 1) : new Vector2Int(p.x + 1, p.y);
                z.DoorRooms[p] = (RoomName(z, a), a, RoomName(z, b), b);
            }
            Report.AppendLine($"평면: 방 {z.Rooms.Values.Count(r => !r.Corridor)}개 + 복도 {z.Rooms.Values.Count(r => r.Corridor)}개, 문 {z.DoorRooms.Count}개 (문서 {Z2PlanFile})");
        }

        private static string RoomName(Z2 z, Vector2Int cell) =>
            z.RoomAt.TryGetValue(cell, out Z2Room room) ? room.Name : Z2Cell(cell.x, cell.y) ? "?" : "바깥";

        private static bool Z2IsCorridor(Z2 z, string name) => name == "?" || (z.Rooms.TryGetValue(name, out Z2Room r) && r.Corridor);

        private static IntroTiles LoadIntroTiles()
        {
            var t = new IntroTiles();
            foreach (IntroZone zone in System.Enum.GetValues(typeof(IntroZone)))
            {
                var wall = AssetDatabase.LoadAssetAtPath<Tile>(Root + "Tiles/" + WallPrefix + zone + ".asset");
                var floor = AssetDatabase.LoadAssetAtPath<Tile>(Root + "Tiles/" + FloorPrefix + zone + ".asset");
                if (wall == null || floor == null)
                {
                    Report.AppendLine("타일 에셋 없음: " + zone);
                    continue;
                }
                t.Wall[zone] = wall;
                t.Floor[zone] = floor;
            }
            return t;
        }

        #endregion

        #region 씬 바탕

        private static void Z2Context(Ctx c)
        {
            c.Player = Find(c.Scene, "Left/Map Player");
            c.PlayerBody = c.Player.GetComponent<Rigidbody2D>();
            c.Inventory = c.Player.GetComponent<PlayerInventory>();
            c.Reader = Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").GetComponent<RaycastDocumentReader>();
            c.View = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();
            GameObject directorGo = c.Scene.GetRootGameObjects().First(g => g.name == DirectorName);
            c.Director = directorGo.GetComponent<IntroDirector>();

            Transform level = Find(c.Scene, "Left/" + LevelName).transform;
            Transform old = level.Find(Z2RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = Go(Z2RootName, level, Vector2.zero).transform;
            c.Level = root;
            c.Doors = Go("Doors", root, Vector2.zero).transform;
            c.Props = Go("Props", root, Vector2.zero).transform;
            c.Decor = Go("Wall Decor", root, Vector2.zero).transform;
            c.Lights = Go("Lights", root, Vector2.zero).transform;
            c.HallLights = c.Lights;
            c.Paper = Go("Records", root, Vector2.zero).transform;
            c.Items = Go("Items", root, Vector2.zero).transform;
            c.Triggers = Go("Triggers", root, Vector2.zero).transform;
            c.Points = Go("Points", root, Vector2.zero).transform;
            c.Sounds = Go("Ambient Sounds", root, Vector2.zero).transform;
            c.Temp = c.Props;

            c.H = new HospitalCtx
            {
                Flow = directorGo.GetComponent<HospitalFlow>(),
                Waypoints = level.Find("Monster Waypoints")
            };
            GameObject enemy = Find(c.Scene, "Left/Enemy");
            if (enemy != null)
            {
                c.H.Monster = enemy.GetComponent<MonsterFSM>();
                c.H.Capture = enemy.GetComponent<MonsterCapture>();
                c.H.Sounds = enemy.GetComponent<MonsterSounds>();
            }
            if (c.H.Waypoints == null) c.H.Waypoints = Go("Monster Waypoints", level, Vector2.zero).transform;
        }

        // Intro Level 아래에서 2구역과 옛 2구역 자리에 있는 오브젝트를 지운다. 묶음(원점에 있는 빈 그룹)은 안으로 들어가 본다.
        private static void Z2ClearObjects(Ctx c)
        {
            Transform level = Find(c.Scene, "Left/" + LevelName).transform;
            var removed = new List<string>();
            for (int i = level.childCount - 1; i >= 0; i--)
            {
                Transform group = level.GetChild(i);
                if (group.name == Z2RootName) continue;
                if (group.name.StartsWith("Steam Veil") || group.GetComponent<ElevatorArrival>() != null)
                {
                    removed.Add(group.name);
                    Object.DestroyImmediate(group.gameObject);
                    continue;
                }
                int n = Z2ClearUnder(group);
                if (n > 0) removed.Add($"{group.name} {n}");
            }
            Report.AppendLine("지운 옛 오브젝트 (2구역·옛 2구역 자리): " + (removed.Count > 0 ? string.Join(", ", removed) : "없음"));

            // Intro Level 밖(Left 아래)에서 2구역 자리에 있는 것은 지우지 않고 알린다. 07(Left/Enemy)은 연결에서 옮긴다.
            Transform left = Find(c.Scene, "Left").transform;
            foreach (Transform t in left.GetComponentsInChildren<Transform>(true))
            {
                if (t == left || t.IsChildOf(level) || t.name == "Enemy" || (t.parent != null && t.parent.name == "Enemy")) continue;
                if (t.GetComponents<Component>().Length <= 1 || (Vector2)t.position == Vector2.zero || t is RectTransform) continue;
                if (Z2Gone(t.position)) Report.AppendLine("  2구역 자리에 남은 다른 오브젝트 (그대로 둠): " + t.name);
            }
        }

        private static int Z2ClearUnder(Transform t)
        {
            int n = 0;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform ch = t.GetChild(i);
                bool container = ch.childCount > 0 && (Vector2)ch.position == Vector2.zero &&
                                 (ch.GetComponents<Component>().Length == 1 || ch.GetComponent<VentNetwork>() != null);
                if (container)
                {
                    n += Z2ClearUnder(ch);
                    continue;
                }
                if (!Z2Gone(ch.position)) continue;
                Object.DestroyImmediate(ch.gameObject);
                n++;
            }
            return n;
        }

        private static void Z2PaintTiles(Ctx c, Z2 z, int[,] before)
        {
            var walls = Find(c.Scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            GameObject loudGo = Find(c.Scene, "Left/Raycast Map/Walls_LoudPlace");
            Tilemap loud = loudGo != null ? loudGo.GetComponent<Tilemap>() : null;
            var bottom = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            Tilemap[] maps = loud != null ? new[] { walls, loud, bottom } : new[] { walls, bottom };

            // 옛 2구역 자리를 비운다
            int cleared = 0;
            foreach (Tilemap map in maps)
            {
                map.CompressBounds();
                foreach (Vector3Int p in map.cellBounds.allPositionsWithin)
                {
                    if (map.GetTile(p) == null) continue;
                    Vector2Int d = DesignCell(p.x, p.y);
                    if (!Z2DebrisCell(d.x, d.y)) continue;
                    map.SetTile(p, null);
                    cleared++;
                }
            }

            int wallCount = 0, floorCount = 0;
            foreach (Vector2Int d in Z2Cells())
            {
                var cell = (Vector3Int)Cell(d.x, d.y);
                char ch = z.Plan.At(d.x, d.y);
                foreach (Tilemap map in maps) map.SetTile(cell, null);
                if (ch == '#')
                {
                    Tile tile = c.Tiles.Wall[Z2WallZone(z, d, before)];
                    walls.SetTile(cell, tile);
                    loud?.SetTile(cell, tile);
                    wallCount++;
                }
                else if (ch == '.' || ch == '~' || IsDoorChar(ch))
                {
                    IntroZone zone = Z2Bars(d.x, d.y) ? IntroZone.Control : Z2FloorZone(z, d);
                    bottom.SetTile(cell, c.Tiles.Floor[zone]);
                    floorCount++;
                }
            }
            foreach (Tilemap map in maps)
            {
                map.CompressBounds();
                var col = map.GetComponent<TilemapCollider2D>();
                if (col != null) col.ProcessTilemapChanges();
                var composite = map.GetComponent<CompositeCollider2D>();
                if (composite != null) composite.GenerateGeometry();
            }
            Physics2D.SyncTransforms();
            Report.AppendLine($"타일: 옛 2구역 자리 {cleared}칸을 비우고, 2구역에 벽 {wallCount}칸 · 바닥 {floorCount}칸을 칠했다 (철창·유리창 칸은 바닥).");
        }

        private static IntroZone Z2FloorZone(Z2 z, Vector2Int d)
        {
            if (z.RoomAt.TryGetValue(d, out Z2Room room)) return room.Zone;
            // 문·유리 칸은 방 쪽(방이 아닌 복도보다 방을 먼저) 그림을 따른다
            Z2Room best = null;
            foreach (Vector2Int n in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left })
                if (z.RoomAt.TryGetValue(d + n, out Z2Room near) && (best == null || (best.Corridor && !near.Corridor)))
                    best = near;
            return best?.Zone ?? IntroZone.Clinic;
        }

        // 벽 그림: 2구역 밖 바닥과 맞닿으면 그쪽(1구역·메인 홀) 그림을 그대로 잇고, 아니면 이웃한 방 구역 가운데 앞 순서를 따른다.
        private static IntroZone Z2WallZone(Z2 z, Vector2Int d, int[,] before)
        {
            var found = new HashSet<IntroZone>();
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var n = new Vector2Int(d.x + dx, d.y + dy);
                if (!Z2Cell(n.x, n.y))
                {
                    Vector2Int u = Cell(n.x, n.y);
                    if (dx * dy == 0 && IsFloor(before, u.x, u.y)) return (IntroZone)before[u.x, u.y];
                    continue;
                }
                if (Z2Bars(n.x, n.y)) found.Add(IntroZone.Control);
                else if (z.RoomAt.TryGetValue(n, out Z2Room room)) found.Add(room.Zone);
            }
            foreach (IntroZone zone in Z2WallOrder)
                if (found.Contains(zone))
                    return zone;
            return found.Count > 0 ? found.First() : IntroZone.Clinic;
        }

        // 한 방 안에서 벽 그림이 섞이지 않게: 2구역 바닥 칸 둘레의 벽 면마다, 그 방 구역 벽 그림과 다르면 면 그림을 덧씌운다.
        // (JUN 12-07 다듬기의 RaycastWallFaceSkin2D 표를 쓰고, 2구역 칸의 옛 항목은 지운다.)
        private static void Z2WallSkins(Ctx c, Z2 z)
        {
            Transform level = Find(c.Scene, "Left/" + LevelName).transform;
            RaycastWallFaceSkin2D skin = level.GetComponentInChildren<RaycastWallFaceSkin2D>(true);
            if (skin == null)
            {
                Report.AppendLine("벽 면 그림: RaycastWallFaceSkin2D가 없어 건너뛴다.");
                return;
            }
            var walls = Find(c.Scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var texOf = new Dictionary<TileBase, Texture2D>();
            var vso = new SerializedObject(c.View);
            SerializedProperty list = vso.FindProperty("wallTextures");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("tile").objectReferenceValue is TileBase tile && e.FindPropertyRelative("texture").objectReferenceValue is Texture2D tex)
                    texOf[tile] = tex;
            }

            var so = new SerializedObject(skin);
            SerializedProperty texP = so.FindProperty("textures"), faceP = so.FindProperty("faces"), indexP = so.FindProperty("textureIndex");
            var textures = new List<Texture2D>();
            for (int i = 0; i < texP.arraySize; i++) textures.Add(texP.GetArrayElementAtIndex(i).objectReferenceValue as Texture2D);
            var faces = new List<Vector3Int>();
            var index = new List<int>();
            for (int i = 0; i < faceP.arraySize && i < indexP.arraySize; i++)
            {
                Vector3Int f = faceP.GetArrayElementAtIndex(i).vector3IntValue;
                Vector2Int d = DesignCell(f.x, f.y);
                if (Z2Cell(d.x, d.y)) continue;
                faces.Add(f);
                index.Add(indexP.GetArrayElementAtIndex(i).intValue);
            }
            int kept = faces.Count;

            // 바닥 칸에서 동·서·북(유니티 +y)·남 쪽 벽 칸의 면 번호 (RaycastWallFaceSkin2D: 0 동쪽을 보는 면, 1 서쪽, 2 북쪽, 3 남쪽)
            (Vector2Int dir, int face)[] sides = { (Vector2Int.right, 1), (Vector2Int.left, 0), (Vector2Int.up, 3), (Vector2Int.down, 2) };
            foreach (Z2Room room in z.Rooms.Values)
            {
                if (!c.Tiles.Wall.TryGetValue(room.Zone, out Tile own) || !texOf.TryGetValue(own, out Texture2D want)) continue;
                foreach (Vector2Int d in room.Cells)
                {
                    Vector2Int u = Cell(d.x, d.y);
                    foreach (var (dir, face) in sides)
                    {
                        var w = new Vector3Int(u.x + dir.x, u.y + dir.y, 0);
                        Vector2Int wd = DesignCell(w.x, w.y);
                        if (!Z2Cell(wd.x, wd.y)) continue;
                        TileBase tile = walls.GetTile(w);
                        if (tile == null || !texOf.TryGetValue(tile, out Texture2D has) || has == want) continue;
                        int t = textures.IndexOf(want);
                        if (t < 0)
                        {
                            textures.Add(want);
                            t = textures.Count - 1;
                        }
                        faces.Add(new Vector3Int(w.x, w.y, face));
                        index.Add(t);
                    }
                }
            }
            skin.Set(textures.ToArray(), faces.ToArray(), index.ToArray());
            EditorUtility.SetDirty(skin);
            Report.AppendLine($"벽 면 그림: 2구역 밖 {kept}면은 그대로 두고, 2구역 방 안쪽 {faces.Count - kept}면을 그 방 벽 그림으로 맞췄다.");
        }

        #endregion

        #region 문

        // 문 칸 → (생김새, 잠김 문구). 적지 않은 문은 진료실 문(Clinic). 빗장 문(^ > v <)·원격 문(R)은 Z2LockText가 문구를 정한다.
        private static readonly Dictionary<Vector2Int, IntroDoor> Z2DoorLooks = new()
        {
            [new(26, 0)] = IntroDoor.Fire, // 1구역 환자 이송 통로 → 특수검사실
            [new(29, -16)] = IntroDoor.Steel, [new(36, -12)] = IntroDoor.Steel, // 격리실
            [new(27, -10)] = IntroDoor.Security, // 제어실
            [new(40, -16)] = IntroDoor.Bolted, [new(44, -13)] = IntroDoor.Staff, // 기밀문서실 → 연구책임자실, 연구책임자실
            [new(44, -11)] = IntroDoor.Security, [new(48, -11)] = IntroDoor.Blast, // 제한구역 통로, 엘리베이터 전실
            [new(47, -14)] = IntroDoor.Elevator, [new(48, -14)] = IntroDoor.Elevator,
            [new(37, -10)] = IntroDoor.Fire, [new(39, -5)] = IntroDoor.Metal, [new(43, -5)] = IntroDoor.Metal, // 연구동 복도, 안치실, 화장로실
            [new(27, -8)] = IntroDoor.Theatre, [new(30, -5)] = IntroDoor.Theatre, [new(27, -3)] = IntroDoor.Bolted, // 특수 처치실
            [new(32, -7)] = IntroDoor.Staff, [new(32, -3)] = IntroDoor.Ward, [new(39, 1)] = IntroDoor.Ward, [new(31, 2)] = IntroDoor.Bolted,
            [new(41, -1)] = IntroDoor.Metal, [new(47, -2)] = IntroDoor.Security, // 환자 인계실
            [new(29, 3)] = IntroDoor.Clinic, [new(42, 4)] = IntroDoor.Clinic,
            [new(47, 5)] = IntroDoor.Theatre, [new(47, 8)] = IntroDoor.Theatre, [new(47, 11)] = IntroDoor.Theatre,
            [new(34, 7)] = IntroDoor.Bolted, [new(34, 8)] = IntroDoor.Bolted, // 메인 홀 동쪽 벽 지름길
            [new(40, 10)] = IntroDoor.Clinic, [new(35, 13)] = IntroDoor.Fire, [new(41, 13)] = IntroDoor.Fire,
            [new(46, 14)] = IntroDoor.Clinic, [new(48, 14)] = IntroDoor.Clinic
        };

        // 열리지 않는 문의 문구. 빗장은 "반대편"에서 걸렸다고만 하고, 이쪽에서 푸는 문은 빗장 손잡이(Z2Bolts)가 따로 있다.
        private static string Z2LockText(Z2 z, Vector2Int p, char ch)
        {
            if (p == new Vector2Int(29, -16)) return "반대편에 빗장이 걸려 있다. 안에서 무언가 숨 쉬는 소리가 난다.";
            if (p == new Vector2Int(36, -12)) return "잠겨 있다. 안쪽에서 무언가 문에 몸을 부딪친다.";
            if (p.x == 47 && p.y == -14 || p.x == 48 && p.y == -14) return "엘리베이터가 이 층에 없다.";
            return ch switch
            {
                '^' or '>' or 'v' or '<' => "반대편에 빗장이 걸려 있다.",
                'R' => "꿈쩍하지 않는다. 어딘가에서 원격으로 잠가 둔 문이다.",
                'L' => "잠겨 있다.",
                _ => null
            };
        }

        // IntroBuilder.BuildDoors와 같은 방식 (문짝, 여닫는 소리, 잠긴 문은 StoryGate + NavMesh 구멍)
        private static readonly Vector2Int Z2LiftDoorWest = new(47, -14), Z2LiftDoorEast = new(48, -14);

        private static void Z2BuildDoors(Ctx c, Z2 z)
        {
            foreach (var (cellD, rooms) in z.DoorRooms)
            {
                if (!Z2Cell(cellD.x, cellD.y)) continue; // 메인 홀 (31,5)은 홀 빌더의 문을 쓴다 (Z2Bolts)
                if (cellD == Z2LiftDoorWest) continue; // 승강기 문은 (48,-14) 하나로 두 칸을 덮는다
                char ch = z.Plan.At(cellD.x, cellD.y);
                IntroDoor look = Z2DoorLooks.TryGetValue(cellD, out IntroDoor spec) ? spec : IntroDoor.Clinic;
                string locked = Z2LockText(z, cellD, ch);
                var def = new DoorSpec { Cell = cellD, Look = look, Name = $"Door {rooms.a} · {rooms.b} ({cellD.x},{cellD.y})", LockedMessage = locked };

                Vector2Int u = Cell(cellD.x, cellD.y);
                bool horizontalWall = Z2Across(z.Plan, cellD);
                float angle = horizontalWall ? 0f : 90f;
                // 문짝이 미끄러져 들어갈 벽 쪽 (양쪽이 다 벽이면 +). 두 칸짜리 엘리베이터 문은 서로 바깥쪽으로 갈라진다.
                bool slidePositive = horizontalWall ? IsWall(c.Grid, u.x + 1, u.y) : IsWall(c.Grid, u.x, u.y + 1);

                bool wide = cellD == Z2LiftDoorEast;
                GameObject go = Go(def.Name, c.Doors, new Vector2(wide ? u.x : u.x + 0.5f, u.y + 0.5f), angle);
                go.layer = WallLayer;
                go.tag = "Wall";
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(wide ? 2f : 1f, 0.12f);
                var surface = go.AddComponent<RaycastWallSurface2D>();
                S(surface, "image", HospitalDoorTexture(look) ?? DoorTexture(def));
                var door = go.AddComponent<RaycastDoor2D>();
                S(door, "slideOffset", new Vector2((slidePositive ? 1.02f : -1.02f) * (wide ? 2f : 1f), 0f));
                S(door, "openSpeed", look switch
                {
                    IntroDoor.Elevator => 0.8f, IntroDoor.Blast => 0.6f, IntroDoor.Security => 1.0f, _ => 1.5f
                });
                S(door, "startOpen", false);
                S(door, "canPeek", false);
                S(door, "canToggle", true);
                c.DoorByName[def.Name] = door;
                if (look != IntroDoor.Elevator)
                    S(go.AddComponent<DoorVoice>(), "weight", (int)(look switch
                    {
                        IntroDoor.Glass => DoorVoice.Weight.Glass,
                        IntroDoor.Staff or IntroDoor.Ward or IntroDoor.Clinic or IntroDoor.Back or IntroDoor.Theatre => DoorVoice.Weight.Light,
                        _ => DoorVoice.Weight.Heavy
                    }));

                if (locked == null) continue;
                var gate = go.AddComponent<StoryGate>();
                S(gate, "locked", true);
                S(gate, "lockedMessage", locked);
                door.enabled = false;
                var block = go.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.size = new Vector3(wide ? 2f : 1f, 0.4f, 1f);
                block.carving = true;
                S(gate, "block", block);
                c.Gates[def.Name] = gate;
                z.Gates[cellD] = gate;
            }
            Report.AppendLine($"문: {z.DoorRooms.Count}개 (잠긴 문 {z.Gates.Count}개)");
        }

        // 빗장 문 (^ > v <): 여는 쪽에 손으로 푸는 빗장을 단다. 격리실 두 문은 07이 갇힌 쪽이라 달지 않는다.
        // 메인 홀 (31,5)은 홀 빌더가 세운 "Door 2구역 (메인 홀 동쪽)"을 찾아 쓴다.
        private static void Z2Bolts(Ctx c, Z2 z)
        {
            var never = new HashSet<Vector2Int> { new(29, -16), new(36, -12) };
            int made = 0;
            foreach (var (p, _) in z.DoorRooms)
            {
                char ch = z.Plan.At(p.x, p.y);
                if (ch is not ('^' or '>' or 'v' or '<') || never.Contains(p)) continue;
                // 문 오브젝트의 앞(+up)은 가로 벽이면 북쪽, 세로 벽이면 서쪽이다
                float side = ch is '^' or '<' ? 1f : -1f;
                string name;
                if (Z2Cell(p.x, p.y))
                {
                    StoryGate gate = z.Gate(p.x, p.y);
                    if (gate == null) continue;
                    name = gate.name;
                }
                else
                {
                    name = Z2HallDoorName;
                    if (!Z2AdoptHallDoor(c, p)) continue;
                }
                DoorBolt(c, name, side, $"z2_bolt_{p.x}_{p.y}");
                if (c.Gates.TryGetValue(name, out StoryGate g))
                {
                    UseSpot spot = c.Triggers.GetComponentsInChildren<UseSpot>(true).LastOrDefault(s => s.name.Contains(name));
                    if (spot != null) S(spot, "holdSeconds", 2.5f);
                    z.Gates[p] = g;
                }
                made++;
            }
            Report.AppendLine($"빗장: 한쪽에서만 푸는 문 {made}개에 빗장 손잡이를 달았다 (손 피 15 필요, 10 소모, 2.5초 누르기).");
        }

        // 메인 홀 북쪽 벽 (31,5) 문: 홀 빌더가 세운 문을 찾아 잠그고 c.Gates에 올린다. 지난번에 단 빗장은 떼어 낸다.
        private static bool Z2AdoptHallDoor(Ctx c, Vector2Int p)
        {
            RaycastDoor2D door = c.Scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RaycastDoor2D>(true))
                .FirstOrDefault(d => d.name == Z2HallDoorName) ?? c.Scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<RaycastDoor2D>(true))
                .FirstOrDefault(d => Vector2.Distance(d.transform.position, P(p.x + 0.5f, p.y + 0.5f)) < 0.3f);
            if (door == null)
            {
                Report.AppendLine($"빗장: 메인 홀 2구역 문 ({p.x},{p.y})을 못 찾았다.");
                return false;
            }
            for (int i = door.transform.childCount - 1; i >= 0; i--)
                if (door.transform.GetChild(i).name == "Bolt (빗장)")
                    Object.DestroyImmediate(door.transform.GetChild(i).gameObject);
            // 홀 빌더나 예전 빌드가 남긴 빗장 손잡이 (지운 빗장을 가리킨다). DoorBolt가 새로 단다.
            foreach (UseSpot old in c.Scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UseSpot>(true))
                         .Where(s => s.name == "Use · " + Z2HallDoorName + " 빗장" && !s.transform.IsChildOf(c.Level)).ToList())
                Object.DestroyImmediate(old.gameObject);
            StoryGate gate = door.GetComponent<StoryGate>();
            if (gate == null)
            {
                gate = door.gameObject.AddComponent<StoryGate>();
                var block = door.GetComponent<NavMeshObstacle>() ?? door.gameObject.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.size = new Vector3(1f, 0.4f, 1f);
                block.carving = true;
                S(gate, "block", block);
            }
            S(gate, "locked", true);
            S(gate, "lockedMessage", "반대편에 빗장이 걸려 있다.");
            door.enabled = false;
            c.Gates[Z2HallDoorName] = gate;
            if (door.name != Z2HallDoorName) door.name = Z2HallDoorName;
            return true;
        }

        #endregion

        #region 진행 연결

        private static void Z2Wire(Ctx c, Z2 z)
        {
            HospitalFlow f = c.H.Flow;
            if (f == null)
            {
                Report.AppendLine("연결: HospitalFlow가 없다.");
                return;
            }
            var so = new SerializedObject(f);

            // 07이 1구역에서 깨어나는 곳이 새 2구역 자리에 있었으면 1구역 안쪽으로 옮긴다.
            var ward = so.FindProperty("wardWake").objectReferenceValue as Transform;
            if (ward == null || Z2Gone(ward.position))
            {
                Vector2 at = Z2WardWakeSpot(c);
                Transform points = Find(c.Scene, "Left/" + LevelName + "/Points").transform;
                ward = Point(points, "Ward Wake (07이 깨어나는 곳)", at.x, at.y);
                so.FindProperty("wardWake").objectReferenceValue = ward;
                Report.AppendLine($"연결: 07이 1구역에서 깨어나는 곳을 1구역 ({at.x:0.0},{at.y:0.0})로 옮겼다 (전 자리는 새 2구역 안).");
            }
            if (c.H.Monster != null && Z2Gone(c.H.Monster.transform.position)) c.H.Monster.transform.position = ward.position;

            // 07이 갇힌 격리실 안 칸 (x 33~34, y -14~-12). 제어실 스위치 앞에서 철창 너머로 마주 보인다.
            z.IsoFrom = Point(c.Points, "Lift Chase From (격리실 안 칸)", 34.1f, -12.5f, FaceW);
            so.FindProperty("zone2Wake").objectReferenceValue = Point(c.Points, "Zone2 Wake (격리실)", 34.1f, -12.5f);
            Rects(so, "zone1Area", URect(0, -17, 26, 5));
            Rect[] zone2 = { URect(26, -17, 51, 5), URect(34, 5, 51, 19) };
            Rects(so, "zone2Area", zone2);

            // 밝기: 옛 1구역·메인 홀 칸은 새 경계까지 줄이고, 2구역 칸은 빼고 새로 넣는다. 3구역은 그대로.
            // 12-07 다듬기에서 2구역을 0.38~0.42로 올렸다 (0.25 아래는 480×270 디더링 뒤 까맣다).
            SerializedProperty rectsP = so.FindProperty("ambientRects"), levelsP = so.FindProperty("ambientLevels");
            var rects = new List<Rect>();
            var levels = new List<float>();
            for (int i = 0; i < rectsP.arraySize && i < levelsP.arraySize; i++)
            {
                Rect r = rectsP.GetArrayElementAtIndex(i).rectValue;
                float x0 = r.xMin, x1 = r.xMax, y0 = Top + 1 - r.yMax, y1 = Top + 1 - r.yMin;
                if (Z2Gone(new Vector2(r.center.x, r.center.y))) continue;
                if (x0 < 26f && x1 > 26f && y0 < 5f) x1 = 26f;
                if (x0 < 34f && x1 > 34f && y1 > 5f) x1 = 34f;
                rects.Add(URect(x0, y0, x1, y1));
                levels.Add(levelsP.GetArrayElementAtIndex(i).floatValue);
            }
            (Rect area, float level)[] mine =
            {
                (URect(30, -17, 37, -11), 0.36f), // 격리실
                (URect(40, -11, 47, -4), 0.37f), // 안치실·화장로실
                (URect(26, -17, 51, 5), 0.4f),
                (URect(34, 5, 51, 19), 0.41f)
            };
            int insert = rects.FindIndex(r => r.xMin >= 96f);
            if (insert < 0) insert = rects.Count;
            rects.InsertRange(insert, mine.Select(m => m.area));
            levels.InsertRange(insert, mine.Select(m => m.level));
            Rects(so, "ambientRects", rects.ToArray());
            levelsP.arraySize = levels.Count;
            for (int i = 0; i < levels.Count; i++) levelsP.GetArrayElementAtIndex(i).floatValue = levels[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // 엘리베이터 첫 추격 (3구역 UndergroundFlow)
            var u = c.Director.GetComponent<UndergroundFlow>();
            if (u == null)
            {
                Report.AppendLine("연결: UndergroundFlow가 없어 스위치 뒤 추격과 B2 내려가기를 잇지 못했다.");
                return;
            }
            S(u, "lift", z.Lift);
            S(u, "liftDoor", z.Gate(48, -14));
            S(u, "liftBurstDoor", z.Gate(36, -12));
            S(u, "liftFrom", z.IsoFrom);
            S(u, "liftCheckpoint", z.ControlPoint);
            S(u, "liftChaseDelay", 1.2f);
            // 철창 연출: 07이 안 칸에서 나와 제어실 철창 (x 29)에 부딪히고, 곧바로 철창 옆 잠긴 문 (29,-16)을 부수고 제어실로 들어온다.
            // 문 안쪽은 쓰러진 비품장이 막고 있다가 밀려난다. 그 사이 격리실 동쪽 문 (36,-12)도 열린다.
            S(u, "rushVia", Point(c.Points, "Lift Chase Via (격리실 안 칸 입구)", 32.3f, -12.5f, FaceW));
            S(u, "grateFront", Point(c.Points, "Lift Chase Grate (제어실 철창 앞, 격리실 쪽)", 29.9f, -12.5f, FaceW));
            S(u, "breakDoor", z.Gate(29, -16));
            S(u, "breakFront", Point(c.Points, "Lift Chase Break (제어실 옆문 앞, 격리실 쪽)", 30.45f, -15.5f, FaceW));
            S(u, "breakBlocker", z.BreakBlocker);
            var uso = new SerializedObject(u);
            uso.FindProperty("liftCar").rectValue = URect(47, -16, 49, -14);
            Rects(uso, "liftArea", zone2);
            uso.ApplyModifiedPropertiesWithoutUndo();
            if (z.Lift != null) OnUse(z.Lift, "onCalled", u.OnElevatorCalled);
            if (c.H.LiftButton != null) OnUse(c.H.LiftButton, "onUsed", u.Descend);
            Report.AppendLine("연결: 제어실 스위치 → 원격 문 (48,-11) 열림 · 전용 승강기 호출 → 1.2초 뒤 07이 제어실 철창에 부딪히고 옆문 (29,-16)을 부순다 (격리실 문 (36,-12)도 열린다) → 승강기 칸에서 B2.");
        }

        // 1구역 동쪽 안쪽의 넓은 바닥 칸 (07이 처음 깨어나는 곳)
        private static Vector2 Z2WardWakeSpot(Ctx c)
        {
            Vector2 best = new(20.5f, -7.5f);
            float bestScore = float.MaxValue;
            for (int y = -14; y <= -2; y++)
            for (int x = 14; x <= 24; x++)
            {
                Vector2Int u = Cell(x, y);
                if (!IsFloor(c.Grid, u.x, u.y) || c.Grid[u.x, u.y] == (int)IntroZone.Garden) continue;
                int open = 0;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (IsFloor(c.Grid, u.x + dx, u.y + dy))
                        open++;
                float score = Vector2.Distance(new Vector2(x, y), new Vector2(23f, -7f)) - open * 0.6f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = new Vector2(x + 0.5f, y + 0.5f);
            }
            return best;
        }

        // 방 이름 띄우기 (AreaNames): 2구역 자리의 옛 이름을 빼고 새 방을 사각형으로 나눠 넣는다. 이름 없는 복도는 넣지 않는다.
        private static void Z2Areas(Ctx c, Z2 z)
        {
            var names = c.Director.GetComponent<AreaNames>();
            if (names == null) return;
            var so = new SerializedObject(names);
            SerializedProperty list = so.FindProperty("areas");
            var kept = new List<(string name, RectInt cells)>();
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                RectInt r = e.FindPropertyRelative("cells").rectIntValue;
                if (Z2Gone(new Vector2(r.x + r.width * 0.5f, r.y + r.height * 0.5f))) continue;
                kept.Add((e.FindPropertyRelative("name").stringValue, r));
            }
            foreach (Z2Room room in z.Rooms.Values)
            {
                if (room.Corridor) continue;
                foreach (RectInt design in Z2Rects(room.Cells))
                    kept.Add((room.Name, UnityRect(design)));
            }
            list.arraySize = kept.Count;
            for (int i = 0; i < kept.Count; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = kept[i].name;
                e.FindPropertyRelative("cells").rectIntValue = kept[i].cells;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 칸 모음을 사각형 몇 개로 (가로 줄을 먼저 잡고 아래로 늘린다). 설계 좌표.
        private static List<RectInt> Z2Rects(List<Vector2Int> cells)
        {
            var left = new HashSet<Vector2Int>(cells);
            var result = new List<RectInt>();
            foreach (Vector2Int start in cells.OrderBy(p => p.y).ThenBy(p => p.x))
            {
                if (!left.Contains(start)) continue;
                int x1 = start.x;
                while (left.Contains(new Vector2Int(x1 + 1, start.y))) x1++;
                int y1 = start.y;
                while (Enumerable.Range(start.x, x1 - start.x + 1).All(x => left.Contains(new Vector2Int(x, y1 + 1)))) y1++;
                for (int y = start.y; y <= y1; y++)
                for (int x = start.x; x <= x1; x++)
                    left.Remove(new Vector2Int(x, y));
                result.Add(new RectInt(start.x, start.y, x1 - start.x + 1, y1 - start.y + 1));
            }
            return result;
        }

        #endregion

        #region 확인

        private static void Z2Checks(Ctx c, Z2 z)
        {
            // 1) 2구역 안 바닥이 빈칸(바깥)에 맞닿은 곳
            var leaks = new List<string>();
            foreach (Vector2Int d in Z2Cells())
            {
                Vector2Int u = Cell(d.x, d.y);
                if (!IsFloor(c.Grid, u.x, u.y)) continue;
                foreach (Vector2Int n in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (!IsFloor(c.Grid, u.x + n.x, u.y + n.y) && !IsWall(c.Grid, u.x + n.x, u.y + n.y))
                        leaks.Add($"({d.x},{d.y})");
            }
            Report.AppendLine(leaks.Count == 0 ? "확인: 2구역 바닥이 바깥으로 새는 곳 없음." : "확인: 바깥과 맞닿은 바닥 " + string.Join(" ", leaks.Distinct().Take(20)));

            // 2) 걸어서 닿는 방. 1구역 문 (26,0)에서 시작해 바닥, 보통 문, 여는 쪽에서 다가간 빗장 문, 환풍구로 넘어간다.
            //    원격 문(R)·잠긴 문(L)·격리실 문은 막힌 것으로 본다. 제어실 스위치 전에는 엘리베이터 전실·승강기·격리실에 닿지 않아야 한다.
            var ventLinks = Z2VentLinks(z);
            var seen = new HashSet<Vector2Int>();
            var open = new Queue<Vector2Int>();
            var start = new Vector2Int(27, 0);
            open.Enqueue(start);
            seen.Add(start);
            while (open.Count > 0)
            {
                Vector2Int p = open.Dequeue();
                var next = new List<Vector2Int>();
                foreach (Vector2Int n in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) next.Add(p + n);
                if (ventLinks.TryGetValue(p, out List<Vector2Int> linked)) next.AddRange(linked);
                foreach (Vector2Int q in next)
                {
                    if (seen.Contains(q) || !Z2Cell(q.x, q.y) || Z2Bars(q.x, q.y) || !z.Plan.Open(q.x, q.y)) continue;
                    char ch = z.Plan.At(q.x, q.y);
                    if (ch is 'R' or 'L' || q == new Vector2Int(29, -16) || q == new Vector2Int(36, -12) || q.y == -14 && (q.x == 47 || q.x == 48)) continue;
                    // 빗장 문은 여는 쪽(문자가 가리키는 쪽)에서 다가갈 때만 지나간다. 한 번 풀면 양쪽으로 다닌다.
                    if (ch is '^' && p.y >= q.y || ch is 'v' && p.y <= q.y || ch is '<' && p.x >= q.x || ch is '>' && p.x <= q.x)
                    {
                        Vector2Int from = ch switch { '^' => q + Vector2Int.down, 'v' => q + Vector2Int.up, '<' => q + Vector2Int.left, _ => q + Vector2Int.right };
                        if (!seen.Contains(from)) continue;
                    }
                    seen.Add(q);
                    open.Enqueue(q);
                }
            }
            string[] unreached = z.Rooms.Values.Where(r => !r.Cells.Any(seen.Contains)).Select(r => r.Name).ToArray();
            Report.AppendLine("확인: 1구역 문 (26,0)에서 걸어서(환풍구 포함) 닿지 않는 방 = " + (unreached.Length == 0 ? "없음" : string.Join(", ", unreached)) +
                              " (스위치 전이라 격리실, 엘리베이터 전실, 전용 승강기여야 한다)");

            Vector2Int west = Cell(25, 0);
            Report.AppendLine(IsFloor(c.Grid, west.x, west.y)
                ? "확인: 1구역 쪽 (25,0)이 바닥이라 1구역 환자 이송 통로에서 2구역 문 (26,0)으로 들어온다."
                : "확인: 1구역 쪽 (25,0)이 벽이다. 1구역 환자 이송 통로에서 2구역 문 (26,0)으로 들어오지 못한다.");

            // 3) 끊어진 참조 (지운 옛 오브젝트를 가리키던 필드)
            var missing = new List<string>();
            foreach (GameObject root in c.Scene.GetRootGameObjects())
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var mso = new SerializedObject(mb);
                SerializedProperty it = mso.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                        missing.Add($"{mb.gameObject.name}.{mb.GetType().Name}.{it.propertyPath}");
                }
            }
            Report.AppendLine(missing.Count == 0
                ? "확인: 끊어진 참조 없음."
                : $"확인: 끊어진 참조 {missing.Count}개 — " + string.Join(", ", missing.Take(25)));
        }

        #endregion
    }
}
