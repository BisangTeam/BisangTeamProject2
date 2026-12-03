using System;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 기록물에 붙은 사진·도면·스캔. 열람 화면에서 휠로 넘겨 본다.
    // 사진은 장면을 그린 뒤 색을 빼고 4x4 디더링, 비네팅, 입자를 얹어 오래된 인화지처럼 만든다.
    public static partial class Claude2Builder
    {
        private static void Pictures()
        {
            EcgFlat();
            FloorPlan();
            GeneratorSteps();
            PatientPhoto("img_photo_12", "12", false, 3201);
            PatientPhoto("img_photo_07", "07", true, 3202);
            ChildDrawing();
            Envelope();
            Timetable();
            Xray();
            BodyChart("img_autopsy_body", true, 3210);
            BodyChart("img_surgery_diagram", false, 3211);
            ToeTag();
            OrgChart();
            Thumbprint();
            LimiterDiagram();
            CrewPhoto();
            Graph();
            EcgSync();
            FamilyPhoto();
            FamilyBack();
            Wiring();
        }

        #region 사진 도구

        private static readonly int[,] Bayer =
        {
            { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 }
        };

        // 장면을 오래된 사진으로: 세피아로 누르고, 명암을 몇 단계로 디더링하고, 가장자리를 어둡게
        private static void Develop(PixelCanvas p, Color32 shadow, Color32 light, int levels, float vignette)
        {
            for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                Color32 c = p.Get(x, y);
                if (c.a == 0) continue;
                float l = (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
                float dx = (x - p.W * 0.5f) / (p.W * 0.5f), dy = (y - p.H * 0.5f) / (p.H * 0.5f);
                l *= 1f - vignette * (dx * dx + dy * dy) * 0.5f;
                l += (p.Rand() - 0.5f) * 0.06f;
                float threshold = (Bayer[y & 3, x & 3] + 0.5f) / 16f - 0.5f;
                float q = Mathf.Clamp01(Mathf.Round(l * (levels - 1) + threshold) / (levels - 1));
                p.Set(x, y, Color32.Lerp(shadow, light, q));
            }
        }

        // 폴라로이드 테두리와 아래 여백 손글씨
        private static PixelCanvas Polaroid(PixelCanvas photo, string caption, int seed)
        {
            var frame = new PixelCanvas(photo.W + 16, photo.H + 40, seed);
            frame.Fill(new Color32(226, 222, 210, 255));
            frame.Mottle(0.04f, 10);
            frame.Noise(0.02f);
            Blit(frame, photo, 8, 32);
            if (!string.IsNullOrEmpty(caption)) HangulText.Draw(frame, 12, 12, caption, Pencil, 0.9f, 1, 1);
            frame.Frame(0, 0, frame.W, frame.H, new Color32(190, 186, 176, 255));
            return frame;
        }

        // 사람 하나: 머리, 어깨, 몸통. 사진 속 인물은 얼굴을 그리지 않는다.
        // 상반신: 둥근 어깨, 목, 얼굴, 정수리를 덮는 머리카락. 머리 중심 높이를 돌려준다.
        private static int Figure(PixelCanvas p, int cx, int baseY, int s, Color32 body, Color32 skin, Color32 hair, bool longHair = false)
        {
            int torsoW = 7 * s, torsoH = 9 * s;
            for (int y = 0; y < torsoH; y++)
            {
                int top = y - (torsoH - s * 2);
                int cut = top > 0 ? top * top / (s * 2) : 0;
                p.Rect(cx - torsoW / 2 + cut, baseY + y, torsoW - cut * 2, 1, body);
            }
            for (int y = 0; y < torsoH - s; y++) p.Blend(cx - torsoW / 2 + 1, baseY + y, new Color32(0, 0, 0, 255), 0.2f);
            int neckY = baseY + torsoH;
            p.Rect(cx - s, neckY - 1, s * 2, s + 2, skin);
            float r = 2.6f * s;
            float hy = neckY + s + r - 1;
            for (int y = (int)(hy - r - 1); y <= hy + r + 1; y++)
            for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - hy;
                // 얼굴은 위아래로 살짝 긴 타원
                if (dx * dx / (r * r * 0.82f) + dy * dy / (r * r) > 1f) continue;
                bool crown = dy > r * 0.3f;
                bool sides = longHair ? Mathf.Abs(dx) > r * 0.55f : Mathf.Abs(dx) > r * 0.78f && dy > -r * 0.1f;
                p.Set(x, y, crown || sides ? hair : skin);
            }
            if (longHair)
                for (int y = (int)(hy - r * 1.6f); y < hy; y++)
                {
                    p.Rect(cx - (int)(r * 0.95f), y, (int)(r * 0.4f), 1, hair);
                    p.Rect(cx + (int)(r * 0.55f), y, (int)(r * 0.4f), 1, hair);
                }
            return Mathf.RoundToInt(hy);
        }

        #endregion

        #region 의료 기록

        private static void EcgFlat()
        {
            var p = new PixelCanvas(300, 90, 3200);
            p.Fill(new Color32(236, 214, 210, 255));
            EcgGrid(p, 0, 0, p.W, p.H);
            Trace(p, 0, 230, 45, 1f, 0, 40);
            for (int x = 230; x < 290; x++) p.Set(x, 45, Ink);
            p.Text(6, 80, "II  25MM/S", Ink);
            p.Text(236, 80, "02:52", StampRed);
            HangulText.Draw(p, 200, 6, "소생실 3번", Ink, 0.8f);
            p.Noise(0.02f);
            SaveDoc(p, "img_ecg_flat");
        }

        // 심전도 파형 한 줄. offset만큼 박동이 늦게 시작한다.
        private static void Trace(PixelCanvas p, int from, int to, int baseline, float gain, int offset, int period)
        {
            int previous = baseline;
            for (int x = from; x < to; x++)
            {
                int t = ((x - from) + offset) % period;
                float v = 0f;
                if (t is >= 4 and < 9) v = Mathf.Sin((t - 4) / 5f * Mathf.PI) * 3f;
                if (t == 12) v = -3f;
                if (t == 13) v = 20f;
                if (t == 14) v = -6f;
                if (t is >= 20 and < 29) v = Mathf.Sin((t - 20) / 9f * Mathf.PI) * 5f;
                int y = baseline + Mathf.RoundToInt(v * gain);
                p.Line(x - 1, previous, x, y, Ink);
                previous = y;
            }
        }

        private static void Xray()
        {
            var p = new PixelCanvas(220, 260, 3205);
            p.Fill(new Color32(12, 16, 20, 255));
            p.Mottle(0.25f, 16);
            Color32 bone = new(210, 222, 226, 255);
            // 척추
            for (int y = 40; y < 230; y += 8) p.RectBlend(104, y, 12, 6, bone, 0.55f);
            // 갈비뼈
            for (int i = 0; i < 9; i++)
            {
                int y = 200 - i * 14;
                for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 70; k++)
                {
                    float t = k / 70f;
                    int x = 110 + s * (8 + (int)(t * 72));
                    // 척추에서 나와 살짝 올라갔다가 바깥으로 갈수록 처진다
                    int yy = y + (int)(Mathf.Sin(t * Mathf.PI) * 5) - (int)(t * t * 26);
                    p.Blend(x, yy, bone, 0.4f * (1f - t * 0.4f));
                    p.Blend(x, yy - 1, bone, 0.25f);
                }
            }
            // 쇄골
            p.Line(110, 218, 40, 228, bone, 0.6f);
            p.Line(110, 218, 180, 228, bone, 0.6f);
            // 심장 그림자
            p.Stain(122, 120, 34, new Color32(110, 120, 126, 255), 0.25f);
            // 포트 장치: 밝은 금속 사각형과 관 다섯 개
            p.Rect(112, 132, 16, 12, new Color32(250, 250, 246, 255));
            p.Frame(111, 131, 18, 14, new Color32(200, 206, 210, 255));
            (int x, int y)[] ends = { (100, 258), (130, 258), (10, 190), (210, 190), (110, 0) };
            foreach (var (ex, ey) in ends)
            {
                int sx = 120, sy = 138;
                for (int k = 0; k <= 60; k++)
                {
                    float t = k / 60f;
                    int x = Mathf.RoundToInt(Mathf.Lerp(sx, ex, t) + Mathf.Sin(t * 6f) * 4f * (1 - t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(sy, ey, t));
                    p.Blend(x, y, new Color32(240, 240, 236, 255), 0.75f);
                }
            }
            p.Text(8, 248, "R", new Color32(240, 240, 240, 255));
            p.Text(170, 248, "NO.12", new Color32(240, 240, 240, 255));
            p.Text(8, 8, "98.10.01", new Color32(200, 200, 200, 255));
            p.Noise(0.05f);
            SaveDoc(p, "img_xray_12");
        }

        // 사람 몸 앞모습 윤곽. 부검은 상처 표시, 수술은 포트와 연결관
        private static void BodyChart(string name, bool injuries, int seed)
        {
            PixelCanvas p = Blank(220, 280, PaperWarm, seed, 0.02f);
            Color32 line = new(70, 70, 76, 255);
            p.Ring(110, 236, 18, line, 1f);
            p.Line(104, 218, 104, 210, line);
            p.Line(116, 218, 116, 210, line);
            p.Line(104, 210, 70, 200, line);
            p.Line(116, 210, 150, 200, line);
            p.Line(70, 200, 56, 130, line);
            p.Line(150, 200, 164, 130, line);
            p.Line(76, 196, 82, 120, line);
            p.Line(144, 196, 138, 120, line);
            p.Line(82, 120, 84, 30, line);
            p.Line(138, 120, 136, 30, line);
            p.Line(110, 110, 106, 30, line);
            p.Line(110, 110, 114, 30, line);
            p.Line(84, 30, 106, 30, line);
            p.Line(114, 30, 136, 30, line);
            if (injuries)
            {
                foreach (var (x, y) in new[] { (110, 212), (100, 214), (120, 180), (96, 168), (130, 160), (60, 150) })
                {
                    p.Line(x - 4, y - 4, x + 4, y + 4, StampRed);
                    p.Line(x - 4, y + 4, x + 4, y - 4, StampRed);
                }
                HangulText.Draw(p, 150, 214, "경부", StampRed, 0.9f, 1, 1);
                HangulText.Draw(p, 150, 170, "늑골 다발", StampRed, 0.9f, 1, 1);
                HangulText.Draw(p, 8, 8, "정면 · 짧은 시간", Pencil, 0.9f, 1, 1);
            }
            else
            {
                p.Rect(106, 168, 8, 7, new Color32(60, 90, 130, 255));
                (int x, int y, string label)[] ports = { (104, 240, "눈"), (126, 236, "귀"), (110, 252, "뇌"), (58, 130, "손"), (96, 40, "다리") };
                foreach (var (x, y, label) in ports)
                {
                    p.Line(110, 171, x, y, new Color32(170, 50, 50, 255), 0.85f);
                    p.Disc(x, y, 2, new Color32(170, 50, 50, 255));
                    HangulText.Draw(p, x + 5, y - 4, label, new Color32(60, 60, 120, 255), 0.9f, 1, 1);
                }
                HangulText.Draw(p, 124, 166, "포트", new Color32(60, 60, 120, 255), 0.9f, 1, 1);
                HangulText.Draw(p, 8, 8, "07 · 12 동일", Pencil, 0.9f, 1, 1);
            }
            SaveDoc(p, name);
        }

        private static void Thumbprint()
        {
            PixelCanvas p = Blank(160, 160, PaperWarm, 3215, 0.02f);
            Color32 ink = new(150, 40, 40, 255);
            for (int r = 4; r < 50; r += 3)
            for (int k = 0; k < 360; k++)
            {
                float a = k * Mathf.Deg2Rad;
                float wobble = Mathf.Sin(a * 3f + r * 0.4f) * 2f;
                int x = 80 + Mathf.RoundToInt(Mathf.Cos(a) * (r * 0.75f + wobble));
                int y = 80 + Mathf.RoundToInt(Mathf.Sin(a) * (r + wobble));
                if (p.Rand() < 0.8f) p.Blend(x, y, ink, 0.7f);
            }
            HangulText.Draw(p, 10, 10, "(무인)", Pencil, 0.8f);
            SaveDoc(p, "img_thumbprint");
        }

        private static void ToeTag()
        {
            var p = new PixelCanvas(150, 240, 3216);
            p.Fill(new Color32(30, 32, 34, 255));
            p.Mottle(0.2f, 10);
            PixelCanvas tag = Blank(110, 190, Manila, 3217, 0.03f);
            for (int i = 0; i < 18; i++) { tag.Clear(0, tag.H - 1 - i, 18 - i, 1); tag.Clear(tag.W - 18 + i, tag.H - 1 - i, 18 - i, 1); }
            tag.Clear(51, 160, 8, 8);
            HangulText.Draw(tag, 10, 130, "관리번호 13", Ink, 1f);
            HangulText.Draw(tag, 10, 108, "예약", StampRed);
            HangulText.Draw(tag, 10, 92, "11. 30. 이후", Ink, 0.9f, 1, 1);
            Stamp(tag, 55, 40, "사업단", StampRed, true);
            Blit(p, tag, 20, 20);
            p.Line(75, 239, 75, 196, new Color32(210, 206, 190, 255));
            p.Line(76, 239, 76, 196, new Color32(170, 166, 150, 255));
            SaveDoc(p, "img_toe_tag");
        }

        private static void EcgSync()
        {
            var p = new PixelCanvas(320, 170, 3218);
            p.Fill(new Color32(236, 214, 210, 255));
            EcgGrid(p, 0, 0, p.W, p.H);
            // 위: 07, 아래: 12. 4분 표시 뒤로는 박동이 겹친다.
            Trace(p, 0, 130, 122, 1f, 0, 36);
            Trace(p, 130, 316, 122, 1f, 0, 40);
            Trace(p, 0, 130, 46, 1f, 17, 44);
            Trace(p, 130, 316, 46, 1f, 0, 40);
            for (int y = 10; y < 160; y += 4) p.Rect(130, y, 1, 2, StampRed);
            p.Text(134, 156, "4 MIN", StampRed);
            HangulText.Draw(p, 6, 150, "07", Ink);
            HangulText.Draw(p, 6, 70, "12", Ink);
            HangulText.Draw(p, 190, 6, "동조 — 재현됨", Marker, 0.9f, 1, 1);
            SaveDoc(p, "img_ecg_sync");
        }

        private static void Graph()
        {
            PixelCanvas p = Blank(260, 190, new Color32(222, 222, 212, 255), 3219, 0.02f);
            for (int y = 0; y < p.H; y += 8) for (int x = 0; x < p.W; x++) p.Blend(x, y, new Color32(150, 190, 170, 255), 0.22f);
            for (int x = 0; x < p.W; x += 8) for (int y = 0; y < p.H; y++) p.Blend(x, y, new Color32(150, 190, 170, 255), 0.22f);
            p.Line(30, 24, 30, 176, Ink);
            p.Line(30, 24, 246, 24, Ink);
            HangulText.Draw(p, 160, 8, "혈류 집중 (%)", Pencil, 0.9f);
            HangulText.Draw(p, 34, 170, "출력 (배)", Pencil, 0.9f);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                int x = 40 + i * 24;
                int y12 = 30 + Mathf.RoundToInt(t * t * 120f + p.Rand(-3, 4));
                int y07 = 30 + Mathf.RoundToInt(t * t * 130f + p.Rand(-3, 4));
                p.Disc(x, y12, 2.5f, new Color32(50, 70, 150, 255));
                p.Rect(x - 2, y07 - 2, 5, 5, StampRed);
            }
            HangulText.Draw(p, 200, 150, "● 12", new Color32(50, 70, 150, 255), 1f);
            HangulText.Draw(p, 200, 136, "■ 07", StampRed, 1f);
            HangulText.Draw(p, 60, 120, "같이 움직인다?", Marker, 1f, 1, 1);
            SaveDoc(p, "img_graph");
        }

        #endregion

        #region 사진

        private static void PatientPhoto(string name, string number, bool bandaged, int seed)
        {
            var p = new PixelCanvas(150, 120, seed);
            p.Fill(new Color32(120, 124, 120, 255));
            p.Rect(0, 0, 150, 40, new Color32(170, 170, 160, 255));
            p.Rect(0, 38, 150, 6, new Color32(90, 92, 90, 255));
            for (int x = 0; x < 150; x += 30) p.Rect(x, 44, 2, 76, new Color32(100, 104, 100, 255));
            // 환자복 줄무늬, 얼굴은 눈가를 가린다 (07은 붕대, 12는 검은 띠)
            int head = Figure(p, 75, 6, 4, new Color32(150, 160, 170, 255), new Color32(190, 170, 150, 255), new Color32(40, 36, 34, 255));
            for (int y = 8; y < 40; y += 5) p.RectBlend(62, y, 26, 1, new Color32(90, 100, 120, 255), 0.6f);
            if (bandaged)
            {
                p.Rect(63, head - 1, 24, 6, new Color32(240, 236, 226, 255));
                p.Rect(63, head - 2, 24, 1, new Color32(200, 196, 186, 255));
                p.Stain(70, head + 1, 2, new Color32(140, 60, 50, 255), 0.4f);
            }
            else p.Rect(61, head - 1, 28, 7, new Color32(14, 14, 16, 255));
            p.Rect(58, 22, 34, 18, new Color32(230, 230, 222, 255));
            p.Frame(58, 22, 34, 18, new Color32(90, 90, 86, 255));
            HangulText.Centered(p, 75, 26, number, Ink, 1f, 1);
            Develop(p, new Color32(34, 30, 28, 255), new Color32(220, 212, 190, 255), bandaged ? 4 : 5, bandaged ? 1.3f : 0.9f);
            SaveDoc(Polaroid(p, bandaged ? "07 — 9/21 시술 후" : "12 — 9/25 보행 시험", seed), name);
        }

        private static void CrewPhoto()
        {
            var p = new PixelCanvas(220, 130, 3230);
            p.Fill(new Color32(90, 96, 90, 255));
            for (int x = 6; x < 220; x += 26) p.Rect(x, 40, 8, 90, new Color32(70, 74, 70, 255));
            p.Rect(0, 100, 220, 6, new Color32(60, 64, 60, 255));
            p.Rect(0, 0, 220, 30, new Color32(110, 110, 100, 255));
            int[] xs = { 40, 75, 110, 145, 180 };
            for (int i = 0; i < xs.Length; i++)
                Figure(p, xs[i], 18, 3, i == 2 ? new Color32(80, 100, 140, 255) : new Color32(120, 120, 100, 255),
                    new Color32(190, 170, 150, 255), new Color32(36, 34, 32, 255));
            Develop(p, new Color32(40, 34, 28, 255), new Color32(226, 210, 176, 255), 5, 0.8f);
            p.Ring(110, 92, 14, new Color32(30, 50, 140, 255), 0.9f);
            SaveDoc(Polaroid(p, "시설과 · 98 가을", 3230), "img_crew_photo");
        }

        private static void FamilyPhoto()
        {
            var p = new PixelCanvas(200, 140, 3240);
            // 돌잔치: 병풍 앞, 돌상 뒤에 엄마와 한복 입은 아이
            p.Fill(new Color32(196, 184, 160, 255));
            for (int x = 0; x < 200; x += 25)
            {
                p.Rect(x, 52, 24, 88, new Color32(210, 196, 166, 255));
                p.Rect(x + 24, 52, 1, 88, new Color32(140, 120, 90, 255));
                p.Line(x + 4, 120, x + 18, 96, new Color32(110, 130, 100, 255), 0.6f);
                p.Disc(x + 12, 112, 3, new Color32(190, 90, 90, 255));
            }
            int mother = Figure(p, 72, 40, 4, new Color32(176, 190, 210, 255), new Color32(214, 186, 164, 255), new Color32(30, 26, 24, 255), true);
            int child = Figure(p, 122, 40, 3, new Color32(214, 64, 70, 255), new Color32(222, 194, 170, 255), new Color32(30, 26, 24, 255));
            // 색동 소매
            Color32[] stripes = { new(214, 64, 70, 255), new(240, 200, 80, 255), new(80, 150, 90, 255), new(70, 110, 190, 255), new(230, 130, 160, 255) };
            for (int i = 0; i < 10; i++) { p.Rect(108, 42 + i * 2, 6, 2, stripes[i % 5]); p.Rect(130, 42 + i * 2, 6, 2, stripes[i % 5]); }
            p.Rect(116, child + 8, 12, 4, new Color32(30, 30, 40, 255));
            p.Disc(72 - 4, mother - 1, 1, new Color32(60, 40, 40, 255));
            p.Disc(72 + 4, mother - 1, 1, new Color32(60, 40, 40, 255));
            p.Disc(118, child - 1, 1, new Color32(60, 40, 40, 255));
            p.Disc(126, child - 1, 1, new Color32(60, 40, 40, 255));
            // 돌상과 떡, 과일
            p.Rect(10, 0, 180, 40, new Color32(130, 70, 50, 255));
            p.Rect(10, 38, 180, 3, new Color32(160, 96, 66, 255));
            for (int i = 0; i < 7; i++)
            {
                int x = 26 + i * 24;
                for (int k = 0; k < 4; k++) p.Rect(x - 7 + k, 41 + k * 3, 14 - k * 2, 3, i % 2 == 0 ? new Color32(236, 230, 214, 255) : new Color32(210, 70, 70, 255));
            }
            p.Rect(150, 96, 30, 26, new Color32(220, 214, 200, 255));
            HangulText.Draw(p, 158, 104, "축", StampRed);
            for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                Color32 c = p.Get(x, y);
                p.Set(x, y, new Color32((byte)Mathf.Min(255, c.r * 1.05f), (byte)(c.g * 0.93f), (byte)(c.b * 0.8f), 255));
            }
            p.Noise(0.06f);
            p.Mottle(0.08f, 20);
            for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                float dx = (x - 100f) / 100f, dy = (y - 70f) / 70f;
                p.Scale(x, y, 1f - 0.35f * (dx * dx + dy * dy));
            }
            SaveDoc(Polaroid(p, "", 3240), "img_family_front");
        }

        private static void FamilyBack()
        {
            PixelCanvas p = Blank(216, 180, new Color32(228, 226, 220, 255), 3241, 0.015f);
            for (int x = 10; x < p.W; x += 22) HangulText.Draw(p, x, 8, "KODAK", new Color32(196, 196, 192, 255), 0.6f);
            HangulText.Draw(p, 22, 130, "윤서 첫 생일", new Color32(40, 50, 120, 255), 1f, 2, 1);
            HangulText.Draw(p, 40, 100, "6월 11일", new Color32(40, 50, 120, 255), 1f, 2, 1);
            HangulText.Draw(p, 30, 60, "엄마가 꼭 데리러 갈게", new Color32(40, 50, 120, 255), 0.95f, 1, 1);
            SaveDoc(p, "img_family_back");
        }

        #endregion

        #region 그림·편지

        private static void ChildDrawing()
        {
            PixelCanvas p = Blank(260, 190, new Color32(236, 232, 220, 255), 3250, 0.02f);
            Color32 crayonBlack = new(50, 50, 60, 255), crayonRed = new(200, 50, 50, 255), crayonBlue = new(60, 90, 190, 255);
            void Crayon(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int k = 0; k < 3; k++) p.Line(x0 + p.Rand(-1, 2), y0 + p.Rand(-1, 2), x1 + p.Rand(-1, 2), y1 + p.Rand(-1, 2), c, 0.55f);
            }
            void Stick(int cx, int baseY, Color32 c, bool band)
            {
                p.Ring(cx, baseY + 60, 10, c, 0.8f);
                Crayon(cx, baseY + 50, cx, baseY + 22, c);
                Crayon(cx, baseY + 22, cx - 10, baseY, c);
                Crayon(cx, baseY + 22, cx + 10, baseY, c);
                Crayon(cx - 16, baseY + 40, cx + 16, baseY + 40, c);
                if (band) Crayon(cx - 11, baseY + 62, cx + 11, baseY + 62, new Color32(230, 230, 230, 255));
                if (band) for (int i = 0; i < 4; i++) Crayon(cx - 10, baseY + 61 + i % 2, cx + 10, baseY + 61 + i % 2, new Color32(120, 120, 120, 255));
            }
            Stick(60, 40, crayonBlue, false);
            Stick(120, 40, crayonBlack, true);
            Crayon(76, 80, 104, 80, crayonRed);
            // 가슴에서 벽의 상자로
            p.Frame(190, 120, 46, 40, crayonBlack);
            p.Frame(191, 121, 44, 38, crayonBlack);
            Crayon(60, 84, 192, 140, crayonRed);
            Crayon(120, 84, 192, 130, crayonRed);
            Crayon(204, 148, 222, 132, crayonBlack);
            Crayon(204, 132, 222, 148, crayonBlack);
            for (int i = 0; i < 5; i++) p.Disc(30 + i * 50, 176, 3, new Color32(220, 200, 60, 255));
            HangulText.Draw(p, 40, 14, "12 랑 나", crayonBlue, 0.9f, 2, 1);
            HangulText.Draw(p, 182, 98, "줄 싫어", crayonRed, 0.9f, 1, 1);
            SaveDoc(p, "img_drawing");
        }

        private static void Envelope()
        {
            PixelCanvas p = Blank(260, 160, new Color32(222, 214, 190, 255), 3251, 0.03f);
            p.Frame(210, 112, 36, 38, new Color32(170, 120, 110, 255));
            HangulText.Draw(p, 212, 126, "우표", new Color32(170, 120, 110, 255), 0.6f);
            HangulText.Draw(p, 70, 78, "경남 ○○군 ○○읍", Pencil, 0.95f, 1, 1);
            HangulText.Draw(p, 70, 60, "정숙자 님께", Pencil, 0.95f, 2, 1);
            HangulText.Draw(p, 14, 136, "국립해안의료원 서관  정은비", Pencil, 0.8f, 1, 1);
            for (int i = 0; i < 6; i++) p.Rect(14 + i * 14, 20, 10, 12, new Color32(200, 120, 110, 255));
            Age(p, 3, false, false, false);
            SaveDoc(p, "img_envelope");
        }

        private static void Timetable()
        {
            PixelCanvas p = Blank(280, 180, PaperCool, 3252, 0.02f);
            string[] days = { "월", "화", "수", "목", "금", "토", "일" };
            for (int d = 0; d < 7; d++)
            {
                HangulText.Centered(p, 52 + d * 32, 160, days[d], Ink);
                for (int y = 14; y < 156; y++) p.Blend(36 + d * 32, y, PrintGray, 0.6f);
            }
            string[] times = { "00:00", "02:00", "04:00", "06:00" };
            for (int t = 0; t < 4; t++)
            {
                p.Text(4, 132 - t * 34, times[t], Ink);
                for (int x = 36; x < 260; x++) p.Blend(x, 146 - t * 34, PrintGray, 0.6f);
            }
            foreach (int d in new[] { 1, 3 })
            {
                p.RectBlend(37 + d * 32, 79, 31, 33, new Color32(200, 70, 60, 255), 0.55f);
                HangulText.Centered(p, 52 + d * 32, 96, "세션", Ink);
                HangulText.Centered(p, 52 + d * 32, 82, "07·12", Ink, 0.9f);
            }
            HangulText.Draw(p, 40, 4, "세션 중 서관 출입 금지", StampRed, 0.9f);
            SaveDoc(p, "img_timetable");
        }

        #endregion

        #region 도면

        // 실제 맵을 그대로 축소한 안내도. 1층과 지하를 나란히.
        private static void FloorPlan()
        {
            int[,] grid = LayoutGrid();
            const int cell = 4;
            int groundW = 60 * cell, basementW = 18 * cell;
            PixelCanvas p = Blank(groundW + basementW + 40, MapH * cell + 50, PaperCool, 3260, 0.015f);
            Color32 wall = new(60, 70, 80, 255), floor = new(232, 232, 226, 255);
            void Plot(int gx, int gy, int ox, int oy)
            {
                int v = grid[gx, gy];
                if (v == Void) return;
                Color32 c = v >= WallBase ? wall : floor;
                p.Rect(ox + gx * cell, oy + gy * cell, cell, cell, c);
            }
            for (int x = 0; x < 60; x++)
            for (int y = 0; y < MapH; y++) Plot(x, y, 10, 10);
            for (int x = 63; x < 81; x++)
            for (int y = 0; y < 20; y++) Plot(x, y, 10 + groundW + 20 - 63 * cell, 10);
            foreach (DoorSpec door in Doors)
            {
                int ox = door.Cell.x >= 60 ? 10 + groundW + 20 - 63 * cell : 10;
                p.Rect(ox + door.Cell.x * cell + 1, 10 + door.Cell.y * cell + 1, cell - 2, cell - 2, new Color32(170, 140, 90, 255));
            }
            void Label(string text, float gx, float gy, bool basement = false)
            {
                int ox = basement ? 10 + groundW + 20 - 63 * cell : 10;
                HangulText.Centered(p, ox + (int)(gx * cell), 10 + (int)(gy * cell) - 4, text, new Color32(40, 60, 110, 255), 0.95f);
            }
            Label("응급실", 13, 9);
            Label("중앙 홀", 28, 17);
            Label("방재실", 28, 6);
            Label("외래", 41, 3.5f);
            Label("서관", 15, 23.5f);
            Label("관제동", 24, 44.5f);
            Label("연구동", 46, 44.5f);
            Label("기계실", 47, 22);
            Label("영안실", 68, 18.5f, true);
            HangulText.Draw(p, 10, p.H - 18, "1층", Ink, 1f, 1);
            HangulText.Draw(p, 10 + groundW + 20, p.H - 18, "지하 1층", Ink, 1f, 1);
            p.Disc(10 + 28 * cell + 2, 10 + 9 * cell + 2, 3, StampRed);
            HangulText.Draw(p, 10 + 30 * cell, 10 + 7 * cell, "현위치", StampRed, 0.9f);
            SaveDoc(p, "img_floorplan");
        }

        private static void GeneratorSteps()
        {
            PixelCanvas p = Blank(300, 120, White, 3261, 0.015f);
            string[] steps = { "① 경유 붓기", "② 시동", "③ 바늘 확인" };
            for (int i = 0; i < 3; i++)
            {
                int x0 = 10 + i * 96;
                p.Frame(x0, 22, 88, 88, new Color32(196, 60, 46, 255));
                HangulText.Draw(p, x0 + 4, 8, steps[i], Ink);
            }
            p.Rect(26, 40, 26, 34, new Color32(150, 40, 34, 255));
            p.Rect(48, 74, 10, 6, SteelD);
            for (int k = 0; k < 10; k++) p.Blend(60 + k, 70 - k * 2, new Color32(120, 100, 40, 255), 0.8f);
            p.Disc(154, 66, 18, new Color32(60, 70, 66, 255));
            p.Disc(154, 66, 12, new Color32(196, 60, 46, 255));
            p.Line(154, 30, 154, 44, Ink);
            p.Line(150, 36, 154, 30, Ink);
            p.Line(158, 36, 154, 30, Ink);
            p.Disc(250, 66, 22, new Color32(222, 214, 184, 255));
            p.Ring(250, 66, 22, Ink, 1f);
            p.Line(250, 66, 264, 78, StampRed);
            p.Text(234, 52, "E", Ink);
            p.Text(262, 52, "F", Ink);
            SaveDoc(p, "img_generator_steps");
        }

        private static void Box(PixelCanvas p, int x, int y, int w, int h, string text, Color32 line, Color32 fill)
        {
            p.Rect(x, y, w, h, fill);
            p.Frame(x, y, w, h, line);
            HangulText.Centered(p, x + w / 2, y + h / 2 - 4, text, line);
        }

        private static void Arrow(PixelCanvas p, int x0, int y0, int x1, int y1, Color32 c)
        {
            p.Line(x0, y0, x1, y1, c);
            Vector2 d = new Vector2(x1 - x0, y1 - y0).normalized;
            Vector2 n = new(-d.y, d.x);
            p.Line(x1, y1, Mathf.RoundToInt(x1 - d.x * 5 + n.x * 3), Mathf.RoundToInt(y1 - d.y * 5 + n.y * 3), c);
            p.Line(x1, y1, Mathf.RoundToInt(x1 - d.x * 5 - n.x * 3), Mathf.RoundToInt(y1 - d.y * 5 - n.y * 3), c);
        }

        private static void OrgChart()
        {
            PixelCanvas p = Blank(280, 220, PaperCool, 3262, 0.015f);
            Color32 line = new(40, 50, 80, 255), fill = new(220, 224, 230, 255);
            Box(p, 80, 186, 120, 22, "특수의료사업단", line, fill);
            Box(p, 90, 140, 100, 22, "수신소", line, new Color32(230, 210, 200, 255));
            Box(p, 70, 92, 140, 22, "외부 동기 회선", line, fill);
            Box(p, 70, 50, 140, 22, "관제실 RC-1", line, fill);
            Box(p, 40, 8, 200, 22, "개체 01 ~ 14", line, new Color32(236, 220, 210, 255));
            Arrow(p, 140, 186, 140, 164, line);
            Arrow(p, 140, 140, 140, 116, line);
            Arrow(p, 140, 92, 140, 74, line);
            Arrow(p, 140, 50, 140, 32, line);
            HangulText.Draw(p, 200, 146, "혈류 배분권", StampRed, 0.9f, 1, 1);
            SaveDoc(p, "img_orgchart");
        }

        private static void LimiterDiagram()
        {
            PixelCanvas p = Blank(280, 200, new Color32(232, 222, 170, 255), 3263, 0.02f);
            Color32 line = Ink, fill = new(236, 230, 200, 255);
            for (int i = 0; i < 3; i++)
            {
                Box(p, 14, 150 - i * 40, 70, 24, "밸브 " + (i + 1), line, new Color32(230, 190, 180, 255));
                Arrow(p, 84, 162 - i * 40, 128, 112, line);
            }
            Box(p, 128, 96, 80, 36, "OL-2", line, fill);
            p.Rect(160, 86, 16, 8, SteelD);
            HangulText.Draw(p, 180, 84, "해제 키", StampRed, 0.9f);
            Arrow(p, 168, 96, 168, 54, line);
            Box(p, 110, 24, 120, 30, "연구동 격리 잠금", line, fill);
            HangulText.Draw(p, 180, 66, "연동", StampRed, 0.9f, 1, 1);
            HangulText.Draw(p, 14, 8, "밸브 세 개 먼저 — 순서 무관", StampRed, 0.9f, 1, 1);
            SaveDoc(p, "img_limiter_diagram");
        }

        // 배전실 계통도. 3번 번호표만 찢겨 있지만 선은 밖으로 나간다.
        private static void Wiring()
        {
            PixelCanvas p = Blank(320, 220, new Color32(40, 76, 130, 255), 3264, 0.03f);
            for (int x = 0; x < p.W; x += 10) for (int y = 0; y < p.H; y++) p.Blend(x, y, new Color32(120, 160, 210, 255), 0.15f);
            for (int y = 0; y < p.H; y += 10) for (int x = 0; x < p.W; x++) p.Blend(x, y, new Color32(120, 160, 210, 255), 0.15f);
            Color32 line = new(224, 236, 248, 255), fill = new(52, 90, 146, 255);
            string[] targets = { "본관 조명", "서관", "RC-1 → 외부 동기", "냉각 계통" };
            for (int i = 0; i < 4; i++)
            {
                int y = 176 - i * 44;
                Box(p, 16, y, 40, 26, (i + 1).ToString(), line, fill);
                p.Line(56, y + 13, 150, y + 13, line);
                Box(p, 150, y, 110, 26, targets[i], line, fill);
            }
            // 3번: 번호표가 찢겨 나갔다
            for (int k = 0; k < 160; k++) p.Blend(16 + p.Rand(0, 40), 88 + p.Rand(0, 26), new Color32(210, 214, 220, 255), 0.85f);
            Arrow(p, 260, 101, 306, 101, new Color32(250, 200, 120, 255));
            Arrow(p, 306, 101, 306, 206, new Color32(250, 200, 120, 255));
            HangulText.Draw(p, 262, 116, "밖으로", new Color32(250, 200, 120, 255), 0.95f);
            HangulText.Draw(p, 230, 196, "수신소", new Color32(250, 200, 120, 255), 0.95f);
            HangulText.Draw(p, 16, 4, "배전실 계통도 · 관제실 비치", line, 0.8f);
            SaveDoc(p, "img_wiring");
        }

        #endregion
    }
}
