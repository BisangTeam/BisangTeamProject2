using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Save;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo._Scripts.Write;
using Hyunwoo.BloodPack;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // RealHyunzun_Main에 도입부(후문 반입실 → 메인 홀)를 깐다.
    // 카메라·장기 UI·혈관·혈액팩·레이캐스트 렌더러는 RealHyunzun 것을 그대로 두고, 맵과 소품·문·연출만 새로 만든다.
    // 메뉴: Tools/Claude Game/Rebuild Intro (Main). 다시 눌러도 같은 결과가 나온다.
    // 그림 방침 (AGENTS.md, 예외 없음): 실사 로우폴리. 부피 있는 물체는 RaycastBox2D·LowPolyProp·LowPolyPlant 입체로, 겉면은 사진을 줄인 텍스처(PhotoSurface, Photo)로 만든다.
    // 만화풍·외곽선·단색 동그라미 잎·부피 있는 물체의 빌보드는 쓰지 않는다. 다시 지으면 보고 끝의 "그림 방침 검사" 줄을 확인한다.
    public static partial class IntroBuilder
    {
        public const string ScenePath = "Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity";
        internal const string Root = "Assets/Hyunwoo/ClaudeGame/Intro/";
        internal const string Tex = Root + "Textures/";
        private const string LevelName = "Intro Level";
        private const string DirectorName = "Intro Director";

        // 소품 크기: 벽 높이 1유닛을 몇 m로 볼지. 다른 씬은 2.7, 여기서는 2.1로 잡아 소품을 약 1.3배 키운다.
        private const float Mpu = 2.1f;

        // 중앙 홀 연결 출입문 식별번호. 문 옆 번호판, 출입문 정기 점검 기록, 관리실 출입 통제반 숫자판이 모두 이 값을 쓴다.
        // 앞의 0까지 그대로 넣어야 풀린다 (2026-12-05, 예전 472).
        private const string HallDoorCode = "014";

        // 처음 눈을 뜨는 방. 들어설 때 방 이름을 띄우지 않고, 이름표도 붙이지 않는다.
        private const string StartRoomName = "후문 반입실";

        [MenuItem("Tools/Claude Game/Rebuild Intro (Main)")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Rebuild());
        }

        // 에디터를 닫은 채로: Unity -batchmode -quit -executeMethod Hyunwoo.ClaudeGame.EditorTools.IntroBuilder.RebuildBatch
        public static void RebuildBatch() => Debug.Log(Rebuild());

        // 타일맵을 코드에 적힌 처음 평면으로 되돌린다. 손으로 칠한 맵은 사라진다.
        [MenuItem("Tools/Claude Game/Intro/Reset Tilemap To Default Layout")]
        public static void ResetTilemapFromMenu()
        {
            if (!EditorUtility.DisplayDialog("타일맵 되돌리기",
                    "RealHyunzun_Main의 벽·바닥 타일을 처음 평면으로 다시 칠합니다.\n손으로 바꾼 타일은 사라집니다. 계속할까요?",
                    "되돌리기", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Rebuild(true));
        }

        // 메인 홀 이후(병동·진료동·지하)만 코드 평면으로 다시 칠한다. 도입부 칸은 손으로 칠한 그대로 둔다.
        [MenuItem("Tools/Claude Game/Intro/Reset Hospital Tiles (도입부 제외)")]
        public static void ResetHospitalTilesFromMenu()
        {
            if (!EditorUtility.DisplayDialog("병원 타일 되돌리기",
                    "메인 홀부터 지하까지의 벽·바닥 타일을 코드 평면으로 다시 칠합니다.\n도입부 타일은 그대로 둡니다. 계속할까요?",
                    "되돌리기", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Rebuild(false, true));
        }

        // repaintTiles가 false이고 씬에 이미 도입부 타일이 칠해져 있으면 그 타일맵을 그대로 두고 읽어서 쓴다.
        // 그래서 타일 팔레트로 바꾼 맵은 다시 지어도 남는다. 소품·문·연출 오브젝트는 코드대로 다시 만든다.
        // 칠해진 맵에 메인 홀 이후 구역이 아직 없으면(또는 repaintHospital이면) 도입부 칸만 남기고 나머지를 코드 평면으로 칠한다.
        public static string Rebuild(bool repaintTiles = false, bool repaintHospital = false)
        {
            Report.Clear();
            string project = Directory.GetParent(Application.dataPath)!.FullName;
            foreach (string folder in new[] { "Records", "Tiles", "Tiles/Sprites", "Textures", "Textures/Cctv" })
                Directory.CreateDirectory(Path.Combine(project, Root + folder));
            AssetDatabase.Refresh();

            // 씬을 먼저 연다. 나중에 열면 그 사이 만든 에셋 참조가 정리되어 사라진다.
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var c = new Ctx { Scene = scene };
            c.Tiles = BuildTiles();
            BuildPalette(c.Tiles);
            bool painted = !repaintTiles && HasPaintedMap(scene, c.Tiles);
            if (painted) MigrateIntroLayout(scene, c.Tiles);
            if (painted && (repaintHospital || !HasHospitalTiles(scene, c.Tiles)))
            {
                c.Grid = MergeHospitalGrid(scene, c.Tiles, out c.PaintKeep);
                Report.AppendLine("타일맵: 도입부는 칠해진 그대로 두고 메인 홀 이후를 코드 평면으로 칠했다.");
            }
            else
            {
                c.KeepTiles = painted;
                if (painted)
                {
                    int added = PaintAddedRooms(scene, c.Tiles);
                    if (added > 0) Report.AppendLine($"타일맵: 나중에 더한 방({string.Join(", ", AddedRooms)})의 빈 칸 {added}개만 칠했다.");
                }
                c.Grid = c.KeepTiles ? ReadGrid(scene, c.Tiles) : LayoutGrid();
                Report.AppendLine(c.KeepTiles ? "타일맵: 씬에 칠해진 맵을 그대로 썼다." : "타일맵: 코드의 처음 평면으로 칠했다.");
            }
            Report.AppendLine(Ascii(c.Grid));

            PendingTextures.Clear();
            BuildArt(c);
            BakeCctv();
            ImportPending();

            c.Records = BuildRecords();
            BuildLevel(c);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "RealHyunzun_Main 도입부 재구성 완료\n");
            return Report.ToString();
        }

        private sealed class Ctx
        {
            public Scene Scene;
            public int[,] Grid;
            public bool KeepTiles;
            public IntroTiles Tiles;
            public IntroRecords Records;
            public HospitalCtx H;
            public HashSet<Vector2Int> PaintKeep;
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
            public NumberPadSpot Pad;
            public RaycastBox2D HallMonitor;
            public GameObject MonitorGlow;
            public GameObject LampLocked, LampOpen;
            public Transform CameraPoint, VentPoint, HallDoorPoint, HallBeyond;
            public readonly List<GameObject> CameraIntact = new();
            public readonly List<GameObject> CameraBroken = new();
            public readonly Dictionary<string, RaycastDoor2D> DoorByName = new();
            public readonly Dictionary<string, StoryGate> Gates = new();
        }

        private static void BuildLevel(Ctx c)
        {
            // 씬에서 손으로 옮기거나 지운 물건을 먼저 읽어 둔다 (IntroBuilder.Placement.cs).
            PlacementEdits edits = CapturePlacementEdits(c.Scene);
            ClearOldContent(c);
            if (c.PaintKeep != null) PaintOutside(c, c.PaintKeep);
            else if (c.KeepTiles) MirrorLoudPlace(c.Scene);
            else PaintTilemaps(c);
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
            WireBrainMap(c);
            SetupDirectorObject(c);
            BuildDoors(c);

            BuildStartRoom(c);
            BuildStorage(c);
            BuildAnte(c);
            BuildLockerRoom(c);
            BuildStaffHall(c);
            BuildRestRoom(c);
            BuildOffice(c);
            BuildEntry(c);
            BuildControlRoom(c);
            BuildHospital(c);

            SetupSound(c);
            WireDirector(c);
            WireMonsterSenses(c.Scene);
            BuildRoomLockers(c);
            ApplyPlacementEdits(c, edits);
            // 환풍구는 손으로 옮긴 소품까지 자리 잡은 뒤에 깐다 (입구 앞이 막혔는지 그 자리로 본다).
            BuildVents(c);

            // 07(JUN의 Enemy)은 타일을 따라 다녀서 NavMesh를 쓰지 않는다. 잠긴 문의 NavMesh 장애물과 다른 도구를 위해 굽기는 그대로 한다.
            BakeHospitalNavMesh(c);
        }

        #region 타일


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

            for (int x = 0; x < c.Grid.GetLength(0); x++)
            for (int y = 0; y < c.Grid.GetLength(1); y++)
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
            // 중앙 정원 위는 천장 대신 밤하늘 (RaycastRenderer2D의 skyTextures)
            SerializedProperty sky = so.FindProperty("skyTextures");
            sky.arraySize = 1;
            sky.GetArrayElementAtIndex(0).FindPropertyRelative("tile").objectReferenceValue = c.Tiles.Floor[IntroZone.Garden];
            sky.GetArrayElementAtIndex(0).FindPropertyRelative("texture").objectReferenceValue = T("sky_night");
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
            // 후문 반입실 후문 앞에서 깨어난다.
            c.Player.transform.SetPositionAndRotation(P(StartAt.x, StartAt.y), Quaternion.Euler(0f, 0f, StartAngle));
            // 다른 씬의 저장(혈액량·위치)이 섞이지 않게 체크포인트 저장은 이 씬에서 뺀다.
            var save = c.Player.GetComponent<CheckpointSave>();
            if (save != null) Object.DestroyImmediate(save);

            // 좌우 회전 최고 속도를 올린다 (다리 피가 가득일 때). 피가 없을 때는 LegModule이 0.45배로 줄인다.
            S(c.Player.GetComponent<PlayerMove>(), "turnSpeed", 170f);
            // 눈에 피가 찰수록 거리 어둠을 연속적으로 줄인다.
            var eye = new SerializedObject(Find(c.Scene, "Right/PlayerUI/Player Panel/Player/Eye").GetComponent<EyeModule>());
            eye.FindProperty("smoothBloodVision").boolValue = true;
            float[] darkness = { 3.7f, 3.2f, 2.8f, 2.7f, 2.6f };
            SerializedProperty steps = eye.FindProperty("wantGaugeList");
            for (int i = 0; i < darkness.Length && i < steps.arraySize; i++)
                steps.GetArrayElementAtIndex(i).FindPropertyRelative("abilityValue").floatValue = darkness[i];
            eye.ApplyModifiedPropertiesWithoutUndo();

            // 장기 테두리: 마우스를 올렸을 때만 저해상도 한 픽셀짜리 흰 선. 반투명 선은 디더링에 점선이 되므로 평소에는 그리지 않는다.
            // 씬에 저장된 값이 코드 기본값보다 우선하므로 여기서 직접 넣는다.
            foreach (MedicalHover hover in c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MedicalHover>(true)))
            {
                S(hover, "lineColor", Color.white);
                S(hover, "restAlpha", 0f);
                S(hover, "fadeSeconds", 0.06f);
            }

            // 혈액팩은 맵에서 줍게 한다.
            var inv = new SerializedObject(c.Inventory);
            SerializedProperty slots = inv.FindProperty("slots");
            // 여러 개를 들 수 있지만 BloodPackCarry개가 차면 더 줍지 못한다 (2026-12-04).
            for (int i = 0; i < slots.arraySize; i++)
            {
                SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("quantity").intValue = 0;
                if (slot.FindPropertyRelative("id").stringValue == "blood-pack")
                    slot.FindPropertyRelative("max").intValue = BloodPackCarry;
            }
            inv.ApplyModifiedPropertiesWithoutUndo();
            BloodPackCount(c);

            var hiding = Add<HidingController2D>(c.Player);
            S(hiding, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(hiding, "raycastRenderer", c.View);
            S(hiding, "monster", null);
            // 사물함은 문을 열고 돌아서 들어가 당겨 닫는다. 안에서는 문 안쪽만 보인다.
            var cabinet = Add<CabinetHideMotion>(c.Player);
            S(cabinet, "view", c.View);
            S(cabinet, "doorInside", PropTex("locker_door_inner"));
            S(cabinet, "wallInside", PropTex("locker_inner_wall"));
            S(hiding, "cabinetMotion", cabinet);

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

        private const int BloodPackCarry = 3;

        // 오른쪽 패널 혈액팩 바로 아래의 "2/3". 끌어 쓰는 팩과 형제로 두어 팩을 끌어도 제자리에 남는다.
        private static void BloodPackCount(Ctx c)
        {
            GameObject bag = Find(c.Scene, "Right/PlayerUI/Item/BloodPack");
            if (bag == null)
            {
                Report.AppendLine("혈액팩 개수: Right/PlayerUI/Item/BloodPack을 못 찾았다.");
                return;
            }
            Transform item = bag.transform.parent;
            Transform old = item.Find("BloodPack Count");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject("BloodPack Count", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(item, false);
            rect.SetSiblingIndex(bag.transform.GetSiblingIndex() + 1);
            var bagRect = (RectTransform)bag.transform;
            rect.anchorMin = bagRect.anchorMin;
            rect.anchorMax = bagRect.anchorMax;
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(110f, 34f);
            // 팩 바로 아래, 오른쪽 끝을 팩에 맞춘다 (오른쪽 주사기와 겹치지 않게)
            rect.anchoredPosition = bagRect.anchoredPosition + new Vector2(bagRect.sizeDelta.x * 0.5f, -bagRect.sizeDelta.y * 0.5f - 1f);

            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = Font();
            text.fontSize = 30f;
            text.color = new Color32(214, 204, 192, 255);
            text.alignment = TextAlignmentOptions.TopRight;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = string.Empty;
            var count = go.AddComponent<CarryCount>();
            S(count, "inventory", c.Inventory);
            S(count, "itemId", "blood-pack");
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
            // 시작 암전 동안 CRT 격자도 끈다. Left View CRT는 JUN이 왼쪽 화면에 얹은 브라운관 질감이다.
            var grids = new List<Object>();
            foreach (string path in new[] { "Camera/OutputCamera/Canvas/RawImage/CRT Grid Overlay", "Right/PlayerUI/Item/CRT Grid Overlay",
                         "Camera/OutputCamera/Canvas/RawImage/Left View CRT" })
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
            // 문 번호·비밀번호를 넣는 숫자판 창. 맵 화면 가운데에 뜬다.
            var pad = go.AddComponent<NumberPad>();
            S(pad, "font", Font());
            S(pad, "area", Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").transform);
        }

        // 시작 자리 (설계 좌표)와 바라보는 방향: 후문 반입실 후문 앞에서 방 안쪽(화분, 반입 전실 문)을 본다.
        private static readonly Vector2 StartAt = new(2.2f, 17.5f);
        private static float StartAngle => LookAngle(StartAt, new Vector2(4.6f, 16.4f));

        private static float LookAngle(Vector2 from, Vector2 to)
        {
            Vector2 d = P(to.x, to.y) - P(from.x, from.y);
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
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
                S(surface, "image", HospitalDoorTexture(def.Look) ?? DoorTexture(def));
                var door = go.AddComponent<RaycastDoor2D>();
                S(door, "slideOffset", new Vector2(slidePositive ? 1.02f : -1.02f, 0f));
                S(door, "openSpeed", def.Look switch
                {
                    IntroDoor.Heavy => 0.45f, IntroDoor.Hall => 0.9f, IntroDoor.Elevator => 0.8f, IntroDoor.Blast => 0.6f,
                    IntroDoor.Security => 1.0f, _ => 1.5f
                });
                S(door, "startOpen", false);
                S(door, "canPeek", false);
                // 방화문은 한 번 밀어 열면 그대로 둔다.
                S(door, "canToggle", def.Look != IntroDoor.Heavy);
                c.DoorByName[def.Name] = door;
                // 여닫는 소리. 무거운 철문(손으로 미는 문)과 엘리베이터는 자기 소리가 따로 있다.
                if (def.Look is not (IntroDoor.Heavy or IntroDoor.Elevator))
                    S(go.AddComponent<DoorVoice>(), "weight", (int)(def.Look switch
                    {
                        IntroDoor.Glass => DoorVoice.Weight.Glass,
                        IntroDoor.Staff or IntroDoor.Ward or IntroDoor.Clinic or IntroDoor.Back or IntroDoor.Theatre => DoorVoice.Weight.Light,
                        _ => DoorVoice.Weight.Heavy
                    }));

                if (def.Look == IntroDoor.Heavy)
                {
                    // 손잡이는 물류 구역 쪽(플레이어가 다가오는 쪽)에 둔다. 문 충돌체가 시선을 가리지 않게.
                    Vector2Int below = Cell(def.Cell.x, def.Cell.y + 1);
                    bool fromBelow = IsFloor(c.Grid, below.x, below.y) && c.Grid[below.x, below.y] == (int)IntroZone.Logistics;
                    Vector2 handle = fromBelow ? P(def.Cell.x + 0.5f, def.Cell.y + 1.22f) : P(def.Cell.x + 0.5f, def.Cell.y - 0.22f);
                    GameObject handleGo = Go("Heavy Door Handle (손)", c.Doors, handle);
                    c.Heavy = handleGo.AddComponent<HeavyDoor>();
                    S(c.Heavy, "door", door);
                    S(c.Heavy, "hand", Find(c.Scene, "Right/PlayerUI/Player Panel/Player/Hand").GetComponent<HandModule>());
                    S(c.Heavy, "reach", 1.15f);
                    // F를 누르고 있는 3초 동안 손이 원래 쓰는 피 15에 문이 22쯤을 더 빼 간다. 손에 40쯤 있으면 겨우 열린다.
                    S(c.Heavy, "pushSeconds", 3f);
                    S(c.Heavy, "startDrain", 3f);
                    S(c.Heavy, "endDrain", 11.7f);
                    S(c.Heavy, "failMessage", "손에 혈액량이 부족합니다");
                    continue;
                }

                if (def.LockedMessage == null) continue;
                var gate = go.AddComponent<StoryGate>();
                S(gate, "locked", true);
                S(gate, "lockedMessage", def.LockedMessage);
                door.enabled = false;
                // 잠긴 동안 07이 이 문을 지나는 길을 찾지 않게 NavMesh에 구멍을 낸다 (StoryGate가 잠금과 같이 켜고 끈다).
                var block = go.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.size = new Vector3(1f, 0.4f, 1f);
                block.carving = true;
                S(gate, "block", block);
                c.Gates[def.Name] = gate;
                if (def.Look == IntroDoor.Hall) c.HallGate = gate;
            }
        }

        private static Texture2D DoorTexture(DoorSpec def) => def.Look switch
        {
            IntroDoor.Metal => T("door_metal"), // 예전에는 만화풍 Raycasting2D/Textures/Door.png였다
            IntroDoor.Staff when def.LockedMessage == null => T("door_staff"),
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
            // 어디서 나는지 모를 소리는 뺀다: 아무 데서나 나던 삐걱·두드림, 물속 먹먹한 소리 층.
            // 배경 공기 소리는 깔되 작게. 귀에 피가 없을 때의 먹먹함은 저역 통과 필터와 전체 크기로만 낸다.
            SArray(audio, "distantPoints", new List<Object>());
            S(audio, "ambienceVolume", 0.14f);
            S(audio, "underwaterVolume", 0f);
            S(audio, "muffledCutoff", 380f);

            // 숨찬 소리는 작게. 저혈액 경고음(전역으로 울리던 삑 소리)은 이 씬에서 끈다.
            S(Add<PlayerSounds>(c.Player), "tiredVolume", 0.15f);
            var body = Add<BodySounds>(directorGo);
            SArray(body, "sockets", Sockets(c));
            BloodSyringe syringe = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BloodSyringe>(true)).FirstOrDefault();
            S(body, "syringe", syringe);
            S(body, "warnVolume", 0f);

            // 소리마다 눈에 보이는 출처가 있다: 관리실 CCTV 장비, 탈의실 환풍구, 세면대.
            // 삑삑 소리는 반입 전실 검수대 위 심전도 모니터에서만 난다 (BuildAnte).
            Ambient(c, "Machines (관리실 CCTV 장비)", 15.7f, 16.6f, ProcLoopClip.GeneratorRun, 0.4f, 5f);
            // 바람 소리는 관리실로 이어지는 탈의실 남쪽 벽 아래 환풍구(13,10)에서 난다. 천장 가까운 급기구는 조용하다.
            Ambient(c, "Wind (탈의실 환풍구 → 관리실)", 13.5f, 9.9f, ProcLoopClip.AirVent, 0.42f, 4.5f);
            Ambient(c, "Drip (탈의실 세면대)", 15.8f, 8.45f, ProcLoopClip.WaterDrip, 0.45f, 4f);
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
            // 관찰창 칸(이름이 ~로 시작)은 방이 아니라 유리 자리라 이름을 띄우지 않는다.
            // 처음 눈을 뜨는 방(후문 반입실)도 이름을 띄우지 않는다 (2026-12-05 팀 요청).
            Room[] named = Rooms.Where(r => !r.Name.StartsWith("~") && r.Name != StartRoomName).ToArray();
            list.arraySize = named.Length;
            for (int i = 0; i < named.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = named[i].Name;
                e.FindPropertyRelative("cells").rectIntValue = UnityRect(named[i].Area);
            }
            areas.FindProperty("player").objectReferenceValue = c.Player.transform;
            areas.ApplyModifiedPropertiesWithoutUndo();

            S(d, "tuning", LoadOrCreateTuning());
            S(d, "playerBody", c.PlayerBody);
            S(d, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(d, "interactor", c.Player.GetComponent<PlayerInteractor>());
            S(d, "heartControl", heart.GetComponent<Heart>());
            SArray(d, "sockets", Sockets(c));
            S(d, "minimapFog", Find(c.Scene, "Left/Map Player/Map Marker/MineMap").GetComponent<MiniMapFog>());
            S(d, "reader", c.Reader);
            S(d, "hud", c.Hud);
            S(d, "view", c.View);
            S(d, "startPoint", Point(c.Points, "Start", StartAt.x, StartAt.y, StartAngle));

            S(d, "heavyDoor", c.Heavy);
            S(d, "hallGate", c.HallGate);
            S(d, "accessPad", c.Pad);

            S(d, "hallMonitor", c.HallMonitor);
            SArray(d, "hallFeed", HallFeedTextures().Cast<Object>().ToList());
            S(d, "monitorGlow", c.MonitorGlow);

            S(d, "hallDoorPoint", c.HallDoorPoint);
            S(d, "hallBeyond", c.HallBeyond);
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
