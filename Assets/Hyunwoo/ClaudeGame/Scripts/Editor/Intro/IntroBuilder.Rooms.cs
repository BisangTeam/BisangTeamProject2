using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방마다 놓는 것. 좌표는 설계 좌표 (방 바닥 x0..x1 칸이면 연속 좌표로 x0 ~ x1+1).
    // 소품은 그 방이 실제로 쓰이던 방식대로만 둔다. 더럽히거나 부수는 건 괴물 흔적 몇 군데로 그친다.
    public static partial class IntroBuilder
    {
        // 2~8 × 2~6. 북쪽 (5,1) 외부 반입구, 동쪽 (9,4) 전실, 남쪽 (5,7) 보조 창고
        private static void BuildBay(Ctx c)
        {
            // 작은 책상과 임무 문서: 깨어나 처음 보이는 쪽(동쪽 벽)
            Prop(c, RaycastPropKind.Desk, 8.83f, 2.88f, FaceW, "Bay Desk (작은 책상)");
            Chair(c, 8.32f, 3.0f, FaceE);
            Paper(c, c.Records.Mission, 8.74f, 2.78f, DeskTop, "paper_sheet", Sheet, 100f);
            Paper(c, c.Records.Intake, 8.86f, 3.1f, DeskTop, "paper_form", Sheet, 76f);

            // 서쪽 벽: 철제 선반과 내려 둔 상자들
            Prop(c, RaycastPropKind.Shelf, 2.11f, 4.25f, FaceE, "Steel Shelf");
            Prop(c, RaycastPropKind.Shelf, 2.11f, 4.74f, FaceE, "Steel Shelf");
            Prop(c, RaycastPropKind.BigCrate, 2.4f, 6.3f, FaceN, "Pallet Crate", custom: PropTex("crate_transport"));
            Prop(c, RaycastPropKind.Crate, 3.2f, 6.65f, 12f, "Crate");
            Prop(c, RaycastPropKind.BigCrate, 6.75f, 2.26f, FaceS, "Pallet Crate (반입분)");
            Prop(c, RaycastPropKind.Crate, 7.3f, 2.2f, 196f, "Crate");

            // 바닥 한가운데 세워 둔 운반 카트
            Cart(c, 4.9f, 5.0f, 72f, "Hand Cart (운반 카트)", true);

            // 작업자 사물함: 하나는 들어가 볼 수 있다
            Locker(c, 7.52f, 6.87f, FaceN, true, "Worker Locker");
            Locker(c, 7.78f, 6.87f, FaceN, false, "Worker Locker");

            FloorDecal(c, PropTex("decal_papers"), 7.4f, 3.7f, 20f, 0.9f, 0.7f);
            Decor(c, T("notice_intake"), 7, 1, 'S', 0.05f, 0.36f, 0.34f, 0.44f);
            Decor(c, T("sign_bay"), 3, 1, 'S', 0f, 0.74f, 0.56f, 0.13f);
            Decor(c, TeamWall("16_emergency_light"), 4, 1, 'S', 0.1f, 0.83f, 0.2f, 0.09f);
            Decor(c, TeamWall("27_decal_mold_water_damage"), 1, 6, 'E', 0.1f, 0.55f, 0.5f, 0.42f);
            Decor(c, T("sign_ante"), 9, 3, 'W', 0f, 0.72f, 0.44f, 0.12f);
            Decor(c, T("sign_aux"), 6, 7, 'N', 0.1f, 0.72f, 0.4f, 0.12f);

            Lamp(c.Lights, 5.2f, 4.3f, 0.5f, 3.2f, true, speed: 2.5f);
            Lamp(c.Lights, 8.2f, 2.9f, 0.5f, 2.2f, false, false, name: "Desk Lamp");
            Lamp(c.Lights, 5.5f, 2.3f, 0.3f, 2.0f, false, false, name: "Emergency Light");
        }

        // 10~13 × 3~5. 검수대와 손 씻는 곳. 물류가 창고로 넘어가는 자리
        private static void BuildAnte(Ctx c)
        {
            Prop(c, RaycastPropKind.Desk, 11.6f, 3.16f, FaceS, "Inspection Table (검수대)");
            Prop(c, RaycastPropKind.Sink, 12.9f, 5.89f, FaceN, "Hand Sink");
            FloorDecal(c, T("mat_disinfect"), 11.1f, 4.5f, 90f, 1.7f, 1.0f);
            Prop(c, RaycastPropKind.Crate, 13.6f, 3.3f, 8f, "Inspected Crate");
            Decor(c, T("notice_ante"), 11, 6, 'N', 0f, 0.34f, 0.3f, 0.4f);
            Decor(c, T("sign_storage"), 14, 3, 'W', 0f, 0.72f, 0.5f, 0.12f);
            Decor(c, T("sign_bay"), 9, 5, 'E', 0f, 0.72f, 0.56f, 0.13f);
            Lamp(c.Lights, 11.8f, 4.4f, 0.45f, 2.2f, false);

        }

        // 15~21 × 2~8. 선반 두 줄이 엇갈려 지그재그 통로를 만든다. 남쪽 (18,9)이 방화문
        private static void BuildStorage(Ctx c)
        {
            // 북쪽 벽 선반
            foreach (float x in new[] { 15.3f, 15.79f, 16.28f, 18.2f, 18.69f, 19.18f, 19.67f, 21.74f })
                Prop(c, RaycastPropKind.Shelf, x, 2.1f, FaceS, "Wall Rack");
            Prop(c, RaycastPropKind.BigCrate, 17.25f, 2.24f, FaceS, "Pallet (거즈)", custom: PropTex("crate_transport"));
            Cart(c, 20.75f, 2.62f, 90f, "Stock Cart", true);

            // 첫째 줄 (서쪽 벽에 붙고 동쪽 끝이 트였다)
            foreach (float x in new[] { 15.25f, 15.74f, 16.23f, 16.72f, 17.21f, 18.88f, 19.37f, 19.86f })
                Prop(c, RaycastPropKind.Shelf, x, 5.35f, FaceN, "Rack Row 1");
            Prop(c, RaycastPropKind.BigCrate, 18.04f, 5.35f, FaceN, "Rack Row 1 Pallet");

            // 둘째 줄 (동쪽 벽에 붙고 서쪽 끝이 트였다)
            Prop(c, RaycastPropKind.BigCrate, 17.3f, 7.05f, FaceS, "Rack Row 2 Pallet", custom: T("crate_linen"));
            foreach (float x in new[] { 18.08f, 18.57f, 19.06f, 19.55f, 20.04f, 20.53f, 21.02f, 21.51f })
                Prop(c, RaycastPropKind.Shelf, x, 7.05f, FaceS, "Rack Row 2");
            Prop(c, RaycastPropKind.Crate, 21.86f, 6.95f, 4f, "Rack Row 2 End");

            // 넓은 북쪽 통로 가운데에 내려 둔 짐
            Prop(c, RaycastPropKind.BigCrate, 17.7f, 3.95f, 8f, "Unpacked Crate");
            Prop(c, RaycastPropKind.Crate, 18.25f, 4.25f, -14f, "Crate");
            Prop(c, RaycastPropKind.IVStand, 20.9f, 4.4f, 0f, "IV Stand");

            // 아래 통로 동쪽 끝: 혈액팩을 넣어 둔 냉장 카트 (선택)
            Transform cooler = Cart(c, 21.3f, 8.32f, FaceW, "Cold Cart (냉장 카트)", false);
            Box(cooler, "Box_Cooler", 0f, 0.05f, 0.5f, 0.6f, 0.25f, 0.45f, PaperC, T("cooler_front"), T("cooler_side"), T("cooler_side"), T("cooler_top"));
            BloodPack(c, 21.26f, 8.25f, 0.71f, 12f, "혈액팩을 챙겼다. 냉장 카트에 하나 남아 있던 것이다.");

            // 노출 배관 기둥
            Prop(c, RaycastPropKind.Pipe, 15.12f, 8.88f, 0f, "Exposed Pipe");
            Prop(c, RaycastPropKind.Pipe, 21.88f, 2.6f, 0f, "Exposed Pipe");

            Decor(c, T("sign_fire_door"), 17, 9, 'N', 0.05f, 0.52f, 0.46f, 0.2f);
            Decor(c, TeamWall("16_emergency_light"), 19, 9, 'N', -0.3f, 0.86f, 0.2f, 0.09f);
            Decor(c, T("sign_storage"), 14, 5, 'E', 0f, 0.72f, 0.5f, 0.12f);

            Lamp(c.Lights, 17.6f, 3.4f, 0.5f, 3f, true, speed: 3f);
            Lamp(c.Lights, 19.4f, 6.2f, 0.45f, 3f, false);
            Lamp(c.Lights, 18.5f, 8.5f, 0.36f, 2.1f, false, false, name: "Emergency Light (방화문)");

            Cue(c, "Cue · 창고에 들어섬", 15.4f, 4.5f, 0.4f, 0.9f, c.Director.OnEnterStorage);
            Cue(c, "Cue · 방화문 앞", 18.0f, 8.3f, 3.2f, 1.0f, c.Director.OnNearHeavyDoor);
            Cue(c, "Cue · 선반 뒤 삐걱", 16.0f, 7.0f, 2.0f, 0.3f, null, CueSound.Creak, new Vector2(21.5f, 5.6f), 0.45f);
        }

        // 3~7 × 8~11. 반입실에서만 들어가는 남는 장비 보관
        private static void BuildAux(Ctx c)
        {
            Prop(c, RaycastPropKind.Wheelchair, 3.6f, 8.7f, 160f, "Wheelchair");
            Prop(c, RaycastPropKind.Wheelchair, 4.3f, 8.55f, 175f, "Wheelchair");
            Prop(c, RaycastPropKind.IVStand, 4.0f, 11.6f, 0f, "IV Stand");
            Prop(c, RaycastPropKind.IVStand, 4.35f, 11.72f, 0f, "IV Stand");
            Prop(c, RaycastPropKind.Stretcher, 7.8f, 9.9f, 0f, "Stretcher");
            Prop(c, RaycastPropKind.FileCabinet, 3.16f, 10.2f, FaceE, "Supply Cabinet");
            Paper(c, c.Records.Stock, 3.2f, 10.18f, 1.33f, "paper_clipboard", Sheet, 85f);
            Prop(c, RaycastPropKind.Shelf, 5.2f, 11.9f, FaceN, "Shelf");
            Prop(c, RaycastPropKind.Shelf, 5.69f, 11.9f, FaceN, "Shelf");
            Prop(c, RaycastPropKind.Crate, 6.6f, 11.6f, 30f, "Crate");
            Lamp(c.Lights, 5.0f, 9.8f, 0.34f, 2.4f, true, speed: 5f);
        }

        // 직원 통로: 세로 18~19 × 10~17, 가로 9~19 × 16~17
        private static void BuildStaffCorridor(Ctx c)
        {
            Decor(c, T("sign_staff"), 17, 10, 'E', 0.1f, 0.68f, 0.5f, 0.12f);
            Decor(c, Decor2("hydrant"), 20, 11, 'W', 0f, 0.22f, 0.34f, 0.44f);
            // 낮은 높이의 긁힌 자국. 누가 덮어 칠한 흔적 위로 다시 났다.
            Decor(c, TeamWall("26_decal_scratches"), 17, 12, 'E', 0.15f, 0.06f, 0.38f, 0.24f);
            Decor(c, T("sign_locker"), 20, 12, 'W', 0.1f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_janitor"), 20, 16, 'W', 0f, 0.7f, 0.4f, 0.12f);
            Decor(c, T("sign_hall_left"), 17, 15, 'E', 0f, 0.72f, 0.5f, 0.13f);
            Decor(c, T("sign_office"), 12, 15, 'S', 0.1f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_control"), 8, 17, 'E', 0f, 0.7f, 0.48f, 0.12f);
            Decor(c, T("sign_hall_right"), 12, 18, 'N', 0.2f, 0.72f, 0.5f, 0.13f);
            Decor(c, Decor2("board_cork"), 10, 15, 'S', 0.1f, 0.36f, 0.5f, 0.36f);

            Prop(c, RaycastPropKind.Bench, 15.6f, 16.12f, FaceS, "Corridor Bench");

            Lamp(c.Lights, 18.95f, 11.4f, 0.5f, 2.6f, false);
            Lamp(c.Lights, 18.95f, 15.2f, 0.4f, 2.4f, true, speed: 6f);
            Lamp(c.Lights, 14.5f, 16.95f, 0.45f, 2.8f, false);
            Lamp(c.Lights, 10.2f, 16.95f, 0.4f, 2.4f, false);

            Cue(c, "Cue · 관리실 기계음", 12.6f, 17.0f, 0.4f, 2.0f, c.Director.OnHearMachines);
        }

        // 11~16 × 10~14. 문은 남쪽 (13,15)
        private static void BuildOffice(Ctx c)
        {
            HideDesk(c, 12.2f, 10.16f, FaceS, "Office Desk");
            Chair(c, 12.25f, 10.62f, FaceN);
            Prop(c, RaycastPropKind.Desk, 16.83f, 12.0f, FaceW, "Office Desk 2");
            Chair(c, 16.36f, 12.1f, FaceE);
            Paper(c, c.Records.Handover, 16.78f, 11.88f, DeskTop, "paper_memo", Sheet, 98f);
            foreach (float y in new[] { 12.2f, 12.44f, 12.68f })
                Prop(c, RaycastPropKind.FileCabinet, 11.16f, y, FaceE, "File Cabinet");
            Prop(c, RaycastPropKind.Shelf, 15.6f, 14.9f, FaceN, "Binder Shelf");
            Prop(c, RaycastPropKind.Shelf, 15.11f, 14.9f, FaceN, "Binder Shelf");
            Decor(c, Decor2("board_whiteboard"), 14, 9, 'S', 0f, 0.38f, 0.7f, 0.42f);
            Decor(c, TeamWall("14_wall_clock"), 17, 11, 'W', 0f, 0.74f, 0.16f, 0.16f);
            Decor(c, Decor2("board_calendar"), 10, 13, 'E', 0f, 0.42f, 0.3f, 0.36f);
            Lamp(c.Lights, 13.8f, 12.2f, 0.5f, 3f, false);
        }

        // 21~26 × 11~15. 문은 서쪽 (20,13)
        private static void BuildLockerRoom(Ctx c)
        {
            float[] north = { 21.45f, 21.67f, 21.89f, 22.11f, 22.33f, 23.7f, 23.92f, 24.14f, 24.36f, 24.58f };
            foreach (float x in north)
                Locker(c, x, 11.13f, FaceS, Mathf.Approximately(x, 23.92f), "Staff Locker");
            float[] east = { 12.3f, 12.52f, 12.74f, 12.96f, 13.18f, 13.4f };
            foreach (float y in east)
                Locker(c, 26.87f, y, FaceW, Mathf.Approximately(y, 12.96f), "Staff Locker");
            Prop(c, RaycastPropKind.Bench, 23.8f, 13.45f, FaceN, "Locker Bench");
            BloodPack(c, 23.55f, 13.45f, 0.48f, 70f, "벤치 위에 놓인 혈액팩을 챙겼다.");
            Paper(c, c.Records.Note, 24.2f, 13.48f, 0.48f, "paper_memo", Sheet, 160f);
            Prop(c, RaycastPropKind.Sink, 25.6f, 15.89f, FaceN, "Wash Basin");
            Cart(c, 22.2f, 15.35f, 80f, "Laundry Cart", false);
            Lamp(c.Lights, 23.8f, 13.0f, 0.45f, 3f, false);
        }

        // 21~24 × 17~20. 문은 서쪽 (20,17)
        private static void BuildJanitor(Ctx c)
        {
            Prop(c, RaycastPropKind.Sink, 24.89f, 18.3f, FaceW, "Mop Sink");
            Prop(c, RaycastPropKind.Shelf, 22.3f, 20.9f, FaceN, "Supply Shelf");
            Prop(c, RaycastPropKind.Shelf, 22.79f, 20.9f, FaceN, "Supply Shelf");
            Prop(c, RaycastPropKind.Drum, 23.95f, 20.45f, 0f, "Mop Bucket");
            Prop(c, RaycastPropKind.Crate, 21.4f, 20.6f, 6f, "Paint Crate");
            Paper(c, c.Records.Cleaning, 21.42f, 20.58f, 0.75f, "paper_clipboard", Sheet, 20f);
            Lamp(c.Lights, 22.6f, 18.7f, 0.32f, 2.2f, true, speed: 7f);
        }

        // 3~7 × 14~19. 문은 동쪽 (8,16). 서쪽 벽에 CCTV 책상, 그 옆에 원격 출입 통제반
        private static void BuildControlRoom(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");
            Transform desk = Group(c, "CCTV Desk (관리실 모니터)", 3.18f, 16.6f, FaceE);
            Box(desk, "Box_Top", 0f, 0f, 2.2f, 0.7f, 0.72f, 0.04f, TileC, PropTex("desk_edge"), PropTex("desk_edge"), PropTex("desk_edge"), PropTex("desk_top"));
            Box(desk, "Box_Under", 0f, -0.05f, 2.1f, 0.6f, 0f, 0.72f, MetalC, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_side"));
            Box(desk, "Box_Keys", 0f, 0.18f, 0.5f, 0.16f, 0.76f, 0.03f, DarkC, dark, dark, dark, PropTex("keyboard"));
            c.HallMonitor = Box(desk, "Monitor CAM 04 (중앙홀 출입구)", 0f, -0.12f, 0.66f, 0.36f, 0.8f, 0.5f, DarkC, T("feed_h1_0"), dark, dark, dark);
            Box(desk, "Monitor CAM 01 (반입실)", -0.72f, -0.14f, 0.56f, 0.32f, 0.8f, 0.42f, DarkC, T("feed_cam01"), dark, dark, dark);
            Box(desk, "Monitor CAM 02 (창고)", 0.72f, -0.14f, 0.56f, 0.32f, 0.8f, 0.42f, DarkC, T("feed_cam02"), dark, dark, dark);
            Box(desk, "Monitor CAM 03", -0.36f, -0.2f, 0.5f, 0.3f, 1.34f, 0.38f, DarkC, T("feed_cam03"), dark, dark, dark);
            Box(desk, "Monitor CAM 05", 0.36f, -0.2f, 0.5f, 0.3f, 1.34f, 0.38f, DarkC, T("feed_cam05"), dark, dark, dark);
            Solid(desk, 2.2f, 0.7f);
            c.MonitorFocus = Point(c.Points, "Monitor Focus (CAM 04)", 3.18f + 0.06f / Mpu, 16.6f);
            c.MonitorStand = Point(c.Points, "Monitor Stand", 3.78f, 16.6f, FaceE);
            // 의자는 책상 북쪽 끝으로 밀어 둔다. 모니터 앞은 비워 둔다.
            Chair(c, 3.9f, 15.85f, 125f);
            Paper(c, c.Records.ControlLog, 3.27f, 16.2f, 0.765f, "paper_folder", Sheet, 80f);

            // 원격 출입 통제반: 책상 남쪽 끝에 붙은 세움형 장치
            Transform unit = Group(c, "Remote Access Panel (원격 출입 통제반)", 3.24f, 17.62f, FaceE);
            Box(unit, "Box_Cabinet", 0f, -0.04f, 0.62f, 0.42f, 0f, 0.86f, MetalC, PropTex("console_base"), PropTex("console_side"), PropTex("console_side"), PropTex("console_top"));
            RaycastBox2D face = Box(unit, "Box_Panel", 0f, -0.1f, 0.62f, 0.2f, 0.86f, 0.5f, DarkC, T("access_locked"), dark, dark, dark);
            Solid(unit, 0.62f, 0.42f);
            GameObject panelGlow = Lamp(unit, 3.5f, 17.62f, 0.3f, 0.9f, false, false, name: "Panel Glow");
            panelGlow.SetActive(false);
            var screen = unit.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", face);
            SArray(screen, "states", new List<Object> { T("access_locked"), T("access_open") });
            S(screen, "glow", panelGlow.GetComponent<RaycastLight2D>());

            GameObject spotGo = Go("Use · 원격 출입 통제반", c.Triggers, P(3.62f, 17.62f));
            c.Panel = spotGo.AddComponent<UseSpot>();
            S(c.Panel, "prompt", "출입 통제반 조작");
            S(c.Panel, "reach", 1.05f);
            Strings(c.Panel, "requiredFlags", IntroDirector.HallDoorSeenFlag);
            S(c.Panel, "missingFlagMessage", "원격 출입 통제반이다. 스위치마다 문 번호만 적혀 있다. 어느 문을 열어야 할지 먼저 알아야 한다.");
            S(c.Panel, "doneFlag", "hall_unlocked");
            S(c.Panel, "noise", 4f);
            OnUse(c.Panel, "onUsed", c.Director.OnRemoteUnlock);
            OnUseInt(c.Panel, "onUsed", screen.Show, 1);

            Decor(c, T("board_plan"), 5, 13, 'S', 0f, 0.3f, 0.66f, 0.48f);
            Prop(c, RaycastPropKind.Breaker, 5.5f, 19.95f, FaceN, "Door Relay Box", custom: PropTex("breaker_2"));
            Prop(c, RaycastPropKind.FileCabinet, 6.6f, 19.84f, FaceN, "Key Cabinet");
            Prop(c, RaycastPropKind.FileCabinet, 6.12f, 19.84f, FaceN, "Log Cabinet");
            Decor(c, TeamWall("14_wall_clock"), 8, 18, 'W', 0f, 0.76f, 0.16f, 0.16f);
            Decor(c, T("sign_control_inside"), 3, 13, 'S', 0.1f, 0.74f, 0.44f, 0.12f);

            Lamp(c.Lights, 5.4f, 15.8f, 0.5f, 3.0f, false);
            Lamp(c.Lights, 3.85f, 16.6f, 0.6f, 1.6f, false, false, name: "Monitor Light");
            c.MonitorGlow = Lamp(c.Lights, 3.7f, 16.6f, 0.5f, 1.4f, false, false, name: "Monitor Glow (사건 때)");
            c.MonitorGlow.SetActive(false);
        }

        // 연결 통로 A 10~11 × 18~20 → B 10~15 × 21~22 → C 14~15 × 23~25 → (14,26) H-1
        private static void BuildPassage(Ctx c)
        {
            Decor(c, T("sign_hall_left"), 10, 23, 'N', 0.5f, 0.72f, 0.5f, 0.13f);

            // 통로 B 북쪽 벽 높은 곳의 환기구. 사건 뒤에는 덮개가 떨어져 있다.
            GameObject vent = Decor(c, TeamWall("13_vent"), 13, 20, 'S', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (닫힘)");
            GameObject ventOpen = Decor(c, T("vent_open"), 13, 20, 'S', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (뜯김)");
            GameObject cover = FloorDecal(c, TeamWall("13_vent"), 13.3f, 22.3f, 28f, 0.62f, 0.38f);
            c.VentPoint = Point(c.Points, "Vent", 13.5f, 21.1f);

            // 통로 B 동쪽 끝 벽의 카메라 (CAM 04). C를 따라 H-1과 표시등을 내려다본다.
            GameObject cam = Decor(c, T("cctv_cam"), 16, 21, 'W', -0.22f, 0.76f, 0.26f, 0.18f, name: "CCTV CAM 04");
            GameObject camBroken = Decor(c, T("cctv_broken"), 16, 21, 'W', -0.22f, 0.7f, 0.26f, 0.26f, name: "CCTV CAM 04 (뜯김)");
            GameObject scratches = Decor(c, TeamWall("26_decal_scratches"), 16, 22, 'W', -0.1f, 0.46f, 0.42f, 0.3f, name: "Scratches (사건 뒤)");
            GameObject debris = FloorDecal(c, T("debris"), 15.35f, 21.85f, 40f, 0.9f, 0.8f);
            c.CameraPoint = Point(c.Points, "CCTV CAM 04", 15.75f, 21.3f);
            StoryCue under = Cue(c, "Cue · 뜯긴 카메라 아래 (사건 뒤)", 14.7f, 21.95f, 1.8f, 2.0f, c.Director.OnBrokenCamera);

            c.CameraIntact.Add(vent);
            c.CameraIntact.Add(cam);
            c.CameraBroken.AddRange(new[] { ventOpen, cover, camBroken, scratches, debris, under.gameObject });
            foreach (GameObject go in c.CameraBroken) go.SetActive(false);

            // H-1 옆 전자 잠금 장치와 표시등, 문 번호판, 출입 통제 안내
            c.LampLocked = Decor(c, T("lock_red"), 15, 26, 'N', -0.28f, 0.42f, 0.13f, 0.2f, name: "H-1 Lock (잠김)");
            c.LampOpen = Decor(c, T("lock_green"), 15, 26, 'N', -0.28f, 0.42f, 0.13f, 0.2f, name: "H-1 Lock (해제)");
            c.LampOpen.SetActive(false);
            Decor(c, T("sign_h1"), 15, 26, 'N', 0.12f, 0.8f, 0.5f, 0.12f);
            Decor(c, T("notice_h1"), 13, 24, 'E', 0f, 0.36f, 0.3f, 0.4f);
            c.HallDoorPoint = Point(c.Points, "H-1", 14.5f, 26.5f);

            Lamp(c.Lights, 10.9f, 19.2f, 0.38f, 2.2f, true, speed: 3.5f);
            Lamp(c.Lights, 12.6f, 21.95f, 0.42f, 2.4f, false);
            Lamp(c.Lights, 14.95f, 24.7f, 0.5f, 2.2f, false);

            Cue(c, "Cue · H-1 앞", 15.0f, 24.7f, 2.0f, 1.4f, c.Director.OnHallDoorSeen);
            Cue(c, "Cue · 중앙 홀 진입", 14.5f, 27.75f, 3.0f, 0.7f, c.Director.OnEnterHall);
        }

        // 9~23 × 27~35. 기둥 (12,30) (20,30). 다음 구역 출입구 셋은 [TEMP] 셔터
        private static void BuildHall(Ctx c)
        {
            // 안내 데스크: 손님 쪽(남쪽)을 보고, 직원 문으로 들어온 플레이어에게는 안쪽이 보인다.
            Prop(c, RaycastPropKind.Counter, 15.9f, 28.75f, FaceS, "Reception Counter (안내 데스크)");
            Prop(c, RaycastPropKind.Counter, 17.19f, 28.75f, FaceS, "Reception Counter (안내 데스크)");
            Chair(c, 16.2f, 28.25f, FaceS);
            Prop(c, RaycastPropKind.Wheelchair, 13.6f, 28.8f, 200f, "Parked Wheelchair");

            foreach (float x in new[] { 14.2f, 15.0f, 17.7f, 18.5f })
                Prop(c, RaycastPropKind.WaitingChairs, x, 32.3f, FaceN, "Waiting Chairs");
            foreach (float x in new[] { 10.4f, 14.2f, 15.0f, 17.7f, 18.5f })
                Prop(c, RaycastPropKind.WaitingChairs, x, 33.6f, FaceN, "Waiting Chairs");
            Prop(c, RaycastPropKind.WaitingChairs, 22.0f, 32.4f, 8f, "Waiting Chairs");

            Prop(c, RaycastPropKind.Vending, 9.2f, 28.3f, FaceE, "Vending Machine");
            Prop(c, RaycastPropKind.Bench, 23.885f, 28.6f, FaceW, "Wall Bench");
            Prop(c, RaycastPropKind.Bench, 23.885f, 34.3f, FaceW, "Wall Bench");

            Decor(c, T("board_zones"), 19, 26, 'S', 0f, 0.3f, 0.9f, 0.55f);
            Decor(c, T("sign_reception"), 17, 26, 'S', 0f, 0.74f, 0.36f, 0.12f);
            Decor(c, TeamWall("14_wall_clock"), 11, 26, 'S', 0f, 0.75f, 0.18f, 0.18f);
            Decor(c, TeamWall("09_poster_medical_guide"), 12, 36, 'N', 0f, 0.34f, 0.36f, 0.46f);
            Decor(c, TeamWall("10_poster_handwashing"), 20, 36, 'N', 0f, 0.34f, 0.36f, 0.46f);

            // 다음 구역 출입구 (임시). 간판만 붙여 위치를 표시한다.
            Decor(c, T("sign_west"), 8, 30, 'E', 0f, 0.72f, 0.36f, 0.13f, c.Temp);
            Decor(c, T("sign_east"), 24, 30, 'W', 0f, 0.72f, 0.36f, 0.13f, c.Temp);
            Decor(c, T("sign_south"), 15, 36, 'N', 0f, 0.72f, 0.36f, 0.13f, c.Temp);

            foreach (Vector2 p in new[] { new Vector2(12.5f, 28.6f), new Vector2(16.5f, 30.6f), new Vector2(20.5f, 28.6f),
                         new Vector2(11.5f, 34.0f), new Vector2(16.5f, 34.6f), new Vector2(21.0f, 34.0f) })
                Lamp(c.HallLights, p.x, p.y, 0.55f, 3.4f, Mathf.Approximately(p.x, 21.0f), speed: 2f);
            c.HallLights.gameObject.SetActive(false);
            Lamp(c.Lights, 14.5f, 27.6f, 0.26f, 1.8f, false, false, name: "Hall Emergency Light");
        }
    }
}
