using System.Collections.Generic;
using System.Linq;
using Hyunwoo.Raycasting2D.Scripts;
using NavMeshPlus.Components;
using Seonho._01.Scripts.StereophonicSound;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Tilemaps;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀 이후 구역을 짓는 도구와 07·진행 감독 연결, NavMesh 굽기.
    public static partial class IntroBuilder
    {
        private const string NavMeshPath = Root + "NavMesh/NavMesh-Hospital.asset";

        private sealed class HospitalCtx
        {
            public HospitalFlow Flow;
            public StalkerAI Monster;
            public Transform Waypoints;
            public Transform WardWake, PrepBurst, DarkBurst, BasementCheckpoint, RecoveryCheckpoint;
            public readonly List<GameObject> SecurityLocked = new(), SecurityOpen = new(), Indicator = new(), SirenLights = new();
            public readonly GameObject[] BreakerLights = new GameObject[4];
            public AudioSource Shaft, Siren;
            public ConsoleScreen RecoveryScreen, FinalScreen;
        }

        // 소품 발자국(m). 07이 소품을 뚫고 지나가지 않게 NavMesh에 구멍을 낸다.
        private static readonly Dictionary<RaycastPropKind, Vector2> Footprint = new()
        {
            [RaycastPropKind.Locker] = new(0.44f, 0.5f), [RaycastPropKind.Desk] = new(1.2f, 0.62f),
            [RaycastPropKind.FileCabinet] = new(0.48f, 0.64f), [RaycastPropKind.Shelf] = new(1.02f, 0.38f),
            [RaycastPropKind.WaitingChairs] = new(1.62f, 0.56f), [RaycastPropKind.Counter] = new(2.7f, 0.75f),
            [RaycastPropKind.Machine] = new(2.9f, 0.96f), [RaycastPropKind.Console] = new(2.0f, 0.8f),
            [RaycastPropKind.Crate] = new(0.54f, 0.5f), [RaycastPropKind.Gurney] = new(0.7f, 2.0f),
            [RaycastPropKind.Generator] = new(2.0f, 0.96f), [RaycastPropKind.Drum] = new(0.6f, 0.6f),
            [RaycastPropKind.MorgueBank] = new(2.4f, 0.8f), [RaycastPropKind.OperatingTable] = new(0.6f, 2.0f),
            [RaycastPropKind.Sink] = new(0.56f, 0.44f), [RaycastPropKind.Wheelchair] = new(0.62f, 0.7f),
            [RaycastPropKind.Vending] = new(0.92f, 0.8f), [RaycastPropKind.CctvDesk] = new(2.2f, 0.7f),
            [RaycastPropKind.Bench] = new(1.6f, 0.44f), [RaycastPropKind.Stretcher] = new(0.66f, 2.0f),
            [RaycastPropKind.BigCrate] = new(1.22f, 0.92f)
        };

        #region 좌표

        // 지하 칸 좌표(u, v) → 설계 좌표
        private static float BU(float u) => BasementX + u;
        private static float BV(float v) => BasementY + v;

        // 설계 영역 [x0, x1) × [y0, y1) → 유니티 월드 사각형
        private static Rect URect(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, Top + 1 - y1, x1, Top + 1 - y0);

        private static Rect URectRoom(int x0, int y0, int x1, int y1) => URect(x0, y0, x1 + 1, y1 + 1);

        #endregion

        #region 소품

        // 소품 + NavMesh 구멍
        private static GameObject F(Ctx c, RaycastPropKind kind, float x, float y, float face, string name = null, Texture2D custom = null,
            float elevation = 0f)
        {
            GameObject go = Prop(c, kind, x, y, face, name, custom: custom, elevation: elevation);
            if (Footprint.TryGetValue(kind, out Vector2 size)) Carve(go, size.x, size.y);
            return go;
        }

        private static void Carve(GameObject go, float widthM, float lengthM)
        {
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(widthM / Mpu, lengthM / Mpu, 1f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
        }

        // 숨을 수 있는 사물함 (+ NavMesh 구멍)
        private static GameObject HideLocker(Ctx c, float x, float y, float face, string name = "Locker")
        {
            GameObject go = Locker(c, x, y, face, true, name);
            Carve(go, 0.44f, 0.5f);
            return go;
        }

        // 세오크민의 침대 (RaycastBedBuilder2D). 머리 쪽이 뒤(-up), face가 발 쪽.
        private static GameObject Bed(Ctx c, float x, float y, float face, string name = "Bed", bool bare = false)
        {
            GameObject go = Go(name, c.Props, P(x, y), face);
            var bed = go.AddComponent<RaycastBedBuilder2D>();
            const string dir = "Assets/Seokmin/RaycastBed/RaycastBed/";
            (string field, string file)[] map =
            {
                ("underSide", "bed_under_side"), ("underEnd", "bed_under_end"), ("deckSide", "bed_deck_side"),
                ("deckEnd", "bed_deck_end"), ("mattressSide", "bed_mattress_side"), ("mattressTop", "bed_mattress_top"),
                ("blanket", "bed_blanket"), ("pillow", "bed_pillow"), ("headboard", "bed_headboard"),
                ("footboard", "bed_footboard"), ("railHead", "bed_rail_head"), ("railFoot", "bed_rail_foot"), ("white", "bed_white")
            };
            foreach (var (field, file) in map)
            {
                if (bare && field is "blanket" or "pillow") continue;
                S(bed, field, AssetDatabase.LoadAssetAtPath<Texture2D>(dir + file + ".png"));
            }
            S(bed, "metersPerUnit", Mpu);
            bed.Build();
            Carve(go, 1.0f, 2.12f);
            return go;
        }

        // 천장까지 닿는 네모 기둥
        private static void Pillar(Ctx c, float x, float y, Texture2D skin)
        {
            Transform g = Group(c, "Pillar (기둥)", x, y, 0f);
            Box(g, "Box_Pillar", 0f, 0f, 0.7f, 0.7f, 0f, Mpu, MetalC, skin, skin, skin, null);
            Box(g, "Box_Base", 0f, 0f, 0.78f, 0.78f, 0f, 0.12f, DarkC, PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"), null);
            Solid(g, 0.7f, 0.7f);
            Carve(g.gameObject, 0.7f, 0.7f);
        }

        // 바닥에 세운 상자 하나 (냉장고, 탁자 따위). w×l×h m, 앞면 텍스처만 다르게.
        private static Transform Block(Ctx c, string name, float x, float y, float face, float w, float l, float h, Texture2D front,
            Texture2D side = null, Texture2D top = null, float bottom = 0f, bool carve = true)
        {
            Transform g = Group(c, name, x, y, face);
            side ??= PropTex("metal_dark");
            Box(g, "Box_" + name, 0f, 0f, w, l, bottom, h, MetalC, front, side, side, top ?? side);
            if (bottom < 0.3f)
            {
                Solid(g, w, l);
                if (carve) Carve(g.gameObject, w, l);
            }
            return g;
        }

        // 책상 위 모니터 (뒤쪽이 짙은 상자)
        private static RaycastBox2D Monitor(Transform parent, float cx, float cy, float bottom, Texture2D screen, string name = "Monitor")
        {
            Texture2D dark = PropTex("metal_dark");
            return Box(parent, name, cx, cy, 0.5f, 0.08f, bottom, 0.34f, DarkC, screen, dark, dark, dark);
        }

        // 벽에 붙은 장치 화면 + 상태 전환 (ConsoleScreen)
        private static ConsoleScreen Screen(Ctx c, Transform owner, float cx, float cy, float bottom, string[] states, float lampX, float lampY)
        {
            RaycastBox2D face = Box(owner, "Screen", cx, cy, 0.62f, 0.06f, bottom, 0.38f, DarkC, T(states[0]), PropTex("metal_dark"),
                PropTex("metal_dark"), PropTex("metal_dark"));
            GameObject glow = Lamp(c.Lights, lampX, lampY, 0.28f, 0.9f, false, false, name: "Screen Glow");
            var screen = owner.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", face);
            SArray(screen, "states", states.Select(s => (Object)T(s)).ToList());
            S(screen, "glow", glow.GetComponent<RaycastLight2D>());
            return screen;
        }

        // 조작 지점. 메시지가 빈 거부는 덜컥 소리만 낸다.
        private static UseSpot Use(Ctx c, string name, float x, float y, string prompt, UnityAction action, float reach = 1.0f,
            string[] flags = null, string doneFlag = null, float noise = 2f)
        {
            GameObject go = Go("Use · " + name, c.Triggers, P(x, y));
            var spot = go.AddComponent<UseSpot>();
            S(spot, "prompt", prompt);
            S(spot, "reach", reach);
            S(spot, "missingFlagMessage", "");
            S(spot, "noise", noise);
            if (flags != null) Strings(spot, "requiredFlags", flags);
            if (!string.IsNullOrEmpty(doneFlag)) S(spot, "doneFlag", doneFlag);
            if (action != null) OnUse(spot, "onUsed", action);
            return spot;
        }

        // 체크포인트만 거는 트리거
        private static StoryCue Checkpoint(Ctx c, string name, float x, float y, float w, float h, Vector2 at, float angle,
            UnityAction action = null)
        {
            StoryCue cue = Cue(c, "Cue · " + name, x, y, w, h, action);
            S(cue, "checkpoint", true);
            S(cue, "checkpointPoint", Point(c.Points, "Checkpoint · " + name, at.x, at.y, angle));
            return cue;
        }

        private static void Waypoints(Ctx c, string prefix, params Vector2[] points)
        {
            for (int i = 0; i < points.Length; i++) Point(c.H.Waypoints, prefix + " " + i, points[i].x, points[i].y);
        }

        // 문 옆 방 이름판
        private static void DoorSign(Ctx c, string texture, int wx, int wy, char face, float along = 0f) =>
            DecorFit(c, T(texture), wx, wy, face, along, 0.72f, 0.12f, "Sign " + texture);

        private static AudioSource Speaker(Ctx c, string name, float x, float y, float range, float volume)
        {
            GameObject go = Go(name, c.Sounds, P(x, y));
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = range;
            source.dopplerLevel = 0f;
            source.volume = volume;
            return source;
        }

        private static GameObject SirenLamp(Ctx c, float x, float y)
        {
            GameObject lamp = Lamp(c.Lights, x, y, 0.75f, 2.6f, true, false, 9f, "Siren Light (사이렌)");
            var sprite = lamp.AddComponent<RaycastSprite2D>();
            S(sprite, "image", T("siren_red"));
            S(sprite, "height", 0.08f);
            S(sprite, "elevation", 0.86f);
            c.H.SirenLights.Add(lamp);
            return lamp;
        }

        #endregion

        #region 메인 홀 이후 전체

        private static void BuildHospital(Ctx c)
        {
            c.H = new HospitalCtx();
            c.H.Flow = c.Director.gameObject.AddComponent<HospitalFlow>();
            c.H.Waypoints = Go("Monster Waypoints", c.Level, Vector2.zero).transform;

            BuildMainHall(c);
            BuildWard(c);
            BuildClinic(c);
            BuildBasement(c);
            DressRooms(c);

            SetupMonster(c);
            WireHospital(c);
        }

        private static void SetupMonster(Ctx c)
        {
            GameObject watcher = Find(c.Scene, "Left/Watcher");
            if (watcher == null)
            {
                Report.AppendLine("Left/Watcher가 없어 07을 연결하지 못했다.");
                return;
            }
            watcher.transform.position = c.H.WardWake.position;
            var hiding = c.Player.GetComponent<HidingController2D>();
            var chase = watcher.GetComponent<MonsterChase2D>();
            if (chase != null)
            {
                S(chase, "hidingController", hiding);
                S(chase, "wallMask", 1 << WallLayer);
                S(chase, "gameOverOnCatch", false);
                S(hiding, "monster", chase);
            }

            var agent = watcher.GetComponent<NavMeshAgent>();
            agent.radius = 0.16f;
            agent.acceleration = 6f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0f;

            c.H.Monster = Add<StalkerAI>(watcher);
            S(c.H.Monster, "player", c.Player.transform);
            S(c.H.Monster, "hiding", hiding);
            S(c.H.Monster, "legacyChase", chase);
            S(c.H.Monster, "wallMask", 1 << WallLayer);
            S(c.H.Monster, "waypointRoot", c.H.Waypoints);
            // 속도·시야·청력 같은 값은 여기서 넣지 않는다. HospitalFlow가 플레이 때 EventTuning 에셋의 값을 넣어 준다.

            Transform loudGo = watcher.transform.Find("LoudPlace");
            if (loudGo != null)
            {
                var source = loudGo.GetComponent<AudioSource>();
                source.resource = null;
                source.clip = null;
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1f;
                source.maxDistance = 30f;
                S(Add<ProcLoop>(loudGo.gameObject), "clip", (int)ProcLoopClip.MonsterBreath);
                var loudPos = loudGo.GetComponent<LoudPos>();
                if (loudPos != null)
                {
                    S(loudPos, "_audioMinDistance", 1.5f);
                    S(loudPos, "_audioMaxDistance", 12f);
                    S(loudPos, "_cornerVolume", 0.02f);
                }
            }
            // 도입부에서는 보이지 않는다. 병동에 들어서면 HospitalFlow가 깨운다.
            watcher.SetActive(false);
        }

        private static void WireHospital(Ctx c)
        {
            HospitalFlow f = c.H.Flow;
            S(f, "playerBody", c.PlayerBody);
            S(f, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(f, "interactor", c.Player.GetComponent<PlayerInteractor>());
            S(f, "hiding", c.Player.GetComponent<HidingController2D>());
            S(f, "hud", c.Hud);
            S(f, "view", c.View);
            S(f, "director", c.Director);
            S(f, "wallMask", 1 << WallLayer);
            S(f, "monster", c.H.Monster);
            S(f, "waypointRoot", c.H.Waypoints);
            S(f, "wardWake", c.H.WardWake);
            S(f, "prepBurst", c.H.PrepBurst);
            S(f, "darkBurst", c.H.DarkBurst);

            var so = new SerializedObject(f);
            Rects(so, "wardArea", URect(0, -22, 23, 0), URect(0, 0, 10, 5));
            Rects(so, "clinicArea", URect(22, -22, 43, -6), URect(32, -6, 43, 21), URect(22, -6, 32, 0));
            Rects(so, "basementArea", URect(BU(0), BV(0), BU(40), BV(28)));
            so.FindProperty("carUp").rectValue = URect(23, -10, 25, -8);
            so.FindProperty("carOffset").vector2Value = P(BU(2), BV(24)) - P(23, -10);
            so.FindProperty("controlRoom").rectValue = URect(BU(34), BV(8), BU(39), BV(15));
            Rects(so, "ambientRects",
                URect(BU(0), BV(0), BU(40), BV(28)),
                URect(0, -22, 23, 0), URect(0, 0, 10, 5),
                URect(22, -22, 43, 0), URect(32, 0, 43, 21),
                URect(10, 0, 32, 21));
            SerializedProperty levels = so.FindProperty("ambientLevels");
            float[] values = { 0.34f, 0.44f, 0.5f, 0.5f, 0.5f, 0.62f };
            levels.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) levels.GetArrayElementAtIndex(i).floatValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            S(f, "shortcutGate", c.Gates[DoorShortcut]);
            S(f, "prepGate", c.Gates[DoorPrep]);
            S(f, "elevatorHallGate", c.Gates[DoorElevatorHall]);
            S(f, "carGateUp", c.Gates[DoorCarUp]);
            S(f, "carGateDown", c.Gates[DoorCarDown]);
            S(f, "darkGate", c.Gates[DoorDarkRoom]);
            S(f, "recoveryGate", c.Gates[DoorRecoveryOuter]);
            S(f, "blastGate", c.Gates[DoorRecoveryBlast]);
            S(f, "controlExitGate", c.Gates[DoorControlExit]);
            S(f, "finalWestGate", c.Gates[DoorFinalWest]);
            SArray(f, "securityLocked", c.H.SecurityLocked.Cast<Object>().ToList());
            SArray(f, "securityOpen", c.H.SecurityOpen.Cast<Object>().ToList());
            SArray(f, "indicator", c.H.Indicator.Cast<Object>().ToList());
            SArray(f, "sirenLights", c.H.SirenLights.Cast<Object>().ToList());
            SArray(f, "breakerLights", c.H.BreakerLights.Cast<Object>().ToList());
            S(f, "shaft", c.H.Shaft);
            S(f, "siren", c.H.Siren);
            S(f, "basementCheckpoint", c.H.BasementCheckpoint);
            S(f, "recoveryCheckpoint", c.H.RecoveryCheckpoint);
            S(f, "recoveryScreen", c.H.RecoveryScreen);
            S(f, "finalScreen", c.H.FinalScreen);
        }

        private static void Rects(SerializedObject so, string field, params Rect[] rects)
        {
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = rects.Length;
            for (int i = 0; i < rects.Length; i++) p.GetArrayElementAtIndex(i).rectValue = rects[i];
        }

        #endregion

        #region NavMesh

        // 팀이 쓰는 NavMesh 에셋(HyunwooTestScene2)은 건드리지 않고 Intro 폴더에 새로 굽는다.
        private static void BakeHospitalNavMesh(Ctx c)
        {
            GameObject go = Find(c.Scene, "Left/NavMesh");
            var surface = go != null ? go.GetComponent<NavMeshSurface>() : null;
            if (surface == null)
            {
                Report.AppendLine("NavMeshSurface가 없어 NavMesh를 굽지 못했다.");
                return;
            }
            // 도입부·병원 바닥 타일을 걸을 수 있는 곳으로 표시한다. 팀이 넣어 둔 항목은 그대로 둔다.
            GameObject bottomGo = Find(c.Scene, "Left/Raycast Map/Bottom");
            var modifier = bottomGo != null ? bottomGo.GetComponent<NavMeshModifierTilemap>() : null;
            if (modifier != null)
            {
                var so = new SerializedObject(modifier);
                SerializedProperty list = so.FindProperty("m_TileModifiers");
                var present = new HashSet<Object>();
                Tile garden = c.Tiles.Floor[IntroZone.Garden];
                for (int i = 0; i < list.arraySize; i++)
                {
                    SerializedProperty e = list.GetArrayElementAtIndex(i);
                    Object tile = e.FindPropertyRelative("tile").objectReferenceValue;
                    present.Add(tile);
                    // 중앙 정원은 유리벽 너머 바깥이다. 07이 그리로 길을 잡지 않게 걸을 수 없는 곳(1)으로 둔다.
                    if (tile == garden) e.FindPropertyRelative("area").intValue = 1;
                }
                foreach (Tile tile in c.Tiles.Floor.Values)
                {
                    if (present.Contains(tile)) continue;
                    list.arraySize++;
                    SerializedProperty e = list.GetArrayElementAtIndex(list.arraySize - 1);
                    e.FindPropertyRelative("tile").objectReferenceValue = tile;
                    e.FindPropertyRelative("overrideArea").boolValue = true;
                    e.FindPropertyRelative("area").intValue = tile == garden ? 1 : 0;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                modifier.CacheModifiers();
            }
            // 굽는 동안 07은 켜 둔다 (꺼져 있으면 에이전트 종류를 못 찾는 경우가 있다).
            surface.BuildNavMesh();
            NavMeshData data = surface.navMeshData;
            if (data == null)
            {
                Report.AppendLine("NavMesh 굽기 실패");
                return;
            }
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath)!.FullName, Root + "NavMesh"));
            AssetDatabase.Refresh();
            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(data, NavMeshPath);
            S(surface, "m_NavMeshData", data);
            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            Report.AppendLine($"NavMesh: {NavMeshPath} (정점 {triangulation.vertices.Length}, 삼각형 {triangulation.indices.Length / 3})");
        }

        #endregion
    }
}
