using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hyunwoo.BloodPack;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Hyunwoo.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // RealHyunzun_Main에 도입부(후문 반입실 → 중앙 홀)를 깐다.
    // 카메라·장기 UI·혈관·혈액팩·레이캐스트 렌더러는 RealHyunzun 것을 그대로 두고, 맵과 소품·문·연출만 새로 만든다.
    // 메뉴: Tools/Claude Game/Rebuild Intro (Main). 다시 눌러도 같은 결과가 나온다.
    public static partial class IntroBuilder
    {
        public const string ScenePath = "Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity";
        internal const string Root = "Assets/Hyunwoo/ClaudeGame/Intro/";
        internal const string Tex = Root + "Textures/";
        private const string LevelName = "Intro Level";
        private const string DirectorName = "Intro Director";

        // 소품 크기: 벽 높이 1유닛을 몇 m로 볼지. 다른 씬은 2.7, 여기서는 2.1로 잡아 소품을 약 1.3배 키운다.
        private const float Mpu = 2.1f;

        [MenuItem("Tools/Claude Game/Rebuild Intro (Main)")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Rebuild());
        }

        public static string Rebuild()
        {
            Report.Clear();
            string project = Directory.GetParent(Application.dataPath)!.FullName;
            foreach (string folder in new[] { "Records", "Tiles", "Textures", "Textures/Cctv" })
                Directory.CreateDirectory(Path.Combine(project, Root + folder));
            AssetDatabase.Refresh();

            // 씬을 먼저 연다. 나중에 열면 그 사이 만든 에셋 참조가 정리되어 사라진다.
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var c = new Ctx { Scene = scene, Grid = LayoutGrid() };
            Report.AppendLine(Ascii(c.Grid));

            PendingTextures.Clear();
            BuildArt(c);
            BakeCctv();
            ImportPending();

            c.Tiles = BuildTiles();
            c.Records = BuildRecords();
            BuildLevel(c);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.Insert(0, "RealHyunzun_Main 도입부 재구성 완료\n");
            return Report.ToString();
        }

        private sealed class Ctx
        {
            public Scene Scene;
            public int[,] Grid;
            public IntroTiles Tiles;
            public IntroRecords Records;
            public Transform Level, Doors, Props, Decor, Lights, Paper, Items, Triggers, Points, Sounds, HallLights, Temp;
            public GameObject Player;
            public Rigidbody2D PlayerBody;
            public PlayerInventory Inventory;
            public RaycastDocumentReader Reader;
            public HudOverlay Hud;
            public RaycastRenderer2D View;
            public IntroDirector Director;
            public HeavyDoor Heavy;
            public StoryGate HallGate;
            public UseSpot Panel;
            public RaycastBox2D HallMonitor;
            public GameObject MonitorGlow;
            public Transform MonitorStand, MonitorFocus;
            public GameObject LampLocked, LampOpen;
            public Transform CameraPoint, VentPoint, HallDoorPoint;
            public readonly List<GameObject> CameraIntact = new();
            public readonly List<GameObject> CameraBroken = new();
            public readonly Dictionary<string, RaycastDoor2D> DoorByName = new();
            public readonly Dictionary<string, StoryGate> Gates = new();
        }

        private static void BuildLevel(Ctx c)
        {
            ClearOldContent(c);
            PaintTilemaps(c);
            SetupRenderer(c);

            Transform left = Find(c.Scene, "Left").transform;
            c.Level = Go(LevelName, left, Vector2.zero).transform;
            c.Doors = Go("Doors", c.Level, Vector2.zero).transform;
            c.Props = Go("Props", c.Level, Vector2.zero).transform;
            c.Decor = Go("Wall Decor", c.Level, Vector2.zero).transform;
            c.Lights = Go("Lights", c.Level, Vector2.zero).transform;
            c.HallLights = Go("Hall Lights (홀 진입 시 켜짐)", c.Lights, Vector2.zero).transform;
            c.Paper = Go("Records", c.Level, Vector2.zero).transform;
            c.Items = Go("Items", c.Level, Vector2.zero).transform;
            c.Triggers = Go("Triggers", c.Level, Vector2.zero).transform;
            c.Points = Go("Points", c.Level, Vector2.zero).transform;
            c.Sounds = Go("Ambient Sounds", c.Level, Vector2.zero).transform;
            c.Temp = Go("[TEMP] 미구현 자리", c.Level, Vector2.zero).transform;

            SetupPlayer(c);
            SetupHud(c);
            SetupDirectorObject(c);
            BuildDoors(c);

            BuildBay(c);
            BuildAnte(c);
            BuildStorage(c);
            BuildAux(c);
            BuildStaffCorridor(c);
            BuildOffice(c);
            BuildLockerRoom(c);
            BuildJanitor(c);
            BuildControlRoom(c);
            BuildPassage(c);
            BuildHall(c);

            SetupSound(c);
            WireDirector(c);

            // 도입부에서는 괴물을 보여 주지 않는다. 기존 Watcher는 꺼 둔다.
            GameObject watcher = Find(c.Scene, "Left/Watcher");
            if (watcher != null) watcher.SetActive(false);
        }

        #region 타일

        private sealed class IntroTiles
        {
            public readonly Dictionary<IntroZone, Tile> Wall = new();
            public readonly Dictionary<IntroZone, Tile> Floor = new();
            public readonly Dictionary<IntroZone, Texture2D> WallTexture = new();
            public readonly Dictionary<IntroZone, Texture2D> FloorTexture = new();
        }

        private static IntroTiles BuildTiles()
        {
            var square = AssetDatabase.LoadAllAssetsAtPath("Assets/Hyunwoo/Raycasting2D/Tiles/WallSquare.png").OfType<Sprite>().FirstOrDefault();
            var t = new IntroTiles();
            var wall = new Dictionary<IntroZone, string>
            {
                [IntroZone.Bay] = "wall_garage", [IntroZone.Logistics] = "wall_basement", [IntroZone.Staff] = "wall_safe",
                [IntroZone.Control] = "wall_control", [IntroZone.Passage] = "wall_safe", [IntroZone.Hall] = "wall_lobby"
            };
            var floor = new Dictionary<IntroZone, string>
            {
                [IntroZone.Bay] = "floor_concrete", [IntroZone.Logistics] = "floor_industrial", [IntroZone.Staff] = "floor_vinyl",
                [IntroZone.Control] = "floor_vinyl", [IntroZone.Passage] = "floor_vinyl", [IntroZone.Hall] = "floor_terrazzo"
            };
            foreach (IntroZone zone in System.Enum.GetValues(typeof(IntroZone)))
            {
                t.WallTexture[zone] = Surface(wall[zone]);
                t.FloorTexture[zone] = Surface(floor[zone]);
                t.Wall[zone] = MakeIntroTile("IW_" + zone, square, new Color(0.38f, 0.45f, 0.45f), UnityEngine.Tilemaps.Tile.ColliderType.Grid);
                t.Floor[zone] = MakeIntroTile("IF_" + zone, square, new Color(0.72f, 0.74f, 0.7f), UnityEngine.Tilemaps.Tile.ColliderType.None);
            }
            AssetDatabase.SaveAssets();
            return t;
        }

        private static Tile MakeIntroTile(string name, Sprite sprite, Color color, Tile.ColliderType collider)
        {
            string path = Root + "Tiles/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = color;
            tile.colliderType = collider;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        #endregion

        #region 씬 바탕

        private static void ClearOldContent(Ctx c)
        {
            // RealHyunzun에서 복사해 온 시험용 소품·장치
            foreach (string path in new[] { "Left/Raycast Sprites", "Left/Raycast Environment" })
            {
                GameObject group = Find(c.Scene, path);
                if (group == null) continue;
                for (int i = group.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(group.transform.GetChild(i).gameObject);
            }
            foreach (GameObject root in c.Scene.GetRootGameObjects().Where(g => g.name == DirectorName).ToArray())
                Object.DestroyImmediate(root);
            Transform left = Find(c.Scene, "Left").transform;
            Transform old = left.Find(LevelName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        private static void PaintTilemaps(Ctx c)
        {
            var walls = Find(c.Scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var loud = Find(c.Scene, "Left/Raycast Map/Walls_LoudPlace").GetComponent<Tilemap>();
            var bottom = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            walls.ClearAllTiles();
            loud.ClearAllTiles();
            bottom.ClearAllTiles();

            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++)
            {
                int v = c.Grid[x, y];
                var cell = new Vector3Int(x, y, 0);
                if (v >= WallBase)
                {
                    Tile tile = c.Tiles.Wall[(IntroZone)(v - WallBase)];
                    walls.SetTile(cell, tile);
                    loud.SetTile(cell, tile);
                }
                else if (v >= 0) bottom.SetTile(cell, c.Tiles.Floor[(IntroZone)v]);
            }
            walls.CompressBounds();
            loud.CompressBounds();
            bottom.CompressBounds();
        }

        private static void SetupRenderer(Ctx c)
        {
            c.View = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();
            var so = new SerializedObject(c.View);
            Pairs(so.FindProperty("wallTextures"), c.Tiles.Wall, c.Tiles.WallTexture);
            Pairs(so.FindProperty("floorTextures"), c.Tiles.Floor, c.Tiles.FloorTexture);
            so.FindProperty("floorTilemap").objectReferenceValue = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            so.FindProperty("defaultWallTexture").objectReferenceValue = c.Tiles.WallTexture[IntroZone.Staff];
            so.FindProperty("floorTexture").objectReferenceValue = c.Tiles.FloorTexture[IntroZone.Staff];
            so.FindProperty("ceilingTexture").objectReferenceValue = Surface("ceiling");
            so.FindProperty("maxDistance").floatValue = 12f;
            so.FindProperty("ambientBrightness").floatValue = 0.4f;
            so.FindProperty("shadowStartDistance").floatValue = 2.2f;
            so.FindProperty("shadowEndDistance").floatValue = 11f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Pairs(SerializedProperty array, Dictionary<IntroZone, Tile> tiles, Dictionary<IntroZone, Texture2D> textures)
        {
            array.arraySize = tiles.Count;
            int i = 0;
            foreach (var pair in tiles)
            {
                SerializedProperty e = array.GetArrayElementAtIndex(i++);
                e.FindPropertyRelative("tile").objectReferenceValue = pair.Value;
                e.FindPropertyRelative("texture").objectReferenceValue = textures[pair.Key];
            }
        }

        private static void SetupPlayer(Ctx c)
        {
            c.Player = Find(c.Scene, "Left/Map Player");
            c.PlayerBody = c.Player.GetComponent<Rigidbody2D>();
            c.Inventory = c.Player.GetComponent<PlayerInventory>();
            // 반입실 벽 쪽 바닥에서 깨어나 방 안쪽을 본다.
            c.Player.transform.SetPositionAndRotation(P(2.9f, 3.0f), Quaternion.Euler(0f, 0f, -115f));
            // 다른 씬의 저장(혈액량·위치)이 섞이지 않게 체크포인트 저장은 이 씬에서 뺀다.
            var save = c.Player.GetComponent<CheckpointSave>();
            if (save != null) Object.DestroyImmediate(save);

            // 혈액팩은 맵에서 줍게 한다.
            var inv = new SerializedObject(c.Inventory);
            SerializedProperty slots = inv.FindProperty("slots");
            for (int i = 0; i < slots.arraySize; i++)
                slots.GetArrayElementAtIndex(i).FindPropertyRelative("quantity").intValue = 0;
            inv.ApplyModifiedPropertiesWithoutUndo();

            var hiding = Add<HidingController2D>(c.Player);
            S(hiding, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(hiding, "raycastRenderer", c.View);
            S(hiding, "monster", null);

            var interactor = Add<PlayerInteractor>(c.Player);
            S(interactor, "wallMask", 1 << WallLayer);
            S(interactor, "move", c.Player.GetComponent<PlayerMove>());
            S(interactor, "hiding", hiding);
            S(interactor, "bodyCollider", c.Player.GetComponent<CircleCollider2D>());

            foreach (string path in new[] { "Camera/Main Camera", "Left/Map Player/Map Marker/MineMap" })
            {
                GameObject go = Find(c.Scene, path);
                var listener = go != null ? go.GetComponent<AudioListener>() : null;
                if (listener != null) listener.enabled = false;
            }
            c.Reader = Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").GetComponent<RaycastDocumentReader>();
            GameObject controls = Find(c.Scene, "Left/MapCanvas/Map Panel/Map View/Controls");
            if (controls != null) controls.SetActive(false);
        }

        private static void SetupHud(Ctx c)
        {
            GameObject panel = Find(c.Scene, "Left/MapCanvas/Map Panel");
            Transform old = panel.transform.Find("Claude HUD");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var hudGo = new GameObject("Claude HUD", typeof(RectTransform));
            var rect = (RectTransform)hudGo.transform;
            rect.SetParent(panel.transform, false);
            var view = (RectTransform)Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").transform;
            rect.anchorMin = view.anchorMin;
            rect.anchorMax = view.anchorMax;
            rect.offsetMin = view.offsetMin;
            rect.offsetMax = view.offsetMax;
            rect.SetSiblingIndex(view.GetSiblingIndex() + 1);
            hudGo.layer = view.gameObject.layer;
            c.Hud = hudGo.AddComponent<HudOverlay>();
            S(c.Hud, "mapArea", rect);
            S(c.Hud, "font", Font());
            S(c.Hud, "screenCamera", Find(c.Scene, "Camera/Main Camera").GetComponent<Camera>());
            S(c.Hud, "bloodOverlay", Find(c.Scene, "Right/PlayerUI/BloodCanvas").GetComponent<RawImage>());
            // 시작 암전 동안 CRT 격자도 끈다.
            var grids = new List<Object>();
            foreach (string path in new[] { "Camera/OutputCamera/Canvas/RawImage/CRT Grid Overlay", "Right/PlayerUI/Item/CRT Grid Overlay" })
            {
                GameObject go = Find(c.Scene, path);
                if (go != null) grids.Add(go.GetComponent<Graphic>());
            }
            SArray(c.Hud, "crtOverlays", grids);
            S(c.Player.GetComponent<PlayerInteractor>(), "hud", c.Hud);
        }

        private static void SetupDirectorObject(Ctx c)
        {
            var go = new GameObject(DirectorName);
            SceneManager.MoveGameObjectToScene(go, c.Scene);
            c.Director = go.AddComponent<IntroDirector>();
            go.AddComponent<AudioHub>();
            go.AddComponent<BrainAnnotations>();
            go.AddComponent<HeartbeatAudio>();
            go.AddComponent<AreaNames>();
        }

        #endregion

        #region 문

        private static void BuildDoors(Ctx c)
        {
            foreach (DoorSpec def in Doors)
            {
                Vector2Int u = Cell(def.Cell.x, def.Cell.y);
                bool horizontalWall = IsWall(c.Grid, u.x - 1, u.y) && IsWall(c.Grid, u.x + 1, u.y);
                float angle = horizontalWall ? 0f : 90f;
                bool slidePositive = horizontalWall ? IsWall(c.Grid, u.x + 1, u.y) : IsWall(c.Grid, u.x, u.y + 1);

                Transform parent = def.Temp ? c.Temp : c.Doors;
                GameObject go = Go(def.Name, parent, new Vector2(u.x + 0.5f, u.y + 0.5f), angle);
                go.layer = WallLayer;
                go.tag = "Wall";
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1f, 0.12f);
                var surface = go.AddComponent<RaycastWallSurface2D>();
                S(surface, "image", DoorTexture(def.Look));
                var door = go.AddComponent<RaycastDoor2D>();
                S(door, "slideOffset", new Vector2(slidePositive ? 1.02f : -1.02f, 0f));
                S(door, "openSpeed", def.Look switch { IntroDoor.Heavy => 0.45f, IntroDoor.Hall => 0.9f, _ => 1.5f });
                S(door, "startOpen", false);
                S(door, "canPeek", false);
                // 방화문은 한 번 밀어 열면 그대로 둔다.
                S(door, "canToggle", def.Look != IntroDoor.Heavy);
                c.DoorByName[def.Name] = door;

                if (def.Look == IntroDoor.Heavy)
                {
                    // 손잡이는 창고 쪽(설계 북쪽)에 둔다. 문 충돌체가 시선을 가리지 않게.
                    Vector2 handle = P(def.Cell.x + 0.5f, def.Cell.y - 0.22f);
                    GameObject handleGo = Go("Heavy Door Handle (손)", c.Doors, handle);
                    c.Heavy = handleGo.AddComponent<HeavyDoor>();
                    S(c.Heavy, "door", door);
                    S(c.Heavy, "hand", Find(c.Scene, "Right/PlayerUI/Player Panel/Player/Hand").GetComponent<HandModule>());
                    S(c.Heavy, "reach", 1.15f);
                    S(c.Heavy, "requiredBlood", 55f);
                    S(c.Heavy, "bloodCost", 20f);
                    S(c.Heavy, "slideDirection", new Vector2(slidePositive ? 1f : -1f, 0f));
                    continue;
                }

                if (def.LockedMessage == null) continue;
                var gate = go.AddComponent<StoryGate>();
                S(gate, "locked", true);
                S(gate, "lockedMessage", def.LockedMessage);
                door.enabled = false;
                c.Gates[def.Name] = gate;
                if (def.Look == IntroDoor.Hall) c.HallGate = gate;
            }
        }

        private static Texture2D DoorTexture(IntroDoor look) => look switch
        {
            IntroDoor.Metal => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hyunwoo/Raycasting2D/Textures/Door.png"),
            IntroDoor.Staff => Surface("door_ward"),
            IntroDoor.Back => T("door_back"),
            IntroDoor.Heavy => T("door_heavy"),
            IntroDoor.Hall => T("door_h1"),
            _ => Surface("gate_shutter")
        };

        #endregion

        #region 소리

        private static void SetupSound(Ctx c)
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/Hyunwoo/ClaudeGame/Sounds/ClaudeSoundBank.asset");
            GameObject directorGo = c.Director.gameObject;
            var audio = directorGo.GetComponent<AudioHub>();
            S(audio, "bank", bank);
            S(audio, "listener", c.Player.transform);
            S(audio, "pageTurn", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Seonho/06.Sound/49053354-page-turn-305789.mp3"));
            // 멀리서 삐걱이는 소리는 연결 통로와 창고 안쪽에서만 난다.
            var distant = new List<Object>
            {
                Point(c.Sounds, "Distant · 통로 B", 10.5f, 16.5f),
                Point(c.Sounds, "Distant · 창고 안쪽", 15.5f, 4.8f),
                Point(c.Sounds, "Distant · 청소도구실", 16.3f, 14.3f),
                Point(c.Sounds, "Distant · 홀 건너편", 12.0f, 25.5f)
            };
            SArray(audio, "distantPoints", distant);
            S(audio, "distantInterval", new Vector2(35f, 60f));

            Add<PlayerSounds>(c.Player);
            var body = Add<BodySounds>(directorGo);
            SArray(body, "sockets", Sockets(c));
            BloodSyringe syringe = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BloodSyringe>(true)).FirstOrDefault();
            S(body, "syringe", syringe);

            Ambient(c, "Drip (반입실 천장 누수)", 2.4f, 5.6f, ProcLoopClip.WaterDrip, 0.4f, 5f);
            Ambient(c, "Fridge (창고 냉장 카트)", 15.45f, 6.5f, ProcLoopClip.PowerHum, 0.25f, 4f);
            Ambient(c, "Machines (관리실 장비)", 3.0f, 12.7f, ProcLoopClip.GeneratorRun, 0.5f, 7f);
            Ambient(c, "Vent (탈의실)", 18.6f, 8.4f, ProcLoopClip.AirVent, 0.35f, 5f);
            Ambient(c, "Drip (청소도구실)", 16.6f, 14.6f, ProcLoopClip.WaterDrip, 0.5f, 5f);
        }

        private static void Ambient(Ctx c, string name, float x, float y, ProcLoopClip clip, float volume, float range)
        {
            GameObject go = Go(name, c.Sounds, P(x, y));
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = range;
            source.dopplerLevel = 0f;
            source.volume = volume;
            S(go.AddComponent<ProcLoop>(), "clip", (int)clip);
        }

        private static List<Object> Sockets(Ctx c)
        {
            const string organs = "Right/PlayerUI/Player Panel/Player/";
            var list = new List<Object>();
            foreach (string organ in new[] { "Eye", "Ear", "Leg", "Brain", "Hand" })
                list.Add(Find(c.Scene, organs + organ).GetComponent<institution>());
            return list;
        }

        #endregion

        #region 감독 연결

        private static void WireDirector(Ctx c)
        {
            IntroDirector d = c.Director;
            GameObject directorGo = d.gameObject;
            const string organs = "Right/PlayerUI/Player Panel/Player/";
            GameObject heart = Find(c.Scene, organs + "Heart");

            var brainLinks = directorGo.GetComponent<BrainAnnotations>();
            S(brainLinks, "brain", Find(c.Scene, organs + "Brain").GetComponent<BrainModule>());
            S(brainLinks, "font", Font());
            SArray(brainLinks, "records", c.Records.All.Cast<Object>().ToList());

            S(directorGo.GetComponent<HeartbeatAudio>(), "heartbeat", heart.GetComponent<Heartbeat>());

            var areas = new SerializedObject(directorGo.GetComponent<AreaNames>());
            SerializedProperty list = areas.FindProperty("areas");
            list.arraySize = Rooms.Length;
            for (int i = 0; i < Rooms.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = Rooms[i].Name;
                e.FindPropertyRelative("cells").rectIntValue = UnityRect(Rooms[i].Area);
            }
            areas.FindProperty("player").objectReferenceValue = c.Player.transform;
            areas.ApplyModifiedPropertiesWithoutUndo();

            S(d, "playerBody", c.PlayerBody);
            S(d, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(d, "interactor", c.Player.GetComponent<PlayerInteractor>());
            S(d, "heartControl", heart.GetComponent<Heart>());
            SArray(d, "sockets", Sockets(c));
            S(d, "minimapFog", Find(c.Scene, "Left/Map Player/Map Marker/MineMap").GetComponent<MiniMapFog>());
            S(d, "reader", c.Reader);
            S(d, "hud", c.Hud);
            S(d, "view", c.View);
            S(d, "inventory", c.Inventory);
            S(d, "startPoint", Point(c.Points, "Start", 2.9f, 3.0f, -115f));

            S(d, "heavyDoor", c.Heavy);
            S(d, "hallGate", c.HallGate);
            S(d, "accessPanel", c.Panel);

            S(d, "hallMonitor", c.HallMonitor);
            SArray(d, "hallFeed", HallFeedTextures().Cast<Object>().ToList());
            S(d, "monitorGlow", c.MonitorGlow);
            S(d, "monitorStand", c.MonitorStand);
            S(d, "monitorFocus", c.MonitorFocus);
            S(d, "monitorWidth", 0.66f / Mpu);

            S(d, "hallDoorPoint", c.HallDoorPoint);
            S(d, "lampLocked", c.LampLocked);
            S(d, "lampOpen", c.LampOpen);
            S(d, "cameraPoint", c.CameraPoint);
            S(d, "ventPoint", c.VentPoint);
            SArray(d, "cameraIntact", c.CameraIntact.Cast<Object>().ToList());
            SArray(d, "cameraBroken", c.CameraBroken.Cast<Object>().ToList());
            SArray(d, "hallLights", new List<Object> { c.HallLights.gameObject });
        }

        #endregion
    }
}
