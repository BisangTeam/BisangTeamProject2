using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 진료·검사동 (메인 홀 동쪽). 환자 이송 통로를 지나면 위 복도(30~41 × -21~-20)로 나온다.
    // 남북으로 긴 진료동 복도(33~34) 동쪽에 진료실·검사실이 늘어서 있고, 방마다 뒤쪽 직원 통로(41)로 난 문이 하나 더 있다.
    // 그래서 복도 ↔ 방 ↔ 직원 통로가 여러 개의 고리를 만든다. 복도 서쪽에는 방사선 촬영실, 전용 엘리베이터 홀, 의무기록실.
    // 맨 아래 진료동 관리실에서 엘리베이터를 부르면 바로 옆 의료기기 준비실에서 07이 나온다.
    public static partial class IntroBuilder
    {
        private static void BuildClinic(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 위 복도: 이송 통로에서 나오는 곳 ──
            F(c, RaycastPropKind.Bench, 36.5f, -20.9f, FaceS, "Clinic Bench");
            F(c, RaycastPropKind.Bench, 38.3f, -20.9f, FaceS, "Clinic Bench");
            F(c, RaycastPropKind.Wheelchair, 40.6f, -20.4f, FaceW, "Wheelchair (진료동)");
            Plant(c, 32.4f, -20.75f);
            DoorSign(c, "sign_staff_corr", 40, -19, 'N');
            Decor(c, TeamWall("09_poster_medical_guide"), 35, -22, 'S', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("18_exit_sign"), 30, -22, 'S', 0f, 0.86f, 0.22f, 0.1f);
            Lamp(c.Lights, 31.5f, -20.0f, 0.34f, 2.1f, false, name: "Clinic Upper Lamp");
            Lamp(c.Lights, 37.5f, -20.0f, 0.34f, 2.3f, false, name: "Clinic Upper Lamp");

            // ── 진료동 복도 (남북) ──
            float[] corridorY = { -17.5f, -13.5f, -9.5f, -5.5f, -1.5f, 2.5f, 6.5f, 10.5f, 14.5f, 18.5f };
            for (int i = 0; i < corridorY.Length; i++)
                Lamp(c.Lights, 34.0f, corridorY[i], 0.34f, 2.2f, i is 3 or 8, speed: 2.8f, name: "Clinic Corridor Lamp");
            F(c, RaycastPropKind.WaitingChairs, 33.14f, -5.4f, FaceE, "Clinic Waiting Chairs");
            F(c, RaycastPropKind.WaitingChairs, 33.14f, 0.6f, FaceE, "Clinic Waiting Chairs");
            F(c, RaycastPropKind.WaitingChairs, 33.14f, 4.6f, FaceE, "Clinic Waiting Chairs");
            F(c, RaycastPropKind.WaitingChairs, 34.86f, -2.4f, FaceW, "Clinic Waiting Chairs");
            F(c, RaycastPropKind.WaitingChairs, 34.86f, 6.4f, FaceW, "Clinic Waiting Chairs");
            Plant(c, 33.2f, 7.6f);
            Plant(c, 34.8f, -7.6f);
            Decor(c, TeamWall("10_poster_handwashing"), 32, -6, 'E', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("12_poster_circulation"), 32, 2, 'E', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("14_wall_clock"), 32, 6, 'E', 0f, 0.78f, 0.15f, 0.15f);
            Decor(c, Decor2("hydrant"), 32, 15, 'E', 0f, 0.2f, 0.26f, 0.42f);
            Decor(c, TeamWall("26_decal_scratches"), 35, 15, 'W', 0f, 0.3f, 0.4f, 0.32f);
            FloorDecal(c, PropTex("decal_papers"), 33.7f, -11.6f, 70f, 0.7f, 0.5f);
            Ambient(c, "Clinic Air (진료동 환기구)", 34.0f, -1.0f, ProcLoopClip.AirVent, 0.2f, 6f);

            // 메인 홀로 가는 지름길: 이쪽에서만 빗장을 풀 수 있다.
            DecorFit(c, T("sign_main_hall"), 32, 11, 'E', 0f, 0.74f, 0.12f);
            Decor(c, T("bolt_bar"), 32, 9, 'E', 0.26f, 0.44f, 0.44f, 0.18f, name: "Shortcut Bolt (빗장)");
            var bolt = Use(c, "지름길 빗장", 33.25f, 10.5f, "빗장 풀기", c.H.Flow.OpenShortcut, 1.2f, noise: 4f);
            S(bolt, "opensDoor", true);

            // ── 촬영 조정실 ──
            DoorSign(c, "sign_xray_ctrl", 32, -18, 'E');
            F(c, RaycastPropKind.Console, 31.0f, -17.81f, FaceS, "Imaging Console (촬영 조종)");
            Decor(c, Decor2("board_xray"), 31, -19, 'S', 0f, 0.52f, 0.42f, 0.3f);
            F(c, RaycastPropKind.Desk, 30.9f, -15.15f, FaceN, "Imaging Desk");
            Chair(c, 30.9f, -15.62f, FaceS);
            Paper(c, c.Records.Hospital.Imaging, 30.75f, -15.18f, DeskTop, "paper_form", Sheet, -12f);
            Lamp(c.Lights, 31.0f, -16.5f, 0.24f, 1.6f, false, name: "Imaging Control Lamp");

            // ── 방사선 촬영실 ──
            DecorFit(c, T("sign_xray"), 32, -15, 'E', 0f, 0.72f, 0.12f);
            DecorFit(c, T("sign_xray_warn"), 29, -16, 'E', 0f, 0.72f, 0.12f);
            F(c, RaycastPropKind.OperatingTable, 25.6f, -15.0f, FaceN, "X-ray Table (촬영대)");
            Transform xray = Group(c, "X-ray Tube Stand (촬영 장치)", 24.55f, -15.0f, FaceE);
            Texture2D machine = PropTex("machine_side");
            Box(xray, "Box_Column", 0f, 0f, 0.42f, 0.42f, 0f, 1.95f, MetalC, machine, machine, machine, PropTex("metal_top"));
            Box(xray, "Box_Arm", 0f, 1.0f, 0.22f, 1.6f, 1.6f, 0.16f, MetalC, dark, dark, machine, PropTex("metal_top"));
            Box(xray, "Box_Tube", 0f, 1.95f, 0.42f, 0.36f, 1.28f, 0.32f, MetalC, machine, machine, machine, dark);
            Solid(xray, 0.42f, 0.42f);
            Carve(xray.gameObject, 0.5f, 0.5f);
            Block(c, "Chest Stand (흉부 촬영대)", 27.2f, -17.86f, FaceS, 0.62f, 0.26f, 1.75f, machine);
            F(c, RaycastPropKind.Shelf, 24.4f, -12.1f, FaceN, "Apron Shelf (차폐복)");
            F(c, RaycastPropKind.Wheelchair, 27.5f, -12.5f, FaceN, "Wheelchair (촬영실)");
            Decor(c, TeamWall("22_warning_no_entry"), 22, -16, 'E', 0f, 0.5f, 0.2f, 0.2f);
            Decor(c, TeamWall("27_decal_mold_water_damage"), 25, -19, 'S', 0f, 0.6f, 0.5f, 0.36f);
            Lamp(c.Lights, 25.6f, -15.4f, 0.26f, 2.4f, true, speed: 2.2f, name: "X-ray Room Lamp");
            Ambient(c, "X-ray Hum (촬영 장치 대기 전원)", 24.6f, -15.0f, ProcLoopClip.PowerHum, 0.16f, 3.5f);

            // ── 촬영 탈의실 ──
            DoorSign(c, "sign_dress", 32, -12, 'E');
            HideLocker(c, 30.4f, -12.13f, FaceN, "Dressing Locker");
            Locker(c, 30.85f, -12.13f, FaceN, false, "Dressing Locker");
            Lamp(c.Lights, 30.9f, -13.0f, 0.2f, 1.3f, false, name: "Dressing Lamp");

            // ── 전용 엘리베이터 홀 (호출 전에는 잠겨 있다) ──
            DecorFit(c, T("sign_elev"), 32, -8, 'E', 0f, 0.76f, 0.12f);
            GameObject locked = Decor(c, T("lock_red"), 32, -10, 'E', 0.3f, 0.42f, 0.13f, 0.2f, name: "Elevator Hall Lock (잠김)");
            GameObject open = Decor(c, T("lock_green"), 32, -10, 'E', 0.3f, 0.42f, 0.13f, 0.2f, name: "Elevator Hall Lock (해제)");
            open.SetActive(false);
            c.H.SecurityLocked.Add(locked);
            c.H.SecurityOpen.Add(open);
            DecorFit(c, T("notice_elev"), 28, -12, 'S', 0f, 0.38f, 0.36f);
            F(c, RaycastPropKind.Bench, 28.6f, -10.9f, FaceS, "Elevator Hall Bench");
            F(c, RaycastPropKind.Stretcher, 29.6f, -6.17f, FaceE, "Elevator Stretcher");
            foreach (string floor in new[] { "ind_b2", "ind_b1", "ind_1" })
            {
                GameObject lamp = Decor(c, T(floor), 25, -10, 'E', 0.3f, 0.8f, 0.18f, 0.1f, name: "Floor Indicator " + floor);
                lamp.SetActive(floor == "ind_b2");
                c.H.Indicator.Add(lamp);
            }
            Lamp(c.Lights, 28.8f, -9.0f, 0.3f, 2.0f, true, speed: 1.6f, name: "Elevator Hall Lamp");

            // 엘리베이터 안: 조작반
            Decor(c, T("elev_panel"), 22, -9, 'E', 0.2f, 0.4f, 0.16f, 0.26f, name: "Elevator Panel (조작반)");
            GameObject button = Go("Elevator Button (B2)", c.Triggers, P(23.12f, -8.7f), FaceE);
            var ride = button.AddComponent<ElevatorButton>();
            S(ride, "flow", c.H.Flow);
            S(ride, "prompt", "B2 누르기");
            c.H.Shaft = Speaker(c, "Elevator Shaft (승강로)", 24.0f, -9.0f, 16f, 0.75f);
            Lamp(c.Lights, 24.0f, -9.0f, 0.2f, 1.1f, false, name: "Elevator Car Lamp");

            // ── 직원 휴게실 → 의무기록실 ──
            DoorSign(c, "sign_staffrest", 32, -4, 'E');
            F(c, RaycastPropKind.Bench, 30.5f, -4.9f, FaceS, "Staff Sofa");
            Block(c, "Low Table", 30.5f, -4.2f, 0f, 0.8f, 0.45f, 0.42f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Block(c, "Staff Fridge", 29.32f, -0.2f, FaceN, 0.6f, 0.6f, 1.45f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            HideLocker(c, 31.0f, -0.13f, FaceN, "Staff Locker");
            HideLocker(c, 31.45f, -0.13f, FaceN, "Staff Locker");
            Decor(c, TeamWall("14_wall_clock"), 30, -6, 'S', 0f, 0.78f, 0.15f, 0.15f);
            Decor(c, Decor2("board_calendar"), 29, -6, 'S', 0f, 0.4f, 0.3f, 0.36f);
            Lamp(c.Lights, 30.5f, -2.2f, 0.28f, 1.8f, false, name: "Staff Rest Lamp");

            DoorSign(c, "sign_records", 28, -4, 'E');
            for (int i = 0; i < 4; i++) F(c, RaycastPropKind.Shelf, 23.1f, -4.55f + i * 0.5f, FaceE, "Record Shelf");
            for (int i = 0; i < 5; i++) F(c, RaycastPropKind.Shelf, 25.3f, -4.55f + i * 0.5f, FaceE, "Record Shelf");
            for (int i = 0; i < 3; i++) F(c, RaycastPropKind.FileCabinet, 26.4f + i * 0.5f, -4.85f, FaceS, "Record Cabinet");
            F(c, RaycastPropKind.Desk, 26.6f, -0.15f, FaceN, "Records Desk");
            Chair(c, 26.6f, -0.62f, FaceS + 25f);
            Paper(c, c.Records.Hospital.TransferRule, 26.5f, -0.18f, DeskTop, "paper_folder", Sheet, 8f);
            HideLocker(c, 23.9f, -0.12f, FaceN, "Records Locker");
            CrateBox(c, 24.3f, -1.4f, 30f, "Record Boxes", false);
            FloorDecal(c, PropTex("decal_papers"), 24.5f, -2.0f, 120f, 0.8f, 0.6f);
            Lamp(c.Lights, 24.4f, -2.6f, 0.24f, 2.0f, true, speed: 4.5f, name: "Records Lamp");

            // ── 채혈실 ──
            DoorSign(c, "sign_blood", 35, -17, 'W');
            F(c, RaycastPropKind.Desk, 37.0f, -14.15f, FaceN, "Blood Draw Desk");
            F(c, RaycastPropKind.Desk, 38.4f, -14.15f, FaceN, "Blood Draw Desk");
            Chair(c, 37.0f, -14.62f, FaceS);
            Chair(c, 38.4f, -14.62f, FaceS + 15f);
            Prop(c, RaycastPropKind.Tray, 38.5f, -14.15f, 0f, "Tube Tray", elevation: DeskTop);
            BloodPack(c, 38.25f, -14.18f, DeskTop + 0.01f, 30f);
            Block(c, "Blood Fridge", 39.72f, -15.4f, FaceW, 0.6f, 0.58f, 1.5f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            F(c, RaycastPropKind.Sink, 38.7f, -17.9f, FaceS, "Blood Room Sink");
            Prop(c, RaycastPropKind.IVStand, 36.5f, -17.4f, 0f, "IV Stand");
            Decor(c, TeamWall("21_warning_biohazard"), 39, -19, 'S', 0f, 0.5f, 0.2f, 0.2f);
            Lamp(c.Lights, 37.8f, -16.0f, 0.3f, 1.9f, false, name: "Blood Room Lamp");

            // ── 검체 검사실 ──
            DoorSign(c, "sign_specimen2", 35, -12, 'W');
            Transform bench = Block(c, "Lab Bench (검사대)", 37.5f, -8.16f, FaceN, 1.8f, 0.65f, 0.9f, PropTex("desk_drawers"),
                PropTex("desk_side"), PropTex("metal_top"));
            Box(bench, "Box_Centrifuge", -0.55f, 0f, 0.36f, 0.36f, 0.9f, 0.26f, MetalC, machine, machine, machine, PropTex("metal_top"));
            Box(bench, "Box_Analyzer", 0.45f, -0.05f, 0.5f, 0.42f, 0.9f, 0.36f, MetalC, PropTex("console_on"), machine, machine, PropTex("metal_top"));
            Chair(c, 37.5f, -8.65f, FaceS);
            Paper(c, c.Records.Hospital.Specimen, 37.65f, -8.2f, 0.91f, "paper_sheet", Sheet, -20f);
            BloodPack(c, 36.95f, -8.25f, 0.91f, 70f);
            Block(c, "Specimen Fridge", 38.8f, -12.86f, FaceS, 0.6f, 0.58f, 1.5f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            F(c, RaycastPropKind.Shelf, 36.1f, -12.4f, FaceE, "Reagent Shelf");
            HideLocker(c, 36.12f, -9.0f, FaceE, "Lab Locker");
            Lamp(c.Lights, 38.0f, -10.5f, 0.3f, 1.9f, false, name: "Specimen Lamp");
            Ambient(c, "Fridge Hum (검체 냉장고)", 38.8f, -12.6f, ProcLoopClip.PowerHum, 0.14f, 3f);

            // ── 주사·처치실 ──
            DoorSign(c, "sign_inject", 35, -6, 'W');
            F(c, RaycastPropKind.Gurney, 37.6f, -6.78f, FaceE, "Treatment Bed");
            Prop(c, RaycastPropKind.IVStand, 36.5f, -6.5f, 0f, "IV Stand");
            Prop(c, RaycastPropKind.Curtain, 38.6f, -5.9f, FaceN, "Treatment Curtain");
            Carve(SupplyCabinet(c, 37.0f, -3.2f, FaceN, true, "Injection Cabinet").gameObject, 0.5f, 0.4f);
            F(c, RaycastPropKind.Sink, 38.9f, -3.1f, FaceN, "Injection Sink");
            Block(c, "Dressing Trolley", 38.0f, -4.5f, FaceW, 0.6f, 0.45f, 0.9f,
                AssetDatabase_Tex("Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/DressingTrolley.png"));
            Prop(c, RaycastPropKind.Tray, 38.0f, -4.5f, 0f, "Syringe Tray", elevation: 0.9f);
            Decor(c, T("notice_wash"), 36, -8, 'S', 0f, 0.42f, 0.26f, 0.26f);
            Lamp(c.Lights, 37.8f, -5.0f, 0.3f, 1.9f, false, name: "Injection Lamp");

            // ── 진료실 1 ──
            DoorSign(c, "sign_room1", 35, -1, 'W');
            ExamRoom(c, -2, "진료실 1", false);
            F(c, RaycastPropKind.Sink, 36.1f, -1.3f, FaceE, "Exam Sink");

            // ── 진료실 2 (메모) ──
            DoorSign(c, "sign_room2", 35, 3, 'W');
            ExamRoom(c, 3, "진료실 2", false);
            Paper(c, c.Records.Hospital.ClinicMemo, 38.0f, 3.16f, DeskTop, "paper_memo", Sheet, 12f);
            HideLocker(c, 39.87f, 3.5f, FaceW, "Exam Locker");
            Decor(c, TeamWall("11_poster_anatomy"), 37, 2, 'S', 0f, 0.36f, 0.32f, 0.42f);

            // ── 진료실 3 (어질러져 있다) ──
            DoorSign(c, "sign_room3", 35, 8, 'W');
            ExamRoom(c, 8, "진료실 3", true);
            F(c, RaycastPropKind.Wheelchair, 36.6f, 11.3f, FaceN + 30f, "Wheelchair (진료실 3)");
            FloorDecal(c, PropTex("decal_papers"), 37.4f, 10.0f, 15f, 0.9f, 0.7f);
            HideLocker(c, 39.87f, 8.5f, FaceW, "Exam Locker");

            // ── 의료기기 준비실: 07이 안에 있다 ──
            DoorSign(c, "sign_prep2", 35, 13, 'W');
            DecorFit(c, T("sign_staff_only"), 35, 15, 'W', 0f, 0.6f, 0.1f);
            F(c, RaycastPropKind.Shelf, 37.0f, 13.09f, FaceS, "Equipment Shelf");
            F(c, RaycastPropKind.Shelf, 38.5f, 13.09f, FaceS, "Equipment Shelf");
            F(c, RaycastPropKind.Stretcher, 37.6f, 15.82f, FaceE, "Spare Stretcher");
            F(c, RaycastPropKind.BigCrate, 39.42f, 14.5f, FaceW, "Equipment Crate");
            FloorDecal(c, PropTex("decal_drag"), 36.6f, 14.4f, 80f, 0.5f, 1.2f);
            Decor(c, TeamWall("25_decal_handprint"), 36, 12, 'S', 0.3f, 0.32f, 0.26f, 0.3f);
            c.H.PrepBurst = Point(c.Points, "Prep Burst (준비실, 07이 나오는 곳)", 37.0f, 14.5f);

            // ── 진료동 관리실: 엘리베이터 호출 ──
            DoorSign(c, "sign_clinic_ctrl", 35, 17, 'W');
            Transform console = Block(c, "Elevator Control Console (엘리베이터 제어반)", 38.8f, 19.77f, FaceN, 1.2f, 0.46f, 0.95f,
                PropTex("console_base"), PropTex("console_side"), PropTex("console_top"));
            ConsoleScreen call = Screen(c, console, 0f, 0.06f, 0.95f, new[] { "call_0", "call_1" }, 38.8f, 19.3f);
            UseSpot callSpot = Use(c, "엘리베이터 호출", 38.8f, 19.4f, "엘리베이터 호출", c.H.Flow.CallElevator, 1.15f, noise: 3f);
            OnUseInt(callSpot, "onUsed", call.Show, 1);
            F(c, RaycastPropKind.CctvDesk, 41.83f, 18.75f, FaceW, "Clinic CCTV Desk");
            Chair(c, 41.3f, 18.75f, FaceE);
            F(c, RaycastPropKind.Desk, 37.2f, 17.15f, FaceS, "Clinic Office Desk");
            Chair(c, 37.2f, 17.62f, FaceN);
            Paper(c, c.Records.Hospital.ControlRule, 37.05f, 17.17f, DeskTop, "paper_clipboard", Sheet, -8f);
            HideLocker(c, 39.3f, 17.13f, FaceS, "Office Locker");
            HideLocker(c, 39.75f, 17.13f, FaceS, "Office Locker");
            F(c, RaycastPropKind.FileCabinet, 36.16f, 19.6f, FaceE, "Office Files");
            Decor(c, Decor2("board_roster"), 38, 16, 'S', 0f, 0.42f, 0.4f, 0.3f);
            Decor(c, TeamWall("17_electrical_panel"), 37, 20, 'N', 0f, 0.45f, 0.26f, 0.32f);
            Lamp(c.Lights, 38.8f, 18.4f, 0.32f, 2.0f, false, name: "Clinic Office Lamp");
            Checkpoint(c, "진료동 관리실 (복도 문)", 36.3f, 18.5f, 0.5f, 1.0f, new Vector2(36.7f, 18.5f), FaceE);
            Checkpoint(c, "진료동 관리실 (직원 통로 문)", 41.5f, 17.3f, 1.0f, 0.5f, new Vector2(41.4f, 17.6f), FaceS);

            // ── 직원 통로 (진료실 뒤) ──
            float[] staffY = { -16.0f, -7.0f, 2.0f, 11.0f };
            for (int i = 0; i < staffY.Length; i++)
                Lamp(c.Lights, 41.5f, staffY[i], 0.24f, 1.8f, i == 1, speed: 6f, name: "Staff Corridor Lamp");
            Prop(c, RaycastPropKind.Pipe, 41.86f, -11.0f, 0f, "Pipe");
            Prop(c, RaycastPropKind.Pipe, 41.86f, 6.0f, 0f, "Pipe");
            FloorDecal(c, PropTex("decal_drag"), 41.5f, 13.0f, 0f, 0.45f, 1.6f);
            Decor(c, TeamWall("24_decal_dried_stain"), 42, 0, 'W', 0f, 0.2f, 0.4f, 0.3f);

            // ── 진행 ──
            Checkpoint(c, "진료동 진입", 30.4f, -20.0f, 0.5f, 2.0f, new Vector2(30.9f, -20.0f), FaceE, c.H.Flow.EnterClinic);
            Waypoints(c, "Clinic",
                new Vector2(31.0f, -20.0f), new Vector2(38.0f, -20.0f), new Vector2(34.0f, -17.0f), new Vector2(34.0f, -12.0f),
                new Vector2(34.0f, -7.0f), new Vector2(34.0f, -1.0f), new Vector2(34.0f, 4.0f), new Vector2(34.0f, 9.0f),
                new Vector2(34.0f, 14.0f), new Vector2(34.0f, 18.5f),
                new Vector2(41.5f, -18.0f), new Vector2(41.5f, -9.0f), new Vector2(41.5f, 1.0f), new Vector2(41.5f, 10.0f),
                new Vector2(31.0f, -16.5f), new Vector2(26.5f, -14.0f), new Vector2(30.9f, -13.0f), new Vector2(30.5f, -2.5f),
                new Vector2(24.3f, -2.5f), new Vector2(37.5f, -16.2f), new Vector2(37.5f, -10.5f), new Vector2(37.5f, -5.2f),
                new Vector2(37.5f, -0.5f), new Vector2(37.5f, 4.8f), new Vector2(37.5f, 9.8f), new Vector2(38.5f, 18.4f),
                new Vector2(29.0f, -9.0f));
        }

        // 진료실: 북쪽 벽 책상(의사), 남쪽 벽 진찰대와 칸막이 커튼. messy면 의자가 넘어지고 침대가 비뚤다.
        private static void ExamRoom(Ctx c, int top, string name, bool messy)
        {
            F(c, RaycastPropKind.Desk, 38.2f, top + 0.15f, FaceS, name + " Desk");
            Transform monitor = Group(c, name + " Monitor", 38.2f, top + 0.15f, FaceS);
            Monitor(monitor, 0.25f, -0.12f, DeskTop, PropTex(messy ? "console_off" : "console_on"));
            if (messy) Chair(c, 37.3f, top + 1.6f, 130f);
            else Chair(c, 38.2f, top + 0.62f, FaceN);
            Chair(c, 37.5f, top + 0.9f, messy ? 250f : FaceE);
            F(c, RaycastPropKind.Gurney, messy ? 37.8f : 37.6f, top + 3.82f, messy ? FaceE + 14f : FaceE, name + " Exam Bed");
            Prop(c, RaycastPropKind.Curtain, 38.6f, top + 3.2f, FaceN, name + " Curtain");
            Decor(c, Decor2("board_xray"), 39, top - 1, 'S', 0f, 0.5f, 0.34f, 0.26f);
            Lamp(c.Lights, 37.8f, top + 2.0f, 0.3f, 1.9f, messy, speed: 5f, name: name + " Lamp");
        }
    }
}
