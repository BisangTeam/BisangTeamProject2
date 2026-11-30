using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 벽에 붙는 것들: 방 이름 간판, 게시판, 수신반, 낙서. 줍는 열쇠·카드의 윗면도 여기서 그린다.
    public static partial class Claude2Builder
    {
        private static void Signs()
        {
            Color32 plate = new(222, 220, 210, 255), dark = new(36, 40, 42, 255), green = new(40, 96, 64, 255);
            SignPlate("sign_er", "응급실", new Color32(196, 52, 44, 255), White, 2);
            SignPlate("sign_triage", "분류소", plate, Ink, 1);
            SignPlate("sign_resus", "소생실", plate, new Color32(170, 40, 40, 255), 1);
            SignPlate("sign_safe", "방재실", green, White, 2);
            SignPlate("sign_generator", "발전기실 · 고압 위험", new Color32(214, 170, 50, 255), Ink, 1);
            SignPlate("sign_b1", "비상계단 · 지하 1층", green, White, 1);
            SignPlate("sign_ward", "서관 병동 201 ~ 206", plate, SignBlue, 1);
            SignPlate("sign_nurse", "간호사실", plate, Ink, 1);
            SignPlate("sign_shower", "샤워실", plate, Ink, 1);
            SignPlate("sign_dayroom", "환자 휴게실", plate, Ink, 1);
            SignPlate("sign_linen", "린넨 창고", plate, Ink, 1);
            foreach (string room in new[] { "201", "202", "205" }) SignPlate("sign_" + room, room + "호", plate, SignBlue, 1);
            SignPlate("sign_outpatient", "외래 · 원무과 →", plate, SignBlue, 1);
            SignPlate("sign_pharmacy", "약제부", plate, new Color32(40, 110, 80, 255), 1);
            SignPlate("sign_admin", "원무과 · 수납", plate, Ink, 1);
            SignPlate("sign_clinic", "외래 진료실", plate, Ink, 1);
            SignPlate("sign_radiology", "영상의학과", new Color32(60, 70, 110, 255), White, 1);
            SignPlate("sign_workshop", "작업실", dark, Amber, 1);
            SignPlate("sign_machine", "기계실 · 관계자 외", dark, Amber, 1);
            SignPlate("sign_boiler", "보일러실", dark, Amber, 1);
            SignPlate("sign_control", "관제동 · 출입 통제", dark, White, 1);
            SignPlate("sign_controlroom", "중앙 관제실", dark, White, 1);
            SignPlate("sign_server", "서버실", dark, White, 1);
            SignPlate("sign_relay", "배전실", dark, new Color32(220, 80, 60, 255), 1);
            SignPlate("sign_research", "연구동 · 격리 구역", new Color32(200, 60, 46, 255), White, 1);
            SignPlate("sign_lab", "실험실 A", plate, Ink, 1);
            SignPlate("sign_or", "수술실", new Color32(110, 30, 30, 255), new Color32(240, 120, 100, 255), 2);
            SignPlate("sign_pi", "책임연구원실", plate, Ink, 1);
            SignPlate("sign_observation", "관찰 병실", plate, Ink, 1);
            SignPlate("sign_specimen", "표본 보관실", plate, Ink, 1);
            SignPlate("sign_prep", "처치 준비실", plate, Ink, 1);
            SignPlate("sign_morgue", "영안실", new Color32(24, 24, 26, 255), new Color32(210, 210, 200, 255), 2);
            SignPlate("sign_autopsy", "부검실", new Color32(24, 24, 26, 255), new Color32(210, 210, 200, 255), 1);
            SignPlate("sign_archive", "기록보관실", plate, Ink, 1);
            SignPlate("sign_laundry", "세탁실", plate, Ink, 1);
            SignPlate("sign_pipes", "배관실", dark, Amber, 1);
            SignPlate("sign_up", "1층 ↑", green, White, 1);
        }

        private static void SignPlate(string name, string text, Color32 background, Color32 foreground, int scale)
        {
            int w = HangulText.Width(text) * scale + 14, h = 11 * scale + 10;
            var p = new PixelCanvas(w, h, name.GetHashCode());
            p.Fill(background);
            p.Mottle(0.05f, 6);
            p.Noise(0.02f);
            HangulText.Draw(p, 7, 4 + scale, text, foreground, 1f, scale);
            p.Bevel(0, 0, w, h, 1.12f, 0.72f);
            p.Set(2, h - 3, new Color32(150, 150, 146, 255));
            p.Set(w - 3, h - 3, new Color32(150, 150, 146, 255));
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(2, w - 2), p.Rand(2, h - 2), p.Rand(2, 6), new Color32(90, 80, 60, 255), 0.25f);
            p.Save(DecorDir + name + ".png", false);
        }

        private static void Boards()
        {
            WhiteBoard();
            FirePanel();
            ShutterPanel();
            WallFloorPlan();
            Calendar();
            CorkBoard();
            Roster();
            Lightbox();
            Graffiti("graffiti_lights", new[] { "불 끄지 마", "어두운 데로만 다닌다" }, new Color32(40, 40, 46, 255), 4101);
            Graffiti("graffiti_12", new[] { "12  12  12", "읽어 줘" }, new Color32(90, 20, 20, 255), 4102);
            Graffiti("graffiti_sorry", new[] { "미안해" }, new Color32(40, 50, 110, 255), 4103);
            Poster();
            CardReader();
            Items();
            StairsArt();
            Fixtures();
        }

        // 계단: 벽 장식으로 붙여 내려가는 단/올라가는 단처럼 보이게 한다.
        private static void StairsArt()
        {
            foreach (bool down in new[] { true, false })
            {
                var p = new PixelCanvas(96, 48, down ? 4030 : 4031);
                p.Fill(new Color32(20, 22, 22, 255));
                for (int i = 0; i < 8; i++)
                {
                    // 아래로 갈수록 어둡고 좁아지는 계단 (올라가는 계단은 위로 갈수록)
                    float k = down ? 1f - i / 9f : 0.35f + i / 12f;
                    int inset = down ? i * 3 : (7 - i) * 3;
                    int y = down ? 40 - i * 5 : i * 5 + 2;
                    var tread = new Color32((byte)(110 * k), (byte)(112 * k), (byte)(108 * k), 255);
                    p.Rect(inset + 4, y, 88 - inset * 2, 4, tread);
                    p.Rect(inset + 4, y + 4, 88 - inset * 2, 1, new Color32((byte)(150 * k), (byte)(150 * k), (byte)(144 * k), 255));
                }
                p.Rect(2, 0, 3, 48, new Color32(70, 74, 72, 255));
                p.Rect(91, 0, 3, 48, new Color32(70, 74, 72, 255));
                p.Mottle(0.1f, 6);
                p.Noise(0.04f);
                p.Save(DecorDir + (down ? "stairs_down" : "stairs_up") + ".png", false);
            }
        }

        private static void Fixtures()
        {
            // 소화전함
            var p = new PixelCanvas(40, 56, 4040);
            p.Fill(new Color32(176, 46, 40, 255));
            p.Mottle(0.06f, 6);
            p.Rect(4, 8, 32, 34, new Color32(60, 30, 30, 255));
            p.Ring(20, 25, 10, new Color32(200, 196, 180, 255), 1f);
            p.Ring(20, 25, 7, new Color32(200, 196, 180, 255), 1f);
            p.Rect(4, 44, 32, 9, White);
            HangulText.Centered(p, 20, 44, "소화전", new Color32(176, 46, 40, 255));
            p.Bevel(0, 0, 40, 56);
            p.Save(DecorDir + "hydrant.png", false);

            // 수술등: 아래에서 올려다본 원판
            p = new PixelCanvas(48, 24, 4041);
            p.Fill(Clear);
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 48; x++)
            {
                float dx = (x - 23.5f) / 23f, dy = (y - 11.5f) / 11f;
                if (dx * dx + dy * dy > 1f) continue;
                p.Set(x, y, dx * dx + dy * dy > 0.7f ? SteelM : new Color32(226, 230, 220, 255));
            }
            foreach (var (x, y) in new[] { (16, 12), (24, 12), (32, 12), (20, 7), (28, 7), (20, 17), (28, 17) })
                p.Disc(x, y, 2.4f, new Color32(250, 246, 220, 255));
            p.Save(DecorDir + "surgical_lamp.png", false);

            // 보일러 동체
            p = new PixelCanvas(64, 48, 4042);
            p.Fill(new Color32(96, 88, 76, 255));
            for (int x = 0; x < 64; x++)
            {
                float k = 0.7f + 0.45f * Mathf.Sin(Mathf.PI * x / 63f);
                for (int y = 0; y < 48; y++) p.Scale(x, y, k);
            }
            foreach (int y in new[] { 8, 24, 40 }) for (int x = 2; x < 62; x += 5) p.Disc(x, y, 1f, SteelL);
            p.Disc(20, 30, 6, new Color32(222, 214, 184, 255));
            p.Ring(20, 30, 6, SteelD, 1f);
            p.Line(20, 30, 24, 34, SignRed);
            p.Disc(44, 30, 5, new Color32(222, 214, 184, 255));
            p.Ring(44, 30, 5, SteelD, 1f);
            p.Line(44, 30, 41, 26, SignRed);
            for (int i = 0; i < 10; i++) p.Drip(p.Rand(2, 62), p.Rand(20, 46), p.Rand(6, 18), RustC, 0.45f);
            p.Save(DecorDir + "boiler_front.png", false);

            // 업소용 세탁기
            p = new PixelCanvas(48, 48, 4043);
            p.Fill(new Color32(188, 190, 184, 255));
            p.Mottle(0.06f, 6);
            p.Rect(0, 40, 48, 8, new Color32(150, 152, 148, 255));
            p.Disc(24, 20, 13, SteelD);
            p.Disc(24, 20, 10, new Color32(40, 50, 54, 255));
            p.Line(17, 25, 30, 14, new Color32(120, 130, 134, 255), 0.4f);
            p.Disc(40, 44, 2, new Color32(206, 44, 38, 255));
            p.Drip(10, 38, 12, RustC, 0.4f);
            p.Save(DecorDir + "washer_front.png", false);
        }

        private static void WhiteBoard()
        {
            var p = new PixelCanvas(170, 104, 4001);
            p.Fill(new Color32(226, 228, 226, 255));
            p.Mottle(0.03f, 14);
            p.Frame(0, 0, 170, 104, SteelL);
            p.Frame(1, 1, 168, 102, SteelM);
            p.Rect(2, 2, 166, 6, new Color32(170, 172, 170, 255));
            HangulText.Draw(p, 6, 88, "11/3 야간 분류", Marker, 1f, 1, 1);
            for (int x = 4; x < 166; x++) p.Blend(x, 84, Marker, 0.5f);
            HangulText.Draw(p, 6, 70, "02:24  12 — 혼자 걸어옴", Marker, 1f, 1, 1);
            HangulText.Draw(p, 6, 56, "02:31  소생실 앞 벽에 귀", Marker, 1f, 1, 1);
            HangulText.Draw(p, 6, 42, "07 격리 해제?? 확인 요망", MarkerRed, 1f, 1, 1);
            HangulText.Draw(p, 6, 28, "보호자 연락 금지 (지시)", Marker, 1f, 1, 1);
            p.Line(6, 32, 120, 34, MarkerRed, 0.8f);
            for (int i = 0; i < 40; i++) p.Blend(p.Rand(110, 166), p.Rand(10, 60), new Color32(160, 170, 190, 255), 0.4f);
            HangulText.Draw(p, 120, 12, "도망쳐", MarkerRed, 0.9f, 1, 1);
            p.Save(DecorDir + "board_whiteboard.png", false);
        }

        private static void FirePanel()
        {
            var p = new PixelCanvas(128, 80, 4002);
            p.Fill(new Color32(170, 56, 48, 255));
            p.Mottle(0.06f, 8);
            p.Rect(6, 6, 116, 64, new Color32(40, 42, 44, 255));
            HangulText.Draw(p, 8, 70, "방재 수신반", White, 0.9f);
            string[] zones = { "응급실", "서관", "관제동", "연구동", "동관", "지하" };
            for (int i = 0; i < zones.Length; i++)
            {
                int y = 58 - i * 9;
                bool lit = i is 1 or 2 or 3;
                p.Disc(14, y + 3, 2.5f, lit ? new Color32(230, 60, 50, 255) : new Color32(70, 30, 28, 255));
                HangulText.Draw(p, 22, y - 1, zones[i], new Color32(200, 200, 190, 255), 0.85f);
            }
            p.Rect(84, 14, 30, 50, new Color32(60, 64, 66, 255));
            p.Disc(99, 50, 6, SteelL);
            p.Rect(97, 46, 4, 8, SteelD);
            p.Text(88, 18, "RESET", new Color32(200, 200, 190, 255));
            p.Bevel(0, 0, 128, 80);
            p.Save(DecorDir + "board_fire_panel.png", false);
        }

        private static void ShutterPanel()
        {
            var p = new PixelCanvas(64, 80, 4003);
            p.Fill(new Color32(110, 116, 112, 255));
            p.Mottle(0.06f, 6);
            p.Bevel(0, 0, 64, 80);
            p.Rect(6, 52, 52, 22, new Color32(214, 170, 50, 255));
            HangulText.Centered(p, 32, 62, "방화셔터", Ink, 0.95f);
            HangulText.Centered(p, 32, 53, "수동 조작반", Ink, 0.85f);
            p.Disc(32, 32, 10, new Color32(40, 42, 44, 255));
            p.Disc(32, 32, 7, SteelL);
            p.Rect(31, 26, 2, 12, new Color32(20, 20, 20, 255));
            HangulText.Centered(p, 32, 8, "관리자 키", Ink, 0.9f);
            p.Disc(12, 32, 3, new Color32(60, 30, 28, 255));
            p.Disc(52, 32, 3, new Color32(60, 30, 28, 255));
            p.Save(DecorDir + "board_shutter_panel.png", false);
        }

        private static void WallFloorPlan()
        {
            int[,] grid = LayoutGrid();
            const int cell = 2;
            var p = new PixelCanvas(60 * cell + 12, MapH * cell + 26, 4004);
            p.Fill(new Color32(214, 214, 206, 255));
            for (int x = 0; x < 60; x++)
            for (int y = 0; y < MapH; y++)
            {
                int v = grid[x, y];
                if (v == Void) continue;
                p.Rect(6 + x * cell, 6 + y * cell, cell, cell, v >= WallBase ? new Color32(70, 80, 90, 255) : new Color32(236, 236, 230, 255));
            }
            p.Disc(6 + 28 * cell, 6 + 9 * cell, 2.5f, StampRed);
            HangulText.Draw(p, 6, p.H - 14, "피난 안내도 · 1층", Ink, 0.9f);
            p.Frame(0, 0, p.W, p.H, new Color32(60, 66, 66, 255));
            p.Save(DecorDir + "board_floorplan.png", false);
        }

        private static void Calendar()
        {
            var p = new PixelCanvas(64, 84, 4005);
            p.Fill(new Color32(232, 230, 222, 255));
            p.Rect(0, 64, 64, 20, new Color32(80, 120, 150, 255));
            HangulText.Centered(p, 32, 70, "11월", White);
            for (int d = 0; d < 30; d++)
            {
                int col = (d + 0) % 7, row = d / 7;
                p.Text(3 + col * 9, 54 - row * 11, (d + 1).ToString(), d % 7 == 6 ? StampRed : Ink, 0.85f);
            }
            p.Ring(3 + 2 * 9 + 2, 56, 5, StampRed, 0.9f);
            p.Line(3 + 0 * 9, 10, 3 + 6 * 9 + 6, 4, Pencil, 0.5f);
            p.Save(DecorDir + "board_calendar.png", false);
        }

        private static void CorkBoard()
        {
            var p = new PixelCanvas(128, 84, 4006);
            p.Fill(new Color32(150, 110, 70, 255));
            for (int i = 0; i < 900; i++) p.Blend(p.Rand(0, 128), p.Rand(0, 84), new Color32(110, 76, 44, 255), 0.5f);
            p.Frame(0, 0, 128, 84, new Color32(90, 66, 40, 255));
            (int x, int y, int w, int h, Color32 c, string text)[] notes =
            {
                (8, 44, 40, 32, new Color32(230, 226, 210, 255), "공지"),
                (54, 50, 34, 26, PaperYellow, "근무"),
                (92, 36, 30, 40, new Color32(220, 220, 214, 255), "세션"),
                (14, 8, 52, 30, new Color32(226, 220, 200, 255), "혈액팩"),
                (74, 6, 44, 26, PaperPink, "면회")
            };
            foreach (var (x, y, w, h, c, text) in notes)
            {
                p.Rect(x + 1, y - 1, w, h, new Color32(70, 50, 30, 255));
                p.Rect(x, y, w, h, c);
                HangulText.Draw(p, x + 3, y + h - 13, text, Ink, 0.85f);
                for (int r = 0; r < h / 6 - 2; r++) p.Rect(x + 3, y + h - 18 - r * 5, w - 8 - p.Rand(0, 10), 1, PrintGray);
                p.Disc(x + w / 2, y + h - 2, 1.5f, StampRed);
            }
            p.Save(DecorDir + "board_cork.png", false);
        }

        private static void Roster()
        {
            var p = new PixelCanvas(96, 72, 4007);
            p.Fill(new Color32(228, 228, 220, 255));
            HangulText.Draw(p, 4, 58, "11월 야간 근무", Ink, 0.9f);
            string[] names = { "오미란", "정은비", "이수정", "김혜원" };
            for (int i = 0; i < names.Length; i++)
            {
                int y = 44 - i * 11;
                HangulText.Draw(p, 4, y, names[i], Ink, 0.85f);
                for (int c = 0; c < 6; c++) p.Frame(40 + c * 9, y, 8, 9, PrintGray);
                if (i < 3) p.Line(2, y + 4, 38, y + 5, StampRed, 0.8f);
            }
            p.Save(DecorDir + "board_roster.png", false);
        }

        private static void Lightbox()
        {
            var p = new PixelCanvas(64, 84, 4008);
            p.Fill(new Color32(206, 220, 226, 255));
            p.Frame(0, 0, 64, 84, SteelM);
            p.Rect(6, 6, 52, 72, new Color32(20, 26, 30, 255));
            for (int i = 0; i < 7; i++)
            for (int s = -1; s <= 1; s += 2)
                p.Line(32, 60 - i * 7, 32 + s * 22, 56 - i * 7 - 4, new Color32(170, 186, 190, 255), 0.5f);
            p.Rect(30, 14, 4, 56, new Color32(150, 166, 170, 255));
            p.Rect(29, 40, 8, 6, new Color32(250, 250, 246, 255));
            p.Text(8, 70, "12", new Color32(230, 230, 230, 255));
            p.Save(DecorDir + "board_xray.png", false);
        }

        // 벽에 직접 쓴 글씨. 배경은 투명.
        private static void Graffiti(string name, string[] lines, Color32 color, int seed)
        {
            int w = 0;
            foreach (string line in lines) w = Mathf.Max(w, HangulText.Width(line) * 2 + 12);
            var p = new PixelCanvas(w, lines.Length * 26 + 8, seed);
            p.Fill(Clear);
            for (int i = 0; i < lines.Length; i++)
            {
                HangulText.Draw(p, 6 + p.Rand(0, 6), p.H - 26 - i * 26, lines[i], color, 0.85f, 2, 1);
                for (int k = 0; k < 4; k++) p.Drip(p.Rand(6, w - 6), p.H - 28 - i * 26, p.Rand(3, 10), color, 0.4f);
            }
            p.Save(DecorDir + name + ".png", false);
        }

        private static void Poster()
        {
            var p = new PixelCanvas(64, 90, 4009);
            p.Fill(new Color32(226, 222, 206, 255));
            p.Rect(0, 70, 64, 20, new Color32(170, 50, 44, 255));
            HangulText.Centered(p, 32, 76, "혈류 집중", White, 0.95f);
            p.Disc(32, 44, 13, new Color32(190, 70, 60, 255));
            for (int i = 0; i < 5; i++)
            {
                float a = (90f + i * 72f) * Mathf.Deg2Rad;
                p.Line(32, 44, 32 + Mathf.RoundToInt(Mathf.Cos(a) * 26), 44 + Mathf.RoundToInt(Mathf.Sin(a) * 22), new Color32(150, 40, 40, 255));
            }
            HangulText.Centered(p, 32, 6, "안전 수칙 준수", Ink, 0.85f);
            p.Mottle(0.05f, 8);
            p.Save(DecorDir + "board_poster.png", false);
        }

        private static void CardReader()
        {
            var p = new PixelCanvas(24, 36, 4010);
            p.Fill(new Color32(40, 44, 46, 255));
            p.Bevel(0, 0, 24, 36);
            p.Rect(6, 8, 12, 2, SteelL);
            p.Disc(12, 26, 3, new Color32(206, 44, 38, 255));
            p.Save(DecorDir + "card_reader.png", false);
        }

        // 줍는 물건의 윗면
        private static void Items()
        {
            var p = new PixelCanvas(32, 32, 4020);
            p.Fill(Clear);
            p.Ring(12, 18, 7, SteelL, 1f);
            p.Ring(12, 18, 6, SteelM, 1f);
            foreach (var (x, y, ex, ey) in new[] { (16, 14, 26, 6), (12, 12, 14, 0), (8, 14, 2, 4) })
            {
                p.Line(x, y, ex, ey, new Color32(190, 170, 90, 255));
                p.Line(x + 1, y, ex + 1, ey, new Color32(160, 140, 70, 255));
            }
            p.Rect(18, 22, 12, 8, new Color32(200, 60, 46, 255));
            p.Save(DecorDir + "item_keyring.png", false);

            p = new PixelCanvas(32, 32, 4021);
            p.Fill(Clear);
            p.Ring(8, 24, 5, SteelL, 1f);
            p.Line(11, 21, 26, 6, SteelL);
            p.Line(12, 21, 27, 6, SteelM);
            p.Rect(22, 4, 3, 5, SteelL);
            p.Rect(2, 4, 14, 10, new Color32(214, 170, 50, 255));
            p.Text(3, 6, "OL2", Ink);
            p.Save(DecorDir + "item_keytag.png", false);

            p = new PixelCanvas(40, 26, 4022);
            p.Fill(new Color32(226, 226, 220, 255));
            p.Rect(0, 18, 40, 8, new Color32(52, 104, 120, 255));
            p.Rect(3, 3, 12, 13, new Color32(120, 110, 100, 255));
            p.Disc(9, 10, 3, new Color32(190, 170, 150, 255));
            for (int r = 0; r < 3; r++) p.Rect(18, 12 - r * 4, 18 - r * 3, 1, PrintGray);
            p.Frame(0, 0, 40, 26, new Color32(150, 150, 146, 255));
            p.Save(DecorDir + "item_card.png", false);
        }
    }
}
