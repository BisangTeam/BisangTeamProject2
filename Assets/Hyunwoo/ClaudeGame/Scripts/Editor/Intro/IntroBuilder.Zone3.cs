using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 3구역: 지하 비밀 연구부 (B2). 평면과 문은 IntroBuilder.Zone3Map.cs, 판·화면 그림은 IntroBuilder.Zone3Art.cs.
    // 이 파일은 방마다 놓는 소품과 기록, 그리고 진행(UndergroundFlow) 연결이다. 그림 방침(실사 로우폴리, AGENTS.md)대로
    // 부피 있는 것은 모두 상자(RaycastBox2D)나 저폴리 메시(LowPolyProp)이고, 빌보드는 종이 기록뿐이다.
    //
    // 진행 (목표 HUD 없음. 장소와 장치, 기록으로만 알린다):
    //  1. 2구역 증축 관제실 원격 개방 장치 → 엘리베이터가 올라오는 동안 첫 추격 (보관소 비상문에서 07). 칸에 타면 문이 닫혀 추격이 끝난다.
    //  2. 칸 안의 B2 버튼 → 검은 화면 사이 지하 칸으로 옮겨진다. 승강장 프린터가 혼자 B2 출입 기록을 뽑는다.
    //  3. 연구동을 자유롭게 돈다 (고리 셋). 이 층에는 처음에 괴물이 없다. 기록이 실험의 정체와 주인공의 정체를 알려 준다.
    //  4. 실험 관찰실의 수용 구역 출입 장치 → 중앙 제어실 동쪽 문이 풀린다 → 전실의 손 빗장 → 어두운 수용 구역.
    //  5. 수용 구역 동쪽 끝에서 수용실 C의 용접이 터지고 07이 나온다 (두 번째 등장, 마지막 추격). 등 뒤 전실 문은 닫힌다.
    //     회수 통로 문이 열리고 유도등이 켜진다 → ㄱ자 회수 통로 → 차단문 → 내부 조종실의 회수 장치.
    //  6. 회수 장치: 차단문이 닫히고, 불이 한 번 깜박이는 사이 07이 사라진다 (죽거나 쓰러지는 모습 없음). 화면에 "실험체 회수".
    //  7. 설비 통로 문이 열린다 → 중앙 제어 설비실. 지침대로 재가동하면 보통 엔딩, 3번 차단기를 내리고 비상 정지 레버를 당기면 숨은 엔딩.
    public static partial class IntroBuilder
    {
        // 3구역 밝기 (유니티 좌표 사각형, 바라는 주변 밝기). 먼저 맞는 것을 쓴다. WireHospital이 2구역 것 뒤에 붙인다.
        // 480×270 디더링 화면에서는 0.27 아래가 눈의 피를 가득 채워도 거의 새까맣다 (2026-12-04 캡처: 0.25 검정, 0.29 아주 어둡지만 보임, 0.35 잘 보임).
        // 가장 어두운 곳도 0.27 위로 둔다. 더 어둡게 보이려면 값을 내리지 말고 등을 빼거나 경광등만 남긴다.
        private static (Rect area, float level)[] Zone3Ambient => new[]
        {
            (URect(114, -38, 128, -27), 0.29f), // 수용 구역 · 수용실 · 전실 (지하에서 가장 어둡다)
            (URect(127, -35, 132, -25), 0.32f), // 회수 통로 (벽이 검은 콘크리트라 천장만 보인다. 유도등이 켜지면 붉은 빛이 더해진다)
            (URect(126, -25, 134, -18), 0.3f),  // 내부 조종실
            (URect(116, -23, 127, -12), 0.27f), // 설비 통로 · 중앙 제어 설비실 (천장등이 따로 비춘다)
            (URect(117, -47, 122, -39), 0.3f),  // 격리실
            (URect(112, -47, 117, -41), 0.3f),  // 실험 관찰실
            (URect(104, -47, 112, -41), 0.36f), // 기관 제어 연구실
            (URect(105, -38, 115, -28), 0.3f),  // 중앙 제어실 (허브)
            (URect(97, -42, 103, -28), 0.36f),  // 연구원 사무실 · 연구 자료 보관실
            (URect(102, -41, 118, -26), 0.32f), // 연구동 복도
            (URect(98, -27, 108, -19), 0.3f)    // 엘리베이터 칸 · 승강장
        };

        private static void BuildZone3(Ctx c)
        {
            var z = new Zone3Parts();
            Zone3Arrival(c, z);
            Zone3Corridors(c);
            Zone3Offices(c);
            Zone3Hub(c, z);
            Zone3Labs(c, z);
            Zone3Holding(c, z);
            Zone3Control(c, z);
            Zone3Plant(c, z);
            Zone3Flow(c, z);
        }

        // 방을 짓다가 진행(UndergroundFlow)에 넘길 것들
        private sealed class Zone3Parts
        {
            public Transform Arrival, ArrivalCheckpoint, BreachFrom, ControlCheckpoint, NormalExit;
            public ConsoleScreen CarIndicator, RecallScreen, FinalScreen, HoldingLamp;
            public UseSpot Recall, Reactivate, Lever;
            public readonly List<GameObject> GuideLights = new(), OffOnBreach = new(), RoomLights = new(), ReserveLights = new();
            public readonly List<ConsoleScreen> SignalScreens = new();
            public readonly List<BreakerSwitch> Breakers = new();
            public AudioSource Siren, MachineHum, Ventilation;
        }

        #region 엘리베이터 칸 · 승강장

        private static void Zone3Arrival(Ctx c, Zone3Parts z)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");

            // ── 지하 엘리베이터 칸 (x 99~100, y -25~-23): 위층 칸과 같은 큰 칸. 문은 동쪽(101,-24) ──
            Transform rail = Group(c, "B2 Elevator Handrail (손잡이)", 99.05f, -23.5f, FaceE);
            Box(rail, "Box_Rail", 0f, 0.06f, 5.4f, 0.04f, 0.88f, 0.04f, MetalC, metal, metal, metal, metal);
            F(c, RaycastPropKind.Stretcher, 99.45f, -23.6f, FaceS, "Stretcher (B2 엘리베이터 안, 보호대)");
            DecorFit(c, T("elev_panel"), 101, -23, 'W', -0.25f, 0.42f, 0.2f, "Elevator Panel (B2 칸 안)");
            z.CarIndicator = PanelScreen(c, "B2 Car Floor Indicator (칸 안 층 표시)", 100.97f, -24.25f, FaceW, 1.65f, 0.3f, 0.17f,
                new[] { "ind_1", "ind_b1", "ind_b2" });
            Lamp(c.Lights, 100.0f, -23.5f, 0.34f, 1.8f, false, name: "B2 Elevator Car Lamp");
            z.Arrival = Point(c.Points, "B2 Arrival (지하 칸 도착)", 100.35f, -23.5f, FaceE);

            // ── B2 승강장 (x 102~106, y -26~-21): 침대째 내리는 하역장. 북쪽 문(104,-27)이 연구동 복도다 ──
            // 바퀴 받침 위 도트 프린터가 칸에서 내리면 혼자 B2 출입 기록을 뽑는다.
            const float px = 102.4f, py = -25.55f, top = 0.72f;
            Transform pg = Group(c, "B2 Log Printer (혼자 출력)", px, py, FaceE);
            Texture2D side = PropTex("machine_side");
            Box(pg, "Box_Stand", 0f, 0f, 0.55f, 0.45f, 0.1f, top - 0.1f, DarkC, T("printer_stand"), dark, dark, metal);
            for (int i = 0; i < 4; i++)
                Box(pg, "Box_Wheel" + i, i % 2 == 0 ? -0.22f : 0.22f, i < 2 ? -0.17f : 0.17f, 0.05f, 0.08f, 0f, 0.1f, DarkC, dark, dark, dark, null);
            RaycastBox2D body = Box(pg, "Box_Printer", 0f, -0.075f, 0.42f, 0.3f, top, 0.15f, MetalC, T("printer_front"), side, side, T("printer_top"));
            Solid(pg, 0.55f, 0.45f);
            Carve(pg.gameObject, 0.55f, 0.45f);
            const float paperM = 0.22f, slot = 0.075f;
            Texture2D white = T("printout_edge");
            RaycastBox2D paper = Box(pg, "Printout (B2 출입 기록)", 0f, slot + paperM * 0.5f, 0.21f, paperM, top + 0.004f, 0.004f, PaperC,
                white, white, white, T("printout_slip"));
            var record = paper.gameObject.AddComponent<RecordPickup>();
            S(record, "record", h.B2Log);
            S(record, "reader", c.Reader);
            S(record, "prompt", "읽기");
            S(record, "reach", 1.4f);
            GameObject plamp = Lamp(c.Lights, px + 0.1f, py, 0.12f, 0.7f, false, false, name: "B2 Printer Lamp");
            var printer = pg.gameObject.AddComponent<SelfPrinter>();
            S(printer, "body", body);
            S(printer, "idleFront", T("printer_front"));
            S(printer, "busyFront", T("printer_front_busy"));
            S(printer, "lamp", plamp);
            S(printer, "paper", paper);
            S(printer, "record", record);
            S(printer, "paperLength", paperM / Mpu);
            StoryCue printCue = Cue(c, "Cue · B2 승강장 프린터", 102.6f, -23.5f, 0.4f, 1.0f, printer.Print);
            S(printCue, "delay", 1.2f);

            // 동쪽 벽: 내려 둔 이송 상자, 보호대 달린 들것. 남쪽: 빈 운반 카트.
            Block(c, "Transport Crate (B2 이송 상자)", 106.82f, -25.3f, FaceW, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            Block(c, "Transport Crate (B2 이송 상자)", 106.82f, -25.3f, FaceW + 7f, 0.9f, 0.7f, 0.6f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"), bottom: 0.75f);
            Block(c, "Transport Crate (B2 이송 상자)", 106.82f, -24.3f, FaceW - 4f, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            F(c, RaycastPropKind.Stretcher, 106.7f, -22.1f, FaceS, "Stretcher (B2 승강장, 보호대)");
            Cart(c, 103.3f, -20.6f, FaceE, "Roll Cart (B2 승강장)", false);
            FloorDecal(c, PropTex("decal_drag"), 104.2f, -23.4f, 90f, 0.5f, 2.6f);
            FloorDecal(c, T("blood_drops"), 105.6f, -25.2f, 20f, 0.45f, 0.45f);
            DoorSign(c, "sign_b2_research", 103, -27, 'S', 0.3f);
            DecorFit(c, T("notice_b2_landing"), 106, -27, 'S', 0f, 0.4f, 0.34f);
            Pipe(c, "B2 승강장 천장", 102.0f, -20.1f, 107.0f, -20.1f, 1.95f, 0.12f);
            Pipe(c, "B2 승강장 동쪽 벽", 106.92f, -26.0f, 106.92f, -20.0f, 1.8f, 0.1f);
            Lamp(c.Lights, 103.6f, -24.6f, 0.26f, 2.2f, false, name: "B2 Landing Lamp");
            Lamp(c.Lights, 105.8f, -21.6f, 0.2f, 2.0f, true, speed: 4f, name: "B2 Landing Lamp");
            Lamp(c.Lights, 105.9f, -24.8f, 0.22f, 2.0f, false, name: "B2 Landing Lamp (상자 쪽)");
            Ambient(c, "B2 Landing Air (승강장 환기)", 104.5f, -23.0f, ProcLoopClip.AirVent, 0.16f, 6f);
            z.ArrivalCheckpoint = Point(c.Points, "Checkpoint · B2 승강장", 102.7f, -23.5f, FaceE);
        }

        #endregion

        #region 연구동 복도

        private static void Zone3Corridors(Ctx c)
        {
            // ── 서쪽 복도 (x 103~104, y -38~-28): 승강장 문에서 북쪽으로. 서쪽 벽에 사무실 문, 동쪽 벽에 중앙 제어실 문 ──
            Bin(c, 103.22f, -28.3f, FaceE, true);
            Decor(c, SeonhoArt("biohazard"), 102, -29, 'E', 0f, 0.55f, 0.22f, 0.22f, null, "Biohazard Sign (연구동 입구)");
            F(c, RaycastPropKind.Stretcher, 103.42f, -36.4f, FaceS + 6f, "Stretcher (연구동 복도, 비스듬히)");
            Wheelchair2(c, 104.55f, -37.45f, FaceN + 160f, "연구동 복도");
            Pipe(c, "연구동 서쪽 복도", 103.06f, -38.0f, 103.06f, -27.0f, 1.95f, 0.1f);
            FloorDecal(c, PropTex("decal_drag"), 104.0f, -31.0f, 4f, 0.5f, 2.4f);
            DoorSign(c, "sign_b2_office", 102, -31, 'E', 0.25f);
            DoorSign(c, "sign_b2_control", 105, -34, 'W', 0.3f);
            Lamp(c.Lights, 104.0f, -29.0f, 0.24f, 1.9f, false, name: "Lab Corridor Lamp");
            Lamp(c.Lights, 104.0f, -33.0f, 0.2f, 1.9f, true, speed: 3f, name: "Lab Corridor Lamp");
            Lamp(c.Lights, 104.0f, -37.0f, 0.22f, 1.9f, false, name: "Lab Corridor Lamp");

            // 사무실 문 옆 벽 전화. 복도에 들어서 조금 가면 울린다 (받으면 끊긴다).
            Texture2D idle = T("phone_wall_idle");
            GameObject phoneGo = Decor(c, idle, 102, -35, 'E', 0f, 0.45f, 0.15f, 0.24f, null, "Wall Phone (연구동 복도, 울리는 전화)");
            if (phoneGo != null)
            {
                GameObject lamp = Lamp(c.Lights, 103.15f, -34.5f, 0.16f, 0.8f, false, false, name: "Wall Phone Lamp (연구동)");
                var phone = phoneGo.AddComponent<RingingPhone>();
                S(phone, "lamp", lamp);
                S(phone, "wallLook", phoneGo.GetComponent<RaycastWallDecoration2D>());
                S(phone, "idleTexture", idle);
                S(phone, "ringingTexture", T("phone_wall_ring"));
                S(phone, "ringCount", 5);
                S(phone, "ringNoise", 0f);
                S(phone, "reach", 1.3f);
                Cue(c, "Cue · 연구동 복도 전화벨", 104.0f, -30.2f, 2.0f, 0.4f, phone.Ring);
            }

            // ── 북쪽 복도 (x 103~116, y -40~-39): 남쪽 벽에 시약장·냉동고·사육장, 북쪽 벽에 세안대와 긴 의자 ──
            Bookcase(c, Case.Reagents, 106.0f, -38.1f, FaceN);
            Freezer(c, 107.4f, -38.18f, FaceN);
            Freezer(c, 107.8f, -38.18f, FaceN);
            CageRack(c, 112.6f, -38.12f, FaceN);
            Cylinders(c, 113.65f, -38.13f, FaceN, false, 3);
            F(c, RaycastPropKind.Sink, 105.6f, -39.9f, FaceS, "Eyewash Sink (세안대)");
            F(c, RaycastPropKind.Bench, 111.6f, -39.9f, FaceS, "Bench (연구동 복도)");
            Pipe(c, "연구동 북쪽 복도", 103.0f, -39.93f, 117.0f, -39.93f, 1.95f, 0.12f);
            Pipe(c, "연구동 북쪽 복도 (아래)", 103.0f, -39.93f, 117.0f, -39.93f, 1.74f, 0.08f);
            DoorSign(c, "sign_b2_lab", 107, -41, 'S', 0.3f);
            DoorSign(c, "sign_b2_obs", 114, -41, 'S', 0.3f);
            DoorSign(c, "sign_b2_control", 109, -38, 'N', 0.3f);
            DoorSign(c, "sign_b2_iso", 117, -39, 'W', 0f);
            DoorSign(c, "sign_b2_archive", 102, -38, 'E', -0.25f);
            Ambient(c, "Freezer Hum (연구동 복도 냉동고)", 107.6f, -38.4f, ProcLoopClip.PowerHum, 0.18f, 4f);
            Lamp(c.Lights, 106.5f, -39.0f, 0.24f, 1.9f, false, name: "Lab North Corridor Lamp");
            Lamp(c.Lights, 110.5f, -39.0f, 0.2f, 1.9f, true, speed: 5f, name: "Lab North Corridor Lamp");
            Lamp(c.Lights, 114.5f, -39.0f, 0.22f, 1.9f, false, name: "Lab North Corridor Lamp");
        }

        #endregion

        #region 연구원 사무실 · 연구 자료 보관실

        private static void Zone3Offices(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;

            // ── 연구원 사무실 (x 98~101, y -35~-30): 책상 넷, 사람이 떠난 그대로. 동쪽 문(102,-32), 북쪽 문(100,-36) ──
            F(c, RaycastPropKind.Desk, 98.17f, -33.6f, FaceE, "Researcher Desk (연구원 책상 A)");
            DeskThings(c, 98.17f, -33.6f, FaceE, DeskTop, (Thing.PcOff, -0.2f), (Thing.Mug, 0.35f));
            Paper(c, h.ResearcherDiary, 98.25f, -33.45f, DeskTop, "paper_folder", Sheet, 76f);
            Chair(c, 98.62f, -33.55f, FaceW + 18f);
            F(c, RaycastPropKind.Desk, 98.17f, -31.2f, FaceE, "Researcher Desk (연구원 책상 B)");
            DeskThings(c, 98.17f, -31.2f, FaceE, DeskTop, (Thing.Pc, 0.2f), (Thing.Papers, -0.3f), (Thing.Plant, 0.5f));
            Chair(c, 98.66f, -31.1f, FaceW - 25f);
            F(c, RaycastPropKind.Desk, 99.7f, -29.15f, FaceN, "Researcher Desk (연구원 책상 C)");
            DeskThings(c, 99.7f, -29.15f, FaceN, DeskTop, (Thing.Books, -0.3f), (Thing.Lamp, 0.45f), (Thing.Mug, 0.1f));
            Chair(c, 99.6f, -29.62f, FaceS + 30f);
            F(c, RaycastPropKind.Desk, 101.4f, -34.85f, FaceS, "Researcher Desk (연구원 책상 D)");
            DeskThings(c, 101.4f, -34.85f, FaceS, DeskTop, (Thing.Phone, 0.4f), (Thing.Binders, -0.35f));
            Chair(c, 101.3f, -34.4f, FaceN - 12f);
            F(c, RaycastPropKind.FileCabinet, 101.85f, -30.05f, FaceW, "File Cabinet (연구원 사무실)");
            F(c, RaycastPropKind.FileCabinet, 101.85f, -29.55f, FaceW, "File Cabinet (연구원 사무실)");
            Bookcase(c, Case.Binders, 98.09f, -29.95f, FaceE);
            CoatRack(c, 99.3f, -34.7f);
            Bin(c, 100.6f, -29.2f, FaceN, false);
            FloorDecal(c, PropTex("decal_papers"), 100.2f, -31.8f, 25f, 0.5f, 0.5f);
            Decor(c, Decor2("board_cork"), 97, -32, 'E', 0f, 0.45f, 0.42f, 0.3f, null, "Cork Board (연구원 사무실)");
            Decor(c, SeonhoArt("clock"), 99, -36, 'S', 0f, 0.78f, 0.15f, 0.15f, null, "Clock (연구원 사무실)");
            Frame(c, "pic_flowers", 102, -33, 'W', PictureFrame.FrameStyle.LightWood, false, 0.28f);
            Lamp(c.Lights, 99.6f, -32.6f, 0.3f, 2.2f, false, name: "Research Office Lamp");
            Lamp(c.Lights, 100.4f, -30.2f, 0.24f, 1.8f, true, speed: 2.5f, name: "Research Office Lamp");

            // ── 연구 자료 보관실 (x 98~101, y -41~-37): 기록 상자 랙이 서쪽·북쪽 벽을 두른다. 가운데 열람대 ──
            foreach (float y in new[] { -40.45f, -39.92f, -39.39f, -38.86f, -38.33f })
                Bookcase(c, Case.Archive, 98.11f, y, FaceE);
            foreach (float x in new[] { 98.85f, 99.4f, 99.95f, 100.5f, 101.05f, 101.6f })
                Bookcase(c, Case.Archive, x, -40.89f, FaceS);
            Transform table = Block(c, "Reading Table (열람대, 철제)", 100.2f, -38.7f, FaceN, 1.6f, 0.8f, 0.75f, PropTex("metal_top"), PropTex("metal_top"),
                PropTex("desk_top"));
            Box(table, "Box_Binders", 0.5f, 0.1f, 0.34f, 0.26f, 0.75f, 0.1f, DarkC, T("carton"), T("carton"), T("carton"), T("carton_top"));
            Paper(c, h.ResearchPlan, 99.95f, -38.72f, 0.755f, "paper_folder", Sheet, 8f);
            Paper(c, h.Agreement, 100.45f, -38.64f, 0.755f, "paper_form", Sheet, -14f);
            Chair(c, 100.0f, -38.2f, FaceN + 15f);
            CrateBox(c, 101.55f, -37.45f, 8f, "Record Boxes (기록 상자)", false);
            // 열람대에서 돌아서면 동쪽 벽 액자가 떨어진다.
            Frame(c, "pic_lake", 102, -40, 'W', PictureFrame.FrameStyle.Black, true, 0.3f, age: 0.7f);
            Lamp(c.Lights, 100.0f, -39.2f, 0.26f, 2.0f, true, speed: 2f, name: "Archive Lamp");
        }

        #endregion

        #region 중앙 제어실 (허브)

        private static void Zone3Hub(Ctx c, Zone3Parts z)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D dark = PropTex("metal_dark"), rack = T("server_rack");

            // ── 가운데 기둥: 천장까지 닿는 서버 기둥과 네 방향 조작대. 방을 한 바퀴 돌게 만든다 ──
            Transform core = Group(c, "B2 Control Column (중앙 제어 기둥)", 110f, -33f, FaceN);
            Box(core, "Box_Column", 0f, 0f, 1.3f, 1.3f, 0f, CeilingM, DarkC, rack, rack, rack, null);
            Solid(core, 1.3f, 1.3f);
            Carve(core.gameObject, 1.3f, 1.3f);
            (float x, float y, float face, string screen)[] desks =
            {
                (110f, -33.452f, FaceN, "monitor_b2_signal"),
                (110f, -32.548f, FaceS, "monitor_b2_subjects"),
                (109.548f, -33f, FaceW, "monitor_b2_holding"),
                (110.452f, -33f, FaceE, "monitor_b2_power")
            };
            foreach (var (x, y, face, screen) in desks)
            {
                Transform desk = Block(c, "Control Desk (중앙 제어실 조작대)", x, y, face, 1.3f, 0.6f, 0.86f, PropTex("console_side"),
                    PropTex("console_side"), PropTex("console_top"));
                Monitor(desk, -0.25f, -0.1f, 0.86f, T(screen), "Monitor " + screen);
                Monitor(desk, 0.32f, -0.12f, 0.86f, PropTex("console_off"), "Monitor (꺼짐)");
                Box(desk, "Box_Keyboard", -0.2f, 0.12f, 0.42f, 0.14f, 0.86f, 0.025f, DarkC, dark, dark, dark, dark);
                // 화면 불빛: 조작대 앞 (사람이 서는 쪽)
                Vector2 front = new Vector2(x, y) + (Vector2)(Quaternion.Euler(0f, 0f, face) * Vector2.up) * new Vector2(1f, -1f) * 0.45f;
                Lamp(c.Lights, front.x, front.y, 0.16f, 1.0f, false, false, name: "Control Desk Glow");
            }
            Chair(c, 110.3f, -34.05f, FaceS + 20f);
            Chair(c, 108.95f, -32.8f, FaceE + 35f);

            // 벽 조작대 넷 (북쪽 둘, 남쪽 둘). 남쪽 것 위에 사고 보고와 정부 측 지시문.
            foreach (float x in new[] { 107.6f, 112.6f })
            {
                Transform wall = Block(c, "Wall Console (중앙 제어실)", x, -36.857f, FaceS, 1.4f, 0.6f, 0.86f, PropTex("console_side"),
                    PropTex("console_side"), PropTex("console_top"));
                Monitor(wall, 0f, -0.1f, 0.86f, PropTex("console_off"), "Monitor (꺼짐)");
            }
            foreach (float x in new[] { 108.0f, 112.0f })
            {
                Transform wall = Block(c, "Wall Console (중앙 제어실)", x, -29.143f, FaceN, 1.4f, 0.6f, 0.86f, PropTex("console_side"),
                    PropTex("console_side"), PropTex("console_top"));
                Monitor(wall, 0.3f, -0.1f, 0.86f, x < 110f ? T("monitor_b2_holding") : PropTex("console_off"), "Monitor (벽 조작대)");
            }
            Paper(c, h.Accident, 107.8f, -29.2f, 0.865f, "paper_clipboard", Sheet, 172f);
            Paper(c, h.GovOrder, 111.75f, -29.2f, 0.865f, "paper_sheet", Sheet, 190f);
            Chair(c, 108.1f, -29.75f, FaceS + 160f);

            // 벽: 서쪽에 B2 안내도, 동쪽 수용 구역 문 둘레에 경고와 잠금 표시등
            DecorFit(c, T("board_b2"), 105, -35, 'E', 0f, 0.24f, 0.58f, "Board B2 (B2 안내도)");
            DecorFit(c, T("notice_b2_holding"), 114, -34, 'W', 0f, 0.4f, 0.34f);
            DoorSign(c, "sign_b2_holding", 114, -31, 'W', -0.2f);
            z.HoldingLamp = DoorLamp(c, "Holding Door Lamp (수용 구역 문 표시등)", 113.97f, -31.75f, FaceW);
            Decor(c, SeonhoArt("clock"), 108, -38, 'S', 0f, 0.78f, 0.15f, 0.15f, null, "Clock (중앙 제어실)");

            Lamp(c.Lights, 107.6f, -35.4f, 0.3f, 2.9f, false, name: "Control Room Lamp");
            Lamp(c.Lights, 112.4f, -35.4f, 0.26f, 2.9f, true, speed: 3f, name: "Control Room Lamp");
            Lamp(c.Lights, 107.6f, -30.6f, 0.28f, 2.9f, false, name: "Control Room Lamp");
            Lamp(c.Lights, 112.4f, -30.6f, 0.24f, 2.7f, false, name: "Control Room Lamp");
            Lamp(c.Lights, 110f, -33f, 0.2f, 1.8f, false, false, name: "Control Column Glow");
            Ambient(c, "Control Beep (중앙 제어실 화면)", 110f, -33f, ProcLoopClip.MonitorBeep, 0.14f, 6f);
            Ambient(c, "Control Hum (중앙 제어 기둥)", 110f, -33f, ProcLoopClip.PowerHum, 0.2f, 7f);

            Checkpoint(c, "중앙 제어실", 106.4f, -32.5f, 0.6f, 1.0f, new Vector2(106.6f, -32.5f), FaceE);
            // 허브를 가로지르면 수용 구역 쪽 벽 너머에서 무언가 문을 친다. 아직 나오지는 않는다.
            Cue(c, "Cue · 수용실 C 쿵", 112.2f, -33f, 0.4f, 8f, null, CueSound.DoorBang, new Vector2(119.5f, -29f), 0.6f);
        }

        #endregion

        #region 기관 제어 연구실 · 실험 관찰실 · 격리실

        private static void Zone3Labs(Ctx c, Zone3Parts z)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark"), strap = PropTex("strap");

            // ── 기관 제어 연구실 (x 105~111, y -46~-42): 남쪽 문(108,-41), 동쪽 문(112,-44)이 관찰실 ──
            FumeHood(c, 105.65f, -45.82f, FaceS);
            FumeHood(c, 106.25f, -45.82f, FaceS);
            Bookcase(c, Case.Jars, 107.1f, -45.9f, FaceS);
            Bookcase(c, Case.Reagents, 107.6f, -45.9f, FaceS);
            Freezer(c, 108.3f, -45.82f, FaceS);
            ServerRack(c, 111.6f, -45.786f, FaceS);
            LabBench(c, 105.16f, -43.4f, FaceE, 1.8f);
            DeskThings(c, 105.16f, -43.4f, FaceE, 0.9f, (Thing.Microscope, -0.5f), (Thing.Tubes, 0.1f), (Thing.Glassware, 0.55f));
            Paper(c, h.BloodStudy, 105.22f, -43.2f, 0.905f, "paper_folder", Sheet, 84f);
            LabBench(c, 106.4f, -41.155f, FaceN, 1.8f);
            DeskThings(c, 106.4f, -41.155f, FaceN, 0.9f, (Thing.Glassware, -0.55f), (Thing.Sharps, 0.4f));
            Paper(c, h.ControlTest, 106.3f, -41.2f, 0.905f, "paper_clipboard", Sheet, 186f);
            Chair(c, 106.3f, -41.62f, FaceS + 10f);
            // 혼자 도는 원심분리기
            Transform bench = LabBench(c, 110.6f, -41.155f, FaceN, 1.4f, "Lab Bench (원심분리기 실험대)");
            Box(bench, "Box_Centrifuge", -0.25f, -0.05f, 0.46f, 0.42f, 0.9f, 0.3f, WhiteC, T("mri_side"), T("mri_side"), T("mri_side"), metal);
            Box(bench, "Box_CentrifugeLid", -0.25f, -0.05f, 0.4f, 0.36f, 1.2f, 0.03f, DarkC, dark, dark, dark, PropTex("console_on"));
            Lamp(c.Lights, 110.5f, -41.35f, 0.1f, 0.7f, true, false, 12f, "Centrifuge Lamp");
            Ambient(c, "Centrifuge (혼자 도는 원심분리기)", 110.5f, -41.3f, ProcLoopClip.GeneratorRun, 0.22f, 5f);

            // 기관 제어 의자: 손목·발목 띠, 머리 위 전극 틀
            Transform rig = Group(c, "Restraint Chair (기관 제어 의자)", 109.0f, -44.7f, FaceS);
            Box(rig, "Box_Base", 0f, 0f, 0.62f, 0.62f, 0f, 0.42f, MetalC, metal, metal, metal, dark);
            Box(rig, "Box_Seat", 0f, 0.05f, 0.56f, 0.5f, 0.42f, 0.08f, DarkC, PropTex("chair_seat"), PropTex("chair_seat"), PropTex("chair_seat"),
                PropTex("chair_seat"));
            Box(rig, "Box_Back", 0f, -0.24f, 0.56f, 0.08f, 0.5f, 0.82f, DarkC, PropTex("chair_back"), dark, dark, dark);
            Box(rig, "Box_ArmL", -0.3f, 0.05f, 0.08f, 0.46f, 0.66f, 0.05f, DarkC, dark, dark, dark, dark);
            Box(rig, "Box_ArmR", 0.3f, 0.05f, 0.08f, 0.46f, 0.66f, 0.05f, DarkC, dark, dark, dark, dark);
            Box(rig, "Box_StrapL", -0.3f, 0.12f, 0.1f, 0.08f, 0.7f, 0.04f, DarkC, strap, strap, strap, strap);
            Box(rig, "Box_StrapR", 0.3f, 0.12f, 0.1f, 0.08f, 0.7f, 0.04f, DarkC, strap, strap, strap, strap);
            Box(rig, "Box_StrapChest", 0f, -0.19f, 0.58f, 0.04f, 0.98f, 0.08f, DarkC, strap, strap, strap, strap);
            Box(rig, "Box_GantryPost", 0f, -0.36f, 0.06f, 0.06f, 0.42f, 1.42f, MetalC, metal, metal, metal, metal);
            Box(rig, "Box_GantryArm", 0f, -0.14f, 0.06f, 0.5f, 1.8f, 0.05f, MetalC, metal, metal, metal, metal);
            Box(rig, "Box_Electrodes", 0f, 0.02f, 0.34f, 0.3f, 1.62f, 0.16f, DarkC, PropTex("console_side"), dark, dark, dark);
            Solid(rig, 0.62f, 0.62f);
            Carve(rig.gameObject, 0.62f, 0.62f);
            BedMonitor(c, 108.4f, -44.4f, FaceE, true);
            Prop(c, RaycastPropKind.IVStand, 109.7f, -44.95f, 0f, "IV Stand (기관 제어 의자 옆)");
            BloodPack(c, 109.95f, -45.3f, 0f, 70f);
            Trolley(c, 110.1f, -42.7f, FaceW, true, "Instrument Trolley (기관 제어 연구실)");
            FloorDecal(c, T("blood_smear"), 109.2f, -44.15f, 15f, 0.6f, 0.5f);
            Lamp(c.Lights, 106.5f, -44.0f, 0.3f, 2.2f, false, name: "Organ Lab Lamp");
            Lamp(c.Lights, 109.4f, -44.0f, 0.28f, 2.0f, true, speed: 3f, name: "Organ Lab Lamp");

            // ── 실험 관찰실 (x 113~116, y -46~-42): 동쪽 관찰창 둘 너머가 격리실이다. 북쪽 벽에 수용 구역 출입 장치 ──
            ClearWindow(c, "관찰실 ↔ 격리실 (북)", 117, -45, 117, -45, "wall_lab", "wall_lab", true);
            ClearWindow(c, "관찰실 ↔ 격리실 (남)", 117, -42, 117, -42, "wall_lab", "wall_lab", true);
            Transform obs1 = Block(c, "Observation Desk (관찰대)", 116.857f, -44.5f, FaceW, 1.4f, 0.6f, 0.86f, PropTex("console_side"),
                PropTex("console_side"), PropTex("console_top"));
            Monitor(obs1, 0.35f, -0.1f, 0.86f, T("monitor_b2_iso"), "Monitor (격리실)");
            Transform obs2 = Block(c, "Observation Desk (관찰대)", 116.857f, -41.55f, FaceW, 1.4f, 0.6f, 0.86f, PropTex("console_side"),
                PropTex("console_side"), PropTex("console_top"));
            Monitor(obs2, -0.35f, -0.1f, 0.86f, PropTex("console_off"), "Monitor (꺼짐)");
            Lamp(c.Lights, 116.4f, -44.5f, 0.16f, 1.0f, false, false, name: "Observation Desk Glow");
            Lamp(c.Lights, 116.4f, -41.55f, 0.1f, 0.9f, false, false, name: "Observation Desk Glow");
            Paper(c, h.SubjectTable, 116.8f, -44.25f, 0.865f, "paper_clipboard", Sheet, 96f);
            Paper(c, h.SubjectWatch, 116.8f, -41.35f, 0.865f, "paper_sheet", Sheet, 80f);
            Chair(c, 116.35f, -44.4f, FaceE - 10f);
            Chair(c, 116.4f, -41.7f, FaceE + 25f);
            Bookcase(c, Case.Binders, 113.09f, -42.4f, FaceE);

            // 수용 구역 출입 장치: 풀면 중앙 제어실 동쪽 문(수용 구역 쪽)의 잠금이 풀리고 표시등이 초록이 된다.
            Transform unit = Block(c, "Holding Access Unit (수용 구역 출입 장치)", 114.3f, -45.886f, FaceS, 0.9f, 0.24f, 0.7f, T("remote_unit"),
                dark, metal, bottom: 0.85f);
            ConsoleScreen gateScreen = Screen(c, unit, 0f, 0f, 1.62f, new[] { "monitor_b2_gate_0", "monitor_b2_gate_1" }, 114.3f, -45.5f);
            Box(unit, "Box_Conduit", 0.3f, -0.05f, 0.05f, 0.05f, 1.55f, CeilingM - 1.55f, DarkC, dark, dark, dark, dark);
            UseSpot access = Use(c, "수용 구역 출입 장치", 114.3f, -45.45f, "수용 구역 잠금 풀기", null, 1.0f, doneFlag: "b2_holding_open", noise: 3f);
            OnUseInt(access, "onUsed", gateScreen.Show, 1);
            if (c.Gates.TryGetValue(DoorHolding, out StoryGate holding)) OnUseBool(access, "onUsed", holding.Unlock, false);
            else Report.AppendLine("관찰실: 수용 구역 문(" + DoorHolding + ")을 못 찾았다.");
            if (z.HoldingLamp != null) OnUseInt(access, "onUsed", z.HoldingLamp.Show, 1);
            Lamp(c.Lights, 114.8f, -43.6f, 0.28f, 2.5f, false, name: "Observation Lamp");

            // ── 격리실 둘 (x 118~120): 맨 침대와 띠, 벽 긁힌 자국. 관찰창으로 보인다 ──
            foreach (float y in new[] { -45.2f, -40.75f })
            {
                Bed(c, 120.5f, y, FaceW, "Bed 격리실", true);
                Transform straps = Group(c, "Bed Straps (격리실 침대 띠)", 120.5f, y, FaceW);
                foreach (float lx in new[] { -0.6f, 0f, 0.55f })
                    Box(straps, "Box_Strap", 0f, lx, 1.04f, 0.08f, 0.68f, 0.02f, DarkC, strap, strap, strap, strap);
            }
            Decor(c, TeamWall("26_decal_scratches"), 121, -44, 'W', 0f, 0.12f, 0.5f, 0.4f, null, "Scratches (격리실 북쪽)");
            Decor(c, TeamWall("26_decal_scratches"), 118, -43, 'S', 0.2f, 0.25f, 0.5f, 0.4f, null, "Scratches (격리실 남쪽)");
            FloorDecal(c, T("blood_pool"), 119.3f, -44.6f, 0f, 0.6f, 0.5f);
            FloorDecal(c, T("blood_drag"), 118.9f, -41.2f, FaceE + 30f, 0.36f, 1.5f);
            BloodPack(c, 118.4f, -45.7f, 0f, 160f);
            Lamp(c.Lights, 119.5f, -44.5f, 0.18f, 1.7f, true, speed: 6f, name: "Isolation Lamp");
            Lamp(c.Lights, 119.5f, -40.5f, 0.16f, 1.7f, true, speed: 2f, name: "Isolation Lamp");
            Ambient(c, "Isolation Drip (격리실)", 120.6f, -41.4f, ProcLoopClip.WaterDrip, 0.3f, 4f);
        }

        #endregion

        #region 수용 구역

        private static void Zone3Holding(Ctx c, Zone3Parts z)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D dark = PropTex("metal_dark");

            // ── 전실 (x 115~116, y -34~-32): 서쪽 문(114,-33)은 출입 장치로, 동쪽 문(117,-33)은 이쪽의 손 빗장으로 푼다 ──
            DoorBolt(c, DoorHoldingInner, 1f, "b2_holding_bolt");
            F(c, RaycastPropKind.Bench, 116.0f, -33.895f, FaceS, "Bench (수용 구역 전실)");
            Paper(c, h.BreachRule, 115.8f, -33.88f, 0.48f, "paper_folder", Sheet, 12f);
            CoatRack(c, 115.3f, -31.4f);
            Bookcase(c, Case.Medical, 116.5f, -31.095f, FaceN);
            DecorFit(c, T("sign_b2_holding"), 117, -34, 'W', 0f, 0.62f, 0.1f, "Sign 수용 구역 (전실)");
            Lamp(c.Lights, 115.9f, -32.5f, 0.2f, 1.6f, true, speed: 2f, name: "Holding Anteroom Lamp");
            Checkpoint(c, "수용 구역 전실", 115.5f, -32.5f, 0.6f, 1.2f, new Vector2(115.6f, -32.5f), FaceE);

            // ── 수용 구역 (x 118~126, y -34~-32): 가운데 줄(-33)과 문 앞은 비운다. 끝 동쪽 문(127,-33)이 회수 통로 ──
            Cart(c, 121.5f, -33.7f, FaceE, "Roll Cart (수용 구역)", true);
            Trolley(c, 121.6f, -31.3f, FaceN, true, "Instrument Trolley (수용 구역)");
            Wheelchair2(c, 125.3f, -31.35f, FaceW + 20f, "수용 구역");
            FloorDecal(c, T("blood_drag"), 119.5f, -32.2f, FaceN, 0.36f, 1.2f);
            FloorDecal(c, PropTex("decal_drag"), 123.5f, -32.5f, 90f, 0.5f, 3.0f);
            FloorDecal(c, T("blood_drops"), 125.4f, -33.4f, 40f, 0.45f, 0.45f);
            Decor(c, TeamWall("26_decal_scratches"), 120, -31, 'N', 0f, 0.3f, 0.5f, 0.4f, null, "Scratches (수용실 C 옆 벽)");
            Pipe(c, "수용 구역 천장", 118.0f, -32.5f, 127.0f, -32.5f, 2.0f, 0.12f);
            DoorSign(c, "sign_b2_cellA", 118, -35, 'S', 0.3f);
            DoorSign(c, "sign_b2_cellB", 122, -35, 'S', 0.3f);
            DoorSign(c, "sign_b2_cellC", 118, -31, 'N', 0.3f);
            DoorSign(c, "sign_b2_cellD", 122, -31, 'N', 0.3f);
            DoorSign(c, "sign_b2_passage", 127, -34, 'W', 0f);
            Decor(c, T("siren_red"), 127, -32, 'W', 0f, 0.86f, 0.12f, 0.08f, null, "Siren (수용 구역 경광등)");
            Lamp(c.Lights, 122.5f, -32.5f, 0.08f, 1.4f, true, speed: 1.5f, name: "Holding Lamp (거의 꺼짐)");

            // 수용실 C 문의 용접 철판 (문짝에 붙어 같이 움직인다). 07이 안에서 부수고 나온다.
            if (c.Gates.TryGetValue(DoorCellC, out StoryGate cellC))
            {
                var weld = new GameObject("Weld Plates (용접 철판)");
                weld.transform.SetParent(cellC.transform, false);
                weld.transform.localPosition = new Vector3(0f, 0.07f, 0f);
                Box(weld.transform, "Box_Plate1", 0f, 0f, 1.9f, 0.025f, 0.55f, 0.16f, DarkC, dark, dark, dark, dark);
                Box(weld.transform, "Box_Plate2", 0f, 0f, 1.9f, 0.025f, 1.45f, 0.16f, DarkC, dark, dark, dark, dark);
            }
            else Report.AppendLine("수용 구역: 수용실 C 문(" + DoorCellC + ")을 못 찾았다.");

            // 수용실 안. A와 B는 열려 있고, C(07)와 D는 잠겨 있다. C 안에서 숨소리가 난다 (수용 위반이 나면 끊긴다).
            Bed(c, 120.5f, -37.3f, FaceW, "Bed 수용실 A", true);
            Block(c, "Mattress (수용실 B 바닥 매트)", 124.4f, -37.2f, FaceW, 0.9f, 1.9f, 0.16f, PropTex("sheet_side"), PropTex("sheet_side"),
                PropTex("sheet_top"));
            FloorDecal(c, T("blood_smear"), 123.3f, -36.4f, 60f, 0.6f, 0.5f);
            Bed(c, 120.5f, -28.7f, FaceW, "Bed 수용실 C", true);
            FloorDecal(c, T("blood_pool"), 119.3f, -29.4f, 0f, 0.6f, 0.5f);
            Lamp(c.Lights, 119.5f, -36.5f, 0.06f, 1.4f, true, speed: 7f, name: "Cell Lamp (수용실 A)");
            const string breath = "Breath (수용실 C 안)";
            Ambient(c, breath, 119.5f, -28.8f, ProcLoopClip.MonsterBreath, 0.2f, 5f);
            Transform breathGo = c.Sounds.Find(breath);
            if (breathGo != null) z.OffOnBreach.Add(breathGo.gameObject);
            z.BreachFrom = Point(c.Points, "B2 Breach From (07이 나오는 곳)", 119.5f, -28.6f, FaceN);

            // 유도등: 수용 위반이 나면 켜져 회수 통로로 이끈다 (UndergroundFlow).
            foreach (Vector2 p in new[]
                     {
                         new Vector2(124.5f, -32.5f), new Vector2(126.4f, -32.5f), new Vector2(128.8f, -33.5f),
                         new Vector2(130.5f, -31f), new Vector2(130.5f, -28f), new Vector2(130.5f, -26.2f)
                     })
                z.GuideLights.Add(Lamp(c.Lights, p.x, p.y, 0.4f, 1.6f, true, false, 9f, "Guide Light (회수 통로 유도등)"));

            // ── 회수 통로 (x 128~130, y -34~-33 → x 130, y -32~-26): ㄱ자. 끝 북쪽이 내부 조종실 차단문(130,-25) ──
            Pipe(c, "회수 통로 (가로)", 128.0f, -33.07f, 131.0f, -33.07f, 1.9f, 0.12f);
            Pipe(c, "회수 통로 (세로)", 130.93f, -33.0f, 130.93f, -25.0f, 1.9f, 0.12f);
            FloorDecal(c, PropTex("decal_drag"), 130.5f, -29.0f, 0f, 0.5f, 3.2f);
            FloorDecal(c, T("blood_drops"), 129.2f, -33.4f, 10f, 0.45f, 0.45f);
            DoorSign(c, "sign_b2_inner", 131, -26, 'W', 0f);
            DecorFit(c, T("notice_b2_breach"), 131, -30, 'W', 0f, 0.4f, 0.34f);
            Lamp(c.Lights, 129.0f, -33.5f, 0.1f, 1.4f, true, speed: 5f, name: "Recall Passage Lamp");
            Lamp(c.Lights, 130.5f, -29.5f, 0.08f, 1.4f, false, name: "Recall Passage Lamp");
        }

        #endregion

        #region 내부 조종실

        private static void Zone3Control(Ctx c, Zone3Parts z)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");

            // ── 내부 조종실 (x 127~132, y -24~-20): 북쪽 차단문(130,-25)으로 들어와 남쪽 벽의 회수 장치까지 달린다 ──
            Transform recall = Block(c, "Recall Console (회수 장치 조작대)", 130.0f, -19.143f, FaceN, 1.6f, 0.6f, 0.9f, PropTex("console_side"),
                PropTex("console_side"), PropTex("console_top"));
            z.RecallScreen = Screen(c, recall, 0f, -0.15f, 0.95f, new[] { "monitor_b2_recall_0", "monitor_b2_recall_1", "monitor_b2_recall_2" },
                130.0f, -19.5f);
            Box(recall, "Box_LeverBase", 0.55f, 0.1f, 0.14f, 0.14f, 0.9f, 0.05f, DarkC, dark, dark, dark, dark);
            Box(recall, "Box_Lever", 0.55f, 0.1f, 0.04f, 0.04f, 0.95f, 0.22f, DarkC, PropTex("lever"), PropTex("lever"), PropTex("lever"), dark);
            UseSpot use = Use(c, "회수 장치", 130.0f, -19.75f, "회수 장치 작동", null, 1.1f, flags: new[] { UndergroundFlow.BreachFlag }, noise: 2f);
            z.ControlCheckpoint = Point(c.Points, "Checkpoint · 내부 조종실", 128.3f, -21.5f, FaceW);
            z.Recall = use;

            Block(c, "Control Panel (내부 조종실 제어반)", 132.88f, -22.0f, FaceW, 1.2f, 0.5f, 1.7f, PropTex("machine_cabinet"), PropTex("machine_side"));
            F(c, RaycastPropKind.Desk, 127.15f, -23.4f, FaceE, "Duty Desk (내부 조종실 책상)");
            DeskThings(c, 127.15f, -23.4f, FaceE, DeskTop, (Thing.PcOff, -0.2f), (Thing.Mug, 0.35f));
            Paper(c, h.StopReport, 127.22f, -23.25f, DeskTop, "paper_sheet", Sheet, 70f);
            Chair(c, 127.62f, -23.3f, FaceW + 40f);
            Cylinders(c, 132.75f, -20.4f, FaceW, true, 2);
            Pipe(c, "내부 조종실 천장", 127.0f, -22.5f, 133.0f, -22.5f, 2.0f, 0.12f);
            DoorSign(c, "sign_b2_plantway", 126, -22, 'E', 0f);
            Decor(c, T("siren_red"), 133, -23, 'W', 0f, 0.86f, 0.12f, 0.08f, null, "Siren (내부 조종실 경광등)");
            z.Siren = Speaker(c, "Siren (내부 조종실 사이렌)", 130.0f, -22.0f, 30f, 0f);
            Lamp(c.Lights, 128.5f, -22.5f, 0.26f, 2.0f, false, name: "Inner Control Lamp");
            Lamp(c.Lights, 131.5f, -21.0f, 0.22f, 2.0f, true, speed: 3f, name: "Inner Control Lamp");
            Ambient(c, "Inner Control Hum (내부 조종실)", 132.6f, -22.0f, ProcLoopClip.PowerHum, 0.16f, 5f);
        }

        #endregion

        #region 설비 통로 · 중앙 제어 설비실

        private static void Zone3Plant(Ctx c, Zone3Parts z)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");

            // ── 설비 통로 (x 118~125, y -22~-21): 동쪽 문(126,-21)은 회수가 끝나면 열린다. 남쪽 문(121,-20)이 설비실 ──
            Pipe(c, "설비 통로 (위)", 118.0f, -21.93f, 126.0f, -21.93f, 1.9f, 0.16f);
            Pipe(c, "설비 통로 (아래)", 118.0f, -21.9f, 126.0f, -21.9f, 1.66f, 0.1f);
            CrateBox(c, 118.45f, -21.5f, 10f, "Supply Boxes (설비 통로)", false);
            Block(c, "Spare Parts Crate (예비 부품 상자)", 118.5f, -20.4f, FaceN, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            Transform valve = Group(c, "Coolant Valve (냉각수 밸브)", 123.5f, -21.92f, FaceS);
            Box(valve, "Box_Wheel", 0f, 0.04f, 0.34f, 0.04f, 1.1f, 0.34f, DarkC, PropTex("valve_0"), dark, dark, dark);
            Box(valve, "Box_Stem", 0f, 0f, 0.06f, 0.08f, 0.6f, 1.3f, MetalC, PropTex("pipe"), PropTex("pipe"), PropTex("pipe"), metal);
            DoorSign(c, "sign_b2_plant", 120, -20, 'N', 0.3f);
            Lamp(c.Lights, 119.5f, -21.0f, 0.18f, 1.8f, false, name: "Plant Corridor Lamp");
            Lamp(c.Lights, 123.5f, -21.0f, 0.16f, 1.8f, true, speed: 4f, name: "Plant Corridor Lamp");
            Ambient(c, "Plant Corridor Pipes (설비 통로 배관)", 122.0f, -21.5f, ProcLoopClip.WaterDrip, 0.2f, 5f);

            // ── 중앙 제어 설비실 (x 117~124, y -19~-14): 가운데 송출 장치와 그 앞 조작대. 서쪽 벽에 분전반과 비상 정지 레버 ──
            Transform core = Group(c, "Signal Transmitter (제어 신호 송출 장치)", 121.0f, -15.6f, FaceN);
            Box(core, "Box_Plinth", 0f, 0f, 1.9f, 1.9f, 0f, 0.15f, DarkC, dark, dark, dark, metal);
            MeshProp(Child(core, "Transmitter Body", 0f, 0f), "mesh_b2_core", LowPolyProp.Kind.Cylinder, new Vector3(1.5f, 0f, 1.9f), 0.15f,
                sides: 12, shoulder: new Vector2(0.8f, 0.2f));
            Box(core, "Box_Riser", 0f, 0f, 0.24f, 0.24f, 2.0f, CeilingM - 2.0f, MetalC, PropTex("pipe"), PropTex("pipe"), PropTex("pipe"), metal);
            Solid(core, 1.9f, 1.9f);
            Carve(core.gameObject, 1.9f, 1.9f);
            z.RoomLights.Add(Lamp(c.Lights, 121.0f, -16.5f, 0.26f, 1.7f, false, false, name: "Transmitter Glow"));

            Transform main = Block(c, "Main Console (설비 조작대)", 121.0f, -17.45f, FaceN, 1.8f, 0.7f, 0.9f, PropTex("console_side"),
                PropTex("console_side"), PropTex("console_top"));
            z.FinalScreen = Screen(c, main, 0f, -0.15f, 0.95f,
                new[] { "monitor_b2_final_0", "monitor_b2_final_1", "monitor_b2_final_2", "monitor_b2_final_3" }, 121.0f, -17.7f);
            Box(main, "Box_Keyboard", -0.5f, 0.15f, 0.42f, 0.14f, 0.9f, 0.025f, DarkC, dark, dark, dark, dark);
            foreach (float sy in new[] { -17.5f, -16f, -14.5f })
                Lamp(c.Lights, 124.6f, sy, 0.1f, 0.8f, false, false, name: "Signal Screen Glow");
            Paper(c, h.FinalGuide, 120.8f, -17.5f, 0.905f, "paper_folder", Sheet, 172f);
            // 설비실 문 칸 (121,-20). 위쪽(북)이 설비 통로로 나가는 방향이다.
            z.NormalExit = Point(c.Points, "Normal Exit (보통 엔딩에서 걸어 나가는 곳)", 121.5f, -19.6f, FaceN);
            z.Reactivate = Use(c, "설비 재가동", 121.0f, -17.95f, "설비 재가동", null, 1.0f, doneFlag: "b2_reactivated", noise: 2f);

            // 분전반: 차단기 넷 (1 설비실 조명 · 2 환기 · 3 주 전원 · 4 비어 있음)
            float[] by = { -18.0f, -17.55f, -17.1f, -16.65f };
            for (int n = 1; n <= 4; n++)
            {
                GameObject unit = Prop(c, RaycastPropKind.Breaker, 117.05f, by[n - 1], FaceE, "Breaker " + n + " (설비실 분전반)",
                    custom: PropTex("breaker_" + n), collider: false);
                var breaker = unit.AddComponent<BreakerSwitch>();
                S(breaker, "number", n);
                S(breaker, "lever", unit.transform.Find("Box_Lever").GetComponent<RaycastBox2D>());
                S(breaker, "leverDrop", 0.065f);
                S(breaker, "focusOffset", new Vector2(0f, 0.06f));
                S(breaker, "reach", 1.1f);
                z.Breakers.Add(breaker);
            }
            DoorSign(c, "sign_b2_power", 116, -19, 'E', 0f);

            // 비상 정지 레버: 붉은 손잡이 (위로 올라가 있다). 당기면 아래로 내려온다.
            Transform lever = Group(c, "Emergency Stop Lever (비상 정지 레버)", 117.06f, -15.0f, FaceE);
            Box(lever, "Box_Plate", 0f, 0.02f, 0.36f, 0.04f, 0.9f, 0.6f, DarkC, PropTex("machine_cabinet"), dark, dark, dark);
            var up = new GameObject("Lever Up");
            up.transform.SetParent(lever, false);
            Box(up.transform, "Box_Arm", 0f, 0.1f, 0.06f, 0.06f, 1.2f, 0.4f, MetalC, metal, metal, metal, metal);
            Box(up.transform, "Box_Grip", 0f, 0.1f, 0.2f, 0.07f, 1.58f, 0.07f, DarkC, PropTex("lever"), PropTex("lever"), PropTex("lever"),
                PropTex("lever"));
            var down = new GameObject("Lever Down");
            down.transform.SetParent(lever, false);
            Box(down.transform, "Box_Arm", 0f, 0.1f, 0.06f, 0.06f, 0.82f, 0.4f, MetalC, metal, metal, metal, metal);
            Box(down.transform, "Box_Grip", 0f, 0.1f, 0.2f, 0.07f, 0.8f, 0.07f, DarkC, PropTex("lever"), PropTex("lever"), PropTex("lever"),
                PropTex("lever"));
            down.SetActive(false);
            UseSpot stop = Use(c, "비상 정지 레버", 117.45f, -15.0f, "비상 정지 레버 당기기", null, 1.0f, flags: new[] { UndergroundFlow.ReserveFlag },
                doneFlag: "b2_link_cut", noise: 4f);
            S(stop, "missingFlagMessage", "레버가 꿈쩍하지 않는다.");
            // 손힘으로 당긴다. 빗장(15/10)보다 무겁다: 손에 피가 30 있어야 하고 20이 빠진다.
            NeedsHand(c, stop);
            if (Hand(c) != null)
            {
                S(stop, "needHandBlood", 30f);
                S(stop, "handBloodCost", 20f);
            }
            OnUseBool(stop, "onUsed", up.SetActive, false);
            OnUseBool(stop, "onUsed", down.SetActive, true);
            z.Lever = stop;

            // 서버 랙 (남쪽 벽)과 동쪽 벽 신호 화면 셋
            foreach (float x in new[] { 117.6f, 117.96f, 118.32f, 123.7f, 124.06f, 124.42f })
                ServerRack(c, x, -13.214f, FaceN);
            foreach (float y in new[] { -17.5f, -16f, -14.5f })
                z.SignalScreens.Add(PanelScreen(c, "Signal Screen (신호 화면)", 124.97f, y, FaceW, 1.3f, 0.5f, 0.3f,
                    new[] { "monitor_b2_sig_0", "monitor_b2_sig_1" }));
            Pipe(c, "설비실 천장 (송출 장치 위)", 117.0f, -15.6f, 125.0f, -15.6f, 1.94f, 0.14f);

            z.RoomLights.Add(Lamp(c.Lights, 118.6f, -16.4f, 0.34f, 3.0f, false, name: "Plant Room Lamp"));
            z.RoomLights.Add(Lamp(c.Lights, 123.4f, -16.4f, 0.32f, 3.0f, false, name: "Plant Room Lamp"));
            z.RoomLights.Add(Lamp(c.Lights, 121.0f, -18.6f, 0.28f, 2.4f, true, speed: 2.5f, name: "Plant Room Lamp"));
            foreach (Vector2 p in new[] { new Vector2(117.8f, -15.5f), new Vector2(121.0f, -18.0f), new Vector2(124.2f, -15.5f) })
                z.ReserveLights.Add(Lamp(c.Lights, p.x, p.y, 0.14f, 1.6f, true, false, 1.2f, "Reserve Light (예비 전원 등)"));
            z.MachineHum = Speaker(c, "Transmitter Hum (송출 장치)", 121.0f, -15.6f, 12f, 0.32f);
            z.Ventilation = Speaker(c, "Plant Ventilation (설비실 환기)", 121.0f, -13.6f, 10f, 0.2f);
            S(z.Ventilation.gameObject.AddComponent<ProcLoop>(), "clip", (int)ProcLoopClip.AirVent);
        }

        #endregion

        #region 진행 연결

        private static void Zone3Flow(Ctx c, Zone3Parts z)
        {
            var u = c.Director.gameObject.AddComponent<UndergroundFlow>();
            S(u, "flow", c.H.Flow);
            S(u, "director", c.Director);
            S(u, "playerBody", c.PlayerBody);

            // 첫 추격과 엘리베이터 (2구역)
            S(u, "lift", c.H.Lift);
            Gate(c, u, "liftDoor", DoorElevator);
            Gate(c, u, "liftBurstDoor", DoorArchiveEmergency);
            S(u, "liftFrom", Point(c.Points, "Lift Chase From (보관소 비상문 안쪽)", 61.5f, -21.5f));
            S(u, "liftCheckpoint", Point(c.Points, "Checkpoint · 증축 관제실 (엘리베이터 대기)", 71.5f, -30.0f, FaceS));

            // 지하
            S(u, "b2Arrival", z.Arrival);
            Gate(c, u, "b2Door", DoorB2Elevator);
            S(u, "b2Checkpoint", z.ArrivalCheckpoint);
            S(u, "b2Indicator", z.CarIndicator);
            S(u, "b2From", z.BreachFrom);
            Gate(c, u, "cellDoor", DoorCellC);
            Gate(c, u, "passageDoor", DoorPassage);
            Gate(c, u, "holdingDoor", DoorHoldingInner);
            Gate(c, u, "shutter", DoorShutter);
            Gate(c, u, "plantDoor", DoorPlant);
            S(u, "siren", z.Siren);
            S(u, "recallScreen", z.RecallScreen);
            S(u, "controlCheckpoint", z.ControlCheckpoint);
            S(u, "finalScreen", z.FinalScreen);
            S(u, "machineHum", z.MachineHum);
            S(u, "ventilation", z.Ventilation);
            S(u, "normalExit", z.NormalExit);
            if (c.DoorByName.TryGetValue(DoorPlantRoom, out RaycastDoor2D exitDoor)) S(u, "exitDoor", exitDoor);
            else Report.AppendLine("3구역: 문 " + DoorPlantRoom + "을 못 찾아 exitDoor를 잇지 못했다.");
            SArray(u, "guideLights", z.GuideLights.ConvertAll(o => (Object)o));
            SArray(u, "offOnBreach", z.OffOnBreach.ConvertAll(o => (Object)o));
            SArray(u, "roomLights", z.RoomLights.ConvertAll(o => (Object)o));
            SArray(u, "reserveLights", z.ReserveLights.ConvertAll(o => (Object)o));
            SArray(u, "signalScreens", z.SignalScreens.ConvertAll(o => (Object)o));
            SArray(u, "breakers", z.Breakers.ConvertAll(o => (Object)o));

            var so = new SerializedObject(u);
            so.FindProperty("liftCar").rectValue = URect(72, -24, 74, -21);
            Rects(so, "liftArea", URect(30, -37, 63, 5), URect(62, -27, 71, -19), URect(63, -37, 75, -27));
            so.FindProperty("holdingTrigger").rectValue = URect(124, -34, 127, -31);
            // 07이 다니는 곳: 수용 구역과 회수 통로. 내부 조종실(차단문 안쪽)에는 들어가지 않는다.
            Rects(so, "b2Area", URect(117, -39, 128, -27), URect(127, -35, 132, -25));
            so.ApplyModifiedPropertiesWithoutUndo();

            // 장치와 진행을 잇는다
            if (c.H.Lift != null) OnUse(c.H.Lift, "onCalled", u.OnElevatorCalled);
            else Report.AppendLine("3구역: 2구역 엘리베이터(ElevatorArrival)를 못 찾아 첫 추격을 잇지 못했다.");
            if (c.H.LiftButton != null) OnUse(c.H.LiftButton, "onUsed", u.Descend);
            else Report.AppendLine("3구역: 엘리베이터 B2 버튼을 못 찾았다.");
            OnUse(z.Recall, "onUsed", u.Recall);
            OnUse(z.Reactivate, "onUsed", u.Reactivate);
            OnUse(z.Lever, "onUsed", u.CutLink);
        }

        private static void Gate(Ctx c, UndergroundFlow u, string field, string door)
        {
            if (c.Gates.TryGetValue(door, out StoryGate gate)) S(u, field, gate);
            else Report.AppendLine("3구역: 문 " + door + "을 못 찾아 " + field + "을 잇지 못했다.");
        }

        #endregion
    }
}
