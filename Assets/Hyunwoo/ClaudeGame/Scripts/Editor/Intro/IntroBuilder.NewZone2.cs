using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Save;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo._Scripts.Write;
using Hyunwoo.BloodPack;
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
    // JUN 씬(Assets/JUN/Scene/RealHyunzun_Main.unity)의 2구역(검사·처치부)을 Docs/ZonePlan/plans/1-2구역.txt 평면대로 새로 짓는다.
    // 메뉴: Tools/Claude Game/2구역 새로 짓기 (JUN Main · ZonePlan). 다시 눌러도 같은 결과가 나온다.
    //  · 평면([평면] [환풍구] [이름])은 실행할 때마다 문서에서 읽는다. 문서를 고치고 다시 누르면 맵이 따라온다.
    //  · 2구역 = 설계 칸 {x 25~50, y -17~4} ∪ {x 34~50, y 5~18}. 그 안의 타일과 오브젝트, 옛 2구역 자리(x 51~95, y -17 북쪽)는 지우고 새로 깐다.
    //    1구역(x 0~24)·메인 홀·도입부·3구역(x 96~)은 건드리지 않는다. 1구역 쪽 (24,0)을 바닥으로 여는 일은 1구역 담당(JUN) 몫이다.
    //  · 진행: 제어실 스위치 → 제한구역 문이 열리고 전용 엘리베이터를 부른다 → 바로 격리 처치실 문이 열리고 07이 나온다 (UndergroundFlow 첫 추격).
    // 그림 방침 (AGENTS.md, 예외 없음): 실사 로우폴리. 가구·장치는 RaycastBox2D·LowPolyProp 입체, 새 문표는 PhotoSurface 사진 판 위에 쓴다.
    public static partial class IntroBuilder
    {
        public const string Z2ScenePath = "Assets/JUN/Scene/RealHyunzun_Main.unity";
        private const string Z2PlanFile = "Docs/ZonePlan/plans/1-2구역.txt";
        private const string Z2RootName = "Zone 2 · 검사·처치부 (ZonePlan)";
        private const string Z2NavMeshPath = "Assets/JUN/Map/NavMesh-JUN.asset";
        private const string Z2VentRootName = "Vents (환풍구)";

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
            Z2RecordSet records = Z2BuildRecords();

            Z2Context(c);
            int[,] before = ReadGrid(scene, c.Tiles);
            Z2ClearObjects(c);
            Z2PaintTiles(c, z, before);
            c.Grid = ReadGrid(scene, c.Tiles);

            Z2BuildDoors(c, z);
            Z2DoorSigns(c, z);
            Z2Furnish(c, z, records);
            Z2ControlRoom(c, z);
            Z2Elevator(c, z);
            Z2Vents(c, z);
            Z2Wire(c, z);
            Z2Areas(c, z);
            Z2Brain(c, records);
            Z2Checks(c, z);
            BakeHospitalNavMesh(c, Z2NavMeshPath);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "JUN RealHyunzun_Main 2구역(검사·처치부, ZonePlan) 새로 짓기 완료\n");
            return Report.ToString();
        }

        #region 평면

        private sealed class Z2Plan
        {
            public readonly Dictionary<Vector2Int, char> Map = new();
            public readonly Dictionary<Vector2Int, char> Vent = new();
            public readonly List<(Vector2Int at, string name)> Names = new();
            public char At(int x, int y) => Map.TryGetValue(new Vector2Int(x, y), out char ch) ? ch : ' ';
            public bool Open(int x, int y) => At(x, y) is '.' or 'D' or 'L';
        }

        private sealed class Z2Room
        {
            public string Name;
            public IntroZone Zone;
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
            public Transform IsoFrom, ControlPoint;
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

        // 2구역 설계 칸
        private static bool Z2Cell(int x, int y) => (x >= 25 && x <= 50 && y >= -17 && y <= 4) || (x >= 34 && x <= 50 && y >= 5 && y <= 18);

        // 옛 2구역(중앙진료부·증축 구역·엘리베이터 홀)이 있던 자리. 3구역(x 96~)은 남긴다.
        private static bool Z2DebrisCell(int x, int y) => (x >= 51 && x < 96) || (y < -17 && x >= 25 && x < 96);

        private static bool Z2Gone(Vector2 world)
        {
            int x = Mathf.FloorToInt(world.x), y = Mathf.FloorToInt(Top + 1 - world.y);
            return Z2Cell(x, y) || Z2DebrisCell(x, y);
        }

        private static IEnumerable<Vector2Int> Z2Cells()
        {
            for (int y = -17; y <= 18; y++)
            for (int x = 25; x <= 50; x++)
                if (Z2Cell(x, y))
                    yield return new Vector2Int(x, y);
        }

        // 방 구역 (벽·바닥 그림). 이름은 문서 [이름]과 같다.
        private static readonly Dictionary<string, IntroZone> Z2Zones = new()
        {
            ["X선 촬영실"] = IntroZone.Exam, ["CT 검사실"] = IntroZone.Exam, ["초음파실"] = IntroZone.Exam, ["내시경실"] = IntroZone.Exam,
            ["심전도실"] = IntroZone.Exam, ["채혈실"] = IntroZone.Exam,
            ["검사 복도"] = IntroZone.Clinic, ["검사 대기실"] = IntroZone.Clinic, ["환자 이송 통로"] = IntroZone.Clinic, ["환자 탈의실"] = IntroZone.Clinic,
            ["회복실"] = IntroZone.Care, ["약품 준비실"] = IntroZone.Care, ["환자 이송 복도"] = IntroZone.Care, ["이송 대기실"] = IntroZone.Care,
            ["격리실 앞 복도"] = IntroZone.Care,
            ["수술 준비실"] = IntroZone.Surgery, ["수술실"] = IntroZone.Surgery, ["격리 처치실"] = IntroZone.Surgery,
            ["제어실"] = IntroZone.Control,
            ["이송 통로"] = IntroZone.Transfer, ["이송 장비실"] = IntroZone.Transfer,
            ["직원 통로"] = IntroZone.Staff, ["중앙 통로"] = IntroZone.Staff, ["의료진 탈의실"] = IntroZone.Staff, ["의료진 복도"] = IntroZone.Staff,
            ["책임자 사무실"] = IntroZone.Office,
            ["청소 도구실"] = IntroZone.Service,
            ["엘리베이터 홀"] = IntroZone.Restricted, ["엘리베이터 전실"] = IntroZone.Restricted, ["전용 엘리베이터"] = IntroZone.Restricted
        };

        // 두 구역 사이 벽은 어느 쪽 그림을 따를지 (앞이 먼저)
        private static readonly IntroZone[] Z2WallOrder =
        {
            IntroZone.Surgery, IntroZone.Exam, IntroZone.Control, IntroZone.Restricted, IntroZone.Office, IntroZone.Care,
            IntroZone.Transfer, IntroZone.Service, IntroZone.Staff, IntroZone.Clinic
        };

        // 제어실 남쪽 고정 철창 칸 (평면에서는 벽 #). 바닥으로 칠하고 철창 소품을 세운다.
        private static bool Z2Bars(int x, int y) => y == -12 && x >= 45 && x <= 47;

        private static void Z2FindRooms(Z2 z)
        {
            foreach (var (at, name) in z.Plan.Names)
            {
                if (!Z2Cell(at.x, at.y)) continue;
                if (z.Plan.At(at.x, at.y) != '.')
                {
                    Report.AppendLine($"평면: 방 이름 {name} ({at.x},{at.y})이 바닥 칸에 있지 않다.");
                    continue;
                }
                if (z.RoomAt.ContainsKey(at)) continue;
                var room = new Z2Room { Name = name, Zone = Z2Zones.TryGetValue(name, out IntroZone zone) ? zone : IntroZone.Clinic };
                if (!Z2Zones.ContainsKey(name)) Report.AppendLine("평면: 구역을 모르는 방 " + name + " (진료동 그림으로 칠한다)");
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
                z.Rooms[name] = room;
            }
            int loose = Z2Cells().Count(p => z.Plan.At(p.x, p.y) == '.' && !z.RoomAt.ContainsKey(p));
            if (loose > 0) Report.AppendLine($"평면: 이름 없는 바닥 칸 {loose}개 (진료동 그림으로 칠한다)");

            // 문 칸마다 양쪽 방
            foreach (Vector2Int p in Z2Cells())
            {
                if (z.Plan.At(p.x, p.y) is not ('D' or 'L')) continue;
                bool across = z.Plan.At(p.x - 1, p.y) == '#' && z.Plan.At(p.x + 1, p.y) == '#';
                Vector2Int a = across ? new Vector2Int(p.x, p.y - 1) : new Vector2Int(p.x - 1, p.y);
                Vector2Int b = across ? new Vector2Int(p.x, p.y + 1) : new Vector2Int(p.x + 1, p.y);
                z.DoorRooms[p] = (RoomName(z, a), a, RoomName(z, b), b);
            }
            Report.AppendLine($"평면: 방 {z.Rooms.Count}개, 문 {z.DoorRooms.Count}개 (문서 {Z2PlanFile})");
        }

        private static string RoomName(Z2 z, Vector2Int cell) =>
            z.RoomAt.TryGetValue(cell, out Z2Room room) ? room.Name : Z2Cell(cell.x, cell.y) ? "?" : "바깥";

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
                c.H.Monster = enemy.GetComponent<TemporaryMonsterAI>();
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
                char ch = Z2Bars(d.x, d.y) ? '.' : z.Plan.At(d.x, d.y);
                foreach (Tilemap map in maps) map.SetTile(cell, null);
                if (ch == '#')
                {
                    Tile tile = c.Tiles.Wall[Z2WallZone(z, d, before)];
                    walls.SetTile(cell, tile);
                    loud?.SetTile(cell, tile);
                    wallCount++;
                }
                else if (ch is '.' or 'D' or 'L')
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
            Report.AppendLine($"타일: 옛 2구역 자리 {cleared}칸을 비우고, 2구역에 벽 {wallCount}칸 · 바닥 {floorCount}칸을 칠했다 (제어실 철창 3칸은 바닥).");
        }

        private static IntroZone Z2FloorZone(Z2 z, Vector2Int d)
        {
            if (z.RoomAt.TryGetValue(d, out Z2Room room)) return room.Zone;
            foreach (Vector2Int n in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left })
                if (z.RoomAt.TryGetValue(d + n, out Z2Room near))
                    return near.Zone;
            return IntroZone.Clinic;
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

        #endregion

        #region 문

        // 문 칸 → (생김새, 잠김 문구). 적지 않은 문은 진료실 문(Clinic).
        private static readonly Dictionary<Vector2Int, (IntroDoor look, string locked)> Z2DoorLooks = new()
        {
            [new(36, -12)] = (IntroDoor.Theatre, "반대편에 걸쇠가 걸려 있다."),
            [new(49, -12)] = (IntroDoor.Security, "안쪽에서 무언가에 막혀 꿈쩍하지 않는다."),
            [new(46, -9)] = (IntroDoor.Steel, "잠겨 있다. 안에서 무언가 문에 몸을 부딪친다."),
            [new(46, 13)] = (IntroDoor.Blast, "제한구역 문이다. 제어실에서 풀어야 열린다."),
            [new(48, 15)] = (IntroDoor.Elevator, "엘리베이터가 이 층에 없다."),
            [new(36, -8)] = (IntroDoor.Theatre, null), [new(38, -5)] = (IntroDoor.Theatre, null),
            [new(43, -1)] = (IntroDoor.Fire, null), [new(25, 0)] = (IntroDoor.Fire, null),
            [new(44, 12)] = (IntroDoor.Fire, null), [new(41, 14)] = (IntroDoor.Fire, null),
            [new(43, 1)] = (IntroDoor.Ward, null),
            [new(49, 6)] = (IntroDoor.Metal, null), [new(47, 8)] = (IntroDoor.Metal, null),
            [new(39, 14)] = (IntroDoor.Back, null),
            [new(38, -10)] = (IntroDoor.Staff, null), [new(34, -1)] = (IntroDoor.Staff, null), [new(38, -1)] = (IntroDoor.Staff, null),
            [new(40, -1)] = (IntroDoor.Staff, null), [new(35, 0)] = (IntroDoor.Staff, null), [new(38, 4)] = (IntroDoor.Staff, null),
            [new(36, 8)] = (IntroDoor.Staff, null), [new(39, 10)] = (IntroDoor.Staff, null), [new(41, -12)] = (IntroDoor.Staff, null)
        };

        // IntroBuilder.BuildDoors와 같은 방식 (문짝, 여닫는 소리, 잠긴 문은 StoryGate + NavMesh 구멍)
        private static void Z2BuildDoors(Ctx c, Z2 z)
        {
            foreach (var (cellD, rooms) in z.DoorRooms)
            {
                (IntroDoor look, string locked) = Z2DoorLooks.TryGetValue(cellD, out var spec) ? spec : (IntroDoor.Clinic, null);
                if (z.Plan.At(cellD.x, cellD.y) == 'L' && locked == null) locked = "잠겨 있다.";
                var def = new DoorSpec { Cell = cellD, Look = look, Name = $"Door {rooms.a} · {rooms.b} ({cellD.x},{cellD.y})", LockedMessage = locked };

                Vector2Int u = Cell(cellD.x, cellD.y);
                bool horizontalWall = IsWall(c.Grid, u.x - 1, u.y) && IsWall(c.Grid, u.x + 1, u.y);
                float angle = horizontalWall ? 0f : 90f;
                bool slidePositive = horizontalWall ? IsWall(c.Grid, u.x + 1, u.y) : IsWall(c.Grid, u.x, u.y + 1);

                GameObject go = Go(def.Name, c.Doors, new Vector2(u.x + 0.5f, u.y + 0.5f), angle);
                go.layer = WallLayer;
                go.tag = "Wall";
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1f, 0.12f);
                var surface = go.AddComponent<RaycastWallSurface2D>();
                S(surface, "image", HospitalDoorTexture(look) ?? DoorTexture(def));
                var door = go.AddComponent<RaycastDoor2D>();
                S(door, "slideOffset", new Vector2(slidePositive ? 1.02f : -1.02f, 0f));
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
                block.size = new Vector3(1f, 0.4f, 1f);
                block.carving = true;
                S(gate, "block", block);
                c.Gates[def.Name] = gate;
                z.Gates[cellD] = gate;
            }
            Report.AppendLine($"문: {z.DoorRooms.Count}개 (잠긴 문 {z.Gates.Count}개)");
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

            z.IsoFrom = Point(c.Points, "Lift Chase From (격리 처치실 안)", 45.5f, -5.0f, FaceN);
            so.FindProperty("zone2Wake").objectReferenceValue = Point(c.Points, "Zone2 Wake (격리 처치실)", 45.5f, -4.5f);
            Rects(so, "zone1Area", URect(0, -17, 25, 5));
            Rect[] zone2 = { URect(25, -12, 51, 5), URect(25, -17, 44, -12), URect(34, 5, 51, 15), URect(34, 15, 47, 16) };
            Rects(so, "zone2Area", zone2);

            // 밝기: 옛 1구역·메인 홀 칸은 새 경계까지 줄이고, 옛 2구역 칸은 빼고, 새 2구역을 넣는다. 3구역은 그대로.
            SerializedProperty rectsP = so.FindProperty("ambientRects"), levelsP = so.FindProperty("ambientLevels");
            var rects = new List<Rect>();
            var levels = new List<float>();
            for (int i = 0; i < rectsP.arraySize && i < levelsP.arraySize; i++)
            {
                Rect r = rectsP.GetArrayElementAtIndex(i).rectValue;
                float x0 = r.xMin, x1 = r.xMax, y0 = Top + 1 - r.yMax, y1 = Top + 1 - r.yMin;
                if (Z2Gone(new Vector2(r.center.x, r.center.y))) continue;
                if (x0 < 25f && x1 > 25f && y0 < 5f) x1 = 25f;
                if (x0 < 34f && x1 > 34f && y1 > 5f) x1 = 34f;
                rects.Add(URect(x0, y0, x1, y1));
                levels.Add(levelsP.GetArrayElementAtIndex(i).floatValue);
            }
            (Rect area, float level)[] mine =
            {
                (URect(44, -17, 51, -12), 0.3f), // 제어실
                (URect(44, -9, 49, -2), 0.27f), // 격리 처치실
                (URect(25, -17, 51, 5), 0.3f),
                (URect(34, 5, 51, 19), 0.32f)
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
            S(u, "liftDoor", z.Gate(48, 15));
            S(u, "liftBurstDoor", z.Gate(46, -9));
            S(u, "liftFrom", z.IsoFrom);
            S(u, "liftCheckpoint", z.ControlPoint);
            S(u, "liftChaseDelay", 1.2f);
            var uso = new SerializedObject(u);
            uso.FindProperty("liftCar").rectValue = URect(47, 16, 50, 18);
            Rects(uso, "liftArea", zone2);
            uso.ApplyModifiedPropertiesWithoutUndo();
            if (z.Lift != null) OnUse(z.Lift, "onCalled", u.OnElevatorCalled);
            if (c.H.LiftButton != null) OnUse(c.H.LiftButton, "onUsed", u.Descend);
            Report.AppendLine("연결: 제어실 스위치 → 제한구역 문 (46,13) 열림 · 엘리베이터 호출 → 1.2초 뒤 격리 처치실 문 (46,-9)이 열리고 07이 나온다 → 엘리베이터 칸에서 B2.");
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

        // 방 이름 띄우기 (AreaNames): 2구역 자리의 옛 이름을 빼고 새 방을 사각형으로 나눠 넣는다.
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
            foreach (RectInt design in Z2Rects(room.Cells))
                kept.Add((room.Name, UnityRect(design)));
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

        private static void Z2Brain(Ctx c, Z2RecordSet records)
        {
            var brain = c.Director.GetComponent<BrainAnnotations>();
            if (brain == null) return;
            var so = new SerializedObject(brain);
            SerializedProperty list = so.FindProperty("records");
            var have = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++) have.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (RecordLinkSO record in records.All)
            {
                if (have.Contains(record)) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = record;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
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

            // 2) 환자 이송 통로에서 걸어서 닿는 방 (철창 칸과 잠긴 문 L은 막힌 것으로 본다).
            //    제어실은 환풍구로만 들어가고, 격리 처치실·엘리베이터 전실·칸은 제어실 스위치를 올려야 열린다.
            var seen = new HashSet<Vector2Int>();
            var open = new Queue<Vector2Int>();
            open.Enqueue(new Vector2Int(26, 0));
            seen.Add(new Vector2Int(26, 0));
            while (open.Count > 0)
            {
                Vector2Int p = open.Dequeue();
                foreach (Vector2Int n in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    Vector2Int q = p + n;
                    if (seen.Contains(q) || !Z2Cell(q.x, q.y) || Z2Bars(q.x, q.y) || !z.Plan.Open(q.x, q.y) || z.Plan.At(q.x, q.y) == 'L') continue;
                    seen.Add(q);
                    open.Enqueue(q);
                }
            }
            string[] unreached = z.Rooms.Values.Where(r => !r.Cells.Any(seen.Contains)).Select(r => r.Name).ToArray();
            Report.AppendLine("확인: 바닥으로 닿지 않는 방 = " + (unreached.Length == 0 ? "없음" : string.Join(", ", unreached)) + " (제어실, 격리 처치실, 엘리베이터 전실, 전용 엘리베이터여야 한다)");

            Vector2Int west = Cell(24, 0);
            Report.AppendLine(IsFloor(c.Grid, west.x, west.y)
                ? "확인: 1구역 쪽 (24,0)이 바닥이라 1구역에서 2구역 문 (25,0)으로 들어온다."
                : "확인: 1구역 쪽 (24,0)이 아직 벽이다. 1구역(JUN 담당)을 새로 지을 때 바닥으로 열어야 2구역 문 (25,0)으로 들어온다.");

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
