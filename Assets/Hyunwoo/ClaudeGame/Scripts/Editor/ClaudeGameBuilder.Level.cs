using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Save;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using NavMeshPlus.Components;
using Seonho._01.Scripts.StereophonicSound;
using Seonho._09.SO.Scripts;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class ClaudeGameBuilder
    {
        internal const string PropsTex = "Assets/Hyunwoo/Raycasting2D/Textures/HospitalWallProps/";

        // 씬 안 참조를 모아 두는 곳
        private sealed class Ctx
        {
            public Scene Scene;
            public Tiles Tiles;
            public Records Records;
            public Missions Missions;
            public int[,] Grid;
            public Transform Level, Doors, Props, Decor, Lights, Paper, Triggers, Waypoints, Points;
            public GameObject Player;
            public Rigidbody2D PlayerBody;
            public RaycastDocumentReader Reader;
            public HudOverlay Hud;
            public HospitalDirector Director;
            public MissionManager MissionManager;
            public readonly Dictionary<string, StoryGate> Gates = new();
            public readonly Dictionary<string, RaycastDoor2D> DoorByName = new();
            public readonly List<GameObject> WardLights = new();
            public GameObject GroupEast, GroupNorth, GroupLabs;
            public readonly List<Transform> Retreats = new();
            public readonly List<Transform> Distant = new();
            public readonly List<BreakerSwitch> Breakers = new();
            public ConsoleScreen FacilityA, FacilityB;
            public AudioSource MachineHum;
            public PlayerInventory Inventory;
        }

        private static void BuildLevel(Scene scene, Tiles tiles, Records records, Missions missions)
        {
            var c = new Ctx { Scene = scene, Tiles = tiles, Records = records, Missions = missions };
            c.Grid = LayoutGrid();
            Report.AppendLine(Ascii(c.Grid));

            ClearOldContent(c);
            PaintTilemaps(c);
            SetupRenderer(c);

            GameObject left = Find(scene, "Left");
            GameObject old = Find(scene, "Left/Claude Level");
            if (old != null) Object.DestroyImmediate(old);
            c.Level = Go("Claude Level", left.transform, Vector2.zero).transform;
            c.Doors = Go("Doors", c.Level, Vector2.zero).transform;
            c.Props = Go("Props", c.Level, Vector2.zero).transform;
            c.Decor = Go("Wall Decor", c.Level, Vector2.zero).transform;
            c.Lights = Go("Lights", c.Level, Vector2.zero).transform;
            c.Paper = Go("Records", c.Level, Vector2.zero).transform;
            c.Triggers = Go("Triggers", c.Level, Vector2.zero).transform;
            c.Waypoints = Go("07 Waypoints", c.Level, Vector2.zero).transform;
            c.Points = Go("Points", c.Level, Vector2.zero).transform;

            SetupPlayer(c);
            SetupHud(c);
            BuildDoors(c);
            BuildLights(c);
            BuildLobby(c);
            BuildWard(c);
            BuildMachineRoom(c);
            BuildLabs(c);
            BuildNorth(c);
            BuildWaypoints(c);
            SetupMonster(c);
            SetupMissionsAndDirector(c);
            BuildCues(c);
        }

        #region 정리·타일·렌더러

        private static void ClearOldContent(Ctx c)
        {
            foreach (string path in new[] { "Left/Raycast Sprites", "Left/Raycast Environment" })
            {
                GameObject group = Find(c.Scene, path);
                if (group == null) continue;
                for (int i = group.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(group.transform.GetChild(i).gameObject);
            }
            foreach (string path in new[] { "Claude Missions", "Claude Director" })
            {
                GameObject old = c.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == path);
                if (old != null) Object.DestroyImmediate(old);
            }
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
                    Tile tile = c.Tiles.Wall[(Zone)(v - WallBase)];
                    walls.SetTile(cell, tile);
                    loud.SetTile(cell, tile);
                }
                else if (v >= 0) bottom.SetTile(cell, c.Tiles.Floor[(Zone)v]);
            }
            walls.CompressBounds();
            loud.CompressBounds();
            bottom.CompressBounds();

            // 새 바닥 타일도 07이 걸을 수 있는 영역으로 표시
            var modifier = bottom.GetComponent<NavMeshModifierTilemap>();
            if (modifier != null)
            {
                var so = new SerializedObject(modifier);
                SerializedProperty list = so.FindProperty("m_TileModifiers");
                list.arraySize = c.Tiles.Floor.Count;
                int i = 0;
                foreach (Tile tile in c.Tiles.Floor.Values)
                {
                    SerializedProperty e = list.GetArrayElementAtIndex(i++);
                    e.FindPropertyRelative("tile").objectReferenceValue = tile;
                    e.FindPropertyRelative("overrideArea").boolValue = true;
                    e.FindPropertyRelative("area").intValue = 0;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                modifier.CacheModifiers();
            }
        }

        private static void SetupRenderer(Ctx c)
        {
            var renderer = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();
            var so = new SerializedObject(renderer);
            SetWallTextures(so.FindProperty("wallTextures"), c.Tiles.Wall, c.Tiles.WallTexture);
            SetWallTextures(so.FindProperty("floorTextures"), c.Tiles.Floor, c.Tiles.FloorTexture);
            so.FindProperty("floorTilemap").objectReferenceValue = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            so.FindProperty("defaultWallTexture").objectReferenceValue = c.Tiles.WallTexture[Zone.Ward];
            so.FindProperty("floorTexture").objectReferenceValue = c.Tiles.FloorTexture[Zone.Ward];
            so.FindProperty("ceilingTexture").objectReferenceValue = Surface("ceiling");
            so.FindProperty("maxDistance").floatValue = 12f;
            so.FindProperty("ambientBrightness").floatValue = 0.5f;
            so.FindProperty("shadowStartDistance").floatValue = 1.6f;
            so.FindProperty("shadowEndDistance").floatValue = 8f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetWallTextures(SerializedProperty array, Dictionary<Zone, Tile> tiles, Dictionary<Zone, Texture2D> textures)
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

        #endregion

        #region 플레이어·HUD

        private static void SetupPlayer(Ctx c)
        {
            c.Player = Find(c.Scene, "Left/Map Player");
            c.PlayerBody = c.Player.GetComponent<Rigidbody2D>();
            c.Inventory = c.Player.GetComponent<PlayerInventory>();
            c.Player.transform.SetPositionAndRotation(new Vector3(15.5f, 1.7f, 0f), Quaternion.identity);
            var save = c.Player.GetComponent<CheckpointSave>();
            if (save != null) Object.DestroyImmediate(save);

            var renderer = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();
            var hiding = Add<HidingController2D>(c.Player);
            S(hiding, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(hiding, "raycastRenderer", renderer);

            var interactor = Add<PlayerInteractor>(c.Player);
            S(interactor, "wallMask", 1 << WallLayer);
            S(interactor, "move", c.Player.GetComponent<PlayerMove>());
            S(interactor, "hiding", hiding);
            S(interactor, "bodyCollider", c.Player.GetComponent<CircleCollider2D>());

            // 소리는 플레이어 위치에서만 듣는다.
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
            RectTransform view = (RectTransform)Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").transform;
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
            S(c.Player.GetComponent<PlayerInteractor>(), "hud", c.Hud);
        }

        internal static TMP_FontAsset Font() =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Hyunwoo/Raycasting2D/Documents/Fonts/Galmuri11-SDF.asset");

        #endregion

        #region 문

        private static void BuildDoors(Ctx c)
        {
            foreach (DoorDef def in Doors)
            {
                Vector2Int cell = def.Cell;
                bool horizontalWall = IsWall(c.Grid, cell.x - 1, cell.y) && IsWall(c.Grid, cell.x + 1, cell.y);
                float angle = horizontalWall ? 0f : 90f;
                bool slidePositive = horizontalWall ? IsWall(c.Grid, cell.x + 1, cell.y) : IsWall(c.Grid, cell.x, cell.y + 1);

                GameObject go = Go(def.Name, c.Doors, new Vector2(cell.x + 0.5f, cell.y + 0.5f), angle);
                go.layer = WallLayer;
                go.tag = "Wall";
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1f, 0.12f);
                var surface = go.AddComponent<RaycastWallSurface2D>();
                S(surface, "image", DoorTexture(def.Look));
                var door = go.AddComponent<RaycastDoor2D>();
                S(door, "slideOffset", new Vector2(slidePositive ? 1.02f : -1.02f, 0f));
                S(door, "openSpeed", def.Look is DoorLook.Shutter or DoorLook.FireDoor ? 0.9f : 1.5f);
                S(door, "startOpen", def.StartOpen);
                S(door, "canPeek", false);
                S(door, "canToggle", true);
                c.DoorByName[def.Name] = door;

                if (!string.IsNullOrEmpty(def.LockedMessage))
                {
                    var gate = go.AddComponent<StoryGate>();
                    S(gate, "locked", true);
                    S(gate, "lockedMessage", def.LockedMessage);
                    door.enabled = false;
                    c.Gates[def.Name] = gate;
                }
            }
        }

        private static Texture2D DoorTexture(DoorLook look) => look switch
        {
            DoorLook.Metal => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hyunwoo/Raycasting2D/Textures/Door.png"),
            DoorLook.Shutter => Surface("gate_shutter"),
            DoorLook.FireDoor => Surface("gate_firedoor"),
            _ => Surface("door_ward")
        };

        #endregion

        #region 소품 도구

        private static GameObject Prop(Ctx c, RaycastPropKind kind, float x, float y, float angle, string name = null,
            Vector2? size = null, float elevation = 0f, Texture2D custom = null, bool collider = true, Transform parent = null)
        {
            GameObject go = Go(name ?? kind.ToString(), parent != null ? parent : c.Props, new Vector2(x, y), angle);
            var builder = go.AddComponent<RaycastPropBuilder2D>();
            builder.Setup(kind, size ?? new Vector2(0.21f, 0.3f), elevation, custom, collider, collider);
            builder.Build();
            return go;
        }

        private static GameObject Bed(Ctx c, float x, float y, float angle, string name = "Bed")
        {
            GameObject go = Go(name, c.Props, new Vector2(x, y), angle);
            var bed = go.AddComponent<RaycastBedBuilder2D>();
            const string dir = "Assets/Seokmin/RaycastBed/RaycastBed/";
            (string field, string file)[] map =
            {
                ("underSide", "bed_under_side"), ("underEnd", "bed_under_end"), ("deckSide", "bed_deck_side"),
                ("deckEnd", "bed_deck_end"), ("mattressSide", "bed_mattress_side"), ("mattressTop", "bed_mattress_top"),
                ("blanket", "bed_blanket"), ("pillow", "bed_pillow"), ("headboard", "bed_headboard"),
                ("footboard", "bed_footboard"), ("railHead", "bed_rail_head"), ("railFoot", "bed_rail_foot"), ("white", "bed_white")
            };
            foreach (var (field, file) in map) S(bed, field, AssetDatabase.LoadAssetAtPath<Texture2D>(dir + file + ".png"));
            bed.Build();
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(1f / 2.7f, 2.12f / 2.7f, 1f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            return go;
        }

        internal static Texture2D PropTex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(PropDir + file + ".png");

        // 벽 칸(wx, wy)의 face 방향 면에 붙는 장식
        private static GameObject WallDecor(Ctx c, string texture, int wx, int wy, Vector2Int face, float along,
            float elevation, float width, float height, float sway = 0f)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            if (tex == null)
            {
                Report.AppendLine("장식 텍스처 없음: " + texture);
                return null;
            }
            Vector2 n = face;
            Vector2 tangent = new Vector2(Mathf.Abs(n.y), Mathf.Abs(n.x));
            Vector2 position = new Vector2(wx + 0.5f, wy + 0.5f) + n * 0.512f + tangent * along;
            float angle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;
            GameObject go = Go(System.IO.Path.GetFileNameWithoutExtension(texture), c.Decor, position, angle);
            var decor = go.AddComponent<RaycastWallDecoration2D>();
            S(decor, "image", tex);
            S(decor, "width", width);
            S(decor, "height", height);
            S(decor, "elevation", elevation);
            S(decor, "twoSided", false);
            S(decor, "swayAmplitude", sway);
            return go;
        }

        private static GameObject FloorDecal(Ctx c, string texture, float x, float y, float angle, float w, float l) =>
            Prop(c, RaycastPropKind.FloorDecal, x, y, angle, "Decal " + texture, new Vector2(w, l), 0f, PropTex(texture), false);

        private static RecordPickup Paper(Ctx c, DocumentWritingDataSO record, float x, float y, float elevation, string texture,
            Vector2 size, float angle = 0f)
        {
            GameObject go = Prop(c, RaycastPropKind.Paper, x, y, angle, "Record " + record.name, size, elevation, PropTex(texture), false, c.Paper);
            var pickup = go.AddComponent<RecordPickup>();
            S(pickup, "record", record);
            S(pickup, "reader", c.Reader);
            S(pickup, "prompt", "읽기");
            return pickup;
        }

        private static readonly Vector2 Sheet = new(0.21f, 0.3f);

        private static GameObject Locker(Ctx c, float x, float y, float angle, bool hide)
        {
            GameObject locker = Prop(c, RaycastPropKind.Locker, x, y, angle);
            if (!hide) return locker;
            locker.name = "Locker (숨는 곳)";
            AddHidingSpot(c, locker.transform, HidingSpotType.Cabinet, 0f, 0.34f, 0.28f, 35f);
            return locker;
        }

        private static void AddHidingSpot(Ctx c, Transform owner, HidingSpotType type, float enterForward, float exitForward,
            float zoneSize, float fov)
        {
            Vector2 forward = owner.up;
            GameObject zone = Go("Hide Zone", owner, (Vector2)owner.position + forward * (exitForward - 0.05f), owner.eulerAngles.z);
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(zoneSize, zoneSize);
            var spot = zone.AddComponent<HidingSpot2D>();
            GameObject enter = Go("Enter", zone.transform, (Vector2)owner.position + forward * enterForward, owner.eulerAngles.z);
            GameObject exit = Go("Exit", zone.transform, (Vector2)owner.position + forward * exitForward, owner.eulerAngles.z);
            S(spot, "type", (int)type);
            S(spot, "enterPoint", enter.transform);
            S(spot, "exitPoint", exit.transform);
            S(spot, "hiddenFieldOfView", fov);
            S(zone.AddComponent<HidePrompt>(), "prompt", type == HidingSpotType.Cabinet ? "사물함에 숨기" : "책상 밑에 숨기");
        }

        private static GameObject Lamp(Ctx c, Transform group, float x, float y, float brightness, float radius, bool flicker,
            bool sprite = true, float speed = 4f)
        {
            GameObject go = Go("Lamp", group, new Vector2(x, y));
            var light = go.AddComponent<RaycastLight2D>();
            S(light, "brightness", brightness);
            S(light, "radius", radius);
            S(light, "flicker", flicker);
            S(light, "flickerSpeed", speed);
            // 천장에 붙인 저폴리 형광등 (그림 방침: 실사 로우폴리, AGENTS.md). 예전에는 늘 정면을 보는 CeilingLamp.png 빌보드였다.
            if (sprite) LowPolyFixtures.CeilingLight(go, false);
            return go;
        }

        private static T Trigger<T>(Ctx c, string name, float x, float y, float w, float h) where T : Component
        {
            GameObject go = Go(name, c.Triggers, new Vector2(x, y));
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(w, h);
            return go.AddComponent<T>();
        }

        private static Transform Point(Transform parent, string name, float x, float y, float angle = 0f) =>
            Go(name, parent, new Vector2(x, y), angle).transform;

        #endregion

        #region 조명

        private static void BuildLights(Ctx c)
        {
            Transform always = Go("Always (비상 전원)", c.Lights, Vector2.zero).transform;
            Transform ward = Go("Ward (서관)", c.Lights, Vector2.zero).transform;
            c.GroupEast = Go("Powered East", c.Lights, Vector2.zero);
            c.GroupNorth = Go("Powered North", c.Lights, Vector2.zero);
            c.GroupLabs = Go("Powered Labs", c.Lights, Vector2.zero);

            // 처음부터 켜진 것: 로비 한 등, 서관 깜빡이는 등들, 몇몇 비상등
            Lamp(c, always, 15.5f, 3.2f, 0.85f, 2.3f, true, true, 2.5f);
            Lamp(c, always, 6.5f, 14.4f, 0.55f, 1.4f, false, false);
            Lamp(c, always, 27.0f, 3.0f, 0.4f, 1.6f, false, false);
            Lamp(c, always, 30.2f, 3.5f, 0.4f, 1.1f, true, false, 1.5f);
            Lamp(c, always, 26.2f, 4.3f, 0.45f, 1.2f, false, false);
            c.WardLights.Add(Lamp(c, ward, 7.5f, 3.5f, 0.95f, 2.2f, true));
            c.WardLights.Add(Lamp(c, ward, 3.5f, 7.6f, 0.8f, 2.0f, true, true, 6f));
            c.WardLights.Add(Lamp(c, ward, 3.5f, 12.6f, 1.0f, 2.2f, true, true, 3f));

            // 기계실 장치를 풀면 켜지는 것
            Lamp(c, c.GroupEast.transform, 26.0f, 3.5f, 1.0f, 2.6f, false);
            Lamp(c, c.GroupEast.transform, 29.2f, 2.0f, 0.9f, 2.0f, false);
            Lamp(c, c.GroupEast.transform, 21.5f, 3.5f, 0.85f, 2.0f, true);
            Lamp(c, c.GroupEast.transform, 28.5f, 9.5f, 0.85f, 2.0f, false);
            Lamp(c, c.GroupEast.transform, 28.5f, 14.5f, 0.85f, 2.0f, true, true, 5f);

            Lamp(c, c.GroupNorth.transform, 15.5f, 9.5f, 0.85f, 2.0f, false);
            Lamp(c, c.GroupNorth.transform, 15.5f, 14.5f, 0.8f, 2.0f, true);
            foreach (float x in new[] { 5.5f, 11.5f, 17.5f, 23.0f, 27.5f })
                Lamp(c, c.GroupNorth.transform, x, 17.5f, 0.9f, 2.3f, x > 20f);
            Lamp(c, c.GroupNorth.transform, 11.5f, 21.0f, 1.0f, 2.8f, false);
            Lamp(c, c.GroupNorth.transform, 17.5f, 20.0f, 0.7f, 1.8f, true, true, 7f);
            Lamp(c, c.GroupNorth.transform, 4.8f, 20.8f, 0.7f, 2.0f, false);
            Lamp(c, c.GroupNorth.transform, 21.8f, 20.8f, 0.75f, 2.0f, false);

            Lamp(c, c.GroupLabs.transform, 19.0f, 10.0f, 0.9f, 2.4f, false);
            Lamp(c, c.GroupLabs.transform, 19.5f, 13.8f, 0.8f, 2.2f, true);
            Lamp(c, c.GroupLabs.transform, 24.8f, 11.8f, 0.85f, 2.6f, false);
            Lamp(c, c.GroupLabs.transform, 12.8f, 11.5f, 0.6f, 1.6f, true, true, 8f);
        }

        #endregion
    }
}
