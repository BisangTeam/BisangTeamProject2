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
            ShiftBoard();
            BuildHospitalArt(c);
            GimmickArt();
            VentArt();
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
            for (int i = 0; i < 10; i++) p.Drip(p.Rand(3, 61), p.Rand(20, 60), p.Rand(6, 20), RustC, 0.45f);
            p.Scratches(18, 0.25f);
            p.Noise(0.05f);
            Save(p, "door_heavy");

            // 메인 홀 출입문: 베이지 철제 양문, 철망 유리창 둘. 글자는 문이 아니라 옆 번호판에 쓴다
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
            p.Noise(0.03f);
            Save(p, "door_h1");
        }

        #endregion

        #region 간판

        private static void Signs()
        {
            Color32 plate = new(222, 220, 210, 255), dark = new(36, 40, 42, 255);
            Plate("sign_bay", "후문 반입실", dark, Amber, 1);
            Plate("sign_ante", "반입 전실 · 검수", dark, Amber, 1);
            Plate("sign_storage", "물품·린넨 창고", dark, Amber, 1);
            
            Plate("sign_fire_door", "직원 구역 · 병원 내부", SignRed, White, 1);
            Plate("sign_staff", "직원 전용 구역", SignGreen, White, 1);
            Plate("sign_locker", "탈의·세면실", plate, Ink, 1);
            Plate("sign_office", "직원 사무실", plate, Ink, 1);
            Plate("sign_rest", "직원 휴게실", plate, Ink, 1);
            Plate("sign_control", "관리실 · 출입 통제", dark, White, 1);
            Plate("sign_control_inside", "관리실", dark, White, 1);
            Plate("sign_hall_left", "← 메인 홀", plate, SignBlue, 1);
            Plate("sign_hall_right", "메인 홀 →", plate, SignBlue, 1);
            Plate("sign_h1", "메인 홀 출입문  472", dark, White, 1);
            Plate("sign_reception", "안내", SignBlue, White, 1);
            Plate("sign_west", "서관 ←", plate, SignBlue, 1);
            Plate("sign_east", "동관 →", plate, SignBlue, 1);
            Plate("sign_north", "북관 ↑", plate, SignBlue, 1);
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
                "메인 홀 472번 문은",
                "원격으로 잠겨 있다",
                "",
                "해제는 관리실",
                "출입 통제반에서",
                "",
                "해제 후에는",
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

        // 상자 면에 그리는 것들. 상자·문에 그린 글자는 저해상도에서 깨지므로 글자는 하나도 넣지 않는다.
        private static void AccessPanel()
        {
            // 출입 통제반 숫자판: 번호 입력 창과 같은 모양. 밝은 회색 판에 흰 네모 키 아홉 개, 맨 위에 상태 표시등
            // (잠김 빨강 / 해제 초록). 글자는 없다 — 상자 면의 글자는 저해상도에서 깨진다.
            foreach (bool open in new[] { false, true })
            {
                var p = new PixelCanvas(40, 48, open ? 7702 : 7701);
                p.Fill(new Color32(150, 152, 148, 255));
                p.Mottle(0.04f, 8);
                p.Frame(0, 0, 40, 48, new Color32(70, 72, 70, 255));
                p.Bevel(1, 1, 38, 46, 1.1f, 0.76f);
                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                {
                    int x = 6 + col * 10, y = 26 - row * 10;
                    p.Rect(x - 1, y - 1, 10, 10, new Color32(60, 62, 62, 255));
                    p.Rect(x, y, 8, 8, new Color32(236, 234, 226, 255));
                    p.Rect(x, y, 8, 1, new Color32(196, 194, 186, 255));
                    p.Rect(x + 3, y + 3, 2, 2, new Color32(120, 120, 116, 255));
                }
                Color32 led = open ? LedGreen : LedRed;
                p.Rect(14, 39, 12, 5, new Color32(36, 38, 40, 255));
                p.Rect(15, 40, 10, 3, led);
                p.Blend(14, 41, led, 0.4f);
                p.Blend(25, 41, led, 0.4f);
                p.Noise(0.03f);
                Save(p, open ? "access_open" : "access_locked");
            }

            // 심전도 모니터: 검은 화면에 초록 파형 한 줄
            var m = new PixelCanvas(48, 36, 7703);
            m.Fill(new Color32(54, 58, 60, 255));
            m.Bevel(0, 0, 48, 36, 1.12f, 0.72f);
            m.Rect(4, 8, 40, 24, new Color32(8, 16, 12, 255));
            int[] wave = { 0, 0, 0, 1, 0, 0, -1, 8, -6, 0, 0, 1, 2, 1, 0, 0, 0, 0, 0, 0 };
            for (int x = 0; x < 38; x++)
            {
                int y = 18 + wave[x % wave.Length];
                m.Set(5 + x, y, new Color32(90, 240, 130, 255));
                m.Blend(5 + x, y + 1, new Color32(90, 240, 130, 255), 0.35f);
            }
            m.Disc(40f, 4f, 1.5f, new Color32(90, 240, 130, 255));
            Save(m, "monitor_ecg");

            // 비품함: 회색 철제 양문, 손잡이, 아래 통풍구
            var cab = new PixelCanvas(40, 64, 7704);
            cab.Fill(new Color32(128, 134, 132, 255));
            cab.Mottle(0.06f, 8);
            cab.Frame(0, 0, 40, 64, SteelD);
            cab.Rect(19, 2, 2, 60, SteelD);
            cab.Rect(15, 30, 2, 8, SteelL);
            cab.Rect(23, 30, 2, 8, SteelL);
            for (int y = 6; y < 14; y += 2) cab.Rect(5, y, 10, 1, SteelD);
            cab.Bevel(2, 2, 17, 60, 1.08f, 0.8f);
            cab.Bevel(21, 2, 17, 60, 1.08f, 0.8f);
            cab.Noise(0.03f);
            Save(cab, "cabinet_supply");
            var cabSide = new PixelCanvas(32, 64, 7705);
            cabSide.Fill(new Color32(112, 118, 116, 255));
            cabSide.Mottle(0.06f, 8);
            cabSide.Frame(0, 0, 32, 64, SteelD);
            Save(cabSide, "cabinet_supply_side");
            // 찌그러진 비품함 (쓰러진 뒤 위를 보는 면)
            cab.Line(4, 50, 30, 20, Ink, 0.6f);
            cab.Line(6, 52, 33, 22, SteelL, 0.5f);
            cab.Scratches(30, 0.4f);
            Save(cab, "cabinet_supply_dented");

            // 종이상자: 테이프 한 줄, 글자 없음
            var box = new PixelCanvas(48, 40, 7706);
            box.Fill(new Color32(168, 132, 86, 255));
            box.Mottle(0.08f, 6);
            box.Rect(0, 18, 48, 4, new Color32(190, 168, 120, 255));
            box.Frame(0, 0, 48, 40, new Color32(120, 92, 58, 255));
            box.Noise(0.03f);
            Save(box, "carton");
            var boxTop = new PixelCanvas(48, 40, 7707);
            boxTop.Fill(new Color32(176, 140, 92, 255));
            boxTop.Mottle(0.06f, 6);
            boxTop.Rect(21, 0, 6, 40, new Color32(196, 176, 128, 255));
            boxTop.Frame(0, 0, 48, 40, new Color32(120, 92, 58, 255));
            Save(boxTop, "carton_top");

            // 나무 운반 상자 (팔레트 짐): 널빤지 결
            var crate = new PixelCanvas(64, 48, 7708);
            crate.Fill(new Color32(150, 116, 72, 255));
            for (int y = 0; y < 48; y += 8)
            {
                crate.Rect(0, y, 64, 1, new Color32(96, 72, 44, 255));
                crate.Mottle(0.03f, 5);
            }
            crate.Rect(0, 0, 4, 48, new Color32(118, 90, 54, 255));
            crate.Rect(60, 0, 4, 48, new Color32(118, 90, 54, 255));
            crate.Line(4, 2, 59, 45, new Color32(118, 90, 54, 255));
            crate.Line(4, 3, 59, 46, new Color32(118, 90, 54, 255));
            crate.Noise(0.04f);
            Save(crate, "crate_wood");

            // 배전 릴레이 함: 회색 함, 레버 셋, 표시등
            var relay = new PixelCanvas(32, 40, 7709);
            relay.Fill(new Color32(110, 116, 114, 255));
            relay.Bevel(0, 0, 32, 40, 1.12f, 0.72f);
            for (int i = 0; i < 3; i++)
            {
                relay.Rect(5 + i * 9, 14, 5, 14, new Color32(40, 44, 46, 255));
                relay.Rect(6 + i * 9, i == 1 ? 15 : 22, 3, 5, new Color32(170, 60, 50, 255));
            }
            relay.Disc(26f, 34f, 1.6f, new Color32(220, 170, 60, 255));
            Save(relay, "relay_box");

            // 자판기: 음료 칸과 동전 투입구. 상표 글자 없음
            var vend = new PixelCanvas(48, 96, 7710);
            vend.Fill(new Color32(150, 40, 34, 255));
            vend.Rect(5, 30, 38, 60, new Color32(24, 28, 30, 255));
            Color32[] cans = { new(200, 60, 50, 255), new(60, 110, 170, 255), new(220, 190, 70, 255), new(70, 150, 90, 255) };
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 5; col++)
                vend.Rect(8 + col * 7, 34 + row * 11, 5, 8, cans[(row + col) % cans.Length]);
            vend.Rect(6, 8, 36, 12, new Color32(30, 32, 34, 255));
            vend.Rect(38, 22, 3, 6, new Color32(160, 160, 150, 255));
            vend.Bevel(0, 0, 48, 96, 1.1f, 0.75f);
            Save(vend, "vending_plain");

            // 화분 (빌보드): 투명 바탕에 큰 잎 몇 장, 아래 흙
            var plant = new PixelCanvas(40, 56, 7711);
            plant.Fill(Clear);
            Color32 leafDark = new(40, 78, 46, 255), leaf = new(64, 112, 62, 255), leafLight = new(98, 146, 84, 255);
            (int x, int y, int len, int dir)[] leaves = { (20, 6, 40, 0), (19, 8, 30, -1), (21, 8, 30, 1), (18, 10, 22, -2), (22, 10, 22, 2), (20, 10, 26, -1) };
            foreach (var (x0, y0, len, dir) in leaves)
            {
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    int x = x0 + Mathf.RoundToInt(dir * len * 0.4f * t * t * 1.4f);
                    int y = y0 + i;
                    int half = Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * 3.5f);
                    for (int dx = -half; dx <= half; dx++)
                        plant.Set(x + dx, y, dx < 0 ? leafDark : dx == 0 ? leafLight : leaf);
                }
            }
            plant.Rect(14, 0, 12, 6, new Color32(70, 50, 36, 255));
            Save(plant, "plant");
            var pot = new PixelCanvas(32, 32, 7712);
            pot.Fill(new Color32(160, 86, 56, 255));
            pot.Mottle(0.08f, 5);
            pot.Rect(0, 26, 32, 6, new Color32(176, 98, 64, 255));
            pot.Rect(0, 25, 32, 1, new Color32(110, 58, 38, 255));
            Save(pot, "pot");
            var soil = new PixelCanvas(16, 16, 7713);
            soil.Fill(new Color32(64, 46, 32, 255));
            soil.Noise(0.2f);
            Save(soil, "soil");

            // 깨진 천장등 (빌보드): 전선에 매달린 갓, 깨진 유리
            var lamp = new PixelCanvas(24, 40, 7714);
            lamp.Fill(Clear);
            lamp.Line(12, 39, 12, 22, Ink);
            lamp.Line(11, 22, 7, 14, new Color32(70, 80, 78, 255));
            lamp.Line(12, 22, 17, 12, new Color32(70, 80, 78, 255));
            lamp.Rect(6, 10, 12, 3, new Color32(70, 80, 78, 255));
            lamp.Set(9, 8, new Color32(200, 210, 210, 255));
            lamp.Set(14, 7, new Color32(200, 210, 210, 255));
            lamp.Set(18, 30, new Color32(255, 220, 140, 255));
            lamp.Set(19, 31, new Color32(255, 240, 180, 255));
            Save(lamp, "lamp_broken");

            // 바닥에 흩어진 유리 조각
            var glass = new PixelCanvas(40, 32, 7715);
            glass.Fill(Clear);
            for (int i = 0; i < 60; i++)
            {
                int x = glass.Rand(2, 38), y = glass.Rand(2, 30);
                glass.Set(x, y, new Color32(210, 220, 220, 255));
                if (glass.Rand() < 0.4f) glass.Set(x + 1, y, new Color32(160, 176, 176, 255));
            }
            Save(glass, "glass");

            // 바닥에 고인 물
            var puddle = new PixelCanvas(40, 32, 7716);
            puddle.Fill(Clear);
            puddle.Stain(20f, 16f, 13f, new Color32(40, 52, 56, 255), 0.6f);
            puddle.Stain(26f, 12f, 7f, new Color32(70, 86, 90, 255), 0.4f);
            Save(puddle, "puddle");
        }

        #endregion

        #region 안내도

        // 관리실 벽의 병원 내부 구역 안내도. 실제 격자를 그대로 줄여 그리므로 맵과 어긋나지 않는다.
        private static void PlanBoard(int[,] grid)
        {
            // 제목이 잘리지 않게 판 너비는 제목과 평면 중 넓은 쪽에 맞추고, 평면은 가운데에 둔다.
            // 도입부와 메인 홀만 그린다 (설계 x 0~32, y -1~20). 병원 나머지는 관리실 안내도에 없다.
            const int cell = 4, pad = 6, header = 18;
            const string title = "내부 구역 안내도";
            const int areaW = 33, areaH = 22;
            int mapW = areaW * cell, titleW = HangulText.Width(title);
            int w = Mathf.Max(mapW, titleW) + pad * 2, h = areaH * cell + pad * 2 + header;
            int ox = (w - mapW) / 2;
            var p = new PixelCanvas(w, h, 6601);
            p.Fill(new Color32(206, 202, 186, 255));
            p.Mottle(0.04f, 12);
            HangulText.Draw(p, (w - titleW) / 2, h - 14, title, Ink);
            static Color32 ZoneColor(IntroZone zone) => zone switch
            {
                IntroZone.Bay => new Color32(190, 172, 128, 255),
                IntroZone.Logistics => new Color32(176, 160, 120, 255),
                IntroZone.Staff => new Color32(150, 184, 150, 255),
                IntroZone.Control => new Color32(120, 150, 196, 255),
                IntroZone.Passage => new Color32(150, 184, 150, 255),
                IntroZone.Hall => new Color32(224, 220, 206, 255),
                _ => new Color32(176, 178, 170, 255)
            };
            for (int x = 0; x < areaW && x < _gridW; x++)
            for (int y = 0; y < areaH && y < _gridH; y++)
            {
                int v = grid[x, y];
                if (v == Void) continue;
                Color32 col = v >= WallBase ? new Color32(60, 60, 58, 255) : ZoneColor((IntroZone)v);
                p.Rect(ox + x * cell, pad + y * cell, cell, cell, col);
            }
            foreach (DoorSpec door in Doors)
            {
                Vector2Int u = Cell(door.Cell.x, door.Cell.y);
                if (u.x < 0 || u.x >= areaW || u.y < 0 || u.y >= areaH) continue;
                Color32 col = door.Look == IntroDoor.Hall ? SignRed : door.Look == IntroDoor.Heavy ? Amber : White;
                if (door.Temp) col = new Color32(120, 120, 116, 255);
                p.Rect(ox + u.x * cell, pad + u.y * cell, cell, cell, col);
            }
            // 현 위치 (관리실)
            Vector2Int here = Cell(14, 16);
            p.Disc(ox + here.x * cell + cell * 0.5f, pad + here.y * cell + cell * 0.5f, 2.6f, SignRed);
            p.Frame(0, 0, w, h, new Color32(90, 86, 76, 255));
            p.Noise(0.02f);
            Save(p, "board_plan");
        }

        // 직원 사무실 화이트보드: 교대 시간표만 적혀 있다. 판 크기는 글줄에 맞춘다.
        private static void ShiftBoard()
        {
            const int pad = 9, line = 15;
            string title = "교대 시간";
            (string label, string time)[] rows =
            {
                ("주간", "07:00 ~ 15:00"),
                ("저녁", "15:00 ~ 23:00"),
                ("야간", "23:00 ~ 07:00")
            };
            int labelW = HangulText.Width("저녁") + 8;
            int textW = HangulText.Width(title);
            foreach (var (_, time) in rows) textW = Mathf.Max(textW, labelW + HangulText.Width(time));
            int w = textW + pad * 2, h = line * (rows.Length + 1) + pad * 2 + 6;

            var p = new PixelCanvas(w, h, 6603);
            p.Fill(new Color32(228, 228, 222, 255));
            p.Mottle(0.025f, 10);
            // 덜 지운 마커 자국
            p.Stain(w * 0.7f, h * 0.35f, 9f, new Color32(150, 160, 176, 255), 0.12f);
            p.Stain(w * 0.25f, h * 0.2f, 7f, new Color32(170, 150, 150, 255), 0.1f);
            p.Frame(0, 0, w, h, new Color32(150, 154, 156, 255));
            p.Frame(1, 1, w - 2, h - 2, new Color32(190, 194, 196, 255));
            p.Rect(4, 2, w - 8, 2, new Color32(120, 124, 126, 255));

            Color32 blue = new(40, 64, 140, 255), red = new(168, 40, 40, 255);
            int y = h - pad - 11;
            HangulText.Draw(p, pad, y, title, red, 1f, 1, 1);
            p.Line(pad, y - 3, pad + HangulText.Width(title), y - 3, red, 0.7f);
            foreach (var (label, time) in rows)
            {
                y -= line;
                HangulText.Draw(p, pad, y, label, blue, 1f, 1, 1);
                HangulText.Draw(p, pad + labelW, y, time, blue, 1f, 1, 1);
            }
            // 모서리 자석 두 개
            p.Disc(5f, h - 5f, 2f, new Color32(200, 60, 50, 255));
            p.Disc(w - 6f, h - 5f, 2f, new Color32(60, 110, 190, 255));
            Save(p, "board_shift");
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
                ("↑ 북관 · 정문", new Color32(150, 70, 70, 255))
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
