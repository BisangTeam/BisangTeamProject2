using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 환풍구 덕트 그림. 아연도금 철판 덕트 안(벽·바닥·천장), 바닥 철망, 방으로 내려가는 구멍,
    // 방에서 올려다본 천장 철망, 철망을 뗀 벽 환기구.
    // 덕트 한 칸은 0.5유닛(1.05m)이고 그림 하나가 한 칸을 덮는다. 칸 경계마다 덕트 이음매(플랜지)가 지나간다.
    public static partial class IntroBuilder
    {
        private static readonly Color32 Zinc = new(126, 131, 129, 255);
        private static readonly Color32 ZincD = new(84, 89, 88, 255);
        private static readonly Color32 ZincL = new(158, 162, 158, 255);
        private static readonly Color32 Dust = new(104, 98, 86, 255);
        private static readonly Color32 Grime = new(58, 54, 48, 255);

        private static void VentArt()
        {
            DuctWall();
            DuctFloor();
            DuctCeiling();
            DuctGrate();
            DuctShaft();
            CeilingGrate();
            VentMouthOpen();
        }

        // 덕트 옆벽. 아래(v 0)가 덕트 바닥 쪽이다. 왼쪽 끝에 이음매와 리벳 한 줄.
        private static void DuctWall()
        {
            var p = new PixelCanvas(32, 32, 7301);
            p.Fill(Zinc);
            p.Mottle(0.07f, 5);
            // 판을 버티게 접은 X자 주름. 아주 옅다.
            p.Line(3, 2, 31, 29, ZincL, 0.16f);
            p.Line(3, 29, 31, 2, ZincD, 0.16f);
            // 이음매(덕트 마디가 만나는 곳): 겹친 판 두 줄
            p.Rect(0, 0, 2, 32, ZincD);
            p.Rect(2, 0, 1, 32, ZincL);
            for (int y = 3; y < 32; y += 6) p.Set(4, y, new Color32(60, 63, 62, 255));
            // 바닥에 닿는 쪽은 먼지가 쌓이고 검게 그을렸다.
            p.RectBlend(0, 0, 32, 3, Dust, 0.55f);
            p.RectBlend(0, 3, 32, 2, Dust, 0.25f);
            for (int i = 0; i < 5; i++) p.Drip(p.Rand(5, 30), p.Rand(18, 30), p.Rand(4, 9), Grime, 0.22f);
            p.Stain(p.Rand(8, 24), p.Rand(10, 20), 4.5f, Grime, 0.12f);
            p.Noise(0.05f);
            Save(p, "duct_wall", true);
        }

        // 덕트 바닥(위에서 본 것). 아래 줄이 이음매. 먼지가 고르지 않게 깔렸고 가운데로 무언가 끌고 간 자국이 있다.
        private static void DuctFloor()
        {
            var p = new PixelCanvas(32, 32, 7302);
            p.Fill(new Color32(112, 116, 113, 255));
            p.Mottle(0.06f, 6);
            for (int i = 0; i < 7; i++) p.Stain(p.Rand(0, 32), p.Rand(0, 32), p.Rand(3, 8), Dust, 0.32f);
            // 이음매와 리벳
            p.Rect(0, 0, 32, 2, ZincD);
            p.Rect(0, 2, 32, 1, ZincL);
            for (int x = 3; x < 32; x += 7) p.Set(x, 4, new Color32(64, 66, 64, 255));
            // 쥐 똥 같은 검은 알갱이, 떨어진 페인트 조각
            for (int i = 0; i < 9; i++) p.Set(p.Rand(1, 31), p.Rand(5, 31), Grime);
            p.Set(p.Rand(6, 26), p.Rand(8, 26), new Color32(196, 192, 176, 255));
            p.Noise(0.06f);
            Save(p, "duct_floor", true);
        }

        // 덕트 천장(아래에서 올려다본 것). 벽보다 어둡고 이슬이 맺혔다 마른 녹 얼룩이 있다.
        private static void DuctCeiling()
        {
            var p = new PixelCanvas(32, 32, 7303);
            p.Fill(new Color32(104, 108, 106, 255));
            p.Mottle(0.08f, 5);
            p.Rect(0, 0, 32, 2, ZincD);
            p.Rect(0, 2, 32, 1, ZincL);
            for (int x = 4; x < 32; x += 7) p.Set(x, 4, new Color32(58, 60, 58, 255));
            p.Stain(p.Rand(6, 26), p.Rand(10, 26), 3.5f, RustC, 0.3f);
            p.Stain(p.Rand(6, 26), p.Rand(8, 28), 2f, RustC, 0.4f);
            p.Line(1, 22, 31, 21, ZincL, 0.12f);
            p.Noise(0.05f);
            Save(p, "duct_ceiling", true);
        }

        // 덕트 바닥에 깐 철망 (위에서 본 것). 알파 0인 칸은 뚫려서 아래 방 바닥이 보인다.
        private static void DuctGrate()
        {
            var p = new PixelCanvas(32, 32, 7304);
            p.Fill(Clear);
            var bar = new Color32(92, 96, 94, 255);
            var barL = new Color32(128, 132, 128, 255);
            // 가로세로 2픽셀 살, 구멍 4픽셀
            for (int i = 3; i < 29; i += 6)
            {
                p.Rect(i, 3, 2, 26, bar);
                p.Rect(3, i, 26, 2, bar);
                p.Rect(i, 3, 1, 26, barL);
            }
            // 테두리 (덕트 바닥에 걸친 앵글)
            p.Rect(0, 0, 32, 3, ZincD);
            p.Rect(0, 29, 32, 3, ZincD);
            p.Rect(0, 0, 3, 32, ZincD);
            p.Rect(29, 0, 3, 32, ZincD);
            p.Frame(1, 1, 30, 30, new Color32(70, 73, 72, 255));
            foreach (var (x, y) in new[] { (1, 1), (30, 1), (1, 30), (30, 30) }) p.Set(x, y, ZincL);
            // 녹과 먼지가 살에 엉겼다
            for (int i = 0; i < 6; i++)
            {
                int x = p.Rand(3, 29), y = p.Rand(3, 29);
                if (p.Get(x, y).a > 0) p.Set(x, y, i % 2 == 0 ? RustC : Dust);
            }
            Save(p, "duct_grate");
        }

        // 방 벽 환기구로 내려가는 구멍 (위에서 본 것). 테두리 철판 안쪽이 깊어질수록 검고, 맨 밑에 방 빛이 철망 틈으로 비친다.
        private static void DuctShaft()
        {
            var p = new PixelCanvas(32, 32, 7305);
            p.Fill(new Color32(108, 112, 110, 255));
            p.Mottle(0.06f, 6);
            const int lip = 4;
            for (int y = lip; y < 32 - lip; y++)
            for (int x = lip; x < 32 - lip; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x - lip, 31 - lip - x), Mathf.Min(y - lip, 31 - lip - y));
                byte v = (byte)Mathf.Max(6, 46 - edge * 5);
                p.Set(x, y, new Color32(v, v, (byte)(v + 1), 255));
            }
            // 바닥의 철망 뒷면 틈으로 새는 방 빛
            for (int y = 13; y < 19; y += 2) p.RectBlend(11, y, 10, 1, new Color32(150, 140, 110, 255), 0.35f);
            p.Frame(lip - 1, lip - 1, 34 - 2 * lip, 34 - 2 * lip, ZincL);
            p.Frame(lip - 2, lip - 2, 36 - 2 * lip, 36 - 2 * lip, ZincD);
            p.Noise(0.04f);
            Save(p, "duct_shaft");
        }

        // 방 천장의 환기 철망 (아래에서 올려다본 것). 가장자리 알파 0 자리는 원래 천장이 보인다. 구멍 너머는 깜깜한 덕트.
        private static void CeilingGrate()
        {
            var p = new PixelCanvas(32, 32, 7306);
            p.Fill(Clear);
            var frame = new Color32(188, 186, 176, 255);
            var hole = new Color32(16, 16, 18, 255);
            p.Rect(3, 3, 26, 26, hole);
            for (int i = 7; i < 26; i += 5)
            {
                p.Rect(i, 6, 2, 20, new Color32(160, 158, 148, 255));
                p.Rect(6, i, 20, 2, new Color32(150, 148, 140, 255));
            }
            p.Rect(3, 3, 26, 3, frame);
            p.Rect(3, 26, 26, 3, frame);
            p.Rect(3, 3, 3, 26, frame);
            p.Rect(26, 3, 3, 26, frame);
            p.Frame(3, 3, 26, 26, new Color32(150, 148, 140, 255));
            foreach (var (x, y) in new[] { (4, 4), (27, 4), (4, 27), (27, 27) }) p.Set(x, y, new Color32(110, 108, 100, 255));
            // 바람 나오는 쪽으로 번진 회색 그을음
            p.RectBlend(3, 3, 26, 2, Grime, 0.3f);
            p.RectBlend(3, 3, 2, 26, Grime, 0.2f);
            p.Noise(0.04f);
            Save(p, "ceiling_grate");
        }

        // 철망을 뜯어낸 벽 아래 환기구. 나사 구멍만 남은 테두리와 검은 안쪽, 그 아래로 흘러내린 먼지.
        private static void VentMouthOpen()
        {
            var p = new PixelCanvas(48, 24, 7307);
            p.Fill(Clear);
            p.Rect(2, 2, 44, 20, new Color32(12, 12, 14, 255));
            // 안쪽 위가 조금 밝다 (덕트로 올라가는 꺾인 판에 빛이 닿는다)
            p.RectBlend(4, 16, 40, 4, new Color32(60, 62, 60, 255), 0.45f);
            p.RectBlend(4, 13, 40, 3, new Color32(60, 62, 60, 255), 0.2f);
            p.Frame(0, 0, 48, 24, new Color32(120, 122, 118, 255));
            p.Frame(1, 1, 46, 22, new Color32(82, 84, 82, 255));
            foreach (var (x, y) in new[] { (3, 3), (44, 3), (3, 20), (44, 20) }) p.Set(x, y, new Color32(30, 30, 30, 255));
            // 비틀어 떼다 휜 테두리 한 귀퉁이
            p.Line(1, 22, 6, 18, new Color32(150, 150, 146, 255));
            p.Line(47, 1, 43, 4, new Color32(150, 150, 146, 255));
            p.Set(46, 1, Clear);
            p.Set(0, 23, Clear);
            p.RectBlend(4, 0, 40, 2, Dust, 0.6f);
            p.Noise(0.05f);
            Save(p, "vent_mouth_open");
        }
    }
}
