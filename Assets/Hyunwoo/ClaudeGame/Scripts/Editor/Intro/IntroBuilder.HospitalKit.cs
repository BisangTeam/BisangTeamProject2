using System.Collections.Generic;
using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using NavMeshPlus.Components;
using Seonho._01.Scripts.StereophonicSound;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀 이후 구역을 짓는 도구와 07·진행 감독 연결, NavMesh 굽기.
    public static partial class IntroBuilder
    {
        private const string NavMeshPath = Root + "NavMesh/NavMesh-Hospital.asset";

        // 시선만 가리는 층 (Ignore Raycast). 렌더러·상호작용처럼 벽 층만 보는 레이캐스트는 지나가고,
        // 07·HospitalFlow의 "보이는가" 검사만 벽과 함께 이 층에 막힌다. 지금은 중정의 나무 밑동과 덤불 두 곳이다.
        private const int SightLayer = 2;
        private static int SightMask => (1 << WallLayer) | (1 << SightLayer);

        private sealed class HospitalCtx
        {
            public HospitalFlow Flow;
            public TemporaryMonsterAI Monster;
            public MonsterCapture Capture;
            public MonsterSounds Sounds;
            public Transform Waypoints;
            public Transform WardWake;
            public Transform Zone2Wake;              // 2구역에서 07이 깨어나는 곳 (IntroBuilder.Zone2.cs)
            public ConsoleScreen ArchiveExitLamp;    // 보관소 비상문 잠금 표시등 (원격 개방 장치가 켠다)
            public UseSpot Remote;                   // 증축 관제실 원격 개방 장치 (엘리베이터 호출을 잇는다)
            public ElevatorArrival Lift;             // 2구역 전용 엘리베이터 (3구역 UndergroundFlow가 첫 추격을 잇는다)
            public UseSpot LiftButton;               // 엘리베이터 칸 안 B2 버튼 (UndergroundFlow.Descend)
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

        // 설계 영역 [x0, x1) × [y0, y1) → 유니티 월드 사각형
        private static Rect URect(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, Top + 1 - y1, x1, Top + 1 - y0);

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

        #endregion

        #region 메인 홀 이후 전체

        private static void BuildHospital(Ctx c)
        {
            c.H = new HospitalCtx();
            c.H.Flow = c.Director.gameObject.AddComponent<HospitalFlow>();
            c.H.Waypoints = Go("Monster Waypoints", c.Level, Vector2.zero).transform;

            BuildMainHall(c);
            BuildZone1(c);
            BuildZone2(c);
            BuildZone3(c);

            SetupMonster(c);
            WireHospital(c);
        }

        // 07은 JUN의 Enemy 1 프리팹이다 (움직임 TemporaryMonsterAI, 잡는 장면 MonsterCapture, 걷는 그림 EnemyVisual).
        // 처음 한 번 Left/Enemy로 놓고, 다시 지을 때는 그대로 둔 채 연결만 다시 한다. 프리팹 연결은 끊지 않으므로 JUN이 프리팹을 고치면 따라온다.
        // 움직임·시야 값은 프리팹 것을 쓴다. 여기서는 1구역 칸 정보와 잡는 장면 UI만 넣는다.
        private const string EnemyPrefabPath = "Assets/JUN/Enemy/Enemy 1.prefab";

        private static void SetupMonster(Ctx c)
        {
            Transform left = Find(c.Scene, "Left").transform;
            Transform placed = left.Find("Enemy");
            GameObject enemy = placed != null ? placed.gameObject : null;
            if (enemy == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
                if (prefab == null)
                {
                    Report.AppendLine(EnemyPrefabPath + "가 없어 07을 놓지 못했다.");
                    return;
                }
                enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, c.Scene);
                enemy.name = "Enemy";
                enemy.transform.SetParent(left, true);
            }
            enemy.transform.position = c.H.WardWake.position;

            // 예전 07(StalkerAI)은 지운다. 계속 나던 숨소리(LoudPlace)는 새 07로 옮긴다.
            Transform watcher = left.Find("Watcher");
            if (watcher != null)
            {
                Transform oldLoud = watcher.Find("LoudPlace");
                if (oldLoud != null && enemy.transform.Find("LoudPlace") == null)
                {
                    oldLoud.SetParent(enemy.transform, false);
                    oldLoud.localPosition = new Vector3(0f, 0f, 0.1f);
                }
                Object.DestroyImmediate(watcher.gameObject);
                Report.AppendLine("예전 07(Left/Watcher, StalkerAI)을 지우고 JUN의 Enemy 1로 바꿨다.");
            }

            var interactor = c.Player.GetComponent<PlayerInteractor>();
            var hiding = c.Player.GetComponent<HidingController2D>();

            c.H.Monster = enemy.GetComponent<TemporaryMonsterAI>();
            S(c.H.Monster, "useHospitalSearch", true);
            S(c.H.Monster, "wanderSpeed", 0.9f);
            S(c.H.Monster, "chaseSpeed", 3.4f);
            S(c.H.Monster, "sightRange", 5.5f);
            S(c.H.Monster, "closeRange", 1.5f);
            S(c.H.Monster, "player", interactor);
            S(c.H.Monster, "floor", Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>());
            // 중정 나무·덤불 뒤로는 보이지 않는다 (시선 가림 층은 트리거라 다니는 길은 막지 않는다).
            S(c.H.Monster, "walls", SightMask);
            // 침대·캐비닛·카운터 같은 소품 충돌체는 Default 층에 있다. 07이 가구를 뚫고 걷지 않게 지나가는 길만 막는다.
            S(c.H.Monster, "blockers", 1 << 0);

            c.H.Capture = enemy.GetComponent<MonsterCapture>();
            S(c.H.Capture, "interactor", interactor);
            S(c.H.Capture, "walls", SightMask);
            S(c.H.Capture, "hand", Find(c.Scene, "Left/MapCanvas/Capture View/Grip").GetComponent<Animator>());
            S(c.H.Capture, "face", Find(c.Scene, "Left/MapCanvas/Capture View/Face Viewport/Face Frame/Face").GetComponent<Animator>());
            S(c.H.Capture, "monitor", Find(c.Scene, "Right/PlayerUI/Player Panel/Background/CRT Background").GetComponent<Image>());

            // JUN의 07은 소리를 내지 않는다. 발소리·그르렁·발견·문 소리는 MonsterSounds가 낸다.
            c.H.Sounds = Add<MonsterSounds>(enemy);

            // 팀의 심장 박동(Heartbeat)과 사물함 숨기(HidingController2D)는 MonsterChase2D로 괴물이 보는지 잰다.
            // 쫓지는 않게 꺼 둔 채(NavMeshAgent도 꺼 둠) 07의 눈으로만 쓴다. 보는 거리는 07의 시야와 같다.
            var sensor = Add<MonsterChase2D>(enemy);
            sensor.enabled = false;
            var agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            S(sensor, "player", c.Player.transform);
            S(sensor, "hidingController", hiding);
            S(sensor, "wallMask", SightMask);
            S(sensor, "gameOverOnCatch", false);
            S(sensor, "sightDistance", new SerializedObject(c.H.Monster).FindProperty("sightRange").floatValue);
            S(hiding, "monster", sensor);
            S(Find(c.Scene, "Right/PlayerUI/Player Panel/Player/Heart").GetComponent<Heartbeat>(), "monster", sensor);

            Transform loudGo = enemy.transform.Find("LoudPlace");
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
                // 숨소리 거리감: LoudPos가 정한 크기·먹먹함 위에 멀수록 작고 둔해지게 한 번 더 건다 (2026-12-05).
                var breath = Add<MonsterBreathDistance>(loudGo.gameObject);
                S(breath, "sounds", c.H.Sounds);
                S(breath, "listener", c.Player.transform);
            }
            // 도입부에서는 보이지 않는다. 병동에 들어서면 HospitalFlow가 깨운다.
            enemy.SetActive(false);
        }

        private static void WireHospital(Ctx c)
        {
            HospitalFlow f = c.H.Flow;
            S(f, "playerBody", c.PlayerBody);
            S(f, "view", c.View);
            S(f, "director", c.Director);
            S(f, "wallMask", SightMask);
            S(f, "monster", c.H.Monster);
            S(f, "capture", c.H.Capture);
            S(f, "sounds", c.H.Sounds);
            S(f, "waypointRoot", c.H.Waypoints);
            S(f, "wardWake", c.H.WardWake);
            S(f, "zone2Wake", c.H.Zone2Wake);

            var so = new SerializedObject(f);
            // 1구역 전체 (메인 홀로 내려가는 입구 칸은 빼고)
            Rects(so, "zone1Area", URect(0, -17, 30, 5));
            // 2구역 (중앙진료부). 증축 구역과 엘리베이터 홀(x 63~)은 뺀다: 07은 그 안으로 들어가지 않는다.
            Rects(so, "zone2Area", URect(30, -37, 63, 5));
            // 밝기: 중정 · 병실 복도 줄 · 중정 둘레와 서쪽·동쪽 방 · 메인 홀, 그 뒤에 2구역 (먼저 맞는 것을 쓴다)
            var rects = new List<Rect> { URect(10, -3, 17, 3), URect(0, -17, 30, -6), URect(0, -6, 30, 5), URect(16, 5, 35, 15) };
            var values = new List<float> { 0.5f, 0.42f, 0.46f, 0.6f };
            foreach ((Rect area, float level) in Zone2Ambient.Concat(Zone3Ambient))
            {
                rects.Add(area);
                values.Add(level);
            }
            Rects(so, "ambientRects", rects.ToArray());
            SerializedProperty levels = so.FindProperty("ambientLevels");
            levels.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) levels.GetArrayElementAtIndex(i).floatValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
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
        // path: 구운 NavMesh를 저장할 곳. JUN 씬 2구역 빌더(IntroBuilder.NewZone2.cs)는 그 씬의 NavMesh 에셋에 굽는다.
        private static void BakeHospitalNavMesh(Ctx c, string path = NavMeshPath)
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
                    // 중정은 유리문으로 드나드는 곳이라 07도 걸어 들어간다 (예전에는 들어갈 수 없는 바깥이라 1로 두었다).
                    if (tile == garden) e.FindPropertyRelative("area").intValue = 0;
                }
                foreach (Tile tile in c.Tiles.Floor.Values)
                {
                    if (present.Contains(tile)) continue;
                    list.arraySize++;
                    SerializedProperty e = list.GetArrayElementAtIndex(list.arraySize - 1);
                    e.FindPropertyRelative("tile").objectReferenceValue = tile;
                    e.FindPropertyRelative("overrideArea").boolValue = true;
                    e.FindPropertyRelative("area").intValue = 0;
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
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            S(surface, "m_NavMeshData", data);
            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            Report.AppendLine($"NavMesh: {path} (정점 {triangulation.vertices.Length}, 삼각형 {triangulation.indices.Length / 3})");
        }

        #endregion
    }
}
