using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역: 검사·처치부 (설계 x 30~73, y -37~5). 평면과 문은 IntroBuilder.Zone2Map.cs, 그림은 IntroBuilder.Zone2Art.cs,
    // 여러 번 쓰는 소품은 IntroBuilder.Zone2Kit.cs. 이 파일은 진입·검사 대기·영상의학·회복실과 2구역 진행(체크포인트, 07, 배회 지점).
    // 수술부·관제실은 Zone2Surgery.cs, 사무 구역·보관소는 Zone2Staff.cs, 멸균·물류·증축·엘리베이터는 Zone2Deep.cs.
    //
    // 진행 (목표 HUD 없음. 장소와 장치, 기록으로만 알린다):
    //  1. 환자 이송 통로(1구역 번호 문 너머) → 검사 대기실. 처음에는 조용하다.
    //  2. 영상의학·회복실을 지나 중앙 수술 관제실(허브)에 들어서면 회복실 너머에서 무언가 넘어지고 07이 2구역을 돌기 시작한다.
    //  3. 의료진 사무 구역의 기록(H_25 과장 지시서)이 지하 연구 시설(B2)과, 보관소 문을 과장실에서 연다는 것을 알려 준다.
    //  4. 과장실 출입 통제반으로 보관소 문을 연다. 보관소 정리대의 증축 인수 기록(H_27)이 엘리베이터 자리를 알려 준다.
    //  5. 보관소 → 물류 이송 통로 → 증축 복도 → 기계실 → 증축 관제실. 관제실 문은 안쪽 빗장이라 기계실로 돌아 들어간다.
    //  6. 원격 개방 장치를 켜면 제한 구역 철문과 보관소 비상문이 열리고 전용 엘리베이터가 B2에서 올라온다.
    //  7. 올라오는 동안이 첫 추격이다 (UndergroundFlow. ElevatorArrival.onCalled에 IntroBuilder.Zone3.cs가 잇는다).
    //  8. 엘리베이터가 도착하면 문이 열린다. 칸에 타면 문이 닫히고, 안의 B2 버튼으로 3구역(지하)에 내려간다.
    // 열쇠·카드·비밀번호는 없다. 빗장(메인 홀 문, 세척실, 증축 관제실)은 한쪽에서만 풀리는 지름길이다.
    public static partial class IntroBuilder
    {
        // 2구역 밝기 (유니티 좌표 사각형, 바라는 주변 밝기). 먼저 맞는 것을 쓴다. WireHospital이 1구역 것 뒤에 붙인다.
        private static (Rect area, float level)[] Zone2Ambient => new[]
        {
            (URect(30, -11, 43, 5), 0.42f),   // 01 환자 이송 통로 · 검사 대기 · 외래 대기 복도 · 접수 직원실
            (URect(30, -23, 45, -11), 0.36f), // 02 영상의학
            (URect(43, -11, 53, -1), 0.32f),  // 03 중앙 회복실 (커튼 미로)
            (URect(45, -20, 54, -11), 0.28f), // 05 중앙 수술 관제실 (화면 불빛)
            (URect(30, -37, 54, -19), 0.36f), // 04 수술부와 관제실 북쪽 통로
            (URect(53, -17, 65, -1), 0.44f),  // 06 의료진 사무 구역
            (URect(53, -26, 63, -17), 0.28f), // 07 의료 기록 보관소
            (URect(54, -37, 64, -26), 0.32f), // 08 세척·멸균·물류
            (URect(63, -37, 75, -27), 0.2f),  // 09 증축 복도 · 기계실 · 증축 관제실
            (URect(62, -27, 75, -18), 0.24f)  // 09 엘리베이터 홀
        };

        private static void BuildZone2(Ctx c)
        {
            Zone2Front(c);
            Zone2Imaging(c);
            Zone2Recovery(c);
            Zone2Hub(c);
            Zone2Surgery(c);
            Zone2Offices(c);
            Zone2Archive(c);
            Zone2Service(c);
            Zone2Annex(c);
            Zone2Elevator(c);
            Zone2Flow(c);
        }

        #region 01 검사 대기·접수

        private static void Zone2Front(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;

            // ── 외래 대기 복도 (x 31~33, y -4~4) ──
            // 메인 홀 동쪽 문(31,5)에서 북쪽으로 올라간다. 빗장은 이쪽에 걸려 있어 2구역에 들어온 뒤에야 홀로 가는 지름길이 열린다.
            DoorBolt(c, DoorZone2Hall, 1f, "zone2_hall_bolt");
            F(c, RaycastPropKind.Bench, 33.87f, 2.6f, FaceW, "Bench (외래 대기 복도)");
            F(c, RaycastPropKind.Bench, 33.87f, 0.4f, FaceW, "Bench (외래 대기 복도)");
            F(c, RaycastPropKind.Bench, 31.13f, 3.2f, FaceE, "Bench (외래 대기 복도)");
            // 복도 가운데 큰 화분이 곧은 길을 비튼다.
            PlantTall(c, 32.5f, -0.9f, false, true);
            Vending(c, 31.2f, -2.6f, FaceE);
            Bin(c, 33.75f, 4.6f, 0f, false);
            DecorFit(c, T("sign_exam_wing_big"), 32, -5, 'S', 0f, 0.58f, 0.24f, "Sign 검사·처치부 (복도 끝, 큰 글씨)");
            DoorSign(c, "sign_exam_wait", 34, -2, 'W', -0.3f);
            WallPoster(c, "poster_flu", 30, 2, 'E');
            WallPoster(c, "poster_hands", 34, 1, 'W');
            Handrails(c, 'E', new Vector2Int(30, -1), new Vector2Int(30, 0), new Vector2Int(30, 3));
            Lamp(c.Lights, 32.5f, 3.4f, 0.32f, 2.0f, false, name: "Outpatient Corridor Lamp");
            Lamp(c.Lights, 32.5f, 0.2f, 0.28f, 2.0f, true, speed: 3f, name: "Outpatient Corridor Lamp");
            Lamp(c.Lights, 32.5f, -3.2f, 0.3f, 1.9f, false, name: "Outpatient Corridor Lamp");

            // ── 검사 대기실 (x 35~41, y -10~-3) ──
            // 남쪽 벽 앞에 접수 카운터 둘(양 끝으로 안쪽에 드나든다), 그 앞에 남쪽을 보는 대기 의자 줄. 동쪽 벽 문은 회복실, 북쪽 벽 문은 영상의학.
            foreach (float x in new[] { 37.55f, 38.84f })
                F(c, RaycastPropKind.Counter, x, -3.62f, FaceN, "Exam Reception Counter (검사 접수대)");
            DeskThings(c, 37.55f, -3.62f, FaceN, 0.755f, (Thing.Pc, 0.3f), (Thing.Phone, -0.6f));
            DeskThings(c, 38.84f, -3.62f, FaceN, 0.755f, (Thing.PcOff, -0.2f), (Thing.Binders, 0.6f));
            Chair(c, 37.6f, -3.0f, FaceN);
            Chair(c, 38.95f, -3.05f, FaceN + 18f);
            Paper(c, h.ExamDesk, 38.55f, -3.52f, 1.12f, "paper_clipboard", Sheet, 84f);
            DecorFit(c, T("queue_board"), 38, -2, 'N', 0.2f, 0.66f, 0.26f, "Queue Board (번호 안내판)");
            DecorFit(c, T("sign_exam_desk"), 39, -2, 'N', 0.25f, 0.9f, 0.09f);
            DoorSign(c, "sign_desk_staff", 36, -2, 'N', 0.3f);

            foreach (float y in new[] { -5.2f, -6.4f })
            foreach (float x in new[] { 36.2f, 36.97f, 39.0f, 39.77f })
                F(c, RaycastPropKind.WaitingChairs, x, y, FaceS, "Waiting Chairs (검사 대기)");
            F(c, RaycastPropKind.WaitingChairs, 36.2f, -7.6f, FaceS, "Waiting Chairs (검사 대기)");
            F(c, RaycastPropKind.WaitingChairs, 36.97f, -7.6f, FaceS + 6f, "Waiting Chairs (검사 대기, 밀려남)");
            Pillar(c, 40.2f, -8.4f, Surface("wall_er"));
            WaterCooler(c, 41.75f, -9.7f);
            PlantTall(c, 35.3f, -9.7f, true);
            MagazineRack(c, 35.18f, -6.8f, FaceE);
            Wheelchair2(c, 41.4f, -3.0f, FaceN + 30f, "검사 대기실");
            Decor(c, SeonhoArt("clock"), 35, -11, 'S', 0f, 0.78f, 0.15f, 0.15f, null, "Clock (검사 대기실)");
            DecorFit(c, T("sign_to_imaging"), 36, -11, 'S', 0.3f, 0.72f, 0.12f);
            Tv(c, 40, -11, 'S');
            DecorFit(c, T("notice_exam_order"), 41, -11, 'S', 0f, 0.36f, 0.34f);
            DecorFit(c, T("sign_to_recovery"), 41, -11, 'S', 0.1f, 0.8f, 0.1f);
            DecorFit(c, T("bulletin"), 34, -6, 'E', 0f, 0.4f, 0.34f, "Bulletin (검사 대기실)");
            FloorDecal(c, T("blood_steps"), 40.6f, -5.6f, FaceE + 10f, 0.4f, 1.4f);
            Lamp(c.Lights, 37.5f, -8.6f, 0.34f, 2.4f, false, name: "Exam Waiting Lamp");
            Lamp(c.Lights, 40.6f, -6.0f, 0.3f, 2.2f, true, speed: 2.5f, name: "Exam Waiting Lamp");
            Lamp(c.Lights, 38.2f, -3.1f, 0.28f, 1.6f, false, name: "Exam Reception Lamp");
            Ambient(c, "Reception Hum (검사 접수대)", 38.2f, -3.3f, ProcLoopClip.PowerHum, 0.12f, 4f);

            // ── 접수 직원실 (x 36~39, y -1~1): 접수대 뒤 문 ──
            Prop(c, RaycastPropKind.Desk, 37.0f, 1.83f, FaceN, "Reception Staff Desk (접수 직원 책상)");
            Chair(c, 37.0f, 1.4f, FaceS + 12f);
            DeskThings(c, 37.0f, 1.83f, FaceN, DeskTop, (Thing.PcOff, 0.15f), (Thing.Papers, -0.35f));
            F(c, RaycastPropKind.Desk, 39.0f, 1.83f, FaceN, "Reception Staff Desk (접수 직원 책상)");
            DeskThings(c, 39.0f, 1.83f, FaceN, DeskTop, (Thing.Pc, 0.2f), (Thing.Mug, -0.35f));
            Chair(c, 39.0f, 1.35f, FaceS - 20f);
            HideLocker(c, 39.76f, -0.3f, FaceW, "Locker (접수 직원실)");
            F(c, RaycastPropKind.FileCabinet, 36.25f, -0.6f, FaceE, "File Cabinet (접수 직원실)");
            Bookcase(c, Case.Binders, 36.19f, 0.95f, FaceE);
            Lamp(c.Lights, 38.0f, 0.5f, 0.28f, 1.7f, false, name: "Reception Staff Lamp");
        }

        #endregion

        #region 02 영상의학

        private static void Zone2Imaging(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D dark = PropTex("metal_dark");

            // ── 영상 검사 준비실 (x 35~44, y -13~-12): 대기실 북쪽 문 ──
            // 길게 트인 방이라 들것·휠체어·선반으로 가운데를 굽힌다.
            F(c, RaycastPropKind.Desk, 39.6f, -12.85f, FaceS, "Imaging Nurse Desk (영상 검사 준비실)");
            DeskThings(c, 39.6f, -12.85f, FaceS, DeskTop, (Thing.Pc, 0.2f), (Thing.Papers, -0.3f));
            Chair(c, 39.6f, -12.35f, FaceN);
            F(c, RaycastPropKind.Gurney, 40.6f, -11.17f, FaceE, "Gurney (영상 검사 준비실)");
            F(c, RaycastPropKind.Gurney, 43.25f, -11.62f, FaceE + 25f, "Gurney (영상 검사 준비실, 비스듬히)");
            Wheelchair2(c, 36.2f, -11.3f, FaceN - 20f, "영상 검사 준비실");
            F(c, RaycastPropKind.Shelf, 44.8f, -11.4f, FaceW, "Supply Shelf (영상 검사 준비실)", T("shelf_medical"));
            Bin(c, 35.25f, -12.8f, 0f, true);
            DoorSign(c, "sign_imaging", 36, -11, 'N', 0.3f);
            DecorFit(c, T("sign_img_prep"), 40, -11, 'N', 0f, 0.74f, 0.11f);
            DoorSign(c, "sign_xray", 36, -14, 'S', 0.3f);
            DoorSign(c, "sign_xray_warn", 38, -14, 'S', -0.3f);
            DoorSign(c, "sign_ct", 41, -14, 'S', 0.3f);
            DoorSign(c, "sign_hub", 45, -12, 'W', -0.3f);
            DoorSign(c, "sign_dress", 34, -13, 'E', 0.3f);
            Lamp(c.Lights, 36.8f, -12.0f, 0.28f, 1.9f, false, name: "Imaging Prep Lamp");
            Lamp(c.Lights, 40.0f, -12.0f, 0.24f, 1.9f, true, speed: 3.5f, name: "Imaging Prep Lamp");
            Lamp(c.Lights, 43.6f, -12.0f, 0.26f, 1.8f, false, name: "Imaging Prep Lamp");

            // ── 환자 탈의실 (x 30~33, y -13~-12) ──
            // 서쪽 벽 환기구 앞(x 30~30.75)은 비워 둔다.
            for (int i = 0; i < 5; i++)
            {
                float x = 30.95f + i * 0.22f;
                if (i == 3) HideLocker(c, x, -11.13f, FaceN, "Locker (환자 탈의실)");
                else Locker(c, x, -11.13f, FaceN, false, "Locker (환자 탈의실)");
            }
            F(c, RaycastPropKind.Bench, 30.7f, -12.45f, FaceE, "Bench (환자 탈의실)");
            CurtainRun(c, "탈의 칸", 32.8f, -13f, 32.8f, -12.1f, 1);
            CoatRack(c, 33.55f, -12.7f);
            Hamper(c, 32.4f, -11.2f, FaceN);
            Lamp(c.Lights, 32.0f, -12.0f, 0.24f, 1.8f, true, speed: 2.5f, name: "Dressing Lamp (영상)");

            // ── MRI 검사실 (x 30~34, y -19~-15): 탈의실 북쪽 문. 장비는 동쪽을 보고, 촬영대가 조종실 창 아래로 뻗는다. ──
            MriScanner(c, 31.25f, -16.9f, FaceE);
            F(c, RaycastPropKind.Gurney, 33.6f, -15.0f, FaceN + 12f, "Gurney (MRI 앞, 보호대 달린 이송 침대)");
            F(c, RaycastPropKind.Shelf, 34.8f, -18.4f, FaceW, "Coil Shelf (코일 선반)", T("shelf_medical"));
            FloorDecal(c, T("blood_drag"), 32.9f, -16.2f, FaceE - 30f, 0.36f, 1.6f);
            DoorSign(c, "sign_mri", 30, -14, 'S', 0.3f);
            DoorSign(c, "sign_mri_warn", 32, -14, 'S', -0.3f);
            DecorFit(c, T("notice_mri"), 33, -14, 'S', 0f, 0.36f, 0.34f);
            Lamp(c.Lights, 32.6f, -16.6f, 0.22f, 2.2f, true, speed: 2f, name: "MRI Lamp");
            Ambient(c, "MRI Cold Head (MRI 냉각 펌프)", 31.0f, -16.9f, ProcLoopClip.PowerHum, 0.26f, 6f);

            // ── X선 촬영실 (x 36~38, y -18~-15) ──
            Transform table = Group(c, "X-ray Table (X선 촬영대)", 37.5f, -16.4f, FaceN);
            Box(table, "Box_Base", 0f, 0f, 0.5f, 1.5f, 0f, 0.62f, WhiteC, T("mri_side"), T("mri_side"), T("mri_side"), dark);
            Box(table, "Box_Top", 0f, 0f, 0.8f, 2.1f, 0.62f, 0.08f, WhiteC, T("scan_table_side"), T("scan_table_side"), T("scan_table_side"),
                PropTex("sheet_top"));
            Solid(table, 0.8f, 2.1f);
            Carve(table.gameObject, 0.8f, 2.1f);
            Transform tube = Group(c, "X-ray Tube (천장 X선관)", 37.5f, -16.7f, FaceS);
            Box(tube, "Box_Column", 0f, 0f, 0.1f, 0.1f, 1.55f, CeilingM - 1.55f, MetalC, PropTex("metal_top"), PropTex("metal_top"), PropTex("metal_top"));
            Box(tube, "Box_Tube", 0f, 0f, 0.46f, 0.28f, 1.3f, 0.25f, WhiteC, T("xray_tube"), T("xray_tube"), T("mri_side"), T("mri_side"));
            Transform bucky = Group(c, "Wall Bucky (벽 촬영대)", 36.65f, -17.93f, FaceS);
            Box(bucky, "Box_Post", -0.32f, -0.02f, 0.1f, 0.1f, 0f, 2.0f, MetalC, PropTex("metal_top"), PropTex("metal_top"), PropTex("metal_top"));
            Box(bucky, "Box_Detector", 0f, 0f, 0.46f, 0.12f, 0.2f, 1.6f, WhiteC, T("xray_bucky"), dark, T("mri_side"), T("mri_side"));
            CoatRack(c, 38.75f, -14.35f);
            Lamp(c.Lights, 37.5f, -15.4f, 0.26f, 1.8f, false, name: "X-ray Lamp");

            // ── CT 검사실 (x 40~43, y -19~-15): 장비는 서쪽을 보고, 촬영대가 조종실 창 아래로 뻗는다 ──
            CtScanner(c, 43.1f, -17.0f, FaceW);
            Prop(c, RaycastPropKind.IVStand, 41.3f, -17.6f, 0f, "Contrast Injector (조영제 주입기)");
            Bookcase(c, Case.Medical, 40.2f, -15.0f, FaceE);
            FloorDecal(c, T("blood_drops"), 42.0f, -16.2f, 20f, 0.4f, 0.4f);
            Lamp(c.Lights, 42.0f, -16.0f, 0.24f, 2.0f, true, speed: 4f, name: "CT Lamp");
            Ambient(c, "CT Gantry Hum (CT 장비)", 43.1f, -17.0f, ProcLoopClip.PowerHum, 0.14f, 4f);

            // ── 영상 조종실 (x 31~43, y -22~-21): 환자 이송 복도 쪽 문(37,-23). 두 장비를 관찰창으로 내려다본다 ──
            ClearWindow(c, "MRI 조종실", 32, -20, 33, -20, "wall_tile", "wall_tile");
            ClearWindow(c, "CT 조종실", 41, -20, 42, -20, "wall_tile", "wall_tile");
            F(c, RaycastPropKind.Desk, 33.0f, -20.16f, FaceN, "MRI Console Desk (MRI 조종대)");
            Transform mri = Group(c, "MRI Console Screens", 33.0f, -20.16f, FaceN);
            Monitor(mri, -0.32f, -0.17f, DeskTop, T("monitor_mri"), "Monitor (MRI)");
            Box(mri, "Box_Keyboard", -0.2f, 0.06f, 0.42f, 0.14f, DeskTop, 0.025f, DarkC, dark, dark, dark, dark);
            Chair(c, 33.0f, -20.62f, FaceS);
            F(c, RaycastPropKind.Desk, 31.15f, -21.0f, FaceE, "Reading Desk (판독 책상)");
            DeskThings(c, 31.15f, -21.0f, FaceE, DeskTop, (Thing.PcOff, -0.2f), (Thing.Papers, 0.25f));
            Paper(c, h.Imaging, 31.2f, -20.8f, DeskTop, "paper_sheet", Sheet, 62f);
            Chair(c, 31.6f, -21.1f, FaceW + 25f);
            F(c, RaycastPropKind.Shelf, 36.0f, -21.09f, FaceN, "Film Shelf (필름 선반)", T("shelf_binders"));
            Prop(c, RaycastPropKind.Desk, 42.0f, -20.16f, FaceN, "CT Console Desk (CT 조종대)");
            Transform ct = Group(c, "CT Console Screens", 42.0f, -20.16f, FaceN);
            Monitor(ct, 0.3f, -0.17f, DeskTop, T("monitor_ct"), "Monitor (CT)");
            Box(ct, "Box_Keyboard", 0.18f, 0.06f, 0.42f, 0.14f, DeskTop, 0.025f, DarkC, dark, dark, dark, dark);
            Chair(c, 42.0f, -20.62f, FaceS - 15f);
            DoorSign(c, "sign_img_ctrl", 36, -23, 'N', 0.3f);
            Lamp(c.Lights, 32.5f, -21.1f, 0.22f, 1.8f, false, name: "Imaging Control Lamp");
            Lamp(c.Lights, 42.0f, -21.1f, 0.2f, 1.8f, true, speed: 3f, name: "Imaging Control Lamp");
            Lamp(c.Lights, 33.0f, -20.4f, 0.14f, 0.9f, false, false, name: "MRI Console Glow");
            Lamp(c.Lights, 42.0f, -20.4f, 0.12f, 0.9f, false, false, name: "CT Console Glow");
            Ambient(c, "Console Hum (영상 조종실)", 37.5f, -21.5f, ProcLoopClip.PowerHum, 0.12f, 5f);
        }

        #endregion

        #region 03 중앙 회복실 (커튼 미로)

        // 회복실 (x 43~51, y -10~-2). 북쪽 벽과 남쪽 벽에 머리를 붙인 침대 줄, 가운데 등을 맞댄 침대 넷(가스 벽), 서쪽에 간호 데스크.
        // 칸마다 천장 레일 커튼이 쳐 있거나(지나갈 수 없고 너머가 보이지 않는다), 반쯤 쳐 있거나(걷을 수 없다), 걷혀 있다.
        // 쳐 있는 커튼은 F로 걷고 칠 수 있다. 커튼은 소리를 막지 않는다: 닫힌 칸 안에서 심전도가 울린다.
        // 북쪽 관찰창 둘(47,-11)(51,-11)로 관제실에서 북쪽 침대 칸이 들여다보인다.
        private static readonly (float x0, float y0, float x1, float y1, int state)[] RecoveryCurtains =
        {
            // 북쪽 줄 칸막이와 앞 커튼 (칸: x 43~45, 45~47, 47~49 | 관제실 문 통로 49~50 | 50~52)
            (45, -10, 45, -8, 0), (47, -10, 47, -8, 1), (49, -10, 49, -8, 0), (50, -10, 50, -8, 0),
            (43, -8, 45, -8, 1), (45, -8, 47, -8, 0), (47, -8, 49, -8, 2), (50, -8, 52, -8, 0),
            // 남쪽 줄 (칸: x 43~45, 45~47, 47~49, 49~51 | 휴게실 문 통로 51~52)
            (45, -3, 45, -1, 2), (47, -3, 47, -1, 0), (49, -3, 49, -1, 1), (51, -3, 51, -1, 0),
            (43, -3, 45, -3, 0), (45, -3, 47, -3, 2), (47, -3, 49, -3, 0), (49, -3, 51, -3, 1),
            // 가운데 섬 (x 46~50, y -6.9~-4.1): 앞 커튼, 가운데 칸막이, 양 끝
            (46, -6.9f, 48, -6.9f, 0), (48, -6.9f, 50, -6.9f, 2), (46, -4.1f, 48, -4.1f, 1), (48, -4.1f, 50, -4.1f, 0),
            (48, -6.9f, 48, -5.6f, 0), (48, -5.4f, 48, -4.1f, 2),
            (46, -6.9f, 46, -5.6f, 2), (46, -5.4f, 46, -4.1f, 0), (50, -6.9f, 50, -5.6f, 1), (50, -5.4f, 50, -4.1f, 2),
            // 통로를 가로지른 커튼: 동쪽 통로 가운데(반쯤), 남쪽 통로 서쪽 끝(쳐 있음)
            (50, -5.5f, 52, -5.5f, 1), (46, -4.1f, 46, -3, 0)
        };

        private static void Zone2Recovery(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;

            // ── 침대 ──
            float north = -10f + 0.53f, south = -1f - 0.525f;
            string[] northTags = { "N1", "N2", "N3", "N4" };
            float[] northX = { 44f, 46f, 48f, 51f };
            for (int i = 0; i < 4; i++) Bed(c, northX[i], north, FaceS, "Bed 회복실 " + northTags[i]);
            float[] southX = { 44f, 46f, 48f, 50f };
            for (int i = 0; i < 4; i++) Bed(c, southX[i], south, FaceN, "Bed 회복실 S" + (i + 1), i == 1);
            Bed(c, 47f, -6.125f, FaceN, "Bed 회복실 섬 NW");
            Bed(c, 49f, -6.125f, FaceN, "Bed 회복실 섬 NE", true);
            Bed(c, 47f, -4.875f, FaceS, "Bed 회복실 섬 SW");
            Bed(c, 49f, -4.875f, FaceS, "Bed 회복실 섬 SE");

            // 섬 가운데 의료 가스 벽 (침대 머리를 맞댄다)
            Transform spine = Group(c, "Recovery Gas Wall (회복실 가운데 의료 가스 벽)", 48f, -5.5f, FaceN);
            Box(spine, "Box_Wall", 0f, 0f, 8.3f, 0.36f, 0f, 1.45f, WhiteC, T("headwall"), T("headwall"), PropTex("metal_dark"), PropTex("metal_top"));
            Solid(spine, 8.3f, 0.36f);
            Carve(spine.gameObject, 8.3f, 0.36f);

            // 벽 머리맡 가스 레일 (관찰창 앞 침대는 뺀다)
            foreach (int x in new[] { 44, 46 })
                Decor(c, T("headwall"), x, -11, 'S', -0.5f, 0.6f, 0.6f, 0.13f, null, "Headwall 회복실 북쪽");
            foreach (int x in new[] { 44, 46, 48, 50 })
                Decor(c, T("headwall"), x, -1, 'N', -0.5f, 0.6f, 0.6f, 0.13f, null, "Headwall 회복실 남쪽");

            // 감시 장치·수액 걸이. 북쪽 동쪽 끝 칸(N4)만 심전도가 살아 있다.
            BedMonitor(c, 44.42f, -9.75f, FaceS, false);
            BedMonitor(c, 48.42f, -9.75f, FaceS, false);
            BedMonitor(c, 51.42f, -9.75f, FaceS, true);
            BedMonitor(c, 50.42f, -1.3f, FaceN, false);
            BedMonitor(c, 47.42f, -6.4f, FaceN, false);
            Prop(c, RaycastPropKind.IVStand, 43.58f, -9.7f, 0f, "IV Stand (회복실)");
            Prop(c, RaycastPropKind.IVStand, 45.6f, -1.4f, 0f, "IV Stand (회복실)");
            Prop(c, RaycastPropKind.IVStand, 49.4f, -4.5f, 0f, "IV Stand (회복실)");
            Prop(c, RaycastPropKind.IVStand, 46.55f, -9.2f, 0f, "IV Stand (회복실, 쓰러질 듯)");

            // ── 커튼 ──
            for (int i = 0; i < RecoveryCurtains.Length; i++)
            {
                var (x0, y0, x1, y1, state) = RecoveryCurtains[i];
                CurtainRun(c, "회복실 " + (i + 1), x0, y0, x1, y1, state, i % 3 != 1);
            }

            // ── 간호 데스크 (서쪽, 대기실 문(42,-6) 바로 안) ──
            F(c, RaycastPropKind.Counter, 45.2f, -5.5f, FaceE, "Recovery Nurse Counter (회복실 간호 데스크)");
            DeskThings(c, 45.2f, -5.5f, FaceE, 0.755f, (Thing.Pc, -0.3f), (Thing.Papers, 0.35f));
            Chair(c, 44.72f, -5.25f, FaceE);
            F(c, RaycastPropKind.Desk, 43.15f, -7.3f, FaceE, "Charting Desk (회복실 기록 책상)");
            DeskThings(c, 43.15f, -7.3f, FaceE, DeskTop, (Thing.PcOff, 0.18f), (Thing.Mug, -0.25f));
            Paper(c, h.RecoveryNote, 43.2f, -7.05f, DeskTop, "paper_clipboard", Sheet, 71f);
            Chair(c, 43.62f, -7.3f, FaceW + 20f);
            CrashCart(c, 43.25f, -4.3f, FaceE);
            BloodPack(c, 43.25f, -4.3f, 0.99f, 50f);
            SupplyCabinet(c, 43.25f, -3.4f, FaceE, true, "Supply Cabinet (회복실)");
            DecorFit(c, T("notice_recovery"), 42, -8, 'E', 0f, 0.36f, 0.34f);
            Decor(c, SeonhoArt("clock"), 42, -4, 'E', 0f, 0.78f, 0.15f, 0.15f, null, "Clock (회복실)");
            DoorSign(c, "sign_recovery2", 42, -7, 'W', 0.3f);
            Wheelchair2(c, 51.2f, -4.4f, FaceW + 10f, "회복실 동쪽 통로");

            // 닫힌 칸 안의 흔적: N2 바닥의 핏자국, S3 시트 위 시신 가방과 고인 피, 남쪽 줄로 끌려간 자국
            FloorDecal(c, T("blood_smear"), 46.1f, -8.55f, 30f, 0.6f, 0.5f);
            Prop(c, RaycastPropKind.BodyBag, 48f, south + 0.05f, FaceN, "Body Bag (회복실 S3 침대 위)", elevation: 0.62f);
            FloorDecal(c, T("blood_pool"), 48.45f, -2.6f, 0f, 0.6f, 0.5f);
            FloorDecal(c, T("blood_drag"), 49.6f, -3.9f, FaceE + 75f, 0.36f, 1.8f);
            BloodPack(c, 44.6f, -2.4f, 0f, 120f);

            Lamp(c.Lights, 44.3f, -5.5f, 0.32f, 2.2f, false, name: "Recovery Nurse Lamp");
            Lamp(c.Lights, 47.5f, -9.0f, 0.2f, 2.0f, true, speed: 3f, name: "Recovery Lamp");
            Lamp(c.Lights, 48.0f, -2.2f, 0.2f, 2.0f, false, name: "Recovery Lamp");
            Lamp(c.Lights, 51.0f, -5.5f, 0.18f, 1.8f, true, speed: 6f, name: "Recovery Lamp");
            Lamp(c.Lights, 48.0f, -5.5f, 0.15f, 1.6f, false, name: "Recovery Island Lamp");
            Ambient(c, "ECG Beep (회복실 N4 닫힌 칸)", 51.4f, -9.6f, ProcLoopClip.MonitorBeep, 0.3f, 6f);
            Ambient(c, "Recovery Air (회복실 환기구)", 47.5f, -5.5f, ProcLoopClip.AirVent, 0.16f, 7f);
        }

        #endregion

        #region 진행

        private static void Zone2Flow(Ctx c)
        {
            // 07은 관제실에 처음 들어서면 회복실 동쪽 통로에서 깨어난다. 관제실 남쪽 유리문 너머, 커튼 사이다.
            c.H.Zone2Wake = Point(c.Points, "Zone2 Wake (07이 깨어나는 곳)", 51.0f, -7.2f);

            // 깨어나는 자리: 관제실과 관제실을 거치지 않고 들어갈 수 있는 곳 (회복실 ↔ 휴게실 문, 환풍구로 내려오는 수술부)
            WakeCue(c, "중앙 수술 관제실", 46.2f, -18.8f, 52.8f, -12.2f);
            WakeCue(c, "관제실 북쪽 통로", 49f, -24f, 50f, -19.5f);
            WakeCue(c, "의료진 휴게실", 53f, -4f, 60f, -1f);
            WakeCue(c, "의료진 복도", 54f, -13f, 60f, -5f);
            WakeCue(c, "수술 전 대기실", 31f, -26f, 35f, -23f);
            WakeCue(c, "손 세척실", 31f, -30f, 35f, -27f);
            WakeCue(c, "의료진 전용 복도", 31f, -33f, 54f, -31f);

            Checkpoint(c, "2구역 입구 (검사 대기실)", 35.5f, -7.5f, 0.6f, 1.0f, new Vector2(35.7f, -7.5f), FaceE);
            Checkpoint(c, "외래 대기 복도", 32.5f, 4.2f, 1.0f, 0.6f, new Vector2(32.5f, 3.8f), FaceN);
            Checkpoint(c, "중앙 수술 관제실", 47.0f, -12.5f, 0.6f, 0.8f, new Vector2(47.2f, -12.5f), FaceE);
            Checkpoint(c, "환자 이송 복도", 49.5f, -21.5f, 1.0f, 0.6f, new Vector2(49.5f, -21.0f), FaceN);
            Checkpoint(c, "의료진 전용 복도", 33.5f, -31.5f, 0.6f, 1.0f, new Vector2(33.5f, -31.5f), FaceE);
            Checkpoint(c, "의료진 구역", 55.0f, -12.5f, 0.6f, 1.0f, new Vector2(55.0f, -12.5f), FaceE);
            Checkpoint(c, "의료 기록 보관소", 55.5f, -17.6f, 1.0f, 0.6f, new Vector2(55.5f, -17.8f), FaceN);
            Checkpoint(c, "물류 이송 통로", 61.5f, -26.6f, 1.0f, 0.6f, new Vector2(61.5f, -27.0f), FaceN);
            Checkpoint(c, "증축 복도", 64.6f, -35.0f, 0.6f, 1.0f, new Vector2(64.7f, -35.0f), FaceE);
            Checkpoint(c, "증축 관제실", 71.5f, -30.4f, 1.0f, 0.6f, new Vector2(71.5f, -30.0f), FaceS);

            // 2구역 배회 지점 (zone2Area 안, 엘리베이터 홀과 증축 구역은 뺀다)
            Waypoints(c, "Zone2",
                // 검사 대기·외래 복도·접수 직원실
                new Vector2(38.0f, -8.8f), new Vector2(41.0f, -4.8f), new Vector2(35.8f, -4.5f), new Vector2(32.5f, -2.5f),
                new Vector2(32.5f, 1.5f), new Vector2(38.0f, 0.4f), new Vector2(32.0f, -8.0f),
                // 영상의학
                new Vector2(36.5f, -12.3f), new Vector2(41.5f, -12.3f), new Vector2(44.2f, -12.6f), new Vector2(31.5f, -12.4f),
                new Vector2(33.3f, -17.6f), new Vector2(37.5f, -14.8f), new Vector2(41.0f, -15.5f), new Vector2(33.5f, -21.3f),
                new Vector2(37.5f, -21.5f), new Vector2(41.5f, -21.3f),
                // 회복실
                new Vector2(44.2f, -6.6f), new Vector2(47.5f, -7.5f), new Vector2(51.0f, -7.0f), new Vector2(51.0f, -3.6f),
                new Vector2(47.5f, -3.5f), new Vector2(49.5f, -9.0f),
                // 관제실
                new Vector2(47.0f, -17.5f), new Vector2(52.0f, -17.5f), new Vector2(47.0f, -13.4f), new Vector2(52.0f, -13.4f),
                new Vector2(49.5f, -22.0f),
                // 수술부
                new Vector2(33.0f, -24.5f), new Vector2(38.0f, -23.5f), new Vector2(44.5f, -23.5f), new Vector2(48.5f, -24.5f),
                new Vector2(52.2f, -24.5f), new Vector2(38.5f, -26.3f), new Vector2(37.0f, -29.4f), new Vector2(47.5f, -30.3f),
                new Vector2(51.5f, -27.2f), new Vector2(43.5f, -29.5f), new Vector2(43.5f, -26.5f), new Vector2(32.6f, -28.3f),
                new Vector2(32.0f, -31.5f), new Vector2(39.5f, -31.5f), new Vector2(46.0f, -32.5f), new Vector2(52.5f, -32.5f),
                new Vector2(48.5f, -34.6f),
                // 사무 구역
                new Vector2(56.5f, -12.5f), new Vector2(59.5f, -10.0f), new Vector2(59.5f, -6.5f), new Vector2(55.8f, -15.3f),
                new Vector2(62.0f, -11.5f), new Vector2(62.0f, -8.8f), new Vector2(56.0f, -8.5f), new Vector2(55.5f, -2.8f),
                new Vector2(58.8f, -2.4f), new Vector2(62.0f, -2.6f),
                // 보관소·멸균·물류
                new Vector2(56.0f, -18.0f), new Vector2(61.3f, -18.2f), new Vector2(58.0f, -19.9f), new Vector2(58.5f, -21.5f),
                new Vector2(55.0f, -23.0f), new Vector2(59.5f, -24.6f), new Vector2(61.5f, -28.0f), new Vector2(61.5f, -33.0f),
                new Vector2(57.0f, -29.5f), new Vector2(57.5f, -33.5f));
        }

        #endregion
    }
}
