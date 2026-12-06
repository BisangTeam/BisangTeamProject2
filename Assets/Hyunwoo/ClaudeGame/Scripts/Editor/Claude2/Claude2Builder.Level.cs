using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._01.Scripts.StereophonicSound;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class Claude2Builder
    {
        private static void BuildLevel(Scene scene, Tiles2 tiles, Records2 records, Missions2 missions)
        {
            var c = new Ctx2 { Scene = scene, Tiles = tiles, Records = records, Missions = missions };
            c.Grid = LayoutGrid();
            Report.AppendLine(Ascii(c.Grid));

            ClearOldContent(c);
            PaintTilemaps(c);
            SetupRenderer(c);

            Transform left = Find(scene, "Left").transform;
            c.Level = Go("Claude2 Level", left, Vector2.zero).transform;
            c.Doors = Go("Doors", c.Level, Vector2.zero).transform;
            c.Props = Go("Props", c.Level, Vector2.zero).transform;
            c.Decor = Go("Wall Decor", c.Level, Vector2.zero).transform;
            c.Lights = Go("Lights", c.Level, Vector2.zero).transform;
            c.Paper = Go("Records", c.Level, Vector2.zero).transform;
            c.Items = Go("Items", c.Level, Vector2.zero).transform;
            c.Triggers = Go("Triggers", c.Level, Vector2.zero).transform;
            c.Waypoints = Go("07 Waypoints", c.Level, Vector2.zero).transform;
            c.Points = Go("Points", c.Level, Vector2.zero).transform;
            c.Emergency = Go("Emergency (배터리 비상등)", c.Lights, Vector2.zero).transform;
            c.Powered = Go("Powered (발전기 회로)", c.Lights, Vector2.zero).transform;

            SetupPlayer(c);
            SetupHud(c);
            BuildDoors(c);
            c.Stalker = Add<StalkerAI>(Find(scene, "Left/Watcher"));
            SetupMissionsAndDirector(c);

            BuildEmergencyRoom(c);
            BuildHub(c);
            BuildOutpatient(c);
            BuildWard(c);
            BuildNorth(c);
            BuildResearch(c);
            BuildEast(c);
            BuildBasement(c);

            BuildWaypoints(c);
            SetupMonster(c);
            WireDirector(c);
            SetupSound(c);
            BuildCues(c);
        }

        #region 문

        private static void BuildDoors(Ctx2 c)
        {
            foreach (DoorSpec def in Doors)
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
                S(door, "openSpeed", def.Look is Door2.Shutter or Door2.FireDoor or Door2.Research ? 0.9f : 1.5f);
                S(door, "startOpen", def.StartOpen);
                S(door, "canPeek", false);
                S(door, "canToggle", true);
                c.DoorByName[def.Name] = door;

                if (!def.Locked && def.Name != "Door ER Exit") continue;
                var gate = go.AddComponent<StoryGate>();
                S(gate, "locked", def.Locked);
                S(gate, "lockedMessage", def.LockedMessage ?? "");
                if (def.Locked)
                {
                    door.enabled = false;
                    // 잠긴 동안 07도 못 지나가게 길을 막는다.
                    GameObject blockGo = Go("07 Block", go.transform, go.transform.position, angle);
                    var block = blockGo.AddComponent<NavMeshObstacle>();
                    block.shape = NavMeshObstacleShape.Box;
                    block.size = new Vector3(1f, 0.5f, 1f);
                    block.carving = true;
                    block.carveOnlyStationary = false;
                    S(gate, "block", block);
                }
                c.Gates[def.Name] = gate;
            }
        }

        private static Texture2D DoorTexture(Door2 look) => look switch
        {
            Door2.Metal => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hyunwoo/Raycasting2D/Textures/Door.png"),
            Door2.Shutter => Surface("gate_shutter"),
            Door2.FireDoor => Surface("gate_firedoor"),
            Door2.Card => Surface("gate_card"),
            Door2.Research => Surface("gate_research"),
            Door2.Bars => Surface("gate_bars"),
            _ => Surface("door_ward")
        };

        #endregion

        #region 07

        private static void BuildWaypoints(Ctx2 c)
        {
            (string name, float x, float y)[] points =
            {
                ("Bay", 5.0f, 4.0f), ("ER Triage", 13.5f, 3.0f), ("ER Storage", 19.8f, 2.0f), ("ER Treat", 13.5f, 9.5f),
                ("ER Resus", 19.0f, 9.8f), ("ER Back", 17.5f, 16.5f),
                ("Hall W", 23.0f, 16.5f), ("Hall E", 32.5f, 17.0f), ("Hall N", 27.5f, 20.0f),
                ("OP Corridor", 40.5f, 12.0f), ("Lobby W", 37.5f, 4.0f), ("Lobby E", 45.0f, 3.5f), ("Pharmacy", 38.0f, 11.0f),
                ("Admin", 44.0f, 9.5f), ("Clinic", 50.0f, 9.5f), ("Radiology", 50.5f, 3.0f),
                ("Ward Hall", 15.0f, 18.5f), ("Ward Mid", 12.5f, 26.0f), ("Ward North", 12.5f, 32.0f), ("201", 9.5f, 21.0f),
                ("202", 15.5f, 21.5f), ("203", 9.5f, 25.5f), ("Nurse", 15.5f, 25.0f), ("205", 9.5f, 29.5f), ("Shower", 15.5f, 29.5f),
                ("Day Room", 19.5f, 23.0f), ("Linen", 9.5f, 33.0f),
                ("North W", 15.0f, 35.5f), ("North Mid", 24.0f, 35.5f), ("North Passage", 27.5f, 28.0f), ("North E", 31.5f, 35.5f),
                ("Control Ante", 19.5f, 38.0f), ("Control Room", 27.5f, 40.0f), ("Server", 19.5f, 41.5f), ("Relay", 11.0f, 38.5f),
                ("Research Corridor", 45.0f, 35.5f), ("Research E", 54.0f, 35.5f), ("Lab", 36.0f, 39.0f), ("OR", 41.0f, 38.0f),
                ("PI", 48.0f, 39.5f), ("Specimen", 55.5f, 38.5f), ("Observation", 47.5f, 30.5f), ("Prep", 40.5f, 31.0f),
                ("East Passage", 44.0f, 17.5f), ("Workshop", 39.0f, 21.5f), ("Machine", 46.0f, 21.0f), ("Boiler", 55.5f, 18.5f),
                ("East Corridor", 56.5f, 28.0f),
                ("B Landing", 65.0f, 5.0f), ("B Corridor", 70.0f, 5.5f), ("B Corridor E", 77.0f, 5.5f), ("B Vertical", 72.5f, 11.0f),
                ("Morgue", 68.5f, 9.5f), ("Autopsy", 76.5f, 8.5f), ("Archive", 77.0f, 14.5f), ("Laundry", 68.5f, 15.5f), ("Pipes", 69.5f, 2.2f)
            };
            var byName = new Dictionary<string, Transform>();
            foreach (var (name, x, y) in points) byName[name] = Point(c.Waypoints, name, x, y);
            foreach (string name in new[] { "Bay", "Radiology", "Linen", "Day Room", "Boiler", "Specimen", "Relay", "Clinic", "ER Storage", "Workshop" })
                c.GroundRetreats.Add(byName[name]);
            foreach (string name in new[] { "Archive", "Pipes", "Laundry", "Autopsy" }) c.BasementRetreats.Add(byName[name]);
            foreach (string name in new[] { "ER Resus", "Radiology", "203", "Shower", "Server", "OR", "Boiler", "Morgue", "Linen", "Pharmacy", "Specimen", "Archive" })
                c.Distant.Add(byName[name]);
        }

        private static void SetupMonster(Ctx2 c)
        {
            GameObject watcher = Find(c.Scene, "Left/Watcher");
            watcher.SetActive(true);
            watcher.transform.position = new Vector3(13.5f, 11.3f, 0f);
            var oldSprite = watcher.GetComponent<RaycastSprite2D>();
            if (oldSprite != null) Object.DestroyImmediate(oldSprite);
            for (int i = watcher.transform.childCount - 1; i >= 0; i--)
                if (watcher.transform.GetChild(i).name.StartsWith("Frame")) Object.DestroyImmediate(watcher.transform.GetChild(i).gameObject);

            var frames = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                GameObject frame = Go("Frame " + i, watcher.transform, watcher.transform.position);
                var sprite = frame.AddComponent<RaycastSprite2D>();
                S(sprite, "image", AssetDatabase.LoadAssetAtPath<Texture2D>(MonsterDir + "watcher_" + i + ".png"));
                S(sprite, "height", 0.94f);
                S(sprite, "elevation", 0f);
                frame.SetActive(i == 0);
                frames.Add(frame);
            }
            SArray(Add<MonsterFrames>(watcher), "frames", frames);

            var hiding = c.Player.GetComponent<HidingController2D>();
            var chase = watcher.GetComponent<MonsterChase2D>();
            S(chase, "hidingController", hiding);
            S(chase, "wallMask", 1 << WallLayer);
            S(chase, "gameOverOnCatch", false);
            S(hiding, "monster", chase);

            var agent = watcher.GetComponent<NavMeshAgent>();
            agent.radius = 0.16f;
            agent.speed = 1.1f;
            agent.acceleration = 6f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0f;

            S(c.Stalker, "player", c.Player.transform);
            S(c.Stalker, "hiding", hiding);
            S(c.Stalker, "legacyChase", chase);
            S(c.Stalker, "wallMask", 1 << WallLayer);
            S(c.Stalker, "waypointRoot", c.Waypoints);
            S(c.Stalker, "stalkEvery", new Vector2(55f, 95f));

            GameObject loud = Find(c.Scene, "Left/Watcher/LoudPlace");
            var source = loud.GetComponent<AudioSource>();
            source.resource = null;
            source.clip = null;
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 30f;
            S(Add<ProcLoop>(loud), "clip", (int)ProcLoopClip.MonsterBreath);
            var loudPos = loud.GetComponent<LoudPos>();
            S(loudPos, "_audioMinDistance", 1.5f);
            S(loudPos, "_audioMaxDistance", 12f);
            S(loudPos, "_cornerVolume", 0.02f);
        }

        #endregion

        #region 임무·감독

        private static void SetupMissionsAndDirector(Ctx2 c)
        {
            GameObject watcher = Find(c.Scene, "Left/Watcher");
            var chase = watcher.GetComponent<MonsterChase2D>();

            var missionGo = new GameObject("Claude2 Missions");
            SceneManager.MoveGameObjectToScene(missionGo, c.Scene);
            c.MissionManager = missionGo.AddComponent<MissionManager>();
            S(c.MissionManager, "startMission", c.Missions.Arrive);
            Transform glimpse = Go("Glimpse Points", c.Points, Vector2.zero).transform;
            Point(glimpse, "ER Glimpse A", 13.5f, 11.3f);
            Point(glimpse, "ER Glimpse B", 13.5f, 13.7f);
            Point(glimpse, "ER Glimpse C", 13.5f, 16.2f);
            var monsterDirector = missionGo.AddComponent<MonsterDirector2D>();
            S(monsterDirector, "monster", chase);
            S(monsterDirector, "points", glimpse);

            var directorGo = new GameObject("Claude2 Director");
            SceneManager.MoveGameObjectToScene(directorGo, c.Scene);
            c.Director = directorGo.AddComponent<HubDirector>();
            directorGo.AddComponent<AudioHub>();
            directorGo.AddComponent<BrainAnnotations>();
            directorGo.AddComponent<OutputUnlock>();
            directorGo.AddComponent<HeartbeatAudio>();
            directorGo.AddComponent<AreaNames>();
        }

        private static void WireDirector(Ctx2 c)
        {
            GameObject directorGo = c.Director.gameObject;
            var audio = directorGo.GetComponent<AudioHub>();
            var brainLinks = directorGo.GetComponent<BrainAnnotations>();
            var unlock = directorGo.GetComponent<OutputUnlock>();
            var heartbeatAudio = directorGo.GetComponent<HeartbeatAudio>();
            var areas = directorGo.GetComponent<AreaNames>();
            GameObject watcher = Find(c.Scene, "Left/Watcher");

            GameObject heart = Find(c.Scene, "Right/PlayerUI/Player Panel/Player/Heart");
            const string organs = "Right/PlayerUI/Player Panel/Player/";
            var sockets = new List<Object>();
            foreach (string organ in new[] { "Eye", "Ear", "Leg", "Brain", "Hand" })
            {
                GameObject go = Find(c.Scene, organs + organ);
                sockets.Add(go.GetComponent<institution>());
                // 1편과 같은 밸런스: 장기 소모 5/초 → 4/초. 제한 상태에서 셋, 해제 후 넷을 유지할 수 있다.
                S(go.GetComponent<AbstractViscera>(), "reduceGauge", 0.4f);
            }
            var move = c.Player.GetComponent<PlayerMove>();

            S(audio, "listener", c.Player.transform);
            S(audio, "pageTurn", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Seonho/06.Sound/49053354-page-turn-305789.mp3"));
            SArray(audio, "distantPoints", Objects(c.Distant));

            S(brainLinks, "brain", Find(c.Scene, organs + "Brain").GetComponent<BrainModule>());
            S(brainLinks, "font", Font());
            SArray(brainLinks, "records", Objects(c.Records.All));

            S(unlock, "move", move);
            S(unlock, "view", c.View);
            S(unlock, "heart", heart.GetComponent<HeartModule>());
            S(heartbeatAudio, "heartbeat", heart.GetComponent<Heartbeat>());
            S(heartbeatAudio, "stalker", c.Stalker);

            // 구역 이름: 방 정의를 그대로 쓴다.
            var so = new SerializedObject(areas);
            SerializedProperty list = so.FindProperty("areas");
            list.arraySize = Rooms.Length;
            for (int i = 0; i < Rooms.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = Rooms[i].Name;
                e.FindPropertyRelative("cells").rectIntValue = Rooms[i].Area;
            }
            so.FindProperty("player").objectReferenceValue = c.Player.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            HubDirector d = c.Director;
            S(d, "playerBody", c.PlayerBody);
            S(d, "playerMove", move);
            S(d, "interactor", c.Player.GetComponent<PlayerInteractor>());
            S(d, "hiding", c.Player.GetComponent<HidingController2D>());
            S(d, "walkFeedback", Find(c.Scene, "Left/WalkFeedback").GetComponent<WalkFeedback>());
            S(d, "heartControl", heart.GetComponent<Heart>());
            SArray(d, "sockets", sockets);
            S(d, "minimapFog", Find(c.Scene, "Left/Map Player/Map Marker/MineMap").GetComponent<MiniMapFog>());
            S(d, "reader", c.Reader);
            S(d, "hud", c.Hud);
            S(d, "unlock", unlock);
            S(d, "heartbeatAudio", heartbeatAudio);
            S(d, "view", c.View);
            S(d, "keyRing", c.KeyRing);
            S(d, "startPoint", Point(c.Points, "Start", 4.6f, 3.2f, -90f));

            S(d, "generator", c.Generator);
            SArray(d, "poweredLights", new List<Object> { c.Powered.gameObject });
            var litZones = new[] { new RectInt(22, 13, 12, 8), new RectInt(26, 8, 10, 4) };
            var dso = new SerializedObject(d);
            SerializedProperty zones = dso.FindProperty("litZones");
            zones.arraySize = litZones.Length;
            for (int i = 0; i < litZones.Length; i++) zones.GetArrayElementAtIndex(i).rectIntValue = litZones[i];
            dso.ApplyModifiedPropertiesWithoutUndo();

            S(d, "missions", c.MissionManager);
            S(d, "monsterDirector", c.MissionManager.GetComponent<MonsterDirector2D>());
            S(d, "stalker", c.Stalker);
            S(d, "legacyChase", watcher.GetComponent<MonsterChase2D>());
            SArray(d, "groundRetreats", Objects(c.GroundRetreats));
            SArray(d, "basementRetreats", Objects(c.BasementRetreats));
            S(d, "basementFromX", (float)BasementX);
            S(d, "groundStairs", Point(c.Points, "07 Stairs Ground", 23.5f, 11.3f));
            S(d, "basementStairs", Point(c.Points, "07 Stairs Basement", 65.0f, 4.0f));

            S(d, "erExit", c.Gates["Door ER Exit"]);
            S(d, "eastShutter", c.Gates["Gate East Shutter"]);
            S(d, "northShutter", c.Gates["Gate North Shutter"]);
            S(d, "researchWest", c.Gates["Gate Research West"]);
            S(d, "researchEast", c.Gates["Gate Research East"]);
            S(d, "controlDoor", c.Gates["Gate Control"]);
            S(d, "wardBackDoor", c.Gates["Gate Ward Back"]);

            S(d, "wardGlimpseFrom", Point(c.Points, "Ward Glimpse From", 9.6f, 29.5f));
            S(d, "wardGlimpseTo", Point(c.Points, "Ward Glimpse To", 15.6f, 29.4f));
            S(d, "showerWall", Point(c.Points, "Shower Wall", 16.5f, 29.5f));
            S(d, "showerApproach", Point(c.Points, "Shower Approach", 12.5f, 33.2f));
            S(d, "researchDoorway", Point(c.Points, "Research Doorway", 49.5f, 35.5f));
            S(d, "researchLeave", Point(c.Points, "Research Leave", 55.5f, 35.5f));
            SArray(d, "wardLights", Objects(c.WardLights));
            SArray(d, "basementLights", Objects(c.BasementLights));

            S(d, "facilityA", c.FacilityA);
            S(d, "facilityB", c.FacilityB);
            S(d, "machineHum", c.MachineHum);
            S(d, "facilityAPoint", Point(c.Points, "Checkpoint Machine", 47.5f, 23.5f, 0f));
            SArray(d, "breakers", Objects(c.Breakers));
            S(d, "syncBreaker", 3);
            S(d, "relayRoom", Point(c.Points, "Relay Room", 11.5f, 39.0f));
            SArray(d, "cutByBreaker1", new List<Object> { c.Powered.gameObject });
            SArray(d, "cutByBreaker2", Objects(c.WardLights));
            S(d, "normalEndingExit", Point(c.Points, "Normal Ending Exit", 23.5f, 38.5f));
            S(d, "hiddenEndingEntry", Point(c.Points, "Hidden Ending Entry", 23.6f, 38.5f));
            S(d, "hiddenEndingStand", Point(c.Points, "Hidden Ending Stand", 25.6f, 39.4f));

            S(d, "openingOrder", c.Records.Order);
            S(d, "reportComplete", c.Records.ReportComplete);
            S(d, "reportFailed", c.Records.ReportFailed);
            S(d, "followUpOrder", c.Records.FollowUp);

            // PSW 임무 트리거로 응급실 안과 중앙 홀 도착을 기록한다.
            MissionArea(c, "Mission · 응급실 안", c.Missions.Arrive, 13.5f, 7.45f, 0.9f, 0.5f, d.OnErGlimpse);
            MissionArea(c, "Mission · 중앙 홀", c.Missions.Hall, 22.45f, 16.5f, 0.5f, 0.9f, null);
        }

        private static void MissionArea(Ctx2 c, string name, MissionDataSO mission, float x, float y, float w, float h, UnityAction onAccepted)
        {
            var trigger = Trigger<MissionTrigger2D>(c, name, x, y, w, h);
            S(trigger, "missions", c.MissionManager);
            S(trigger, "mission", mission);
            S(trigger, "objectiveIndex", 0);
            S(trigger, "player", c.PlayerBody);
            if (onAccepted == null) return;
            FieldInfo field = typeof(MissionTrigger2D).GetField("onAccepted", BindingFlags.NonPublic | BindingFlags.Instance);
            var unityEvent = (UnityEvent)field!.GetValue(trigger);
            UnityEventTools.AddPersistentListener(unityEvent, onAccepted);
            EditorUtility.SetDirty(trigger);
        }

        #endregion

        #region 연출 트리거

        private static void BuildCues(Ctx2 c)
        {
            HubDirector d = c.Director;

            StoryCue leave = Cue(c, "Cue · 응급실 문 닫힘", 13.5f, 13.6f, 0.9f, 0.4f, CueSound.None, Vector2.zero, 0f);
            OnUse(leave, "onTriggered", d.OnLeaveEr);
            Cue(c, "Cue · 통로 위 덕트", 16.0f, 16.5f, 0.4f, 0.9f, CueSound.VentCrawl, new Vector2(19.5f, 16.5f), 0.8f);
            Cue(c, "Cue · 하역장 쪽 물소리", 11.0f, 3.5f, 0.4f, 0.9f, CueSound.Drip, new Vector2(5f, 5.5f), 0.6f);

            StoryCue phone = Cue(c, "Cue · 간호사실 전화", 15.5f, 18.5f, 0.4f, 0.9f, CueSound.PhoneRing, new Vector2(15.5f, 25.5f), 0.9f);
            S(phone, "onlyAfterPower", true);
            StoryCue glimpse = Cue(c, "Cue · 서관 복도 끝", 12.5f, 25.9f, 0.9f, 0.4f, CueSound.None, Vector2.zero, 0f);
            S(glimpse, "onlyAfterPower", true);
            OnUse(glimpse, "onTriggered", d.OnWardGlimpse);
            Cue(c, "Cue · 샤워실 물방울", 14.5f, 29.5f, 0.3f, 0.8f, CueSound.Drip, new Vector2(16.3f, 30.3f), 0.7f);

            StoryCue lobby = Cue(c, "Cue · 영상의학과 쪽 문", 40.5f, 6.4f, 0.9f, 0.4f, CueSound.DoorBang, new Vector2(51f, 3f), 0.6f);
            S(lobby, "onlyAfterPower", true);
            Cue(c, "Cue · 지하 덕트", 67.5f, 5.5f, 0.4f, 0.9f, CueSound.VentCrawl, new Vector2(70f, 9f), 0.8f);
            Cue(c, "Cue · 기록보관실 삐걱", 72.5f, 12.5f, 0.9f, 0.4f, CueSound.Creak, new Vector2(77f, 15f), 0.7f);

            StoryCue follow = Cue(c, "Cue · 동관 통로 뒤 발소리", 42.0f, 17.5f, 0.4f, 0.9f, CueSound.MonsterStep, new Vector2(36f, 17.5f), 0.8f);
            S(follow, "onlyAfterPower", true);
            StoryCue pop = Cue(c, "Cue · 연구동 복도 형광등", 40.0f, 35.5f, 0.4f, 0.9f, CueSound.LightPop, new Vector2(42f, 35.5f), 0.9f);
            if (c.NorthLights.Count > 0) SArray(pop, "turnOff", new List<Object> { c.NorthLights[^1] });
            Cue(c, "Cue · 배전실 벽 두드림", 15.5f, 39.5f, 0.9f, 0.4f, CueSound.Knock, new Vector2(11f, 42.5f), 0.7f);
            Cue(c, "Cue · 관찰 병실 숨소리", 47.5f, 34.5f, 0.9f, 0.4f, CueSound.Breath, new Vector2(49f, 29f), 0.5f);

            Checkpoint(c, "응급 처치 구역", 13.5f, 7.45f, 0.9f, 0.5f, 0f);
            Checkpoint(c, "중앙 홀", 22.45f, 16.5f, 0.5f, 0.9f, -90f);
            Checkpoint(c, "서관 복도", 12.5f, 19.6f, 0.9f, 0.4f, 0f);
            Checkpoint(c, "지하 계단", 66.0f, 5.5f, 0.4f, 0.9f, -90f);
            Checkpoint(c, "동관 통로", 36.0f, 17.5f, 0.4f, 0.9f, -90f);
            Checkpoint(c, "연구동 복도", 36.5f, 35.5f, 0.4f, 0.9f, -90f);
            Checkpoint(c, "관제동", 19.5f, 37.6f, 0.9f, 0.4f, 0f);
        }

        #endregion
    }
}
