using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방마다 놓는 것. 좌표는 설계 좌표 (방 바닥 x0..x1 칸이면 연속 좌표로 x0 ~ x1+1).
    // 소품은 그 방이 실제로 쓰이던 방식대로만 둔다. 더럽히거나 부수는 건 괴물 흔적 몇 군데로 그친다.
    // 방이 좁아서 소품은 벽에 붙이고, 지나다닐 폭(플레이어 지름 0.4)을 남겨 둔다.
    public static partial class IntroBuilder
    {
        // 2~6 × 2~5. 북쪽 (4,1) 외부 반입구, 동쪽 (7,4) 전실, 남쪽 (4,6) 보조 창고
        private static void BuildBay(Ctx c)
        {
            // 작은 책상과 임무 문서: 깨어나 처음 보이는 쪽(동쪽 벽)
            Prop(c, RaycastPropKind.Desk, 6.83f, 2.9f, FaceW, "Bay Desk (작은 책상)");
            Chair(c, 6.32f, 3.0f, FaceE);
            Paper(c, c.Records.Mission, 6.74f, 2.8f, DeskTop, "paper_sheet", Sheet, 100f);

            // 서쪽 벽: 철제 선반과 내려 둔 상자들
            Prop(c, RaycastPropKind.Shelf, 2.11f, 3.9f, FaceE, "Steel Shelf");
            Prop(c, RaycastPropKind.Shelf, 2.11f, 4.39f, FaceE, "Steel Shelf");
            Prop(c, RaycastPropKind.BigCrate, 2.4f, 5.4f, FaceN, "Pallet Crate", custom: PropTex("crate_transport"));
            Prop(c, RaycastPropKind.Crate, 3.15f, 5.7f, 12f, "Crate");
            Prop(c, RaycastPropKind.BigCrate, 5.75f, 2.26f, FaceS, "Pallet Crate (반입분)");
            Prop(c, RaycastPropKind.Crate, 6.32f, 2.2f, 196f, "Crate");

            // 바닥 한가운데 세워 둔 운반 카트
            Cart(c, 4.3f, 4.4f, 72f, "Hand Cart (운반 카트)", true);

            // 작업자 사물함: 하나는 들어가 볼 수 있다
            Locker(c, 5.55f, 5.87f, FaceN, true, "Worker Locker");
            Locker(c, 5.81f, 5.87f, FaceN, false, "Worker Locker");

            FloorDecal(c, PropTex("decal_papers"), 5.6f, 3.5f, 20f, 0.9f, 0.7f);
            Decor(c, T("notice_intake"), 6, 1, 'S', 0.05f, 0.36f, 0.34f, 0.44f);
            Decor(c, T("sign_bay"), 3, 1, 'S', 0f, 0.74f, 0.56f, 0.13f);
            Decor(c, TeamWall("16_emergency_light"), 5, 1, 'S', -0.3f, 0.83f, 0.2f, 0.09f);
            Decor(c, TeamWall("27_decal_mold_water_damage"), 1, 5, 'E', 0f, 0.55f, 0.5f, 0.42f);
            Decor(c, T("sign_ante"), 7, 3, 'W', 0f, 0.72f, 0.44f, 0.12f);
            Decor(c, T("sign_aux"), 5, 6, 'N', -0.2f, 0.72f, 0.4f, 0.12f);

            Lamp(c.Lights, 4.3f, 3.6f, 0.5f, 3f, true, speed: 2.5f);
            Lamp(c.Lights, 6.3f, 2.9f, 0.5f, 2f, false, false, name: "Desk Lamp");
            Lamp(c.Lights, 4.5f, 2.3f, 0.3f, 1.8f, false, false, name: "Emergency Light");
        }

        // 8~9 × 3~4. 검수대와 손 씻는 곳. 물류가 창고로 넘어가는 자리
        private static void BuildAnte(Ctx c)
        {
            Prop(c, RaycastPropKind.Desk, 8.85f, 3.16f, FaceS, "Inspection Table (검수대)");
            Paper(c, c.Records.Intake, 8.95f, 3.18f, DeskTop, "paper_form", Sheet, 76f);
            Prop(c, RaycastPropKind.Sink, 9.55f, 4.89f, FaceN, "Hand Sink", custom: T("broken_window"));
            FloorDecal(c, T("mat_disinfect"), 8.7f, 4.4f, 90f, 1.2f, 0.8f);
            Decor(c, T("notice_ante"), 8, 5, 'N', 0f, 0.34f, 0.3f, 0.4f);
            Decor(c, T("sign_storage"), 10, 4, 'W', 0f, 0.72f, 0.5f, 0.12f);
            Decor(c, T("sign_bay"), 7, 3, 'E', 0f, 0.72f, 0.56f, 0.13f);
            Lamp(c.Lights, 8.9f, 4.0f, 0.45f, 2f, false);
        }

        // 11~15 × 2~6. 선반 두 줄이 엇갈려 지그재그 통로를 만든다. 남쪽 (13,7)이 방화문
        private static void BuildStorage(Ctx c)
        {
            // 북쪽 벽 선반
            foreach (float x in new[] { 11.3f, 11.79f, 13.7f, 14.19f })
                Prop(c, RaycastPropKind.Shelf, x, 2.1f, FaceS, "Wall Rack");
            Prop(c, RaycastPropKind.BigCrate, 12.75f, 2.24f, FaceS, "Pallet (거즈)", custom: PropTex("crate_transport"));
            Cart(c, 15.3f, 2.62f, 90f, "Stock Cart", true);

            // 첫째 줄 (서쪽 벽에 붙고 동쪽 끝이 트였다)
            foreach (float x in new[] { 11.25f, 11.74f, 12.23f, 12.72f, 14.33f })
                Prop(c, RaycastPropKind.Shelf, x, 4.15f, FaceN, "Rack Row 1");
            Prop(c, RaycastPropKind.BigCrate, 13.55f, 4.15f, FaceN, "Rack Row 1 Pallet");

            // 둘째 줄 (동쪽 벽에 붙고 서쪽 끝이 트였다)
            Prop(c, RaycastPropKind.BigCrate, 12.7f, 5.75f, FaceS, "Rack Row 2 Pallet", custom: T("crate_linen"));
            foreach (float x in new[] { 13.24f, 13.73f, 14.22f, 14.71f, 15.2f, 15.69f })
                Prop(c, RaycastPropKind.Shelf, x, 5.75f, FaceS, "Rack Row 2");

            // 들어서자마자 발에 걸리는 상자 하나, 링거대
            Prop(c, RaycastPropKind.Crate, 12.9f, 3.15f, -14f, "Crate");
            Prop(c, RaycastPropKind.IVStand, 15.6f, 3.6f, 0f, "IV Stand");

            // 아래 통로 동쪽 끝: 혈액팩을 넣어 둔 냉장 카트 (선택)
            Transform cooler = Cart(c, 15.45f, 6.5f, FaceW, "Cold Cart (냉장 카트)", false);
            Box(cooler, "Box_Cooler", 0f, 0.05f, 0.5f, 0.6f, 0.25f, 0.45f, PaperC, T("cooler_front"), T("cooler_side"), T("cooler_side"), T("cooler_top"));
            BloodPack(c, 15.42f, 6.43f, 0.71f, 12f, "혈액팩을 챙겼다. 냉장 카트에 하나 남아 있던 것이다.");

            // 노출 배관 기둥
            Prop(c, RaycastPropKind.Pipe, 11.12f, 6.88f, 0f, "Exposed Pipe");
            Prop(c, RaycastPropKind.Pipe, 15.88f, 2.12f, 0f, "Exposed Pipe");

            Decor(c, T("sign_fire_door"), 12, 7, 'N', 0.05f, 0.52f, 0.46f, 0.2f);
            Decor(c, TeamWall("16_emergency_light"), 14, 7, 'N', -0.3f, 0.86f, 0.2f, 0.09f);
            Decor(c, T("sign_storage"), 10, 4, 'E', 0f, 0.72f, 0.5f, 0.12f);

            Lamp(c.Lights, 12.5f, 3.2f, 0.5f, 2.6f, true, speed: 3f);
            Lamp(c.Lights, 14.6f, 5.0f, 0.45f, 2.6f, false);
            Lamp(c.Lights, 13.5f, 6.6f, 0.36f, 1.8f, false, false, name: "Emergency Light (방화문)");

            Cue(c, "Cue · 창고에 들어섬", 11.3f, 3.5f, 0.4f, 0.9f, c.Director.OnEnterStorage);
            Cue(c, "Cue · 방화문 앞", 13.2f, 6.45f, 3.0f, 0.9f, c.Director.OnNearHeavyDoor);
            Cue(c, "Cue · 선반 뒤 삐걱", 11.7f, 5.0f, 1.4f, 0.3f, null, CueSound.Creak, new Vector2(15.5f, 4.8f), 0.45f);
        }

        // 3~5 × 7~9. 반입실에서만 들어가는 남는 장비 보관
        private static void BuildAux(Ctx c)
        {
            Prop(c, RaycastPropKind.Wheelchair, 3.45f, 7.75f, 160f, "Wheelchair");
            Prop(c, RaycastPropKind.IVStand, 3.4f, 9.6f, 0f, "IV Stand");
            Prop(c, RaycastPropKind.Stretcher, 5.78f, 8.6f, 0f, "Stretcher");
            Prop(c, RaycastPropKind.FileCabinet, 3.16f, 8.75f, FaceE, "Supply Cabinet");
            Paper(c, c.Records.Stock, 3.2f, 8.73f, 1.33f, "paper_clipboard", Sheet, 85f);
            Prop(c, RaycastPropKind.Shelf, 4.5f, 9.9f, FaceN, "Shelf");
            Lamp(c.Lights, 4.5f, 8.4f, 0.34f, 2f, true, speed: 5f);
        }

        // 직원 통로: 세로 13 × 8~12, 가로 7~13 × 12. 한 칸 폭
        private static void BuildStaffCorridor(Ctx c)
        {
            Decor(c, T("sign_staff"), 12, 8, 'E', 0.1f, 0.68f, 0.5f, 0.12f);
            Decor(c, Decor2("hydrant"), 14, 8, 'W', 0f, 0.22f, 0.34f, 0.44f);
            // 낮은 높이의 긁힌 자국. 누가 덮어 칠한 흔적 위로 다시 났다.
            Decor(c, TeamWall("26_decal_scratches"), 12, 10, 'E', 0.1f, 0.06f, 0.38f, 0.24f);
            Decor(c, T("sign_locker"), 14, 10, 'W', -0.2f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_janitor"), 14, 11, 'W', 0.1f, 0.7f, 0.4f, 0.12f);
            Decor(c, T("sign_hall_right"), 13, 13, 'N', 0f, 0.72f, 0.5f, 0.13f);
            Decor(c, T("sign_office"), 11, 11, 'S', -0.1f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_control"), 7, 11, 'S', 0f, 0.7f, 0.48f, 0.12f);
            Decor(c, T("sign_hall_right"), 9, 13, 'N', 0f, 0.72f, 0.5f, 0.13f);
            Decor(c, Decor2("board_cork"), 12, 11, 'S', 0f, 0.36f, 0.46f, 0.34f);

            Lamp(c.Lights, 13.5f, 9.6f, 0.45f, 2.4f, false);
            Lamp(c.Lights, 13.5f, 12.5f, 0.4f, 2.2f, true, speed: 6f);
            Lamp(c.Lights, 9.8f, 12.5f, 0.4f, 2.2f, false);

            Cue(c, "Cue · 관리실 기계음", 9.6f, 12.5f, 0.4f, 0.9f, c.Director.OnHearMachines);
        }

        // 9~11 × 8~10. 문은 남쪽 (10,11)
        private static void BuildOffice(Ctx c)
        {
            HideDesk(c, 10.0f, 8.16f, FaceS, "Office Desk");
            Chair(c, 10.05f, 8.62f, FaceN);
            Prop(c, RaycastPropKind.Desk, 11.83f, 9.55f, FaceW, "Office Desk 2");
            Chair(c, 11.36f, 9.6f, FaceE);
            Paper(c, c.Records.Handover, 11.78f, 9.45f, DeskTop, "paper_memo", Sheet, 98f);
            foreach (float y in new[] { 9.5f, 9.74f, 9.98f })
                Prop(c, RaycastPropKind.FileCabinet, 9.16f, y, FaceE, "File Cabinet");
            Decor(c, Decor2("board_whiteboard"), 10, 7, 'S', 0f, 0.38f, 0.7f, 0.42f);
            Decor(c, TeamWall("14_wall_clock"), 12, 8, 'W', 0f, 0.74f, 0.16f, 0.16f);
            Decor(c, Decor2("board_calendar"), 8, 9, 'E', 0f, 0.42f, 0.3f, 0.36f);
            Lamp(c.Lights, 10.5f, 9.4f, 0.5f, 2.4f, false);
        }

        // 15~18 × 8~10. 문은 서쪽 (14,9)
        private static void BuildLockerRoom(Ctx c)
        {
            foreach (float x in new[] { 15.2f, 15.42f, 15.64f, 15.86f, 16.9f, 17.12f, 17.34f, 17.56f, 18.6f })
                Locker(c, x, 8.13f, FaceS, Mathf.Approximately(x, 17.12f), "Staff Locker");
            foreach (float y in new[] { 9.2f, 9.42f, 9.64f, 9.86f })
                Locker(c, 18.87f, y, FaceW, Mathf.Approximately(y, 9.42f), "Staff Locker");
            Prop(c, RaycastPropKind.Bench, 16.9f, 9.75f, FaceN, "Locker Bench");
            BloodPack(c, 16.7f, 9.75f, 0.48f, 70f, "벤치 위에 놓인 혈액팩을 챙겼다.");
            Paper(c, c.Records.Note, 17.12f, 9.77f, 0.48f, "paper_memo", Sheet, 160f);
            Prop(c, RaycastPropKind.Sink, 18.3f, 10.89f, FaceN, "Wash Basin", custom: T("broken_window"));
            Cart(c, 15.6f, 10.55f, 80f, "Laundry Cart", false);
            Lamp(c.Lights, 17.0f, 9.1f, 0.45f, 2.6f, false);
        }

        // 15~16 × 12~14. 문은 서쪽 (14,12)
        private static void BuildJanitor(Ctx c)
        {
            Prop(c, RaycastPropKind.Sink, 16.89f, 13.3f, FaceW, "Mop Sink", custom: T("broken_window"));
            Prop(c, RaycastPropKind.Shelf, 15.5f, 14.9f, FaceN, "Supply Shelf");
            Prop(c, RaycastPropKind.Drum, 16.6f, 14.6f, 0f, "Mop Bucket");
            Prop(c, RaycastPropKind.Crate, 15.35f, 13.9f, 6f, "Paint Crate");
            Paper(c, c.Records.Cleaning, 15.37f, 13.88f, 0.75f, "paper_clipboard", Sheet, 20f);
            Lamp(c.Lights, 15.9f, 13.0f, 0.32f, 1.8f, true, speed: 7f);
        }

        // 2~5 × 11~14. 문은 동쪽 (6,12). 서쪽 벽에 CCTV 책상, 그 옆에 원격 출입 통제반
        private static void BuildControlRoom(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");
            Transform desk = Group(c, "CCTV Desk (관리실 모니터)", 2.18f, 12.9f, FaceE);
            Box(desk, "Box_Top", 0f, 0f, 2.2f, 0.7f, 0.72f, 0.04f, TileC, PropTex("desk_edge"), PropTex("desk_edge"), PropTex("desk_edge"), PropTex("desk_top"));
            Box(desk, "Box_Under", 0f, -0.05f, 2.1f, 0.6f, 0f, 0.72f, MetalC, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_side"));
            Box(desk, "Box_Keys", 0f, 0.18f, 0.5f, 0.16f, 0.76f, 0.03f, DarkC, dark, dark, dark, PropTex("keyboard"));
            c.HallMonitor = Box(desk, "Monitor CAM 04 (중앙홀 출입구)", 0f, -0.12f, 0.66f, 0.36f, 0.8f, 0.5f, DarkC, T("feed_h1_0"), dark, dark, dark);
            Box(desk, "Monitor CAM 01 (반입실)", -0.72f, -0.14f, 0.56f, 0.32f, 0.8f, 0.42f, DarkC, T("feed_cam01"), dark, dark, dark);
            Box(desk, "Monitor CAM 02 (창고)", 0.72f, -0.14f, 0.56f, 0.32f, 0.8f, 0.42f, DarkC, T("feed_cam02"), dark, dark, dark);
            Box(desk, "Monitor CAM 03", -0.36f, -0.2f, 0.5f, 0.3f, 1.34f, 0.38f, DarkC, T("feed_cam03"), dark, dark, dark);
            Box(desk, "Monitor CAM 05", 0.36f, -0.2f, 0.5f, 0.3f, 1.34f, 0.38f, DarkC, T("feed_cam05"), dark, dark, dark);
            Solid(desk, 2.2f, 0.7f);
            c.MonitorFocus = Point(c.Points, "Monitor Focus (CAM 04)", 2.18f + 0.06f / Mpu, 12.9f);
            c.MonitorStand = Point(c.Points, "Monitor Stand", 2.78f, 12.9f, FaceE);
            // 의자는 책상 북쪽 끝으로 밀어 둔다. 모니터 앞은 비워 둔다.
            Chair(c, 2.95f, 11.75f, 125f);
            Paper(c, c.Records.ControlLog, 2.27f, 12.5f, 0.765f, "paper_folder", Sheet, 80f);

            // 원격 출입 통제반: 책상 남쪽 끝에 붙은 세움형 장치
            Transform unit = Group(c, "Remote Access Panel (원격 출입 통제반)", 2.24f, 13.95f, FaceE);
            Box(unit, "Box_Cabinet", 0f, -0.04f, 0.62f, 0.42f, 0f, 0.86f, MetalC, PropTex("console_base"), PropTex("console_side"), PropTex("console_side"), PropTex("console_top"));
            RaycastBox2D face = Box(unit, "Box_Panel", 0f, -0.1f, 0.62f, 0.2f, 0.86f, 0.5f, DarkC, T("access_locked"), dark, dark, dark);
            Solid(unit, 0.62f, 0.42f);
            GameObject panelGlow = Lamp(unit, 2.5f, 13.95f, 0.3f, 0.9f, false, false, name: "Panel Glow");
            panelGlow.SetActive(false);
            var screen = unit.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", face);
            SArray(screen, "states", new List<Object> { T("access_locked"), T("access_open") });
            S(screen, "glow", panelGlow.GetComponent<RaycastLight2D>());

            GameObject spotGo = Go("Use · 원격 출입 통제반", c.Triggers, P(2.62f, 13.95f));
            c.Panel = spotGo.AddComponent<UseSpot>();
            S(c.Panel, "prompt", "출입 통제반 조작");
            S(c.Panel, "reach", 1.05f);
            Strings(c.Panel, "requiredFlags", IntroDirector.HallDoorSeenFlag);
            S(c.Panel, "missingFlagMessage", "원격 출입 통제반이다. 스위치마다 문 번호만 적혀 있다. 어느 문을 열어야 할지 먼저 알아야 한다.");
            S(c.Panel, "doneFlag", "hall_unlocked");
            S(c.Panel, "noise", 4f);
            OnUse(c.Panel, "onUsed", c.Director.OnRemoteUnlock);
            OnUseInt(c.Panel, "onUsed", screen.Show, 1);

            Decor(c, T("board_plan"), 4, 10, 'S', 0f, 0.3f, 0.56f, 0.5f);
            Prop(c, RaycastPropKind.Breaker, 4.5f, 14.95f, FaceN, "Door Relay Box", custom: PropTex("breaker_2"));
            Prop(c, RaycastPropKind.FileCabinet, 5.6f, 14.84f, FaceN, "Key Cabinet");
            Prop(c, RaycastPropKind.FileCabinet, 5.12f, 14.84f, FaceN, "Log Cabinet");
            Decor(c, TeamWall("14_wall_clock"), 6, 13, 'W', 0f, 0.76f, 0.16f, 0.16f);
            Decor(c, T("sign_control_inside"), 2, 10, 'S', 0.1f, 0.74f, 0.44f, 0.12f);

            Lamp(c.Lights, 4.4f, 12.2f, 0.5f, 2.6f, false);
            Lamp(c.Lights, 2.85f, 12.9f, 0.6f, 1.5f, false, false, name: "Monitor Light");
            c.MonitorGlow = Lamp(c.Lights, 2.7f, 12.9f, 0.5f, 1.4f, false, false, name: "Monitor Glow (사건 때)");
            c.MonitorGlow.SetActive(false);
        }

        // 연결 통로 A 8 × 13~15 → B 8~12 × 16 → C 12~13 × 17~18 → (12,19) H-1
        private static void BuildPassage(Ctx c)
        {
            Decor(c, T("sign_hall_left"), 8, 17, 'N', 0f, 0.72f, 0.5f, 0.13f);

            // 통로 B 북쪽 벽 높은 곳의 환기구. 사건 뒤에는 덮개가 떨어져 있다.
            GameObject vent = Decor(c, TeamWall("13_vent"), 10, 15, 'S', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (닫힘)");
            GameObject ventOpen = Decor(c, T("vent_open"), 10, 15, 'S', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (뜯김)");
            GameObject cover = FloorDecal(c, TeamWall("13_vent"), 10.3f, 16.55f, 28f, 0.62f, 0.38f);
            c.VentPoint = Point(c.Points, "Vent", 10.5f, 16.1f);

            // 통로 C 북쪽 벽(통로 B 동쪽 끝 위)의 카메라 (CAM 04). C를 따라 H-1과 표시등을 내려다본다.
            GameObject cam = Decor(c, T("cctv_cam"), 13, 16, 'S', -0.1f, 0.76f, 0.26f, 0.18f, name: "CCTV CAM 04");
            GameObject camBroken = Decor(c, T("cctv_broken"), 13, 16, 'S', -0.1f, 0.7f, 0.26f, 0.26f, name: "CCTV CAM 04 (뜯김)");
            GameObject scratches = Decor(c, TeamWall("26_decal_scratches"), 14, 17, 'W', 0f, 0.46f, 0.42f, 0.3f, name: "Scratches (사건 뒤)");
            GameObject debris = FloorDecal(c, T("debris"), 13.35f, 17.55f, 40f, 0.9f, 0.8f);
            c.CameraPoint = Point(c.Points, "CCTV CAM 04", 13.3f, 17.15f);
            StoryCue under = Cue(c, "Cue · 뜯긴 카메라 아래 (사건 뒤)", 12.9f, 17.3f, 1.6f, 0.9f, c.Director.OnBrokenCamera);

            c.CameraIntact.Add(vent);
            c.CameraIntact.Add(cam);
            c.CameraBroken.AddRange(new[] { ventOpen, cover, camBroken, scratches, debris, under.gameObject });
            foreach (GameObject go in c.CameraBroken) go.SetActive(false);

            // H-1 옆 전자 잠금 장치와 표시등, 문 번호판, 출입 통제 안내
            c.LampLocked = Decor(c, T("lock_red"), 13, 19, 'N', -0.28f, 0.42f, 0.13f, 0.2f, name: "H-1 Lock (잠김)");
            c.LampOpen = Decor(c, T("lock_green"), 13, 19, 'N', -0.28f, 0.42f, 0.13f, 0.2f, name: "H-1 Lock (해제)");
            c.LampOpen.SetActive(false);
            Decor(c, T("sign_h1"), 13, 19, 'N', 0.15f, 0.8f, 0.5f, 0.12f);
            Decor(c, T("notice_h1"), 11, 18, 'E', 0f, 0.36f, 0.3f, 0.4f);
            c.HallDoorPoint = Point(c.Points, "H-1", 12.5f, 19.5f);

            Lamp(c.Lights, 8.5f, 14.2f, 0.38f, 2f, true, speed: 3.5f);
            Lamp(c.Lights, 10.6f, 16.5f, 0.42f, 2.2f, false);
            Lamp(c.Lights, 13.0f, 18.2f, 0.5f, 2f, false);

            Cue(c, "Cue · H-1 앞", 12.9f, 18.5f, 1.8f, 0.9f, c.Director.OnHallDoorSeen);
            Cue(c, "Cue · 중앙 홀 진입", 12.5f, 20.7f, 3.0f, 0.7f, c.Director.OnEnterHall);
        }

        // 6~17 × 20~26. 기둥 (9,23) (16,23). 다음 구역 출입구 셋은 [TEMP] 셔터
        private static void BuildHall(Ctx c)
        {
            // 안내 데스크: 손님 쪽(남쪽)을 보고, 직원 문으로 들어온 플레이어에게는 안쪽이 보인다.
            Prop(c, RaycastPropKind.Counter, 13.45f, 21.75f, FaceS, "Reception Counter (안내 데스크)");
            Prop(c, RaycastPropKind.Counter, 14.74f, 21.75f, FaceS, "Reception Counter (안내 데스크)");
            Chair(c, 13.75f, 21.25f, FaceS);
            Prop(c, RaycastPropKind.Wheelchair, 11.3f, 21.3f, 200f, "Parked Wheelchair");

            foreach (float x in new[] { 11.4f, 12.2f, 13.9f, 14.7f })
                Prop(c, RaycastPropKind.WaitingChairs, x, 24.4f, FaceN, "Waiting Chairs");
            foreach (float x in new[] { 7.4f, 11.4f, 12.2f, 13.9f, 14.7f })
                Prop(c, RaycastPropKind.WaitingChairs, x, 25.6f, FaceN, "Waiting Chairs");
            Prop(c, RaycastPropKind.WaitingChairs, 16.9f, 25.2f, 8f, "Waiting Chairs");

            Prop(c, RaycastPropKind.Vending, 6.2f, 21.2f, FaceE, "Vending Machine");
            Prop(c, RaycastPropKind.Bench, 17.885f, 21.3f, FaceW, "Wall Bench");
            Prop(c, RaycastPropKind.Bench, 17.885f, 25.9f, FaceW, "Wall Bench");

            Decor(c, T("board_zones"), 15, 19, 'S', 0f, 0.3f, 0.9f, 0.55f);
            Decor(c, T("sign_reception"), 14, 19, 'S', 0f, 0.74f, 0.36f, 0.12f);
            Decor(c, TeamWall("14_wall_clock"), 8, 19, 'S', 0f, 0.75f, 0.18f, 0.18f);
            Decor(c, TeamWall("09_poster_medical_guide"), 8, 27, 'N', 0f, 0.34f, 0.36f, 0.46f);
            Decor(c, TeamWall("10_poster_handwashing"), 15, 27, 'N', 0f, 0.34f, 0.36f, 0.46f);

            // 다음 구역 출입구 (임시). 간판만 붙여 위치를 표시한다.
            Decor(c, T("sign_west"), 5, 22, 'E', 0f, 0.72f, 0.36f, 0.13f, c.Temp);
            Decor(c, T("sign_east"), 18, 22, 'W', 0f, 0.72f, 0.36f, 0.13f, c.Temp);
            Decor(c, T("sign_south"), 10, 27, 'N', 0f, 0.72f, 0.36f, 0.13f, c.Temp);

            foreach (Vector2 p in new[] { new Vector2(8.5f, 21.0f), new Vector2(12.5f, 23.0f), new Vector2(16.0f, 21.0f),
                         new Vector2(7.8f, 25.5f), new Vector2(12.5f, 25.8f), new Vector2(16.5f, 25.6f) })
                Lamp(c.HallLights, p.x, p.y, 0.55f, 3.2f, Mathf.Approximately(p.x, 16.5f), speed: 2f);
            c.HallLights.gameObject.SetActive(false);
            Lamp(c.Lights, 12.5f, 20.5f, 0.26f, 1.8f, false, false, name: "Hall Emergency Light");
        }
    }
}
