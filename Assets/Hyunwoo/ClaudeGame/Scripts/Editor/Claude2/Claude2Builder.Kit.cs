using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Save;
using Hyunwoo._Scripts.Write;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방을 꾸밀 때 쓰는 도구 모음. 1편 빌더의 같은 이름 도구를 2편 씬 구조에 맞춰 옮겨 왔다.
    public static partial class Claude2Builder
    {
        private static readonly Vector2Int Up = Vector2Int.up, Down = Vector2Int.down, Left = Vector2Int.left, Right = Vector2Int.right;
        private const float DeskTop = 0.755f;
        private static readonly Vector2 Sheet = new(0.21f, 0.3f);

        private sealed class Ctx2
        {
            public Scene Scene;
            public Tiles2 Tiles;
            public Records2 Records;
            public Missions2 Missions;
            public int[,] Grid;
            public Transform Level, Doors, Props, Decor, Lights, Paper, Items, Triggers, Waypoints, Points;
            public GameObject Player;
            public Rigidbody2D PlayerBody;
            public PlayerInventory Inventory;
            public KeyRing KeyRing;
            public RaycastDocumentReader Reader;
            public HudOverlay Hud;
            public RaycastRenderer2D View;
            public HubDirector Director;
            public MissionManager MissionManager;
            public StalkerAI Stalker;
            public readonly Dictionary<string, StoryGate> Gates = new();
            public readonly Dictionary<string, RaycastDoor2D> DoorByName = new();
            public Transform Emergency, Powered;
            public readonly List<GameObject> WardLights = new();
            public readonly List<GameObject> BasementLights = new();
            public readonly List<GameObject> NorthLights = new();
            public readonly List<Transform> GroundRetreats = new();
            public readonly List<Transform> BasementRetreats = new();
            public readonly List<Transform> Distant = new();
            public readonly List<BreakerSwitch> Breakers = new();
            public ConsoleScreen FacilityA, FacilityB;
            public AudioSource MachineHum;
            public Generator Generator;
        }

        #region 소품

        private static GameObject Prop(Ctx2 c, RaycastPropKind kind, float x, float y, float angle, string name = null,
            Vector2? size = null, float elevation = 0f, Texture2D custom = null, bool collider = true, Transform parent = null)
        {
            GameObject go = Go(name ?? kind.ToString(), parent != null ? parent : c.Props, new Vector2(x, y), angle);
            var builder = go.AddComponent<RaycastPropBuilder2D>();
            builder.Setup(kind, size ?? new Vector2(0.21f, 0.3f), elevation, custom, collider, collider);
            builder.Build();
            return go;
        }

        private static GameObject Bed(Ctx2 c, float x, float y, float angle, string name = "Bed")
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

        private static GameObject FloorDecal(Ctx2 c, string texture, float x, float y, float angle, float w, float l) =>
            Prop(c, RaycastPropKind.FloorDecal, x, y, angle, "Decal " + texture, new Vector2(w, l), 0f, PropTex(texture), false);

        private static RecordPickup Paper(Ctx2 c, DocumentWritingDataSO record, float x, float y, float elevation, string texture,
            Vector2 size, float angle = 0f)
        {
            Texture2D look = PropTex(texture);
            if (look == null) look = AssetDatabase.LoadAssetAtPath<Texture2D>(DecorDir + texture + ".png");
            if (look == null) look = AssetDatabase.LoadAssetAtPath<Texture2D>(DocDir + texture + ".png");
            GameObject go = Prop(c, RaycastPropKind.Paper, x, y, angle, "Record " + record.name, size, elevation, look, false, c.Paper);
            var pickup = go.AddComponent<RecordPickup>();
            S(pickup, "record", record);
            S(pickup, "reader", c.Reader);
            S(pickup, "prompt", "읽기");
            return pickup;
        }

        // 벽 칸(wx, wy)의 face 방향 면에 붙는 장식
        private static GameObject WallDecor(Ctx2 c, string texture, int wx, int wy, Vector2Int face, float along,
            float elevation, float width, float height, float sway = 0f)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            if (tex == null)
            {
                Report.AppendLine("장식 텍스처 없음: " + texture);
                return null;
            }
            if (!IsWall(c.Grid, wx, wy)) Report.AppendLine($"벽이 아닌 칸에 장식: {System.IO.Path.GetFileName(texture)} ({wx},{wy})");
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

        // 2편에서 그린 장식
        private static GameObject Sign(Ctx2 c, string file, int wx, int wy, Vector2Int face, float along, float elevation, float width, float height) =>
            WallDecor(c, DecorDir + file + ".png", wx, wy, face, along, elevation, width, height);

        // 팀 장식 텍스처 (HospitalWallProps)
        private static GameObject TeamDecor(Ctx2 c, string file, int wx, int wy, Vector2Int face, float along, float elevation, float width, float height) =>
            WallDecor(c, PropsTex + file + ".png", wx, wy, face, along, elevation, width, height);

        private static GameObject Locker(Ctx2 c, float x, float y, float angle, bool hide)
        {
            GameObject locker = Prop(c, RaycastPropKind.Locker, x, y, angle);
            if (!hide) return locker;
            locker.name = "Locker (숨는 곳)";
            AddHidingSpot(locker.transform, HidingSpotType.Cabinet, 0f, 0.34f, 0.28f, 35f);
            return locker;
        }

        private static GameObject HideDesk(Ctx2 c, float x, float y, float angle, string name)
        {
            GameObject desk = Prop(c, RaycastPropKind.Desk, x, y, angle, name + " (숨는 곳)");
            AddHidingSpot(desk.transform, HidingSpotType.UnderDesk, 0f, 0.34f, 0.3f, 55f);
            return desk;
        }

        private static void AddHidingSpot(Transform owner, HidingSpotType type, float enterForward, float exitForward, float zoneSize, float fov)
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

        private static void Supply(Ctx2 c, GameObject owner, string message = "혈액팩을 챙겼다.")
        {
            var supply = owner.AddComponent<SupplyPickup>();
            S(supply, "inventory", c.Inventory);
            S(supply, "prompt", "혈액팩 챙기기");
            S(supply, "takenMessage", message);
        }

        #endregion

        #region 줍는 물건·장치

        // 경유 통: 바닥에 놓인 빨간 통
        private static ItemPickup Fuel(Ctx2 c, float x, float y, float angle)
        {
            GameObject can = Prop(c, RaycastPropKind.JerryCan, x, y, angle, "Fuel Can", collider: false, parent: c.Items);
            return Item(can, c, "fuel", "경유 통", "fuel", "경유 통 줍기", 1.5f);
        }

        // 열쇠·카드: 책상이나 바닥에 놓인 납작한 물건
        private static ItemPickup KeyItem(Ctx2 c, string id, string displayName, string flag, string texture, float x, float y,
            float elevation, Vector2 size, float angle, string prompt)
        {
            GameObject look = Prop(c, RaycastPropKind.Paper, x, y, angle, displayName, size, elevation,
                AssetDatabase.LoadAssetAtPath<Texture2D>(DecorDir + texture + ".png"), false, c.Items);
            return Item(look, c, id, displayName, flag, prompt, 1f);
        }

        private static ItemPickup Item(GameObject owner, Ctx2 c, string id, string displayName, string flag, string prompt, float noise)
        {
            var item = owner.AddComponent<ItemPickup>();
            S(item, "keyRing", c.KeyRing);
            S(item, "itemId", id);
            S(item, "displayName", displayName);
            S(item, "flag", flag);
            S(item, "prompt", prompt);
            S(item, "noise", noise);
            S(item, "reader", c.Reader);
            SArray(item, "hideWhenTaken", new List<Object> { owner });
            return item;
        }

        private static UseSpot Use(Ctx2 c, string name, float x, float y, string prompt, float reach = 1.1f)
        {
            GameObject go = Go(name, c.Triggers, new Vector2(x, y));
            var use = go.AddComponent<UseSpot>();
            S(use, "keyRing", c.KeyRing);
            S(use, "prompt", prompt);
            S(use, "reach", reach);
            return use;
        }

        private static void OnUse(Object target, string eventField, UnityAction action)
        {
            FieldInfo field = target.GetType().GetField(eventField, BindingFlags.NonPublic | BindingFlags.Instance);
            var unityEvent = (UnityEvent)field!.GetValue(target);
            UnityEventTools.AddPersistentListener(unityEvent, action);
            EditorUtility.SetDirty(target);
        }

        #endregion

        #region 빛·트리거·지점

        private static GameObject Lamp(Transform group, float x, float y, float brightness, float radius, bool flicker,
            bool sprite = true, float speed = 4f)
        {
            GameObject go = Go("Lamp", group, new Vector2(x, y));
            var light = go.AddComponent<RaycastLight2D>();
            S(light, "brightness", brightness);
            S(light, "radius", radius);
            S(light, "flicker", flicker);
            S(light, "flickerSpeed", speed);
            if (!sprite) return go;
            // 천장에 붙인 저폴리 형광등 (그림 방침: 실사 로우폴리, AGENTS.md). 예전에는 늘 정면을 보는 CeilingLamp.png 빌보드였다.
            LowPolyFixtures.CeilingLight(go, false);
            return go;
        }

        private static T Trigger<T>(Ctx2 c, string name, float x, float y, float w, float h) where T : Component
        {
            GameObject go = Go(name, c.Triggers, new Vector2(x, y));
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(w, h);
            return go.AddComponent<T>();
        }

        private static Transform Point(Transform parent, string name, float x, float y, float angle = 0f) =>
            Go(name, parent, new Vector2(x, y), angle).transform;

        private static StoryCue Cue(Ctx2 c, string name, float x, float y, float w, float h, CueSound sound, Vector2 at, float volume)
        {
            var cue = Trigger<StoryCue>(c, name, x, y, w, h);
            S(cue, "sound", (int)sound);
            S(cue, "soundAt", Point(cue.transform, "Sound", at.x, at.y));
            S(cue, "volume", volume);
            return cue;
        }

        private static void Checkpoint(Ctx2 c, string name, float x, float y, float w, float h, float angle)
        {
            StoryCue cue = Cue(c, "Checkpoint · " + name, x, y, w, h, CueSound.None, Vector2.zero, 0f);
            S(cue, "checkpoint", true);
            S(cue, "checkpointPoint", Point(c.Points, "Checkpoint " + name, x, y, angle));
        }

        private static List<Object> Objects<T>(IEnumerable<T> items) where T : Object => items.Cast<Object>().ToList();

        private static void Strings(Object target, string path, params string[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(path);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Ints(Object target, string path, params int[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(path);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).intValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion
    }
}
