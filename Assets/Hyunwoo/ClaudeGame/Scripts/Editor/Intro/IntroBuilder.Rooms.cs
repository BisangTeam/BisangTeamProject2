using System.Collections.Generic;
using Hyunwoo._Scripts.Lighting;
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
        // 후문 반입실 1~4 × 16~17. 처음 눈을 뜨는 작은 방. 닫힌 후문 (2,18)과 화분 하나뿐이다.
        // 들어설 때 방 이름은 띄우지 않는다 (StartRoomName, WireDirector).
        private static void BuildStartRoom(Ctx c)
        {
            Plant(c, 4.62f, 16.35f);
            Lamp(c.Lights, 3.0f, 17.0f, 0.32f, 1.8f, false, name: "Back Room Lamp");
        }

        // 물품 창고 1~4 × 13~14. 문은 아래 (2,15) 반입실, 오른쪽 (5,14) 반입 전실. 들르지 않아도 된다.
        // 막 들어온 택배 상자 세 개 위에 반입 물품 확인서가 있다.
        private static void BuildStorage(Ctx c)
        {
            foreach (float x in new[] { 1.3f, 1.79f, 2.28f })
                Prop(c, RaycastPropKind.Shelf, x, 13.1f, FaceS, "Supply Rack");
            Prop(c, RaycastPropKind.Shelf, 1.1f, 14.50f, FaceE, "Supply Rack");
            float stackTop = ParcelStack(c, 3.3f, 13.32f, FaceS, "Parcel Boxes (택배 상자)");
            Paper(c, c.Records.IntakeCheck, 3.31f, 13.31f, stackTop + 0.002f, "paper_form", Sheet, 100f);

            // 혈액팩이 하나 남은 냉장 카트 (선택)
            Transform cooler = Cart(c, 4.55f, 13.42f, FaceW, "Cold Cart (냉장 카트)", false);
            Box(cooler, "Box_Cooler", 0f, 0.05f, 0.5f, 0.6f, 0.25f, 0.45f, PaperC, T("cooler_front"), T("cooler_side"), T("cooler_side"), T("cooler_top"));
            BloodPack(c, 4.53f, 13.44f, 0.71f, 12f);
            Prop(c, RaycastPropKind.Pipe, 4.9f, 13.10f, 0f, "Exposed Pipe");

            Lamp(c.Lights, 3.0f, 14.10f, 0.45f, 2.4f, false, speed: 3f, name: "Linen Storage Lamp");
        }

        // 반입 전실 6~9 × 13~17. 왼쪽 문 둘 (5,14) 창고·(5,17) 반입실, 위쪽 (8,12) 무거운 문 (나가면 직원 복도).
        private static void BuildAnte(Ctx c)
        {
            // 검수대: 반입실 업무 인수인계서와 켜진 채 버려진 심전도 모니터
            Prop(c, RaycastPropKind.Desk, 9.85f, 15.30f, FaceW, "Inspection Table (검수대)");
            Paper(c, c.Records.BayHandover, 9.9f, 15.55f, DeskTop, "paper_form", Sheet, 76f);

            // 삑삑 소리는 여기서만 난다. 아주 작게, 가까이 가야 들린다.
            Transform monitor = Group(c, "Patient Monitor (삑삑)", 9.86f, 15.12f, FaceW);
            Texture2D dark = PropTex("metal_dark");
            Box(monitor, "Box_Monitor", 0f, 0f, 0.36f, 0.22f, DeskTop, 0.3f, DarkC, T("monitor_ecg"), dark, dark, dark);
            GameObject beep = Go("Beep", monitor, P(9.86f, 15.12f));
            var source = beep.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.4f;
            source.maxDistance = 2.4f;
            source.dopplerLevel = 0f;
            source.volume = 0.14f;
            S(beep.AddComponent<ProcLoop>(), "clip", (int)ProcLoopClip.MonitorBeep);
            Lamp(c.Lights, 9.6f, 15.12f, 0.18f, 0.7f, false, false, name: "Monitor Screen Glow");

            Prop(c, RaycastPropKind.Sink, 8.6f, 17.89f, FaceN, "Hand Sink");
            FloorDecal(c, T("mat_disinfect"), 7.2f, 15.60f, 0f, 1.2f, 0.8f);
            Cart(c, 7.4f, 17.30f, 70f, "Hand Cart (운반 카트)", true);
            CrateBox(c, 9.55f, 13.25f, FaceS, "Pallet Crate (반입분)", true);
            CrateBox(c, 9.6f, 17.62f, 196f, "Cartons", false);

            Decor(c, T("sign_storage"), 5, 13, 'E', 0f, 0.72f, 0.5f, 0.12f);
            Decor(c, T("sign_fire_door"), 7, 12, 'S', 0f, 0.62f, 0.46f, 0.2f);
            Decor(c, TeamWall("16_emergency_light"), 9, 12, 'S', 0.3f, 0.86f, 0.2f, 0.09f);
            DecorFit(c, T("notice_ante"), 7, 18, 'N', 0f, 0.4f, 0.28f, "notice_ante");

            Lamp(c.Lights, 8.0f, 15.00f, 0.5f, 2.6f, false);
            Lamp(c.Lights, 8.5f, 13.40f, 0.3f, 1.6f, false, false, name: "Emergency Light (무거운 문)");

            Cue(c, "Cue · 반입 전실", 6.15f, 15.5f, 0.3f, 4.6f, c.Director.OnEnterStorage);
            Cue(c, "Cue · 무거운 문 앞", 8.5f, 13.35f, 2.4f, 0.7f, c.Director.OnNearHeavyDoor);
        }

        // 직원 탈의실 12~15 × 6~9. 문은 서쪽 (11,7), 직원 복도 북쪽 갈래에서 들어온다. 동쪽 벽 너머가 메인 홀이다.
        // 남쪽 벽 아래 (13,10)이 관리실로 이어지는 환풍구다 (덮개 고정이 부서져 뜯긴다, IntroBuilder.Vents.cs). 바람 소리는 그 구멍에서 난다.
        // 환풍구 앞 (13,9)은 비운다: 기어 나와 설 자리이고, 철망이 방 어디서든 보여야 한다.
        private static void BuildLockerRoom(Ctx c)
        {
            // 북쪽 벽에 사물함 두 줄 (가운데는 비워 둔다), 남쪽 벽 서쪽 끝에 세 칸 더. 숨을 수 있는 칸은 둘.
            foreach (float x in new[] { 12.2f, 12.42f, 12.64f, 12.86f, 13.08f, 14.3f, 14.52f, 14.74f })
                Locker(c, x, 6.13f, FaceS, Mathf.Approximately(x, 12.64f) || Mathf.Approximately(x, 14.52f), "Staff Locker");
            foreach (float x in new[] { 12.2f, 12.42f, 12.64f })
                Locker(c, x, 9.87f, FaceN, false, "Staff Locker");
            Prop(c, RaycastPropKind.Bench, 13.9f, 7.95f, FaceS, "Locker Bench");
            BloodPack(c, 13.65f, 7.95f, 0.48f, 70f);
            // 가운 한 벌이 걸린 옷걸이 (북동쪽 구석)
            CoatRack(c, 15.62f, 6.42f);
            // 물 떨어지는 소리가 나는 자리: 잠기지 않는 세면대 (동쪽 벽)
            Prop(c, RaycastPropKind.Sink, 15.895f, 8.45f, FaceW, "Wash Basin");
            FloorDecal(c, T("puddle"), 15.55f, 8.7f, 15f, 0.7f, 0.55f);
            Bin(c, 15.78f, 9.78f, 0f, false);
            // 천장 가까운 급기구. 소리는 내지 않는다 (바람 소리는 남쪽 벽 아래 환풍구에서만 난다).
            Decor(c, SeonhoArt("vent"), 16, 6, 'W', 0f, 0.87f, 0.28f, 0.12f, name: "Vent (탈의실 위 급기구)");
            Decor(c, SeonhoArt("clock"), 12, 5, 'S', 0.25f, 0.76f, 0.16f, 0.16f);
            Lamp(c.Lights, 14.0f, 8.0f, 0.45f, 2.4f, false);
        }

        // 직원 복도: 무거운 문 (8,12)에서 나오는 한 칸 너비 복도 5~15 × 11과 북쪽 갈래 10 × 6~10.
        // 복도 서쪽 끝 (4,11)이 휴게실, 동쪽 끝 (16,11)이 014번 문(메인 홀), 북쪽 갈래 양옆이 사무실 (9,7)·탈의실 (11,7),
        // 남쪽 (11,12)으로 관리실 앞 통로가 갈라진다. 014번 문 쪽 장치·CCTV는 BuildEntry.
        private static void BuildStaffHall(Ctx c)
        {
            // 무거운 문을 나서면 바로 앞(북쪽 벽)에 "메인 홀 →"
            Decor(c, T("sign_hall_right"), 8, 10, 'S', 0f, 0.72f, 0.5f, 0.13f);
            Decor(c, T("sign_staff"), 7, 12, 'N', 0.1f, 0.68f, 0.5f, 0.12f);
            Decor(c, T("sign_rest"), 5, 10, 'S', -0.25f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_office"), 9, 8, 'E', 0f, 0.7f, 0.44f, 0.12f);
            Decor(c, T("sign_locker"), 11, 8, 'W', 0f, 0.7f, 0.44f, 0.12f);
            Decor(c, SeonhoArt("hydrant"), 6, 12, 'N', 0f, 0.22f, 0.3f, 0.44f);
            // 낮은 높이의 긁힌 자국. 누가 덮어 칠한 흔적 위로 다시 났다.
            Decor(c, TeamWall("26_decal_scratches"), 9, 12, 'N', 0.1f, 0.06f, 0.38f, 0.24f);
            // 글자 없는 코르크 게시판 (종이만 꽂혀 있다)과 액자
            DecorFit(c, T("board_cork_plain"), 6, 10, 'S', 0f, 0.36f, 0.34f, "Cork Board (빈 게시판)");
            Frame(c, "pic_lake", 7, 10, 'S', PictureFrame.FrameStyle.LightWood, false, 0.3f);

            // 북쪽 갈래 막다른 끝의 화분
            Plant(c, 10.5f, 6.3f);

            Lamp(c.Lights, 6.4f, 11.5f, 0.45f, 2.4f, false);
            Lamp(c.Lights, 10.0f, 11.5f, 0.42f, 2.4f, false);
            Lamp(c.Lights, 10.5f, 8.2f, 0.36f, 2.0f, false);
        }

        // 직원 휴게실 1~3 × 7~11. 문은 동쪽 벽에 둘: (4,11) 직원 복도, (4,8) 사무실.
        // 가운데 탁자 위 환기시설 보수 요청서, 북동쪽 구석 냉장고 문에 푸딩 메모. 두 문 사이(동쪽 벽 앞)는 비워 둔다.
        private static void BuildRestRoom(Ctx c)
        {
            Prop(c, RaycastPropKind.Desk, 2.35f, 9.4f, FaceS, "Break Table");
            Paper(c, c.Records.VentRequest, 2.5f, 9.45f, DeskTop, "paper_form", Sheet, 205f);
            Chair(c, 2.15f, 9.86f, FaceN);
            Chair(c, 2.65f, 8.95f, FaceS);
            Vending(c, 1.27f, 7.2f, FaceS);
            Fridge(c, 3.82f, 7.18f, FaceS, c.Records.RestMemo);
            Prop(c, RaycastPropKind.Bench, 1.1f, 10.7f, FaceE, "Wall Bench");
            WaterCooler(c, 1.22f, 11.78f);
            Bin(c, 3.8f, 9.85f, 0f, false);
            Decor(c, SeonhoArt("clock"), 2, 6, 'S', 0f, 0.75f, 0.16f, 0.16f);
            Lamp(c.Lights, 2.5f, 8.2f, 0.45f, 2.4f, false);
            Lamp(c.Lights, 2.5f, 10.8f, 0.4f, 2.2f, false);
        }

        // 직원 사무실 5~8 × 6~9. 문은 서쪽 (4,8) 휴게실, 동쪽 (9,7) 직원 복도 북쪽 갈래. 기록물은 두지 않는다.
        private static void BuildOffice(Ctx c)
        {
            Prop(c, RaycastPropKind.Desk, 6.4f, 6.16f, FaceS, "Office Desk");
            Chair(c, 6.45f, 6.62f, FaceN);
            Prop(c, RaycastPropKind.Desk, 8.85f, 9.05f, FaceW, "Office Desk 2");
            Chair(c, 8.38f, 9.1f, FaceE);
            foreach (float x in new[] { 8.06f, 8.3f, 8.54f })
                Prop(c, RaycastPropKind.FileCabinet, x, 6.16f, FaceS, "File Cabinet");
            Prop(c, RaycastPropKind.Shelf, 5.6f, 9.9f, FaceN, "Office Shelf");
            Bin(c, 5.22f, 6.22f, 0f, false);
            DecorFit(c, T("board_shift"), 6, 5, 'S', 0f, 0.38f, 0.44f, "Shift Whiteboard (교대 시간)");
            Decor(c, Decor2("board_calendar"), 4, 9, 'E', 0f, 0.42f, 0.3f, 0.36f);
            Decor(c, SeonhoArt("clock"), 9, 9, 'W', 0f, 0.74f, 0.16f, 0.16f);
            Lamp(c.Lights, 7.0f, 8.0f, 0.5f, 2.4f, false);
        }

        // 직원 복도 동쪽 끝 (12~15 × 11)과 관리실 앞 통로 11 × 12~17.
        // 복도 동쪽 끝 (16,11)이 메인 홀로 들어가는 014번 중앙 홀 연결 출입문. CCTV(CAM 04)는 북쪽 벽 (12,10) 위에서 복도 끝 문과 표시등을 비춘다.
        // 맞은편 남쪽 벽 (12,12) 위쪽 환기구에서 무언가가 나와 카메라를 뜯는다 (IntroDirector.OnRemoteUnlock).
        private static void BuildEntry(Ctx c)
        {
            // 014번 문 옆 남쪽 벽의 전자 잠금 장치와 표시등, 북쪽 벽의 문 번호판과 출입 통제 안내문(기록물, 벽에서 바로 읽는다)
            c.LampLocked = Decor(c, T("lock_red"), 15, 12, 'N', 0.3f, 0.42f, 0.13f, 0.2f, name: "Hall Door Lock (잠김)");
            c.LampOpen = Decor(c, T("lock_green"), 15, 12, 'N', 0.3f, 0.42f, 0.13f, 0.2f, name: "Hall Door Lock (해제)");
            c.LampOpen.SetActive(false);
            DecorFit(c, T("sign_h1"), 15, 10, 'S', 0.22f, 0.8f, 0.1f, "Door Plate 014");
            WallRecord(c, c.Records.EntryNotice, T("notice_h1"), 14, 10, 'S', 0.1f, 0.3f, 0.4f, "Notice (출입 통제 안내문)");
            Decor(c, T("sign_control"), 10, 12, 'N', 0.25f, 0.7f, 0.48f, 0.12f);
            c.HallDoorPoint = Point(c.Points, "Hall Door 014", 16.5f, 11.5f);
            c.HallBeyond = Point(c.Points, "Behind Hall Door", 18.6f, 11.5f);

            // 남쪽 벽 위쪽 환기구 (벽 속 덕트 자리로 이어진다). 사건 뒤에는 덮개가 떨어져 있다.
            GameObject vent = Decor(c, SeonhoArt("vent"), 12, 12, 'N', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (닫힘)");
            GameObject ventOpen = Decor(c, T("vent_open"), 12, 12, 'N', 0f, 0.76f, 0.3f, 0.18f, name: "Vent (뜯김)");
            GameObject cover = FloorDecal(c, SeonhoArt("vent"), 12.7f, 11.62f, 28f, 0.62f, 0.38f);
            c.VentPoint = Point(c.Points, "Vent", 12.5f, 11.8f);

            // 북쪽 벽의 카메라 (CAM 04). 복도 끝 014번 문을 비춘다.
            GameObject cam = Decor(c, T("cctv_cam"), 12, 10, 'S', 0f, 0.76f, 0.26f, 0.18f, name: "CCTV CAM 04");
            GameObject camBroken = Decor(c, T("cctv_broken"), 12, 10, 'S', 0f, 0.7f, 0.26f, 0.26f, name: "CCTV CAM 04 (뜯김)");
            GameObject scratches = Decor(c, TeamWall("26_decal_scratches"), 13, 10, 'S', -0.2f, 0.46f, 0.42f, 0.3f, name: "Scratches (사건 뒤)");
            GameObject debris = FloorDecal(c, T("debris"), 12.95f, 11.45f, 40f, 0.9f, 0.8f);
            c.CameraPoint = Point(c.Points, "CCTV CAM 04", 12.5f, 10.3f);
            StoryCue under = Cue(c, "Cue · 뜯긴 카메라 아래 (사건 뒤)", 12.6f, 11.5f, 1.4f, 1.0f, c.Director.OnBrokenCamera);

            // 카메라 아래 비품함과 복도 끝 천장등. 사건 뒤에는 비품함이 복도를 따라 쓰러지고 등이 깨져 지직거린다.
            // 쓰러진 비품함은 북쪽 벽에 붙어 누워, 남쪽으로 지나갈 틈(1.2m 남짓)을 남긴다.
            GameObject cabinet = SupplyCabinet(c, 12.2f, 11.1f, FaceS, true, "Supply Cabinet (서 있음)").gameObject;
            GameObject cabinetFallen = SupplyCabinet(c, 12.75f, 11.28f, FaceE + 8f, false, "Supply Cabinet (쓰러짐)").gameObject;
            GameObject lamp = Lamp(c.Lights, 14.6f, 11.5f, 0.5f, 2.4f, false, name: "Entry Lamp");
            GameObject lampBroken = Lamp(c.Lights, 14.6f, 11.5f, 0.45f, 2.2f, true, false, 11f, "Entry Lamp (깨짐)");
            CeilingFixture(lampBroken, true);
            GameObject glass = FloorDecal(c, T("glass"), 14.65f, 11.6f, 20f, 0.8f, 0.64f);

            c.CameraIntact.AddRange(new[] { vent, cam, cabinet, lamp });
            c.CameraBroken.AddRange(new[] { ventOpen, cover, camBroken, scratches, debris, under.gameObject, cabinetFallen, lampBroken, glass });
            foreach (GameObject go in c.CameraBroken) go.SetActive(false);

            // 카메라 아래 비상등. 사건 뒤에도 켜져 있어 쓰러진 비품함이 보인다.
            Lamp(c.Lights, 12.4f, 11.45f, 0.4f, 1.7f, false, false, name: "Emergency Light (카메라 아래)");

            Lamp(c.Lights, 11.5f, 14.5f, 0.38f, 2.2f, true, speed: 4f, name: "Corridor Lamp");

            Cue(c, "Cue · 014번 문 앞", 15.35f, 11.5f, 1.1f, 1.0f, c.Director.OnHallDoorSeen);
            Cue(c, "Cue · 관리실 기계음", 11.5f, 12.4f, 0.9f, 0.4f, c.Director.OnHearMachines);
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
            Paper(c, c.Records.DoorCheck, 15.8f, 16.14f, 0.765f, "paper_clipboard", Sheet, 96f);
            // 서쪽 벽 게시판에 휴가 일정표 (기록물, 벽에서 바로 읽는다)
            WallRecord(c, c.Records.LeaveSchedule, T("board_cork_leave"), 12, 17, 'E', -0.12f, 0.42f, 0.26f, "Cork Board (직원 휴가 일정표)");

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

            // 관리실 문은 안에서 잠겨 있다. 탈의실 환풍구로 기어 들어와(환풍구 튜토리얼) 문 안쪽 걸쇠를 푼다.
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
