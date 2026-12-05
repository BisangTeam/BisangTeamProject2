using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 1구역: 내과 병동과 중정 (설계 x 0~29, y -17~4). 평면과 문은 IntroBuilder.HospitalMap.cs, 중정은 IntroBuilder.Garden.cs.
    // 메인 홀 (20,5) 유리문 → 간호사실 앞 → 중정 둘레 복도 → 서쪽 방화문 → 긴 병실 복도 → 꺾인 복도 → 2구역 문 (29,-8).
    // 병실 복도 위로 6인실 셋, 아래로 4인실 셋. 103호와 목욕실을 지나면 복도는 막히고 위로 꺾여, 린넨실·오물처리실 앞을 지나
    // 아래로 다시 꺾였다가 동쪽 끝 2구역 문에 닿는다 (ㄹ자). 병실 복도와 중정 둘레는 서쪽 방화문과 직원 통로 두 군데로 이어져 고리를 이룬다.
    // 철문 S1·S2는 한쪽에서만 빗장을 풀 수 있다. 숨을 곳은 사물함이다 (복도 벽감 셋, 린넨실, 103호, 창고, 투약 준비실, 당직실, 탈의실).
    public static partial class IntroBuilder
    {
        // 6인실은 3줄, 4인실은 2줄. 침대 가운데 y.
        private static readonly float[] SixBedRows = { -15.42f, -14.2f, -12.98f };
        private static readonly float[] FourBedRows = { -8.2f, -6.92f };

        private static void BuildZone1(Ctx c)
        {
            BuildWardCorridor(c);
            BuildSixBedWards(c);
            BuildNorthRooms(c);
            BuildFourBedWards(c);
            BuildSouthRooms(c);
            BuildCourtRing(c);
            BuildWestRooms(c);
            BuildEastRooms(c);
            BuildNurseStation(c);
            BuildCourtyard(c);
            Zone1Flow(c);
            // 액자·프린터·전화·들것·휠체어 (메인 홀 접수대 프린터와 정문 휠체어도 여기서 붙인다)
            BuildGimmicks(c);
            // 2구역 문 숫자판과 그 너머 연구동 전실 (IntroBuilder.LabAnte.cs)
            BuildLabAnte(c);
        }

        #region 병실

        // 병실 한쪽 벽의 침대 줄. 머리를 벽에 붙이고, 머리맡에 협탁, 머리 위 벽에 의료 가스 레일, 침대 사이에 천장 레일 커튼.
        // bare: 시트를 걷어 낸 침대(0부터), noCurtain: 커튼을 떼어 낸 칸(그 침대와 다음 침대 사이)
        private static void BedRow(Ctx c, int x0, float[] rows, bool west, string room, int bare = -1, int noCurtain = -1)
        {
            float bedX = west ? x0 + 0.525f : x0 + 2.475f;
            float cabinetX = west ? x0 + 0.13f : x0 + 2.87f;
            float face = west ? FaceE : FaceW;
            int wallX = west ? x0 - 1 : x0 + 3;
            char wallFace = west ? 'E' : 'W';
            Texture2D drawers = PropTex("desk_drawers"), side = PropTex("desk_side"), top = PropTex("desk_top");
            for (int i = 0; i < rows.Length; i++)
            {
                float y = rows[i];
                string tag = $"{room} {(west ? "W" : "E")}{i + 1}";
                Bed(c, bedX, y, face, "Bed " + tag, i == bare);
                Block(c, "Bedside Cabinet " + tag, cabinetX, y - 0.36f, face, 0.42f, 0.42f, 0.72f, drawers, side, top);
                int cell = Mathf.FloorToInt(y);
                Decor(c, T("headwall"), wallX, cell, wallFace, y - (cell + 0.5f), 0.6f, 0.6f, 0.13f, null, "Headwall " + tag);
                if (i < rows.Length - 1 && i != noCurtain)
                    Prop(c, RaycastPropKind.Curtain, west ? x0 + 0.5f : x0 + 2.5f, (y + rows[i + 1]) * 0.5f, FaceN, "Bed Curtain " + tag,
                        new Vector2(2.0f, 0.1f));
            }
        }

        // 링거대: 침대 머리 옆 (협탁 반대쪽)
        private static void Drip(Ctx c, int x0, float row, bool west) =>
            Prop(c, RaycastPropKind.IVStand, west ? x0 + 0.2f : x0 + 2.8f, row + 0.36f, 0f, "IV Stand");

        // 북쪽 바깥벽 창 두 짝 (설계 벽 칸 wx, wy의 남쪽 면). broken이면 오른쪽 짝 유리가 깨져 있고 위험 테이프를 둘러 놓았다.
        private static void OuterWindows(Ctx c, int wx, int wy, bool broken = false)
        {
            Decor(c, SeonhoArt("window"), wx, wy, 'S', -0.21f, 0.36f, 0.4f, 0.4f, null, "Window");
            Decor(c, SeonhoArt(broken ? "window_broken" : "window"), wx, wy, 'S', 0.21f, 0.36f, 0.4f, 0.4f, null,
                broken ? "Window (깨짐)" : "Window");
            if (!broken) return;
            // 창보다 살짝 앞에 띄워 창 그림에 가려지지 않게 한다.
            GameObject tape = Decor(c, SeonhoArt("caution_tape"), wx, wy, 'S', 0.21f, 0.47f, 0.56f, 0.16f, null, "Caution Tape (깨진 창)");
            if (tape != null) tape.transform.position += tape.transform.up * 0.01f;
        }

        // 6인실 (x0 ~ x0+2, y -16 ~ -13). 문은 남쪽 가운데 (x0+1, -12), 북쪽은 바깥벽 창.
        private static void BuildSixBedWards(Ctx c)
        {
            foreach (int x0 in new[] { 5, 9, 13 })
            {
                // 102호(넘어진 의자·핏자국)만 창 한 짝이 깨져 있다
                OuterWindows(c, x0 + 1, -17, broken: x0 == 9);
                F(c, RaycastPropKind.Sink, x0 + 2.62f, -12.125f, FaceN, "Ward Sink");
                Bin(c, x0 + 2.2f, -12.11f, 0f, true);
            }

            // ── 101호: 아직 사람이 지내던 방 같다 ──
            BedRow(c, 5, SixBedRows, true, "101");
            BedRow(c, 5, SixBedRows, false, "101");
            Drip(c, 5, SixBedRows[0], true);
            Drip(c, 5, SixBedRows[1], false);
            DeskThings(c, 5.13f, SixBedRows[1] - 0.36f, FaceE, 0.72f, (Thing.Vase, 0f));
            DeskThings(c, 7.87f, SixBedRows[2] - 0.36f, FaceW, 0.72f, (Thing.Mug, 0.05f));
            Chair(c, 6.35f, -14.05f, FaceW + 15f);
            Wardrobe(c, 5.5f, -12.15f, FaceN);
            // 동쪽 셋째 침대는 커튼을 발치까지 쳐 두었다
            Prop(c, RaycastPropKind.Curtain, 6.92f, -12.98f, FaceE, "Bed Curtain 101 E3 (발치)", new Vector2(2.4f, 0.1f));
            Lamp(c.Lights, 6.5f, -14.2f, 0.3f, 2.3f, false, name: "101 Lamp");

            // ── 102호: 시트를 걷어 낸 침대, 넘어진 의자, 떼어 낸 커튼 ──
            BedRow(c, 9, SixBedRows, true, "102", bare: 1, noCurtain: 0);
            BedRow(c, 9, SixBedRows, false, "102");
            Drip(c, 9, SixBedRows[2], false);
            Chair(c, 10.2f, -14.6f, 100f);
            F(c, RaycastPropKind.Wheelchair, 10.5f, -15.55f, FaceS + 25f, "Wheelchair 102");
            FloorDecal(c, PropTex("decal_blood"), 9.9f, -14.15f, 30f, 0.6f, 0.5f);
            FloorDecal(c, PropTex("decal_papers"), 10.6f, -13.4f, 70f, 0.7f, 0.5f);
            Decor(c, T("blood_smear"), 8, -15, 'E', 0.35f, 0.34f, 0.5f, 0.2f, null, "Blood smear 102");
            Wardrobe(c, 9.5f, -12.15f, FaceN);
            Lamp(c.Lights, 10.5f, -14.2f, 0.26f, 2.2f, false, name: "102 Lamp");

            // ── 103호: 호출등이 켜진 채다. 심전도 모니터가 아직 울린다 ──
            BedRow(c, 13, SixBedRows, true, "103");
            BedRow(c, 13, SixBedRows, false, "103");
            Drip(c, 13, SixBedRows[2], false);
            Drip(c, 13, SixBedRows[0], true);
            Transform ecg = Block(c, "ECG Monitor Cart (심전도)", 14.62f, -13.55f, FaceW, 0.4f, 0.4f, 0.95f, PropTex("console_side"));
            Box(ecg, "Box_Screen", 0f, 0.05f, 0.36f, 0.06f, 0.95f, 0.28f, DarkC, PropTex("console_on"), PropTex("metal_dark"), PropTex("metal_dark"),
                PropTex("metal_dark"));
            FoldingScreen(c, 14.5f, -15.55f, FaceS);
            HideLocker(c, 13.5f, -12.14f, FaceN, "Locker 103");
            Ambient(c, "ECG Beep (103호 심전도)", 14.62f, -13.55f, ProcLoopClip.MonitorBeep, 0.26f, 5f);
            Lamp(c.Lights, 14.5f, -14.2f, 0.26f, 2.2f, true, speed: 5f, name: "103 Lamp");
            Lamp(c.Lights, 14.62f, -13.55f, 0.18f, 1.2f, false, false, name: "103 Monitor Glow");
        }

        // 4인실 (x0 ~ x0+2, y -9 ~ -7). 문은 북쪽 가운데 (x0+1, -10). 남쪽 벽 너머는 중정 위 복도다.
        private static void BuildFourBedWards(Ctx c)
        {
            foreach (int x0 in new[] { 3, 7, 11 })
            {
                F(c, RaycastPropKind.Sink, x0 + 2.55f, -8.875f, FaceS, "Ward Sink");
                Bin(c, x0 + 0.55f, -8.88f, 0f, true);
                Wardrobe(c, x0 + 1.5f, -6.15f, FaceN);
                Tv(c, x0, -10, 'S');
            }

            // ── 104호 ──
            BedRow(c, 3, FourBedRows, true, "104");
            BedRow(c, 3, FourBedRows, false, "104");
            Drip(c, 3, FourBedRows[1], true);
            DeskThings(c, 5.87f, FourBedRows[0] - 0.36f, FaceW, 0.72f, (Thing.Books, 0f));
            Chair(c, 4.45f, -7.55f, FaceE - 30f);
            Lamp(c.Lights, 4.5f, -7.6f, 0.28f, 2.0f, false, name: "104 Lamp");

            // ── 105호: 비워 둔 방. 매트리스만 남고 짐은 상자에 담겨 있다 ──
            BedRow(c, 7, FourBedRows, true, "105", bare: 0);
            BedRow(c, 7, FourBedRows, false, "105", bare: 1);
            CrateBox(c, 8.22f, -6.62f, 15f, "Belongings Box (짐 상자)", false);
            PlantDead(c, 9.75f, -6.25f);
            Lamp(c.Lights, 8.5f, -7.6f, 0.24f, 2.0f, false, name: "105 Lamp");

            // ── 106호: 협탁 위에 접힌 쪽지 ──
            BedRow(c, 11, FourBedRows, true, "106");
            BedRow(c, 11, FourBedRows, false, "106", noCurtain: 0);
            Chair(c, 12.45f, -8.25f, FaceW + 10f);
            Drip(c, 11, FourBedRows[0], true);
            Paper(c, c.Records.Hospital.PatientNote, 11.13f, FourBedRows[1] - 0.36f, 0.725f, "paper_memo", Sheet, 30f);
            Lamp(c.Lights, 12.5f, -8.3f, 0.24f, 1.9f, true, speed: 6f, name: "106 Lamp");
        }

        #endregion

        #region 병실 복도

        private static void BuildWardCorridor(Ctx c)
        {
            // ── 문 옆 이름판 (문 쪽으로 붙인다) ──
            (string tex, int x, int y, char face)[] signs =
            {
                ("sign_dayroom2", 3, -12, 'S'), ("sign_101", 7, -12, 'S'), ("sign_102", 11, -12, 'S'), ("sign_103", 15, -12, 'S'),
                ("sign_104", 5, -10, 'N'), ("sign_105", 9, -10, 'N'), ("sign_106", 13, -10, 'N'), ("sign_bath", 17, -10, 'N'),
                ("sign_linen2", 19, -14, 'S')
            };
            foreach (var s in signs) DoorSign(c, s.tex, s.x, s.y, s.face, -0.25f);
            // 꺾인 복도의 문 이름판: 문 쪽으로 붙인다 (E/W 면은 +가 설계 아래쪽)
            DoorSign(c, "sign_dirty", 21, -14, 'S', 0.25f);
            DoorSign(c, "sign_equip_w", 23, -14, 'S', 0.25f);
            DoorSign(c, "sign_pantry", 22, -11, 'E', 0.25f);
            DoorSign(c, "sign_store_w", 24, -10, 'W', -0.25f);
            DoorSign(c, "sign_staff_corr", 22, -9, 'E', 0.25f);
            DecorFit(c, T("sign_staff_only"), 22, -9, 'E', 0.25f, 0.56f, 0.11f);

            // 병실 문 위 호출등. 103호만 켜져 있다.
            foreach ((int x, int y, char face, bool lit) in new[]
                     {
                         (5, -12, 'S', false), (9, -12, 'S', false), (13, -12, 'S', true),
                         (3, -10, 'N', false), (7, -10, 'N', false), (11, -10, 'N', false)
                     })
                Decor(c, T(lit ? "call_1" : "call_0"), x, y, face, 0.4f, 0.9f, 0.12f, 0.06f, null, lit ? "Call Light (켜짐)" : "Call Light");
            Lamp(c.Lights, 13.9f, -11.1f, 0.12f, 0.8f, false, false, name: "103 Call Light Glow");

            // ── 손잡이 ──
            Handrails(c, 'S', new(3, -12), new(4, -12), new(5, -12), new(7, -12), new(9, -12), new(11, -12), new(12, -12), new(13, -12),
                new(15, -12));
            Handrails(c, 'N', new(2, -10), new(3, -10), new(5, -10), new(6, -10), new(7, -10), new(9, -10), new(10, -10), new(11, -10),
                new(13, -10), new(15, -10), new(17, -10));
            // 꺾인 복도: 위 칸(y -13), 내려가는 칸(x 23), 아래 칸(y -8)
            Handrails(c, 'S', new(17, -14), new(19, -14), new(21, -14), new(23, -14), new(24, -9), new(25, -9), new(26, -9), new(27, -9));
            Handrails(c, 'N', new(18, -12), new(19, -12), new(20, -12), new(21, -12), new(23, -7), new(24, -7), new(25, -7), new(26, -7),
                new(28, -7));
            Handrails(c, 'E', new(22, -11), new(22, -9));
            Handrails(c, 'W', new(24, -12), new(24, -10), new(24, -9));

            // ── 벽 ──
            WallPoster(c, "poster_fall", 4, -12, 'S');
            WallPoster(c, "sanitizer", 2, -10, 'N', 0.2f, 0.48f);
            WallPoster(c, "poster_visit", 6, -10, 'N', 0.3f, 0.5f);
            WallPoster(c, "aed_box", 15, -10, 'N', 0.3f, 0.45f);
            // 액자와 벽 전화(22,-12)는 IntroBuilder.Gimmicks.cs에서 건다.
            Decor(c, TeamWall("27_decal_mold_water_damage"), 16, -12, 'S', 0f, 0.62f, 0.5f, 0.36f);
            // 서쪽 끝: 방화문으로 들어오면 정면에 보인다
            DecorFit(c, T("sign_ward_rooms"), 1, -12, 'S', 0f, 0.74f, 0.12f);
            // 동쪽 끝: 길게 오던 복도가 소화전 앞에서 막힌다. 길은 왼쪽(북쪽)으로 꺾인다.
            Decor(c, SeonhoArt("hydrant"), 18, -11, 'W', 0f, 0.2f, 0.29f, 0.42f);
            // 꺾인 복도 벽
            WallPoster(c, "bulletin", 20, -12, 'N', 0.34f);
            WallPoster(c, "poster_touched", 21, -12, 'N');
            WallPoster(c, "poster_hands", 24, -7, 'N');
            WallPoster(c, "poster_cough", 25, -9, 'S', 0.24f, 0.56f);
            // 2구역 문 옆: 소화기함과 비상구 표시
            WallPoster(c, "extinguisher_box", 28, -9, 'S', 0.4f, 0.25f);
            Decor(c, TeamWall("18_exit_sign"), 28, -9, 'S', 0.3f, 0.88f, 0.22f, 0.1f);

            // ── 복도 물건: 한쪽 벽에만 붙여 가운데를 비운다 ──
            WaterCooler(c, 1.2f, -10.89f);
            Bin(c, 1.6f, -10.89f, 0f, false);
            // 102호 문 앞 들것(IntroBuilder.Gimmicks.cs)과 엇갈리게 놓는다. 마주 보면 사람이 지나갈 틈이 없다.
            Block(c, "Linen Cart (린넨 카트)", 9.45f, -10.15f, FaceN, 1.0f, 0.55f, 1.1f, T("crate_linen"), PropTex("metal_dark"), T("crate_linen"));
            Block(c, "Medication Cart (투약 카트)", 12.5f, -10.87f, FaceS, 0.6f, 0.45f, 0.95f, T("drawers_white"), PropTex("locker_side"),
                PropTex("metal_top"));
            DeskThings(c, 12.5f, -10.87f, FaceS, 0.95f, (Thing.Sharps, -0.12f), (Thing.Papers, 0.12f));
            WetFloorSign(c, 16.25f, -10.55f);
            F(c, RaycastPropKind.Wheelchair, 14.5f, -9.22f, FaceN, "Wheelchair (벽감)");
            // 꺾인 복도: 위 칸에 휴지통, 아래 칸 남쪽 벽에 버려진 들것
            Bin(c, 21.45f, -12.87f, 0f, true);
            F(c, RaycastPropKind.Stretcher, 25.4f, -7.18f, FaceE, "Stretcher (병실 복도)");

            // 벽감 사물함 셋: 복도에서 쫓길 때 몸을 숨길 곳 (병실 복도, 꺾인 복도 위 칸, 아래 칸)
            HideLocker(c, 8.5f, -11.86f, FaceS, "Locker (병실 복도 벽감 1)");
            HideLocker(c, 20.5f, -13.86f, FaceS, "Locker (병실 복도 벽감 2)");
            HideLocker(c, 27.5f, -6.14f, FaceN, "Locker (병실 복도 벽감 3)");

            // 모퉁이마다 떨어진 핏방울, 2구역 문 앞까지 끌려간 자국
            FloorDecal(c, T("blood_drops"), 22.6f, -12.6f, 10f, 0.5f, 0.5f);
            FloorDecal(c, T("blood_drops"), 23.45f, -10.3f, 120f, 0.5f, 0.5f);
            FloorDecal(c, T("blood_drops"), 24.6f, -7.6f, 40f, 0.6f, 0.6f);
            FloorDecal(c, T("blood_drag"), 27.3f, -7.5f, 90f, 0.7f, 2.0f);

            float[] lamps = { 2.5f, 6.0f, 9.5f, 13.0f, 16.5f };
            foreach (float x in lamps)
                Lamp(c.Lights, x, -10.5f, 0.34f, 2.2f, x is 16.5f, speed: 3.5f, name: "Ward Corridor Lamp");
            // 꺾인 복도는 등이 드문드문하다. 모퉁이 너머는 어둡다.
            foreach ((float x, float y, bool flicker) in new[] { (18.6f, -12.5f, false), (22.0f, -12.5f, true), (23.5f, -10.4f, false),
                         (25.6f, -7.5f, false), (28.1f, -7.5f, true) })
                Lamp(c.Lights, x, y, 0.3f, 2.0f, flicker, speed: 3.5f, name: "Ward Corridor Lamp");
            Ambient(c, "Ward Air (병실 복도 환기구)", 14.5f, -10.5f, ProcLoopClip.AirVent, 0.2f, 8f);
            Ambient(c, "Ward Air (꺾인 복도 환기구)", 23.5f, -11.0f, ProcLoopClip.AirVent, 0.16f, 6f);

            // ── 서쪽 연결 복도 (방화문 → 병실 복도) ──
            Handrails(c, 'E', new(0, -10), new(0, -9), new(0, -8), new(0, -7));
            Handrails(c, 'W', new(2, -9), new(2, -7));
            WallPoster(c, "extinguisher_box", 2, -8, 'W', 0.4f, 0.25f);
            Lamp(c.Lights, 1.5f, -8.5f, 0.3f, 1.8f, false, name: "Ward Link Lamp");
        }

        #endregion

        #region 병실 복도 위 방

        private static void BuildNorthRooms(Ctx c)
        {
            // ── 환자 휴게실 (x 1~3, y -16~-13) ──
            OuterWindows(c, 2, -17);
            F(c, RaycastPropKind.Bench, 1.13f, -14.3f, FaceE, "Dayroom Sofa (소파)");
            LowTable(c, 1.75f, -14.3f, FaceE);
            DeskThings(c, 1.75f, -14.3f, FaceE, 0.42f, (Thing.Papers, -0.15f), (Thing.Mug, 0.2f));
            Tv(c, 4, -15, 'W');
            Bookcase(c, Case.Light, 3.45f, -15.88f, FaceS);
            PlantTall(c, 1.25f, -15.72f, true);
            Block(c, "Dayroom Table", 3.45f, -13.25f, 0f, 0.9f, 0.9f, 0.72f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Chair(c, 3.45f, -13.8f, FaceS);
            Chair(c, 2.85f, -13.15f, FaceE + 20f);
            DeskThings(c, 3.45f, -13.25f, 0f, 0.72f, (Thing.Books, -0.1f), (Thing.Vase, 0.2f));
            Paper(c, c.Records.Hospital.WardLife, 3.28f, -13.38f, 0.72f, "paper_sheet", Sheet, 8f);
            MagazineRack(c, 1.25f, -12.14f, FaceN);
            Lamp(c.Lights, 2.5f, -14.2f, 0.3f, 2.3f, false, name: "Dayroom Lamp");

            // ── 린넨실 (x 17~19, y -16~-15): 꺾인 복도 북쪽. 사물함 둘. 안쪽 것만 문이 제대로 닫힌다 ──
            Bookcase(c, Case.Medical, 17.11f, -15.4f, FaceE, "Linen Shelf (린넨 선반)");
            Bookcase(c, Case.Medical, 17.11f, -14.85f, FaceE, "Linen Shelf (린넨 선반)");
            Block(c, "Linen Stack (접은 시트)", 18.35f, -15.8f, FaceS, 0.9f, 0.4f, 0.9f, T("crate_linen"), T("crate_linen"), T("crate_linen"));
            HideLocker(c, 19.86f, -15.62f, FaceW, "Locker 린넨실 (안쪽)");
            Locker(c, 19.86f, -15.38f, FaceW, false, "Locker 린넨실 (문 쪽, 문짝이 휘었다)");
            Hamper(c, 17.38f, -14.13f, FaceN);
            Hamper(c, 19.7f, -14.13f, FaceN);
            Lamp(c.Lights, 18.5f, -15.0f, 0.24f, 1.8f, true, speed: 2.5f, name: "Linen Lamp");

            // ── 오물처리실 (x 21~23, y -16~-15) ──
            Block(c, "Slop Sink (오물 싱크)", 21.6f, -15.84f, FaceS, 0.9f, 0.6f, 0.9f, PropTex("sink_front"), PropTex("sink_front"), PropTex("sink_top"));
            Block(c, "Bedpan Washer (변기 세척기)", 22.85f, -15.82f, FaceS, 0.6f, 0.65f, 1.5f, PropTex("machine_side"), PropTex("machine_side"),
                PropTex("metal_top"));
            Bookcase(c, Case.Medical, 21.11f, -15.2f, FaceE);
            Bin(c, 23.8f, -15.2f, FaceW, true);
            Bin(c, 23.8f, -14.75f, FaceW, true);
            Block(c, "Waste Cart (폐기물 운반 카트)", 21.42f, -14.52f, FaceE, 0.7f, 0.6f, 1.0f, T("bin_med"), T("bin_med"), PropTex("metal_dark"));
            Decor(c, SeonhoArt("biohazard"), 22, -17, 'S', 0.3f, 0.48f, 0.17f, 0.22f);
            WallPoster(c, "poster_handrub", 24, -15, 'W');
            FloorDecal(c, T("puddle"), 21.9f, -15.2f, 20f, 0.8f, 0.6f);
            Ambient(c, "Drip (오물처리실 싱크)", 21.6f, -15.6f, ProcLoopClip.WaterDrip, 0.3f, 3.5f);
            Lamp(c.Lights, 22.5f, -15.0f, 0.22f, 1.7f, false, name: "Dirty Utility Lamp");

            // ── 장비 보관실 (x 25~28, y -16~-13): 문은 꺾인 복도 위 칸 동쪽 끝 (24,-13) ──
            F(c, RaycastPropKind.Stretcher, 26.0f, -15.81f, FaceE, "Stretcher (보관)");
            F(c, RaycastPropKind.Stretcher, 26.0f, -15.45f, FaceE, "Stretcher (보관)");
            F(c, RaycastPropKind.Wheelchair, 28.62f, -15.6f, FaceW, "Wheelchair (보관)");
            F(c, RaycastPropKind.Wheelchair, 28.62f, -15.15f, FaceW, "Wheelchair (보관)");
            Cylinders(c, 27.4f, -15.86f, FaceS, true, 3);
            foreach (Vector2 at in new[] { new Vector2(27.35f, -12.3f), new Vector2(27.6f, -12.55f), new Vector2(27.3f, -12.8f) })
                Prop(c, RaycastPropKind.IVStand, at.x, at.y, 0f, "IV Stand (보관)");
            Bookcase(c, Case.Medical, 28.88f, -13.9f, FaceW);
            Transform monitor = Block(c, "Spare Monitor Cart (예비 모니터)", 28.75f, -12.6f, FaceW, 0.4f, 0.4f, 0.95f, PropTex("console_side"));
            Box(monitor, "Box_Screen", 0f, 0.05f, 0.36f, 0.06f, 0.95f, 0.28f, DarkC, PropTex("console_off"), PropTex("metal_dark"),
                PropTex("metal_dark"), PropTex("metal_dark"));
            Lamp(c.Lights, 27.0f, -14.2f, 0.26f, 2.1f, false, name: "Equipment Room Lamp");
        }

        #endregion

        #region 병실 복도 아래 방

        private static void BuildSouthRooms(Ctx c)
        {
            // ── 샤워·목욕실 (x 15~17, y -9~-7) ──
            Block(c, "Bathtub (욕조)", 17.8f, -7.6f, FaceW, 1.7f, 0.75f, 0.55f, PropTex("sink_front"), PropTex("sink_front"), PropTex("sink_top"));
            Prop(c, RaycastPropKind.Curtain, 17.56f, -7.6f, FaceW, "Bath Curtain (욕조 커튼)", new Vector2(1.7f, 0.1f));
            F(c, RaycastPropKind.Sink, 15.78f, -8.875f, FaceS, "Bath Sink");
            Block(c, "Shower Chair (목욕 의자)", 15.35f, -6.45f, FaceE, 0.45f, 0.45f, 0.48f, PropTex("metal_dark"), PropTex("metal_dark"), T("stool_top"));
            Prop(c, RaycastPropKind.Curtain, 15.5f, -7.05f, FaceN, "Shower Curtain", new Vector2(2.0f, 0.1f));
            Hamper(c, 15.25f, -8.85f, FaceS);
            Decor(c, SeonhoArt("nurse_call"), 18, -8, 'W', 0.1f, 0.4f, 0.07f, 0.11f);
            FloorDecal(c, T("puddle"), 16.4f, -6.6f, 0f, 0.8f, 0.6f);
            FloorDecal(c, T("puddle"), 16.95f, -7.3f, 80f, 0.6f, 0.5f);
            Ambient(c, "Drip (샤워·목욕실)", 15.6f, -6.4f, ProcLoopClip.WaterDrip, 0.4f, 4f);
            Lamp(c.Lights, 16.5f, -7.6f, 0.22f, 1.8f, true, speed: 7f, name: "Bath Lamp");

            // ── 배선실 (x 19~21, y -11~-10): 꺾인 복도 안쪽. 문은 내려가는 칸 서쪽 (22,-10) ──
            // 서쪽 벽 아래(18,-11)는 덕트로 들어가는 환기구다 (2구역 문 번호 쪽지가 두 칸 안쪽에 있다). 조리대는 그 앞을 비워 동쪽으로 붙인다.
            Block(c, "Pantry Counter (조리대)", 20.27f, -10.7f, FaceS, 1.8f, 0.6f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("metal_top"));
            DeskThings(c, 20.27f, -10.7f, FaceS, 0.9f, (Thing.Mug, -0.3f), (Thing.Papers, 0.3f));
            // 환기구로 기어 들어간 사람이 흘린 피 (병동 창고 메모 H_30)
            FloorDecal(c, T("blood_drops"), 19.78f, -9.86f, 30f, 0.42f, 0.42f);
            FloorDecal(c, T("blood_drops"), 20.6f, -9.55f, 140f, 0.36f, 0.36f);
            Block(c, "Pantry Fridge (냉장고)", 21.55f, -10.69f, FaceS, 0.55f, 0.6f, 1.7f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            Block(c, "Meal Cart (배식 카트)", 19.5f, -9.45f, FaceN, 0.55f, 0.85f, 1.35f, PropTex("cabinet_front"), PropTex("locker_side"),
                PropTex("metal_top"));
            Bin(c, 20.3f, -9.15f, 0f, false);
            // 조리대 위 서쪽 벽. 벽 너머는 병실 복도가 막힌 끝이다.
            Decor(c, Decor2("board_calendar"), 20, -12, 'S', 0.1f, 0.5f, 0.36f, 0.3f);
            Ambient(c, "Pantry Fridge Hum (배선실 냉장고)", 21.55f, -10.7f, ProcLoopClip.PowerHum, 0.16f, 3f);
            Lamp(c.Lights, 20.5f, -10.0f, 0.26f, 1.8f, false, name: "Pantry Lamp");

            // ── 직원 통로 (x 19~21, y -8~-7): 꺾인 복도 (22,-8) ↔ 직원 복도 (20,-6). 상자를 쌓아 둔 뒷방 ──
            CrateBox(c, 19.35f, -7.62f, FaceE, "Boxes (통로)", false);
            Block(c, "Cleaning Cart (청소 카트)", 21.55f, -6.38f, FaceN, 0.5f, 0.6f, 0.95f, T("bin_gray"), PropTex("metal_dark"), PropTex("metal_top"));
            Prop(c, RaycastPropKind.Pipe, 19.12f, -6.12f, 0f, "Pipe");
            Decor(c, SeonhoArt("vent"), 18, -7, 'E', 0f, 0.7f, 0.32f, 0.16f);
            Lamp(c.Lights, 20.5f, -7.0f, 0.2f, 1.5f, true, speed: 2f, name: "Staff Passage Lamp");

            // ── 병동 창고 (x 25~28, y -11~-10): 문은 내려가는 칸 동쪽 (24,-11) ──
            Bookcase(c, Case.Medical, 26.3f, -10.88f, FaceS);
            Bookcase(c, Case.Archive, 26.85f, -10.87f, FaceS);
            CrateBox(c, 27.3f, -9.25f, FaceN, "Crate (창고)", true);
            Paper(c, c.Records.Hospital.StoreMemo, 27.22f, -9.3f, 0.93f, "paper_memo", Sheet, 14f);
            CrateBox(c, 26.2f, -9.27f, 10f, "Boxes (창고)", false);
            CrateBox(c, 25.55f, -9.3f, -20f, "Boxes (창고)", false);
            HideLocker(c, 28.86f, -10.3f, FaceW, "Locker 병동 창고");
            Lamp(c.Lights, 27.0f, -10.0f, 0.2f, 1.6f, true, speed: 1.5f, name: "Ward Store Lamp");
        }

        #endregion

        #region 중정 둘레 복도

        private static void BuildCourtRing(Ctx c)
        {
            // ── 위 복도 T (y -5)와 유리 앞 터 (y -4, x 10~16) ──
            DoorSign(c, "sign_fire_door", 2, -6, 'S', -0.3f);
            DoorSign(c, "sign_treat", 3, -4, 'N', -0.25f);
            DecorFit(c, T("sign_court"), 12, -6, 'S', 0f, 0.74f, 0.13f);
            DecorFit(c, T("sign_staff_only"), 18, -6, 'S', 0.3f, 0.74f, 0.11f);
            Handrails(c, 'S', new(3, -6), new(4, -6), new(6, -6), new(7, -6), new(9, -6), new(10, -6), new(14, -6), new(15, -6), new(17, -6));
            WallPoster(c, "poster_flu", 5, -6, 'S');
            WallPoster(c, "bulletin", 8, -6, 'S', 0.34f);
            WallPoster(c, "poster_flu_wash", 16, -6, 'S');
            WallPoster(c, "extinguisher_box", 17, -6, 'S', 0.4f, 0.25f);
            Decor(c, SeonhoArt("hydrant"), 4, -4, 'N', 0f, 0.2f, 0.29f, 0.42f);
            SupplyCabinet(c, 3.35f, -4.885f, FaceS, true, "Supply Cabinet (비품함)");
            SupplyCabinet(c, 3.61f, -4.885f, FaceS, true, "Supply Cabinet (비품함)");
            F(c, RaycastPropKind.Stretcher, 5.5f, -4.82f, FaceE, "Stretcher (정원 복도)");
            Bin(c, 7.6f, -4.89f, 0f, false);
            // 유리 쪽을 보는 긴 의자와 화분
            F(c, RaycastPropKind.Bench, 13.0f, -4.875f, FaceS, "Bench (중정 앞)");
            PlantTall(c, 10.8f, -4.78f, false);
            PlantTall(c, 15.4f, -4.78f, true);
            foreach (Vector2 at in new[] { new Vector2(2.5f, -4.5f), new Vector2(6.0f, -4.5f), new Vector2(10.5f, -4.2f), new Vector2(14.5f, -4.2f),
                         new Vector2(17.8f, -4.5f) })
                Lamp(c.Lights, at.x, at.y, 0.32f, 2.2f, at.x is 6.0f, speed: 3f, name: "Court Corridor Lamp (위)");

            // ── 서쪽 복도 RL (x 8) ──
            DoorSign(c, "sign_counsel", 7, -3, 'E', 0.3f);
            DoorSign(c, "sign_rehab", 7, 3, 'E', 0.3f);
            Handrails(c, 'W', new(9, -2), new(9, -1), new(9, 0), new(9, 1), new(9, 2));
            Handrails(c, 'E', new(7, 0), new(7, 1));
            WallPoster(c, "poster_hands", 7, 1, 'E');
            SupplyCabinet(c, 8.885f, -3.55f, FaceW, true, "Supply Cabinet (비품함)");
            F(c, RaycastPropKind.Stretcher, 8.18f, 0.8f, FaceN, "Stretcher (중정 서쪽 복도)");
            Lamp(c.Lights, 8.5f, -2.0f, 0.3f, 2.0f, false, name: "Court Corridor Lamp (서)");
            Lamp(c.Lights, 8.5f, 2.2f, 0.3f, 2.0f, false, name: "Court Corridor Lamp (서)");

            // ── 동쪽 복도 RR (x 18) ──
            Handrails(c, 'E', new(17, -2), new(17, -1), new(17, 1), new(17, 2));
            WallPoster(c, "poster_mpox", 17, 0, 'E');
            WallPoster(c, "sanitizer", 19, -2, 'W', 0.2f, 0.48f);
            WallPoster(c, "aed_box", 19, 1, 'W', 0.3f, 0.45f);
            Block(c, "Linen Cart (린넨 카트)", 18.85f, -0.6f, FaceW, 1.0f, 0.55f, 1.1f, T("crate_linen"), PropTex("metal_dark"), T("crate_linen"));
            Hamper(c, 18.86f, -3.55f, FaceW);
            Lamp(c.Lights, 18.5f, -2.0f, 0.3f, 2.0f, false, name: "Court Corridor Lamp (동)");
            Lamp(c.Lights, 18.5f, 2.2f, 0.3f, 2.0f, true, speed: 2.5f, name: "Court Corridor Lamp (동)");

            // ── 아래 복도 B (y 4)와 유리 앞 터 (y 3, x 10~16) ──
            DecorFit(c, T("sign_court"), 15, 5, 'N', 0f, 0.74f, 0.13f);
            DecorFit(c, T("notice_court"), 13, 5, 'N', 0f, 0.38f, 0.36f);
            Handrails(c, 'N', new(8, 5), new(9, 5), new(10, 5), new(16, 5), new(17, 5), new(18, 5));
            WallPoster(c, "poster_visit", 10, 5, 'N', 0.3f, 0.5f);
            F(c, RaycastPropKind.Bench, 11.8f, 4.875f, FaceN, "Bench (중정 앞)");
            PlantTall(c, 9.25f, 4.78f, false);
            F(c, RaycastPropKind.Wheelchair, 17.32f, 4.7f, FaceN + 30f, "Wheelchair (정원 복도)");
            foreach (Vector2 at in new[] { new Vector2(9.0f, 4.5f), new Vector2(12.5f, 3.9f), new Vector2(16.0f, 3.9f), new Vector2(18.6f, 4.5f) })
                Lamp(c.Lights, at.x, at.y, 0.32f, 2.2f, false, name: "Court Corridor Lamp (아래)");

            // ── 직원 복도 SC (y -5, x 20~28) ──
            DoorSign(c, "sign_staff_corr", 21, -6, 'S', -0.3f);
            DoorSign(c, "sign_duty", 25, -4, 'N', -0.25f);
            DoorSign(c, "sign_nurse_dress", 28, -4, 'N', -0.25f);
            WallPoster(c, "whiteboard_duty", 23, -6, 'S', 0.32f, 0.45f);
            WallPoster(c, "poster_staff", 26, -6, 'S');
            SupplyCabinet(c, 22.25f, -4.885f, FaceS, true, "Supply Cabinet (비품함)");
            SupplyCabinet(c, 22.51f, -4.885f, FaceS, true, "Supply Cabinet (비품함)");
            F(c, RaycastPropKind.FileCabinet, 25.6f, -4.83f, FaceS, "File Cabinet (직원 복도)");
            Hamper(c, 28.7f, -4.87f, FaceS);
            Lamp(c.Lights, 21.2f, -4.5f, 0.28f, 1.8f, false, name: "Staff Corridor Lamp");
            Lamp(c.Lights, 24.6f, -4.5f, 0.24f, 1.8f, true, speed: 4f, name: "Staff Corridor Lamp");
            Lamp(c.Lights, 28.0f, -4.5f, 0.24f, 1.6f, false, name: "Staff Corridor Lamp");

            // ── 철문 빗장 ──
            // S1: 직원 복도 쪽에서만 풀 수 있다. 풀면 정원 복도 위와 바로 이어진다.
            UseSpot s1 = Use(c, "철문 S1 빗장 (직원 복도)", 20.55f, -4.5f, "손으로 빗장 풀기", null, 1.0f, doneFlag: "zone1_bolt_s1", noise: 4f);
            NeedsHand(c, s1);
            S(s1, "opensDoor", true);
            OnUseBool(s1, "onUsed", c.Gates[DoorSteelStaff].Unlock, true);
            // S2: 물리치료실 쪽에서만 풀 수 있다. 풀면 정원 복도 아래와 바로 이어진다.
            UseSpot s2 = Use(c, "철문 S2 빗장 (물리치료실)", 6.45f, 4.5f, "손으로 빗장 풀기", null, 1.0f, doneFlag: "zone1_bolt_s2", noise: 4f);
            NeedsHand(c, s2);
            S(s2, "opensDoor", true);
            OnUseBool(s2, "onUsed", c.Gates[DoorSteelRehab].Unlock, true);
        }

        #endregion

        #region 중정 서쪽 방

        private static void BuildWestRooms(Ctx c)
        {
            // ── 처치실 (x 1~3, y -3~-1): 정원 복도 위와 물리치료실 사이 ──
            Block(c, "Treatment Table (처치대)", 1.2f, -1.5f, FaceN, 0.7f, 1.9f, 0.75f, PropTex("sheet_side"), PropTex("sheet_side"), PropTex("sheet_top"));
            Prop(c, RaycastPropKind.IVStand, 1.65f, -2.2f, 0f, "IV Stand (처치실)");
            Bookcase(c, Case.Glass, 3.885f, -2.3f, FaceW, "Instrument Cabinet (기구장)");
            F(c, RaycastPropKind.Sink, 3.5f, -2.875f, FaceS, "Treatment Sink");
            Drawers(c, 1.35f, -2.87f, FaceS, "Instrument Trolley (처치 카트)");
            DeskThings(c, 1.35f, -2.87f, FaceS, 0.8f, (Thing.Sharps, -0.12f), (Thing.Tubes, 0.15f));
            CrashCart(c, 3.86f, -0.75f, FaceW);
            BloodPack(c, 3.86f, -0.75f, 0.99f, 35f);
            Bin(c, 1.2f, -0.2f, 0f, true);
            WallPoster(c, "poster_ppe", 0, -2, 'E');
            Lamp(c.Lights, 2.4f, -1.6f, 0.34f, 1.9f, false, name: "Treatment Lamp");

            // ── 상담실 (x 5~6) ──
            F(c, RaycastPropKind.Desk, 5.55f, -1.6f, FaceE, "Counsel Desk (상담 책상)");
            Chair(c, 5.18f, -1.6f, FaceE);
            Chair(c, 6.08f, -1.8f, FaceW);
            Chair(c, 6.08f, -1.38f, FaceW - 20f);
            DeskThings(c, 5.55f, -1.6f, FaceE, DeskTop, (Thing.PcOff, -0.3f), (Thing.Papers, 0.3f));
            Paper(c, c.Records.Hospital.Observation, 5.66f, -1.55f, DeskTop, "paper_clipboard", Sheet, 84f);
            Bookcase(c, Case.Dark, 5.6f, -2.89f, FaceS);
            Plant(c, 6.78f, -0.22f);
            Lamp(c.Lights, 5.9f, -1.6f, 0.26f, 1.6f, false, name: "Counsel Lamp");

            // ── 물리치료실 (x 1~6, y 1~4): 처치실 문과 철문 S2 ──
            Transform bars = Group(c, "Parallel Bars (평행봉)", 3.3f, 2.6f, FaceN);
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");
            Box(bars, "Box_Base", 0f, 0f, 3.1f, 0.9f, 0f, 0.04f, DarkC, dark, dark, dark, T("wood_light"));
            foreach (float side in new[] { -0.3f, 0.3f })
            {
                Box(bars, "Box_Rail", 0f, side, 3.0f, 0.05f, 0.88f, 0.05f, MetalC, metal, metal, metal, metal);
                foreach (float end in new[] { -1.45f, 1.45f }) Box(bars, "Box_Post", end, side, 0.06f, 0.06f, 0f, 0.9f, MetalC, metal, metal, metal, metal);
            }
            Solid(bars, 3.1f, 0.9f);
            Carve(bars.gameObject, 3.1f, 0.9f);
            foreach (float x in new[] { 4.5f, 5.6f })
                Block(c, "Therapy Table (치료 침대)", x, 1.48f, FaceS, 0.8f, 1.9f, 0.6f, PropTex("sheet_side"), PropTex("sheet_side"), T("screen_cloth"));
            Block(c, "Training Stairs (계단 훈련대)", 6.25f, 3.3f, FaceW, 0.9f, 1.4f, 0.55f, T("wood_light"), T("wood_light"), T("wood_light"));
            Transform mats = Group(c, "Exercise Mats (매트)", 2.0f, 4.35f, FaceN);
            Box(mats, "Box_Mat", 0f, 0f, 1.8f, 1.0f, 0f, 0.05f, new Color32(70, 96, 130, 255), PropTex("bench_seat"), PropTex("bench_seat"),
                PropTex("bench_seat"), PropTex("bench_seat"));
            Bookcase(c, Case.Low, 1.6f, 4.9f, FaceN, "Weights Shelf (기구 선반)");
            F(c, RaycastPropKind.Wheelchair, 1.4f, 1.45f, FaceE, "Wheelchair (물리치료실)");
            F(c, RaycastPropKind.Desk, 5.7f, 4.83f, FaceN, "Therapist Desk (치료사 책상)");
            Chair(c, 5.7f, 4.45f, FaceS);
            DeskThings(c, 5.7f, 4.83f, FaceN, DeskTop, (Thing.Papers, 0.25f), (Thing.Phone, -0.35f));
            // 걸음 연습용 큰 거울 (서쪽 벽)
            Decor(c, PropTex("mirror"), 0, 2, 'E', 0f, 0.05f, 0.9f, 0.85f, null, "Gait Mirror (보행 거울)");
            Decor(c, PropTex("mirror"), 0, 3, 'E', 0f, 0.05f, 0.9f, 0.85f, null, "Gait Mirror (보행 거울)");
            WallPoster(c, "poster_fall", 3, 0, 'S');
            Decor(c, SeonhoArt("clock"), 5, 0, 'S', 0f, 0.78f, 0.15f, 0.15f);
            Lamp(c.Lights, 2.6f, 2.5f, 0.3f, 2.4f, false, name: "Rehab Lamp");
            Lamp(c.Lights, 5.2f, 2.8f, 0.26f, 2.2f, true, speed: 3f, name: "Rehab Lamp");
        }

        #endregion

        #region 중정 동쪽 방

        private static void BuildEastRooms(Ctx c)
        {
            // ── 투약 준비실 (x 20~22, y -3~-1): 간호사실에서 들어간다 ──
            DoorSign(c, "sign_med", 22, 0, 'S', -0.25f);
            Block(c, "Medicine Cabinet (약장)", 21.0f, -2.9f, FaceS, 0.9f, 0.32f, 1.8f,
                AssetDatabase_Tex("Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/MedicineCabinet.png"));
            Block(c, "Medicine Fridge (약품 냉장고)", 22.84f, -2.84f, FaceS, 0.6f, 0.6f, 1.4f, PropTex("cabinet_front"), PropTex("locker_side"),
                PropTex("metal_top"));
            Block(c, "Prep Counter (조제대)", 20.16f, -1.5f, FaceE, 1.6f, 0.6f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("metal_top"));
            DeskThings(c, 20.16f, -1.5f, FaceE, 0.9f, (Thing.Sharps, 0.25f), (Thing.Tubes, -0.25f));
            BloodPack(c, 20.16f, -1.35f, 0.91f, -15f);
            HideLocker(c, 22.86f, -0.5f, FaceW, "Locker 투약 준비실");
            Bin(c, 22.85f, -1.75f, 0f, true);
            Lamp(c.Lights, 21.5f, -1.6f, 0.28f, 1.6f, false, name: "Med Prep Lamp");

            // ── 당직실 (x 24~25): 직원 복도에서 들어간다 ──
            Bed(c, 25.74f, -2.47f, FaceS, "Duty Bed (당직 침대)");
            F(c, RaycastPropKind.Desk, 24.17f, -0.7f, FaceE, "Duty Desk");
            Chair(c, 24.55f, -0.7f, FaceW);
            DeskThings(c, 24.17f, -0.7f, FaceE, DeskTop, (Thing.Lamp, -0.35f), (Thing.Mug, 0.3f));
            Paper(c, c.Records.Hospital.DutyNote, 24.15f, -0.78f, DeskTop, "paper_memo", Sheet, -10f);
            HideLocker(c, 25.7f, -0.14f, FaceN, "Locker 당직실");
            CoatRack(c, 24.2f, -1.9f);
            Lamp(c.Lights, 24.9f, -1.6f, 0.24f, 1.5f, false, name: "Duty Lamp");

            // ── 간호사 탈의실 (x 27~28): 사물함 줄 가운데 하나만 비어 있다 ──
            float[] lockers = { -2.65f, -2.42f, -2.19f, -1.96f };
            foreach (float y in lockers) Locker(c, 28.86f, y, FaceW, false, "Locker 탈의실");
            HideLocker(c, 28.86f, -1.73f, FaceW, "Locker 탈의실 (빈 칸)");
            F(c, RaycastPropKind.Bench, 28.2f, -1.0f, FaceW, "Dressing Bench");
            CoatRack(c, 27.25f, -0.3f);
            Decor(c, PropTex("mirror"), 26, -2, 'E', 0f, 0.42f, 0.3f, 0.4f, null, "Mirror (탈의실)");
            Bin(c, 27.15f, -1.2f, 0f, false);
            Lamp(c.Lights, 27.9f, -1.6f, 0.24f, 1.5f, true, speed: 3f, name: "Dressing Lamp");

            // ── 간호사 휴게실 (x 26~28, y 1~4): 간호사실 동쪽 문 ──
            DoorSign(c, "sign_nurse_rest", 25, 2, 'W', -0.3f);
            F(c, RaycastPropKind.Bench, 28.875f, 3.0f, FaceW, "Lounge Sofa (소파)");
            LowTable(c, 28.25f, 3.0f, FaceW);
            DeskThings(c, 28.25f, 3.0f, FaceW, 0.42f, (Thing.Mug, -0.2f), (Thing.Papers, 0.15f));
            Block(c, "Kitchenette (간이 싱크대)", 27.5f, 1.16f, FaceS, 1.6f, 0.6f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("sink_top"));
            DeskThings(c, 27.5f, 1.16f, FaceS, 0.9f, (Thing.Mug, 0.3f), (Thing.Plant, -0.4f));
            Block(c, "Small Fridge (소형 냉장고)", 28.7f, 1.17f, FaceS, 0.55f, 0.55f, 0.85f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            Block(c, "Lounge Table", 26.9f, 3.4f, 0f, 0.8f, 0.8f, 0.72f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Paper(c, c.Records.Hospital.StaffDoubt, 26.85f, 3.38f, 0.72f, "paper_memo", Sheet, 32f);
            Chair(c, 26.9f, 2.9f, FaceN + 160f);
            Chair(c, 27.35f, 3.55f, FaceW);
            Tv(c, 27, 5, 'N');
            CoatRack(c, 26.25f, 4.7f);
            Lamp(c.Lights, 27.5f, 2.6f, 0.28f, 1.9f, false, name: "Nurse Lounge Lamp");
        }

        #endregion

        #region 간호사실

        // 메인 홀에서 들어오면 바로 보이는 간호사실 (x 20~24, y 1~4). 카운터가 방을 가로질러, 서쪽 끝 틈으로 안쪽에 드나든다.
        private static void BuildNurseStation(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");
            foreach (float x in new[] { 21.67f, 22.95f, 24.24f })
                F(c, RaycastPropKind.Counter, x, 2.6f, FaceS, "Nurse Station Counter");
            foreach (float x in new[] { 22.2f, 23.9f })
            {
                Transform g = Group(c, "Nurse Station Monitor", x, 2.6f, FaceS);
                Box(g, "Box_Monitor", 0.1f, -0.22f, 0.46f, 0.07f, 0.755f, 0.32f, DarkC, dark, PropTex(x < 23f ? "console_on" : "console_off"), dark, dark);
            }
            Chair(c, 22.2f, 2.08f, FaceS);
            Chair(c, 24.1f, 2.05f, FaceS + 20f);
            F(c, RaycastPropKind.Desk, 23.2f, 1.17f, FaceS, "Nurse Desk");
            Chair(c, 23.2f, 1.6f, FaceN);
            DeskThings(c, 23.2f, 1.17f, FaceS, DeskTop, (Thing.Pc, -0.3f), (Thing.Mug, 0.4f));
            Paper(c, c.Records.Hospital.NurseLog, 23.15f, 1.22f, DeskTop, "paper_clipboard", Sheet, 10f);
            Paper(c, c.Records.Hospital.TransferBook, 22.8f, 1.12f, DeskTop, "paper_folder", Sheet, -14f);
            F(c, RaycastPropKind.FileCabinet, 20.17f, 1.25f, FaceE, "Chart Rack (차트 꽂이)");
            Bookcase(c, Case.Binders, 24.3f, 1.11f, FaceS);
            DecorFit(c, T("board_ward"), 23, 0, 'S', 0f, 0.42f, 0.34f, "Ward Board (병동 현황)");
            DecorFit(c, T("sign_nurse2"), 24, 0, 'S', 0f, 0.8f, 0.13f);
            Decor(c, SeonhoArt("clock"), 20, 0, 'S', 0f, 0.78f, 0.15f, 0.15f);
            CrashCart(c, 20.14f, 3.4f, FaceE);
            BloodPack(c, 20.14f, 3.4f, 0.99f, 35f);

            // 앞쪽 대기 공간
            F(c, RaycastPropKind.Bench, 23.0f, 4.875f, FaceN, "Bench (간호사실 앞)");
            PlantTall(c, 24.72f, 4.72f, false);
            DecorFit(c, T("notice_visit"), 22, 5, 'N', 0f, 0.38f, 0.36f);
            WallPoster(c, "poster_hands", 19, 2, 'E');

            Lamp(c.Lights, 22.8f, 1.9f, 0.36f, 2.2f, false, name: "Nurse Station Lamp");
            Lamp(c.Lights, 22.5f, 3.9f, 0.32f, 2.0f, false, name: "Ward Lobby Lamp");
            Lamp(c.Lights, 22.2f, 2.3f, 0.16f, 1.0f, false, false, name: "Nurse Station Monitor Glow");
            Ambient(c, "Nurse Station Hum (간호사실)", 23.0f, 1.5f, ProcLoopClip.PowerHum, 0.15f, 4f);
        }

        #endregion

        #region 진행

        private static void Zone1Flow(Ctx c)
        {
            // 07은 꺾인 복도 끝, 2구역 문 앞에서 깨어난다. 메인 홀 쪽 입구에서 가장 먼 곳이다.
            c.H.WardWake = Point(c.Points, "Ward Wake (07이 깨어나는 곳)", 27.5f, -7.5f);

            Checkpoint(c, "1구역 입구 (간호사실 앞)", 20.5f, 4.3f, 1.0f, 0.6f, new Vector2(20.5f, 3.9f), FaceN, c.H.Flow.EnterZone1);
            Checkpoint(c, "병실 복도 (서쪽 방화문)", 1.5f, -7.0f, 1.0f, 0.5f, new Vector2(1.5f, -7.6f), FaceN);
            Checkpoint(c, "직원 복도", 22.0f, -4.5f, 0.5f, 1.0f, new Vector2(22.0f, -4.5f), FaceW);
            Checkpoint(c, "정원 복도 동쪽", 18.5f, -1.8f, 1.0f, 0.5f, new Vector2(18.5f, -1.8f), FaceN);

            Waypoints(c, "Zone1",
                // 병실 복도와 꺾인 복도
                new Vector2(2.5f, -10.5f), new Vector2(7.0f, -10.5f), new Vector2(11.5f, -10.5f), new Vector2(16.0f, -10.5f),
                new Vector2(17.5f, -12.5f), new Vector2(20.5f, -12.5f), new Vector2(23.5f, -12.5f), new Vector2(23.5f, -10.0f),
                new Vector2(25.0f, -7.5f), new Vector2(28.0f, -7.5f), new Vector2(1.5f, -8.5f),
                // 병실과 방
                new Vector2(6.5f, -14.2f), new Vector2(10.5f, -14.2f), new Vector2(14.5f, -14.2f), new Vector2(4.5f, -7.6f),
                new Vector2(8.5f, -7.6f), new Vector2(12.5f, -7.6f), new Vector2(2.5f, -14.8f), new Vector2(18.5f, -14.8f),
                new Vector2(22.5f, -14.7f), new Vector2(27.0f, -14.0f), new Vector2(16.5f, -7.9f), new Vector2(20.6f, -9.8f),
                new Vector2(27.0f, -10.1f), new Vector2(20.5f, -7.3f),
                // 중정 둘레와 중정
                new Vector2(3.0f, -4.5f), new Vector2(8.5f, -4.5f), new Vector2(13.0f, -3.6f), new Vector2(17.5f, -4.5f),
                new Vector2(8.5f, -1.0f), new Vector2(8.5f, 2.5f), new Vector2(18.5f, -1.0f), new Vector2(18.5f, 2.5f),
                new Vector2(9.6f, 4.5f), new Vector2(13.0f, 3.6f), new Vector2(17.5f, 4.5f), new Vector2(12.6f, -1.8f),
                new Vector2(14.6f, 1.8f),
                // 직원 복도와 동·서쪽 방
                new Vector2(21.5f, -4.5f), new Vector2(26.0f, -4.5f), new Vector2(2.4f, -2.0f), new Vector2(6.3f, -0.6f),
                new Vector2(2.6f, 3.6f), new Vector2(4.8f, 3.0f), new Vector2(21.5f, -1.8f), new Vector2(24.6f, -1.2f),
                new Vector2(27.6f, -2.3f), new Vector2(20.5f, 1.9f), new Vector2(22.5f, 3.8f), new Vector2(27.2f, 2.3f));
        }

        #endregion
    }
}
