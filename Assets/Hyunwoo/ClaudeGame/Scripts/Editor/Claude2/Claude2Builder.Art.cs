using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2편에서 새로 쓰는 벽·바닥, 소품 면, 벽 장식(간판·게시물). 모두 코드로 그린다.
    public static partial class Claude2Builder
    {
        private const string DecorDir = TexRoot + "Decor/";

        private static readonly Color32 Ink = new(34, 34, 38, 255);
        private static readonly Color32 PaperTone = new(214, 208, 190, 255);
        private static readonly Color32 White = new(222, 220, 210, 255);
        private static readonly Color32 SteelD = new(46, 54, 54, 255);
        private static readonly Color32 SteelM = new(98, 106, 108, 255);
        private static readonly Color32 SteelL = new(150, 156, 152, 255);
        private static readonly Color32 SignRed = new(170, 44, 38, 255);
        private static readonly Color32 SignGreen = new(46, 110, 70, 255);
        private static readonly Color32 SignBlue = new(44, 72, 120, 255);
        private static readonly Color32 Amber = new(217, 164, 65, 255);
        private static readonly Color32 RustC = new(122, 74, 46, 255);
        private static readonly Color32 Blood = new(92, 12, 16, 255);
        private static readonly Color32 Clear = new(0, 0, 0, 0);
        private static readonly Color32 Marker = new(40, 60, 140, 255);
        private static readonly Color32 MarkerRed = new(168, 36, 36, 255);

        private static void BuildArt()
        {
            NewSurfaces();
            GeneratorFaces();
            FuelProps();
            MorgueProps();
            ClinicProps();
            MiscProps();
            Signs();
            Boards();
        }

        #region 벽·바닥

        private static void NewSurfaces()
        {
            // 응급실: 청록 페인트 벽에 허리 높이 붉은 안내선
            PixelCanvas p = Team("Assets/Seonho/04.Sprite/Tile/Wall/낡은 청록빛 페인트 벽 질감.png", 64, 64);
            p.RectBlend(0, 0, 64, 20, new Color32(56, 72, 70, 255), 0.55f);
            p.Rect(0, 20, 64, 1, new Color32(40, 48, 46, 255));
            p.Rect(0, 25, 64, 3, new Color32(150, 50, 44, 255));
            p.Rect(0, 28, 64, 1, new Color32(196, 190, 176, 255));
            p.Noise(0.03f);
            for (int i = 0; i < 4; i++) p.Drip(p.Rand(2, 62), p.Rand(30, 60), p.Rand(6, 16), RustC, 0.25f);
            p.Save(SurfaceDir + "wall_er.png", true);

            // 방재실: 베이지 회벽, 아래는 녹색 걸레받이 칠
            p = Team("Assets/Seonho/04.Sprite/Tile/Wall/ChatGPT 이미지 2026년 11월 28일 오후 02_23_06-1.png", 64, 64);
            p.RectBlend(0, 0, 64, 22, new Color32(70, 96, 80, 255), 0.8f);
            p.Rect(0, 22, 64, 1, new Color32(46, 60, 50, 255));
            p.Mottle(0.05f, 8);
            p.Noise(0.03f);
            p.Save(SurfaceDir + "wall_safe.png", true);

            // 지하: 얼룩진 회색 페인트, 천장 아래로 배관 한 줄
            p = Team("Assets/Seonho/04.Sprite/Tile/Ceil/낡고 얼룩진 회색 페인트 벽면 텍스처.png", 64, 64);
            p.Scale(0, 0, 1f);
            p.Mottle(0.12f, 10);
            for (int i = 0; i < 9; i++) p.Drip(p.Rand(1, 63), p.Rand(40, 52), p.Rand(10, 30), new Color32(60, 58, 50, 255), 0.35f);
            p.Rect(0, 54, 64, 5, new Color32(70, 74, 72, 255));
            p.Rect(0, 58, 64, 1, new Color32(110, 116, 112, 255));
            p.Rect(0, 54, 64, 1, new Color32(30, 34, 34, 255));
            for (int x = 6; x < 64; x += 21) p.Rect(x, 52, 3, 9, SteelD);
            p.Save(SurfaceDir + "wall_basement.png", true);

            // 영안실: 누렇게 바랜 흰 타일
            p = new PixelCanvas(64, 64, 2101);
            p.Fill(new Color32(196, 196, 184, 255));
            for (int ty = 0; ty < 8; ty++)
            for (int tx = 0; tx < 8; tx++)
            {
                float k = 0.92f + p.Rand() * 0.12f;
                for (int y = ty * 8; y < ty * 8 + 8; y++)
                for (int x = tx * 8; x < tx * 8 + 8; x++) p.Scale(x, y, k);
                p.Bevel(tx * 8, ty * 8, 8, 8, 1.06f, 0.9f);
            }
            for (int i = 0; i < 64; i += 8)
            {
                p.Rect(i, 0, 1, 64, new Color32(120, 118, 104, 255));
                p.Rect(0, i, 64, 1, new Color32(120, 118, 104, 255));
            }
            p.Line(20, 40, 27, 31, new Color32(90, 88, 80, 255), 0.8f);
            p.Line(27, 31, 25, 26, new Color32(90, 88, 80, 255), 0.7f);
            p.RectBlend(0, 0, 64, 14, new Color32(110, 98, 70, 255), 0.25f);
            p.Mottle(0.08f, 12);
            p.Noise(0.025f);
            p.Save(SurfaceDir + "wall_morgue.png", true);

            // 구급차 하역장: 거친 콘크리트, 아래에 황흑 띠
            p = Team("Assets/Seonho/04.Sprite/Tile/Ceil/낡은 콘크리트 벽면 텍스처.png", 64, 64);
            for (int x = 0; x < 64; x++)
            for (int y = 2; y < 9; y++)
                p.Set(x, y, (x + y) / 5 % 2 == 0 ? Amber : new Color32(26, 26, 24, 255));
            p.RectBlend(0, 2, 64, 7, new Color32(60, 56, 48, 255), 0.35f);
            p.Mottle(0.1f, 8);
            p.Noise(0.04f);
            p.Save(SurfaceDir + "wall_garage.png", true);

            Team("Assets/Seonho/04.Sprite/Tile/Floor/산화 얼룩 콘크리트 타일 표면.png", 64, 64).Save(SurfaceDir + "floor_morgue.png", true);

            // 카드로 여는 관제동 문
            p = new PixelCanvas(64, 64, 2102);
            p.Fill(new Color32(92, 100, 104, 255));
            p.Mottle(0.06f, 10);
            p.Bevel(2, 0, 60, 62);
            p.Rect(10, 30, 44, 2, SteelD);
            p.Rect(44, 34, 10, 14, new Color32(30, 34, 36, 255));
            p.Rect(46, 42, 6, 3, new Color32(60, 66, 70, 255));
            p.Rect(48, 37, 2, 2, new Color32(206, 44, 38, 255));
            p.Rect(8, 50, 26, 8, White);
            HangulText.Draw(p, 10, 51, "관제동", Ink);
            p.Scratches(14, 0.18f);
            p.Save(SurfaceDir + "gate_card.png", false);

            // 연구동 격리 차단문: 두꺼운 철문에 황흑 사선
            p = new PixelCanvas(64, 64, 2103);
            p.Fill(new Color32(110, 112, 104, 255));
            p.Mottle(0.07f, 9);
            for (int x = 0; x < 64; x++)
            for (int y = 0; y < 8; y++)
                p.Set(x, y, (x + y) / 4 % 2 == 0 ? Amber : new Color32(24, 24, 22, 255));
            for (int y = 12; y < 62; y += 10) p.Rect(0, y, 64, 1, SteelD);
            p.Rect(4, 40, 56, 13, new Color32(196, 60, 46, 255));
            HangulText.Centered(p, 32, 42, "격리 구역", White);
            p.Bevel(0, 0, 64, 64);
            for (int i = 0; i < 6; i++) p.Drip(p.Rand(2, 62), p.Rand(30, 62), p.Rand(6, 18), RustC, 0.35f);
            p.Save(SurfaceDir + "gate_research.png", false);

            // 빗장 걸린 서관 뒷문
            p = new PixelCanvas(64, 64, 2104);
            p.Fill(new Color32(136, 120, 96, 255));
            p.Mottle(0.1f, 7);
            for (int x = 0; x < 64; x += 8) p.Rect(x, 0, 1, 64, new Color32(110, 96, 76, 255));
            p.Rect(0, 30, 64, 7, SteelD);
            p.Rect(0, 36, 64, 1, new Color32(20, 22, 22, 255));
            p.Rect(6, 26, 4, 15, SteelM);
            p.Rect(54, 26, 4, 15, SteelM);
            p.Bevel(0, 0, 64, 64);
            p.Save(SurfaceDir + "gate_bars.png", false);
        }

        private static PixelCanvas Team(string path, int w, int h)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                Report.AppendLine("팀 텍스처 없음: " + path);
                var blank = new PixelCanvas(w, h, 1);
                blank.Fill(new Color32(120, 120, 116, 255));
                return blank;
            }
            return PixelCanvas.From(texture, w, h);
        }

        #endregion

        #region 발전기

        private static void GeneratorFaces()
        {
            Color32 paint = new(78, 96, 72, 255);

            var p = new PixelCanvas(64, 48, 2201);
            p.Fill(paint);
            p.Mottle(0.08f, 8);
            for (int x = 6; x < 58; x += 4) p.Rect(x, 12, 2, 24, new Color32(56, 70, 52, 255));
            p.Rect(4, 38, 26, 6, PaperTone);
            p.Text(6, 39, "DIESEL", Ink);
            p.Rect(36, 38, 22, 6, new Color32(196, 60, 46, 255));
            p.Text(38, 39, "HOT", White);
            p.Rect(0, 0, 64, 3, SteelD);
            for (int i = 0; i < 6; i++) p.Drip(p.Rand(2, 62), p.Rand(20, 46), p.Rand(5, 14), new Color32(30, 30, 24, 255), 0.4f);
            p.Noise(0.04f);
            p.Save(PropDir + "gen_engine.png", false);

            p = new PixelCanvas(48, 48, 2202);
            p.Fill(paint);
            p.Mottle(0.08f, 8);
            p.Disc(24, 26, 10, new Color32(56, 70, 52, 255));
            p.Ring(24, 26, 10, SteelD, 1f);
            p.Noise(0.04f);
            p.Save(PropDir + "gen_engine_end.png", false);

            p = new PixelCanvas(40, 56, 2203);
            p.Fill(paint);
            p.Rect(4, 6, 32, 44, new Color32(30, 34, 30, 255));
            for (int y = 7; y < 50; y += 2) p.Rect(5, y, 30, 1, new Color32(90, 100, 88, 255));
            p.Bevel(4, 6, 32, 44);
            p.Noise(0.05f);
            p.Save(PropDir + "gen_radiator.png", false);

            p = new PixelCanvas(48, 56, 2204);
            p.Fill(paint);
            p.Mottle(0.08f, 8);
            for (int y = 8; y < 52; y += 6) p.Rect(4, y, 40, 2, new Color32(56, 70, 52, 255));
            p.Save(PropDir + "gen_radiator_side.png", false);

            p = new PixelCanvas(48, 48, 2205);
            p.Fill(paint);
            p.Mottle(0.1f, 8);
            p.Disc(16, 30, 5, SteelD);
            p.Disc(34, 18, 4, SteelD);
            p.Stain(28, 30, 8, new Color32(26, 26, 20, 255), 0.4f);
            p.Save(PropDir + "gen_top.png", false);

            p = new PixelCanvas(64, 28, 2206);
            p.Fill(SteelM);
            p.Mottle(0.08f, 8);
            p.Rect(40, 6, 4, 16, new Color32(20, 20, 18, 255));
            p.Rect(41, 7, 2, 6, new Color32(120, 90, 40, 255));
            p.Text(4, 18, "FUEL", Ink);
            p.Save(PropDir + "gen_tank.png", false);

            // 계기판: 0 꺼짐, 1~4 연료 눈금
            for (int state = 0; state <= 4; state++)
            {
                p = new PixelCanvas(48, 40, 2210 + state);
                p.Fill(new Color32(40, 46, 44, 255));
                p.Bevel(0, 0, 48, 40);
                p.Disc(16, 20, 11, state == 0 ? new Color32(120, 118, 104, 255) : new Color32(222, 214, 184, 255));
                p.Ring(16, 20, 11, SteelD, 1f);
                for (int i = 0; i <= 4; i++)
                {
                    float a = Mathf.Lerp(200f, -20f, i / 4f) * Mathf.Deg2Rad;
                    p.Set(16 + Mathf.RoundToInt(Mathf.Cos(a) * 9f), 20 + Mathf.RoundToInt(Mathf.Sin(a) * 9f), i == 0 ? SignRed : Ink);
                }
                float value = state == 0 ? 0f : (state - 0.5f) / 4f;
                float angle = Mathf.Lerp(200f, -20f, value) * Mathf.Deg2Rad;
                p.Line(16, 20, 16 + Mathf.RoundToInt(Mathf.Cos(angle) * 8f), 20 + Mathf.RoundToInt(Mathf.Sin(angle) * 8f), SignRed);
                p.Text(9, 9, "E   F", state == 0 ? new Color32(60, 60, 56, 255) : Ink);
                p.Disc(37, 28, 3, state == 0 ? new Color32(60, 40, 36, 255) : new Color32(111, 211, 154, 255));
                p.Disc(37, 16, 3, state == 1 ? new Color32(206, 44, 38, 255) : new Color32(60, 40, 36, 255));
                p.Rect(32, 5, 10, 4, SteelM);
                p.Noise(0.03f);
                p.Save(PropDir + "gen_panel_" + state + ".png", false);
            }
        }

        #endregion

        #region 경유

        private static void FuelProps()
        {
            var p = new PixelCanvas(48, 64, 2301);
            p.Fill(new Color32(44, 70, 110, 255));
            p.Mottle(0.1f, 8);
            foreach (int y in new[] { 14, 46 }) { p.Rect(0, y, 48, 3, new Color32(30, 48, 76, 255)); p.Rect(0, y + 3, 48, 1, new Color32(80, 110, 150, 255)); }
            for (int x = 0; x < 48; x++) p.Scale(x, 0, 1f);
            for (int x = 0; x < 48; x++)
            {
                float k = 0.75f + 0.4f * Mathf.Sin(Mathf.PI * x / 47f);
                for (int y = 0; y < 64; y++) p.Scale(x, y, k);
            }
            p.Rect(12, 24, 24, 15, PaperTone);
            HangulText.Centered(p, 24, 27, "경유", Ink);
            p.Rect(22, 34, 4, 4, SignRed);
            for (int i = 0; i < 8; i++) p.Drip(p.Rand(1, 47), p.Rand(40, 63), p.Rand(8, 24), RustC, 0.45f);
            p.Scratches(18, 0.2f);
            p.Save(PropDir + "drum_side.png", false);

            p = new PixelCanvas(32, 32, 2302);
            p.Fill(new Color32(44, 70, 110, 255));
            p.Ring(16, 16, 14, new Color32(30, 48, 76, 255), 1f);
            p.Disc(22, 10, 3, SteelD);
            p.Disc(9, 21, 2, SteelD);
            p.Stain(14, 16, 6, new Color32(30, 26, 20, 255), 0.5f);
            p.Save(PropDir + "drum_top.png", false);

            p = new PixelCanvas(32, 40, 2303);
            p.Fill(new Color32(150, 40, 34, 255));
            p.Mottle(0.08f, 6);
            p.Line(4, 6, 28, 30, new Color32(110, 28, 24, 255));
            p.Line(28, 6, 4, 30, new Color32(110, 28, 24, 255));
            p.Bevel(1, 1, 30, 34);
            p.Rect(6, 34, 20, 4, new Color32(110, 28, 24, 255));
            p.Scratches(10, 0.2f);
            p.Save(PropDir + "can_front.png", false);

            p = new PixelCanvas(16, 40, 2304);
            p.Fill(new Color32(130, 34, 30, 255));
            p.Mottle(0.08f, 6);
            p.Save(PropDir + "can_side.png", false);

            p = new PixelCanvas(32, 16, 2305);
            p.Fill(new Color32(130, 34, 30, 255));
            p.Rect(4, 6, 10, 4, SteelD);
            p.Save(PropDir + "can_top.png", false);

            // 특수의료사업단 운반 상자
            p = new PixelCanvas(64, 48, 2306);
            p.Fill(new Color32(120, 112, 84, 255));
            for (int y = 0; y < 48; y += 8) p.Rect(0, y, 64, 1, new Color32(92, 84, 60, 255));
            p.Mottle(0.1f, 6);
            HangulText.Centered(p, 32, 30, "특수의료사업단", new Color32(40, 36, 30, 255), 0.85f);
            HangulText.Centered(p, 32, 16, "생체 · 취급주의", new Color32(150, 40, 34, 255), 0.85f);
            p.Text(4, 4, "NO 12", new Color32(40, 36, 30, 255), 0.8f);
            p.Frame(0, 0, 64, 48, new Color32(70, 62, 44, 255));
            p.Save(PropDir + "crate_transport.png", false);
        }

        #endregion

        #region 영안실

        private static void MorgueProps()
        {
            // 냉장고 앞판: 서랍 구멍 3x2. 문짝은 서랍마다 따로 붙는다.
            var p = new PixelCanvas(96, 78, 2401);
            p.Fill(new Color32(150, 156, 154, 255));
            for (int x = 0; x < 96; x++)
            for (int y = 0; y < 78; y++)
                if ((x + y * 3) % 7 == 0) p.Scale(x, y, 1.05f);
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 3; col++)
            {
                int x0 = 4 + col * 31, y0 = 6 + row * 35;
                p.Rect(x0, y0, 26, 31, new Color32(14, 16, 18, 255));
                p.Frame(x0 - 1, y0 - 1, 28, 33, SteelD);
            }
            p.Rect(0, 0, 96, 4, SteelD);
            p.Mottle(0.06f, 10);
            p.Save(PropDir + "morgue_front.png", false);

            p = new PixelCanvas(32, 78, 2402);
            p.Fill(new Color32(140, 146, 144, 255));
            p.Mottle(0.06f, 8);
            p.Save(PropDir + "morgue_side.png", false);

            for (int n = 1; n <= 12; n++)
            {
                p = new PixelCanvas(26, 32, 2410 + n);
                p.Fill(new Color32(170, 176, 172, 255));
                p.Bevel(0, 0, 26, 32);
                p.Rect(5, 13, 16, 3, SteelD);
                p.Rect(5, 16, 16, 1, new Color32(220, 222, 216, 255));
                p.Rect(7, 22, 12, 7, PaperTone);
                p.TextCentered(13, 23, n.ToString(), Ink);
                if (n == 10) p.RectBlend(7, 22, 12, 7, new Color32(200, 60, 50, 255), 0.35f);
                p.Scratches(4, 0.15f);
                p.Noise(0.02f);
                p.Save(PropDir + "morgue_door_" + n + ".png", false);
            }

            p = new PixelCanvas(24, 64, 2403);
            p.Fill(new Color32(30, 32, 34, 255));
            for (int y = 0; y < 64; y++) p.Set(12, y, new Color32(80, 84, 86, 255));
            p.Mottle(0.15f, 6);
            p.Save(PropDir + "bag_top.png", false);

            p = new PixelCanvas(32, 12, 2404);
            p.Fill(new Color32(26, 28, 30, 255));
            p.Mottle(0.15f, 4);
            p.Save(PropDir + "bag_side.png", false);

            p = new PixelCanvas(24, 64, 2405);
            p.Fill(new Color32(198, 194, 180, 255));
            p.Rect(0, 46, 24, 3, new Color32(60, 56, 50, 255));
            p.Rect(0, 18, 24, 3, new Color32(60, 56, 50, 255));
            p.Rect(18, 18, 6, 1, new Color32(60, 56, 50, 255));
            p.Stain(12, 34, 7, new Color32(150, 140, 120, 255), 0.4f);
            p.Stain(10, 56, 4, new Color32(150, 140, 120, 255), 0.4f);
            p.Noise(0.03f);
            p.Save(PropDir + "stretcher_top.png", false);
        }

        #endregion

        #region 진료 소품

        private static void ClinicProps()
        {
            var p = new PixelCanvas(24, 72, 2501);
            p.Fill(new Color32(64, 96, 94, 255));
            p.Mottle(0.1f, 6);
            p.Stain(12, 36, 6, new Color32(70, 20, 22, 255), 0.6f);
            p.Stain(9, 30, 3, new Color32(70, 20, 22, 255), 0.5f);
            p.Rect(0, 62, 24, 1, new Color32(40, 60, 60, 255));
            p.Save(PropDir + "optable_pad.png", false);

            p = new PixelCanvas(64, 8, 2502);
            p.Fill(new Color32(50, 76, 74, 255));
            p.Rect(0, 0, 64, 2, SteelM);
            p.Save(PropDir + "optable_side.png", false);

            p = new PixelCanvas(16, 32, 2503);
            p.Fill(SteelL);
            p.Mottle(0.06f, 6);
            p.Rect(0, 28, 16, 2, SteelD);
            p.Save(PropDir + "optable_base.png", false);

            p = new PixelCanvas(24, 8, 2504);
            p.Fill(new Color32(52, 40, 30, 255));
            p.Rect(10, 1, 4, 6, SteelL);
            p.Save(PropDir + "strap.png", false);

            p = new PixelCanvas(32, 16, 2505);
            p.Fill(new Color32(204, 204, 196, 255));
            p.Rect(0, 14, 32, 2, new Color32(170, 170, 162, 255));
            p.Drip(10, 13, 9, RustC, 0.4f);
            p.Save(PropDir + "sink_front.png", false);

            p = new PixelCanvas(32, 24, 2506);
            p.Fill(new Color32(204, 204, 196, 255));
            p.Rect(3, 3, 26, 16, new Color32(170, 168, 160, 255));
            p.Disc(16, 9, 2, SteelD);
            p.Stain(17, 9, 5, RustC, 0.35f);
            p.Save(PropDir + "sink_top.png", false);

            p = new PixelCanvas(32, 32, 2507);
            p.Fill(new Color32(52, 60, 64, 255));
            p.Line(4, 30, 20, 8, new Color32(150, 160, 160, 255), 0.6f);
            p.Line(20, 8, 28, 2, new Color32(150, 160, 160, 255), 0.4f);
            p.Line(20, 8, 30, 14, new Color32(150, 160, 160, 255), 0.5f);
            p.RectBlend(2, 18, 10, 12, new Color32(100, 110, 114, 255), 0.25f);
            p.Frame(0, 0, 32, 32, SteelL);
            p.Save(PropDir + "mirror.png", false);

            p = new PixelCanvas(32, 32, 2508);
            p.Fill(Clear);
            p.Ring(16, 16, 14, new Color32(30, 30, 30, 255), 1f);
            p.Ring(16, 16, 13, new Color32(40, 40, 40, 255), 1f);
            p.Ring(16, 16, 11, SteelL, 1f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                p.Line(16, 16, 16 + Mathf.RoundToInt(Mathf.Cos(a) * 11f), 16 + Mathf.RoundToInt(Mathf.Sin(a) * 11f), SteelM);
            }
            p.Disc(16, 16, 2, SteelD);
            p.Save(PropDir + "wheel.png", false);

            p = new PixelCanvas(48, 96, 2509);
            p.Fill(new Color32(150, 40, 34, 255));
            p.Rect(4, 34, 30, 56, new Color32(30, 36, 40, 255));
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 4; col++)
            {
                Color32 can = ((row + col) % 3) switch { 0 => new Color32(170, 60, 50, 255), 1 => new Color32(60, 110, 150, 255), _ => new Color32(190, 170, 70, 255) };
                p.Rect(6 + col * 7, 38 + row * 10, 5, 7, can);
                p.Rect(6 + col * 7, 37 + row * 10, 5, 1, SteelL);
            }
            p.RectBlend(4, 34, 30, 56, new Color32(140, 160, 170, 255), 0.18f);
            p.Line(6, 88, 30, 40, new Color32(200, 210, 214, 255), 0.25f);
            p.Rect(37, 60, 8, 20, new Color32(30, 30, 30, 255));
            for (int y = 62; y < 78; y += 3) p.Rect(39, y, 4, 1, SteelL);
            p.Rect(6, 6, 34, 12, new Color32(30, 30, 30, 255));
            p.Rect(4, 22, 36, 8, White);
            HangulText.Centered(p, 22, 23, "음료", SignRed);
            p.Mottle(0.06f, 8);
            p.Scratches(16, 0.2f);
            p.Save(PropDir + "vending_front.png", false);

            p = new PixelCanvas(40, 96, 2510);
            p.Fill(new Color32(130, 34, 30, 255));
            p.Mottle(0.08f, 8);
            p.Save(PropDir + "vending_side.png", false);
        }

        #endregion

        #region 기타 소품

        private static void MiscProps()
        {
            // 밸브 손잡이: 돌아가는 네 장면
            for (int f = 0; f < 4; f++)
            {
                var p = new PixelCanvas(32, 32, 2601 + f);
                p.Fill(Clear);
                p.Ring(16, 16, 13, new Color32(150, 40, 34, 255), 1f);
                p.Ring(16, 16, 12, new Color32(170, 50, 40, 255), 1f);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90f + f * 22.5f) * Mathf.Deg2Rad;
                    p.Line(16, 16, 16 + Mathf.RoundToInt(Mathf.Cos(a) * 12f), 16 + Mathf.RoundToInt(Mathf.Sin(a) * 12f), new Color32(150, 40, 34, 255));
                }
                p.Disc(16, 16, 3, SteelD);
                p.Save(PropDir + "valve_" + f + ".png", false);
            }

            var safe = new PixelCanvas(40, 40, 2610);
            safe.Fill(new Color32(52, 66, 58, 255));
            safe.Mottle(0.08f, 6);
            safe.Bevel(1, 1, 38, 38);
            safe.Rect(6, 12, 14, 20, new Color32(24, 28, 26, 255));
            for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
                safe.Rect(8 + c * 4, 14 + r * 4, 3, 3, new Color32(150, 150, 140, 255));
            safe.Rect(8, 28, 10, 2, new Color32(111, 211, 154, 255));
            safe.Disc(29, 20, 4, SteelL);
            safe.Rect(28, 12, 2, 16, SteelL);
            safe.Save(PropDir + "safe_front.png", false);
            safe = new PixelCanvas(40, 40, 2612);
            safe.Fill(new Color32(20, 24, 22, 255));
            safe.Frame(0, 0, 40, 40, new Color32(52, 66, 58, 255));
            safe.Frame(1, 1, 38, 38, new Color32(40, 50, 44, 255));
            safe.Rect(3, 17, 34, 2, new Color32(70, 80, 74, 255));
            safe.Mottle(0.1f, 6);
            safe.Save(PropDir + "safe_inside.png", false);
            safe = new PixelCanvas(24, 40, 2611);
            safe.Fill(new Color32(44, 56, 50, 255));
            safe.Mottle(0.08f, 6);
            safe.Save(PropDir + "safe_side.png", false);

            // CCTV 화면: 꺼짐 / 켜짐
            for (int state = 0; state < 2; state++)
            {
                var p = new PixelCanvas(96, 24, 2620 + state);
                p.Fill(new Color32(20, 22, 24, 255));
                for (int s = 0; s < 4; s++)
                {
                    int x0 = 2 + s * 24;
                    p.Rect(x0, 2, 20, 18, state == 0 ? new Color32(14, 16, 16, 255) : new Color32(70, 84, 80, 255));
                    if (state == 1)
                    {
                        for (int i = 0; i < 40; i++) p.Blend(x0 + p.Rand(0, 20), 2 + p.Rand(0, 18), new Color32(160, 176, 170, 255), 0.3f);
                        p.Rect(x0 + 3, 4, 12, 1, new Color32(40, 50, 48, 255));
                        p.Line(x0 + 4, 5, x0 + 10, 14, new Color32(40, 50, 48, 255));
                        p.Line(x0 + 16, 5, x0 + 12, 14, new Color32(40, 50, 48, 255));
                        p.Text(x0 + 1, 15, "C" + (s + 1), new Color32(220, 230, 220, 255));
                        if (s == 2) p.Rect(x0 + 1, 3, 18, 16, new Color32(40, 44, 42, 255));
                    }
                    else p.Line(x0 + 2, 18, x0 + 9, 9, new Color32(60, 66, 68, 255), 0.5f);
                    p.Frame(x0 - 1, 1, 22, 20, SteelD);
                }
                p.Save(PropDir + "cctv_" + (state == 0 ? "off" : "on") + ".png", false);
            }

            var keys = new PixelCanvas(32, 12, 2630);
            keys.Fill(new Color32(60, 62, 60, 255));
            for (int y = 2; y < 10; y += 3)
            for (int x = 2; x < 30; x += 3)
                keys.Rect(x, y, 2, 2, new Color32(150, 150, 140, 255));
            keys.Save(PropDir + "keyboard.png", false);

            var bench = new PixelCanvas(64, 16, 2631);
            bench.Fill(new Color32(120, 90, 60, 255));
            for (int y = 0; y < 16; y += 4) bench.Rect(0, y, 64, 1, new Color32(70, 52, 36, 255));
            bench.Mottle(0.12f, 5);
            bench.Save(PropDir + "bench_seat.png", false);
        }

        #endregion
    }
}
