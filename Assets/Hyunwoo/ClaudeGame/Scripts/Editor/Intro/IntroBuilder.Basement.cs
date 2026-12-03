using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 지하 연구시설. 지상과 떨어진 곳(설계 x 50~)에 짓고 엘리베이터가 플레이어를 옮긴다. 좌표는 B(u, v) = (50 + u, -18 + v).
    // B2 홀 → 보안 출입문 → 연구동 복도(사무실·회의실·기록 보관실 | 실험 준비실·연구실·장비 보관실) → 수용 구역 고리.
    // 고리 안쪽에 관찰실·수용실 A·B·C·세척실·처리실. 남쪽 수용실 C(불 꺼진 방) 앞에서 07이 나온다.
    // 고리 동쪽 회수 통로 → 내부 조종실(회수 장치) → 설비 통로 → 중앙 제어 설비실(최종 장치, 차단기, 비상 정지 레버).
    public static partial class IntroBuilder
    {
        private static int WX(int u) => BasementX + u;
        private static int WY(int v) => BasementY + v;

        private static void BuildBasement(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");
            Texture2D machine = PropTex("machine_side");

            // ── 엘리베이터 (지하) ──
            Decor(c, T("elev_panel"), WX(1), WY(25), 'E', 0.2f, 0.4f, 0.16f, 0.26f, name: "Elevator Panel (지하)");
            Lamp(c.Lights, BU(3.0f), BV(25.0f), 0.2f, 1.1f, false, name: "Elevator Car Lamp (지하)");

            // ── B2 엘리베이터 홀: 경비 책상 ──
            DecorFit(c, T("sign_b2"), WX(9), WY(21), 'S', 0f, 0.7f, 0.2f);
            DecorFit(c, T("sign_staff_only"), WX(6), WY(21), 'S', 0f, 0.74f, 0.1f);
            Decor(c, TeamWall("16_emergency_light"), WX(5), WY(27), 'N', 0f, 0.8f, 0.2f, 0.1f);
            F(c, RaycastPropKind.CctvDesk, BU(10.83f), BV(24.2f), FaceW, "B2 Guard Desk");
            Chair(c, BU(10.3f), BV(24.2f), FaceE);
            Paper(c, c.Records.Hospital.B2Log, BU(10.78f), BV(23.9f), 0.765f, "paper_clipboard", Sheet, 85f);
            BloodPack(c, BU(10.8f), BV(24.55f), 0.77f, 10f);
            F(c, RaycastPropKind.Bench, BU(8.0f), BV(26.89f), FaceN, "B2 Bench");
            HideLocker(c, BU(5.12f), BV(22.6f), FaceE, "B2 Locker");
            Prop(c, RaycastPropKind.Pipe, BU(10.86f), BV(22.14f), 0f, "Pipe");
            Lamp(c.Lights, BU(8.0f), BV(24.5f), 0.3f, 2.2f, false, name: "B2 Hall Lamp");
            c.H.BasementCheckpoint = Point(c.Points, "Basement Checkpoint (B2 홀)", BU(7.5f), BV(24.0f), FaceN);
            Ambient(c, "B2 Air (지하 환기)", BU(8.0f), BV(23.0f), ProcLoopClip.AirVent, 0.22f, 6f);

            // ── 연구동 복도 ──
            foreach (float v in new[] { 19.5f, 15.0f, 10.5f, 6.0f })
                Lamp(c.Lights, BU(8.0f), BV(v), 0.3f, 2.2f, v == 10.5f, speed: 3f, name: "Lab Corridor Lamp");
            Lamp(c.Lights, BU(11.5f), BV(2.5f), 0.3f, 2.2f, false, name: "Lab North Corridor Lamp");
            Lamp(c.Lights, BU(19.0f), BV(2.5f), 0.26f, 2.2f, true, speed: 2.4f, name: "Lab North Corridor Lamp");
            Lamp(c.Lights, BU(25.5f), BV(2.5f), 0.26f, 2.2f, false, name: "Lab North Corridor Lamp");
            Cart(c, BU(7.3f), BV(14.0f), FaceN, "Lab Cart", true);
            Prop(c, RaycastPropKind.Drum, BU(8.72f), BV(8.4f), 0f, "Drum");
            Decor(c, TeamWall("13_vent"), WX(9), WY(14), 'W', 0f, 0.7f, 0.22f, 0.16f);
            DecorFit(c, T("sign_to_hold"), WX(14), WY(1), 'S', 0f, 0.74f, 0.12f);
            Decor(c, TeamWall("23_warning_subject_isolation"), WX(16), WY(1), 'S', 0f, 0.48f, 0.24f, 0.24f);
            FloorDecal(c, PropTex("decal_drag"), BU(8.0f), BV(12.0f), 5f, 0.45f, 1.5f);
            Ambient(c, "Lab Hum (연구동 전원)", BU(8.0f), BV(10.0f), ProcLoopClip.PowerHum, 0.14f, 6f);

            // ── 연구원 사무실 ──
            DoorSign(c, "sign_lab_office", WX(6), WY(16), 'E');
            F(c, RaycastPropKind.Desk, BU(2.0f), BV(15.15f), FaceS, "Researcher Desk");
            F(c, RaycastPropKind.Desk, BU(3.7f), BV(15.15f), FaceS, "Researcher Desk");
            Monitor(Group(c, "Researcher Monitor", BU(3.7f), BV(15.15f), FaceS), 0.2f, -0.12f, DeskTop, PropTex("console_off"));
            Chair(c, BU(2.0f), BV(15.62f), FaceN);
            Chair(c, BU(3.7f), BV(15.7f), FaceN + 30f);
            Paper(c, c.Records.Hospital.StopReport, BU(1.85f), BV(15.18f), DeskTop, "paper_form", Sheet, 6f);
            F(c, RaycastPropKind.FileCabinet, BU(1.4f), BV(19.85f), FaceN, "Office Files");
            F(c, RaycastPropKind.FileCabinet, BU(1.9f), BV(19.85f), FaceN, "Office Files");
            HideLocker(c, BU(4.6f), BV(19.87f), FaceN, "Office Locker");
            Decor(c, Decor2("board_whiteboard"), WX(3), WY(14), 'S', 0f, 0.45f, 0.5f, 0.3f);
            Lamp(c.Lights, BU(3.0f), BV(17.5f), 0.28f, 2.0f, false, name: "Researcher Office Lamp");

            // ── 회의실 ──
            DoorSign(c, "sign_meeting", WX(6), WY(10), 'E');
            Block(c, "Meeting Table", BU(3.0f), BV(11.5f), FaceE, 2.6f, 1.1f, 0.74f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Chair(c, BU(2.42f), BV(11.0f), FaceE);
            Chair(c, BU(2.42f), BV(12.0f), FaceE + 12f);
            Chair(c, BU(3.58f), BV(11.0f), FaceW);
            Chair(c, BU(3.62f), BV(12.1f), FaceW - 20f);
            Paper(c, c.Records.Hospital.Agreement, BU(3.0f), BV(11.3f), 0.75f, "paper_folder", Sheet, 90f);
            Decor(c, Decor2("board_whiteboard"), WX(3), WY(8), 'S', 0f, 0.4f, 0.7f, 0.42f);
            Lamp(c.Lights, BU(3.0f), BV(11.5f), 0.28f, 2.2f, false, name: "Meeting Room Lamp");

            // ── 기록 보관실 ──
            DoorSign(c, "sign_archive2", WX(6), WY(4), 'E');
            for (int i = 0; i < 8; i++) F(c, RaycastPropKind.Shelf, BU(1.09f), BV(3.3f + i * 0.5f), FaceE, "Archive Shelf");
            for (int i = 0; i < 6; i++) F(c, RaycastPropKind.Shelf, BU(3.2f), BV(3.5f + i * 0.5f), FaceE, "Archive Shelf");
            F(c, RaycastPropKind.Desk, BU(4.6f), BV(7.85f), FaceN, "Archive Desk");
            Chair(c, BU(4.6f), BV(7.38f), FaceS);
            Paper(c, c.Records.Hospital.SubjectTable, BU(4.5f), BV(7.82f), DeskTop, "paper_sheet", Sheet, -14f);
            HideLocker(c, BU(5.88f), BV(3.4f), FaceW, "Archive Locker");
            CrateBox(c, BU(2.3f), BV(7.5f), 15f, "Archive Boxes", false);
            Lamp(c.Lights, BU(3.5f), BV(5.5f), 0.24f, 2.0f, true, speed: 4f, name: "Archive Lamp");

            // ── 실험 준비실 ──
            DoorSign(c, "sign_prep_lab", WX(9), WY(17), 'W');
            Block(c, "Prep Bench (준비대)", BU(14.84f), BV(18.0f), FaceW, 2.4f, 0.65f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"),
                PropTex("metal_top"));
            Paper(c, c.Records.Hospital.BloodStudy, BU(14.82f), BV(17.4f), 0.91f, "paper_sheet", Sheet, 75f);
            BloodPack(c, BU(14.85f), BV(18.45f), 0.91f, 95f);
            F(c, RaycastPropKind.Sink, BU(12.2f), BV(16.1f), FaceS, "Prep Sink");
            Block(c, "Prep Fridge", BU(11.0f), BV(16.16f), FaceS, 0.6f, 0.6f, 1.5f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            Block(c, "Prep Trolley", BU(12.0f), BV(19.6f), FaceN, 0.6f, 0.45f, 0.9f,
                AssetDatabase_Tex("Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/DressingTrolley.png"));
            Prop(c, RaycastPropKind.IVStand, BU(13.2f), BV(20.4f), 0f, "IV Stand");
            Decor(c, TeamWall("21_warning_biohazard"), WX(13), WY(15), 'S', 0f, 0.5f, 0.2f, 0.2f);
            Lamp(c.Lights, BU(12.5f), BV(18.5f), 0.3f, 2.0f, false, name: "Prep Lab Lamp");

            // ── 연구실 (수용 구역 서쪽 다리로 나가는 문이 있다) ──
            DoorSign(c, "sign_lab2", WX(9), WY(11), 'W');
            F(c, RaycastPropKind.Desk, BU(11.2f), BV(10.15f), FaceS, "Lab Desk");
            F(c, RaycastPropKind.Desk, BU(13.4f), BV(10.15f), FaceS, "Lab Desk");
            Monitor(Group(c, "Lab Monitor", BU(11.2f), BV(10.15f), FaceS), -0.2f, -0.12f, DeskTop, PropTex("console_on"));
            Chair(c, BU(11.2f), BV(10.62f), FaceN);
            Chair(c, BU(13.6f), BV(11.0f), 200f);
            Paper(c, c.Records.Hospital.Accident, BU(13.3f), BV(10.18f), DeskTop, "paper_memo", Sheet, 20f);
            F(c, RaycastPropKind.Machine, BU(12.5f), BV(14.77f), FaceN, "Lab Analyzer");
            HideLocker(c, BU(10.12f), BV(14.4f), FaceE, "Lab Locker");
            Lamp(c.Lights, BU(12.5f), BV(12.0f), 0.3f, 2.2f, false, name: "Lab Lamp");
            Ambient(c, "Analyzer Hum (분석기)", BU(12.5f), BV(14.6f), ProcLoopClip.MonitorBeep, 0.16f, 4f);

            // ── 장비 보관실 ──
            DoorSign(c, "sign_equip", WX(9), WY(5), 'W');
            for (int i = 0; i < 3; i++) F(c, RaycastPropKind.Shelf, BU(11.0f + i * 1.0f), BV(4.09f), FaceS, "Equipment Shelf");
            F(c, RaycastPropKind.BigCrate, BU(13.6f), BV(6.2f), FaceN, "Equipment Crate");
            Paper(c, c.Records.Hospital.BreachRule, BU(13.55f), BV(6.15f), 0.93f, "paper_form", Sheet, 40f);
            F(c, RaycastPropKind.Generator, BU(12.0f), BV(8.75f), FaceN, "Backup Generator (예비 발전기)");
            Prop(c, RaycastPropKind.Drum, BU(14.6f), BV(8.55f), 0f, "Drum");
            HideLocker(c, BU(14.88f), BV(4.6f), FaceW, "Equipment Locker");
            Lamp(c.Lights, BU(12.0f), BV(6.0f), 0.24f, 2.0f, true, speed: 3f, name: "Equipment Lamp");

            // ── 수용 구역 고리 ──
            Lamp(c.Lights, BU(16.5f), BV(6.0f), 0.24f, 2.0f, false, name: "Holding Lamp");
            Lamp(c.Lights, BU(16.5f), BV(13.0f), 0.22f, 1.8f, true, speed: 2f, name: "Holding Lamp");
            Lamp(c.Lights, BU(28.5f), BV(6.0f), 0.24f, 2.0f, false, name: "Holding Lamp");
            Lamp(c.Lights, BU(28.5f), BV(14.5f), 0.22f, 1.8f, false, name: "Holding Lamp");
            Lamp(c.Lights, BU(26.0f), BV(20.5f), 0.1f, 1.4f, true, speed: 7f, name: "Holding South Lamp (거의 꺼짐)");
            HideLocker(c, BU(16.12f), BV(8.0f), FaceE, "Holding Locker");
            HideLocker(c, BU(28.88f), BV(5.0f), FaceW, "Holding Locker");
            HideLocker(c, BU(28.88f), BV(14.0f), FaceW, "Holding Locker");
            DecorFit(c, T("notice_breach"), WX(29), WY(8), 'W', 0f, 0.38f, 0.36f);
            Decor(c, TeamWall("23_warning_subject_isolation"), WX(22), WY(19), 'S', 0f, 0.48f, 0.24f, 0.24f);
            Decor(c, TeamWall("26_decal_scratches"), WX(18), WY(19), 'S', 0f, 0.3f, 0.42f, 0.34f);
            FloorDecal(c, PropTex("decal_blood"), BU(21.0f), BV(20.5f), 60f, 0.55f, 0.45f);
            foreach (Vector2 at in new[] { new Vector2(16.5f, 3.5f), new Vector2(28.5f, 3.5f), new Vector2(22.0f, 20.5f), new Vector2(28.5f, 19.5f) })
                SirenLamp(c, BU(at.x), BV(at.y));
            Ambient(c, "Holding Drip (수용 구역)", BU(16.5f), BV(19.0f), ProcLoopClip.WaterDrip, 0.3f, 5f);

            // 관찰실
            DoorSign(c, "sign_observe", WX(17), WY(4), 'W');
            F(c, RaycastPropKind.CctvDesk, BU(21.83f), BV(6.0f), FaceW, "Observation Desk");
            Chair(c, BU(21.3f), BV(6.0f), FaceE);
            Paper(c, c.Records.Hospital.ControlTest, BU(21.8f), BV(5.7f), 0.765f, "paper_clipboard", Sheet, 95f);
            Decor(c, TeamWall("03_window_barred"), WX(22), WY(7), 'W', 0f, 0.36f, 0.5f, 0.42f);
            F(c, RaycastPropKind.FileCabinet, BU(18.16f), BV(7.6f), FaceE, "Observation Files");
            Lamp(c.Lights, BU(20.0f), BV(6.0f), 0.26f, 1.8f, false, name: "Observation Lamp");

            // 수용실 A
            DoorSign(c, "sign_cell_a", WX(27), WY(5), 'E');
            CellBed(c, BU(24.0f), BV(4.55f), "Cell A Bed");
            FloorDecal(c, T("puddle"), BU(25.4f), BV(6.6f), 0f, 0.7f, 0.5f);
            Decor(c, TeamWall("25_decal_handprint"), WX(25), WY(3), 'S', 0f, 0.3f, 0.26f, 0.3f);
            Lamp(c.Lights, BU(25.0f), BV(6.0f), 0.14f, 1.4f, true, speed: 5f, name: "Cell A Lamp");

            // 세척·탈의실
            DoorSign(c, "sign_wash", WX(17), WY(10), 'W');
            F(c, RaycastPropKind.Sink, BU(19.0f), BV(9.1f), FaceS, "Wash Sink");
            F(c, RaycastPropKind.Sink, BU(20.0f), BV(9.1f), FaceS, "Wash Sink");
            HideLocker(c, BU(21.87f), BV(11.4f), FaceW, "Wash Locker");
            HideLocker(c, BU(21.87f), BV(11.85f), FaceW, "Wash Locker");
            Prop(c, RaycastPropKind.Curtain, BU(19.4f), BV(12.5f), FaceN, "Wash Curtain");
            Decor(c, T("notice_wash"), WX(18), WY(8), 'S', 0f, 0.42f, 0.26f, 0.26f);
            FloorDecal(c, T("puddle"), BU(19.6f), BV(11.2f), 0f, 0.8f, 0.6f);
            Ambient(c, "Wash Drip (세척실)", BU(19.4f), BV(12.4f), ProcLoopClip.WaterDrip, 0.35f, 4f);
            Lamp(c.Lights, BU(20.0f), BV(11.0f), 0.24f, 1.6f, false, name: "Wash Lamp");

            // 수용실 B
            DoorSign(c, "sign_cell_b", WX(27), WY(9), 'E');
            CellBed(c, BU(24.0f), BV(9.55f), "Cell B Bed");
            Transform restraint = Block(c, "Restraint Chair (구속 의자)", BU(25.7f), BV(12.55f), FaceN, 0.62f, 0.62f, 0.5f, dark);
            Box(restraint, "Box_Back", 0f, -0.27f, 0.6f, 0.08f, 0.5f, 0.75f, DarkC, dark, dark, dark, dark);
            Box(restraint, "Box_Strap", 0f, 0f, 0.64f, 0.06f, 0.52f, 0.04f, DarkC, PropTex("strap"), PropTex("strap"), PropTex("strap"), PropTex("strap"));
            FloorDecal(c, PropTex("decal_blood"), BU(25.0f), BV(11.6f), 20f, 0.6f, 0.5f);
            Lamp(c.Lights, BU(24.8f), BV(11.0f), 0.12f, 1.4f, true, speed: 6f, name: "Cell B Lamp");

            // 수용실 C: 불이 꺼진 방. 07이 안에 있다.
            DoorSign(c, "sign_cell_c", WX(20), WY(19), 'S');
            Block(c, "Overturned Bed Frame", BU(21.0f), BV(15.2f), FaceE + 20f, 0.9f, 2.0f, 0.5f, dark);
            FloorDecal(c, T("debris"), BU(19.2f), BV(17.4f), 30f, 1.0f, 0.8f);
            FloorDecal(c, PropTex("decal_drag"), BU(19.5f), BV(18.2f), 0f, 0.5f, 1.2f);
            Decor(c, TeamWall("25_decal_handprint"), WX(17), WY(16), 'E', 0f, 0.4f, 0.26f, 0.3f);
            Decor(c, TeamWall("26_decal_scratches"), WX(22), WY(17), 'W', 0f, 0.3f, 0.42f, 0.34f);
            c.H.DarkBurst = Point(c.Points, "Dark Burst (수용실 C, 07이 나오는 곳)", BU(19.5f), BV(16.2f));

            // 처리실
            DoorSign(c, "sign_process", WX(24), WY(19), 'S');
            F(c, RaycastPropKind.MorgueBank, BU(24.6f), BV(14.19f), FaceS, "Processing Bank");
            F(c, RaycastPropKind.OperatingTable, BU(24.5f), BV(16.6f), FaceE, "Processing Table");
            Prop(c, RaycastPropKind.BodyBag, BU(26.1f), BV(15.6f), 20f, "Body Bag");
            F(c, RaycastPropKind.Sink, BU(26.9f), BV(17.6f), FaceW, "Processing Sink");
            HideLocker(c, BU(23.12f), BV(18.4f), FaceE, "Processing Locker");
            FloorDecal(c, PropTex("decal_blood"), BU(24.4f), BV(17.4f), 140f, 0.7f, 0.5f);
            Lamp(c.Lights, BU(25.0f), BV(16.5f), 0.18f, 1.7f, true, speed: 3.5f, name: "Processing Lamp");

            // ── 회수 통로 ──
            DoorSign(c, "sign_recovery", WX(29), WY(10), 'W');
            DoorSign(c, "sign_control_in", WX(33), WY(10), 'W');
            GameObject stretcher = F(c, RaycastPropKind.Stretcher, BU(31.5f), BV(9.17f), FaceE, "Recovery Stretcher");
            Box(stretcher.transform, "Box_Strap", 0f, 0f, 0.7f, 0.06f, 0.82f, 0.03f, DarkC, PropTex("strap"), PropTex("strap"), PropTex("strap"),
                PropTex("strap"));
            HideLocker(c, BU(30.12f), BV(13.4f), FaceE, "Recovery Locker");
            SirenLamp(c, BU(31.5f), BV(11.0f));
            Lamp(c.Lights, BU(31.5f), BV(12.6f), 0.18f, 1.6f, false, name: "Recovery Passage Lamp");

            // ── 내부 조종실: 회수 장치 ──
            Transform recovery = Block(c, "Recovery Console (회수 장치)", BU(38.88f), BV(11.5f), FaceW, 1.4f, 0.46f, 0.95f,
                PropTex("console_base"), PropTex("console_side"), PropTex("console_top"));
            c.H.RecoveryScreen = Screen(c, recovery, 0f, 0.06f, 0.95f, new[] { "recover_0", "recover_1" }, BU(38.4f), BV(11.5f));
            Use(c, "회수 장치", BU(38.45f), BV(11.5f), "회수 시작", c.H.Flow.Recover, 1.15f, noise: 3f);
            F(c, RaycastPropKind.Console, BU(36.0f), BV(8.19f), FaceS, "Control Console");
            F(c, RaycastPropKind.CctvDesk, BU(34.17f), BV(9.2f), FaceE, "Control CCTV Desk");
            Chair(c, BU(34.7f), BV(9.2f), FaceW);
            DecorFit(c, T("notice_recover"), WX(39), WY(13), 'W', 0f, 0.38f, 0.34f);
            Decor(c, TeamWall("17_electrical_panel"), WX(35), WY(15), 'N', 0.25f, 0.45f, 0.26f, 0.32f);
            c.H.Siren = Speaker(c, "Siren (내부 조종실)", BU(36.5f), BV(11.5f), 40f, 0.85f);
            SirenLamp(c, BU(36.5f), BV(11.0f));
            Lamp(c.Lights, BU(37.0f), BV(11.8f), 0.32f, 2.7f, false, name: "Control Room Lamp");
            c.H.RecoveryCheckpoint = Point(c.Points, "Recovery Checkpoint (내부 조종실)", BU(36.5f), BV(12.8f), FaceS);
            Ambient(c, "Control Hum (내부 조종실)", BU(36.0f), BV(8.6f), ProcLoopClip.PowerHum, 0.18f, 4f);

            // ── 설비 통로 ──
            DoorSign(c, "sign_service", WX(37), WY(15), 'N');
            Lamp(c.Lights, BU(36.5f), BV(17.0f), 0.16f, 1.3f, true, speed: 2.5f, name: "Service Passage Lamp");

            // ── 중앙 제어 설비실 ──
            DoorSign(c, "sign_central", WX(37), WY(18), 'S');
            DoorSign(c, "sign_central", WX(29), WY(19), 'W');
            Block(c, "Central Control Equipment (중앙 제어 장치)", BU(34.0f), BV(25.81f), FaceN, 3.0f, 0.8f, 1.95f, PropTex("machine_cabinet"),
                machine, PropTex("metal_top"));
            Transform central = Block(c, "Central Console", BU(34.0f), BV(25.3f), FaceN, 1.4f, 0.5f, 0.95f, PropTex("console_base"),
                PropTex("console_side"), PropTex("console_top"));
            c.H.FinalScreen = Screen(c, central, 0f, 0.06f, 0.95f, new[] { "final_0", "final_1", "final_2", "final_3" }, BU(34.0f), BV(24.9f));
            Use(c, "중앙 제어 장치", BU(34.0f), BV(24.95f), "제어 장치 가동", c.H.Flow.FinalDevice, 1.15f, noise: 3f);

            // 차단기 셋 (동쪽 벽). 내리면 위로 올라간 손잡이 그림이 사라지고 내려간 그림이 보인다.
            for (int n = 1; n <= 3; n++)
            {
                GameObject up = Decor(c, T("breaker_up_" + n), WX(38), WY(20 + n), 'W', 0f, 0.4f, 0.22f, 0.3f, name: "Breaker " + n + " (올림)");
                GameObject down = Decor(c, T("breaker_down_" + n), WX(38), WY(20 + n), 'W', 0f, 0.4f, 0.22f, 0.3f, name: "Breaker " + n + " (내림)");
                down.SetActive(false);
                c.H.BreakerLights[n] = up;
                UseSpot spot = Use(c, "차단기 " + n, BU(37.75f), BV(20.5f + n), "차단기 " + n + " 내리기", null, 0.9f, noise: 2.5f);
                OnUseInt(spot, "onUsed", c.H.Flow.PullBreaker, n);
                OnUseBool(spot, "onUsed", down.SetActive, true);
            }
            DecorFit(c, T("breaker_panel"), WX(38), WY(25), 'W', 0f, 0.38f, 0.3f, "Breaker Panel (분전반)");
            Decor(c, T("lever_stop"), WX(29), WY(23), 'E', 0f, 0.36f, 0.14f, 0.28f, name: "Emergency Stop Lever (비상 정지)");
            Use(c, "비상 정지 레버", BU(30.25f), BV(23.5f), "비상 정지 레버 당기기", c.H.Flow.EmergencyStop, 1.1f,
                new[] { HospitalFlow.BreakerFlag }, noise: 3f);
            Prop(c, RaycastPropKind.ValveWheel, BU(30.2f), BV(25.6f), FaceE, "Valve");
            foreach (float u in new[] { 31.0f, 33.0f, 35.0f }) Prop(c, RaycastPropKind.Pipe, BU(u), BV(19.12f), 0f, "Pipe");
            Prop(c, RaycastPropKind.Drum, BU(37.5f), BV(25.5f), 0f, "Drum");
            Lamp(c.Lights, BU(33.5f), BV(22.0f), 0.34f, 3.4f, false, name: "Central Room Lamp");
            Lamp(c.Lights, BU(36.4f), BV(22.4f), 0.28f, 2.4f, true, speed: 1.8f, name: "Central Room Lamp (분전반 위)");
            // 레버 옆 벽에 붙은 작은 경고등. 천장 등이 서쪽 벽까지 닿지 않는다.
            Lamp(c.Lights, BU(30.7f), BV(23.3f), 0.32f, 2.0f, false, false, name: "Emergency Stop Warning Light");
            Ambient(c, "Central Equipment (중앙 제어 장치)", BU(34.0f), BV(25.4f), ProcLoopClip.GeneratorRun, 0.3f, 7f);

            // ── 진행 ──
            Checkpoint(c, "수용 구역 (북쪽 복도)", BU(15.5f), BV(2.5f), 0.5f, 1.0f, new Vector2(BU(15.0f), BV(2.5f)), FaceE);
            Checkpoint(c, "수용 구역 (연구실 문)", BU(14.6f), BV(12.5f), 0.5f, 1.0f, new Vector2(BU(14.0f), BV(12.5f)), FaceE);
            Cue(c, "Cue · 수용실 C 앞 (남쪽)", BU(20.5f), BV(20.5f), 5.0f, 1.0f, c.H.Flow.Breach);
            Cue(c, "Cue · 수용실 C 앞 (서쪽)", BU(16.5f), BV(18.0f), 1.0f, 2.0f, c.H.Flow.Breach);
            Checkpoint(c, "중앙 제어 설비실 (설비 통로)", BU(36.5f), BV(19.3f), 1.0f, 0.5f, new Vector2(BU(36.5f), BV(19.8f)), FaceS);
            Checkpoint(c, "중앙 제어 설비실 (수용 구역 쪽)", BU(30.3f), BV(20.5f), 0.5f, 1.0f, new Vector2(BU(30.8f), BV(20.5f)), FaceE);

            Vector2[] points =
            {
                new(8.0f, 19.0f), new(8.0f, 13.0f), new(8.0f, 7.0f), new(8.0f, 3.0f), new(12.0f, 2.5f), new(20.0f, 2.5f), new(27.0f, 2.5f),
                new(4.5f, 17.5f), new(4.6f, 9.8f), new(4.5f, 5.5f), new(12.0f, 18.0f), new(12.0f, 12.0f), new(11.5f, 6.5f),
                new(16.5f, 5.0f), new(16.5f, 11.0f), new(16.5f, 17.0f), new(20.0f, 20.5f), new(25.0f, 20.5f),
                new(28.5f, 17.0f), new(28.5f, 11.0f), new(28.5f, 5.0f), new(20.0f, 6.5f), new(25.0f, 6.5f), new(19.5f, 11.0f),
                new(25.0f, 11.0f), new(19.5f, 16.8f), new(25.5f, 17.6f), new(7.5f, 24.0f), new(31.5f, 11.5f)
            };
            Waypoints(c, "Basement", System.Array.ConvertAll(points, p => new Vector2(BU(p.x), BV(p.y))));
        }

        // 수용실 침대: 매트리스만 있고 억제대가 달려 있다.
        private static void CellBed(Ctx c, float x, float y, string name)
        {
            GameObject bed = Bed(c, x, y, FaceS, name, true);
            Texture2D strap = PropTex("strap");
            Box(bed.transform, "Box_Strap1", 0f, 0.25f, 1.06f, 0.06f, 0.6f, 0.03f, DarkC, strap, strap, strap, strap);
            Box(bed.transform, "Box_Strap2", 0f, -0.35f, 1.06f, 0.06f, 0.6f, 0.03f, DarkC, strap, strap, strap, strap);
        }
    }
}
