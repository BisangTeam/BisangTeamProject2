using System;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 기록물 표지(종이). 열람 화면에서 본문 뒤에 어둡게 깔리므로 종이의 결, 머리글, 도장, 얼룩으로 종류를 알아보게 한다.
    public static partial class Claude2Builder
    {
        private const string DocDir = TexRoot + "Documents/";

        private static readonly Color32 PaperWarm = new(220, 212, 190, 255);
        private static readonly Color32 PaperCool = new(212, 214, 206, 255);
        private static readonly Color32 PaperYellow = new(226, 204, 96, 255);
        private static readonly Color32 PaperPink = new(222, 178, 176, 255);
        private static readonly Color32 PaperGreen = new(196, 214, 188, 255);
        private static readonly Color32 PaperBlueNote = new(170, 196, 214, 255);
        private static readonly Color32 Manila = new(206, 176, 118, 255);
        private static readonly Color32 Kraft = new(170, 136, 92, 255);
        private static readonly Color32 PrintGray = new(110, 108, 100, 255);
        private static readonly Color32 RuleBlue = new(126, 150, 184, 255);
        private static readonly Color32 RuleRed = new(196, 110, 104, 255);
        private static readonly Color32 StampRed = new(176, 40, 44, 255);
        private static readonly Color32 Pencil = new(84, 84, 90, 255);

        private static void BuildDocuments()
        {
            Covers();
            Pictures();
        }

        private static void SaveDoc(PixelCanvas p, string name) => p.Save(DocDir + name + ".png", false);

        // 문서 이미지는 Sprite로 들여온다. 점 필터, 압축 없음, 읽기 가능 (종이 모양 클릭 판정에 쓴다).
        private static void ImportSprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var (path, _) in PendingTextures)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                importer.SetTextureSettings(settings);
                importer.isReadable = true;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.spritePixelsPerUnit = 100f;
                importer.SaveAndReimport();
            }
            PendingTextures.Clear();
        }

        #region 종이 도구

        private static PixelCanvas Blank(int w, int h, Color32 tone, int seed, float grain = 0.035f)
        {
            var p = new PixelCanvas(w, h, seed);
            p.Fill(tone);
            p.Mottle(0.07f, 22);
            p.Mottle(0.03f, 6);
            p.Noise(grain);
            // 가장자리가 손때로 어둡다
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                if (edge < 6) p.Scale(x, y, 0.86f + edge * 0.023f);
            }
            return p;
        }

        // 접힌 자국, 커피 고리, 얼룩
        private static void Age(PixelCanvas p, int stains, bool foldH, bool foldV, bool coffee)
        {
            if (foldH)
                for (int x = 0; x < p.W; x++) { p.Scale(x, p.H / 2, 0.86f); p.Scale(x, p.H / 2 + 1, 1.08f); }
            if (foldV)
                for (int y = 0; y < p.H; y++) { p.Scale(p.W / 2, y, 0.88f); p.Scale(p.W / 2 + 1, y, 1.06f); }
            for (int i = 0; i < stains; i++)
                p.Stain(p.Rand(6, p.W - 6), p.Rand(6, p.H - 6), p.Rand(3, 12), new Color32(150, 120, 70, 255), 0.12f);
            for (int i = 0; i < stains * 4; i++)
                p.Blend(p.Rand(0, p.W), p.Rand(0, p.H), new Color32(140, 110, 70, 255), 0.25f);
            if (!coffee) return;
            float cx = p.Rand(20, p.W - 20), cy = p.Rand(20, p.H / 2);
            p.Ring(cx, cy, 14f, new Color32(120, 80, 40, 255), 0.45f);
            p.Ring(cx + 1, cy - 1, 13f, new Color32(120, 80, 40, 255), 0.25f);
        }

        // 찢긴 가장자리를 투명하게 깎는다
        private static void Tear(PixelCanvas p, bool top, bool bottom, bool left, bool right, int depth)
        {
            int[] Profile(int n)
            {
                var a = new int[n];
                int v = depth / 2;
                for (int i = 0; i < n; i++)
                {
                    v = Mathf.Clamp(v + p.Rand(-2, 3), 0, depth);
                    a[i] = v;
                }
                return a;
            }
            if (top) { int[] a = Profile(p.W); for (int x = 0; x < p.W; x++) p.Clear(x, p.H - a[x], 1, a[x]); }
            if (bottom) { int[] a = Profile(p.W); for (int x = 0; x < p.W; x++) p.Clear(x, 0, 1, a[x]); }
            if (left) { int[] a = Profile(p.H); for (int y = 0; y < p.H; y++) p.Clear(0, y, a[y], 1); }
            if (right) { int[] a = Profile(p.H); for (int y = 0; y < p.H; y++) p.Clear(p.W - a[y], y, a[y], 1); }
        }

        private static void Rules(PixelCanvas p, int top, int bottom, int step, Color32 c, float alpha = 0.55f, int left = 6, int right = 6)
        {
            for (int y = top; y >= bottom; y -= step)
                for (int x = left; x < p.W - right; x++) p.Blend(x, y, c, alpha);
        }

        // 인쇄된 글줄처럼 보이는 회색 토막
        private static void PrintLines(PixelCanvas p, int x, int top, int width, int rows, int step, Color32 c, float alpha = 0.5f)
        {
            for (int r = 0; r < rows; r++)
            {
                int y = top - r * step;
                int cx = x;
                int end = x + width - p.Rand(0, width / 3);
                while (cx < end)
                {
                    int word = p.Rand(3, 12);
                    for (int i = 0; i < word && cx + i < end; i++)
                    {
                        p.Blend(cx + i, y, c, alpha);
                        if (p.Rand() < 0.5f) p.Blend(cx + i, y + 1, c, alpha * 0.8f);
                    }
                    cx += word + 2;
                }
            }
        }

        // 잉크가 고르게 안 묻은 도장
        private static void Stamp(PixelCanvas p, int cx, int cy, string text, Color32 c, bool round, int w = 0)
        {
            int tw = HangulText.Width(text);
            int bw = Mathf.Max(w, tw + 8), bh = 17;
            if (round)
            {
                float r = Mathf.Max(bw, bh) * 0.5f + 2;
                p.Ring(cx, cy, r, c, 0.85f);
                p.Ring(cx, cy, r - 1.2f, c, 0.6f);
            }
            else
            {
                p.Frame(cx - bw / 2, cy - bh / 2, bw, bh, c);
                p.Frame(cx - bw / 2 + 1, cy - bh / 2 + 1, bw - 2, bh - 2, c);
            }
            HangulText.Draw(p, cx - tw / 2, cy - 4, text, c, 0.85f);
            for (int i = 0; i < bw * 3; i++)
            {
                int x = cx - bw / 2 + p.Rand(0, bw), y = cy - bh / 2 + p.Rand(0, bh);
                Color32 under = p.Get(Mathf.Clamp(x, 0, p.W - 1), Mathf.Clamp(y, 0, p.H - 1));
                if (under.r > 140 && under.g < 120) p.Blend(x, y, new Color32(220, 210, 190, 255), 0.7f);
            }
        }

        private static void Redact(PixelCanvas p, int x, int y, int w, int h)
        {
            p.Rect(x, y, w, h, new Color32(18, 18, 20, 255));
            for (int i = 0; i < w / 2; i++) p.Blend(x + p.Rand(0, w), y + (p.Rand() < 0.5f ? 0 : h - 1), new Color32(60, 60, 64, 255), 0.6f);
        }

        // 정부 문서 머리: 문양, 기관명, 바코드
        private static void GovHeader(PixelCanvas p, string org)
        {
            int top = p.H - 12;
            p.Ring(18, top - 6, 8f, new Color32(60, 70, 90, 255), 0.9f);
            p.Disc(18, top - 6, 3.5f, new Color32(60, 70, 90, 255));
            HangulText.Draw(p, 32, top - 10, org, new Color32(40, 44, 60, 255));
            p.Rect(8, top - 18, p.W - 16, 1, new Color32(60, 70, 90, 255));
            p.Rect(8, top - 20, p.W - 16, 1, new Color32(60, 70, 90, 255));
            for (int x = p.W - 40; x < p.W - 10; x++)
                if (p.Rand() < 0.55f) p.Rect(x, top - 13, 1, 9, Ink);
        }

        #endregion

        #region 표지

        private static void Covers()
        {
            // 정부 명령서 · 보고서
            foreach (var (name, seed, failed) in new[] { ("cover_order", 3001, false), ("cover_order_failed", 3002, true) })
            {
                PixelCanvas p = Blank(180, 252, PaperCool, seed, 0.025f);
                GovHeader(p, "특수의료사업단");
                PrintLines(p, 12, 200, 150, 4, 8, PrintGray, 0.35f);
                Redact(p, 60, 168, 70, 7);
                Rules(p, 150, 40, 12, PrintGray, 0.18f, 10, 10);
                Stamp(p, 140, 30, failed ? "실패" : "대외비", StampRed, false);
                if (failed) Stamp(p, 50, 60, "보류", StampRed, true);
                Age(p, 2, true, false, false);
                SaveDoc(p, name);
            }

            // 후송 인수증: 분홍 먹지 사본
            {
                PixelCanvas p = Blank(150, 250, PaperPink, 3010, 0.03f);
                for (int y = p.H - 6; y > 0; y -= 6) p.Blend(3, y, new Color32(120, 90, 90, 255), 0.6f);
                HangulText.Centered(p, 76, p.H - 22, "개체 후송 인수증", new Color32(70, 40, 50, 255));
                Rules(p, p.H - 34, 40, 14, new Color32(150, 100, 104, 255), 0.5f, 10, 8);
                PrintLines(p, 14, p.H - 46, 120, 9, 14, new Color32(70, 50, 120, 255), 0.4f);
                p.Text(100, 12, "2/3", new Color32(70, 40, 50, 255));
                Age(p, 3, true, false, false);
                SaveDoc(p, "cover_receipt");

                p = Blank(150, 250, PaperYellow, 3011, 0.03f);
                for (int y = p.H - 6; y > 0; y -= 6) p.Blend(3, y, new Color32(120, 100, 60, 255), 0.6f);
                HangulText.Centered(p, 76, p.H - 22, "유류 납품서", new Color32(70, 60, 30, 255));
                Rules(p, p.H - 34, 40, 14, new Color32(160, 130, 60, 255), 0.5f, 10, 8);
                PrintLines(p, 14, p.H - 46, 120, 8, 14, new Color32(40, 40, 120, 255), 0.4f);
                Age(p, 4, false, false, true);
                SaveDoc(p, "cover_receipt_yellow");
            }

            // 병원 서식: 줄 쳐진 간호 기록, 영상 판독지, 수술 기록, 응대 지침
            foreach (var (name, title, seed, accent) in new[]
                     {
                         ("cover_nurselog", "간호 기록지", 3020, RuleBlue), ("cover_xrayform", "영상 판독 기록", 3021, new Color32(90, 110, 140, 255)),
                         ("cover_surgery", "수술 기록", 3022, new Color32(80, 120, 110, 255)), ("cover_memo_form", "업무 지침", 3023, new Color32(120, 110, 90, 255))
                     })
            {
                PixelCanvas p = Blank(180, 252, PaperWarm, seed);
                p.Rect(8, p.H - 30, p.W - 16, 20, new Color32(accent.r, accent.g, accent.b, 255));
                p.RectBlend(8, p.H - 30, p.W - 16, 20, White, 0.55f);
                HangulText.Draw(p, 14, p.H - 25, title, Ink);
                HangulText.Draw(p, p.W - 72, p.H - 25, "국립해안의료원", new Color32(60, 60, 64, 255), 0.7f);
                Rules(p, p.H - 44, 20, 10, accent, 0.4f, 10, 10);
                for (int y = 20; y < p.H - 34; y++) p.Blend(40, y, RuleRed, 0.35f);
                Age(p, 3, seed % 2 == 0, false, seed == 3020);
                SaveDoc(p, name);
            }

            // 장부: 초록 괘선 (접수 대장, 약제부, 안치 대장, 당직 일지, 작업 일지)
            foreach (var (name, title, seed, tone) in new[]
                     {
                         ("cover_ledger", "접수 대장", 3030, PaperGreen), ("cover_pharm", "출고 대장", 3031, PaperGreen),
                         ("cover_morgue_ledger", "안치 대장", 3032, new Color32(204, 206, 196, 255)), ("cover_guardlog", "당직 일지", 3033, PaperGreen),
                         ("cover_worklog", "작업 일지", 3034, PaperWarm)
                     })
            {
                PixelCanvas p = Blank(200, 250, tone, seed);
                HangulText.Draw(p, 12, p.H - 20, title, new Color32(40, 70, 50, 255));
                Rules(p, p.H - 30, 14, 9, new Color32(90, 140, 100, 255), 0.45f, 8, 8);
                foreach (int x in new[] { 36, 70, 140 })
                    for (int y = 14; y < p.H - 26; y++) { p.Blend(x, y, new Color32(170, 80, 70, 255), 0.4f); }
                if (name == "cover_morgue_ledger") for (int i = 0; i < 6; i++) p.Drip(p.Rand(4, p.W - 4), p.H - p.Rand(2, 30), p.Rand(10, 40), new Color32(110, 100, 70, 255), 0.2f);
                if (name == "cover_guardlog") p.Stain(150, 60, 16, new Color32(110, 30, 30, 255), 0.18f);
                Age(p, 3, false, false, name == "cover_worklog");
                SaveDoc(p, name);
            }

            // 안내 팸플릿
            {
                PixelCanvas p = Blank(200, 250, PaperCool, 3040, 0.02f);
                p.Rect(0, p.H - 54, p.W, 54, new Color32(52, 104, 120, 255));
                p.Mottle(0.04f, 10);
                HangulText.Draw(p, 12, p.H - 24, "국립해안의료원", White, 1f, 1);
                HangulText.Draw(p, 12, p.H - 44, "본관 안내", White, 1f, 2);
                for (int i = 0; i < 5; i++) p.Rect(14 + i * 34, 60, 28, 90, new Color32(196, 206, 206, 255));
                p.Rect(14, 52, 168, 4, new Color32(52, 104, 120, 255));
                for (int x = 0; x < p.W; x += 50) for (int y = 0; y < p.H; y++) p.Scale(x, y, 0.92f);
                Age(p, 2, false, true, false);
                SaveDoc(p, "cover_brochure");
            }

            // 코팅된 운전 수칙 카드
            {
                PixelCanvas p = Blank(200, 150, White, 3041, 0.015f);
                p.Rect(0, p.H - 26, p.W, 26, new Color32(196, 60, 46, 255));
                HangulText.Draw(p, 10, p.H - 19, "비상 발전기 운전 수칙", White);
                PrintLines(p, 12, p.H - 40, 170, 9, 11, Ink, 0.3f);
                for (int x = 0; x < p.W; x++) p.Blend(x, p.H - 1 - (x / 9), new Color32(255, 255, 255, 255), 0.18f);
                p.Frame(0, 0, p.W, p.H, new Color32(170, 170, 166, 255));
                SaveDoc(p, "cover_card");
            }

            // 도트 프린터 연속 용지 (초록 띠 / 파란 띠)
            foreach (var (name, band, seed) in new[] { ("cover_dotmatrix", new Color32(186, 214, 186, 255), 3050), ("cover_dotmatrix_blue", new Color32(180, 198, 220, 255), 3051) })
            {
                PixelCanvas p = Blank(210, 260, new Color32(226, 226, 218, 255), seed, 0.02f);
                for (int y = 0; y < p.H; y += 24) p.RectBlend(16, y, p.W - 32, 12, band, 0.8f);
                for (int y = 4; y < p.H; y += 10) { p.Disc(7, y, 2.2f, new Color32(40, 40, 40, 0)); p.Clear(6, y - 1, 3, 3); p.Clear(p.W - 9, y - 1, 3, 3); }
                for (int x = 13; x < p.W - 13; x += 2) p.Set(x, p.H / 2, new Color32(170, 170, 160, 255));
                Age(p, 1, false, false, false);
                SaveDoc(p, name);
            }

            // 신문 지면
            {
                PixelCanvas p = Blank(220, 280, new Color32(206, 200, 178, 255), 3060, 0.05f);
                HangulText.Draw(p, 10, p.H - 26, "해안일보", Ink, 1f, 2);
                p.Rect(8, p.H - 32, p.W - 16, 2, Ink);
                for (int col = 0; col < 3; col++) PrintLines(p, 10 + col * 70, p.H - 60, 62, 22, 9, Ink, 0.4f);
                p.Rect(80, 120, 120, 70, new Color32(120, 118, 106, 255));
                p.Mottle(0.06f, 4);
                Age(p, 4, true, true, false);
                SaveDoc(p, "cover_news");
            }

            // 클립보드 진료 기록 (12 / 07)
            foreach (var (name, seed, patient) in new[] { ("cover_chart", 3070, "12"), ("cover_chart07", 3071, "07") })
            {
                var p = new PixelCanvas(190, 260, seed);
                p.Fill(new Color32(120, 92, 58, 255));
                p.Mottle(0.12f, 8);
                for (int y = 0; y < p.H; y += 3) for (int x = 0; x < p.W; x++) if (p.Rand() < 0.08f) p.Scale(x, y, 0.9f);
                PixelCanvas sheet = Blank(160, 220, PaperWarm, seed + 50);
                Rules(sheet, 180, 10, 10, RuleBlue, 0.4f);
                HangulText.Draw(sheet, 10, 196, "환자 " + patient, Ink, 1f, 2);
                Blit(p, sheet, 15, 10);
                p.Rect(65, 236, 60, 18, SteelL);
                p.Rect(70, 240, 50, 10, SteelD);
                p.Bevel(65, 236, 60, 18);
                if (patient == "07") p.Stain(150, 90, 10, new Color32(90, 20, 20, 255), 0.3f);
                SaveDoc(p, name);
            }

            // 테이프로 붙어 있던 도화지
            {
                PixelCanvas p = Blank(200, 160, new Color32(232, 228, 214, 255), 3080, 0.02f);
                foreach (var (x, y) in new[] { (4, p.H - 12), (p.W - 34, p.H - 12), (4, 2), (p.W - 34, 2) })
                    p.RectBlend(x, y, 30, 10, new Color32(220, 206, 150, 255), 0.6f);
                SaveDoc(p, "cover_tape");
            }

            // 포스트잇: 노랑 / 하늘 / 찢긴 것
            {
                PixelCanvas p = Blank(150, 150, PaperYellow, 3090, 0.02f);
                p.RectBlend(0, p.H - 16, p.W, 16, new Color32(200, 170, 70, 255), 0.4f);
                for (int i = 0; i < 18; i++) p.Clear(p.W - 18 + i, 0, 18 - i, 1 + i / 6);
                SaveDoc(p, "cover_sticky");

                p = Blank(150, 150, PaperBlueNote, 3091, 0.02f);
                p.RectBlend(0, p.H - 16, p.W, 16, new Color32(140, 170, 196, 255), 0.4f);
                SaveDoc(p, "cover_sticky_blue");

                p = Blank(150, 130, PaperYellow, 3092, 0.02f);
                Tear(p, false, true, false, true, 14);
                p.Line(20, 20, 120, 110, new Color32(170, 150, 70, 255), 0.4f);
                SaveDoc(p, "cover_torn_sticky");
            }

            // 줄 공책: 편지지, 찢긴 수첩, 실험 노트, 방안 수첩, 크림색 편지
            {
                PixelCanvas p = Blank(180, 250, new Color32(230, 226, 214, 255), 3100, 0.02f);
                Rules(p, 220, 12, 12, RuleBlue, 0.35f, 8, 8);
                for (int i = 0; i < 6; i++) p.Disc(14 + i * 30, 240, 4, new Color32(222, 160, 170, 255));
                Age(p, 2, true, true, false);
                SaveDoc(p, "cover_letter");

                p = Blank(160, 200, new Color32(226, 222, 206, 255), 3101, 0.03f);
                Rules(p, 180, 8, 11, RuleBlue, 0.35f, 4, 4);
                for (int y = 4; y < p.H; y += 16) { p.Clear(2, y, 4, 4); }
                Tear(p, true, false, true, false, 10);
                p.Stain(110, 40, 14, new Color32(100, 30, 30, 255), 0.22f);
                p.Stain(120, 30, 6, new Color32(90, 20, 20, 255), 0.3f);
                SaveDoc(p, "cover_torn");

                p = Blank(190, 250, new Color32(222, 222, 212, 255), 3102, 0.02f);
                for (int y = 0; y < p.H; y += 8) for (int x = 0; x < p.W; x++) p.Blend(x, y, new Color32(150, 190, 170, 255), 0.25f);
                for (int x = 0; x < p.W; x += 8) for (int y = 0; y < p.H; y++) p.Blend(x, y, new Color32(150, 190, 170, 255), 0.25f);
                p.Rect(0, p.H - 22, p.W, 22, new Color32(40, 60, 60, 255));
                HangulText.Draw(p, 10, p.H - 16, "연구 일지  No.3", White);
                Age(p, 2, false, false, true);
                SaveDoc(p, "cover_labnote");

                p = Blank(140, 190, new Color32(226, 224, 214, 255), 3103, 0.02f);
                for (int y = 0; y < p.H; y += 6) for (int x = 0; x < p.W; x++) p.Blend(x, y, new Color32(160, 170, 180, 255), 0.3f);
                for (int x = 0; x < p.W; x += 6) for (int y = 0; y < p.H; y++) p.Blend(x, y, new Color32(160, 170, 180, 255), 0.3f);
                for (int x = 6; x < p.W; x += 12) p.Disc(x, p.H - 4, 2.5f, new Color32(60, 60, 60, 255));
                Age(p, 4, false, false, false);
                SaveDoc(p, "cover_grid");

                p = Blank(180, 240, new Color32(232, 222, 196, 255), 3104, 0.02f);
                p.Mottle(0.05f, 30);
                Age(p, 1, true, false, false);
                p.Stain(90, 50, 9, new Color32(150, 150, 170, 255), 0.25f);
                SaveDoc(p, "cover_cream");
            }

            // 일정표: 칸이 나뉜 게시물
            {
                PixelCanvas p = Blank(220, 160, PaperCool, 3110, 0.02f);
                p.Rect(6, p.H - 24, p.W - 12, 16, new Color32(80, 80, 120, 255));
                HangulText.Draw(p, 12, p.H - 20, "11월 조종 세션", White);
                for (int c = 0; c <= 7; c++) for (int y = 10; y < p.H - 28; y++) p.Blend(10 + c * 28, y, PrintGray, 0.5f);
                for (int r = 0; r <= 6; r++) for (int x = 10; x < 206; x++) p.Blend(x, 10 + r * 19, PrintGray, 0.5f);
                foreach (int c in new[] { 1, 3 }) p.RectBlend(11 + c * 28, 87, 27, 18, new Color32(200, 80, 70, 255), 0.45f);
                for (int i = 0; i < 4; i++) p.Disc(p.Rand(10, 210), p.H - 4, 2f, new Color32(200, 40, 40, 255));
                SaveDoc(p, "cover_schedule");
            }

            // 분홍 전화 메모지 묶음
            {
                PixelCanvas p = Blank(170, 230, PaperPink, 3120, 0.03f);
                for (int s = 0; s < 4; s++)
                {
                    int y = p.H - 10 - s * 54;
                    p.Rect(6, y - 2, p.W - 12, 1, new Color32(150, 100, 104, 255));
                    HangulText.Draw(p, 10, y - 14, "전화 왔었음", new Color32(150, 60, 70, 255), 0.8f);
                }
                Age(p, 2, false, false, false);
                SaveDoc(p, "cover_phoneslip");
            }

            // 마닐라 인식표, 서류철, 사업 계획서, 기계 설명서
            {
                var p = new PixelCanvas(120, 200, 3130);
                p.Fill(Clear);
                PixelCanvas tag = Blank(110, 180, Manila, 3131, 0.03f);
                for (int i = 0; i < 18; i++) { tag.Clear(0, tag.H - 1 - i, 18 - i, 1); tag.Clear(tag.W - 18 + i, tag.H - 1 - i, 18 - i, 1); }
                tag.Disc(55, 160, 7, new Color32(180, 150, 96, 255));
                tag.Disc(55, 160, 4, new Color32(0, 0, 0, 0));
                tag.Clear(52, 157, 6, 6);
                Blit(p, tag, 5, 10);
                p.Line(60, 196, 60, 172, new Color32(200, 196, 180, 255));
                SaveDoc(p, "cover_tag");

                p = Blank(200, 250, Manila, 3132, 0.04f);
                p.Rect(0, p.H - 20, 80, 20, new Color32(190, 160, 104, 255));
                HangulText.Draw(p, 8, p.H - 15, "사후 조사", Ink, 0.8f);
                Stamp(p, 140, 200, "내부용", StampRed, false);
                Age(p, 3, false, false, true);
                SaveDoc(p, "cover_folder");

                p = Blank(190, 252, new Color32(64, 82, 120, 255), 3133, 0.03f);
                p.Ring(95, 170, 26f, new Color32(210, 190, 120, 255), 0.9f);
                p.Ring(95, 170, 20f, new Color32(210, 190, 120, 255), 0.7f);
                p.Disc(95, 170, 8, new Color32(210, 190, 120, 255));
                HangulText.Centered(p, 95, 120, "사업 계획서", new Color32(230, 214, 150, 255), 1f, 2);
                HangulText.Centered(p, 95, 96, "대외비 · 사본 3", new Color32(220, 200, 150, 255));
                Redact(p, 50, 70, 90, 8);
                SaveDoc(p, "cover_plan");

                p = Blank(190, 252, new Color32(210, 170, 60, 255), 3134, 0.03f);
                for (int x = 0; x < p.W; x++) for (int y = p.H - 30; y < p.H - 20; y++) p.Set(x, y, (x + y) / 6 % 2 == 0 ? Ink : new Color32(210, 170, 60, 255));
                HangulText.Centered(p, 95, 150, "OL-2", Ink, 1f, 2);
                HangulText.Centered(p, 95, 124, "출력 제한 장치", Ink);
                HangulText.Centered(p, 95, 106, "운용 지침 · 시설과", Ink, 0.8f);
                for (int i = 0; i < 10; i++) p.Drip(p.Rand(4, p.W - 4), p.Rand(20, 90), p.Rand(6, 20), new Color32(60, 50, 30, 255), 0.3f);
                SaveDoc(p, "cover_manual");
            }

            // 사진 뒷면 (인화지)
            {
                PixelCanvas p = Blank(200, 150, new Color32(228, 226, 220, 255), 3140, 0.015f);
                for (int x = 10; x < p.W; x += 22) HangulText.Draw(p, x, 8, "KODAK", new Color32(190, 190, 186, 255), 0.6f);
                Age(p, 1, false, false, false);
                SaveDoc(p, "cover_photo_back");
            }

            // 심전도 용지
            {
                PixelCanvas p = Blank(240, 150, new Color32(236, 214, 210, 255), 3150, 0.015f);
                EcgGrid(p, 0, 0, p.W, p.H);
                SaveDoc(p, "cover_ecg");
            }

            // 출력물 (운용 요약), 청사진, 감열지 팩스
            {
                PixelCanvas p = Blank(180, 252, new Color32(228, 228, 222, 255), 3160, 0.015f);
                p.Rect(10, p.H - 22, 60, 12, Ink);
                HangulText.Draw(p, 13, p.H - 20, "RC-1", White);
                PrintLines(p, 12, p.H - 40, 150, 4, 9, Ink, 0.3f);
                p.Text(p.W - 30, 8, "P.1", PrintGray);
                SaveDoc(p, "cover_spec");

                p = Blank(230, 170, new Color32(40, 76, 130, 255), 3161, 0.03f);
                for (int x = 0; x < p.W; x += 10) for (int y = 0; y < p.H; y++) p.Blend(x, y, new Color32(120, 160, 210, 255), 0.18f);
                for (int y = 0; y < p.H; y += 10) for (int x = 0; x < p.W; x++) p.Blend(x, y, new Color32(120, 160, 210, 255), 0.18f);
                p.Frame(6, 6, p.W - 12, p.H - 12, new Color32(200, 220, 240, 255));
                Age(p, 1, true, true, false);
                SaveDoc(p, "cover_blueprint");

                p = Blank(170, 260, new Color32(220, 220, 212, 255), 3162, 0.02f);
                for (int y = 0; y < p.H; y++) { float k = 1f - 0.08f * Mathf.Sin(Mathf.PI * y / p.H); for (int x = 0; x < p.W; x++) p.Scale(x, y, k); }
                p.Text(8, p.H - 12, "FAX 11/28 22:17  P.01", new Color32(90, 90, 90, 255));
                PrintLines(p, 10, p.H - 30, 150, 3, 9, new Color32(80, 80, 80, 255), 0.35f);
                for (int y = 30; y < p.H - 40; y += 3) if (p.Rand() < 0.15f) for (int x = 0; x < p.W; x++) p.Blend(x, y, new Color32(160, 160, 156, 255), 0.25f);
                SaveDoc(p, "cover_fax");
            }
        }

        private static void Blit(PixelCanvas target, PixelCanvas source, int ox, int oy)
        {
            for (int y = 0; y < source.H; y++)
            for (int x = 0; x < source.W; x++)
            {
                Color32 c = source.Get(x, y);
                if (c.a < 8) continue;
                target.Blend(ox + x, oy + y, c, c.a / 255f);
            }
        }

        private static void EcgGrid(PixelCanvas p, int x0, int y0, int w, int h)
        {
            for (int x = x0; x < x0 + w; x++)
            for (int y = y0; y < y0 + h; y++)
            {
                bool major = (x - x0) % 20 == 0 || (y - y0) % 20 == 0;
                bool minor = (x - x0) % 4 == 0 || (y - y0) % 4 == 0;
                if (major) p.Blend(x, y, new Color32(214, 110, 110, 255), 0.55f);
                else if (minor) p.Blend(x, y, new Color32(226, 160, 156, 255), 0.35f);
            }
        }

        #endregion
    }
}
