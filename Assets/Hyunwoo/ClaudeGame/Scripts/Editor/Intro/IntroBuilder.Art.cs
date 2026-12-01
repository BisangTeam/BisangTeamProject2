using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 도입부에서 새로 쓰는 그림: 문 세 가지, 간판, 안내문, 잠금 표시등, 벽 카메라, 관리실 장치 면, 안내도.
    // 모두 코드로 그린다. 저채도 회색·베이지에 표시등과 피만 색을 띤다.
    public static partial class IntroBuilder
    {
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
        private static readonly Color32 Clear = new(0, 0, 0, 0);
        private static readonly Color32 LedRed = new(255, 60, 44, 255);
        private static readonly Color32 LedGreen = new(70, 255, 110, 255);

        private static void BuildArt(Ctx c)
        {
            Doors3();
            Signs();
            Notices();
            Things();
            AccessPanel();
            PlanBoard(c.Grid);
            ZoneBoard();
        }

        private static void Save(PixelCanvas p, string name, bool repeat = false) => p.Save(Tex + name + ".png", repeat);

        private static PixelCanvas FromTeam(string path, int w, int h)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return PixelCanvas.From(texture, w, h);
            var blank = new PixelCanvas(w, h, 7);
            blank.Fill(SteelM);
            blank.Mottle(0.1f, 8);
            return blank;
        }

        #region 문

        private static void Doors3()
        {
            // 외부 반입구: 회청색 철제 양문, 가로 밀대, 바깥 빗장 쪽에서 감긴 사슬
            PixelCanvas p = FromTeam("Assets/Hyunwoo/Raycasting2D/Textures/Metal.png", 64, 64);
            p.RectBlend(0, 0, 64, 64, new Color32(84, 98, 108, 255), 0.55f);
            p.Frame(0, 0, 64, 64, SteelD);
            p.Frame(1, 1, 62, 62, SteelD);
            p.Rect(31, 2, 2, 60, SteelD);
            for (int leaf = 0; leaf < 2; leaf++)
            {
                int x0 = leaf == 0 ? 4 : 35;
                p.Bevel(x0, 6, 25, 50, 1.1f, 0.78f);
                p.Rect(x0 + 2, 28, 21, 3, SteelL);
                p.Rect(x0 + 2, 27, 21, 1, SteelD);
            }
            for (int i = 0; i < 9; i++)
            {
                int x = 20 + i * 3, y = 34 - (i % 2);
                p.Rect(x, y, 3, 2, new Color32(140, 140, 132, 255));
                p.Set(x + 1, y, new Color32(70, 70, 66, 255));
            }
            p.Rect(29, 27, 6, 6, new Color32(176, 140, 60, 255));
            p.Frame(30, 31, 4, 3, new Color32(120, 110, 90, 255));
            p.Rect(0, 0, 64, 4, new Color32(60, 60, 56, 255));
            for (int x = 0; x < 64; x += 8) p.Rect(x, 0, 4, 4, Amber);
            HangulText.Draw(p, 6, 47, "외부 반입구", new Color32(230, 226, 212, 255), 0.75f);
            for (int i = 0; i < 6; i++) p.Drip(p.Rand(3, 61), p.Rand(40, 60), p.Rand(6, 18), RustC, 0.35f);
            p.Noise(0.04f);
            Save(p, "door_back");

            // 방화문: 녹이 오른 두꺼운 철문, 리벳, 큰 손잡이, 아래 경고 줄무늬
            p = FromTeam("Assets/Hyunwoo/Raycasting2D/Textures/Metal.png", 64, 64);
            p.RectBlend(0, 0, 64, 64, new Color32(92, 70, 58, 255), 0.6f);
            p.Mottle(0.18f, 7);
            p.Frame(0, 0, 64, 64, SteelD);
            p.Frame(1, 1, 62, 62, new Color32(60, 44, 36, 255));
            p.Bevel(4, 8, 56, 52, 1.12f, 0.7f);
            for (int x = 6; x < 60; x += 8)
            {
                p.Set(x, 57, SteelL);
                p.Set(x, 10, SteelL);
            }
            for (int y = 14; y < 56; y += 8)
            {
                p.Set(6, y, SteelL);
                p.Set(57, y, SteelL);
            }
            p.Rect(48, 22, 4, 18, SteelD);
            p.Rect(49, 23, 2, 16, SteelL);
            p.Rect(44, 30, 10, 3, SteelM);
            p.Rect(0, 0, 64, 7, Ink);
            for (int x = -6; x < 64; x += 8)
                for (int k = 0; k < 4; k++) p.Line(x + k, 0, x + k + 6, 6, new Color32(210, 170, 50, 255));
            p.Rect(12, 44, 30, 12, White);
            p.Frame(12, 44, 30, 12, SignRed);
            HangulText.Draw(p, 15, 46, "방화문", SignRed);
            for (int i = 0; i < 10; i++) p.Drip(p.Rand(3, 61), p.Rand(20, 60), p.Rand(6, 20), RustC, 0.45f);
            p.Scratches(18, 0.25f);
            p.Noise(0.05f);
            Save(p, "door_heavy");

            // H-1: 베이지 철제 양문, 철망 유리창 둘, 위에 문 번호
            p = new PixelCanvas(64, 64, 4411);
            p.Fill(new Color32(176, 168, 146, 255));
            p.Mottle(0.06f, 9);
            p.Frame(0, 0, 64, 64, SteelD);
            p.Rect(31, 1, 2, 62, SteelD);
            for (int leaf = 0; leaf < 2; leaf++)
            {
                int x0 = leaf == 0 ? 6 : 38;
                p.Rect(x0, 30, 20, 20, new Color32(30, 38, 40, 255));
                for (int g = 0; g < 20; g += 4)
                {
                    p.Rect(x0 + g, 30, 1, 20, new Color32(80, 90, 90, 255));
                    p.Rect(x0, 30 + g, 20, 1, new Color32(80, 90, 90, 255));
                }
                p.Frame(x0 - 1, 29, 22, 22, SteelM);
                p.Rect(x0, 3, 20, 7, new Color32(140, 140, 132, 255));
                p.Rect(leaf == 0 ? 27 : 34, 20, 2, 8, SteelD);
            }
            p.Rect(23, 54, 18, 8, Ink);
            p.TextCentered(32, 56, "H-1", White);
            p.Noise(0.03f);
            Save(p, "door_h1");
        }

        #endregion

        #region 간판

        private static void Signs()
        {
            Color32 plate = new(222, 220, 210, 255), dark = new(36, 40, 42, 255);
            Plate("sign_bay", "물품 반입실", dark, Amber, 1);
            Plate("sign_ante", "반입 전실 · 검수", dark, Amber, 1);
            Plate("sign_storage", "의료용품 창고", dark, Amber, 1);
            Plate("sign_aux", "보조 창고", dark, Amber, 1);
            Plate("sign_fire_door", "방화문 · 병원 내부", SignRed, White, 1);
            Plate("sign_staff", "직원 전용 구역", SignGreen, White, 1);
            Plate("sign_locker", "직원 탈의실", plate, Ink, 1);
            Plate("sign_office", "직원 사무실", plate, Ink, 1);
            Plate("sign_janitor", "청소도구실", plate, Ink, 1);
            Plate("sign_control", "관리실 · 출입 통제", dark, White, 1);
            Plate("sign_control_inside", "관리실", dark, White, 1);
            Plate("sign_hall_left", "← 중앙홀", plate, SignBlue, 1);
            Plate("sign_hall_right", "중앙홀 →", plate, SignBlue, 1);
            Plate("sign_h1", "H-1 중앙홀 출입문", dark, White, 1);
            Plate("sign_reception", "안내", SignBlue, White, 1);
            Plate("sign_west", "서관 ←", plate, SignBlue, 1);
            Plate("sign_east", "동관 →", plate, SignBlue, 1);
            Plate("sign_south", "남관 ↓", plate, SignBlue, 1);
        }

        private static void Plate(string name, string text, Color32 background, Color32 foreground, int scale)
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
            Save(p, name);
        }

        #endregion

        #region 안내문

        private static void Notices()
        {
            Paper("notice_intake", "물품 반입 안내", new[]
            {
                "반입 22:00 ~ 05:00",
                "외부문은 반입 후",
                "바깥에서 시정",
                "냉장품 → 창고 카트",
                "인수자 서명 필수",
                "",
                "반입 경로 외",
                "출입 금지"
            }, 120, 152, false);
            Paper("notice_ante", "검수 순서", new[]
            {
                "1. 외부 포장 제거",
                "2. 수량 확인",
                "3. 손 소독",
                "4. 창고 입고",
                "",
                "개체 반입 시",
                "검수 생략"
            }, 104, 136, false);
            Paper("notice_h1", "출입 통제 구역", new[]
            {
                "H-1 중앙홀 출입문은",
                "원격으로 잠겨 있음",
                "",
                "해제: 관리실",
                "출입 통제반",
                "",
                "해제 후 즉시",
                "통로를 비울 것"
            }, 128, 152, true);
        }

        private static void Paper(string name, string title, string[] lines, int w, int h, bool warning)
        {
            var p = new PixelCanvas(w, h, name.GetHashCode());
            p.Fill(PaperTone);
            p.Mottle(0.06f, 10);
            p.Noise(0.03f);
            if (warning) p.Rect(0, h - 20, w, 20, SignRed);
            HangulText.Draw(p, 6, h - 16, title, warning ? White : Ink);
            if (!warning) p.Rect(6, h - 20, w - 12, 1, Ink);
            for (int i = 0; i < lines.Length; i++)
                HangulText.Draw(p, 6, h - 36 - i * 14, lines[i], new Color32(52, 50, 48, 255), 0.95f);
            p.Disc(w / 2f, h - 3f, 2f, new Color32(150, 40, 34, 255));
            p.Frame(0, 0, w, h, new Color32(160, 154, 136, 255));
            for (int i = 0; i < 2; i++) p.Stain(p.Rand(10, w - 10), p.Rand(10, h - 30), p.Rand(4, 9), new Color32(150, 130, 90, 255), 0.18f);
            Save(p, name);
        }

        #endregion

        #region 물건

        private static void Things()
        {
            // 소독 매트 (바닥)
            var p = new PixelCanvas(64, 40, 5101);
            p.Fill(new Color32(46, 70, 58, 255));
            for (int y = 3; y < 37; y += 3) p.Rect(3, y, 58, 1, new Color32(30, 48, 40, 255));
            p.Frame(0, 0, 64, 40, new Color32(28, 36, 32, 255));
            p.Mottle(0.12f, 6);
            Save(p, "mat_disinfect");

            // 린넨 팔레트: 철망 안에 접힌 흰 천
            p = new PixelCanvas(64, 48, 5102);
            p.Fill(new Color32(70, 74, 72, 255));
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 3; col++)
            {
                int x = 3 + col * 20, y = 3 + row * 11;
                p.Rect(x, y, 18, 9, new Color32(210, 210, 200, 255));
                p.Rect(x, y + 4, 18, 1, new Color32(170, 170, 160, 255));
                p.Bevel(x, y, 18, 9, 1.05f, 0.85f);
            }
            for (int x = 0; x < 64; x += 6) p.Rect(x, 0, 1, 48, SteelD);
            for (int y = 0; y < 48; y += 6) p.Rect(0, y, 64, 1, SteelD);
            p.Noise(0.03f);
            Save(p, "crate_linen");

            // 냉장 박스
            p = new PixelCanvas(48, 40, 5103);
            p.Fill(new Color32(214, 214, 206, 255));
            p.Mottle(0.05f, 8);
            p.Rect(0, 30, 48, 3, new Color32(150, 150, 144, 255));
            p.Rect(20, 10, 8, 16, SignRed);
            p.Rect(16, 14, 16, 8, SignRed);
            HangulText.Draw(p, 13, 34, "혈액", new Color32(150, 30, 28, 255));
            p.Frame(0, 0, 48, 40, new Color32(120, 120, 114, 255));
            Save(p, "cooler_front");
            p = new PixelCanvas(40, 40, 5104);
            p.Fill(new Color32(206, 206, 198, 255));
            p.Rect(0, 30, 40, 3, new Color32(150, 150, 144, 255));
            for (int y = 8; y < 26; y += 4) p.Rect(8, y, 24, 1, new Color32(160, 160, 154, 255));
            Save(p, "cooler_side");
            p = new PixelCanvas(40, 48, 5105);
            p.Fill(new Color32(220, 220, 212, 255));
            p.Frame(2, 2, 36, 44, new Color32(160, 160, 154, 255));
            p.Rect(14, 20, 12, 4, new Color32(120, 120, 114, 255));
            Save(p, "cooler_top");

            // 혈액팩 (위에서 본 모양)
            p = new PixelCanvas(24, 34, 5106);
            p.Fill(Clear);
            for (int y = 2; y < 28; y++)
            for (int x = 3; x < 21; x++)
            {
                bool corner = (y < 4 || y > 25) && (x < 5 || x > 18);
                if (!corner) p.Set(x, y, new Color32(120, 14, 20, 255));
            }
            p.Rect(6, 8, 12, 9, new Color32(220, 216, 200, 255));
            p.Rect(7, 14, 10, 1, new Color32(120, 40, 40, 255));
            p.Rect(7, 11, 7, 1, new Color32(90, 90, 90, 255));
            p.Rect(11, 28, 2, 5, new Color32(200, 200, 196, 255));
            p.Rect(5, 22, 3, 3, new Color32(170, 40, 44, 255));
            Save(p, "item_bloodpack");

            // 뜯긴 환기구 구멍
            p = new PixelCanvas(32, 20, 5107);
            p.Fill(new Color32(14, 14, 16, 255));
            p.Frame(0, 0, 32, 20, new Color32(110, 112, 108, 255));
            p.Line(1, 19, 7, 14, new Color32(150, 150, 146, 255));
            p.Line(31, 1, 26, 4, new Color32(150, 150, 146, 255));
            p.Set(30, 18, new Color32(150, 150, 146, 255));
            p.Noise(0.05f);
            Save(p, "vent_open");

            // 벽 카메라 (옆모습): 오른쪽 벽 받침에서 왼쪽 아래를 본다
            p = new PixelCanvas(40, 28, 5108);
            p.Fill(Clear);
            p.Rect(32, 14, 6, 12, SteelD);
            p.Rect(26, 18, 8, 3, SteelM);
            for (int i = 0; i < 20; i++)
            {
                int x = 6 + i, y = 9 + i / 3;
                p.Rect(x, y, 1, 9, new Color32(196, 196, 188, 255));
            }
            p.Rect(4, 10, 3, 7, Ink);
            p.Set(22, 17, LedRed);
            p.Set(23, 17, LedRed);
            p.Bevel(6, 9, 20, 14, 1.12f, 0.8f);
            Save(p, "cctv_cam");

            // 뜯긴 카메라: 받침만 남고 전선이 늘어졌다
            p = new PixelCanvas(40, 40, 5109);
            p.Fill(Clear);
            p.Rect(32, 26, 6, 12, SteelD);
            p.Rect(28, 30, 5, 3, SteelM);
            p.Line(28, 31, 26, 33, SteelM);
            p.Line(31, 28, 29, 10, Ink);
            p.Line(30, 28, 26, 6, new Color32(150, 40, 34, 255));
            p.Line(32, 28, 33, 4, new Color32(40, 60, 120, 255));
            p.Set(26, 6, Amber);
            p.Set(33, 4, Amber);
            p.Set(29, 10, Amber);
            Save(p, "cctv_broken");

            // 바닥 파편: 카메라 몸체 조각, 깨진 렌즈, 유리
            p = new PixelCanvas(48, 40, 5110);
            p.Fill(Clear);
            p.Rect(10, 14, 12, 7, new Color32(186, 186, 178, 255));
            p.Bevel(10, 14, 12, 7, 1.1f, 0.8f);
            p.Ring(32, 24, 4, Ink, 1f);
            p.Disc(32, 24, 2.5f, new Color32(40, 50, 60, 255));
            for (int i = 0; i < 40; i++) p.Set(p.Rand(2, 46), p.Rand(2, 38), new Color32(200, 210, 210, 255));
            p.Rect(26, 8, 7, 4, new Color32(170, 170, 162, 255));
            p.Line(6, 30, 18, 26, Ink);
            Save(p, "debris");

            // H-1 옆 전자 잠금 장치: 위에 큰 표시등
            LockFace("lock_red", LedRed, "잠김");
            LockFace("lock_green", LedGreen, "해제");
        }

        private static void LockFace(string name, Color32 led, string word)
        {
            var p = new PixelCanvas(26, 40, name.GetHashCode());
            p.Fill(new Color32(58, 62, 64, 255));
            p.Bevel(0, 0, 26, 40, 1.15f, 0.7f);
            p.Rect(4, 2, 18, 10, new Color32(36, 38, 40, 255));
            for (int y = 4; y < 11; y += 4)
            for (int x = 6; x < 20; x += 5) p.Rect(x, y, 3, 2, new Color32(90, 94, 96, 255));
            var glow = new Color32(led.r, led.g, led.b, 255);
            for (int y = 24; y < 40; y++)
            for (int x = 1; x < 25; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(13f, 32f));
                if (d < 5f) p.Set(x, y, glow);
                else if (d < 8f) p.Blend(x, y, glow, 0.6f * (1f - (d - 5f) / 3f));
            }
            p.Disc(12f, 33.5f, 1.5f, new Color32(255, 255, 230, 255));
            HangulText.Draw(p, 2, 14, word, glow, 0.95f);
            Save(p, name);
        }

        #endregion

        #region 장치 면

        // 원격 출입 통제반: 문 번호별 토글 스위치와 표시등. H-1만 붉게(잠김)/초록(해제).
        private static void AccessPanel()
        {
            foreach (bool open in new[] { false, true })
            {
                var p = new PixelCanvas(64, 52, open ? 7702 : 7701);
                p.Fill(new Color32(40, 44, 46, 255));
                p.Bevel(0, 0, 64, 52, 1.12f, 0.7f);
                p.Rect(3, 40, 58, 10, new Color32(24, 26, 28, 255));
                HangulText.Draw(p, 6, 42, "출입 통제", new Color32(200, 196, 180, 255));
                string[] doors = { "A-1", "A-2", "B-1", "B-2", "C-1", "C-3", "S-1", "H-1" };
                for (int i = 0; i < doors.Length; i++)
                {
                    int col = i % 4, row = i / 4;
                    int x = 4 + col * 15, y = 22 - row * 18;
                    bool hall = doors[i] == "H-1";
                    p.Rect(x, y, 13, 15, new Color32(30, 32, 34, 255));
                    p.Text(x + 1, y + 9, doors[i], new Color32(180, 176, 160, 255));
                    bool up = hall ? open : i % 3 != 0;
                    p.Rect(x + 5, up ? y + 4 : y + 1, 3, 4, SteelL);
                    Color32 led = hall ? (open ? LedGreen : LedRed) : i == 2 ? new Color32(80, 60, 30, 255) : new Color32(150, 110, 40, 255);
                    p.Rect(x + 10, y + 2, 2, 2, led);
                    if (hall)
                    {
                        p.Frame(x - 1, y - 1, 15, 17, open ? LedGreen : LedRed);
                        p.Blend(x + 9, y + 1, led, 0.6f);
                        p.Blend(x + 12, y + 4, led, 0.6f);
                    }
                }
                p.Noise(0.03f);
                Save(p, open ? "access_open" : "access_locked");
            }
        }

        #endregion

        #region 안내도

        // 관리실 벽의 병원 내부 구역 안내도. 실제 격자를 그대로 줄여 그리므로 맵과 어긋나지 않는다.
        private static void PlanBoard(int[,] grid)
        {
            const int cell = 3, pad = 6, header = 18;
            int w = MapW * cell + pad * 2, h = MapH * cell + pad * 2 + header;
            var p = new PixelCanvas(w, h, 6601);
            p.Fill(new Color32(206, 202, 186, 255));
            p.Mottle(0.04f, 12);
            HangulText.Draw(p, pad, h - 14, "내부 구역 안내도", Ink);
            var zoneColor = new[]
            {
                new Color32(190, 172, 128, 255), new Color32(176, 160, 120, 255), new Color32(150, 184, 150, 255),
                new Color32(120, 150, 196, 255), new Color32(150, 184, 150, 255), new Color32(224, 220, 206, 255)
            };
            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++)
            {
                int v = grid[x, y];
                if (v == Void) continue;
                Color32 col = v >= WallBase ? new Color32(60, 60, 58, 255) : zoneColor[v];
                p.Rect(pad + x * cell, pad + y * cell, cell, cell, col);
            }
            foreach (DoorSpec door in Doors)
            {
                Vector2Int u = Cell(door.Cell.x, door.Cell.y);
                Color32 col = door.Look == IntroDoor.Hall ? SignRed : door.Look == IntroDoor.Heavy ? Amber : White;
                if (door.Temp) col = new Color32(120, 120, 116, 255);
                p.Rect(pad + u.x * cell, pad + u.y * cell, cell, cell, col);
            }
            // 현 위치 (관리실)
            Vector2Int here = Cell(5, 16);
            p.Disc(pad + here.x * cell + 1.5f, pad + here.y * cell + 1.5f, 2.2f, SignRed);
            p.Frame(0, 0, w, h, new Color32(90, 86, 76, 255));
            p.Noise(0.02f);
            Save(p, "board_plan");
        }

        private static void ZoneBoard()
        {
            var p = new PixelCanvas(128, 80, 6602);
            p.Fill(new Color32(36, 52, 72, 255));
            p.Bevel(0, 0, 128, 80, 1.1f, 0.75f);
            HangulText.Draw(p, 8, 62, "병원 안내", White);
            p.Rect(8, 58, 112, 1, new Color32(150, 160, 170, 255));
            (string text, Color32 tab)[] rows =
            {
                ("← 서관", new Color32(170, 120, 60, 255)),
                ("→ 동관", new Color32(70, 130, 90, 255)),
                ("↓ 남관 · 정문", new Color32(150, 70, 70, 255))
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 40 - i * 16;
                p.Rect(8, y - 1, 6, 12, rows[i].tab);
                HangulText.Draw(p, 18, y, rows[i].text, White);
            }
            p.Noise(0.02f);
            Save(p, "board_zones");
        }

        #endregion
    }
}
