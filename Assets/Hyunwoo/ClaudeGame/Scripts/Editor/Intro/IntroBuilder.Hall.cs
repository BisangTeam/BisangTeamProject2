using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀. 472번 문 위의 띠(11~31 × 1~4)와 본체(18~31 × 5~15), 정문 앞(23~26 × 16~19)으로 된 ㄱ자 공간.
    // 동쪽 벽에 원무과·수납 창구, 가운데 대기석과 기둥, 서쪽 벽에 1층 안내도.
    // 병동은 북쪽 유리문(14,0)과 환자 휴게실(10,2)로 열려 있다. 진료동 쪽 문(32,10)은 반대편에서 빗장이 걸려 있다.
    public static partial class IntroBuilder
    {
        private static void BuildMainHall(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 원무과·수납: 동쪽 벽을 등진 창구 셋, 뒤에 직원 책상 ──
            for (int i = 0; i < 3; i++)
            {
                float y = 6.15f + i * 1.3f;
                F(c, RaycastPropKind.Counter, 30.0f, y, FaceW, "Reception Counter (창구 " + (i + 1) + ")");
                Transform staff = Group(c, "Reception Monitor " + (i + 1), 30.0f, y, FaceW);
                Box(staff, "Box_Monitor", 0.25f, -0.18f, 0.46f, 0.07f, 0.755f, 0.32f, DarkC, dark, PropTex("console_on"), dark, dark);
                Box(staff, "Box_Printer", -0.55f, -0.2f, 0.36f, 0.3f, 0.755f, 0.14f, MetalC, PropTex("machine_side"), PropTex("machine_side"),
                    PropTex("machine_side"), PropTex("metal_top"));
                Chair(c, 30.75f, y + 0.1f, FaceW);
            }
            F(c, RaycastPropKind.FileCabinet, 31.75f, 5.35f, FaceW, "Reception Files");
            F(c, RaycastPropKind.FileCabinet, 31.75f, 10.0f - 0.95f, FaceW, "Reception Files");
            Paper(c, c.Records.Hospital.Reception, 30.05f, 7.45f, 1.125f, "paper_memo", Sheet, 100f);
            // 번호표 발급기
            Transform kiosk = Block(c, "Ticket Kiosk (번호표)", 29.2f, 10.05f, FaceW, 0.42f, 0.36f, 1.18f, PropTex("machine_released"));
            Box(kiosk, "Box_Slot", 0f, 0.16f, 0.2f, 0.06f, 0.92f, 0.05f, DarkC, dark, dark, dark, dark);
            DecorFit(c, T("sign_reception2"), 32, 7, 'W', 0f, 0.8f, 0.13f);
            DecorFit(c, T("queue_board"), 32, 6, 'W', 0f, 0.62f, 0.14f);
            Decor(c, TeamWall("14_wall_clock"), 32, 9, 'W', 0f, 0.78f, 0.15f, 0.15f);

            // ── 대기석: 창구를 보는 세 줄, 가운데 통로를 비운다 ──
            foreach (float x in new[] { 23.0f, 24.85f, 26.7f })
            {
                foreach (float y in new[] { 6.45f, 7.25f, 8.05f }) F(c, RaycastPropKind.WaitingChairs, x, y, FaceE, "Waiting Chairs");
                foreach (float y in new[] { 12.05f, 12.85f, 13.65f }) F(c, RaycastPropKind.WaitingChairs, x, y, FaceE, "Waiting Chairs");
            }

            // ── 기둥 넷 ──
            Texture2D pillar = Surface("wall_lobby");
            Pillar(c, 21.2f, 7.2f, pillar);
            Pillar(c, 21.2f, 12.8f, pillar);
            Pillar(c, 28.6f, 12.8f, pillar);
            Pillar(c, 21.2f, 3.0f, pillar);

            // ── 서쪽 벽: 1층 안내도, 자판기, 화장실 ──
            DecorFit(c, T("board_directory"), 17, 7, 'E', 0f, 0.24f, 0.56f, "Directory Board (1층 안내)");
            DecorFit(c, T("notice_outpatient"), 17, 9, 'E', 0f, 0.38f, 0.36f);
            Carve(Vending(c, 18.22f, 14.4f, FaceE).gameObject, 0.92f, 0.8f);
            Carve(Vending(c, 18.22f, 15.05f, FaceE).gameObject, 0.92f, 0.8f);
            DoorSign(c, "sign_wc", 17, 11, 'E');
            Plant(c, 18.35f, 5.4f);
            Plant(c, 31.6f, 15.6f);

            // ── 위 띠: 472번 문 위, 병동·휴게실 출입구 ──
            DoorSign(c, "sign_ward_up", 13, 0, 'S', 0.2f);
            DoorSign(c, "sign_dayroom2", 10, 1, 'E');
            F(c, RaycastPropKind.Bench, 18.6f, 1.13f, FaceS, "Hall Bench");
            F(c, RaycastPropKind.Bench, 25.4f, 1.13f, FaceS, "Hall Bench");
            Decor(c, TeamWall("09_poster_medical_guide"), 17, 0, 'S', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("12_poster_circulation"), 22, 0, 'S', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("10_poster_handwashing"), 28, 0, 'S', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("18_exit_sign"), 31, 0, 'S', 0f, 0.86f, 0.22f, 0.1f);
            Plant(c, 31.55f, 1.5f);

            // ── 진료동 쪽 문: 홀 쪽에는 손잡이가 없다 ──
            DecorFit(c, T("sign_hall_clinic"), 32, 9, 'W', 0.3f, 0.86f, 0.12f);
            Decor(c, TeamWall("22_warning_no_entry"), 32, 11, 'W', -0.2f, 0.5f, 0.2f, 0.2f);

            // ── 정문 앞: 밖에서 사슬로 감긴 유리문 ──
            Decor(c, T("door_front"), 24, 20, 'N', 0f, 0f, 1.0f, 0.84f, name: "Front Door (정문, 밖에서 잠김)");
            Decor(c, T("door_front"), 25, 20, 'N', 0f, 0f, 1.0f, 0.84f, name: "Front Door (정문, 밖에서 잠김)");
            DecorFit(c, T("sign_front"), 24, 20, 'N', 0.5f, 0.88f, 0.1f);
            Decor(c, TeamWall("01_window_normal"), 26, 20, 'N', 0f, 0.3f, 0.5f, 0.5f);
            F(c, RaycastPropKind.Wheelchair, 26.4f, 16.6f, FaceW, "Wheelchair (정문)");
            FloorDecal(c, PropTex("decal_papers"), 24.6f, 18.8f, 15f, 0.8f, 0.6f);

            // ── 외래 약국 (18~21 × 17~19) ──
            DoorSign(c, "sign_pharmacy2", 22, 17, 'E');
            F(c, RaycastPropKind.Shelf, 18.2f, 17.6f, FaceE, "Pharmacy Shelf");
            F(c, RaycastPropKind.Shelf, 18.2f, 18.8f, FaceE, "Pharmacy Shelf");
            Block(c, "Medicine Cabinet (약품장)", 20.0f, 17.14f, FaceS, 1.0f, 0.4f, 1.8f,
                AssetDatabase_Tex("Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/MedicineCabinet.png"));
            F(c, RaycastPropKind.Desk, 21.0f, 19.82f, FaceN, "Pharmacy Desk");
            Chair(c, 21.0f, 19.2f, FaceS);
            CrateBox(c, 19.0f, 19.6f, 20f, "Carton", false);
            Lamp(c.Lights, 20.0f, 18.5f, 0.32f, 1.8f, true, speed: 3f, name: "Pharmacy Lamp");

            // ── 경비실 (28~31 × 17~19) ──
            DoorSign(c, "sign_guard", 27, 17, 'W');
            F(c, RaycastPropKind.CctvDesk, 31.62f, 18.4f, FaceW, "Guard CCTV Desk");
            Chair(c, 31.0f, 18.4f, FaceE);
            HideLocker(c, 28.4f, 19.86f, FaceN, "Guard Locker");
            Paper(c, c.Records.Hospital.Guard, 31.55f, 17.95f, 0.765f, "paper_clipboard", Sheet, 80f);
            Decor(c, TeamWall("17_electrical_panel"), 29, 16, 'S', 0f, 0.45f, 0.26f, 0.32f);
            Lamp(c.Lights, 29.8f, 18.4f, 0.34f, 1.7f, false, name: "Guard Lamp");

            // ── 1층 화장실 (13~16 × 12~13) ──
            F(c, RaycastPropKind.Sink, 14.0f, 12.23f, FaceS, "Sink");
            F(c, RaycastPropKind.Sink, 15.0f, 12.23f, FaceS, "Sink");
            Decor(c, PropTex("mirror"), 14, 11, 'S', 0f, 0.48f, 0.22f, 0.26f);
            Decor(c, PropTex("mirror"), 15, 11, 'S', 0f, 0.48f, 0.22f, 0.26f);
            for (int i = 0; i < 2; i++)
                Block(c, "Stall Wall", 13.5f + i * 1.1f, 13.82f, 0f, 0.05f, 0.7f, 1.6f, PropTex("locker_side"), carve: false);
            Lamp(c.Lights, 14.8f, 12.9f, 0.3f, 1.5f, true, speed: 6f, name: "Restroom Lamp");

            // ── 홀 조명: 472번 문을 지나야 켜진다 ──
            Vector2[] lamps =
            {
                new(12.6f, 2.6f), new(16.4f, 2.6f), new(20.4f, 2.6f), new(24.4f, 2.6f), new(28.4f, 2.6f),
                new(20.0f, 6.8f), new(24.0f, 6.8f), new(28.0f, 6.8f),
                new(20.0f, 10.4f), new(24.0f, 10.4f), new(28.0f, 10.4f),
                new(20.0f, 14.0f), new(24.0f, 14.0f), new(28.0f, 14.0f), new(24.8f, 17.8f)
            };
            for (int i = 0; i < lamps.Length; i++)
                Lamp(c.HallLights, lamps[i].x, lamps[i].y, 0.52f, 3.1f, i == 6 || i == 12, speed: 2f);
            c.HallLights.gameObject.SetActive(false);
            Lamp(c.Lights, 14.5f, 4.6f, 0.26f, 1.6f, false, false, name: "Hall Emergency Light");
            Lamp(c.Lights, 30.9f, 7.5f, 0.2f, 1.4f, false, false, name: "Reception Monitor Glow");

            Ambient(c, "Hall Air (환기구)", 24.5f, 5.3f, ProcLoopClip.AirVent, 0.2f, 7f);
            Ambient(c, "Hall Vending Hum (자판기)", 18.4f, 14.7f, ProcLoopClip.PowerHum, 0.18f, 3.5f);

            Cue(c, "Cue · 메인 홀 진입", 14.5f, 4.4f, 2.0f, 0.5f, c.Director.OnEnterHall);
        }

        private static Texture2D AssetDatabase_Tex(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
