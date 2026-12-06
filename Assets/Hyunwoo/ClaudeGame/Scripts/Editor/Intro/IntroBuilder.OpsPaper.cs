using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 게임 시작·엔딩의 임무 문서(OPS-08-001) 종이. 기록물 열람 화면에서 글 뒤에 깔린다 (OpsBriefing).
    // 겉면은 종이 사진 결(PhotoSurface Card) 위에 인쇄 잉크를 얹었다:
    //   위아래 가운데 비밀 등급, 기관 표장과 머리글(앞 글자는 검게 지웠다), 문서 번호 칸, 머리글 밑 두 줄,
    //   흐린 타자 글줄과 검게 지운 칸, 세 번 접은 자국, 왼쪽 위 스테이플, 바코드, 비스듬히 찍힌 붉은 도장.
    // 읽는 글은 열람 화면이 종이 위에 따로 띄우므로 종이의 글줄은 알아볼 수 없게 흐리다.
    // 크기는 다른 기록물 표지(Textures/Documents/cover_*.png)와 같은 180×250. 점 필터 그대로.
    public static partial class IntroBuilder
    {
        private const string OpsPaperDir = "Assets/JUN/Records/Paper/";
        private const int OpsW = 180, OpsH = 250;

        [MenuItem("Tools/Claude Game/임무 문서 종이 그리기 (시작·엔딩)")]
        internal static void OpsPapers()
        {
            OpsPaper("ops_order", "기 밀", "기밀", 9101);
            OpsPaper("ops_success", "1급 기밀", "완료", 9131);
            OpsPaper("ops_failure", "1급 기밀", "종결", 9161);
            PendingTextures.RemoveAll(t => t.path.StartsWith(OpsPaperDir));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string name in new[] { "ops_order", "ops_success", "ops_failure" })
                ImportOpsPaper(OpsPaperDir + name + ".png");
        }

        private static void OpsPaper(string name, string grade, string stamp, int seed)
        {
            Color32 ink = Rgb(36, 38, 42);
            Color32 black = Rgb(16, 15, 14);
            Color32 red = Rgb(146, 40, 36);

            PixelCanvas p = PhotoSurface(OpsW, OpsH, Mat.Card, Rgb(208, 204, 191), seed, 0.3f, 0.12f);
            AgeEdges(p);

            // 위아래 가운데 비밀 등급 (붉은 잉크)
            HangulText.Centered(p, OpsW / 2, 237, grade, red, 0.82f);
            HangulText.Centered(p, OpsW / 2, 4, grade, red, 0.82f);

            // 머리글: 기관 표장, 지운 기관 앞 이름, 기관 이름, 영문 이름, 문서 번호 칸
            OpsSeal(p, 22, 220, ink);
            p.RectBlend(39, 218, 20, 9, black, 0.92f);
            int nameX = 62;
            HangulText.Draw(p, nameX, 219, "특별임무국", ink, 0.9f);
            p.Text(39, 209, "SPECIAL OPS BUREAU", ink, 0.7f);
            int boxX = Mathf.Max(nameX + HangulText.Width("특별임무국") + 6, 126), boxW = OpsW - 6 - boxX;
            InkFrame(p, boxX, 207, boxW, 25, ink, 0.75f);
            p.Text(boxX + 3, 224, "DOC NO.", ink, 0.6f);
            p.Text(boxX + 3, 214, "OPS-08-001", ink, 0.85f);

            // 머리글 밑 두 줄
            p.RectBlend(10, 201, OpsW - 20, 2, ink, 0.82f);
            p.RectBlend(10, 198, OpsW - 20, 1, ink, 0.55f);

            // 본문 자리: 흐린 타자 글줄과 검게 지운 칸
            GhostType(p, 14, 189, OpsW - 14, 44, ink, black);

            // 아래: 가는 줄, 바코드, 문서 번호와 쪽
            p.RectBlend(10, 31, OpsW - 20, 1, ink, 0.45f);
            OpsBarcode(p, 14, 18, 40, 9, ink);
            const string folio = "OPS-08-001 1/1";
            p.Text(OpsW - 14 - p.TextWidth(folio), 20, folio, ink, 0.6f);

            // 비스듬히 찍힌 붉은 도장
            OpsStamp(p, 132, 62, stamp, red, -9f);

            // 세 번 접은 자국과 스테이플, 손때
            OpsCrease(p, 84);
            OpsCrease(p, 167);
            OpsStaple(p);
            p.Stain(OpsW - 18, 14, 9f, Rgb(120, 108, 86), 0.06f);
            GrimeUp(p, 0.06f, 0.18f);
            Soften(p, 0.18f);

            PhotoFinish.Raw.Add(name.ToLowerInvariant());
            p.Save(OpsPaperDir + name + ".png", false);
        }

        // 가장자리가 누렇게 바래고 조금 어둡다.
        private static void AgeEdges(PixelCanvas p)
        {
            Color32 tan = Rgb(186, 164, 124);
            for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(p.W - 1 - x, p.H - 1 - y));
                if (d >= 12) continue;
                float k = 1f - d / 12f;
                p.Blend(x, y, tan, 0.22f * k * (0.7f + 0.3f * p.Rand()));
                p.Scale(x, y, 1f - 0.1f * k * k);
            }
        }

        // 기관 표장: 두 겹 고리, 그 사이 글자 자리 점, 가운데 마름모와 가로대. 바랜 인쇄라 군데군데 흐리다.
        private static void OpsSeal(PixelCanvas p, int cx, int cy, Color32 ink)
        {
            p.Ring(cx, cy, 11f, ink, 0.85f);
            p.Ring(cx, cy, 8f, ink, 0.7f);
            for (int i = 0; i < 24; i++)
            {
                if (i % 6 == 5) continue;
                float a = i / 24f * Mathf.PI * 2f;
                p.Blend(Mathf.RoundToInt(cx + Mathf.Cos(a) * 9.6f), Mathf.RoundToInt(cy + Mathf.Sin(a) * 9.6f), ink, 0.5f);
            }
            p.Line(cx, cy + 5, cx + 5, cy, ink, 0.8f);
            p.Line(cx + 5, cy, cx, cy - 5, ink, 0.8f);
            p.Line(cx, cy - 5, cx - 5, cy, ink, 0.8f);
            p.Line(cx - 5, cy, cx, cy + 5, ink, 0.8f);
            p.RectBlend(cx - 2, cy - 1, 5, 3, ink, 0.85f);
        }

        private static void InkFrame(PixelCanvas p, int x, int y, int w, int h, Color32 ink, float alpha)
        {
            p.Line(x, y, x + w - 1, y, ink, alpha);
            p.Line(x, y + h - 1, x + w - 1, y + h - 1, ink, alpha);
            p.Line(x, y, x, y + h - 1, ink, alpha);
            p.Line(x + w - 1, y, x + w - 1, y + h - 1, ink, alpha);
        }

        // 알아볼 수 없을 만큼 흐린 타자 글줄. 7px마다 한 줄, 가끔 문단이 끊기고, 몇 군데는 검게 지웠다.
        private static void GhostType(PixelCanvas p, int left, int top, int right, int bottom, Color32 ink, Color32 black)
        {
            int redactions = 0;
            for (int y = top; y >= bottom; y -= 7)
            {
                if (p.Rand() < 0.12f) continue;
                int end = p.Rand() < 0.2f ? left + p.Rand(30, right - left - 20) : right - p.Rand(0, 8);
                int x = left + (p.Rand() < 0.15f ? 8 : 0);
                while (x < end)
                {
                    int word = p.Rand(5, 17);
                    if (redactions < 4 && p.Rand() < 0.035f)
                    {
                        int bar = Mathf.Min(p.Rand(14, 32), end - x);
                        p.RectBlend(x, y - 1, bar, 4, black, 0.88f);
                        redactions++;
                        x += bar + 3;
                        continue;
                    }
                    for (int i = 0; i < word && x + i < end; i++)
                    {
                        if (i % 3 == 2) continue;
                        float a = 0.1f + 0.14f * p.Rand();
                        p.Blend(x + i, y, ink, a);
                        p.Blend(x + i, y + 1, ink, a * (0.5f + 0.5f * p.Rand()));
                    }
                    x += word + 3;
                }
            }
        }

        private static void OpsBarcode(PixelCanvas p, int x, int y, int w, int h, Color32 ink)
        {
            for (int i = 0; i < w;)
            {
                int bar = p.Rand(1, 3);
                p.RectBlend(x + i, y, Mathf.Min(bar, w - i), h, ink, 0.82f);
                i += bar + p.Rand(1, 3);
            }
        }

        // 도장: 두 겹 테두리 안에 큰 글자. 비스듬히 찍혔고 잉크가 고르지 않다.
        private static void OpsStamp(PixelCanvas p, int cx, int cy, string word, Color32 red, float degrees)
        {
            int tw = HangulText.Width(word) * 2, sw = tw + 14, sh = 32;
            var mask = new PixelCanvas(sw, sh, 3);
            mask.Fill(Rgb(255, 255, 255));
            mask.Frame(0, 0, sw, sh, Rgb(0, 0, 0));
            mask.Frame(1, 1, sw - 2, sh - 2, Rgb(0, 0, 0));
            mask.Frame(3, 3, sw - 6, sh - 6, Rgb(0, 0, 0));
            HangulText.Draw(mask, 7, 8, word, Rgb(0, 0, 0), 1f, 2);

            float rad = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            int reach = Mathf.CeilToInt(Mathf.Sqrt(sw * sw + sh * sh) * 0.5f) + 1;
            for (int y = cy - reach; y <= cy + reach; y++)
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                // 종이 칸을 도장 칸으로 되돌려 본다
                float dx = x - cx, dy = y - cy;
                int sx = Mathf.RoundToInt(dx * cos + dy * sin + sw * 0.5f);
                int sy = Mathf.RoundToInt(-dx * sin + dy * cos + sh * 0.5f);
                if (!mask.Inside(sx, sy) || mask.Get(sx, sy).r > 128) continue;
                // 도장 오른쪽이 덜 눌렸다
                float press = Mathf.Lerp(0.85f, 0.45f, sx / (float)sw);
                if (p.Rand() < 0.16f) continue;
                p.Blend(x, y, red, press * (0.65f + 0.35f * p.Rand()));
            }
        }

        // 접힌 자국: 위는 조금 어둡고 아래는 조금 밝은 한 줄
        private static void OpsCrease(PixelCanvas p, int y)
        {
            for (int x = 0; x < p.W; x++)
            {
                p.Scale(x, y, 0.9f + 0.03f * p.Rand());
                p.Scale(x, y - 1, 1.05f);
            }
        }

        // 왼쪽 위 모서리를 비스듬히 지나는 스테이플과 그 그늘
        private static void OpsStaple(PixelCanvas p)
        {
            p.Line(7, 233, 14, 240, Rgb(70, 68, 64), 0.4f);
            p.Line(6, 234, 13, 241, Rgb(156, 156, 152), 0.95f);
            p.Line(7, 234, 13, 240, Rgb(196, 196, 190), 0.6f);
            p.Blend(6, 234, Rgb(60, 58, 54), 0.8f);
            p.Blend(13, 241, Rgb(60, 58, 54), 0.8f);
        }

        private static void ImportOpsPaper(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
