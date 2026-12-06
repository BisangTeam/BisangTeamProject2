using System.Collections.Generic;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 남쪽: 구급차 하역장, 응급실, 중앙 홀, 방재실과 발전기실, 외래.
    public static partial class Claude2Builder
    {
        private static string Surf(string file) => SurfaceDir + file + ".png";

        #region 응급실

        private static void BuildEmergencyRoom(Ctx2 c)
        {
            // 하역장: 들것 위에서 깬다. 셔터는 이미 내려와 있다.
            Prop(c, RaycastPropKind.Stretcher, 3.4f, 3.3f, 90f, "Stretcher (깨어난 자리)");
            Paper(c, c.Records.Handoff, 3.15f, 3.32f, 0.7f, "paper_clipboard", new Vector2(0.24f, 0.34f), 84f);
            Prop(c, RaycastPropKind.BigCrate, 2.3f, 6.8f, 180f, "Transport Crate", custom: PropTex("crate_transport"));
            Fuel(c, 3.25f, 6.55f, 12f);
            Prop(c, RaycastPropKind.Crate, 1.5f, 1.45f, 12f);
            Prop(c, RaycastPropKind.Drum, 8.6f, 1.35f, 0f, "Drum (빈 통)");
            FloorDecal(c, "decal_drag", 5.2f, 3.4f, 90f, 0.6f, 2.6f);
            FloorDecal(c, "decal_drag", 5.2f, 4.5f, 92f, 0.6f, 2.4f);
            WallDecor(c, Surf("gate_shutter"), 0, 3, Right, 0.5f, 0f, 1.98f, 0.98f);
            TeamDecor(c, "22_warning_no_entry", 0, 5, Right, 0f, 0.42f, 0.24f, 0.23f);
            TeamDecor(c, "16_emergency_light", 5, 7, Down, 0f, 0.85f, 0.22f, 0.12f);
            Sign(c, "sign_er", 9, 5, Left, 0f, 0.66f, 0.5f, 0.18f);
            Lamp(c.Emergency, 4.5f, 3.6f, 0.8f, 2.8f, true, true, 2.5f);
            Lamp(c.Emergency, 8.2f, 5.8f, 0.4f, 1.4f, false, false);

            // 분류소
            Prop(c, RaycastPropKind.Counter, 15.2f, 4.55f, 180f, "Triage Counter");
            Paper(c, c.Records.Intake, 15.0f, 4.55f, 1.125f, "paper_form", Sheet, 176f);
            Prop(c, RaycastPropKind.WaitingChairs, 11.2f, 1.25f, 0f);
            Prop(c, RaycastPropKind.WaitingChairs, 13.6f, 1.25f, 0f);
            Prop(c, RaycastPropKind.Wheelchair, 16.3f, 2.4f, 40f);
            Prop(c, RaycastPropKind.IVStand, 16.5f, 5.5f, 0f);
            Sign(c, "board_whiteboard", 11, 6, Down, 0f, 0.32f, 0.66f, 0.4f);
            Sign(c, "sign_triage", 16, 6, Down, 0f, 0.78f, 0.3f, 0.12f);
            TeamDecor(c, "14_wall_clock", 12, 6, Down, 0.2f, 0.62f, 0.22f, 0.22f);
            TeamDecor(c, "09_poster_medical_guide", 9, 2, Right, 0f, 0.32f, 0.3f, 0.38f);
            FloorDecal(c, "decal_blood", 12.6f, 2.6f, 30f, 0.8f, 0.8f);
            FloorDecal(c, "decal_papers", 14.2f, 3.0f, 70f, 1.4f, 1.4f);
            Lamp(c.Emergency, 13.5f, 3.2f, 0.75f, 2.6f, true, true, 6f);
            Lamp(c.Powered, 11.0f, 4.5f, 0.8f, 2.2f, false);

            // 비품실: 첫 혈액팩과 첫 사물함
            Prop(c, RaycastPropKind.Shelf, 21.93f, 2.3f, 90f);
            Supply(c, Prop(c, RaycastPropKind.FileCabinet, 18.6f, 3.88f, 180f, "Blood Fridge"));
            Locker(c, 20.6f, 3.907f, 180f, true);
            Prop(c, RaycastPropKind.Crate, 19.2f, 1.4f, 0f);
            TeamDecor(c, "21_warning_biohazard", 19, 0, Up, 0f, 0.45f, 0.24f, 0.23f);
            Lamp(c.Emergency, 19.8f, 2.4f, 0.45f, 1.4f, false, false);

            // 응급 처치 구역: 커튼 친 침대 셋, 덮인 시신
            for (int i = 0; i < 3; i++) Bed(c, 10.4f, 7.6f + i * 1.7f, -90f, "ER Bed " + (i + 1));
            Prop(c, RaycastPropKind.Curtain, 10.45f, 8.45f, 0f, "Curtain", new Vector2(2.4f, 0f));
            Prop(c, RaycastPropKind.Curtain, 10.45f, 10.15f, 0f, "Curtain", new Vector2(2.4f, 0f));
            Prop(c, RaycastPropKind.Gurney, 14.6f, 8.4f, 10f, "Gurney (덮인 시신)");
            Prop(c, RaycastPropKind.Stretcher, 15.8f, 9.9f, -10f);
            HideDesk(c, 16.0f, 11.885f, 180f, "ER Desk");
            Paper(c, c.Records.NurseLog, 15.9f, 11.88f, DeskTop, "paper_sheet", Sheet, 186f);
            Locker(c, 16.907f, 7.4f, 90f, true);
            Prop(c, RaycastPropKind.IVStand, 10.95f, 7.25f, 0f);
            Prop(c, RaycastPropKind.IVStand, 10.95f, 10.95f, 0f);
            TeamDecor(c, "20_nurse_call_button", 9, 8, Right, 0f, 0.4f, 0.18f, 0.14f);
            TeamDecor(c, "19_oxygen_outlet", 9, 9, Right, 0.1f, 0.42f, 0.26f, 0.16f);
            TeamDecor(c, "20_nurse_call_button", 9, 11, Right, 0f, 0.4f, 0.18f, 0.14f);
            TeamDecor(c, "25_decal_handprint", 17, 11, Left, 0f, 0.3f, 0.2f, 0.28f);
            FloorDecal(c, "decal_blood", 13.2f, 10.5f, 0f, 0.9f, 0.9f);
            FloorDecal(c, "decal_drag", 13.5f, 11.2f, 0f, 0.7f, 1.6f);
            Lamp(c.Emergency, 13.5f, 9.5f, 0.7f, 2.8f, true, true, 6f);
            Lamp(c.Powered, 11.5f, 10.5f, 0.6f, 1.8f, false);
            Lamp(c.Powered, 15.5f, 8.0f, 0.6f, 1.8f, false);

            // 소생실: 배터리로 아직 삑삑대는 감시 장치
            Prop(c, RaycastPropKind.Gurney, 20.4f, 9.0f, 0f, "Gurney (소생실 3번)");
            Prop(c, RaycastPropKind.Crate, 18.5f, 7.4f, 0f, "Crash Cart");
            Prop(c, RaycastPropKind.IVStand, 21.4f, 8.2f, 0f);
            GameObject monitor = Go("Patient Monitor (beep)", c.Props, new Vector2(21.4f, 9.6f));
            var beep = monitor.AddComponent<AudioSource>();
            beep.spatialBlend = 1f;
            beep.rolloffMode = AudioRolloffMode.Linear;
            beep.minDistance = 1f;
            beep.maxDistance = 9f;
            beep.volume = 0.4f;
            S(monitor.AddComponent<ProcLoop>(), "clip", (int)ProcLoopClip.MonitorBeep);
            Sign(c, "board_xray", 22, 9, Left, 0f, 0.3f, 0.3f, 0.4f);
            Sign(c, "sign_resus", 17, 10, Left, 0f, 0.76f, 0.3f, 0.12f);
            Lamp(c.Emergency, 19.8f, 9.0f, 0.55f, 1.8f, true, true, 9f);

            // 응급실 뒤 통로
            TeamDecor(c, "25_decal_handprint", 12, 14, Right, 0f, 0.3f, 0.2f, 0.28f);
            TeamDecor(c, "18_exit_sign", 20, 17, Down, 0f, 0.78f, 0.36f, 0.2f);
            TeamDecor(c, "13_vent", 18, 17, Down, 0f, 0.82f, 0.3f, 0.18f);
            FloorDecal(c, "decal_drag", 13.5f, 14.5f, 0f, 0.6f, 2.0f);
            Lamp(c.Powered, 17.5f, 16.5f, 0.7f, 2.0f, true);
        }

        #endregion

        #region 중앙 홀 · 방재실 · 발전기실 · 계단

        private static void BuildHub(Ctx2 c)
        {
            Prop(c, RaycastPropKind.Bench, 27.5f, 16.3f, 0f);
            Prop(c, RaycastPropKind.Bench, 27.5f, 17.75f, 180f);
            Paper(c, c.Records.News, 27.25f, 16.32f, 0.475f, "paper_news", new Vector2(0.42f, 0.28f), 12f);
            Prop(c, RaycastPropKind.Counter, 24.0f, 20.72f, 180f, "Information Desk");
            Prop(c, RaycastPropKind.Vending, 32.5f, 20.85f, 180f);
            Prop(c, RaycastPropKind.Wheelchair, 32.8f, 13.6f, -30f);
            Prop(c, RaycastPropKind.Crate, 22.5f, 20.6f, 8f);
            Sign(c, "board_floorplan", 26, 12, Up, 0f, 0.35f, 0.62f, 0.5f);
            Sign(c, "graffiti_lights", 31, 12, Up, 0.2f, 0.22f, 0.95f, 0.36f);
            Sign(c, "sign_safe", 29, 12, Up, -0.1f, 0.72f, 0.36f, 0.14f);
            Sign(c, "sign_b1", 24, 12, Up, 0f, 0.74f, 0.55f, 0.12f);
            Sign(c, "sign_ward", 21, 19, Right, 0f, 0.75f, 0.6f, 0.12f);
            Sign(c, "sign_outpatient", 34, 16, Left, 0f, 0.75f, 0.5f, 0.12f);
            Sign(c, "sign_machine", 34, 18, Left, 0f, 0.75f, 0.55f, 0.12f);
            TeamDecor(c, "14_wall_clock", 29, 21, Down, 0f, 0.62f, 0.22f, 0.22f);
            TeamDecor(c, "09_poster_medical_guide", 32, 21, Down, 0f, 0.32f, 0.3f, 0.38f);
            TeamDecor(c, "10_poster_handwashing", 21, 14, Right, 0f, 0.32f, 0.29f, 0.37f);
            TeamDecor(c, "16_emergency_light", 28, 21, Down, 0.2f, 0.85f, 0.22f, 0.12f);
            FloorDecal(c, "decal_papers", 24.5f, 15.0f, 40f, 1.6f, 1.6f);
            FloorDecal(c, "decal_drag", 29.0f, 19.5f, 80f, 0.8f, 2.4f);
            foreach (var (x, y) in new[] { (23.6f, 14.5f), (28.0f, 14.2f), (32.4f, 14.5f), (23.6f, 19.6f), (28.0f, 19.0f), (32.4f, 19.6f) })
                Lamp(c.Powered, x, y, 0.95f, 2.8f, false);
            Lamp(c.Emergency, 28.4f, 13.4f, 0.45f, 1.6f, true, false, 3f);

            // 비상계단
            var down = Go("Stairs Down (지하 1층)", c.Triggers, new Vector2(24.0f, 9.5f)).AddComponent<Stairs>();
            S(down, "prompt", "계단 내려가기 — 지하 1층");
            S(down, "arrival", Point(c.Points, "Basement Arrival", 65.4f, 5.4f, -90f));
            S(down, "goesDown", true);
            S(down, "floorName", "지하 1층");
            S(down, "reach", 1.1f);
            Sign(c, "stairs_down", 23, 8, Up, 0.5f, 0f, 1.9f, 0.9f);
            Sign(c, "sign_b1", 22, 10, Right, 0f, 0.74f, 0.55f, 0.12f);
            Lamp(c.Emergency, 24.0f, 10.6f, 0.45f, 1.4f, false, false);

            // 방재실: CCTV, 수신반, 셔터 조작반, 당직 일지
            GameObject cctv = Prop(c, RaycastPropKind.CctvDesk, 28.5f, 8.13f, 0f, "CCTV Desk");
            ConsoleScreen screens = ScreenOn(c, cctv, "Box_Screens", new[] { "cctv_off", "cctv_on" }, new Vector2(28.5f, 8.6f), 0.35f);
            var monitorUse = cctv.AddComponent<SecurityMonitor>();
            S(monitorUse, "stalker", c.Stalker);
            S(monitorUse, "screens", screens);
            S(monitorUse, "focusOffset", new Vector2(0f, 0.05f));
            Paper(c, c.Records.Map, 28.05f, 8.16f, 0.765f, "paper_form", Sheet, 6f);
            Paper(c, c.Records.Status, 29.15f, 8.1f, 0.765f, "paper_sheet", Sheet, -8f);
            Sign(c, "board_fire_panel", 25, 10, Right, 0.1f, 0.35f, 0.5f, 0.32f);
            Sign(c, "board_shutter_panel", 25, 9, Right, 0f, 0.4f, 0.24f, 0.3f);
            UseSpot panel = Use(c, "Shutter Panel (방화셔터 조작반)", 26.15f, 9.45f, "방화셔터 조작반", 1.0f);
            S(panel, "needsPower", true);
            S(panel, "noPowerMessage", "조작반에 불이 들어오지 않는다. 발전기부터 돌려야 한다.");
            S(panel, "requiredItem", "guard_key");
            S(panel, "missingItemMessage", "관리자 키 구멍이 비어 있다. 당직 경비가 키를 가지고 다녔다.");
            S(panel, "doneFlag", "shutters");
            S(panel, "consumeItem", true);
            OnUse(panel, "onUsed", c.Director.OnShutterPanel);
            HideDesk(c, 30.885f, 11.2f, 90f, "Duty Desk");
            Paper(c, c.Records.GuardLog, 30.88f, 11.2f, DeskTop, "paper_folder", new Vector2(0.28f, 0.36f), 96f);
            Prop(c, RaycastPropKind.Bench, 27.2f, 11.84f, 180f, "Cot");
            Sign(c, "board_calendar", 27, 12, Down, 0f, 0.4f, 0.24f, 0.32f);
            Sign(c, "board_cork", 30, 12, Down, 0f, 0.35f, 0.48f, 0.32f);
            Lamp(c.Powered, 28.5f, 10.0f, 1.0f, 2.6f, false);
            Lamp(c.Emergency, 26.6f, 8.6f, 0.5f, 1.6f, false, false);

            // 발전기실
            GameObject generator = Prop(c, RaycastPropKind.Generator, 34.4f, 10.0f, 90f, "Emergency Generator (비상 발전기)");
            ConsoleScreen gauge = ScreenOn(c, generator, "Box_Panel", new[] { "gen_panel_0", "gen_panel_1", "gen_panel_2", "gen_panel_3", "gen_panel_4" },
                new Vector2(34.1f, 9.9f), 0.3f);
            var engine = generator.AddComponent<AudioSource>();
            engine.spatialBlend = 1f;
            engine.rolloffMode = AudioRolloffMode.Linear;
            engine.minDistance = 1f;
            engine.maxDistance = 14f;
            engine.volume = 0.55f;
            engine.playOnAwake = false;
            engine.loop = true;
            var engineLoop = generator.AddComponent<ProcLoop>();
            S(engineLoop, "clip", (int)ProcLoopClip.GeneratorRun);
            S(engineLoop, "playOnStart", false);
            c.Generator = generator.AddComponent<Generator>();
            S(c.Generator, "keyRing", c.KeyRing);
            S(c.Generator, "gauge", gauge);
            S(c.Generator, "engine", engine);
            S(c.Generator, "fuel", 0f);
            S(c.Generator, "perCan", 35f);
            S(c.Generator, "secondsForFullTank", 720f);
            S(c.Generator, "focusOffset", new Vector2(-0.111f, 0.148f));
            S(c.Generator, "reach", 1.3f);
            Prop(c, RaycastPropKind.Drum, 35.7f, 8.3f, 0f);
            Prop(c, RaycastPropKind.Crate, 32.4f, 11.6f, 4f);
            Paper(c, c.Records.GenManual, 32.4f, 11.62f, 0.745f, "paper_form", Sheet, -4f);
            Sign(c, "sign_generator", 31, 10, Left, 0f, 0.74f, 0.62f, 0.12f);
            TeamDecor(c, "17_electrical_panel", 36, 9, Left, 0f, 0.36f, 0.3f, 0.29f);
            Lamp(c.Powered, 34.0f, 11.3f, 0.9f, 2.2f, false);
            Lamp(c.Emergency, 32.6f, 8.5f, 0.45f, 1.4f, true, false, 2f);

            // 방재실과 발전기실 전체가 안전실이다.
            GameObject safeGo = Go("Safe Room (방재실)", c.Triggers, new Vector2(31.0f, 10.0f));
            var safeBox = safeGo.AddComponent<BoxCollider2D>();
            safeBox.isTrigger = true;
            safeBox.size = new Vector2(10f, 4f);
            var safe = safeGo.AddComponent<SafeRoom>();
            GameObject blockGo = Go("07 Block (방재실 문)", safeGo.transform, new Vector2(28.5f, 12.5f));
            var block = blockGo.AddComponent<NavMeshObstacle>();
            block.shape = NavMeshObstacleShape.Box;
            block.size = new Vector3(1f, 0.6f, 1f);
            block.carving = true;
            block.carveOnlyStationary = false;
            block.enabled = false;
            S(safe, "generator", c.Generator);
            S(safe, "stalker", c.Stalker);
            S(safe, "checkpoint", Point(c.Points, "Checkpoint Safe Room", 28.5f, 10.6f, 0f));
            S(safe, "doorBlock", block);
        }

        private static ConsoleScreen ScreenOn(Ctx2 c, GameObject owner, string part, string[] states, Vector2 glowAt, float glowBrightness)
        {
            var screen = owner.AddComponent<ConsoleScreen>();
            S(screen, "screen", owner.transform.Find(part).GetComponent<RaycastBox2D>());
            var textures = new List<Object>();
            foreach (string state in states) textures.Add(PropTex(state));
            SArray(screen, "states", textures);
            GameObject glow = Lamp(owner.transform, glowAt.x, glowAt.y, glowBrightness, 1.3f, true, false, 9f);
            glow.name = "Screen Glow";
            glow.SetActive(false);
            S(screen, "glow", glow.GetComponent<RaycastLight2D>());
            return screen;
        }

        #endregion

        #region 외래

        private static void BuildOutpatient(Ctx2 c)
        {
            Lamp(c.Powered, 37.5f, 15.5f, 0.75f, 2.0f, false);
            Lamp(c.Powered, 40.5f, 11.0f, 0.75f, 2.0f, true, true, 3f);
            Sign(c, "sign_pharmacy", 39, 12, Right, 0f, 0.75f, 0.34f, 0.12f);
            Sign(c, "sign_admin", 41, 10, Left, 0f, 0.75f, 0.5f, 0.12f);
            TeamDecor(c, "12_poster_circulation", 41, 13, Left, 0f, 0.32f, 0.3f, 0.35f);

            // 외래 로비: 봉인된 정문
            Prop(c, RaycastPropKind.Counter, 44.0f, 5.0f, 180f, "Reception");
            Paper(c, c.Records.PhoneSlips, 43.8f, 5.0f, 1.125f, "paper_memo", new Vector2(0.2f, 0.24f), 172f);
            Prop(c, RaycastPropKind.WaitingChairs, 37.6f, 2.2f, 0f);
            Prop(c, RaycastPropKind.WaitingChairs, 37.6f, 3.5f, 180f);
            Prop(c, RaycastPropKind.WaitingChairs, 41.0f, 2.2f, 0f);
            Prop(c, RaycastPropKind.Vending, 46.85f, 2.2f, 90f);
            WallDecor(c, Surf("sealed_entrance"), 41, 0, Up, 0.5f, 0.02f, 1.4f, 0.88f);
            WallDecor(c, Surf("window_gray"), 38, 0, Up, 0f, 0.25f, 0.7f, 0.55f);
            WallDecor(c, Surf("window_gray"), 45, 0, Up, 0f, 0.25f, 0.7f, 0.55f);
            Sign(c, "hydrant", 35, 4, Right, 0f, 0.25f, 0.3f, 0.42f);
            Fuel(c, 36.35f, 4.1f, 80f);
            TeamDecor(c, "09_poster_medical_guide", 38, 7, Down, 0f, 0.32f, 0.3f, 0.38f);
            Sign(c, "board_cork", 42, 7, Down, 0f, 0.35f, 0.48f, 0.32f);
            FloorDecal(c, "decal_papers", 39.5f, 4.5f, 120f, 1.6f, 1.6f);
            Lamp(c.Powered, 38.5f, 3.5f, 0.85f, 2.6f, false);
            Lamp(c.Powered, 43.5f, 3.5f, 0.85f, 2.6f, false);
            Lamp(c.Emergency, 45.8f, 6.4f, 0.35f, 1.2f, false, false);

            // 약제부
            foreach (float y in new[] { 10.0f, 11.4f, 12.8f }) Prop(c, RaycastPropKind.Shelf, 37.07f, y, -90f);
            Supply(c, Prop(c, RaycastPropKind.FileCabinet, 38.88f, 13.5f, 90f, "Blood Fridge"));
            Prop(c, RaycastPropKind.Desk, 38.2f, 9.115f, 0f, "Pharmacy Desk");
            Paper(c, c.Records.Pharmacy, 38.25f, 9.12f, DeskTop, "paper_sheet", Sheet, 4f);
            Lamp(c.Powered, 38.0f, 11.5f, 0.7f, 1.8f, false);

            // 원무과
            HideDesk(c, 43.4f, 11.885f, 180f, "Admin Desk");
            Paper(c, c.Records.Script, 43.3f, 11.88f, DeskTop, "paper_form", Sheet, 182f);
            Prop(c, RaycastPropKind.Desk, 45.6f, 11.885f, 180f, "Admin Desk 2");
            Paper(c, c.Records.FuelSlip, 45.5f, 11.88f, DeskTop, "paper_memo", new Vector2(0.18f, 0.28f), 170f);
            Prop(c, RaycastPropKind.FileCabinet, 46.882f, 10.7f, 90f);
            Sign(c, "sign_clinic", 47, 10, Left, 0f, 0.75f, 0.42f, 0.12f);
            TeamDecor(c, "14_wall_clock", 44, 12, Down, 0f, 0.62f, 0.22f, 0.22f);
            Lamp(c.Emergency, 44.5f, 9.5f, 0.5f, 1.6f, true, true, 4f);

            // 외래 진료실
            Bed(c, 51.6f, 10.6f, 90f, "Exam Bed");
            Prop(c, RaycastPropKind.Sink, 49.0f, 8.08f, 0f);
            Locker(c, 48.093f, 10.8f, -90f, true);
            Prop(c, RaycastPropKind.Curtain, 51.2f, 9.6f, 0f, "Curtain", new Vector2(2.0f, 0f));
            Lamp(c.Powered, 50.0f, 10.0f, 0.6f, 1.8f, false);

            // 영상의학과
            Prop(c, RaycastPropKind.OperatingTable, 51.5f, 3.2f, 90f, "X-ray Table");
            Prop(c, RaycastPropKind.Console, 49.5f, 5.85f, 180f, "X-ray Console");
            Prop(c, RaycastPropKind.Desk, 52.8f, 5.885f, 180f, "Reading Desk");
            Paper(c, c.Records.Xray, 52.7f, 5.88f, DeskTop, "paper_form", Sheet, 188f);
            Prop(c, RaycastPropKind.Curtain, 50.3f, 2.4f, 90f, "Lead Curtain", new Vector2(1.6f, 0f));
            Sign(c, "board_xray", 54, 3, Left, 0f, 0.3f, 0.3f, 0.4f);
            Sign(c, "board_xray", 54, 2, Left, 0f, 0.3f, 0.3f, 0.4f);
            Sign(c, "sign_radiology", 47, 4, Left, 0f, 0.75f, 0.46f, 0.12f);
            Lamp(c.Powered, 51.0f, 3.0f, 0.7f, 2.2f, false);
        }

        #endregion
    }
}
