using System;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방을 채우는 소품 그림: 중앙 정원(바닥·하늘·유리·나무·풀), 책장 여러 종류, 화분, 병원·실험실 집기, 벽 포스터, 지하 핏자국.
    // 모두 코드로 그려 Intro/Textures에 저장한다. 색은 다른 그림처럼 채도를 낮췄다.
    public static partial class IntroBuilder
    {
        private static Color32 Rgb(int r, int g, int b, int a = 255) => new((byte)r, (byte)g, (byte)b, (byte)a);

        private static Color32 Tint(Color32 c, float k) =>
            new((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        private static void SetWrap(PixelCanvas p, int x, int y, Color32 c) => p.Set(((x % p.W) + p.W) % p.W, ((y % p.H) + p.H) % p.H, c);

        private static void BlendWrap(PixelCanvas p, int x, int y, Color32 c, float alpha) =>
            p.Blend(((x % p.W) + p.W) % p.W, ((y % p.H) + p.H) % p.H, c, alpha);

        // 이음매 없이 이어지는 얼룩 (바닥·하늘용)
        private static void StainWrap(PixelCanvas p, float cx, float cy, float radius, Color32 c, float alpha)
        {
            for (int y = (int)(cy - radius - 1); y <= cy + radius + 1; y++)
            for (int x = (int)(cx - radius - 1); x <= cx + radius + 1; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) / radius;
                float wobble = 0.75f + 0.3f * p.Rand();
                if (d < wobble) BlendWrap(p, x, y, c, alpha * (1f - d / wobble * 0.7f));
            }
        }

        private static Color32 Pick(PixelCanvas p, Color32[] palette) => palette[p.Rand(0, palette.Length)];

        private static void FurnishArt()
        {
            GardenArt();
            ShelfArt();
            PlantArt();
            EquipmentArt();
            PosterArt();
            BloodArt();
        }

        #region 중앙 정원

        // 타일보다 먼저 있어야 하는 정원 바닥과 밤하늘. 바로 가져온다.
        private static void GardenSurfaces()
        {
            // 웃자란 풀밭: 짙은 흙 위에 짧은 풀잎, 마른 잎, 자갈
            var p = new PixelCanvas(64, 64, 7101);
            p.Fill(Rgb(66, 76, 46));
            for (int i = 0; i < 9; i++) StainWrap(p, p.Rand(0, 64), p.Rand(0, 64), p.Rand(5, 11), Rgb(84, 72, 50), 0.5f);
            for (int i = 0; i < 12; i++) StainWrap(p, p.Rand(0, 64), p.Rand(0, 64), p.Rand(4, 10), Rgb(80, 104, 54), 0.45f);
            Color32[] blades = { Rgb(84, 112, 54), Rgb(98, 126, 60), Rgb(72, 94, 46), Rgb(124, 132, 76), Rgb(140, 136, 86), Rgb(110, 142, 68) };
            for (int i = 0; i < 520; i++)
            {
                int x = p.Rand(0, 64), y = p.Rand(0, 64), len = p.Rand(1, 4), lean = p.Rand(-1, 2);
                Color32 col = Pick(p, blades);
                for (int k = 0; k < len; k++) SetWrap(p, x + (k >= 2 ? lean : 0), y + k, Tint(col, 0.8f + 0.1f * k));
            }
            Color32[] leaves = { Rgb(104, 76, 40), Rgb(124, 98, 48), Rgb(86, 58, 34), Rgb(132, 110, 60) };
            for (int i = 0; i < 26; i++)
            {
                int x = p.Rand(0, 64), y = p.Rand(0, 64);
                Color32 col = Pick(p, leaves);
                SetWrap(p, x, y, col);
                SetWrap(p, x + 1, y, Tint(col, 0.85f));
                if (p.Rand() < 0.5f) SetWrap(p, x, y + 1, Tint(col, 1.1f));
            }
            for (int i = 0; i < 14; i++) SetWrap(p, p.Rand(0, 64), p.Rand(0, 64), Rgb(112, 110, 100));
            p.Noise(0.05f);
            Save(p, "floor_garden", true);

            // 밤하늘: 짙은 남색에 옅은 구름, 별은 몇 개만
            p = new PixelCanvas(64, 64, 7102);
            p.Fill(Rgb(28, 34, 50));
            for (int i = 0; i < 22; i++) StainWrap(p, p.Rand(0, 64), p.Rand(0, 64), p.Rand(6, 14), Rgb(52, 58, 78), 0.36f);
            for (int i = 0; i < 8; i++) StainWrap(p, p.Rand(0, 64), p.Rand(0, 64), p.Rand(3, 7), Rgb(70, 76, 94), 0.26f);
            for (int i = 0; i < 7; i++) SetWrap(p, p.Rand(0, 64), p.Rand(0, 64), Rgb(104, 108, 124));
            SetWrap(p, 41, 17, Rgb(170, 172, 180));
            Save(p, "sky_night", true);
            ImportPending();
        }

        private static void GardenArt()
        {
            // 유리 반사: 유리 한 칸을 통째로 반투명하게 칠하면 창 가까이에서 화면 절반을 섞어 그리느라 느려진다.
            // 그래서 유리는 비워 두고, 몇 칸에만 비스듬한 반사와 빗물 자국을 얹는다. 그림 대부분은 완전히 투명하다.
            var p = new PixelCanvas(20, 24, 7103);
            p.Fill(Clear);
            foreach (int start in new[] { 1, 8 })
            {
                int width = start == 8 ? 1 : 2;
                for (int y = 0; y < 24; y++)
                for (int k = 0; k < width; k++)
                {
                    int x = start + y / 2 + k;
                    if (x < 20) p.Set(x, y, Rgb(214, 230, 236, start == 8 ? 52 : 70));
                }
            }
            for (int i = 0; i < 3; i++)
            {
                int x = p.Rand(0, 20), top = p.Rand(8, 22), len = p.Rand(4, 9);
                for (int k = 0; k < len && top - k >= 0; k++) p.Set(x, top - k, Rgb(170, 186, 190, 50));
            }
            Save(p, "glass_glare");

            // 유리 사이 창살 (불투명한 가는 기둥)
            p = new PixelCanvas(4, 24, 7105);
            for (int y = 0; y < 24; y++)
            {
                p.Set(0, y, Rgb(150, 148, 138));
                p.Set(1, y, Rgb(186, 184, 172));
                p.Set(2, y, Rgb(186, 184, 172));
                p.Set(3, y, Rgb(170, 168, 158));
            }
            Save(p, "glass_post");

            // 창 아래 낮은 벽 (병동 벽 색, 위에 창턱)
            p = new PixelCanvas(64, 22, 7104);
            p.Fill(Rgb(196, 186, 160));
            p.Mottle(0.05f, 8);
            p.Rect(0, 0, 64, 6, Rgb(110, 124, 118));
            p.Rect(0, 6, 64, 1, Rgb(86, 98, 92));
            p.Rect(0, 19, 64, 3, Rgb(214, 210, 198));
            p.Rect(0, 18, 64, 1, Rgb(150, 146, 134));
            p.Scratches(5, 0.12f);
            p.Noise(0.03f);
            Save(p, "sill_ward");

            // 창틀 (흰 칠이 벗겨진 철)
            p = new PixelCanvas(8, 32, 7108);
            p.Fill(Rgb(186, 184, 172));
            p.Noise(0.05f);
            p.Set(3, 9, Rgb(120, 96, 70));
            p.Set(4, 21, Rgb(130, 104, 76));
            Save(p, "window_frame");

            // 화단 돌 테두리
            p = new PixelCanvas(64, 16, 7105);
            p.Fill(Rgb(112, 110, 102));
            for (int x = 0; x < 64; x += 16) p.Rect(x, 0, 1, 16, Rgb(70, 68, 62));
            p.Rect(0, 15, 64, 1, Rgb(150, 148, 138));
            p.Rect(0, 0, 64, 2, Rgb(60, 70, 44));
            p.Mottle(0.12f, 5);
            p.Noise(0.06f);
            Save(p, "planter_stone");

            p = new PixelCanvas(32, 32, 7106);
            p.Fill(Rgb(50, 44, 34));
            for (int i = 0; i < 120; i++) p.Set(p.Rand(0, 32), p.Rand(0, 32), Pick(p, new[] { Rgb(64, 82, 40), Rgb(76, 60, 40), Rgb(40, 34, 28) }));
            Save(p, "planter_soil");

            // 중정 안쪽 벽: 칠이 바랜 바깥벽. 아래쪽은 이끼와 물때, 밑동에서 담쟁이가 타고 오른다.
            p = new PixelCanvas(64, 64, 7109);
            p.Fill(Rgb(168, 162, 146));
            p.Mottle(0.08f, 9);
            p.Noise(0.05f);
            for (int y = 0; y < 64; y += 16) p.Rect(0, y, 64, 1, Rgb(140, 134, 120));
            for (int x = 0; x < 64; x += 3)
            {
                int len = 6 + p.Rand(0, 14);
                for (int y = 0; y < len; y++) p.Blend(x + p.Rand(0, 2), y, Rgb(70, 84, 52), 0.55f * (1f - y / (float)len));
            }
            p.RectBlend(0, 0, 64, 4, Rgb(58, 52, 42), 0.6f);
            for (int i = 0; i < 4; i++) p.Drip(p.Rand(2, 62), 63, p.Rand(16, 40), Rgb(108, 100, 84), 0.35f);
            foreach (int root in new[] { 9, 40 })
            {
                float x = root;
                for (int y = 0; y < 44 + root % 7; y++)
                {
                    x += (p.Rand() - 0.5f) * 1.6f;
                    p.Set((int)x, y, Rgb(62, 50, 38));
                    if (y % 3 != 0) continue;
                    float side = p.Rand() < 0.5f ? -1f : 1f;
                    p.Disc(x + side * (2 + p.Rand() * 2), y, 1.6f + p.Rand(), Pick(p, new[] { Rgb(48, 72, 36), Rgb(62, 90, 44), Rgb(40, 60, 32) }));
                }
            }
            p.Scratches(6, 0.1f);
            Save(p, "wall_court");

            // 침대 머리 벽의 의료 가스 레일: 산소(초록)·공기(노랑)·흡인(검정) 꼭지, 간호사 호출 단추, 작은 등.
            p = new PixelCanvas(64, 14, 7110);
            p.Fill(Rgb(206, 204, 196));
            p.Rect(0, 0, 64, 2, Rgb(150, 148, 140));
            p.Rect(0, 12, 64, 2, Rgb(226, 224, 218));
            (int x, Color32 c)[] outlets = { (8, Rgb(60, 150, 80)), (16, Rgb(214, 190, 60)), (24, Rgb(40, 42, 44)) };
            foreach (var (x, c) in outlets)
            {
                p.Rect(x - 3, 3, 6, 8, Rgb(176, 174, 166));
                p.Rect(x - 2, 4, 4, 6, c);
                p.Rect(x - 1, 6, 2, 2, Rgb(30, 30, 30));
            }
            p.Rect(36, 4, 8, 6, Rgb(170, 168, 160));
            p.Rect(38, 5, 4, 4, Rgb(190, 50, 46));
            p.Rect(50, 4, 10, 6, Rgb(230, 226, 200));
            p.Rect(51, 5, 8, 1, Rgb(250, 248, 230));
            p.Noise(0.03f);
            Save(p, "headwall");

            Tree();

            // 웃자란 풀 덤불 세 가지 (늘 플레이어를 보는 그림)
            Color32[] green = { Rgb(58, 82, 38), Rgb(70, 96, 44), Rgb(50, 70, 34), Rgb(84, 104, 50), Rgb(64, 90, 42) };
            Color32[] dry = { Rgb(112, 108, 66), Rgb(128, 118, 72), Rgb(96, 96, 58), Rgb(78, 92, 46), Rgb(140, 126, 80) };
            GrassClump("grass_tall_1", 7120, 56, 44, 46, green, false);
            GrassClump("grass_tall_2", 7121, 48, 48, 40, new[] { green[0], green[1], dry[2], dry[3], green[3] }, true);
            GrassClump("grass_tall_3", 7122, 52, 36, 42, dry, true);
            GrassClump("grass_low", 7123, 40, 18, 30, new[] { green[0], green[2], dry[3], green[4] }, false);

            // 작은 관목
            p = new PixelCanvas(56, 40, 7124);
            p.Fill(Clear);
            for (int i = 0; i < 26; i++)
            {
                float cx = 28 + (p.Rand() - 0.5f) * 40, cy = 12 + p.Rand() * 18, r = 4 + p.Rand() * 5;
                p.Disc(cx, cy, r + 1, Rgb(32, 46, 30));
                p.Disc(cx, cy, r, Rgb(54, 78, 42));
                p.Disc(cx - 1, cy + 1.5f, r * 0.6f, Rgb(72, 100, 52));
                if (cy > 20) p.Disc(cx - 1.5f, cy + 2.5f, r * 0.3f, Rgb(94, 124, 64));
            }
            for (int i = 0; i < 160; i++)
            {
                int x = p.Rand(0, 56), y = p.Rand(0, 40);
                if (p.Get(x, y).a > 0) p.Set(x, y, Tint(p.Get(x, y), 0.8f + p.Rand() * 0.5f));
            }
            Save(p, "bush");

            WildPlants();

            // 떨어진 잎 (바닥)
            p = new PixelCanvas(48, 48, 7125);
            p.Fill(Clear);
            Color32[] fall = { Rgb(110, 78, 40), Rgb(132, 104, 52), Rgb(90, 60, 34), Rgb(76, 84, 42), Rgb(140, 116, 64) };
            for (int i = 0; i < 46; i++)
            {
                float a = p.Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(p.Rand()) * 22f;
                int x = 24 + (int)(Mathf.Cos(a) * d), y = 24 + (int)(Mathf.Sin(a) * d);
                Color32 col = Pick(p, fall);
                p.Set(x, y, col);
                p.Set(x + 1, y, Tint(col, 0.85f));
                if (p.Rand() < 0.6f) p.Set(x, y + 1, Tint(col, 1.1f));
            }
            Save(p, "decal_leaves");

            // 디딤돌
            p = new PixelCanvas(40, 40, 7126);
            p.Fill(Clear);
            p.Disc(20, 20, 15, Rgb(70, 70, 64));
            p.Disc(19, 21, 14, Rgb(116, 114, 104));
            p.Mottle(0.14f, 5);
            for (int i = 0; i < 18; i++)
            {
                int x = p.Rand(6, 34), y = p.Rand(6, 34);
                if (p.Get(x, y).a > 0) p.Set(x, y, Rgb(64, 80, 44));
            }
            Save(p, "path_stone");

            // 정원등: 짙은 기둥 위 작은 갓 (불빛)
            p = new PixelCanvas(12, 46, 7127);
            p.Fill(Clear);
            p.Rect(5, 0, 3, 38, Rgb(40, 42, 40));
            p.Rect(4, 0, 5, 3, Rgb(30, 32, 30));
            p.Rect(2, 38, 9, 6, Rgb(34, 36, 34));
            p.Rect(3, 39, 7, 4, Rgb(236, 206, 140));
            p.Rect(4, 40, 5, 2, Rgb(255, 238, 190));
            p.Rect(1, 44, 11, 2, Rgb(30, 32, 30));
            Save(p, "garden_lamp");
        }

        // 가운데 큰 나무: 굵은 줄기, 가지 일곱, 잎 덩어리. 잎 틈으로 가지가 비친다.
        private static void Tree()
        {
            const int w = 120, h = 152;
            var p = new PixelCanvas(w, h, 7110);
            p.Fill(Clear);
            Color32 bark = Rgb(82, 68, 52), barkD = Rgb(52, 42, 34), barkL = Rgb(118, 102, 80);
            const int cx = 60, trunkTop = 82;
            for (int y = 0; y < trunkTop; y++)
            {
                float t = y / (float)trunkTop;
                float hw = Mathf.Lerp(10f, 4f, t) + (y < 7 ? (7 - y) * 1.4f : 0f) + Mathf.Sin(y * 0.21f) * 0.8f;
                for (int x = (int)(cx - hw); x <= cx + hw; x++)
                {
                    Color32 col = bark;
                    if (x < cx - hw + 2.5f) col = barkL;
                    else if (x > cx + hw - 3f) col = barkD;
                    else if ((x * 7 + y / 4) % 9 == 0 || (x * 13 + y / 6) % 17 == 0) col = barkD;
                    p.Set(x, y, col);
                }
            }
            // 줄기의 혹과 갈라진 틈
            p.Line(cx - 2, 18, cx + 1, 34, barkD);
            p.Line(cx + 3, 40, cx + 1, 58, barkD);
            p.Disc(cx - 5, 28, 2.2f, barkL);

            (int x, int y, float t)[] ends =
            {
                (14, 104, 4f), (106, 106, 4f), (32, 128, 3.2f), (88, 132, 3.2f), (60, 142, 3f), (4, 86, 2.6f), (116, 90, 2.6f), (46, 116, 2.4f), (76, 118, 2.4f)
            };
            int[] starts = { 56, 60, 68, 70, 76, 50, 62, 72, 74 };
            for (int i = 0; i < ends.Length; i++) Branch(p, cx, starts[i], ends[i].x, ends[i].y, ends[i].t, bark, barkD);

            // 잎 덩어리 자리: 가지 끝 둘레와 타원 안
            var clusters = new System.Collections.Generic.List<Vector3>();
            foreach (var e in ends)
                for (int k = 0; k < 6; k++)
                    clusters.Add(new Vector3(e.x + (p.Rand() - 0.5f) * 24f, e.y + (p.Rand() - 0.4f) * 16f, 8f + p.Rand() * 7f));
            // 오래 가지치기를 안 해 잎이 빽빽하다: 덩어리를 넉넉히, 타원도 크게
            for (int i = 0; i < 120; i++)
            {
                float a = p.Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(p.Rand());
                float x = 60 + Mathf.Cos(a) * d * 56f, y = 110 + Mathf.Sin(a) * d * 38f;
                if (y < 84 && Mathf.Abs(x - 60) < 16) continue;
                clusters.Add(new Vector3(x, y, 7f + p.Rand() * 7f));
            }
            foreach (Vector3 k in clusters) p.Disc(k.x, k.y, k.z + 1.6f, Rgb(30, 44, 28));
            foreach (Vector3 k in clusters) p.Disc(k.x, k.y, k.z, Rgb(50, 74, 40));
            foreach (Vector3 k in clusters) p.Disc(k.x - 1.5f, k.y + 1.5f, k.z * 0.7f, Rgb(66, 94, 48));
            foreach (Vector3 k in clusters)
                if (k.y > 100 || k.x < 52) p.Disc(k.x - 2.5f, k.y + 3f, k.z * 0.38f, Rgb(92, 120, 62));
            // 잎 결
            for (int i = 0; i < 900; i++)
            {
                int x = p.Rand(0, w), y = p.Rand(70, h);
                Color32 c = p.Get(x, y);
                if (c.a == 0 || c.r > 60 && c.g < c.r) continue;
                p.Set(x, y, Tint(c, p.Rand() < 0.5f ? 0.72f : 1.22f));
            }
            // 잎 사이 틈 몇 군데, 그 틈으로 가지가 보인다
            for (int i = 0; i < 4; i++)
            {
                int x = p.Rand(20, 100), y = p.Rand(92, 134);
                if (p.Get(x, y).a == 0) continue;
                p.Disc(x, y, 1.5f + p.Rand() * 2.5f, Clear);
            }
            for (int i = 0; i < ends.Length; i++) Branch(p, cx, starts[i], ends[i].x, ends[i].y, ends[i].t * 0.55f, bark, barkD, true);
            // 아래로 처진 잎
            for (int x = 6; x < w - 6; x++)
            {
                int y = 0;
                while (y < h && (p.Get(x, y).a == 0 || p.Get(x, y).g <= p.Get(x, y).r)) y++;
                if (y >= h || y < 70 || p.Rand() > 0.35f) continue;
                int len = p.Rand(1, 4);
                for (int k = 1; k <= len; k++) p.Set(x, y - k, Rgb(40, 60, 34));
            }
            Save(p, "tree_big");
        }

        // 손 안 탄 정원의 키 큰 덤불·생울타리·어린 나무 (늘 플레이어를 보는 그림)
        private static void WildPlants()
        {
            Color32[] deep = { Rgb(46, 70, 36), Rgb(62, 90, 46), Rgb(86, 114, 58) };
            Color32[] yellowish = { Rgb(54, 72, 34), Rgb(72, 94, 42), Rgb(102, 120, 58) };
            WildBush("bush_tall_1", 7130, 52, 76, deep, 0);
            WildBush("bush_tall_2", 7131, 60, 68, yellowish, 5);
            WildBush("hedge_wild", 7132, 100, 56, deep, 3);
            YoungTree("tree_young_1", 7133, 84, 120, deep, false);
            YoungTree("tree_young_2", 7134, 72, 128, yellowish, true);
        }

        // 밑동은 줄기가 비치고, 몸통은 잎 덩어리, 위로는 가지가 들쭉날쭉 삐져나온 덤불. 가로가 긴 그림은 생울타리가 된다.
        private static void WildBush(string name, int seed, int w, int h, Color32[] leaf, int deadTwigs)
        {
            var p = new PixelCanvas(w, h, seed);
            p.Fill(Clear);
            Color32 outline = Rgb(28, 42, 26), stem = Rgb(62, 50, 36), stemD = Rgb(40, 32, 26);
            bool wide = w > h;
            float cx = w * 0.5f;

            for (int i = 0, n = wide ? 8 : 4; i < n; i++)
            {
                int x0 = (int)(cx + (p.Rand() - 0.5f) * w * (wide ? 0.85f : 0.3f));
                p.Line(x0, 0, x0 + p.Rand(-6, 7), (int)(h * 0.45f), i % 2 == 0 ? stem : stemD);
            }

            var clusters = new System.Collections.Generic.List<Vector3>();
            for (int i = 0, n = w * h / 34; i < n; i++)
            {
                float r = 4f + p.Rand() * 4.5f;
                float t = Mathf.Lerp(wide ? 0.12f : 0.16f, wide ? 0.84f : 0.94f, Mathf.Sqrt(p.Rand()));
                float y = Mathf.Min(t * h, h - 2f - r);
                float half = wide ? w * 0.47f - r * 0.5f : w * 0.5f * (0.45f + 0.5f * Mathf.Sin(t * Mathf.PI)) - r * 0.6f;
                float x = Mathf.Clamp(cx + (p.Rand() * 2f - 1f) * half, r + 1f, w - r - 1f);
                clusters.Add(new Vector3(x, y, r));
            }
            foreach (Vector3 k in clusters) p.Disc(k.x, k.y, k.z + 1.5f, outline);
            foreach (Vector3 k in clusters) p.Disc(k.x, k.y, k.z, leaf[0]);
            foreach (Vector3 k in clusters) p.Disc(k.x - 1f, k.y + 1.2f, k.z * 0.68f, leaf[1]);
            foreach (Vector3 k in clusters)
                if (k.y > h * 0.55f) p.Disc(k.x - 1.8f, k.y + 2f, k.z * 0.34f, leaf[2]);

            // 잎 결, 아래쪽 그늘
            for (int i = 0; i < w * h / 4; i++)
            {
                int x = p.Rand(0, w), y = p.Rand(0, h);
                Color32 c = p.Get(x, y);
                if (c.a == 0 || c.r > c.g) continue;
                p.Set(x, y, Tint(c, p.Rand() < 0.5f ? 0.74f : 1.2f));
            }
            for (int y = 0; y < h * 0.35f; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 c = p.Get(x, y);
                if (c.a > 0 && c.g > c.r) p.Set(x, y, Tint(c, Mathf.Lerp(0.6f, 1f, y / (h * 0.35f))));
            }
            for (int i = 0; i < 3; i++) p.Disc(p.Rand(8, w - 8), p.Rand((int)(h * 0.3f), (int)(h * 0.75f)), 1.2f, Clear);

            // 위로 삐져나온 새 가지와 마른 가지
            for (int i = 0, n = wide ? 10 : 6; i < n; i++)
            {
                int x = p.Rand(4, w - 4), top = TopOf(p, x);
                if (top < 0) continue;
                int len = p.Rand(4, 11), lean = p.Rand(-3, 4);
                for (int k = 1; k <= len && top + k < h; k++)
                {
                    int sx = x + lean * k / len;
                    p.Set(sx, top + k, k % 3 == 0 ? leaf[2] : leaf[1]);
                    if (k % 3 == 1 && sx + 1 < w) p.Set(sx + 1, top + k, leaf[0]);
                }
            }
            for (int i = 0; i < deadTwigs; i++)
            {
                int x = p.Rand(4, w - 4), top = TopOf(p, x);
                if (top < 0) continue;
                int tipX = Mathf.Clamp(x + p.Rand(-6, 7), 0, w - 1), tipY = Mathf.Min(h - 1, top + p.Rand(6, 13));
                p.Line(x, top - 2, tipX, tipY, Rgb(104, 92, 70));
                p.Line(tipX, tipY - 3, Mathf.Clamp(tipX + (tipX > x ? 3 : -3), 0, w - 1), Mathf.Min(h - 1, tipY + 1), Rgb(84, 74, 58));
            }
            Save(p, name);
        }

        // 그 세로줄에서 가장 위에 칠해진 칸 (없으면 -1)
        private static int TopOf(PixelCanvas p, int x)
        {
            for (int y = p.H - 1; y >= 0; y--)
                if (p.Get(x, y).a > 0) return y;
            return -1;
        }

        // 정원 가장자리에 저절로 자란 어린 나무: 가는 줄기, 둥글고 빽빽한 잎 덩어리
        private static void YoungTree(string name, int seed, int w, int h, Color32[] leaf, bool lean)
        {
            var p = new PixelCanvas(w, h, seed);
            p.Fill(Clear);
            Color32 bark = Rgb(84, 70, 54), barkD = Rgb(54, 44, 36), outline = Rgb(28, 42, 26);
            int cx = w / 2, trunkTop = (int)(h * 0.52f);
            float drift = lean ? 9f : 2f;
            for (int y = 0; y < trunkTop; y++)
            {
                float t = y / (float)trunkTop;
                float hw = Mathf.Lerp(3.6f, 1.8f, t) + (y < 4 ? (4 - y) * 0.9f : 0f);
                float mid = cx + drift * t * t;
                for (int x = (int)(mid - hw); x <= mid + hw; x++)
                    if (p.Inside(x, y)) p.Set(x, y, x > mid + hw - 1.5f ? barkD : bark);
            }
            int topX = (int)(cx + drift);

            float ccx = (topX + cx) * 0.5f, ccy = h * 0.72f, rx = w * 0.44f, ry = h * 0.25f;
            var ends = new (int x, int y)[5];
            for (int i = 0; i < ends.Length; i++)
            {
                float a = Mathf.Lerp(0.15f, Mathf.PI - 0.15f, i / (ends.Length - 1f));
                ends[i] = ((int)(ccx + Mathf.Cos(a) * rx * 0.75f), (int)(ccy + Mathf.Sin(a) * ry * 0.6f));
                Branch(p, topX, trunkTop - 6 + i * 2, ends[i].x, ends[i].y, 2f, bark, barkD);
            }

            var clusters = new System.Collections.Generic.List<Vector3>();
            foreach (var e in ends)
                for (int k = 0; k < 3; k++)
                    clusters.Add(new Vector3(e.x + (p.Rand() - 0.5f) * 14f, e.y + (p.Rand() - 0.4f) * 10f, 5f + p.Rand() * 4f));
            for (int i = 0; i < 70; i++)
            {
                float a = p.Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(p.Rand());
                clusters.Add(new Vector3(ccx + Mathf.Cos(a) * d * (rx - 6f), ccy + Mathf.Sin(a) * d * (ry - 5f), 5f + p.Rand() * 5f));
            }
            for (int i = 0; i < clusters.Count; i++)
            {
                Vector3 k = clusters[i];
                k.y = Mathf.Min(k.y, h - 2f - k.z);
                k.x = Mathf.Clamp(k.x, k.z + 2f, w - k.z - 2f);
                clusters[i] = k;
            }
            foreach (Vector3 k in clusters) p.Disc(k.x, k.y, k.z + 1.5f, outline);
            foreach (Vector3 k in clusters) p.Disc(k.x, k.y, k.z, leaf[0]);
            foreach (Vector3 k in clusters) p.Disc(k.x - 1.2f, k.y + 1.2f, k.z * 0.68f, leaf[1]);
            foreach (Vector3 k in clusters)
                if (k.y > ccy || k.x < ccx - rx * 0.3f) p.Disc(k.x - 2f, k.y + 2.4f, k.z * 0.36f, leaf[2]);
            for (int i = 0; i < w * h / 6; i++)
            {
                int x = p.Rand(0, w), y = p.Rand(trunkTop - 8, h);
                Color32 c = p.Get(x, y);
                if (c.a == 0 || c.r > c.g) continue;
                p.Set(x, y, Tint(c, p.Rand() < 0.5f ? 0.74f : 1.2f));
            }
            for (int i = 0; i < 3; i++)
            {
                int x = p.Rand(12, w - 12), y = p.Rand((int)(ccy - ry * 0.6f), (int)(ccy + ry * 0.5f));
                if (p.Get(x, y).a > 0) p.Disc(x, y, 1.4f + p.Rand() * 1.6f, Clear);
            }
            foreach (var e in ends) Branch(p, topX, trunkTop - 2, e.x, e.y, 1.1f, bark, barkD, true);
            // 아래로 처진 잎
            for (int x = 4; x < w - 4; x++)
            {
                int y = trunkTop - 10;
                while (y < h && (p.Get(x, y).a == 0 || p.Get(x, y).g <= p.Get(x, y).r)) y++;
                if (y >= h || p.Rand() > 0.4f) continue;
                for (int k = 1, len = p.Rand(1, 4); k <= len; k++) p.Set(x, y - k, Rgb(40, 60, 34));
            }
            Save(p, name);
        }

        private static void Branch(PixelCanvas p, int x0, int y0, int x1, int y1, float thick, Color32 bark, Color32 barkD, bool onlyEmpty = false)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                // 가지는 바깥으로 갈수록 살짝 위로 휜다
                float x = Mathf.Lerp(x0, x1, t), y = Mathf.Lerp(y0, y1, t) + Mathf.Sin(t * Mathf.PI) * 4f;
                float r = Mathf.Lerp(thick, 0.8f, t);
                for (int yy = (int)(y - r - 1); yy <= y + r + 1; yy++)
                for (int xx = (int)(x - r - 1); xx <= x + r + 1; xx++)
                {
                    if (!p.Inside(xx, yy) || Vector2.Distance(new Vector2(xx + 0.5f, yy + 0.5f), new Vector2(x, y)) > r) continue;
                    if (onlyEmpty && p.Get(xx, yy).a > 0) continue;
                    p.Set(xx, yy, xx > x ? barkD : bark);
                }
            }
        }

        private static void GrassClump(string name, int seed, int w, int h, int blades, Color32[] palette, bool seeds)
        {
            var p = new PixelCanvas(w, h, seed);
            p.Fill(Clear);
            for (int b = 0; b < blades; b++)
            {
                int x0 = (p.Rand(3, w - 3) + p.Rand(3, w - 3)) / 2;
                int height = p.Rand(h / 2, h);
                float lean = (p.Rand() - 0.5f) * w * 0.55f * (height / (float)h);
                Color32 col = Pick(p, palette);
                int tipX = x0, tipY = 0;
                for (int i = 0; i < height; i++)
                {
                    float t = i / (float)height;
                    int x = x0 + Mathf.RoundToInt(lean * t * t);
                    Color32 c = Tint(col, 0.55f + 0.5f * t);
                    p.Set(x, i, c);
                    if (t < 0.3f) p.Set(x + 1, i, Tint(c, 0.85f));
                    tipX = x;
                    tipY = i;
                }
                if (seeds && p.Rand() < 0.35f)
                {
                    p.Set(tipX, tipY, Rgb(150, 136, 92));
                    p.Set(tipX, tipY - 1, Rgb(136, 122, 82));
                    p.Set(tipX + (lean > 0 ? 1 : -1), tipY - 2, Rgb(124, 112, 76));
                }
            }
            Save(p, name);
        }

        #endregion

        #region 책장·선반

        // 틀과 칸막이를 그리고 칸마다 fill을 부른다. rows는 아래에서 위로.
        private static void ShelfFrame(PixelCanvas p, int rows, int frame, Color32 frameC, Color32 backC, Action<int, int, int, int, int> fill,
            int baseH = 0)
        {
            p.Fill(frameC);
            p.Mottle(0.06f, 7);
            int inner = p.H - frame * 2 - baseH;
            int rowH = inner / rows;
            for (int r = 0; r < rows; r++)
            {
                int y = frame + baseH + r * rowH + (r > 0 ? 1 : 0);
                int hh = rowH - (r > 0 ? 1 : 0) - 1;
                p.Rect(frame, y, p.W - frame * 2, hh, backC);
                // 칸 안쪽 위 그림자
                p.RectBlend(frame, y + hh - 2, p.W - frame * 2, 2, Rgb(0, 0, 0), 0.35f);
                fill(r, frame, y, p.W - frame * 2, hh - 2);
            }
            p.Bevel(0, 0, p.W, p.H, 1.12f, 0.72f);
        }

        private static readonly Color32[] BookColors =
        {
            Rgb(120, 42, 36), Rgb(52, 68, 104), Rgb(58, 86, 60), Rgb(146, 128, 90), Rgb(88, 60, 42), Rgb(128, 120, 108), Rgb(40, 42, 46),
            Rgb(150, 84, 52), Rgb(168, 158, 136), Rgb(96, 46, 58), Rgb(70, 96, 110), Rgb(176, 150, 70)
        };

        // 책 줄: 세운 책, 가끔 빈자리·기운 책·눕혀 쌓은 책
        private static void Books(PixelCanvas p, int x, int y, int w, int h, float gaps = 0.08f)
        {
            int cursor = x;
            while (cursor < x + w - 1)
            {
                float roll = p.Rand();
                if (roll < gaps)
                {
                    cursor += p.Rand(3, 8);
                    continue;
                }
                if (roll < gaps + 0.06f && x + w - cursor > 10)
                {
                    // 눕혀 쌓은 책
                    int bw = Mathf.Min(p.Rand(8, 12), x + w - cursor), n = p.Rand(2, 5);
                    for (int i = 0; i < n && i * 2 < h; i++)
                    {
                        Color32 c = Pick(p, BookColors);
                        p.Rect(cursor + p.Rand(0, 2), y + i * 2, bw - 1, 2, c);
                        p.Rect(cursor, y + i * 2, 1, 2, Tint(c, 0.7f));
                    }
                    cursor += bw + 1;
                    continue;
                }
                int bwid = p.Rand(2, 5), bh = Mathf.Max(3, (int)(h * (0.62f + p.Rand() * 0.38f)));
                if (cursor + bwid > x + w) break;
                Color32 col = Pick(p, BookColors);
                bool lean = roll > 0.95f;
                for (int j = 0; j < bh; j++)
                {
                    int shift = lean ? j / 4 : 0;
                    p.Rect(cursor + shift, y + j, bwid, 1, col);
                    p.Set(cursor + shift + bwid - 1, y + j, Tint(col, 0.72f));
                }
                if (bh > 6 && p.Rand() < 0.55f) p.Rect(cursor, y + bh * 2 / 3, bwid - 1, 1, Tint(col, 1.45f));
                if (bh > 9 && p.Rand() < 0.3f) p.Rect(cursor, y + bh / 4, bwid - 1, 1, Rgb(200, 186, 120));
                cursor += bwid + (lean ? bh / 4 : 0);
            }
        }

        private static void ShelfArt()
        {
            Color32 darkWood = Rgb(92, 62, 40), lightWood = Rgb(170, 136, 94), back = Rgb(40, 30, 24), backLight = Rgb(92, 72, 52);

            // 짙은 나무 책장 (다섯 칸, 맨 아래 칸은 상자)
            var p = new PixelCanvas(64, 104, 7201);
            ShelfFrame(p, 5, 3, darkWood, back, (r, x, y, w, h) =>
            {
                if (r == 0)
                {
                    p.Rect(x + 2, y, 26, h - 3, Rgb(150, 124, 84));
                    p.Frame(x + 2, y, 26, h - 3, Rgb(110, 90, 60));
                    p.Rect(x + 31, y, 24, h - 6, Rgb(140, 116, 80));
                    p.Rect(x + 31, y + h - 8, 24, 1, Rgb(108, 88, 60));
                }
                else Books(p, x, y, w, h);
            }, 3);
            p.Noise(0.03f);
            Save(p, "bookcase_dark");

            // 밝은 나무 책장 (네 칸): 책, 바인더, 액자, 작은 화분
            p = new PixelCanvas(64, 96, 7202);
            ShelfFrame(p, 4, 3, lightWood, backLight, (r, x, y, w, h) =>
            {
                if (r == 3)
                {
                    Books(p, x, y, w - 26, h, 0.02f);
                    p.Rect(x + w - 22, y, 12, 14, Rgb(60, 50, 40));
                    p.Rect(x + w - 21, y + 1, 10, 12, Rgb(150, 160, 150));
                    p.Rect(x + w - 19, y + 3, 6, 6, Rgb(90, 110, 120));
                    p.Rect(x + w - 8, y, 6, 6, Rgb(150, 86, 56));
                    p.Disc(x + w - 5, y + 9, 3.5f, Rgb(60, 92, 48));
                }
                else if (r == 0) Binders(p, x, y, w, h, new[] { Rgb(40, 70, 120), Rgb(40, 70, 120), Rgb(130, 40, 40), Rgb(40, 40, 44) });
                else Books(p, x, y, w, h);
            }, 2);
            p.Noise(0.03f);
            Save(p, "bookcase_light");

            // 낮은 책장 (두 칸)
            p = new PixelCanvas(64, 40, 7203);
            ShelfFrame(p, 2, 3, lightWood, backLight, (r, x, y, w, h) => Books(p, x, y, w, h, 0.12f), 2);
            p.Noise(0.03f);
            Save(p, "bookcase_low");

            // 위는 유리문(서류철·병), 아래는 나무 문인 진열장
            p = new PixelCanvas(48, 104, 7204);
            p.Fill(darkWood);
            p.Mottle(0.06f, 7);
            p.Rect(3, 3, 42, 36, Tint(darkWood, 0.8f));
            p.Rect(3, 3, 20, 36, Tint(darkWood, 0.9f));
            p.Bevel(4, 4, 19, 34, 1.15f, 0.75f);
            p.Bevel(25, 4, 19, 34, 1.15f, 0.75f);
            p.Rect(20, 20, 2, 6, Rgb(190, 170, 110));
            p.Rect(26, 20, 2, 6, Rgb(190, 170, 110));
            p.Rect(3, 42, 42, 59, back);
            for (int r = 0; r < 3; r++)
            {
                int y = 43 + r * 20;
                p.Rect(3, y - 1, 42, 1, darkWood);
                if (r == 0) Binders(p, 4, y, 40, 16, new[] { Rgb(120, 40, 36), Rgb(52, 68, 104), Rgb(168, 158, 136) });
                else if (r == 1)
                    for (int b = 0; b < 6; b++)
                    {
                        int bx = 6 + b * 6, bh = p.Rand(8, 14);
                        p.Rect(bx, y, 4, bh, b % 2 == 0 ? Rgb(96, 64, 40) : Rgb(150, 160, 156));
                        p.Rect(bx + 1, y + bh, 2, 2, Rgb(40, 40, 40));
                    }
                else Books(p, 4, y, 40, 16);
            }
            p.Rect(23, 42, 2, 59, darkWood);
            for (int i = 0; i < 2; i++)
            {
                int gx = i == 0 ? 3 : 25;
                p.RectBlend(gx, 42, 20, 59, Rgb(160, 190, 200), 0.18f);
                p.Line(gx + 2, 48, gx + 14, 96, Rgb(220, 236, 240), 0.35f);
            }
            p.Bevel(0, 0, 48, 104, 1.12f, 0.72f);
            p.Noise(0.03f);
            Save(p, "cabinet_glass");

            // 회색 철제 랙: 기록 보존 상자
            Color32 steel = Rgb(118, 124, 122);
            p = new PixelCanvas(64, 104, 7205);
            p.Fill(Rgb(30, 32, 32));
            for (int r = 0; r < 5; r++)
            {
                int y = 2 + r * 20;
                p.Rect(0, y, 64, 3, steel);
                p.Rect(0, y, 64, 1, Tint(steel, 0.7f));
                int bx = 2;
                while (bx < 60)
                {
                    int bw = p.Rand(17, 22);
                    if (bx + bw > 62) break;
                    if (p.Rand() < 0.12f) { bx += bw; continue; }
                    Color32 box = Pick(p, new[] { Rgb(176, 150, 106), Rgb(164, 140, 98), Rgb(190, 170, 128), Rgb(150, 148, 140) });
                    int bh = p.Rand(12, 16);
                    p.Rect(bx, y + 3, bw - 1, bh, box);
                    p.Frame(bx, y + 3, bw - 1, bh, Tint(box, 0.78f));
                    p.Rect(bx + 3, y + 3 + bh / 2 - 2, bw - 7, 6, Rgb(226, 220, 204));
                    p.Text(bx + 4, y + 3 + bh / 2 - 2, (2008 + p.Rand(0, 12) % 100).ToString().Substring(2), Ink, 0.9f);
                    p.Rect(bx + bw / 2 - 2, y + 3 + bh - 4, 4, 2, Tint(box, 0.6f));
                    bx += bw + 1;
                }
            }
            p.Rect(0, 0, 3, 104, Tint(steel, 0.85f));
            p.Rect(61, 0, 3, 104, Tint(steel, 0.7f));
            p.Rect(0, 101, 64, 3, steel);
            p.Noise(0.03f);
            Save(p, "rack_archive");

            // 사무용 철제 선반: 링 바인더
            p = new PixelCanvas(64, 96, 7206);
            ShelfFrame(p, 4, 3, Rgb(150, 154, 150), Rgb(70, 74, 74), (r, x, y, w, h) =>
            {
                if (r == 2) { Binders(p, x, y, w / 2, h, new[] { Rgb(40, 40, 44), Rgb(40, 40, 44) }); Books(p, x + w / 2 + 2, y, w / 2 - 2, h, 0.2f); }
                else Binders(p, x, y, w, h, r == 0 ? new[] { Rgb(52, 68, 104), Rgb(52, 68, 104), Rgb(58, 86, 60) } : new[] { Rgb(168, 158, 136), Rgb(120, 42, 36), Rgb(52, 68, 104), Rgb(176, 150, 70) });
            });
            p.Noise(0.03f);
            Save(p, "shelf_binders");

            // 흰 철제 선반: 소모품 상자와 병
            p = new PixelCanvas(64, 96, 7207);
            ShelfFrame(p, 4, 3, Rgb(200, 202, 198), Rgb(150, 156, 156), (r, x, y, w, h) =>
            {
                int cx = x + 1;
                while (cx < x + w - 4)
                {
                    float roll = p.Rand();
                    if (roll < 0.55f)
                    {
                        int bw = p.Rand(9, 15), bh = p.Rand(8, Mathf.Min(h, 17));
                        if (cx + bw > x + w) break;
                        p.Rect(cx, y, bw, bh, Rgb(222, 222, 214));
                        p.Rect(cx, y + bh - 4, bw, 2, Pick(p, new[] { Rgb(60, 110, 160), Rgb(70, 140, 90), Rgb(190, 70, 60), Rgb(220, 170, 60) }));
                        p.Frame(cx, y, bw, bh, Rgb(176, 176, 170));
                        cx += bw + 1;
                    }
                    else if (roll < 0.85f)
                    {
                        int bh = p.Rand(7, Mathf.Min(h, 13));
                        Color32 bottle = Pick(p, new[] { Rgb(230, 230, 224), Rgb(120, 80, 40), Rgb(80, 120, 150) });
                        p.Rect(cx, y, 4, bh - 2, bottle);
                        p.Rect(cx + 1, y + bh - 2, 2, 2, Rgb(60, 60, 60));
                        p.Rect(cx, y + bh / 3, 4, 2, Rgb(240, 240, 236));
                        cx += 5;
                    }
                    else cx += p.Rand(3, 7);
                }
            });
            p.Noise(0.02f);
            Save(p, "shelf_medical");

            // 실험실 시약 선반: 갈색·투명 시약병, 플라스크
            p = new PixelCanvas(64, 96, 7208);
            ShelfFrame(p, 4, 3, Rgb(136, 140, 136), Rgb(46, 50, 50), (r, x, y, w, h) =>
            {
                int cx = x + 1;
                while (cx < x + w - 5)
                {
                    float roll = p.Rand();
                    int bh = p.Rand(8, Mathf.Min(h, 15));
                    if (roll < 0.45f)
                    {
                        Color32 glass = roll < 0.25f ? Rgb(110, 62, 30) : Rgb(150, 170, 170);
                        p.Rect(cx, y, 5, bh - 3, glass);
                        p.Rect(cx + 1, y + bh - 3, 3, 3, roll < 0.25f ? Rgb(40, 40, 40) : Rgb(170, 60, 50));
                        p.Rect(cx, y + bh / 3, 5, 3, Rgb(226, 222, 206));
                        p.Set(cx + 1, y + 2, Tint(glass, 1.5f));
                        cx += 6;
                    }
                    else if (roll < 0.65f)
                    {
                        // 플라스크
                        for (int j = 0; j < 6; j++) p.Rect(cx + j / 2, y + j, 7 - j, 1, Rgb(150, 176, 176));
                        p.Rect(cx + 2, y + 6, 3, 4, Rgb(150, 176, 176));
                        p.Rect(cx + 1, y, 5, 2, Pick(p, new[] { Rgb(170, 60, 50), Rgb(80, 130, 80), Rgb(200, 180, 80) }));
                        cx += 8;
                    }
                    else if (roll < 0.8f)
                    {
                        p.Rect(cx, y, 10, 7, Rgb(210, 206, 196));
                        p.Text(cx + 1, y + 1, "N", Ink, 0.8f);
                        cx += 11;
                    }
                    else cx += p.Rand(3, 6);
                }
            });
            p.Noise(0.03f);
            Save(p, "shelf_reagents");

            // 표본 병 선반: 누런 보존액에 잠긴 덩어리
            p = new PixelCanvas(64, 96, 7209);
            ShelfFrame(p, 4, 3, Rgb(70, 72, 68), Rgb(24, 26, 26), (r, x, y, w, h) =>
            {
                int cx = x + 1;
                while (cx < x + w - 10)
                {
                    int jw = p.Rand(9, 14), jh = Mathf.Min(h, p.Rand(12, 18));
                    if (cx + jw > x + w) break;
                    p.Rect(cx, y, jw, jh - 2, Rgb(150, 140, 86));
                    p.RectBlend(cx, y + jh - 6, jw, 4, Rgb(180, 176, 150), 0.6f);
                    float bx = cx + jw / 2f, by = y + jh / 2.6f;
                    Color32 organ = Pick(p, new[] { Rgb(150, 96, 90), Rgb(170, 130, 116), Rgb(120, 70, 70), Rgb(186, 160, 140) });
                    p.Disc(bx, by, jw / 3.2f, organ);
                    p.Disc(bx - 1, by + 1, jw / 6f, Tint(organ, 1.2f));
                    p.Rect(cx, y + jh - 2, jw, 2, Rgb(70, 70, 64));
                    p.Rect(cx + 1, y + 2, 1, jh - 6, Rgb(220, 220, 190));
                    if (p.Rand() < 0.6f) p.Rect(cx + 2, y + 1, jw - 4, 3, Rgb(222, 216, 196));
                    cx += jw + p.Rand(1, 4);
                }
            });
            p.Noise(0.03f);
            Save(p, "shelf_jars");

            // 벽 선반 (앞면 띠): 얇은 판 위 책
            p = new PixelCanvas(64, 16, 7210);
            p.Fill(Clear);
            Books(p, 1, 3, 62, 13, 0.18f);
            p.Rect(0, 0, 64, 3, lightWood);
            p.Rect(0, 0, 64, 1, Tint(lightWood, 0.7f));
            Save(p, "wall_shelf_books");

            // 나무 옆판·윗판
            p = new PixelCanvas(32, 64, 7211);
            p.Fill(darkWood);
            for (int y = 0; y < 64; y += 5) p.RectBlend(0, y, 32, 1, Tint(darkWood, 0.7f), 0.5f);
            p.Mottle(0.08f, 6);
            p.Noise(0.04f);
            Save(p, "wood_dark");
            p = new PixelCanvas(32, 64, 7212);
            p.Fill(lightWood);
            for (int y = 0; y < 64; y += 5) p.RectBlend(0, y, 32, 1, Tint(lightWood, 0.8f), 0.5f);
            p.Mottle(0.06f, 6);
            p.Noise(0.03f);
            Save(p, "wood_light");
        }

        private static void Binders(PixelCanvas p, int x, int y, int w, int h, Color32[] colors)
        {
            int cursor = x;
            while (cursor + 6 <= x + w)
            {
                Color32 c = Pick(p, colors);
                int bh = Mathf.Min(h, p.Rand(h - 3, h + 1));
                p.Rect(cursor, y, 6, bh, c);
                p.Rect(cursor + 5, y, 1, bh, Tint(c, 0.7f));
                p.Rect(cursor + 1, y + bh - 7, 4, 4, Rgb(226, 222, 210));
                p.Disc(cursor + 3, y + 4, 1.2f, Tint(c, 0.5f));
                cursor += 7;
            }
        }

        #endregion

        #region 화분

        private static void PlantArt()
        {
            // 키 큰 고무나무: 가는 줄기에 둥근 잎
            var p = new PixelCanvas(48, 112, 7301);
            p.Fill(Clear);
            p.Line(24, 0, 22, 70, Rgb(80, 64, 46));
            p.Line(25, 0, 26, 88, Rgb(70, 56, 40));
            p.Line(24, 40, 14, 78, Rgb(80, 64, 46));
            p.Line(25, 52, 36, 84, Rgb(70, 56, 40));
            for (int i = 0; i < 46; i++)
            {
                float y = 30 + p.Rand() * 80, spread = Mathf.Lerp(8f, 20f, Mathf.Sin((y - 30) / 80f * Mathf.PI));
                float x = 24 + (p.Rand() - 0.5f) * spread * 2f;
                Color32 leaf = Pick(p, new[] { Rgb(40, 64, 38), Rgb(52, 80, 44), Rgb(34, 54, 32), Rgb(60, 90, 50) });
                for (int j = 0; j < 5; j++)
                for (int k = 0; k < 3; k++)
                    p.Set((int)x + k - 1 + (x < 24 ? -j / 2 : j / 2), (int)y - j + 2, Tint(leaf, 1f - j * 0.05f));
                p.Set((int)x, (int)y + 2, Tint(leaf, 1.3f));
            }
            Save(p, "plant_tall");

            // 아레카야자: 휘어진 잎줄기에 가는 잎
            p = new PixelCanvas(80, 84, 7302);
            p.Fill(Clear);
            for (int f = 0; f < 11; f++)
            {
                float angle = Mathf.Lerp(-1.25f, 1.25f, f / 10f) + (p.Rand() - 0.5f) * 0.2f;
                float len = 50 + p.Rand() * 28;
                Color32 stem = Rgb(70, 90, 46);
                Vector2 prev = new(40, 0);
                for (int i = 1; i <= 26; i++)
                {
                    float t = i / 26f;
                    var pt = new Vector2(40 + Mathf.Sin(angle) * len * t, len * t * (1f - t * 0.55f) * Mathf.Cos(angle * 0.7f));
                    p.Line((int)prev.x, (int)prev.y, (int)pt.x, (int)pt.y, stem);
                    if (i % 2 == 0 && t > 0.15f)
                    {
                        Color32 leaf = Pick(p, new[] { Rgb(54, 84, 42), Rgb(66, 98, 48), Rgb(44, 70, 36) });
                        int l = (int)(8 * (1f - t * 0.6f));
                        p.Line((int)pt.x, (int)pt.y, (int)pt.x - l, (int)pt.y - l / 2 - 2, leaf);
                        p.Line((int)pt.x, (int)pt.y, (int)pt.x + l, (int)pt.y - l / 2 - 2, leaf);
                    }
                    prev = pt;
                }
            }
            Save(p, "plant_palm");

            // 말라 죽은 화분: 처진 갈색 잎
            p = new PixelCanvas(40, 60, 7303);
            p.Fill(Clear);
            for (int f = 0; f < 9; f++)
            {
                int x0 = 18 + p.Rand(0, 5), top = p.Rand(22, 54);
                int side = p.Rand() < 0.5f ? -1 : 1;
                Color32 c = Pick(p, new[] { Rgb(110, 90, 54), Rgb(92, 76, 46), Rgb(128, 106, 64), Rgb(70, 74, 44) });
                for (int y = 0; y < top; y++) p.Set(x0 + (y > top * 0.7f ? side * (y - (int)(top * 0.7f)) / 2 : 0), y, c);
                int tipX = x0 + side * (top - (int)(top * 0.7f)) / 2;
                for (int k = 0; k < 6; k++) p.Set(tipX + side * k / 2, top - k, Tint(c, 0.85f));
            }
            Save(p, "plant_dead");

            // 책상 위 작은 화분(스킨답서스)
            p = new PixelCanvas(28, 24, 7304);
            p.Fill(Clear);
            for (int i = 0; i < 18; i++)
            {
                float a = p.Rand() * Mathf.PI, d = 3 + p.Rand() * 9;
                int x = 14 + (int)(Mathf.Cos(a) * d), y = 4 + (int)(Mathf.Sin(a) * d * 0.9f);
                if (i % 4 == 0) y -= p.Rand(2, 5);
                p.Disc(x, y, 2.2f, Pick(p, new[] { Rgb(58, 96, 46), Rgb(80, 120, 56), Rgb(46, 78, 38) }));
                p.Set(x - 1, y + 1, Rgb(120, 150, 80));
            }
            Save(p, "plant_small");

            // 화분 겉면 둘
            p = new PixelCanvas(32, 32, 7305);
            p.Fill(Rgb(214, 212, 202));
            p.Rect(0, 26, 32, 6, Rgb(232, 230, 222));
            p.Rect(0, 25, 32, 1, Rgb(170, 168, 160));
            p.Mottle(0.04f, 6);
            p.Noise(0.02f);
            Save(p, "pot_white");
            p = new PixelCanvas(32, 32, 7306);
            p.Fill(Rgb(64, 66, 64));
            p.Rect(0, 26, 32, 6, Rgb(80, 82, 80));
            p.Mottle(0.06f, 6);
            p.Noise(0.03f);
            Save(p, "pot_gray");
        }

        #endregion

        #region 병원·실험실 집기

        private static void EquipmentArt()
        {
            // 쓰레기통 (회색 플라스틱)
            var p = new PixelCanvas(24, 32, 7401);
            p.Fill(Rgb(110, 116, 114));
            p.Rect(0, 27, 24, 5, Rgb(86, 90, 90));
            p.Rect(0, 26, 24, 1, Rgb(60, 62, 62));
            for (int x = 3; x < 24; x += 5) p.Rect(x, 3, 1, 21, Tint(Rgb(110, 116, 114), 0.85f));
            p.Noise(0.03f);
            Save(p, "bin_gray");

            // 의료폐기물 통: 주황빨강 몸통, 노란 표지
            p = new PixelCanvas(24, 32, 7402);
            p.Fill(Rgb(170, 60, 40));
            p.Rect(0, 27, 24, 5, Rgb(140, 46, 32));
            p.Rect(4, 9, 16, 12, Rgb(220, 186, 60));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f + 0.5f;
                p.Ring(12 + Mathf.Cos(a) * 2.5f, 15 + Mathf.Sin(a) * 2.5f, 2.2f, Ink, 1f);
            }
            p.Disc(12, 15, 1f, Ink);
            p.Noise(0.03f);
            Save(p, "bin_med");

            // 주삿바늘 통 (노란 몸통, 빨간 뚜껑)
            p = new PixelCanvas(20, 24, 7403);
            p.Fill(Rgb(214, 182, 54));
            p.Rect(0, 18, 20, 6, Rgb(170, 40, 36));
            p.Rect(6, 20, 8, 2, Rgb(60, 20, 20));
            p.Rect(3, 5, 14, 6, Rgb(236, 230, 210));
            p.Noise(0.03f);
            Save(p, "sharps");

            // 바닥 미끄럼 주의 (A자 노란 판)
            p = new PixelCanvas(36, 56, 7404);
            p.Fill(Clear);
            for (int y = 0; y < 52; y++)
            {
                int inset = y / 6;
                p.Rect(2 + inset, y, 32 - inset * 2, 1, Rgb(214, 176, 40));
            }
            p.Rect(13, 52, 10, 4, Rgb(214, 176, 40));
            p.Rect(6, 0, 3, 2, Rgb(150, 120, 30));
            p.Rect(27, 0, 3, 2, Rgb(150, 120, 30));
            // 넘어지는 사람 그림
            p.Disc(14, 38, 2.4f, Ink);
            p.Line(15, 35, 20, 27, Ink);
            p.Line(16, 35, 21, 28, Ink);
            p.Line(20, 27, 25, 22, Ink);
            p.Line(20, 27, 15, 21, Ink);
            p.Line(17, 32, 11, 30, Ink);
            p.Line(18, 32, 24, 35, Ink);
            p.Rect(8, 19, 20, 1, Ink);
            HangulText.Draw(p, 7, 6, "주의", Ink);
            Save(p, "wet_floor");

            // 정수기: 흰 몸통, 위에 파란 물통
            p = new PixelCanvas(24, 64, 7405);
            p.Fill(Clear);
            p.Rect(1, 0, 22, 42, Rgb(214, 214, 206));
            p.Rect(1, 0, 22, 4, Rgb(160, 160, 154));
            p.Rect(5, 24, 14, 10, Rgb(70, 74, 76));
            p.Rect(7, 30, 3, 2, Rgb(60, 110, 200));
            p.Rect(14, 30, 3, 2, Rgb(200, 60, 50));
            p.Rect(6, 22, 12, 2, Rgb(140, 140, 136));
            p.Rect(4, 42, 16, 3, Rgb(180, 180, 174));
            for (int y = 45; y < 63; y++)
            {
                int inset = y < 48 ? 48 - y : y > 59 ? (y - 59) * 2 : 0;
                p.Rect(4 + inset, y, 16 - inset * 2, 1, Rgb(110, 150, 190, 210));
            }
            p.Rect(6, 49, 2, 10, Rgb(180, 210, 230, 220));
            p.Bevel(1, 0, 22, 42, 1.08f, 0.8f);
            Save(p, "water_cooler");

            // 응급 카트: 빨간 서랍 다섯, 손잡이
            p = new PixelCanvas(48, 56, 7406);
            p.Fill(Rgb(160, 40, 36));
            p.Rect(0, 52, 48, 4, Rgb(60, 62, 62));
            for (int d = 0; d < 5; d++)
            {
                int y = 4 + d * 9;
                p.Rect(2, y, 44, 8, Rgb(178, 52, 44));
                p.Bevel(2, y, 44, 8, 1.15f, 0.7f);
                p.Rect(18, y + 3, 12, 2, Rgb(200, 200, 194));
            }
            p.Rect(0, 0, 48, 3, Rgb(40, 40, 40));
            p.Noise(0.03f);
            Save(p, "crash_cart");

            // 접이식 칸막이 천
            p = new PixelCanvas(24, 64, 7407);
            p.Fill(Rgb(150, 172, 160));
            for (int x = 2; x < 24; x += 4) p.Rect(x, 3, 1, 58, Rgb(126, 146, 136));
            p.Frame(0, 0, 24, 64, Rgb(170, 174, 170));
            p.Frame(1, 1, 22, 62, Rgb(120, 124, 120));
            p.Mottle(0.05f, 6);
            Save(p, "screen_cloth");

            // 옷걸이에 걸린 흰 가운
            p = new PixelCanvas(28, 84, 7408);
            p.Fill(Clear);
            p.Rect(13, 0, 2, 80, Rgb(50, 50, 50));
            p.Rect(6, 0, 16, 2, Rgb(50, 50, 50));
            p.Rect(8, 79, 12, 2, Rgb(50, 50, 50));
            for (int y = 34; y < 74; y++)
            {
                int half = 5 + (74 - y) / 6;
                p.Rect(14 - half, y, half * 2, 1, Rgb(222, 222, 214));
            }
            p.Rect(13, 36, 1, 36, Rgb(180, 180, 174));
            p.Rect(8, 50, 4, 3, Rgb(196, 196, 188));
            p.Rect(18, 66, 6, 10, Rgb(90, 70, 52));
            Save(p, "coat_rack");

            // 산소통 (초록 몸통, 흰 어깨)
            p = new PixelCanvas(12, 64, 7409);
            p.Fill(Rgb(52, 110, 70));
            p.Rect(0, 50, 12, 10, Rgb(226, 226, 220));
            p.Rect(4, 60, 4, 4, Rgb(120, 124, 120));
            p.Rect(2, 0, 1, 50, Rgb(80, 140, 96));
            p.Rect(2, 20, 8, 10, Rgb(220, 216, 200));
            Save(p, "o2_tank");

            // 세탁물 수거함: 철틀에 파란 천 자루
            p = new PixelCanvas(32, 40, 7410);
            p.Fill(Rgb(70, 96, 140));
            p.Mottle(0.08f, 5);
            for (int x = 4; x < 32; x += 7) p.Line(x, 4, x + 2, 34, Rgb(56, 78, 116));
            p.Rect(0, 34, 32, 3, Rgb(150, 154, 150));
            p.Rect(0, 0, 2, 40, Rgb(150, 154, 150));
            p.Rect(30, 0, 2, 40, Rgb(150, 154, 150));
            Save(p, "hamper");

            // 꺼진 텔레비전
            p = new PixelCanvas(48, 30, 7411);
            p.Fill(Rgb(24, 26, 28));
            p.Rect(2, 3, 44, 25, Rgb(14, 16, 18));
            p.Line(6, 24, 20, 6, Rgb(60, 66, 72), 0.4f);
            p.Line(10, 26, 26, 8, Rgb(60, 66, 72), 0.25f);
            p.Rect(22, 1, 4, 1, Rgb(140, 40, 30));
            Save(p, "tv_off");

            // 현미경, 비커·플라스크, 시험관 꽂이 (책상 위 그림)
            p = new PixelCanvas(24, 32, 7412);
            p.Fill(Clear);
            p.Rect(4, 0, 16, 3, Rgb(40, 42, 44));
            p.Rect(14, 3, 4, 16, Rgb(210, 210, 204));
            p.Rect(6, 10, 10, 2, Rgb(60, 62, 64));
            p.Line(8, 26, 14, 18, Rgb(40, 42, 44));
            p.Line(9, 26, 15, 18, Rgb(40, 42, 44));
            p.Rect(6, 26, 4, 5, Rgb(40, 42, 44));
            p.Rect(13, 16, 6, 6, Rgb(210, 210, 204));
            Save(p, "microscope");
            p = new PixelCanvas(40, 24, 7413);
            p.Fill(Clear);
            p.Rect(2, 0, 8, 12, Rgb(170, 196, 200, 200));
            p.Rect(2, 0, 8, 5, Rgb(180, 120, 60, 230));
            p.Rect(2, 12, 9, 1, Rgb(200, 220, 224));
            for (int j = 0; j < 10; j++) p.Rect(14 + j / 2, j, 11 - j, 1, Rgb(170, 196, 200, 200));
            p.Rect(18, 10, 3, 8, Rgb(170, 196, 200, 200));
            for (int j = 0; j < 4; j++) p.Rect(14 + j / 2, j, 11 - j, 1, Rgb(90, 150, 90, 230));
            p.Rect(29, 0, 6, 16, Rgb(170, 196, 200, 200));
            p.Rect(29, 0, 6, 7, Rgb(150, 40, 36, 230));
            p.Rect(28, 16, 8, 2, Rgb(200, 220, 224));
            Save(p, "glassware");
            p = new PixelCanvas(36, 18, 7414);
            p.Fill(Clear);
            p.Rect(0, 0, 36, 3, Rgb(210, 210, 204));
            p.Rect(0, 8, 36, 2, Rgb(210, 210, 204));
            for (int i = 0; i < 8; i++)
            {
                int x = 2 + i * 4;
                Color32 cap = Pick(p, new[] { Rgb(170, 40, 40), Rgb(200, 170, 60), Rgb(110, 50, 140), Rgb(60, 110, 170) });
                p.Rect(x, 2, 2, 12, Rgb(190, 206, 210));
                p.Rect(x, 2, 2, i % 3 == 0 ? 7 : 4, Rgb(120, 20, 20));
                p.Rect(x, 14, 2, 3, cap);
            }
            Save(p, "tube_rack");

            // 흄후드: 철제 함, 위쪽 유리 새시 안이 어둡다
            p = new PixelCanvas(64, 104, 7415);
            p.Fill(Rgb(196, 198, 192));
            p.Rect(0, 0, 64, 40, Rgb(170, 172, 166));
            p.Bevel(2, 2, 29, 34, 1.1f, 0.75f);
            p.Bevel(33, 2, 29, 34, 1.1f, 0.75f);
            p.Rect(26, 16, 2, 8, Rgb(110, 112, 108));
            p.Rect(36, 16, 2, 8, Rgb(110, 112, 108));
            p.Rect(0, 40, 64, 4, Rgb(120, 122, 118));
            p.Rect(4, 46, 56, 44, Rgb(34, 38, 38));
            p.Rect(4, 46, 56, 3, Rgb(80, 84, 82));
            p.Rect(10, 49, 6, 12, Rgb(150, 170, 170));
            p.Rect(20, 49, 10, 6, Rgb(110, 62, 30));
            p.Rect(4, 70, 56, 2, Rgb(150, 154, 150));
            p.RectBlend(4, 46, 56, 44, Rgb(150, 180, 190), 0.12f);
            p.Line(10, 80, 30, 52, Rgb(220, 236, 240), 0.3f);
            p.Rect(4, 92, 56, 8, Rgb(176, 178, 172));
            p.Rect(48, 94, 8, 4, Rgb(30, 36, 34));
            p.Rect(50, 95, 3, 2, LedGreen);
            p.Noise(0.02f);
            Save(p, "fume_hood");

            // 초저온 냉동고 (흰 몸통, 디지털 표시)
            p = new PixelCanvas(48, 104, 7416);
            p.Fill(Rgb(214, 216, 210));
            p.Rect(0, 0, 48, 6, Rgb(110, 112, 108));
            p.Rect(2, 8, 44, 88, Rgb(222, 224, 218));
            p.Bevel(2, 8, 44, 88, 1.06f, 0.82f);
            p.Rect(38, 40, 4, 22, Rgb(150, 152, 148));
            p.Rect(8, 84, 22, 8, Rgb(24, 30, 28));
            p.Text(10, 86, "-80", ScreenRed, 1f);
            p.Rect(32, 86, 3, 3, LedGreen);
            p.Rect(8, 70, 18, 6, Rgb(200, 60, 50));
            p.Noise(0.02f);
            Save(p, "freezer");

            // 실험동물 사육장 (철망 칸)
            p = new PixelCanvas(48, 40, 7417);
            p.Fill(Rgb(20, 22, 22));
            for (int x = 1; x < 48; x += 3) p.Rect(x, 2, 1, 34, Rgb(130, 136, 134));
            for (int y = 2; y < 36; y += 4) p.Rect(0, y, 48, 1, Rgb(110, 116, 114));
            p.Rect(0, 0, 48, 2, Rgb(150, 154, 150));
            p.Rect(0, 36, 48, 4, Rgb(150, 154, 150));
            p.Rect(36, 14, 5, 14, Rgb(150, 180, 190, 220));
            p.Rect(38, 10, 1, 4, Rgb(160, 160, 160));
            p.Rect(4, 2, 26, 4, Rgb(120, 100, 70));
            p.Rect(6, 37, 16, 2, Rgb(226, 220, 200));
            Save(p, "cage");

            // 가스 실린더 (청회색)
            p = new PixelCanvas(12, 64, 7418);
            p.Fill(Rgb(80, 96, 110));
            p.Rect(0, 54, 12, 6, Rgb(60, 70, 80));
            p.Rect(4, 60, 4, 4, Rgb(150, 140, 100));
            p.Rect(2, 0, 1, 54, Rgb(104, 120, 134));
            p.Rect(1, 24, 10, 12, Rgb(220, 214, 196));
            Save(p, "gas_cylinder");

            // 서버 랙: 검은 칸에 불빛
            p = new PixelCanvas(48, 104, 7419);
            p.Fill(Rgb(26, 28, 30));
            for (int u = 0; u < 12; u++)
            {
                int y = 6 + u * 8;
                p.Rect(3, y, 42, 7, Rgb(40, 42, 46));
                p.Rect(3, y + 6, 42, 1, Rgb(18, 18, 20));
                for (int l = 0; l < 4; l++)
                    if (p.Rand() < 0.7f) p.Set(36 + l * 2, y + 3, p.Rand() < 0.8f ? LedGreen : Amber);
                p.Rect(6, y + 2, 14, 2, Rgb(56, 58, 62));
            }
            p.Frame(0, 0, 48, 104, Rgb(60, 62, 66));
            Save(p, "server_rack");

            // 체중계 (키재기 막대)
            p = new PixelCanvas(20, 80, 7420);
            p.Fill(Clear);
            p.Rect(2, 0, 16, 5, Rgb(200, 200, 194));
            p.Rect(8, 5, 4, 70, Rgb(176, 178, 174));
            for (int y = 10; y < 72; y += 4) p.Rect(8, y, 2, 1, Ink);
            p.Rect(4, 46, 12, 8, Rgb(214, 214, 208));
            p.Rect(6, 48, 8, 4, Rgb(40, 50, 46));
            p.Rect(4, 74, 12, 2, Rgb(150, 152, 148));
            Save(p, "scale");

            // 머그잔, 서류 묶음 옆면, 전화기
            p = new PixelCanvas(12, 12, 7421);
            p.Fill(Rgb(206, 200, 186));
            p.Rect(0, 10, 12, 2, Rgb(80, 52, 32));
            p.Rect(3, 4, 6, 3, Rgb(150, 60, 50));
            Save(p, "mug");
            p = new PixelCanvas(32, 12, 7422);
            p.Fill(Rgb(214, 208, 190));
            for (int y = 1; y < 12; y += 2) p.Rect(0, y, 32, 1, Rgb(180, 174, 156));
            p.Rect(4, 0, 6, 12, Rgb(120, 42, 36));
            p.Rect(20, 0, 5, 12, Rgb(52, 68, 104));
            Save(p, "paper_stack");
            p = new PixelCanvas(24, 12, 7423);
            p.Fill(Rgb(50, 52, 54));
            p.Rect(2, 7, 20, 4, Rgb(36, 38, 40));
            for (int i = 0; i < 6; i++) p.Rect(6 + i * 2, 2, 1, 2, Rgb(150, 152, 150));
            Save(p, "phone_desk");

            // 탁상 스탠드
            p = new PixelCanvas(16, 28, 7424);
            p.Fill(Clear);
            p.Rect(3, 0, 10, 2, Rgb(40, 42, 44));
            p.Line(8, 2, 5, 16, Rgb(60, 62, 64));
            p.Line(5, 16, 11, 22, Rgb(60, 62, 64));
            p.Rect(8, 20, 7, 6, Rgb(50, 70, 60));
            p.Rect(9, 20, 5, 1, Rgb(240, 220, 160));
            Save(p, "desk_lamp");

            // 꽃병 (시든 꽃)
            p = new PixelCanvas(16, 24, 7425);
            p.Fill(Clear);
            p.Rect(5, 0, 6, 9, Rgb(170, 190, 196, 210));
            p.Rect(6, 1, 4, 4, Rgb(120, 130, 90, 220));
            for (int i = 0; i < 4; i++)
            {
                int x = 4 + i * 3, top = 15 + i % 2 * 3;
                p.Line(8, 9, x, top, Rgb(80, 96, 50));
                p.Disc(x, top, 1.6f, Pick(p, new[] { Rgb(150, 70, 80), Rgb(170, 150, 110), Rgb(130, 90, 100) }));
            }
            Save(p, "vase");

            // 잡지꽂이 앞면
            p = new PixelCanvas(32, 24, 7426);
            p.Fill(Rgb(120, 96, 70));
            for (int i = 0; i < 4; i++)
            {
                int x = 2 + i * 8;
                p.Rect(x, 8, 6, 14, Pick(p, new[] { Rgb(200, 70, 60), Rgb(70, 120, 170), Rgb(220, 210, 190), Rgb(90, 140, 90) }));
                p.Rect(x + 1, 16, 4, 2, Rgb(240, 236, 226));
            }
            p.Rect(0, 0, 32, 9, Rgb(104, 82, 58));
            Save(p, "magazine_rack");

            // 손잡이 (병동 복도 벽 난간)
            p = new PixelCanvas(32, 8, 7427);
            p.Fill(Rgb(176, 150, 110));
            p.Rect(0, 6, 32, 2, Rgb(204, 182, 140));
            p.Rect(0, 0, 32, 2, Rgb(130, 108, 78));
            Save(p, "handrail");

            // 철제 의자 등받이 없는 실험용 의자 (윗면)
            p = new PixelCanvas(16, 16, 7428);
            p.Fill(Rgb(50, 52, 54));
            p.Disc(8, 8, 7f, Rgb(70, 72, 74));
            Save(p, "stool_top");

            // 처치 서랍장 (흰 서랍)
            p = new PixelCanvas(40, 48, 7429);
            p.Fill(Rgb(214, 214, 208));
            for (int d = 0; d < 4; d++)
            {
                int y = 3 + d * 11;
                p.Bevel(2, y, 36, 10, 1.08f, 0.78f);
                p.Rect(15, y + 6, 10, 2, Rgb(140, 144, 140));
                p.Rect(4, y + 2, 8, 3, Rgb(226, 220, 200));
            }
            p.Noise(0.02f);
            Save(p, "drawers_white");

            // 옷장 (병실)
            p = new PixelCanvas(40, 88, 7430);
            p.Fill(Rgb(186, 170, 140));
            p.Rect(19, 2, 2, 84, Rgb(130, 116, 92));
            p.Bevel(2, 2, 17, 84, 1.08f, 0.8f);
            p.Bevel(21, 2, 17, 84, 1.08f, 0.8f);
            p.Rect(15, 40, 2, 10, Rgb(110, 112, 110));
            p.Rect(23, 40, 2, 10, Rgb(110, 112, 110));
            p.Rect(26, 74, 8, 5, Rgb(226, 222, 206));
            p.Mottle(0.05f, 7);
            p.Noise(0.02f);
            Save(p, "wardrobe");
        }

        #endregion

        #region 벽 포스터·게시물

        private static void Poster(string name, int w, int h, Color32 bg, Color32 band, string title, string[] lines,
            Action<PixelCanvas> picture = null, Color32? titleColor = null, Color32? textColor = null)
        {
            var p = new PixelCanvas(w, h, name.GetHashCode());
            p.Fill(bg);
            p.Mottle(0.04f, 10);
            p.Rect(0, h - 20, w, 20, band);
            HangulText.Centered(p, w / 2, h - 15, title, titleColor ?? White);
            picture?.Invoke(p);
            for (int i = 0; i < lines.Length; i++)
                HangulText.Centered(p, w / 2, 6 + (lines.Length - 1 - i) * 13, lines[i], textColor ?? Ink, 0.95f);
            p.Frame(0, 0, w, h, Tint(bg, 0.7f));
            p.Noise(0.025f);
            // 오래 붙어 있던 종이: 귀퉁이가 바랬다
            p.Stain(p.Rand(4, w - 4), p.Rand(4, 20), p.Rand(5, 9), Rgb(170, 150, 110), 0.15f);
            Save(p, name);
        }

        private static void PosterArt()
        {
            Color32 paper = Rgb(222, 218, 204);
            Poster("poster_fall", 112, 120, paper, Rgb(200, 140, 30), "낙상 주의", new[] { "침대에서 내려오실 때는", "간호사를 불러 주세요" }, p =>
            {
                p.Disc(42, 78, 5f, Ink);
                p.Line(44, 72, 56, 58, Ink); p.Line(45, 72, 57, 58, Ink);
                p.Line(56, 58, 66, 52, Ink); p.Line(56, 58, 50, 46, Ink);
                p.Line(50, 66, 38, 62, Ink); p.Line(51, 66, 64, 70, Ink);
                p.Rect(26, 44, 60, 2, Ink);
                p.Line(70, 48, 78, 52, Ink, 0.6f);
            });
            Poster("poster_smoke", 96, 112, paper, Rgb(170, 44, 38), "금연 구역", new[] { "병원 전 구역", "흡연 시 과태료" }, p =>
            {
                p.Ring(48, 66, 22f, Rgb(170, 44, 38), 1f);
                p.Ring(48, 66, 21f, Rgb(170, 44, 38), 1f);
                p.Rect(30, 62, 32, 7, Rgb(240, 236, 224));
                p.Rect(56, 62, 6, 7, Rgb(200, 110, 50));
                p.Line(32, 50, 64, 82, Rgb(170, 44, 38));
                p.Line(33, 50, 65, 82, Rgb(170, 44, 38));
            });
            Poster("poster_flu", 104, 128, Rgb(214, 226, 230), Rgb(44, 90, 140), "독감 예방접종", new[] { "10월 ~ 12월", "외래 주사실", "65세 이상 무료" }, p =>
            {
                p.Rect(28, 66, 40, 8, Rgb(200, 204, 200));
                p.Rect(64, 64, 10, 12, Rgb(120, 130, 140));
                p.Rect(18, 69, 10, 2, Rgb(140, 140, 140));
                p.Rect(34, 67, 18, 6, Rgb(140, 190, 220));
            });
            Poster("poster_donate", 104, 128, paper, Rgb(150, 30, 30), "헌혈", new[] { "한 사람의 헌혈이", "세 사람을 살립니다", "헌혈의 집 1층 로비" }, p =>
            {
                for (int y = 0; y < 30; y++)
                {
                    float half = y < 18 ? 12f * Mathf.Sqrt(1f - Mathf.Pow((y - 12) / 12f, 2)) : 12f * (1f - (y - 18) / 12f);
                    if (y < 18 && y > 24) continue;
                    p.Rect((int)(52 - half), 52 + y, (int)(half * 2), 1, Rgb(170, 30, 30));
                }
                p.Disc(46, 62, 2.5f, Rgb(220, 120, 120));
            });
            Poster("poster_quiet", 96, 104, paper, Rgb(60, 96, 80), "조용히", new[] { "환자 안정을 위해", "정숙해 주십시오" }, p =>
            {
                p.Disc(48, 64, 13f, Rgb(200, 180, 150));
                p.Rect(41, 58, 14, 2, Ink);
                p.Rect(46, 52, 4, 18, Rgb(200, 180, 150));
                p.Rect(47, 56, 2, 14, Ink);
            });
            Poster("poster_fire", 112, 128, paper, Rgb(170, 44, 38), "소화기 사용법", new[] { "안전핀을 뽑고", "바람을 등지고 쏜다" }, p =>
            {
                for (int i = 0; i < 4; i++)
                {
                    int x = 8 + i * 25;
                    p.Rect(x, 44, 21, 30, Rgb(236, 232, 220));
                    p.Frame(x, 44, 21, 30, Rgb(150, 146, 134));
                    p.Rect(x + 8, 48, 6, 16, Rgb(180, 40, 34));
                    p.Rect(x + 9, 64, 4, 3, Ink);
                    HangulText.Draw(p, x + 2, 64, (i + 1).ToString(), Ink);
                    if (i >= 2) p.Line(x + 14, 60, x + 20, 68, Rgb(200, 200, 200));
                }
            });
            Poster("poster_hands", 96, 120, Rgb(220, 232, 236), Rgb(40, 110, 150), "손 씻기", new[] { "비누로 30초", "손톱 밑까지" }, p =>
            {
                for (int i = 0; i < 6; i++)
                {
                    int x = 10 + i % 3 * 26, y = 72 - i / 3 * 22;
                    p.Rect(x, y, 22, 18, Rgb(250, 250, 246));
                    p.Disc(x + 9, y + 8, 5f, Rgb(214, 170, 140));
                    p.Disc(x + 13, y + 10, 4f, Rgb(200, 156, 128));
                    HangulText.Draw(p, x + 1, y + 7, (i + 1).ToString(), Rgb(40, 110, 150));
                }
            });
            Poster("poster_lab", 104, 136, Rgb(226, 222, 196), Rgb(200, 160, 30), "실험실 안전 수칙", new[] { "보호구를 착용한다", "음식물 반입 금지", "폐액은 나눠 버린다", "혼자 남지 않는다" },
                p => { p.Rect(36, 74, 32, 22, Rgb(30, 30, 30)); p.Disc(52, 85, 8f, Rgb(200, 160, 30)); p.Rect(51, 80, 2, 8, Ink); p.Rect(51, 89, 2, 2, Ink); }, Ink);
            Poster("poster_ppe", 96, 120, Rgb(214, 228, 220), Rgb(46, 110, 70), "보호구 착용", new[] { "가운 · 장갑 · 보안경", "출입 전 반드시" }, p =>
            {
                p.Rect(14, 60, 20, 26, Rgb(236, 236, 230));
                p.Rect(23, 60, 2, 26, Rgb(190, 190, 184));
                p.Rect(40, 64, 14, 18, Rgb(120, 170, 210));
                p.Rect(40, 82, 4, 6, Rgb(120, 170, 210));
                p.Ring(68, 74, 6f, Ink, 1f);
                p.Ring(82, 74, 6f, Ink, 1f);
                p.Rect(73, 74, 4, 1, Ink);
            });
            Poster("poster_waste", 104, 120, paper, Rgb(130, 60, 40), "의료폐기물 분리", new[] { "손상성은 노란 통", "혈액 묻은 것은 붉은 통" }, p =>
            {
                p.Rect(22, 50, 18, 26, Rgb(214, 182, 54));
                p.Rect(22, 72, 18, 4, Rgb(170, 40, 36));
                p.Rect(62, 50, 20, 28, Rgb(170, 60, 40));
                p.Rect(62, 74, 20, 4, Rgb(140, 46, 32));
            });
            Poster("poster_staff", 88, 112, Rgb(206, 214, 222), Rgb(44, 72, 120), "이달의 친절 직원", new[] { "외래 간호팀" }, p =>
            {
                p.Rect(22, 30, 44, 52, Rgb(170, 176, 180));
                p.Disc(44, 64, 10f, Rgb(120, 104, 90));
                p.Rect(30, 30, 28, 22, Rgb(60, 80, 120));
                // 얼굴이 볼펜으로 긁혀 있다
                for (int i = 0; i < 9; i++) p.Line(36 + i, 72 - i % 3, 50 - i % 4, 56 + i, Rgb(30, 30, 60), 0.8f);
            });

            // 게시판: 코르크판에 꽂힌 종이들
            var b = new PixelCanvas(112, 72, 7501);
            b.Fill(Rgb(150, 112, 70));
            b.Mottle(0.1f, 4);
            b.Noise(0.06f);
            for (int i = 0; i < 9; i++)
            {
                int pw = b.Rand(18, 30), ph = b.Rand(20, 34), x = b.Rand(4, 112 - pw - 4), y = b.Rand(4, 72 - ph - 4);
                Color32 sheet = Pick(b, new[] { Rgb(230, 226, 212), Rgb(226, 214, 160), Rgb(206, 220, 226), Rgb(236, 236, 230) });
                b.Rect(x + 1, y - 1, pw, ph, Rgb(90, 66, 40));
                b.Rect(x, y, pw, ph, sheet);
                for (int l = 0; l < ph / 4 - 1; l++) b.Rect(x + 3, y + ph - 6 - l * 4, pw - 6 - b.Rand(0, 8), 1, Rgb(110, 106, 100));
                b.Disc(x + pw / 2f, y + ph - 2f, 1.5f, Pick(b, new[] { Rgb(200, 40, 40), Rgb(40, 90, 180), Rgb(220, 190, 40) }));
            }
            b.Frame(0, 0, 112, 72, Rgb(96, 70, 44));
            b.Frame(1, 1, 110, 70, Rgb(120, 90, 56));
            Save(b, "bulletin");

            // 액자 그림 둘: 산과 호수, 꽃
            b = new PixelCanvas(64, 48, 7502);
            b.Fill(Rgb(120, 150, 170));
            for (int y = 18; y < 44; y++) b.Rect(0, y, 64, 1, Tint(Rgb(150, 170, 186), 1f + (y - 18) * 0.008f));
            for (int x = 0; x < 64; x++)
            {
                int m = 18 + (int)(Mathf.Abs(Mathf.Sin(x * 0.09f)) * 14 + Mathf.Sin(x * 0.3f) * 2);
                b.Rect(x, 14, 1, m - 14, Rgb(80, 96, 100));
                if (m > 28) b.Rect(x, m - 3, 1, 3, Rgb(220, 224, 226));
            }
            b.Rect(0, 4, 64, 10, Rgb(70, 100, 120));
            b.Rect(0, 0, 64, 4, Rgb(70, 90, 56));
            b.Frame(0, 0, 64, 48, Rgb(96, 74, 46));
            b.Frame(1, 1, 62, 46, Rgb(140, 110, 66));
            b.Noise(0.03f);
            Save(b, "frame_lake");
            b = new PixelCanvas(48, 56, 7503);
            b.Fill(Rgb(206, 200, 180));
            b.Rect(18, 6, 12, 16, Rgb(110, 130, 140));
            for (int i = 0; i < 7; i++)
            {
                int x = 12 + b.Rand(0, 24), y = 30 + b.Rand(0, 16);
                b.Line(24, 20, x, y, Rgb(70, 96, 54));
                b.Disc(x, y, 3f, Pick(b, new[] { Rgb(190, 80, 80), Rgb(220, 190, 90), Rgb(200, 120, 140), Rgb(236, 236, 226) }));
            }
            b.Frame(0, 0, 48, 56, Rgb(60, 50, 40));
            b.Frame(1, 1, 46, 54, Rgb(200, 190, 160));
            b.Noise(0.03f);
            Save(b, "frame_flower");

            // 손 소독제, 벽 전화, 소화기함, 자동심장충격기함, 구급함
            b = new PixelCanvas(16, 28, 7504);
            b.Fill(Clear);
            b.Rect(2, 4, 12, 22, Rgb(222, 222, 216));
            b.Rect(4, 10, 8, 10, Rgb(140, 190, 210));
            b.Rect(6, 0, 4, 4, Rgb(150, 152, 150));
            Save(b, "sanitizer");
            b = new PixelCanvas(20, 32, 7505);
            b.Fill(Clear);
            b.Rect(2, 0, 16, 30, Rgb(200, 196, 184));
            b.Rect(5, 22, 10, 6, Rgb(60, 62, 62));
            for (int i = 0; i < 9; i++) b.Rect(5 + i % 3 * 4, 6 + i / 3 * 4, 2, 2, Rgb(90, 92, 90));
            b.Line(1, 28, 0, 10, Rgb(40, 40, 40));
            Save(b, "phone_wall");
            b = new PixelCanvas(28, 52, 7506);
            b.Fill(Rgb(170, 40, 36));
            b.Rect(3, 3, 22, 38, Rgb(150, 180, 190));
            b.Rect(10, 8, 8, 26, Rgb(190, 40, 34));
            b.Rect(12, 34, 4, 4, Ink);
            HangulText.Centered(b, 14, 41, "소화기", White);
            Save(b, "extinguisher_box");
            b = new PixelCanvas(32, 36, 7507);
            b.Fill(Rgb(40, 130, 80));
            b.Rect(3, 3, 26, 22, Rgb(220, 226, 220));
            b.Disc(16, 14, 7f, Rgb(190, 40, 40));
            b.Line(13, 18, 17, 13, White);
            b.Line(17, 13, 15, 11, White);
            b.Line(15, 11, 19, 7, White);
            b.Text(6, 28, "AED", White);
            Save(b, "aed_box");
            b = new PixelCanvas(28, 24, 7508);
            b.Fill(Rgb(226, 224, 216));
            b.Rect(11, 5, 6, 14, Rgb(180, 40, 36));
            b.Rect(7, 9, 14, 6, Rgb(180, 40, 36));
            b.Frame(0, 0, 28, 24, Rgb(150, 148, 140));
            Save(b, "first_aid");

            // 흰 칠판: 지워지다 만 글씨
            b = new PixelCanvas(96, 56, 7509);
            b.Fill(Rgb(226, 228, 224));
            b.Frame(0, 0, 96, 56, Rgb(170, 172, 168));
            b.Rect(0, 0, 96, 3, Rgb(150, 152, 148));
            HangulText.Draw(b, 6, 40, "이번 주 당직", Rgb(40, 70, 140), 0.85f);
            for (int l = 0; l < 4; l++) b.Rect(8, 32 - l * 7, b.Rand(30, 70), 1, Rgb(60, 60, 70));
            b.RectBlend(40, 10, 40, 24, Rgb(226, 228, 224), 0.75f);
            b.Line(70, 36, 90, 20, Rgb(170, 40, 40), 0.8f);
            Save(b, "whiteboard_duty");
        }

        #endregion

        #region 핏자국 (지하)

        private static void BloodArt()
        {
            Color32 dark = Rgb(72, 8, 8), mid = Rgb(104, 14, 12), wet = Rgb(130, 22, 18);

            // 고인 피
            var p = new PixelCanvas(64, 48, 7601);
            p.Fill(Clear);
            for (int i = 0; i < 9; i++)
            {
                float x = 32 + (p.Rand() - 0.5f) * 30, y = 24 + (p.Rand() - 0.5f) * 18, r = 5 + p.Rand() * 9;
                p.Disc(x, y, r + 1.2f, dark);
            }
            for (int y = 0; y < 48; y++)
            for (int x = 0; x < 64; x++)
                if (p.Get(x, y).a > 0 && p.Rand() < 0.9f) p.Set(x, y, Tint(mid, 0.85f + p.Rand() * 0.25f));
            p.Disc(26, 28, 3f, wet);
            p.Set(24, 30, Rgb(180, 70, 60));
            p.Set(25, 30, Rgb(160, 50, 44));
            for (int i = 0; i < 14; i++) p.Disc(p.Rand(2, 62), p.Rand(2, 46), 0.8f + p.Rand(), dark);
            Save(p, "blood_pool");

            // 튀어 흐른 피 (벽)
            p = new PixelCanvas(48, 56, 7602);
            p.Fill(Clear);
            p.Disc(24, 36, 6f, mid);
            for (int i = 0; i < 26; i++)
            {
                float a = p.Rand() * Mathf.PI * 2f, d = 6 + p.Rand() * 16;
                p.Disc(24 + Mathf.Cos(a) * d, 36 + Mathf.Sin(a) * d * 0.8f, 0.6f + p.Rand() * 1.6f, p.Rand() < 0.5f ? mid : dark);
            }
            for (int i = 0; i < 6; i++)
            {
                int x = 18 + p.Rand(0, 13), len = p.Rand(10, 34);
                for (int k = 0; k < len; k++) p.Set(x, 32 - k, Tint(mid, 1f - k / (float)len * 0.3f));
                p.Set(x, 32 - len, dark);
            }
            Save(p, "blood_splat");

            // 손으로 문지른 자국 (벽)
            p = new PixelCanvas(72, 28, 7603);
            p.Fill(Clear);
            for (int f = 0; f < 4; f++)
            {
                int y0 = 8 + f * 4;
                for (int x = 0; x < 64; x++)
                {
                    float fade = 1f - x / 70f;
                    if (p.Rand() > fade + 0.1f) continue;
                    int y = y0 + (int)(Mathf.Sin(x * 0.08f + f) * 2);
                    p.Set(x + 4, y, Rgb(mid.r, mid.g, mid.b, (byte)(255 * Mathf.Clamp01(fade + 0.2f))));
                    if (p.Rand() < 0.4f) p.Set(x + 4, y + 1, Rgb(dark.r, dark.g, dark.b, (byte)(200 * fade)));
                }
            }
            p.Disc(8, 14, 5f, mid);
            for (int i = 0; i < 4; i++)
            {
                int x = 6 + p.Rand(0, 20), len = p.Rand(5, 10);
                for (int k = 0; k < len; k++) p.Set(x, 8 - k, mid);
            }
            Save(p, "blood_smear");

            // 핏빛 발자국 줄 (바닥)
            p = new PixelCanvas(32, 96, 7604);
            p.Fill(Clear);
            for (int s = 0; s < 6; s++)
            {
                float fade = 1f - s * 0.14f;
                int x = s % 2 == 0 ? 8 : 18, y = 4 + s * 15;
                Color32 c = Rgb(mid.r, mid.g, mid.b, (byte)(255 * fade));
                for (int j = 0; j < 7; j++) p.Rect(x + (j > 5 ? 1 : 0), y + j, 5 - (j > 5 ? 1 : 0), 1, c);
                p.Rect(x + 1, y + 8, 4, 3, c);
                for (int k = 0; k < 3; k++) if (p.Rand() > fade) p.Set(x + p.Rand(0, 5), y + p.Rand(0, 10), Clear);
            }
            Save(p, "blood_steps");

            // 흩어진 핏방울 (바닥)
            p = new PixelCanvas(48, 48, 7605);
            p.Fill(Clear);
            for (int i = 0; i < 30; i++)
            {
                float a = p.Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(p.Rand()) * 20f;
                p.Disc(24 + Mathf.Cos(a) * d, 24 + Mathf.Sin(a) * d, 0.6f + p.Rand() * 1.8f, p.Rand() < 0.4f ? dark : mid);
            }
            Save(p, "blood_drops");

            // 길게 끌린 자국 (바닥)
            p = new PixelCanvas(28, 112, 7606);
            p.Fill(Clear);
            for (int y = 0; y < 112; y++)
            {
                float t = y / 111f;
                int half = (int)Mathf.Lerp(9, 3, t) + (int)(Mathf.Sin(y * 0.3f) * 1.2f);
                int cx = 14 + (int)(Mathf.Sin(y * 0.05f) * 3);
                for (int x = cx - half; x <= cx + half; x++)
                {
                    if (p.Rand() > 1f - t * 0.55f) continue;
                    bool edge = x == cx - half || x == cx + half;
                    p.Set(x, y, edge ? dark : Tint(mid, 0.85f + p.Rand() * 0.3f));
                }
            }
            Save(p, "blood_drag");
        }

        #endregion
    }
}
