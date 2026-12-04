using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀 (x 17~33, y 6~13). 위쪽 넓은 띠(y 6~9)와 아래 대기 공간(x 17~27, y 10~13), 오른쪽 아래 구석에 화장실 둘.
    // 472번 문은 서쪽 벽 (16,9). 북쪽 벽에 1구역 병동 입구(20,5)와 2구역 문(31,5, 저쪽에서 잠김), 남쪽 벽 가운데가 정문(밖에서 잠김).
    // 북쪽 벽 가운데 앞에 ㄷ자 원무과 접수대가 있다. 트인 쪽이 북쪽 벽을 향해, 직원은 벽과 접수대 사이로 드나든다.
    public static partial class IntroBuilder
    {
        private static void BuildMainHall(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── ㄷ자 접수대: 남쪽(대기석 쪽)으로 창구 둘, 양옆으로 팔 ──
            F(c, RaycastPropKind.Counter, 23.86f, 7.55f, FaceS, "Reception Counter (창구 1)");
            F(c, RaycastPropKind.Counter, 25.14f, 7.55f, FaceS, "Reception Counter (창구 2)");
            F(c, RaycastPropKind.Counter, 23.03f, 7.09f, FaceW, "Reception Counter (서쪽)");
            F(c, RaycastPropKind.Counter, 25.97f, 7.09f, FaceE, "Reception Counter (동쪽)");
            for (int i = 0; i < 2; i++)
            {
                float x = 23.86f + i * 1.28f;
                Transform staff = Group(c, "Reception Monitor " + (i + 1), x, 7.55f, FaceS);
                Box(staff, "Box_Monitor", 0.3f, -0.22f, 0.46f, 0.07f, 0.755f, 0.32f, DarkC, dark, PropTex(i == 0 ? "console_on" : "console_off"), dark, dark);
                Box(staff, "Box_Printer", -0.6f, -0.22f, 0.36f, 0.3f, 0.755f, 0.14f, MetalC, PropTex("machine_side"), PropTex("machine_side"),
                    PropTex("machine_side"), PropTex("metal_top"));
                Chair(c, x + 0.1f, 6.95f, FaceS + (i == 0 ? 0f : 25f));
            }
            DeskThings(c, 23.03f, 7.09f, FaceW, 1.12f, (Thing.Phone, 0.1f), (Thing.Binders, -0.6f));
            DeskThings(c, 25.97f, 7.09f, FaceE, 1.12f, (Thing.Papers, 0.2f), (Thing.Mug, -0.5f));
            Paper(c, c.Records.Hospital.Reception, 24.35f, 7.5f, 1.125f, "paper_memo", Sheet, 100f);
            // 접수대 뒤 북쪽 벽: 서류함, 간판, 번호 표시판, 시계
            F(c, RaycastPropKind.FileCabinet, 22.45f, 6.2f, FaceS, "Reception Files");
            F(c, RaycastPropKind.FileCabinet, 26.55f, 6.2f, FaceS, "Reception Files");
            Bookcase(c, Case.Binders, 27.35f, 6.22f, FaceS);
            DecorFit(c, T("sign_reception2"), 24, 5, 'S', 0.5f, 0.8f, 0.13f);
            DecorFit(c, T("queue_board"), 23, 5, 'S', 0f, 0.6f, 0.14f);
            Decor(c, SeonhoArt("clock"), 26, 5, 'S', 0f, 0.78f, 0.15f, 0.15f);
            // 번호표 발급기 (접수대 서쪽 앞)
            Transform kiosk = Block(c, "Ticket Kiosk (번호표)", 21.95f, 7.85f, FaceS, 0.42f, 0.36f, 1.18f, PropTex("machine_released"));
            Box(kiosk, "Box_Slot", 0f, 0.16f, 0.2f, 0.06f, 0.92f, 0.05f, DarkC, dark, dark, dark, dark);

            // ── 대기석: 접수대를 보는 세 줄, 가운데 통로 두 줄을 비운다 ──
            foreach (float y in new[] { 10.35f, 11.25f, 12.15f })
            foreach (float x in new[] { 19.45f, 20.25f, 22.65f, 23.45f, 25.65f, 26.45f })
                F(c, RaycastPropKind.WaitingChairs, x, y, FaceN, "Waiting Chairs");
            MagazineRack(c, 24.55f, 12.85f, FaceN);

            // ── 기둥 둘 ──
            Texture2D pillar = Surface("wall_lobby");
            Pillar(c, 20.8f, 8.45f, pillar);
            Pillar(c, 28.25f, 8.45f, pillar);

            // ── 서쪽 벽: 472번 문, 1층 안내도, 면회 안내, 자판기 ──
            DecorFit(c, T("board_directory"), 16, 12, 'E', 0f, 0.24f, 0.56f, "Directory Board (1층 안내)");
            DecorFit(c, T("notice_visit"), 16, 7, 'E', 0f, 0.38f, 0.36f);
            Carve(Vending(c, 17.95f, 13.78f, FaceN).gameObject, 0.92f, 0.8f);
            Carve(Vending(c, 18.45f, 13.78f, FaceN).gameObject, 0.92f, 0.8f);
            Plant(c, 17.35f, 6.4f);

            // ── 북쪽 벽: 1구역 병동 입구, 2구역 문 ──
            DoorSign(c, "sign_ward_name", 21, 5, 'S', -0.05f);
            Decor(c, TeamWall("09_poster_medical_guide"), 18, 5, 'S', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("12_poster_circulation"), 28, 5, 'S', 0f, 0.34f, 0.34f, 0.44f);
            DecorFit(c, T("sign_staff_only"), 32, 5, 'S', 0f, 0.74f, 0.11f);
            // 2구역 문 옆 인터폰: 저쪽에서 열어 줘야 들어가는 문
            Decor(c, SeonhoArt("intercom"), 32, 5, 'S', -0.3f, 0.52f, 0.12f, 0.14f, name: "Intercom (2구역 문 옆)");
            Decor(c, TeamWall("22_warning_no_entry"), 30, 5, 'S', 0.1f, 0.5f, 0.2f, 0.2f);
            Decor(c, TeamWall("18_exit_sign"), 33, 5, 'S', 0f, 0.86f, 0.22f, 0.1f);
            Plant(c, 29.6f, 6.35f);

            // ── 동쪽 벽 ──
            Decor(c, TeamWall("10_poster_handwashing"), 34, 7, 'W', 0f, 0.34f, 0.34f, 0.44f);
            Decor(c, TeamWall("17_electrical_panel"), 34, 9, 'W', 0f, 0.45f, 0.26f, 0.32f);

            // ── 남쪽 벽 가운데 정문: 밖에서 사슬로 감긴 유리문 ──
            Decor(c, T("door_front"), 23, 14, 'N', 0f, 0f, 1.0f, 0.84f, name: "Front Door (정문, 밖에서 잠김)");
            Decor(c, T("door_front"), 24, 14, 'N', 0f, 0f, 1.0f, 0.84f, name: "Front Door (정문, 밖에서 잠김)");
            DecorFit(c, T("sign_front"), 23, 14, 'N', 0.5f, 0.88f, 0.1f);
            Decor(c, T("bolt_bar"), 23, 14, 'N', 0.5f, 0.36f, 0.9f, 0.08f, name: "Front Door Chain (사슬)");
            Decor(c, SeonhoArt("window"), 21, 14, 'N', 0f, 0.3f, 0.5f, 0.5f);
            Decor(c, SeonhoArt("window"), 26, 14, 'N', 0f, 0.3f, 0.5f, 0.5f);
            FloorDecal(c, T("mat_disinfect"), 24.0f, 13.45f, 0f, 1.7f, 0.9f);
            F(c, RaycastPropKind.Wheelchair, 26.9f, 13.4f, FaceW + 20f, "Wheelchair (정문)");
            FloorDecal(c, PropTex("decal_papers"), 22.4f, 12.9f, 15f, 0.8f, 0.6f);

            // ── 화장실 둘 (문은 북쪽, 홀 위 띠로 열린다) ──
            DoorSign(c, "sign_wc_m", 30, 10, 'N');
            DoorSign(c, "sign_wc_w", 33, 10, 'N');
            WaterCooler(c, 31.0f, 9.62f);
            Bin(c, 30.45f, 9.72f, 0f, false);
            foreach ((float x0, string tag) in new[] { (29f, "남"), (32f, "여") })
            {
                F(c, RaycastPropKind.Sink, x0 + 1.86f, 11.45f, FaceW, "Sink (" + tag + ")");
                // 칸막이: 벽과 같은 타일을 붙인 낮은 벽돌 칸막이
                Block(c, "Stall Wall (" + tag + ")", x0 + 0.95f, 12.35f, FaceS, 1.9f, 0.1f, 1.6f, T("wall_tile"), T("wall_tile"), carve: false);
                Block(c, "Toilet (" + tag + ")", x0 + 0.5f, 13.6f, FaceN, 0.42f, 0.6f, 0.42f, PropTex("sink_front"), PropTex("sink_front"),
                    PropTex("sink_top"));
                Bin(c, x0 + 1.75f, 13.75f, 0f, false);
                // 변기 옆 벽 비상 호출 버튼
                Decor(c, SeonhoArt("nurse_call"), (int)x0 - 1, 13, 'E', -0.25f, 0.42f, 0.07f, 0.11f, null, "Nurse Call (" + tag + " 화장실)");
                Lamp(c.Lights, x0 + 1.0f, 11.9f, 0.3f, 1.5f, true, speed: 6f, name: "Restroom Lamp (" + tag + ")");
            }
            // 여자 화장실 세면대 위 거울은 깨져 있다
            Decor(c, SeonhoArt("mirror_broken"), 34, 11, 'W', -0.05f, 0.5f, 0.2f, 0.4f, name: "Broken Mirror (여자 화장실)");
            WetFloorSign(c, 30.6f, 12.9f);
            FloorDecal(c, T("puddle"), 32.6f, 12.4f, 0f, 0.8f, 0.6f);
            Ambient(c, "Drip (메인 홀 화장실)", 32.6f, 12.4f, ProcLoopClip.WaterDrip, 0.32f, 3.5f);

            // ── 홀 조명: 472번 문을 지나야 켜진다 ──
            Vector2[] lamps =
            {
                new(18.6f, 7.6f), new(22.0f, 8.6f), new(24.5f, 6.8f), new(27.0f, 8.6f), new(30.4f, 7.6f), new(33.0f, 8.2f),
                new(19.8f, 11.4f), new(23.0f, 11.4f), new(26.2f, 11.4f), new(23.9f, 13.4f)
            };
            for (int i = 0; i < lamps.Length; i++)
                Lamp(c.HallLights, lamps[i].x, lamps[i].y, 0.52f, 3.1f, i == 4 || i == 8, speed: 2f);
            c.HallLights.gameObject.SetActive(false);
            Lamp(c.Lights, 17.5f, 9.5f, 0.24f, 1.5f, false, false, name: "Hall Emergency Light (472번 문 옆)");
            Lamp(c.Lights, 24.5f, 7.0f, 0.2f, 1.4f, false, false, name: "Reception Monitor Glow");
            Lamp(c.Lights, 20.5f, 6.3f, 0.22f, 1.4f, false, false, name: "Ward Entrance Light (1구역 문)");

            Ambient(c, "Hall Air (환기구)", 24.5f, 9.5f, ProcLoopClip.AirVent, 0.2f, 7f);
            Ambient(c, "Hall Vending Hum (자판기)", 18.2f, 13.4f, ProcLoopClip.PowerHum, 0.18f, 3.5f);

            Cue(c, "Cue · 메인 홀 진입", 17.6f, 9.5f, 0.5f, 2.0f, c.Director.OnEnterHall);
        }

        private static Texture2D AssetDatabase_Tex(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
