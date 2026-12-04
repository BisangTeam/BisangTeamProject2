using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class ClaudeGameBuilder
    {
        internal static readonly List<(string path, bool repeat)> PendingTextures = new();

        internal const string TexRoot = "Assets/Hyunwoo/ClaudeGame/Textures/";
        internal const string PropDir = TexRoot + "Props/";
        internal const string SurfaceDir = TexRoot + "Surfaces/";
        internal const string MonsterDir = TexRoot + "Monster/";

        private static readonly Color32 PaintTeal = new(86, 104, 100, 255);
        private static readonly Color32 PaintLight = new(122, 140, 134, 255);
        private static readonly Color32 SteelDark = new(46, 54, 54, 255);
        private static readonly Color32 Steel = new(98, 106, 108, 255);
        private static readonly Color32 DeskGreen = new(96, 110, 100, 255);
        private static readonly Color32 Laminate = new(168, 158, 132, 255);
        private static readonly Color32 Rust = new(122, 74, 46, 255);
        private static readonly Color32 RustDark = new(80, 48, 32, 255);
        private static readonly Color32 Black = new(18, 22, 22, 255);
        private static readonly Color32 PaperWhite = new(214, 208, 190, 255);
        private static readonly Color32 InkGray = new(86, 84, 78, 255);
        private static readonly Color32 DriedBlood = new(92, 12, 16, 255);
        private static readonly Color32 LedRed = new(206, 44, 38, 255);
        private static readonly Color32 LedGreen = new(111, 211, 154, 255);
        private static readonly Color32 AmberLamp = new(217, 164, 65, 255);

        internal static void BuildTextures()
        {
            PendingTextures.Clear();
            Lockers();
            Desks();
            Storage();
            Seating();
            MachineFaces();
            ConsoleFaces();
            Breakers();
            SmallProps();
            Papers();
            Decals();
            Gates();
            Surfaces();
            MonsterFrames();
            // 사진이 있는 가구 앞면은 사진으로 바꾼다 (그림 방침: 실사 로우폴리, AGENTS.md)
            IntroBuilder.PropPhotoFronts();
            ImportPending();
        }

        #region 소품

        private static void Lockers()
        {
            var p = new PixelCanvas(32, 64, 101);
            p.Fill(PaintTeal);
            p.Mottle(0.06f, 8);
            p.Noise(0.035f);
            p.VGradient(0.9f, 1.05f);
            p.Frame(0, 0, 32, 64, SteelDark);
            p.Bevel(1, 1, 30, 62);
            // 위아래 환기구. 틈은 투명해서 숨어 있을 때 밖이 보인다.
            foreach (int y in new[] { 44, 47, 50, 53, 56 }) Slit(p, 7, y, 18);
            foreach (int y in new[] { 6, 9 }) Slit(p, 7, y, 18);
            // 이름표
            p.Rect(10, 36, 12, 5, SteelDark);
            p.Rect(11, 37, 10, 3, PaperWhite);
            p.Line(12, 38, 17, 38, InkGray, 0.8f);
            // 손잡이와 자물쇠 구멍
            p.Rect(24, 25, 3, 9, SteelDark);
            p.Rect(24, 33, 3, 1, PaintLight);
            p.Set(25, 28, Black);
            for (int i = 0; i < 4; i++) p.Drip(p.Rand(9, 24), 42, p.Rand(4, 12), Rust, 0.45f);
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(3, 29), 14, p.Rand(3, 10), RustDark, 0.5f);
            Dents(p, 4);
            p.Scratches(10, 0.25f);
            p.Save(PropDir + "locker_front.png", false);

            p = new PixelCanvas(32, 64, 102);
            p.Fill(PaintTeal);
            p.Mottle(0.07f, 8);
            p.Noise(0.035f);
            p.VGradient(0.86f, 1f);
            p.Bevel(0, 0, 32, 64, 1.1f, 0.75f);
            for (int i = 0; i < 5; i++) p.Drip(p.Rand(2, 30), p.Rand(10, 24), p.Rand(4, 14), Rust, 0.4f);
            p.Scratches(14, 0.2f);
            p.Save(PropDir + "locker_side.png", false);

            p = new PixelCanvas(16, 16, 103);
            p.Fill(new Color32(80, 86, 86, 255));
            p.Mottle(0.12f, 4);
            p.Noise(0.06f);
            p.Save(PropDir + "metal_top.png", true);

            p = new PixelCanvas(16, 16, 104);
            p.Fill(new Color32(52, 58, 60, 255));
            p.Mottle(0.1f, 4);
            p.Noise(0.05f);
            p.Save(PropDir + "metal_dark.png", true);

            LockerInterior();
        }

        // 사물함 안에 숨었을 때 보이는 문 안쪽과 안벽 (CabinetHideMotion / LockerDoorRig).
        // 문 안쪽은 눈앞 13cm 남짓에서 보므로 바깥 앞면(32x64)보다 촘촘하게 그린다. 128x544가 문 크기(0.42 x 1.79m)와 같은 비율이다.
        // 왼쪽(x=0)이 안에서 봤을 때 왼쪽 = 바깥 손잡이 쪽, 오른쪽이 경첩 쪽. 눈높이는 y 300 근처이고 y 245~357 정도가 화면에 든다.
        // 밖은 보이지 않는다. 빛은 문 가장자리 틈과 열쇠 구멍으로만 가늘게 샌다.
        internal static void LockerInterior()
        {
            const int w = 128, h = 544;
            // 바깥 앞면 텍스처 한 칸이 안쪽 몇 칸인지 (좌우는 거울처럼 뒤집힌다)
            const float row = h / 64f;
            // 화면에서 조명·팔레트를 거치면 한 단계 어두워진다. 바깥 칠(PaintTeal)보다 조금만 어둡게 둬야 면으로 읽힌다.
            var inner = new Color32(72, 86, 82, 255);
            var flange = new Color32(84, 99, 95, 255);
            var shadow = new Color32(32, 38, 38, 255);
            var seam = new Color32(246, 240, 214, 255);
            var bare = new Color32(146, 154, 148, 255);

            var p = new PixelCanvas(w, h, 111);
            p.Fill(inner);
            p.Mottle(0.12f, 18);
            p.Mottle(0.06f, 5);
            p.Noise(0.04f);
            p.VGradient(0.78f, 1f);

            // 문 둘레를 접어 만든 테두리
            p.Rect(0, 0, 6, h, flange);
            p.Rect(w - 6, 0, 6, h, flange);
            p.Rect(0, 0, w, 6, flange);
            p.Rect(0, h - 6, w, 6, flange);
            p.Bevel(6, 6, w - 12, h - 12, 0.75f, 1.2f);
            for (int y = 14; y < h - 10; y += 34)
            {
                p.Set(3, y, Mul(flange, 1.3f));
                p.Set(w - 4, y, Mul(flange, 1.3f));
            }

            // 위아래 환기구 자리. 안에서는 눈높이보다 높거나 낮아 보이지 않고, 밖에서 틈으로 들여다보면 어둡게 보인다.
            foreach (int outerY in new[] { 44, 47, 50, 53, 56, 6, 9 })
            {
                int y0 = Mathf.FloorToInt(outerY * row), y1 = Mathf.CeilToInt((outerY + 2) * row);
                p.Rect(28, y0, 72, y1 - y0, new Color32(14, 16, 16, 255));
                p.Rect(28, y1, 72, 2, Mul(inner, 1.35f));
                p.Rect(28, y0 - 1, 72, 1, shadow);
            }
            for (int i = 0; i < 6; i++) p.Drip(p.Rand(30, 98), 372, p.Rand(10, 34), Rust, 0.32f);

            // 가운데 세로 보강대 (환기구 사이)
            p.Rect(58, 104, 12, 262, Mul(inner, 1.12f));
            for (int y = 104; y < 366; y++)
            {
                p.Scale(58, y, 1.3f);
                p.Scale(59, y, 1.12f);
                p.Scale(68, y, 0.72f);
                p.Scale(69, y, 0.55f);
                p.Scale(63, y, 0.9f);
            }
            for (int y = 114; y < 366; y += 38)
            {
                p.Set(60, y, Mul(inner, 1.45f));
                p.Set(67, y, Mul(inner, 1.45f));
            }

            // 손잡이를 위아래로 걸어 잠그는 막대와 고정쇠
            p.Rect(12, 36, 4, 470, new Color32(46, 52, 52, 255));
            for (int y = 36; y < 506; y++) p.Scale(12, y, 1.4f);
            foreach (int y in new[] { 96, 330, 468 })
            {
                p.Rect(8, y, 13, 8, Mul(flange, 1.1f));
                p.Bevel(8, y, 13, 8);
                p.Set(10, y + 4, shadow);
                p.Set(18, y + 4, shadow);
            }

            // 손잡이 뒤쪽 뭉치. 바깥 손잡이(x 24~27, y 25~34)의 뒷면 자리다.
            p.Rect(17, 212, 19, 78, new Color32(44, 52, 51, 255));
            p.Bevel(17, 212, 19, 78, 1.35f, 0.6f);
            p.Line(20, 270, 32, 252, Mul(flange, 1.15f));
            p.Line(20, 271, 32, 253, shadow);
            p.Disc(26.5f, 242.5f, 4.2f, new Color32(54, 60, 60, 255));
            p.Ring(26.5f, 242.5f, 4.2f, Mul(flange, 1.3f), 0.8f);
            // 열쇠 구멍으로 새는 빛
            p.Set(26, 242, seam);
            p.Set(26, 243, Mul(seam, 0.8f));
            p.Blend(27, 242, seam, 0.25f);
            p.Blend(25, 243, seam, 0.2f);
            p.Set(19, 216, Mul(flange, 1.3f));
            p.Set(33, 216, Mul(flange, 1.3f));
            p.Set(19, 286, Mul(flange, 1.3f));
            p.Set(33, 286, Mul(flange, 1.3f));

            // 이름표를 붙든 리벳 (바깥 이름표 x 10~21, y 36~40의 뒷면)
            foreach (var (x, y) in new[] { (46, 312), (46, 341), (84, 312), (84, 341) })
            {
                p.Rect(x, y, 3, 3, Mul(flange, 1.2f));
                p.Set(x, y + 2, Mul(flange, 1.5f));
                p.Set(x + 2, y, shadow);
            }

            // 안에서 긁은 손톱 자국. 눈높이 오른쪽.
            for (int k = 0; k < 4; k++)
            {
                int x0 = 79 + k * 4 + p.Rand(0, 2);
                int top = 334 - p.Rand(0, 8), length = 46 + p.Rand(0, 22);
                for (int i = 0; i < length; i++)
                {
                    if (p.Rand() < 0.08f) continue;
                    int x = x0 + Mathf.RoundToInt(Mathf.Sin(i * 0.05f + k) * 1.6f + i * 0.06f);
                    p.Blend(x, top - i, bare, 0.55f * (1f - i / (float)length * 0.5f));
                }
            }
            p.Scratches(26, 0.18f);
            Dents(p, 6);
            for (int i = 0; i < 4; i++) p.Stain(p.Rand(10, 118), p.Rand(10, 60), p.Rand(4, 9), RustDark, 0.3f);

            // 문틈으로 새는 빛. 손잡이 쪽(왼쪽)은 틈이 넓고, 경첩 쪽은 좁고 경첩마다 끊긴다.
            for (int y = 0; y < h; y++)
            {
                float flicker = 0.78f + 0.22f * Mathf.PerlinNoise(0.3f, y * 0.045f);
                bool latch = y >= 228 && y < 264;
                bool knuckle = y is >= 64 and < 90 or >= 262 and < 288 or >= 452 and < 478;
                if (!latch)
                {
                    p.Set(0, y, Mul(seam, flicker));
                    p.Blend(1, y, seam, 0.45f * flicker);
                    p.Blend(2, y, seam, 0.14f * flicker);
                }
                if (!knuckle)
                {
                    p.Set(w - 1, y, Mul(seam, 0.86f * flicker));
                    p.Blend(w - 2, y, seam, 0.3f * flicker);
                }
                else p.Set(w - 1, y, shadow);
            }
            p.Save(PropDir + "locker_door_inner.png", false);

            // 안벽(양옆·뒤). 빛이 들지 않아 어둡다. 위쪽에 모자 선반 단이 있다.
            p = new PixelCanvas(32, 64, 112);
            p.Fill(new Color32(54, 65, 62, 255));
            p.Mottle(0.1f, 6);
            p.Noise(0.05f);
            p.VGradient(0.72f, 1f);
            p.Rect(0, 55, 32, 2, new Color32(76, 88, 85, 255));
            p.Rect(0, 54, 32, 1, shadow);
            for (int y = 4; y < 52; y += 10)
            {
                p.Set(2, y, new Color32(72, 84, 80, 255));
                p.Set(29, y, new Color32(72, 84, 80, 255));
            }
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(3, 29), 53, p.Rand(6, 16), RustDark, 0.35f);
            p.Save(PropDir + "locker_inner_wall.png", false);
        }

        private static Color32 Mul(Color32 c, float k) =>
            new((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        private static void Slit(PixelCanvas p, int x, int y, int width)
        {
            p.Rect(x, y - 1, width, 1, SteelDark);
            p.Clear(x, y, width, 2);
            p.Rect(x, y + 2, width, 1, PaintLight);
        }

        private static void Dents(PixelCanvas p, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int x = p.Rand(3, p.W - 4), y = p.Rand(3, p.H - 4);
                p.Scale(x, y, 1.2f);
                p.Scale(x + 1, y, 1.15f);
                p.Scale(x, y - 1, 0.8f);
                p.Scale(x + 1, y - 1, 0.75f);
            }
        }

        private static void Desks()
        {
            var p = new PixelCanvas(64, 32, 201);
            p.Fill(Laminate);
            for (int y = 0; y < 32; y++)
            {
                float k = 1f + 0.025f * Mathf.Sin(y * 1.7f) + (p.Rand() - 0.5f) * 0.02f;
                for (int x = 0; x < 64; x++) p.Scale(x, y, k);
            }
            p.Noise(0.025f);
            p.RectBlend(8, 10, 18, 12, new Color32(190, 182, 156, 255), 0.4f);
            p.Ring(46, 20, 4f, new Color32(110, 80, 52, 255), 0.6f);
            p.Ring(49, 18, 3.5f, new Color32(110, 80, 52, 255), 0.3f);
            p.Line(14, 6, 21, 8, new Color32(48, 58, 92, 255), 0.5f);
            p.Line(30, 25, 33, 24, new Color32(48, 58, 92, 255), 0.45f);
            p.Stain(56, 7, 2.5f, new Color32(60, 46, 34, 255), 0.35f);
            p.Frame(0, 0, 64, 32, new Color32(112, 104, 86, 255));
            p.Save(PropDir + "desk_top.png", false);

            p = new PixelCanvas(16, 4, 202);
            p.Fill(new Color32(96, 88, 72, 255));
            p.Noise(0.05f);
            p.Rect(0, 3, 16, 1, new Color32(130, 120, 98, 255));
            p.Save(PropDir + "desk_edge.png", true);

            p = new PixelCanvas(32, 56, 203);
            p.Fill(DeskGreen);
            p.Mottle(0.05f, 8);
            p.Noise(0.03f);
            p.Bevel(0, 0, 32, 56);
            foreach (int y in new[] { 18, 37 }) { p.Rect(1, y, 30, 1, SteelDark); p.Rect(1, y + 1, 30, 1, PaintLight); }
            foreach (int y in new[] { 9, 27, 46 })
            {
                p.Rect(12, y, 8, 2, SteelDark);
                p.Rect(12, y + 2, 8, 1, new Color32(150, 158, 150, 255));
            }
            p.Rect(13, 50, 6, 3, PaperWhite);
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(3, 29), 8, p.Rand(3, 7), Rust, 0.35f);
            p.Scratches(8, 0.25f);
            p.Save(PropDir + "desk_drawers.png", false);

            p = new PixelCanvas(32, 32, 204);
            p.Fill(DeskGreen);
            p.Mottle(0.06f, 8);
            p.Noise(0.03f);
            p.VGradient(0.85f, 1f);
            p.Bevel(0, 0, 32, 32, 1.1f, 0.8f);
            p.Scratches(6, 0.2f);
            p.Save(PropDir + "desk_side.png", false);
        }

        private static void Storage()
        {
            // 서류 캐비닛
            var p = new PixelCanvas(24, 64, 301);
            p.Fill(new Color32(146, 142, 128, 255));
            p.Mottle(0.05f, 6);
            p.Noise(0.03f);
            p.Bevel(0, 0, 24, 64);
            for (int i = 0; i < 4; i++)
            {
                int y = 2 + i * 15;
                p.Frame(1, y, 22, 14, new Color32(92, 90, 82, 255));
                p.Rect(8, y + 9, 8, 3, new Color32(92, 90, 82, 255));
                p.Rect(9, y + 10, 6, 1, PaperWhite);
                p.Rect(9, y + 4, 6, 2, SteelDark);
                p.Rect(9, y + 6, 6, 1, new Color32(178, 174, 160, 255));
            }
            p.Rect(2, 60, 20, 1, Black);
            p.Drip(5, 30, 8, Rust, 0.3f);
            p.Scratches(8, 0.2f);
            p.Save(PropDir + "cabinet_front.png", false);

            // 열린 선반. 안쪽은 어둡고 바인더·상자가 서 있다.
            p = new PixelCanvas(48, 96, 302);
            p.Fill(new Color32(24, 28, 28, 255));
            p.Mottle(0.2f, 6);
            int[] shelves = { 2, 21, 40, 59, 78 };
            Color32[] spines =
            {
                new(104, 52, 46, 255), new(58, 74, 98, 255), new(150, 138, 104, 255), new(70, 92, 70, 255),
                new(128, 116, 92, 255), new(88, 88, 96, 255), new(160, 150, 126, 255)
            };
            foreach (int shelf in shelves)
            {
                int x = 3;
                while (x < 44)
                {
                    float roll = p.Rand();
                    if (roll < 0.12f) { x += p.Rand(2, 6); continue; }
                    if (roll < 0.28f)
                    {
                        int bw = p.Rand(7, 11), bh = p.Rand(6, 10);
                        if (x + bw > 45) break;
                        p.Rect(x, shelf + 2, bw, bh, new Color32(150, 118, 80, 255));
                        p.Bevel(x, shelf + 2, bw, bh, 1.15f, 0.75f);
                        p.Rect(x + 1, shelf + bh - 1, bw - 2, 1, new Color32(120, 92, 62, 255));
                        x += bw + 1;
                        continue;
                    }
                    int w = p.Rand(3, 5), h = p.Rand(11, 16);
                    Color32 spine = spines[p.Rand(0, spines.Length)];
                    bool lean = p.Rand() < 0.2f;
                    for (int j = 0; j < h; j++)
                    {
                        int dx = lean ? j * 2 / h : 0;
                        p.Rect(x + dx, shelf + 2 + j, w, 1, spine);
                    }
                    p.Rect(x, shelf + 2 + h / 2, w, 2, new Color32(206, 198, 174, 255));
                    p.Rect(x + w - 1, shelf + 2, 1, h, new Color32((byte)(spine.r * 0.6f), (byte)(spine.g * 0.6f), (byte)(spine.b * 0.6f), 255));
                    x += w + (lean ? 2 : 0);
                }
            }
            p.Noise(0.04f);
            foreach (int shelf in shelves)
            {
                p.Rect(0, shelf, 48, 2, new Color32(112, 118, 118, 255));
                p.Rect(0, shelf, 48, 1, new Color32(66, 72, 72, 255));
            }
            p.Rect(0, 94, 48, 2, new Color32(112, 118, 118, 255));
            p.Rect(0, 0, 2, 96, new Color32(96, 102, 102, 255));
            p.Rect(46, 0, 2, 96, new Color32(80, 86, 86, 255));
            p.Save(PropDir + "shelf_front.png", false);

            p = new PixelCanvas(16, 64, 303);
            p.Fill(new Color32(92, 98, 98, 255));
            p.Noise(0.04f);
            for (int y = 3; y < 64; y += 4) p.Set(8, y, Black);
            p.Bevel(0, 0, 16, 64);
            p.Save(PropDir + "shelf_side.png", false);

            // 골판지 상자
            p = new PixelCanvas(32, 32, 304);
            p.Fill(new Color32(158, 124, 84, 255));
            p.Mottle(0.06f, 6);
            p.Noise(0.03f);
            p.Rect(0, 27, 32, 1, new Color32(118, 90, 58, 255));
            p.RectBlend(0, 14, 32, 5, new Color32(196, 176, 130, 255), 0.55f);
            p.Text(4, 5, "UP", new Color32(60, 44, 30, 255), 0.8f);
            p.Rect(18, 4, 9, 6, new Color32(150, 50, 40, 255));
            p.Stain(24, 22, 4f, new Color32(96, 70, 44, 255), 0.4f);
            p.Bevel(0, 0, 32, 32, 1.08f, 0.8f);
            p.Save(PropDir + "crate.png", false);

            p = new PixelCanvas(32, 32, 305);
            p.Fill(new Color32(150, 116, 78, 255));
            p.Mottle(0.06f, 6);
            p.Noise(0.03f);
            p.RectBlend(0, 14, 32, 5, new Color32(196, 176, 130, 255), 0.5f);
            p.Bevel(0, 0, 32, 32, 1.08f, 0.8f);
            p.Save(PropDir + "crate_side.png", false);

            p = new PixelCanvas(32, 32, 306);
            p.Fill(new Color32(168, 132, 90, 255));
            p.Noise(0.04f);
            p.Rect(15, 0, 2, 32, new Color32(110, 84, 54, 255));
            p.RectBlend(13, 0, 6, 32, new Color32(204, 186, 140, 255), 0.45f);
            p.Save(PropDir + "crate_top.png", false);
        }

        private static void Seating()
        {
            Color32 vinyl = new(72, 92, 110, 255);
            Color32 foam = new(196, 184, 132, 255);

            var p = new PixelCanvas(16, 16, 401);
            p.Fill(vinyl);
            p.Mottle(0.08f, 4);
            p.Noise(0.04f);
            p.Bevel(0, 0, 16, 16, 1.15f, 0.75f);
            p.Rect(4, 7, 5, 2, foam);
            p.Set(6, 9, foam);
            p.Save(PropDir + "chair_seat.png", false);

            p = new PixelCanvas(32, 24, 402);
            p.Fill(vinyl);
            p.Mottle(0.08f, 6);
            p.Noise(0.04f);
            p.Rect(0, 11, 32, 1, new Color32(50, 64, 78, 255));
            p.Bevel(0, 0, 32, 24, 1.15f, 0.75f);
            p.Rect(20, 15, 4, 3, foam);
            p.Line(19, 18, 23, 14, new Color32(40, 50, 60, 255), 0.7f);
            p.Save(PropDir + "chair_back.png", false);

            // 접수대 앞판(목재)
            Color32 wood = new(126, 94, 66, 255);
            p = new PixelCanvas(64, 28, 403);
            p.Fill(wood);
            for (int x = 0; x < 64; x++)
            {
                float k = 1f + 0.05f * Mathf.Sin(x * 0.9f + p.Rand()) ;
                for (int y = 0; y < 28; y++) p.Scale(x, y, k);
            }
            p.Noise(0.03f);
            for (int x = 0; x < 64; x += 16) p.Rect(x, 3, 1, 25, new Color32(72, 52, 36, 255));
            p.Rect(0, 0, 64, 3, new Color32(56, 44, 34, 255));
            p.Rect(0, 27, 64, 1, new Color32(160, 126, 92, 255));
            p.Rect(24, 12, 12, 9, PaperWhite);
            p.Line(26, 18, 33, 18, InkGray, 0.8f);
            p.Line(26, 16, 31, 16, InkGray, 0.7f);
            p.Line(26, 14, 32, 14, InkGray, 0.7f);
            p.Scratches(10, 0.25f);
            p.Save(PropDir + "counter_front.png", false);

            p = new PixelCanvas(16, 32, 404);
            p.Fill(wood);
            p.Noise(0.04f);
            p.VGradient(0.8f, 1f);
            p.Save(PropDir + "counter_side.png", false);
        }

        private static void MachineFaces()
        {
            MachineFront("machine_locked.png", false);
            MachineFront("machine_released.png", true);

            var p = new PixelCanvas(32, 64, 503);
            p.Fill(Steel);
            p.Mottle(0.06f, 8);
            p.Noise(0.03f);
            for (int x = 0; x < 32; x += 16) p.Rect(x, 0, 1, 64, SteelDark);
            for (int y = 4; y < 64; y += 10) { p.Set(3, y, SteelDark); p.Set(28, y, SteelDark); }
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(2, 30), p.Rand(20, 60), p.Rand(5, 14), Rust, 0.35f);
            p.Save(PropDir + "machine_side.png", false);

            p = new PixelCanvas(32, 84, 504);
            p.Fill(new Color32(104, 112, 106, 255));
            p.Mottle(0.05f, 8);
            p.Noise(0.03f);
            p.Bevel(0, 0, 32, 84);
            p.Rect(15, 2, 2, 80, SteelDark);
            p.Rect(4, 50, 9, 20, Black);
            for (int i = 0; i < 6; i++) p.Line(5 + i, 51, 6 + i, 68, new[] { LedRed, LedGreen, AmberLamp, PaintLight }[i % 4], 0.6f);
            p.Rect(19, 60, 8, 7, AmberLamp);
            p.Text(21, 61, "!", Black);
            p.Rect(12, 36, 2, 6, SteelDark);
            p.Rect(18, 36, 2, 6, SteelDark);
            p.Drip(8, 46, 10, Rust, 0.35f);
            p.Save(PropDir + "machine_cabinet.png", false);

            p = new PixelCanvas(16, 32, 505);
            p.Fill(new Color32(70, 74, 72, 255));
            for (int x = 0; x < 16; x++)
            {
                float k = 0.65f + 0.6f * Mathf.Sin(Mathf.PI * (x + 0.5f) / 16f);
                for (int y = 0; y < 32; y++) p.Scale(x, y, k);
            }
            p.Noise(0.05f);
            p.Rect(0, 0, 16, 2, SteelDark);
            p.Rect(0, 30, 16, 2, SteelDark);
            p.RectBlend(0, 14, 16, 2, Rust, 0.5f);
            p.Save(PropDir + "pipe.png", true);
        }

        private static void MachineFront(string file, bool released)
        {
            var p = new PixelCanvas(64, 92, released ? 502 : 501);
            p.Fill(new Color32(88, 96, 98, 255));
            p.Mottle(0.06f, 10);
            p.Noise(0.03f);
            p.Bevel(0, 0, 64, 92);
            for (int x = 3; x < 62; x += 6) { p.Set(x, 89, SteelDark); p.Set(x, 2, SteelDark); }
            for (int y = 6; y < 88; y += 6) { p.Set(2, y, SteelDark); p.Set(61, y, SteelDark); }

            // 명판
            p.Rect(8, 80, 48, 7, new Color32(170, 168, 150, 255));
            p.TextCentered(32, 81, "OUTPUT LIMIT", Black);

            // 계기 두 개
            Gauge(p, 20, 66, 8, released ? 0.82f : 0.12f);
            Gauge(p, 44, 66, 8, released ? 0.7f : 0.2f);

            // 상태 표시등
            for (int i = 0; i < 6; i++)
            {
                Color32 lamp = released ? LedGreen : (i < 4 ? LedRed : new Color32(70, 30, 28, 255));
                p.Rect(10 + i * 8, 52, 4, 3, lamp);
                if (released || i < 4) p.Set(10 + i * 8, 54, new Color32(255, 230, 220, 255));
            }
            p.Rect(14, 43, 36, 7, Black);
            p.TextCentered(32, 44, released ? "RELEASED" : "LOCKED", released ? LedGreen : LedRed);

            // 경고 줄무늬와 레버 하우징
            for (int x = 0; x < 64; x++)
            for (int y = 34; y < 39; y++)
                p.Set(x, y, (x + y) / 3 % 2 == 0 ? AmberLamp : Black);
            p.Rect(26, 18, 12, 14, SteelDark);
            p.Rect(30, released ? 27 : 20, 4, 4, new Color32(160, 46, 38, 255));
            p.Rect(31, 22, 2, 8, Black);

            // 아래 환기구
            for (int y = 5; y < 15; y += 2) p.Rect(6, y, 16, 1, Black);
            for (int y = 5; y < 15; y += 2) p.Rect(42, y, 16, 1, Black);
            for (int i = 0; i < 4; i++) p.Drip(p.Rand(4, 60), p.Rand(30, 78), p.Rand(6, 16), Rust, 0.35f);
            p.Scratches(12, 0.2f);
            p.Save(PropDir + file, false);
        }

        private static void Gauge(PixelCanvas p, int cx, int cy, int r, float value)
        {
            p.Disc(cx, cy, r + 1, SteelDark);
            p.Disc(cx, cy, r, new Color32(206, 200, 178, 255));
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.Lerp(200f, -20f, i / 6f) * Mathf.Deg2Rad;
                p.Set(cx + Mathf.RoundToInt(Mathf.Cos(a) * (r - 1)), cy + Mathf.RoundToInt(Mathf.Sin(a) * (r - 1)), Black);
            }
            float needle = Mathf.Lerp(200f, -20f, value) * Mathf.Deg2Rad;
            p.Line(cx, cy, cx + Mathf.RoundToInt(Mathf.Cos(needle) * (r - 2)), cy + Mathf.RoundToInt(Mathf.Sin(needle) * (r - 2)), LedRed);
            p.Set(cx, cy, Black);
        }

        private static void ConsoleFaces()
        {
            var p = new PixelCanvas(64, 28, 601);
            p.Fill(new Color32(82, 90, 92, 255));
            p.Mottle(0.05f, 8);
            p.Noise(0.03f);
            p.Bevel(0, 0, 64, 28);
            p.Rect(0, 0, 64, 3, SteelDark);
            for (int x = 6; x < 58; x += 4) p.Rect(x, 8, 2, 12, new Color32(40, 46, 48, 255));
            p.Rect(26, 22, 12, 3, PaperWhite);
            p.Scratches(8, 0.2f);
            p.Save(PropDir + "console_base.png", false);

            p = new PixelCanvas(16, 32, 602);
            p.Fill(new Color32(76, 84, 86, 255));
            p.Noise(0.04f);
            p.Bevel(0, 0, 16, 32);
            p.Save(PropDir + "console_side.png", false);

            p = new PixelCanvas(64, 24, 603);
            p.Fill(new Color32(70, 78, 80, 255));
            p.Noise(0.03f);
            p.Rect(6, 4, 22, 9, new Color32(40, 44, 46, 255));
            for (int y = 5; y < 12; y += 2)
            for (int x = 7; x < 27; x += 2) p.Set(x, y, new Color32(150, 152, 146, 255));
            for (int i = 0; i < 8; i++)
            {
                p.Rect(34 + i * 3, 15, 2, 4, SteelDark);
                p.Set(34 + i * 3, i % 3 == 0 ? 18 : 15, PaintLight);
            }
            p.Disc(40, 7, 2.5f, SteelDark);
            p.Disc(50, 7, 2.5f, SteelDark);
            p.Ring(58, 6, 2.5f, new Color32(110, 80, 52, 255), 0.6f);
            p.Save(PropDir + "console_top.png", false);

            ConsoleScreenFace("console_off.png", 0);
            ConsoleScreenFace("console_on.png", 1);
            ConsoleScreenFace("console_nocarrier.png", 2);
        }

        private static void ConsoleScreenFace(string file, int state)
        {
            var p = new PixelCanvas(64, 20, 610 + state);
            p.Fill(new Color32(58, 64, 66, 255));
            p.Noise(0.03f);
            p.Bevel(0, 0, 64, 20);
            string[][] lines =
            {
                new[] { "", "", "" },
                new[] { "SYNC", "EXT", "OK" },
                new[] { "NO", "LINK", "LOCL" }
            };
            for (int s = 0; s < 3; s++)
            {
                int x = 3 + s * 20;
                p.Rect(x, 3, 18, 14, Black);
                Color32 glass = state == 0 ? new Color32(22, 30, 28, 255) : state == 1 ? new Color32(18, 52, 36, 255) : new Color32(50, 22, 18, 255);
                p.Rect(x + 1, 4, 16, 12, glass);
                if (state == 0)
                {
                    p.Line(x + 3, 14, x + 8, 9, new Color32(60, 74, 70, 255), 0.6f);
                    continue;
                }
                Color32 ink = state == 1 ? LedGreen : AmberLamp;
                if (state == 2 && s == 1) ink = LedRed;
                p.TextCentered(x + 9, 8, lines[state][s], ink);
                for (int y = 4; y < 16; y += 2) p.RectBlend(x + 1, y, 16, 1, Black, 0.25f);
            }
            p.Save(PropDir + file, false);
        }

        private static void Breakers()
        {
            string[] labels = { "EMRG", "WARD", "", "COOL" };
            for (int n = 1; n <= 4; n++)
            {
                var p = new PixelCanvas(24, 40, 700 + n);
                p.Fill(new Color32(124, 128, 124, 255));
                p.Mottle(0.06f, 6);
                p.Noise(0.03f);
                p.Bevel(0, 0, 24, 40);
                p.Rect(10, 18, 4, 18, Black);
                p.Rect(10, 35, 4, 1, PaintLight);
                p.Rect(3, 3, 18, 12, new Color32(96, 100, 96, 255));
                p.TextCentered(12, 9, n.ToString(), Black);
                if (n == 3)
                {
                    // 라벨이 뜯겨 나간 자리
                    p.RectBlend(4, 3, 16, 5, PaperWhite, 0.5f);
                    for (int x = 4; x < 20; x++) p.Clear(x, 3 + (x * 7 % 3), 1, 1);
                    p.Line(5, 6, 9, 4, new Color32(150, 146, 130, 255), 0.7f);
                }
                else
                {
                    p.Rect(4, 3, 16, 5, PaperWhite);
                    p.TextCentered(12, 3, labels[n - 1], InkGray);
                }
                p.Drip(p.Rand(3, 21), 38, p.Rand(4, 9), Rust, 0.35f);
                p.Save(PropDir + "breaker_" + n + ".png", false);
            }

            var lever = new PixelCanvas(8, 8, 710);
            lever.Fill(new Color32(150, 40, 34, 255));
            lever.Noise(0.06f);
            lever.Bevel(0, 0, 8, 8, 1.3f, 0.6f);
            lever.Save(PropDir + "lever.png", false);
        }

        private static void SmallProps()
        {
            // 링거 팩: 반투명 비닐 안에 검붉은 액체
            var p = new PixelCanvas(16, 24, 801);
            p.Fill(new Color32(196, 206, 210, 90));
            p.Frame(0, 0, 16, 24, new Color32(200, 210, 214, 190));
            p.Rect(1, 1, 14, 12, new Color32(112, 18, 22, 225));
            p.Rect(1, 12, 14, 1, new Color32(150, 40, 44, 230));
            p.Rect(4, 15, 8, 5, new Color32(220, 214, 200, 230));
            p.Line(5, 18, 10, 18, InkGray, 0.8f);
            p.Clear(6, 22, 4, 2);
            p.Save(PropDir + "iv_bag.png", false);

            // 시트로 덮인 몸
            p = new PixelCanvas(32, 64, 802);
            p.Fill(new Color32(192, 192, 182, 255));
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 32; x++)
                p.Scale(x, y, 0.92f + 0.1f * Mathf.Sin((x + y * 0.6f) * 0.45f));
            p.Noise(0.03f);
            p.Stain(18, 40, 5f, DriedBlood, 0.55f);
            p.Stain(14, 36, 3f, DriedBlood, 0.4f);
            p.Stain(8, 12, 2.5f, new Color32(120, 100, 70, 255), 0.3f);
            p.Save(PropDir + "sheet_top.png", false);

            p = new PixelCanvas(32, 8, 803);
            p.Fill(new Color32(176, 176, 166, 255));
            p.Noise(0.04f);
            p.VGradient(0.75f, 1f);
            p.Save(PropDir + "sheet_side.png", true);

            // 병상 커튼
            p = new PixelCanvas(64, 64, 804);
            p.Fill(new Color32(164, 190, 176, 255));
            for (int x = 0; x < 64; x++)
            {
                float k = 0.86f + 0.16f * Mathf.Sin(x * 0.8f) + 0.04f * Mathf.Sin(x * 2.3f);
                for (int y = 0; y < 64; y++) p.Scale(x, y, k);
            }
            p.Noise(0.025f);
            p.RectBlend(0, 0, 64, 7, new Color32(96, 104, 92, 255), 0.45f);
            for (int x = 3; x < 64; x += 8) p.Set(x, 62, SteelDark);
            p.Stain(44, 10, 5f, new Color32(110, 96, 70, 255), 0.35f);
            p.Stain(15, 26, 3f, DriedBlood, 0.4f);
            p.Drip(15, 25, 10, DriedBlood, 0.35f);
            p.Save(PropDir + "curtain.png", false);

            p = new PixelCanvas(2, 2, 805);
            p.Fill(new Color32(0, 0, 0, 0));
            p.Save(PropDir + "clear.png", true);
        }

        private static void Papers()
        {
            var p = new PixelCanvas(24, 32, 901);
            p.Fill(PaperWhite);
            p.Noise(0.02f);
            for (int y = 26; y > 4; y -= 3) p.Line(3, y, 3 + p.Rand(10, 19), y, InkGray, 0.55f);
            p.Line(19, 31, 23, 27, new Color32(176, 170, 150, 255));
            p.Ring(16, 8, 3f, new Color32(140, 110, 70, 255), 0.4f);
            p.Save(PropDir + "paper_sheet.png", false);

            p = new PixelCanvas(24, 32, 902);
            p.Fill(PaperWhite);
            p.Noise(0.02f);
            p.Rect(2, 27, 20, 2, InkGray);
            for (int y = 6; y < 25; y += 4) p.Rect(2, y, 20, 1, new Color32(150, 146, 130, 255));
            p.Rect(8, 6, 1, 18, new Color32(150, 146, 130, 255));
            p.Ring(17, 7, 3.5f, new Color32(176, 40, 36, 255), 0.85f);
            p.Ring(17, 7, 2.5f, new Color32(176, 40, 36, 255), 0.6f);
            p.Save(PropDir + "paper_form.png", false);

            p = new PixelCanvas(20, 24, 903);
            p.Fill(new Color32(222, 208, 150, 255));
            p.Noise(0.03f);
            for (int x = 0; x < 20; x++) p.Clear(x, 23 - (x * 5 % 3), 1, 3);
            for (int y = 18; y > 3; y -= 3)
            {
                int x = 2;
                while (x < 16) { int len = p.Rand(2, 5); p.Line(x, y + p.Rand(0, 2), x + len, y, new Color32(52, 60, 86, 255), 0.8f); x += len + 2; }
            }
            p.Save(PropDir + "paper_memo.png", false);

            p = new PixelCanvas(24, 34, 904);
            p.Fill(new Color32(108, 80, 50, 255));
            p.Noise(0.04f);
            p.Rect(2, 2, 20, 26, PaperWhite);
            for (int y = 23; y > 4; y -= 3) p.Line(4, y, 4 + p.Rand(8, 16), y, InkGray, 0.55f);
            p.Rect(7, 27, 10, 5, new Color32(150, 154, 156, 255));
            p.Bevel(7, 27, 10, 5);
            p.Save(PropDir + "paper_clipboard.png", false);

            p = new PixelCanvas(28, 36, 905);
            p.Fill(new Color32(196, 164, 104, 255));
            p.Noise(0.03f);
            p.Rect(18, 32, 8, 4, new Color32(186, 154, 96, 255));
            p.Rect(2, 2, 24, 30, new Color32(204, 172, 112, 255));
            p.Rect(3, 30, 21, 2, PaperWhite);
            p.Rect(6, 20, 14, 5, PaperWhite);
            p.Line(7, 22, 18, 22, InkGray, 0.7f);
            p.Bevel(0, 0, 28, 32, 1.08f, 0.8f);
            p.Save(PropDir + "paper_folder.png", false);

            Texture2D news = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hyunwoo/Assets/hospital.png");
            if (news != null)
            {
                p = PixelCanvas.From(news, 36, 24);
                p.Save(PropDir + "paper_news.png", false);
            }
        }

        private static void Decals()
        {
            var p = new PixelCanvas(48, 48, 1001);
            p.Fill(new Color32(0, 0, 0, 0));
            p.Stain(24, 24, 13f, new Color32(84, 10, 14, 235), 0.9f);
            p.Stain(17, 28, 8f, new Color32(70, 8, 12, 240), 0.85f);
            for (int i = 0; i < 18; i++)
            {
                float a = p.Rand() * Mathf.PI * 2f, d = 14f + p.Rand() * 9f;
                p.Disc(24 + Mathf.Cos(a) * d, 24 + Mathf.Sin(a) * d, 0.5f + p.Rand() * 1.4f, new Color32(96, 12, 16, 220));
            }
            p.Save(PropDir + "decal_blood.png", false);

            p = new PixelCanvas(32, 96, 1002);
            p.Fill(new Color32(0, 0, 0, 0));
            for (int y = 0; y < 96; y++)
            {
                float t = y / 95f;
                float center = 16f + Mathf.Sin(t * 5f) * 3f;
                float width = Mathf.Lerp(9f, 2f, t);
                for (int x = 0; x < 32; x++)
                {
                    float d = Mathf.Abs(x - center);
                    if (d > width) continue;
                    float streak = 0.5f + 0.5f * Mathf.Sin(x * 1.9f);
                    byte alpha = (byte)(Mathf.Lerp(220f, 60f, t) * (0.55f + 0.45f * streak) * (1f - d / width * 0.5f));
                    p.Set(x, y, new Color32(80, 10, 14, alpha));
                }
            }
            p.Save(PropDir + "decal_drag.png", false);

            p = new PixelCanvas(64, 64, 1003);
            p.Fill(new Color32(0, 0, 0, 0));
            for (int i = 0; i < 9; i++)
            {
                int x = p.Rand(2, 50), y = p.Rand(2, 50), w = p.Rand(6, 12), h = p.Rand(8, 14);
                p.Rect(x, y, w, h, new Color32(206, 200, 182, 255));
                for (int line = y + 2; line < y + h - 1; line += 2) p.Line(x + 1, line, x + w - 2, line, InkGray, 0.35f);
                p.Bevel(x, y, w, h, 1.05f, 0.85f);
            }
            for (int i = 0; i < 30; i++) p.Set(p.Rand(0, 64), p.Rand(0, 64), new Color32(170, 196, 200, 200));
            p.Save(PropDir + "decal_papers.png", false);
        }

        private static void Gates()
        {
            // 2칸짜리 철제 셔터
            var p = new PixelCanvas(128, 64, 1101);
            p.Fill(new Color32(104, 108, 104, 255));
            for (int y = 0; y < 64; y++)
            {
                float k = (y % 4) switch { 0 => 0.7f, 1 => 0.95f, 2 => 1.12f, _ => 1.02f };
                for (int x = 0; x < 128; x++) p.Scale(x, y, k);
            }
            p.Mottle(0.08f, 12);
            p.Noise(0.03f);
            for (int x = 0; x < 128; x++)
            for (int y = 3; y < 8; y++)
                p.Set(x, y, (x + y) / 4 % 2 == 0 ? AmberLamp : Black);
            p.Rect(0, 0, 128, 3, SteelDark);
            for (int i = 0; i < 10; i++) p.Drip(p.Rand(2, 126), p.Rand(30, 62), p.Rand(8, 22), Rust, 0.4f);
            Dents(p, 6);
            p.Save(SurfaceDir + "gate_shutter.png", false);

            // 방화문 두 짝
            p = new PixelCanvas(128, 64, 1102);
            p.Fill(new Color32(118, 130, 120, 255));
            p.Mottle(0.07f, 10);
            p.Noise(0.03f);
            for (int leaf = 0; leaf < 2; leaf++)
            {
                int x0 = leaf * 64;
                p.Bevel(x0 + 1, 1, 62, 62);
                p.Rect(x0 + (leaf == 0 ? 36 : 14), 34, 14, 18, Black);
                for (int i = 0; i < 16; i += 3)
                {
                    p.Line(x0 + (leaf == 0 ? 36 : 14), 34 + i, x0 + (leaf == 0 ? 49 : 27), 34 + i, new Color32(70, 84, 86, 255), 0.6f);
                }
                p.RectBlend(x0 + (leaf == 0 ? 37 : 15), 35, 12, 16, new Color32(60, 82, 86, 255), 0.6f);
                p.Rect(x0 + 6, 26, 52, 3, new Color32(160, 162, 156, 255));
                p.Rect(x0 + 6, 25, 52, 1, SteelDark);
                p.Rect(x0 + 2, 1, 60, 6, new Color32(96, 104, 96, 255));
            }
            p.Rect(63, 0, 2, 64, Black);
            p.Rect(48, 54, 32, 6, new Color32(170, 48, 40, 255));
            p.TextCentered(64, 55, "FIRE", PaperWhite);
            p.Scratches(20, 0.2f);
            p.Save(SurfaceDir + "gate_firedoor.png", false);

            // 봉인된 정문 (벽 장식): 유리문 두 짝 위로 합판을 대고 출입 통제 종이를 붙였다.
            p = new PixelCanvas(96, 60, 1103);
            p.Fill(new Color32(20, 26, 26, 255));
            p.Frame(0, 0, 96, 60, new Color32(84, 90, 88, 255));
            p.Rect(47, 0, 2, 60, new Color32(84, 90, 88, 255));
            p.RectBlend(3, 3, 42, 54, new Color32(40, 58, 60, 255), 0.6f);
            p.RectBlend(51, 3, 42, 54, new Color32(40, 58, 60, 255), 0.6f);
            int[] boards = { 8, 21, 37, 49 };
            foreach (int y in boards)
            {
                int tilt = p.Rand(-2, 3);
                for (int x = 0; x < 96; x++)
                {
                    int yy = y + x * tilt / 96;
                    p.Rect(x, yy, 1, 7, new Color32(122, 96, 66, 255));
                    p.Set(x, yy + 6, new Color32(90, 70, 48, 255));
                }
                p.Set(6, y + 3 + 6 * tilt / 96, Black);
                p.Set(89, y + 3 + 89 * tilt / 96, Black);
            }
            p.Mottle(0.12f, 6);
            p.Noise(0.04f);
            p.Rect(55, 26, 16, 20, new Color32(196, 190, 170, 255));
            for (int y = 41; y > 29; y -= 3) p.Line(57, y, 57 + p.Rand(7, 12), y, InkGray, 0.7f);
            p.Ring(66, 30, 3f, new Color32(150, 40, 36, 255), 0.8f);
            p.Line(40, 30, 62, 33, new Color32(150, 40, 36, 255), 0.6f);
            p.Line(40, 31, 62, 34, new Color32(150, 40, 36, 255), 0.6f);
            p.Save(SurfaceDir + "sealed_entrance.png", false);
        }

        #endregion

        #region 벽·바닥 (Seonho 텍스처를 줄여서 사용)

        private static void Surfaces()
        {
            Downsample("Assets/Seonho/04.Sprite/Tile/Wall/image.png", "wall_ward.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Wall/ChatGPT 이미지 2026년 11월 28일 오후 02_23_08-2.png", "wall_lobby.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Wall/ChatGPT 이미지 2026년 11월 28일 오후 02_23_11-4.png", "wall_lab.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Wall/ChatGPT 이미지 2026년 11월 28일 오후 02_23_13-5.png", "wall_service.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Ceil/낡은 산업용 금속 패널 벽면.png", "wall_machine.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Wall/ChatGPT 이미지 2026년 11월 28일 오후 02_23_10-3.png", "wall_control.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Floor/낡은 회색 비닐 바닥 타일-1.png", "floor_vinyl.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Floor/풍화된 테라조 콘크리트 바닥-2.png", "floor_terrazzo.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Floor/낡은 청록빛 산업용 바닥 텍스처-4.png", "floor_industrial.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Floor/풍화된 회색 콘크리트 타일 바닥-5.png", "floor_concrete.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Floor/낡고 얼룩진 타일 바닥 텍스처-3.png", "floor_lab.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Ceil/낡은 얼룩의 천장 타일 격자.png", "ceiling.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Decoration/낡은 병원 미닫이문 질감.png", "door_ward.png", 64, 64);
            Downsample("Assets/Seonho/04.Sprite/Tile/Decoration/낡은 회색 콘크리트 창문.png", "window_gray.png", 96, 96);
            Downsample("Assets/Seonho/04.Sprite/Tile/Decoration/녹슨 철창이 있는 낡은 산업용 창문-3.png", "window_barred.png", 96, 96);
            Downsample("Assets/Seonho/04.Sprite/Tile/Decoration/낡은 금속 명판 텍스처.png", "nameplate.png", 96, 32);
        }

        private static void Downsample(string source, string file, int width, int height)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(source);
            if (texture == null)
            {
                Debug.LogWarning("텍스처를 찾을 수 없음: " + source);
                return;
            }
            PixelCanvas.From(texture, width, height).Save(SurfaceDir + file, true);
        }

        #endregion

        #region 07

        private static void MonsterFrames()
        {
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hyunwoo/Raycasting2D/Textures/Watcher.png");
            if (source == null) return;
            Color32[] src = PixelCanvas.ReadPixels(source);
            int w = source.width, h = source.height;

            var idle = new PixelCanvas(w, h, 1201);
            System.Array.Copy(src, idle.C, src.Length);
            idle.Save(MonsterDir + "watcher_0.png", false);

            // 걸음: 다리 쪽 줄을 좌우로 엇갈리게, 몸통은 살짝 내려앉게
            var step = new PixelCanvas(w, h, 1202);
            step.Fill(new Color32(0, 0, 0, 0));
            for (int y = 0; y < h; y++)
            {
                int sy = Mathf.Clamp(y + (y > h * 0.45f ? 1 : 0), 0, h - 1);
                int shift = y < h * 0.4f ? (y < h * 0.2f ? 1 : -1) : 0;
                for (int x = 0; x < w; x++)
                {
                    int sx = Mathf.Clamp(x - shift, 0, w - 1);
                    step.C[y * w + x] = src[sy * w + sx];
                }
            }
            step.Save(MonsterDir + "watcher_1.png", false);

            // 경련: 머리가 옆으로 튀고 몇 줄이 어긋난다
            var twitch = new PixelCanvas(w, h, 1203);
            twitch.Fill(new Color32(0, 0, 0, 0));
            for (int y = 0; y < h; y++)
            {
                int shift = y > h * 0.72f ? 3 : 0;
                if (twitch.Rand() < 0.08f) shift += twitch.Rand(-4, 5);
                for (int x = 0; x < w; x++)
                {
                    int sx = x - shift;
                    if (sx < 0 || sx >= w) continue;
                    twitch.C[y * w + x] = src[y * w + sx];
                }
            }
            twitch.Save(MonsterDir + "watcher_2.png", false);
        }

        #endregion

        internal static void ImportPending()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var (path, repeat) in PendingTextures)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                importer.textureType = TextureImporterType.Default;
                importer.isReadable = true;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            PendingTextures.Clear();
        }
    }
}
