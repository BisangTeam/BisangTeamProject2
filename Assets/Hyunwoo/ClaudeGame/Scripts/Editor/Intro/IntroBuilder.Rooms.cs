using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방마다 놓는 것. 좌표는 설계 좌표 (방 바닥 x0..x1 칸이면 연속 좌표로 x0 ~ x1+1).
    // 소품은 그 방이 실제로 쓰이던 방식대로만 둔다. 방이 작으니 소품은 벽에 붙이고, 문 앞과 지나갈 길은 비워 둔다.
    // 글자는 벽에 붙은 표지판에만 쓴다. 상자·문·모니터 면에는 글자를 넣지 않는다 (저해상도에서 깨진다).
    public static partial class IntroBuilder
    {
        // 후문 반입실 1~4 × 18~19. 처음 눈을 뜨는 작은 방. 닫힌 후문 (2,20)과 화분 하나뿐이다.
        private static void BuildStartRoom(Ctx c)
        {
            Plant(c, 4.62f, 18.35f);
            Lamp(c.Lights, 3.0f, 19.0f, 0.32f, 1.8f, false, name: "Back Room Lamp");
        }

        // 물품·린넨 창고 1~4 × 15~16. 문은 아래 (2,17) 반입실, 오른쪽 (5,16) 반입 전실. 들르지 않아도 된다.
        private static void BuildStorage(Ctx c)
        {
            foreach (float x in new[] { 1.3f, 1.79f, 2.28f })
                Prop(c, RaycastPropKind.Shelf, x, 15.1f, FaceS, "Supply Rack");
            Prop(c, RaycastPropKind.Shelf, 1.1f, 16.5f, FaceE, "Supply Rack");
            Prop(c, RaycastPropKind.BigCrate, 3.3f, 15.23f, FaceS, "Linen Pallet (린넨)", custom: T("crate_linen"));
            Paper(c, c.Records.Stock, 3.32f, 15.25f, 0.93f, "paper_clipboard", Sheet, 85f);

            // 혈액팩이 하나 남은 냉장 카트 (선택)
            Transform cooler = Cart(c, 4.55f, 15.42f, FaceW, "Cold Cart (냉장 카트)", false);
            Box(cooler, "Box_Cooler", 0f, 0.05f, 0.5f, 0.6f, 0.25f, 0.45f, PaperC, T("cooler_front"), T("cooler_side"), T("cooler_side"), T("cooler_top"));
            BloodPack(c, 4.53f, 15.44f, 0.71f, 12f);
            Prop(c, RaycastPropKind.Pipe, 4.9f, 15.1f, 0f, "Exposed Pipe");

            Lamp(c.Lights, 3.0f, 16.1f, 0.45f, 2.4f, false, speed: 3f, name: "Linen Storage Lamp");
        }

        // 반입 전실 6~9 × 15~19. 왼쪽 문 둘 (5,16) 창고·(5,19) 반입실, 위쪽 (8,14) 무거운 문.
        private static void BuildAnte(Ctx c)
        {
            // 검수대: 반입 확인서와 켜진 채 버려진 심전도 모니터
            Prop(c, RaycastPropKind.Desk, 9.85f, 17.3f, FaceW, "Inspection Table (검수대)");
            Paper(c, c.Records.Intake, 9.9f, 17.55f, DeskTop, "paper_form", Sheet, 76f);

            // 삑삑 소리는 여기서만 난다. 아주 작게, 가까이 가야 들린다.
            Transform monitor = Group(c, "Patient Monitor (삑삑)", 9.86f, 17.12f, FaceW);
            Texture2D dark = PropTex("metal_dark");
            Box(monitor, "Box_Monitor", 0f, 0f, 0.36f, 0.22f, DeskTop, 0.3f, DarkC, T("monitor_ecg"), dark, dark, dark);
            GameObject beep = Go("Beep", monitor, P(9.86f, 17.12f));
            var source = beep.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.4f;
            source.maxDistance = 2.4f;
            source.dopplerLevel = 0f;
            source.volume = 0.14f;
            S(beep.AddComponent<ProcLoop>(), "clip", (int)ProcLoopClip.MonitorBeep);
            Lamp(c.Lights, 9.6f, 17.12f, 0.18f, 0.7f, false, false, name: "Monitor Screen Glow");

            Prop(c, RaycastPropKind.Sink, 8.6f, 19.89f, FaceN, "Hand Sink");
            FloorDecal(c, T("mat_disinfect"), 7.2f, 17.6f, 0f, 1.2f, 0.8f);
            Cart(c, 7.4f, 19.3f, 70f, "Hand Cart (운반 카트)", true);
            CrateBox(c, 9.55f, 15.25f, FaceS, "Pallet Crate (반입분)", true);
            CrateBox(c, 9.6f, 19.62f, 196f, "Cartons", false);

            Decor(c, T("sign_storage"), 5, 15, 'E', 0f, 0.72f, 0.5f, 0.12f);
            Decor(c, T("sign_bay"), 5, 18, 'E', 0f, 0.72f, 0.5f, 0.12f);
            Decor(c, T("sign_fire_door"), 7, 14, 'S', 0f, 0.62f, 0.46f, 0.2f);
            Decor(c, TeamWall("16_emergency_light"), 9, 14, 'S', 0.3f, 0.86f, 0.2f, 0.09f);
            Decor(c, T("notice_ante"), 7, 20, 'N', 0f, 0.34f, 0.3f, 0.4f);

            Lamp(c.Lights, 8.0f, 17.0f, 0.5f, 2.6f, false);
            Lamp(c.Lights, 8.5f, 15.4f, 0.3f, 1.6f, false, false, name: "Emergency Light (무거운 문)");

            Cue(c, "Cue · 반입 전실", 6.15f, 17.0f, 0.3f, 4.0f, c.Director.OnEnterStorage);
            Cue(c, "Cue · 무거운 문 앞", 8.5f, 15.35f, 2.4f, 0.7f, c.Director.OnNearHeavyDoor);
        }

        // 탈의·세면실 1~4 × 12~13. 문은 위쪽 (2,11).
        private static void BuildLockerRoom(Ctx c)
        {
            foreach (float x in new[] { 1.2f, 1.42f, 1.64f, 1.86f, 2.08f, 3.3f, 3.52f, 3.74f })
                Locker(c, x, 13.87f, FaceN, Mathf.Approximately(x, 1.64f) || Mathf.Approximately(x, 3.52f), "Staff Locker");
            Prop(c, RaycastPropKind.Bench, 4.2f, 12.22f, FaceS, "Locker Bench");
            BloodPack(c, 3.95f, 12.22f, 0.48f, 70f);
            Paper(c, c.Records.Note, 4.25f, 12.24f, 0.48f, "paper_memo", Sheet, 160f);
            Paper(c, c.Records.Cleaning, 4.5f, 12.2f, 0.48f, "paper_clipboard", Sheet, 20f);
            // 물 떨어지는 소리가 나는 자리: 잠기지 않는 세면대
            Prop(c, RaycastPropKind.Sink, 4.89f, 13.3f, FaceW, "Wash Basin");
            FloorDecal(c, T("puddle"), 4.6f, 13.5f, 15f, 0.7f, 0.55f);
            // 환기구 소리가 나는 자리
            Decor(c, SeonhoArt("vent"), 0, 12, 'E', 0.3f, 0.87f, 0.28f, 0.12f, name: "Vent (탈의실 환기구)");
            Lamp(c.Lights, 3.0f, 13.0f, 0.45f, 2.4f, false);
        }

        // 직원 전실: 가로 띠 1~5 × 10 + 오른쪽 6~9 × 10~13. 무거운 문 너머, 직원 구역의 갈림목.
        private static void BuildStaffHall(Ctx c)
        {
            Decor(c, T("sign_staff"), 10, 12, 'W', 0f, 0.68f, 0.5f, 0.12f);
            Decor(c, T("sign_hall_right"), 10, 11, 'W', 0.15f, 0.72f, 0.5f, 0.13f);
            Decor(c, T("sign_office"), 9, 9, 'S', 0f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_rest"), 1, 9, 'S', 0f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_locker"), 3, 11, 'N', 0.2f, 0.7f, 0.44f, 0.12f);
            Decor(c, SeonhoArt("hydrant"), 5, 12, 'E', 0f, 0.22f, 0.3f, 0.44f);
            // 낮은 높이의 긁힌 자국. 누가 덮어 칠한 흔적 위로 다시 났다.
            Decor(c, TeamWall("26_decal_scratches"), 5, 13, 'E', 0f, 0.06f, 0.38f, 0.24f);
            Decor(c, Decor2("board_cork"), 7, 9, 'S', 0f, 0.36f, 0.46f, 0.34f);
            Prop(c, RaycastPropKind.Bench, 9.88f, 12.6f, FaceW, "Bench");

            Lamp(c.Lights, 8.0f, 11.8f, 0.45f, 2.6f, false);
            Lamp(c.Lights, 3.0f, 10.5f, 0.4f, 2.2f, false);
        }

        // 직원 휴게실 1~4 × 6~8. 문은 아래 (2,9), 오른쪽 (5,7) 사무실.
        private static void BuildRestRoom(Ctx c)
        {
            Prop(c, RaycastPropKind.Desk, 2.9f, 7.4f, FaceS, "Break Table");
            Paper(c, c.Records.RestMemo, 3.1f, 7.45f, DeskTop, "paper_memo", Sheet, 205f);
            Chair(c, 2.6f, 7.88f, FaceN);
            Chair(c, 3.3f, 6.95f, FaceS);
            Vending(c, 1.4f, 6.2f, FaceS);
            Prop(c, RaycastPropKind.Bench, 1.1f, 8.1f, FaceE, "Wall Bench");
            Decor(c, SeonhoArt("clock"), 3, 5, 'S', 0f, 0.75f, 0.16f, 0.16f);
            Decor(c, TeamWall("12_poster_circulation"), 4, 5, 'S', 0f, 0.34f, 0.34f, 0.44f);
            Lamp(c.Lights, 3.0f, 7.5f, 0.45f, 2.4f, false);
        }

        // 직원 사무실 6~9 × 6~8. 문은 아래 (8,9), 왼쪽 (5,7) 휴게실.
        private static void BuildOffice(Ctx c)
        {
            Prop(c, RaycastPropKind.Desk, 7.4f, 6.16f, FaceS, "Office Desk");
            Paper(c, c.Records.LeaveSchedule, 7.1f, 6.2f, DeskTop, "paper_sheet", Sheet, 172f);
            Paper(c, c.Records.VentRequest, 7.72f, 6.22f, DeskTop, "paper_form", Sheet, 188f);
            Chair(c, 7.45f, 6.62f, FaceN);
            Prop(c, RaycastPropKind.Desk, 9.83f, 7.9f, FaceW, "Office Desk 2");
            Chair(c, 9.36f, 7.95f, FaceE);
            Paper(c, c.Records.Handover, 9.78f, 7.8f, DeskTop, "paper_memo", Sheet, 98f);
            foreach (float x in new[] { 9.06f, 9.3f, 9.54f })
                Prop(c, RaycastPropKind.FileCabinet, x, 6.16f, FaceS, "File Cabinet");
            DecorFit(c, T("board_shift"), 7, 5, 'S', 0f, 0.38f, 0.44f, "Shift Whiteboard (교대 시간)");
            Decor(c, Decor2("board_calendar"), 5, 8, 'E', 0f, 0.42f, 0.3f, 0.36f);
            Decor(c, SeonhoArt("clock"), 10, 7, 'W', 0f, 0.74f, 0.16f, 0.16f);
            Lamp(c.Lights, 8.0f, 7.6f, 0.5f, 2.4f, false);
        }

        // 메인 홀 앞 출입 전실 11~15 × 6~10 + 관리실 앞 통로 11 × 11~17.
        // 위쪽 (14,5)이 메인 홀로 들어가는 472번 문. CCTV(CAM 04)는 왼쪽 위 벽에서 문과 표시등을 내려다본다.
        private static void BuildEntry(Ctx c)
        {
            // 472번 문(동쪽 벽 16,9) 옆 전자 잠금 장치와 표시등, 문 번호판, 출입 통제 안내
            c.LampLocked = Decor(c, T("lock_red"), 16, 10, 'W', -0.28f, 0.42f, 0.13f, 0.2f, name: "Hall Door Lock (잠김)");
            c.LampOpen = Decor(c, T("lock_green"), 16, 10, 'W', -0.28f, 0.42f, 0.13f, 0.2f, name: "Hall Door Lock (해제)");
            c.LampOpen.SetActive(false);
            Decor(c, T("sign_h1"), 16, 8, 'W', 0f, 0.8f, 0.5f, 0.12f, name: "Door Plate 472");
            Decor(c, T("notice_h1"), 16, 7, 'W', 0f, 0.36f, 0.3f, 0.4f);
            Decor(c, T("sign_control"), 12, 11, 'N', 0f, 0.7f, 0.48f, 0.12f);
            c.HallDoorPoint = Point(c.Points, "Hall Door 472", 16.5f, 9.5f);
            c.HallBeyond = Point(c.Points, "Behind Hall Door", 18.6f, 9.5f);

            // 벽 위쪽 환기구. 사건 뒤에는 덮개가 떨어져 있다.
            GameObject vent = Decor(c, SeonhoArt("vent"), 11, 5, 'S', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (닫힘)");
            GameObject ventOpen = Decor(c, T("vent_open"), 11, 5, 'S', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (뜯김)");
            GameObject cover = FloorDecal(c, SeonhoArt("vent"), 11.9f, 6.9f, 28f, 0.62f, 0.38f);
            c.VentPoint = Point(c.Points, "Vent", 11.5f, 6.2f);

            // 왼쪽 벽의 카메라 (CAM 04)
            GameObject cam = Decor(c, T("cctv_cam"), 10, 8, 'E', 0f, 0.76f, 0.26f, 0.18f, name: "CCTV CAM 04");
            GameObject camBroken = Decor(c, T("cctv_broken"), 10, 8, 'E', 0f, 0.7f, 0.26f, 0.26f, name: "CCTV CAM 04 (뜯김)");
            GameObject scratches = Decor(c, TeamWall("26_decal_scratches"), 10, 9, 'E', 0f, 0.46f, 0.42f, 0.3f, name: "Scratches (사건 뒤)");
            GameObject debris = FloorDecal(c, T("debris"), 11.7f, 8.9f, 40f, 0.9f, 0.8f);
            c.CameraPoint = Point(c.Points, "CCTV CAM 04", 11.3f, 8.6f);
            StoryCue under = Cue(c, "Cue · 뜯긴 카메라 아래 (사건 뒤)", 11.8f, 9.0f, 1.4f, 1.6f, c.Director.OnBrokenCamera);

            // 카메라 아래 비품함과 가운데 천장등. 사건 뒤에는 비품함이 쓰러지고 등이 깨져 지직거린다.
            GameObject cabinet = SupplyCabinet(c, 11.12f, 9.42f, FaceE, true, "Supply Cabinet (서 있음)").gameObject;
            GameObject cabinetFallen = SupplyCabinet(c, 11.55f, 9.6f, FaceE + 80f, false, "Supply Cabinet (쓰러짐)").gameObject;
            GameObject lamp = Lamp(c.Lights, 13.2f, 8.3f, 0.5f, 2.4f, false, name: "Entry Lamp");
            GameObject lampBroken = Lamp(c.Lights, 13.2f, 8.3f, 0.45f, 2.2f, true, false, 11f, "Entry Lamp (깨짐)");
            CeilingFixture(lampBroken, true);
            GameObject glass = FloorDecal(c, T("glass"), 13.2f, 8.5f, 20f, 0.8f, 0.64f);

            c.CameraIntact.AddRange(new[] { vent, cam, cabinet, lamp });
            c.CameraBroken.AddRange(new[] { ventOpen, cover, camBroken, scratches, debris, under.gameObject, cabinetFallen, lampBroken, glass });
            foreach (GameObject go in c.CameraBroken) go.SetActive(false);

            Plant(c, 15.6f, 6.4f);
            Prop(c, RaycastPropKind.Bench, 15.88f, 7.55f, FaceW, "Entry Bench");
            Paper(c, c.Records.EntryNotice, 15.9f, 7.75f, 0.48f, "paper_form", Sheet, 96f);
            // 카메라 아래 비상등. 사건 뒤에도 켜져 있어 쓰러진 비품함이 보인다.
            Lamp(c.Lights, 11.9f, 9.3f, 0.4f, 1.7f, false, false, name: "Emergency Light (카메라 아래)");

            Lamp(c.Lights, 14.3f, 6.7f, 0.4f, 2.2f, false);
            Lamp(c.Lights, 11.5f, 14.0f, 0.38f, 2.2f, true, speed: 4f, name: "Corridor Lamp");

            Cue(c, "Cue · 472번 문 앞", 15.35f, 9.5f, 1.1f, 1.8f, c.Director.OnHallDoorSeen);
            Cue(c, "Cue · 관리실 기계음", 11.5f, 11.4f, 0.9f, 0.4f, c.Director.OnHearMachines);
        }

        // 관리실 13~15 × 15~17. 문은 왼쪽 (12,16). 오른쪽 벽에 CCTV 책상, CAM 04 모니터 바로 옆에 출입 통제반 숫자판.
        private static void BuildControlRoom(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");
            Transform desk = Group(c, "CCTV Desk (관리실 모니터)", 15.82f, 16.6f, FaceW);
            Box(desk, "Box_Top", 0f, 0f, 2.2f, 0.7f, 0.72f, 0.04f, TileC, PropTex("desk_edge"), PropTex("desk_edge"), PropTex("desk_edge"), PropTex("desk_top"));
            Box(desk, "Box_Under", 0f, -0.05f, 2.1f, 0.6f, 0f, 0.72f, MetalC, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_side"));
            Box(desk, "Box_Keys", 0f, 0.18f, 0.5f, 0.16f, 0.76f, 0.03f, DarkC, dark, dark, dark, PropTex("keyboard"));
            c.HallMonitor = Box(desk, "Monitor CAM 04 (메인 홀 출입문)", 0f, -0.12f, 0.66f, 0.36f, 0.8f, 0.5f, DarkC, T("feed_h1_0"), dark, dark, dark);
            Box(desk, "Monitor CAM 01 (반입실)", -0.72f, -0.14f, 0.56f, 0.32f, 0.8f, 0.42f, DarkC, T("feed_cam01"), dark, dark, dark);
            Box(desk, "Monitor CAM 02 (창고)", 0.72f, -0.14f, 0.56f, 0.32f, 0.8f, 0.42f, DarkC, T("feed_cam02"), dark, dark, dark);
            Box(desk, "Monitor CAM 03", -0.36f, -0.2f, 0.5f, 0.3f, 1.34f, 0.38f, DarkC, T("feed_cam03"), dark, dark, dark);
            Box(desk, "Monitor CAM 05", 0.36f, -0.2f, 0.5f, 0.3f, 1.34f, 0.38f, DarkC, T("feed_cam05"), dark, dark, dark);
            Solid(desk, 2.2f, 0.7f);
            Chair(c, 15.25f, 15.4f, -60f);
            Paper(c, c.Records.ControlLog, 15.76f, 16.95f, 0.765f, "paper_folder", Sheet, 80f);
            Paper(c, c.Records.DoorLedger, 15.8f, 16.14f, 0.765f, "paper_clipboard", Sheet, 96f);

            // 출입 통제반 숫자판: CAM 04 모니터 바로 왼쪽(북쪽) 책상 위. 번호를 넣고 고개만 조금 돌리면 CAM 04가 보인다.
            RaycastBox2D face = Box(desk, "Access Pad (출입 통제반 숫자판)", 0.5f, 0.12f, 0.24f, 0.12f, 0.76f, 0.3f, DarkC, T("access_locked"), dark, dark, dark);
            GameObject padGlow = Lamp(c.Lights, 15.6f, 16.36f, 0.22f, 0.7f, false, false, name: "Access Pad Glow");
            padGlow.SetActive(false);
            var screen = desk.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", face);
            SArray(screen, "states", new List<Object> { T("access_locked"), T("access_open") });
            S(screen, "glow", padGlow.GetComponent<RaycastLight2D>());

            GameObject padGo = Go("Use · 출입 통제반 숫자판", c.Triggers, P(15.45f, 16.36f));
            c.Pad = padGo.AddComponent<NumberPadSpot>();
            S(c.Pad, "prompt", "출입 통제반 번호 입력");
            S(c.Pad, "reach", 1.0f);
            S(c.Pad, "code", HallDoorCode);
            S(c.Pad, "title", "잠금을 풀 문의 번호");
            S(c.Pad, "solvedFlag", "hall_unlocked");
            OnUse(c.Pad, "onSolved", c.Director.OnRemoteUnlock);
            OnUseInt(c.Pad, "onSolved", screen.Show, 1);

            DecorFit(c, T("board_plan"), 14, 14, 'S', 0f, 0.28f, 0.58f, "Floor Plan Board (안내도)");
            Decor(c, T("sign_control_inside"), 15, 14, 'S', 0f, 0.74f, 0.44f, 0.12f);
            Decor(c, SeonhoArt("clock"), 12, 15, 'E', 0f, 0.76f, 0.16f, 0.16f);
            Prop(c, RaycastPropKind.Breaker, 14.5f, 17.95f, FaceN, "Door Relay Box", custom: T("relay_box"));
            Prop(c, RaycastPropKind.FileCabinet, 13.25f, 17.84f, FaceN, "Key Cabinet");
            Prop(c, RaycastPropKind.FileCabinet, 13.73f, 17.84f, FaceN, "Log Cabinet");

            // 관리실 문은 안에서 잠겨 있다. 통로 벽 아래 환기구로 기어 들어와(환풍구 튜토리얼) 문 안쪽 걸쇠를 푼다.
            UseSpot latch = Use(c, "관리실 문 걸쇠 (안쪽)", 13.3f, 16.5f, "손으로 문 걸쇠 풀기", null, 0.9f, doneFlag: "control_door_unlatched", noise: 1f);
            NeedsHand(c, latch);
            S(latch, "opensDoor", true);
            if (c.Gates.TryGetValue(DoorControl, out StoryGate controlDoor)) OnUseBool(latch, "onUsed", controlDoor.Unlock, true);
            else Report.AppendLine("관리실 문(" + DoorControl + ")을 못 찾아 안쪽 걸쇠를 잇지 못했다.");

            Lamp(c.Lights, 14.3f, 16.2f, 0.5f, 2.4f, false);
            Lamp(c.Lights, 15.45f, 16.6f, 0.6f, 1.5f, false, false, name: "Monitor Light");
            c.MonitorGlow = Lamp(c.Lights, 15.5f, 16.6f, 0.5f, 1.4f, false, false, name: "Monitor Glow (사건 때)");
            c.MonitorGlow.SetActive(false);
        }
    }
}
