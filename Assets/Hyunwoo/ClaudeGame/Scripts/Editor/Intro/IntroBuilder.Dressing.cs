using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀 이후 방을 사람이 쓰던 곳처럼 채운다: 책장, 화분, 책상 위 물건, 병원·실험실 집기, 복도 포스터와 손잡이, 지하 핏자국.
    // 진행에 쓰는 물건(기록, 혈액팩, 숨는 곳, 문)은 각 구역 파일에 있고, 여기는 분위기만 더한다. 문 앞 한 칸과 복도 가운데는 비운다.
    public static partial class IntroBuilder
    {
        private static void DressRooms(Ctx c)
        {
            DressHall(c);
            DressWard(c);
            DressClinic(c);
            DressBasement(c);
        }

        // 복도 벽 포스터: 손잡이 위 높이(바닥에서 약 1m)에 붙인다
        private static void WallPoster(Ctx c, string tex, int wx, int wy, char face, float height = 0.38f, float elevation = 0.46f) =>
            DecorFit(c, T(tex), wx, wy, face, 0f, elevation, height, "Poster " + tex);

        // 병동 복도 벽 손잡이 (바닥에서 0.8m)
        private static void Handrails(Ctx c, char face, params Vector2Int[] cells)
        {
            foreach (Vector2Int w in cells) Decor(c, T("handrail"), w.x, w.y, face, 0f, 0.38f, 1.0f, 0.035f, null, "Handrail (손잡이)");
        }

        private static void Tv(Ctx c, int wx, int wy, char face) => Decor(c, T("tv_off"), wx, wy, face, 0f, 0.62f, 0.36f, 0.225f, null, "TV (꺼짐)");

        #region 메인 홀

        private static void DressHall(Ctx c)
        {
            // 위 띠
            WaterCooler(c, 31.6f, 2.6f);
            Bin(c, 19.45f, 1.18f, FaceS, false);
            Bin(c, 24.6f, 1.18f, FaceS, false);
            WallPoster(c, "poster_smoke", 12, 0, 'S');
            WallPoster(c, "poster_flu", 19, 0, 'S');
            WallPoster(c, "poster_donate", 24, 0, 'S');

            // 본체: 기둥 옆 쓰레기통, 벽가 화분, 화장실 앞 정수기
            PlantTall(c, 18.35f, 8.5f, true);
            PlantTall(c, 31.55f, 13.5f, false);
            Bin(c, 21.6f, 7.2f, 0f, false);
            Bin(c, 21.6f, 12.8f, 0f, false);
            WaterCooler(c, 18.3f, 13.4f);
            PlantTall(c, 23.3f, 19.55f, false);

            // 외래 약국
            DeskThings(c, 21.0f, 19.82f, FaceN, DeskTop, (Thing.PcOff, -0.25f), (Thing.Papers, 0.35f));
            Bookcase(c, Case.Medical, 21.05f, 17.1f, FaceS);
            Bin(c, 20.0f, 19.78f, 0f, false);

            // 경비실
            CoatRack(c, 28.35f, 17.3f);
            Bookcase(c, Case.Binders, 30.0f, 17.09f, FaceS);
            Bin(c, 30.5f, 19.78f, 0f, false);

            // 1층 화장실
            WetFloorSign(c, 15.9f, 13.55f);
            Bin(c, 16.75f, 13.75f, 0f, false);
        }

        #endregion

        #region 병동

        private static void DressWard(Ctx c)
        {
            // ── 고리 복도: 포스터, 손잡이, 작은 물건 ──
            WallPoster(c, "poster_fall", 7, -18, 'S');
            WallPoster(c, "frame_lake", 10, -18, 'S', 0.3f, 0.5f);
            WallPoster(c, "poster_hands", 12, -18, 'S');
            WallPoster(c, "bulletin", 15, -18, 'S', 0.34f);
            WallPoster(c, "poster_quiet", 4, -12, 'E');
            WallPoster(c, "frame_flower", 4, -7, 'E', 0.32f, 0.5f);
            WallPoster(c, "aed_box", 18, -13, 'W', 0.3f, 0.45f);
            WallPoster(c, "sanitizer", 18, -11, 'W', 0.2f, 0.48f);
            WallPoster(c, "poster_donate", 18, -7, 'W');
            WallPoster(c, "poster_flu", 6, -5, 'N');
            WallPoster(c, "bulletin", 8, -5, 'N', 0.34f);
            WallPoster(c, "poster_smoke", 11, -5, 'N');
            WallPoster(c, "extinguisher_box", 16, -5, 'N', 0.4f, 0.25f);
            WallPoster(c, "sanitizer", 6, -8, 'W', 0.2f, 0.48f);
            WallPoster(c, "phone_wall", 16, -8, 'E', 0.24f, 0.45f);

            Handrails(c, 'S', new(6, -18), new(7, -18), new(9, -18), new(10, -18), new(11, -18), new(12, -18), new(14, -18), new(15, -18),
                new(16, -18));
            Handrails(c, 'E', new(4, -16), new(4, -14), new(4, -12), new(4, -11), new(4, -10), new(4, -8), new(4, -7));
            Handrails(c, 'W', new(18, -16), new(18, -14), new(18, -13), new(18, -12), new(18, -11), new(18, -10), new(18, -8), new(18, -7));
            Handrails(c, 'N', new(6, -5), new(7, -5), new(8, -5), new(9, -5), new(10, -5), new(11, -5), new(12, -5), new(13, -5), new(15, -5),
                new(17, -5));

            WaterCooler(c, 5.22f, -15.75f);
            Bin(c, 16.4f, -16.89f, 0f, false);
            Bin(c, 5.22f, -7.6f, FaceE, false);
            Bin(c, 5.22f, -10.4f, FaceE, true);
            PlantTall(c, 5.25f, -13.6f, false);
            PlantTall(c, 17.75f, -13.6f, true, true);
            WetFloorSign(c, 12.6f, -5.72f);

            // ── 병실 ──
            Wardrobe(c, 2.6f, -18.13f, FaceN);
            Tv(c, 4, -18, 'N');
            Chair(c, 3.0f, -19.3f, FaceN + 40f);
            Bin(c, 4.7f, -18.25f, 0f, false);

            Block(c, "Bedside Cabinet", 7.3f, -20.83f, FaceS, 0.42f, 0.42f, 0.72f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_top"));
            DeskThings(c, 7.3f, -20.83f, FaceS, 0.72f, (Thing.Vase, 0f));
            Wardrobe(c, 10.87f, -20.75f, FaceW);
            Tv(c, 10, -18, 'N');

            Hamper(c, 15.55f, -18.3f, FaceN);
            PlantDead(c, 12.3f, -18.3f);

            Wardrobe(c, 2.6f, -16.86f, FaceS);
            Cylinders(c, 1.13f, -13.75f, FaceE, true, 1);

            Wardrobe(c, 19.6f, -16.86f, FaceS);
            Tv(c, 20, -18, 'S');

            FoldingScreen(c, 2.3f, -7.6f, FaceE);
            Wardrobe(c, 3.87f, -5.6f, FaceW);

            Drawers(c, 21.89f, -6.0f, FaceW, "Bedside Drawers");
            DeskThings(c, 21.89f, -6.0f, FaceW, 0.8f, (Thing.Sharps, 0f));
            Bin(c, 19.3f, -11.7f, 0f, true);

            // ── 간호사실·투약 준비실 ──
            Drawers(c, 7.36f, -7.11f, FaceN, "Chart Drawers");
            DeskThings(c, 9.8f, -9.84f, FaceS, DeskTop, (Thing.Papers, 0.38f), (Thing.Phone, -0.38f));
            DeskThings(c, 11.4f, -9.84f, FaceS, DeskTop, (Thing.Mug, 0.3f));
            Bin(c, 7.22f, -9.83f, 0f, false);

            // ── 보호자 휴게실 ──
            Tv(c, 9, 0, 'N');
            MagazineRack(c, 10.85f, -3.4f, FaceW);
            WaterCooler(c, 7.25f, -3.75f);
            WallPoster(c, "frame_lake", 8, -5, 'S', 0.3f, 0.45f);
            DeskThings(c, 8.8f, -2.75f, 0f, 0.42f, (Thing.Mug, -0.25f), (Thing.Papers, 0.15f));

            // ── 병동 입구·당직실 ──
            WaterCooler(c, 12.25f, -3.55f);
            Bin(c, 15.75f, -0.3f, 0f, false);
            WallPoster(c, "poster_flu", 12, 0, 'N', 0.38f, 0.36f);
            DeskThings(c, 19.0f, -0.16f, FaceN, DeskTop, (Thing.Mug, 0.32f), (Thing.Lamp, 0.5f));
            CoatRack(c, 18.25f, -3.7f);
            WallPoster(c, "whiteboard_duty", 19, -5, 'S', 0.32f, 0.45f);

            // ── 환자 휴게실 ──
            Tv(c, 3, 0, 'S');
            Bookcase(c, Case.Light, 3.3f, 4.92f, FaceN);
            Bookcase(c, Case.Low, 5.6f, 4.92f, FaceN);
            DeskThings(c, 5.6f, 4.92f, FaceN, 0.75f, (Thing.Plant, -0.35f), (Thing.Vase, 0.3f));
            PlantTall(c, 9.5f, 1.35f, true);
            MagazineRack(c, 6.3f, 1.07f, FaceS);
            DeskThings(c, 3.0f, 2.5f, 0f, 0.72f, (Thing.Books, 0.1f));
            DeskThings(c, 7.0f, 2.6f, 0f, 0.72f, (Thing.Mug, -0.15f), (Thing.Papers, 0.2f));

            // ── 이송 대기실 ──
            Cylinders(c, 19.2f, -18.25f, FaceN, true, 1);
        }

        #endregion

        #region 진료동

        private static void DressClinic(Ctx c)
        {
            // ── 위 복도 ──
            WaterCooler(c, 39.4f, -20.78f);
            Bin(c, 35.6f, -20.83f, 0f, false);
            WallPoster(c, "poster_flu", 33, -22, 'S');
            WallPoster(c, "poster_donate", 37, -22, 'S');
            WallPoster(c, "poster_hands", 36, -19, 'N');
            WallPoster(c, "bulletin", 38, -19, 'N', 0.34f);

            // ── 남북 복도 ──
            WallPoster(c, "poster_fall", 32, -14, 'E');
            WallPoster(c, "poster_quiet", 32, -1, 'E');
            WallPoster(c, "poster_smoke", 32, 4, 'E');
            WallPoster(c, "frame_flower", 32, 13, 'E', 0.32f, 0.5f);
            WallPoster(c, "frame_lake", 32, 17, 'E', 0.3f, 0.5f);
            WallPoster(c, "poster_donate", 35, -9, 'W');
            WallPoster(c, "bulletin", 35, 1, 'W', 0.34f);
            WallPoster(c, "poster_hands", 35, 11, 'W');
            WallPoster(c, "sanitizer", 35, -14, 'W', 0.2f, 0.48f);
            Bin(c, 33.22f, -1.4f, 0f, false);
            Bin(c, 34.78f, 16.5f, 0f, false);
            Bin(c, 34.78f, -14.3f, 0f, true);
            WaterCooler(c, 33.25f, 12.5f);
            PlantTall(c, 34.72f, 10.6f, true);
            CrashCart(c, 34.86f, -3.55f, FaceW);
            WetFloorSign(c, 34.0f, 16.6f);

            // ── 방사선·엘리베이터 홀 ──
            CoatRack(c, 23.3f, -17.65f);
            PlantDead(c, 26.32f, -10.68f);

            // ── 의무기록실·직원 휴게실 ──
            DeskThings(c, 26.6f, -0.15f, FaceN, DeskTop, (Thing.Lamp, 0.42f), (Thing.Binders, 0.12f));
            Tv(c, 31, -6, 'S');
            WaterCooler(c, 29.25f, -4.6f);
            DeskThings(c, 30.5f, -4.2f, 0f, 0.42f, (Thing.Mug, -0.15f), (Thing.Papers, 0.18f));

            // ── 채혈실 ──
            DeskThings(c, 37.0f, -14.15f, FaceN, DeskTop, (Thing.Sharps, -0.38f), (Thing.Tubes, 0.25f));
            Drawers(c, 37.6f, -17.89f, FaceS, "Supply Drawers");
            WallPoster(c, "poster_waste", 37, -19, 'S', 0.38f, 0.45f);
            Bin(c, 36.22f, -14.25f, 0f, true);

            // ── 검체 검사실 ──
            DeskThings(c, 37.5f, -8.16f, FaceN, 0.9f, (Thing.Microscope, -0.25f), (Thing.Glassware, 0.7f));
            Freezer(c, 39.82f, -10.6f, FaceW);
            Bookcase(c, Case.Reagents, 37.4f, -12.91f, FaceS);

            // ── 주사·처치실 ──
            Bin(c, 36.25f, -3.22f, 0f, true);

            // ── 진료실 셋 ──
            DeskThings(c, 38.2f, -1.85f, FaceS, DeskTop, (Thing.Papers, -0.38f), (Thing.Mug, -0.08f));
            DeskThings(c, 38.2f, 3.15f, FaceS, DeskTop, (Thing.Lamp, -0.48f), (Thing.Mug, -0.18f));
            DeskThings(c, 38.2f, 8.15f, FaceS, DeskTop, (Thing.Papers, -0.35f), (Thing.Binders, -0.08f));
            Bookcase(c, Case.Glass, 36.1f, -0.4f, FaceE);
            Bookcase(c, Case.Light, 36.08f, 3.6f, FaceE);
            Bookcase(c, Case.Binders, 36.09f, 8.6f, FaceE);
            HeightScale(c, 39.72f, 6.1f);
            PlantDead(c, 39.75f, 11.62f);

            // ── 의료기기 준비실·관리실·직원 통로 ──
            Cylinders(c, 36.25f, 15.75f, FaceN, true, 2);
            DeskThings(c, 37.2f, 17.15f, FaceS, DeskTop, (Thing.Phone, -0.42f), (Thing.Binders, -0.12f));
            Bookcase(c, Case.Binders, 40.3f, 19.91f, FaceN);
            Hamper(c, 41.78f, -3.5f, FaceW);
        }

        #endregion

        #region 지하

        private static void DressBasement(Ctx c)
        {
            // ── 연구원 사무실·회의실 (괴물이 오지 않는 곳) ──
            Bookcase(c, Case.Dark, BU(5.91f), BV(15.6f), FaceW);
            Bookcase(c, Case.Light, BU(5.91f), BV(18.9f), FaceW);
            PlantTall(c, BU(1.25f), BV(17.4f), false, true);
            DeskThings(c, BU(3.7f), BV(15.15f), FaceS, DeskTop, (Thing.Papers, -0.42f), (Thing.Plant, -0.17f));
            DeskThings(c, BU(2.0f), BV(15.15f), FaceS, DeskTop, (Thing.Lamp, -0.45f), (Thing.Mug, -0.15f));

            Bookcase(c, Case.Low, BU(1.08f), BV(10.0f), FaceE);
            Bookcase(c, Case.Glass, BU(1.095f), BV(12.6f), FaceE);
            PlantTall(c, BU(4.75f), BV(9.35f), true, true);
            WallPoster(c, "frame_lake", WX(4), WY(14), 'N', 0.3f, 0.5f);

            // ── 실험 준비실·연구실·장비 보관실 ──
            FumeHood(c, BU(10.19f), BV(19.55f), FaceE);
            Cylinders(c, BU(14.6f), BV(16.25f), FaceS, false, 2);
            DeskThings(c, BU(14.84f), BV(18.0f), FaceW, 0.9f, (Thing.Tubes, 0f), (Thing.Glassware, -0.6f));

            DeskThings(c, BU(11.2f), BV(10.15f), FaceS, DeskTop, (Thing.Papers, 0.4f), (Thing.Mug, 0.12f));
            DeskThings(c, BU(13.4f), BV(10.15f), FaceS, DeskTop, (Thing.Microscope, -0.42f), (Thing.Tubes, -0.05f));
            Bookcase(c, Case.Reagents, BU(14.91f), BV(10.6f), FaceW);
            Bookcase(c, Case.Glass, BU(14.9f), BV(13.6f), FaceW);

            ServerRack(c, BU(10.215f), BV(4.22f), FaceE);
            Cylinders(c, BU(10.07f), BV(8.55f), FaceE, false, 3);

            // ── 수용 구역 방들 ──
            Bookcase(c, Case.Binders, BU(19.5f), BV(4.09f), FaceS);
            CoatRack(c, BU(18.25f), BV(6.6f));
            Hamper(c, BU(18.32f), BV(12.75f), FaceN);
            Bookcase(c, Case.Jars, BU(26.91f), BV(14.8f), FaceW);
            Bin(c, BU(23.25f), BV(14.25f), 0f, true);
            ServerRack(c, BU(37.55f), BV(8.215f), FaceS);
            ServerRack(c, BU(38.4f), BV(8.215f), FaceS);
            Cylinders(c, BU(31.6f), BV(25.8f), FaceN, false, 2);
            PlantDead(c, BU(5.35f), BV(26.65f));

            // ── 벽 게시물 ──
            WallPoster(c, "poster_ppe", WX(10), WY(21), 'S');
            WallPoster(c, "poster_lab", WX(6), WY(7), 'E', 0.42f, 0.4f);
            WallPoster(c, "poster_waste", WX(6), WY(19), 'E');
            WallPoster(c, "poster_ppe", WX(9), WY(8), 'W');
            WallPoster(c, "bulletin", WX(9), WY(15), 'W', 0.34f, 0.4f);
            WallPoster(c, "poster_lab", WX(12), WY(1), 'S', 0.42f, 0.4f);

            BasementBlood(c);
        }

        // 지하 핏자국: 수용 구역에 가까울수록 많다. 바닥 자국은 m, 벽 자국은 유닛.
        private static void BasementBlood(Ctx c)
        {
            Texture2D pool = T("blood_pool"), drops = T("blood_drops"), steps = T("blood_steps"), drag = T("blood_drag");
            Texture2D splat = T("blood_splat"), smear = T("blood_smear");

            // 바닥
            (Texture2D tex, float u, float v, float angle, float w, float l)[] floor =
            {
                // B2 홀 → 연구동 복도: 누군가 피 묻은 발로 걸어 올라갔다
                (drops, 7.5f, 23.2f, 30f, 0.9f, 0.9f), (steps, 7.6f, 22.4f, 0f, 0.6f, 1.8f), (steps, 7.7f, 19.6f, 4f, 0.6f, 1.8f),
                (drops, 8.3f, 8.0f, 0f, 0.7f, 0.7f), (drag, 7.8f, 16.0f, 0f, 0.7f, 2.6f), (drops, 7.5f, 18.6f, 120f, 0.6f, 0.6f),
                (pool, 7.6f, 4.3f, 15f, 1.0f, 0.75f),
                // 북쪽 복도 → 수용 구역
                (steps, 13.0f, 2.5f, -90f, 0.6f, 1.8f), (drag, 20.0f, 2.5f, 90f, 0.9f, 2.6f), (drops, 24.5f, 2.4f, 200f, 0.8f, 0.8f),
                // 수용 구역 고리
                (pool, 16.5f, 9.6f, 40f, 1.1f, 0.8f), (drag, 16.5f, 16.0f, 0f, 0.8f, 2.6f), (drops, 28.4f, 17.5f, 0f, 0.8f, 0.8f),
                (pool, 28.5f, 11.6f, 110f, 0.9f, 0.7f), (steps, 24.5f, 20.5f, 90f, 0.6f, 1.8f), (drops, 18.6f, 20.4f, 70f, 0.7f, 0.7f),
                // 수용실·처리실·회수 통로
                (pool, 24.0f, 5.4f, 0f, 1.0f, 0.75f), (drops, 24.0f, 10.0f, 50f, 0.8f, 0.8f), (pool, 19.6f, 15.4f, 80f, 1.2f, 0.9f),
                (drag, 20.2f, 17.0f, 20f, 0.8f, 2.2f), (drops, 25.5f, 15.0f, 0f, 0.7f, 0.7f), (drag, 31.5f, 11.8f, 90f, 0.8f, 2.2f),
                // 연구동 방 몇 곳
                (drops, 12.6f, 18.0f, 10f, 0.6f, 0.6f), (drops, 11.8f, 12.4f, 160f, 0.5f, 0.5f), (drops, 5.3f, 12.3f, 0f, 0.5f, 0.5f)
            };
            foreach (var f in floor) FloorDecal(c, f.tex, BU(f.u), BV(f.v), f.angle, f.w, f.l);

            // 벽
            (Texture2D tex, int u, int v, char face, float elevation, float w, float h)[] walls =
            {
                (smear, 6, 8, 'E', 0.3f, 0.6f, 0.24f), (splat, 6, 14, 'E', 0.25f, 0.42f, 0.5f), (smear, 9, 9, 'W', 0.35f, 0.6f, 0.24f),
                (splat, 9, 20, 'W', 0.2f, 0.42f, 0.5f), (smear, 11, 1, 'S', 0.32f, 0.6f, 0.24f), (splat, 20, 1, 'S', 0.3f, 0.42f, 0.5f),
                (smear, 24, 1, 'S', 0.18f, 0.6f, 0.24f), (splat, 15, 7, 'E', 0.28f, 0.42f, 0.5f), (smear, 17, 15, 'W', 0.3f, 0.6f, 0.24f),
                (splat, 27, 13, 'E', 0.22f, 0.42f, 0.5f), (smear, 29, 16, 'W', 0.34f, 0.6f, 0.24f), (splat, 20, 21, 'N', 0.25f, 0.42f, 0.5f),
                (smear, 26, 21, 'N', 0.3f, 0.6f, 0.24f), (splat, 21, 13, 'S', 0.3f, 0.42f, 0.5f), (smear, 23, 3, 'S', 0.25f, 0.6f, 0.24f),
                (splat, 26, 13, 'S', 0.3f, 0.42f, 0.5f)
            };
            foreach (var w in walls) Decor(c, w.tex, WX(w.u), WY(w.v), w.face, 0f, w.elevation, w.w, w.h, null, "Blood " + w.tex.name);
        }

        #endregion
    }
}
