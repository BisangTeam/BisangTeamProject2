using System.IO;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀을 다시 꾸민 그림 (2026-12-05 사용자 요청: 접수대, 병원 이름 입체 간판, 칸막이 화장실, 정문과 창문, 중앙진료부 표지).
    // 그림 방침(실사 로우폴리, AGENTS.md): 모든 겉면은 사진 재질 판(PhotoSurface)에서 시작하고, 경계는 외곽선 대신 Relief로 판다.
    // 사진에서 바로 만든 그림이라 SaveRaw로 저장한다 (사진 마감을 두 번 입히지 않는다).
    public static partial class IntroBuilder
    {
        // 글꼴을 줄인 글자 모양 (흰 = 글자). Noto Sans KR Bold(OFL)로 그렸다. 다시 그리는 법은 README "메인 홀".
        private const string HospitalNameMask = Root + "Source~/hospital_name.png";
        private const string HospitalName = "비상종합병원";

        private static void HallDressArt()
        {
            ReceptionArt();
            HospitalNameArt();
            RestroomArt();
            EntranceArt();
            HallSignArt();
        }

        #region 접수대

        private static void ReceptionArt()
        {
            // 앞판 (한 짝 2.0 m × 0.84 m): 아래 고무 걸레받이, 상아색 멜라민 판, 위쪽 나무 띠
            PixelCanvas front = PhotoSurface(48, 20, Mat.Plastic, Rgb(196, 190, 174), 8101);
            PhotoRect(front, 0, 0, 48, 2, Mat.Rubber, Rgb(62, 60, 56), 8102);
            PhotoRect(front, 0, 13, 48, 4, Mat.Wood, Rgb(132, 96, 64), 8103);
            Relief(front, 0, 13, 48, 4, false, 0.12f);
            ShadeRect(front, 0, 12, 48, 1, 0.84f);
            Relief(front, 0, 0, 48, 20, false, 0.08f);
            GrimeUp(front, 0.2f, 0.3f);
            Soften(front, 0.3f);
            SaveRaw(front, "rcp_front");

            // 직원 쪽 판과 옆판 (무늬 없는 멜라민)
            PixelCanvas back = PhotoSurface(32, 20, Mat.Plastic, Rgb(178, 172, 158), 8104);
            Relief(back, 0, 0, 32, 20, false, 0.08f);
            GrimeUp(back, 0.18f, 0.3f);
            SaveRaw(back, "rcp_back");

            // 손님 쪽 턱 윗판: 상아색 인조대리석
            PixelCanvas top = PhotoSurface(64, 10, Mat.Ceramic, Rgb(210, 204, 192), 8105, 0.45f);
            SaveRaw(top, "rcp_top");

            // 직원 작업대 윗판: 밝은 너도밤나무 무늬
            PixelCanvas wood = PhotoSurface(64, 20, Mat.Wood, Rgb(164, 132, 96), 8106);
            SaveRaw(wood, "rcp_wood");

            // 복합기 (0.6 × 0.62 × 1.05 m): 연회색 플라스틱, 아래 용지함 셋, 위 원고대 뚜껑
            PixelCanvas copier = PhotoSurface(24, 40, Mat.Plastic, Rgb(186, 186, 180), 8107);
            for (int i = 0; i < 3; i++)
            {
                Relief(copier, 1, 2 + i * 8, 22, 7, true, 0.12f);
                PhotoRect(copier, 9, 6 + i * 8, 6, 1, Mat.Plastic, Rgb(96, 98, 98), 8108 + i);
            }
            PhotoRect(copier, 0, 26, 24, 2, Mat.Plastic, Rgb(120, 122, 122), 8111); // 배출구 그늘
            Relief(copier, 0, 28, 24, 12, false, 0.1f);
            GrimeUp(copier, 0.22f, 0.2f);
            Soften(copier, 0.25f);
            SaveRaw(copier, "copier_front");
            PixelCanvas copierTop = PhotoSurface(24, 24, Mat.Plastic, Rgb(176, 176, 170), 8112);
            PhotoRect(copierTop, 2, 2, 20, 14, Mat.Plastic, Rgb(70, 74, 76), 8113); // 원고대 뚜껑
            Relief(copierTop, 2, 2, 20, 14, false, 0.12f);
            PhotoRect(copierTop, 3, 18, 18, 4, Mat.Plastic, Rgb(92, 96, 98), 8114); // 조작판
            PhotoRect(copierTop, 5, 19, 6, 2, Mat.Plastic, Rgb(78, 110, 128), 8115); // 꺼진 화면
            SaveRaw(copierTop, "copier_top");
        }

        #endregion

        #region 병원 이름 간판

        // 마스크 PNG(흰 = 글자)를 읽는다. 아래 줄부터.
        private static bool[] ReadMask(string assetPath, out int width, out int height)
        {
            width = height = 0;
            string full = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, assetPath);
            if (!File.Exists(full))
            {
                Report.AppendLine($"글자 모양 없음: {assetPath}");
                return null;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(full));
            width = tex.width;
            height = tex.height;
            Color32[] pixels = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            var mask = new bool[pixels.Length];
            for (int i = 0; i < pixels.Length; i++) mask[i] = pixels[i].r > 127;
            return mask;
        }

        // 뒷벽 판: 세로결 호두나무 무늬목 (3.8 m × 2.1 m). 판 이음매 넷, 아래 걸레받이
        // 글자: 헤어라인 스테인리스. 위·왼쪽 모서리는 빛을 받고 아래·오른쪽은 어둡다. 텍스처 아래 두 줄은 옆면 색.
        private static void HospitalNameArt()
        {
            PixelCanvas grain = PhotoSurface(44, 80, Mat.Wood, Rgb(118, 84, 58), 8131, 0.8f);
            var veneer = new PixelCanvas(80, 44, 8132);
            for (int y = 0; y < 44; y++)
            for (int x = 0; x < 80; x++)
                veneer.Set(x, y, grain.Get(y, x)); // 가로결 사진을 돌려 세로결로
            for (int seam = 0; seam < 80; seam += 20) Relief(veneer, seam, 2, 20, 42, true, 0.1f);
            PhotoRect(veneer, 0, 0, 80, 2, Mat.Paint, Rgb(56, 52, 48), 8133);
            // 간판 쪽만 위에서 비추는 등 (위가 조금 밝다)
            for (int y = 30; y < 44; y++)
            for (int x = 14; x < 66; x++)
                veneer.Scale(x, y, 1f + 0.12f * (y - 30) / 14f * Mathf.Sin((x - 14) / 52f * Mathf.PI));
            GrimeUp(veneer, 0.18f, 0.2f);
            SaveRaw(veneer, "veneer_wall");

            bool[] mask = ReadMask(HospitalNameMask, out int w, out int h);
            if (mask == null) return;
            const int side = RaisedLetters.SideRows;
            PixelCanvas metal = PhotoSurface(w, h, Mat.Metal, Rgb(208, 208, 202), 8134, 0.5f, 0.15f);
            var rows = new float[h];
            var rng = new System.Random(8135);
            for (int y = 0; y < h; y++) rows[y] = 0.94f + (float)rng.NextDouble() * 0.12f; // 가로 헤어라인
            bool M(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && mask[y * w + x];
            var letters = new PixelCanvas(w, h + side, 8136);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!M(x, y))
                {
                    letters.Set(x, y + side, new Color32(0, 0, 0, 0));
                    continue;
                }
                float k = rows[y];
                if (!M(x, y + 1)) k *= 1.2f;
                if (!M(x - 1, y)) k *= 1.08f;
                if (!M(x, y - 1)) k *= 0.78f;
                if (!M(x + 1, y)) k *= 0.88f;
                // 오래 닦지 않아 아래쪽에 먼지가 앉았다
                k *= 0.9f + 0.1f * y / (float)h;
                Color32 m = metal.Get(x, y);
                letters.Set(x, y + side, new Color32(Byte8(m.r * k), Byte8(m.g * k), Byte8(m.b * k), 255));
            }
            PixelCanvas edge = PhotoSurface(w, side, Mat.Metal, Rgb(128, 130, 126), 8137, 0.5f);
            Paste(letters, edge, 0, 0);
            SaveRaw(letters, "name_letters");
        }

        #endregion

        #region 화장실

        private static void RestroomArt()
        {
            // 칸막이 판 (HPL, 옆판 1.5 m × 1.85 m)
            PixelCanvas side = PhotoSurface(32, 40, Mat.Plastic, Rgb(168, 166, 156), 8201);
            Relief(side, 0, 0, 32, 40, false, 0.1f);
            GrimeUp(side, 0.22f, 0.25f);
            side.Scratches(3, 0.1f);
            Soften(side, 0.25f);
            SaveRaw(side, "stall_side");

            // 칸 앞판 (1.4 m × 1.85 m): 문짝은 홈으로만 갈라지고, 손잡이와 빨간 사용중 표시
            PixelCanvas stall = PhotoSurface(32, 40, Mat.Plastic, Rgb(168, 166, 156), 8202);
            const int door0 = 15, doorW = 15;
            Relief(stall, 0, 0, 32, 40, false, 0.08f);
            Relief(stall, door0, 0, doorW, 40, true, 0.18f);
            PhotoRect(stall, door0 + 2, 17, 1, 4, Mat.Metal, Rgb(196, 198, 194), 8203);
            PhotoRect(stall, door0 + 2, 22, 2, 1, Mat.Plastic, Rgb(170, 58, 48), 8204);
            GrimeUp(stall, 0.22f, 0.25f);
            Soften(stall, 0.22f);
            SaveRaw(stall, "stall_front");

            // 흰 도기 (변기, 소변기 몸통)
            PixelCanvas ceramic = PhotoSurface(16, 16, Mat.Ceramic, Rgb(212, 210, 202), 8205);
            GrimeUp(ceramic, 0.2f, 0.35f);
            SaveRaw(ceramic, "ceramic_white");

            // 소변기 앞 (0.38 m × 0.68 m): 오목한 안쪽은 아래로 갈수록 어둡고, 바닥에 물때와 배수구
            PixelCanvas urinal = PhotoSurface(16, 28, Mat.Ceramic, Rgb(212, 210, 202), 8206);
            for (int y = 0; y < 28; y++)
            for (int x = 0; x < 16; x++)
            {
                float inside = SoftEllipse(x + 0.5f, y + 0.5f, 8f, 12f, 5.6f, 10.5f);
                if (inside <= 0f) continue;
                float depth = 1f - 0.22f * inside * (1f - y / 28f) - 0.08f * inside;
                urinal.Scale(x, y, depth);
                if (y < 8 && inside > 0.5f) urinal.Blend(x, y, Rgb(176, 160, 116), 0.25f * (1f - y / 8f));
            }
            PhotoRect(urinal, 7, 4, 2, 1, Mat.Metal, Rgb(90, 92, 90), 8207);
            CylinderShade(urinal, 0, 16, 0, 28, 0.78f, 0.3f);
            Soften(urinal, 0.3f);
            SaveRaw(urinal, "urinal_front");

            // 세면대 하부장 앞 (1.9 m × 0.82 m): 멜라민 문짝 넷, 손잡이, 걸레받이
            PixelCanvas vanity = PhotoSurface(64, 28, Mat.Plastic, Rgb(162, 158, 146), 8208);
            PhotoRect(vanity, 0, 0, 64, 2, Mat.Rubber, Rgb(60, 58, 54), 8209);
            for (int i = 0; i < 4; i++)
            {
                Relief(vanity, i * 16, 2, 16, 26, true, 0.14f);
                PhotoRect(vanity, i * 16 + (i % 2 == 0 ? 13 : 2), 20, 1, 4, Mat.Metal, Rgb(190, 192, 188), 8210 + i);
            }
            GrimeUp(vanity, 0.24f, 0.3f);
            Soften(vanity, 0.22f);
            SaveRaw(vanity, "vanity_front");

            // 세면대 윗판 (1.9 m × 0.55 m): 어두운 화강석에 흰 도기 세면볼 둘, 배수구와 물 얼룩
            PixelCanvas counter = PhotoSurface(64, 18, Mat.Plastic, Rgb(86, 84, 82), 8214, 0.95f);
            foreach (int cx in new[] { 16, 48 })
                for (int y = 0; y < 18; y++)
                for (int x = 0; x < 64; x++)
                {
                    float bowl = SoftEllipse(x + 0.5f, y + 0.5f, cx, 8.5f, 9f, 5.6f);
                    if (bowl <= 0f) continue;
                    float dist = Mathf.Sqrt(Sq((x + 0.5f - cx) / 9f) + Sq((y + 0.5f - 8.5f) / 5.6f));
                    Color32 basin = Rgb(206, 204, 196);
                    float k = 1.04f - 0.3f * (1f - dist) + 0.06f * (y - 8.5f) / 5.6f;
                    counter.Blend(x, y, new Color32(Byte8(basin.r * k), Byte8(basin.g * k), Byte8(basin.b * k), 255), bowl);
                    if (Mathf.Abs(x + 0.5f - cx) < 1f && Mathf.Abs(y - 8f) < 1f) counter.Set(x, y, Rgb(70, 72, 70));
                }
            SaveRaw(counter, "vanity_top");

            // 거울 (0.46 m × 0.92 m, 원선호의 깨진 거울과 같은 비율): 어두운 유리에 맞은편 칸막이가 흐리게 비치고,
            // 위쪽은 천장 불빛을 받아 밝다. 가장자리는 은박이 삭아 검게 번졌다. 테두리는 스테인리스 턱.
            PixelCanvas mirror = PhotoSurface(24, 48, Mat.Ceramic, Rgb(78, 88, 90), 8215, 0.22f);
            for (int y = 0; y < 48; y++)
            for (int x = 0; x < 24; x++)
            {
                float k = 0.86f + 0.32f * y / 47f;
                if (x >= 5 && x <= 17 && y < 36) k *= 1.1f; // 맞은편 칸막이
                mirror.Scale(x, y, k);
            }
            for (int i = 0; i < 26; i++)
            {
                int x = 3 + i / 2, y = 44 - i * 3 / 2;
                mirror.Blend(x, y, Rgb(220, 226, 226), 0.22f);
                mirror.Blend(x + 1, y, Rgb(220, 226, 226), 0.12f);
            }
            PixelCanvas rot = PhotoSurface(24, 48, Mat.Card, Rgb(128, 128, 128), 8216, 1.6f);
            for (int y = 0; y < 48; y++)
            for (int x = 0; x < 24; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, 23 - x), Mathf.Min(y, 47 - y));
                if (edge > 4) continue;
                float spot = rot.Get(x, y).r / 255f;
                if (spot < 0.42f + edge * 0.06f) mirror.Blend(x, y, Rgb(24, 26, 26), 0.55f);
            }
            PhotoRect(mirror, 0, 0, 24, 1, Mat.Metal, Rgb(170, 172, 168), 8217);
            PhotoRect(mirror, 0, 47, 24, 1, Mat.Metal, Rgb(170, 172, 168), 8218);
            PhotoRect(mirror, 0, 0, 1, 48, Mat.Metal, Rgb(170, 172, 168), 8219);
            PhotoRect(mirror, 23, 0, 1, 48, Mat.Metal, Rgb(170, 172, 168), 8220);
            Relief(mirror, 0, 0, 24, 48, false, 0.12f);
            SaveRaw(mirror, "mirror_wc");

            // 손 건조기 (0.28 × 0.38 m): 흰 플라스틱, 아래 어두운 송풍구
            PixelCanvas dryer = PhotoSurface(12, 16, Mat.Plastic, Rgb(206, 204, 198), 8221);
            PhotoRect(dryer, 3, 0, 6, 3, Mat.Plastic, Rgb(70, 72, 72), 8222);
            Relief(dryer, 0, 0, 12, 16, false, 0.12f);
            CylinderShade(dryer, 0, 12, 0, 16, 0.82f, 0.3f);
            SaveRaw(dryer, "dryer_front");

            // 종이수건함 (0.3 × 0.4 m): 스테인리스, 아래 꺼내는 틈
            PixelCanvas towel = PhotoSurface(12, 16, Mat.Metal, Rgb(170, 172, 168), 8223, 0.6f);
            PhotoRect(towel, 2, 1, 8, 1, Mat.Plastic, Rgb(60, 60, 58), 8224);
            PhotoRect(towel, 3, 2, 6, 1, Mat.Card, Rgb(212, 208, 196), 8225);
            Relief(towel, 0, 0, 12, 16, false, 0.12f);
            SaveRaw(towel, "towel_front");

            // 접이식 기저귀 교환대 (닫힌 것, 0.86 × 0.56 m): 베이지 플라스틱, 가운데 손잡이 홈
            PixelCanvas change = PhotoSurface(32, 20, Mat.Plastic, Rgb(204, 196, 178), 8226);
            Relief(change, 1, 1, 30, 18, false, 0.14f);
            Relief(change, 12, 12, 8, 3, true, 0.2f);
            GrimeUp(change, 0.18f, 0.3f);
            Soften(change, 0.25f);
            SaveRaw(change, "changing_front");
        }

        #endregion

        #region 정문과 창문

        // 밤 바깥 (창 너머): 어두운 하늘, 먼 가로등 번짐, 아래쪽 덤불(담쟁이 잎 사진을 아주 어둡게)
        private static PixelCanvas NightOutside(int w, int h, int seed, float glowX)
        {
            PixelCanvas sky = PhotoSurface(w, h, Mat.Ceramic, Rgb(30, 36, 46), seed, 0.35f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float t = y / (float)(h - 1);
                sky.Scale(x, y, 0.85f + 0.3f * t);
                float glow = SoftEllipse(x + 0.5f, y + 0.5f, glowX * w, h * 0.55f, w * 0.22f, h * 0.3f);
                if (glow > 0f) sky.Blend(x, y, Rgb(150, 118, 74), 0.28f * glow * glow);
            }
            PixelCanvas bush = Photo(LeafPhoto, w, h, Rgb(20, 26, 18), new Rect(0.1f + seed % 5 * 0.12f, 0.2f, 0.4f, 0.5f), seed + 1);
            Grade(bush, 0.22f, 0.4f, new Color(0.8f, 0.9f, 0.85f));
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 b = bush.Get(x, y);
                float line = h * (0.3f + 0.08f * Mathf.Sin(x * 0.35f + seed));
                if (b.a < 40 || y > line) continue;
                sky.Blend(x, y, new Color32(b.r, b.g, b.b, 255), 0.9f);
            }
            return sky;
        }

        // 홀 창 너머 밤 (2026-12-06): 도시 불빛에 물든 흐린 하늘(푸른 회색), 먼 건물 줄, 아래쪽 화단 덤불, 가로등 번짐.
        // 480×270 디더링에서 검게 눌리지 않을 만큼 밝게 둔다 (어두운 남색은 검은 구멍처럼 보였다).
        private static PixelCanvas HallNight(int w, int h, int seed, float glowX)
        {
            PixelCanvas sky = PhotoSurface(w, h, Mat.Ceramic, Rgb(104, 112, 126), seed, 0.3f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float t = y / (float)(h - 1);
                sky.Scale(x, y, 0.8f + 0.35f * t);
                float glow = SoftEllipse(x + 0.5f, y + 0.5f, glowX * w, h * 0.42f, w * 0.18f, h * 0.24f);
                if (glow > 0f) sky.Blend(x, y, Rgb(168, 160, 142), 0.22f * glow * glow);
            }
            // 먼 건물 줄 (콘크리트 사진을 어둡게): 높이가 들쭉날쭉한 띠, 창 몇 개에 불
            PixelCanvas far = PhotoSurface(w, h, Mat.Paint, Rgb(86, 90, 100), seed + 5, 0.4f);
            var rng = new System.Random(seed);
            int bx = 0;
            while (bx < w)
            {
                int bw = 6 + rng.Next(10), top = (int)(h * (0.42f + 0.16f * (float)rng.NextDouble()));
                for (int x = bx; x < Mathf.Min(w, bx + bw); x++)
                for (int y = 0; y < top; y++)
                    sky.Set(x, y, far.Get(x, y));
                for (int k = 0; k < 2; k++)
                {
                    int wx = bx + 1 + rng.Next(Mathf.Max(1, bw - 2)), wy = 4 + rng.Next(Mathf.Max(1, top - 6));
                    if (wx < w - 1 && wy < h - 1) sky.RectBlend(wx, wy, 2, 1, Rgb(190, 168, 112), 0.55f);
                }
                bx += bw + rng.Next(3);
            }
            // 화단 덤불 (담쟁이 잎 사진을 어둡게)
            PixelCanvas bush = Photo(LeafPhoto, w, h, Rgb(60, 68, 54), new Rect(0.1f + seed % 5 * 0.12f, 0.2f, 0.4f, 0.5f), seed + 1);
            Grade(bush, 0.8f, 0.45f, new Color(0.8f, 0.9f, 0.85f));
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 b = bush.Get(x, y);
                float line = h * (0.2f + 0.06f * Mathf.Sin(x * 0.35f + seed));
                if (b.a < 40 || y > line) continue;
                sky.Blend(x, y, new Color32(b.r, b.g, b.b, 255), 0.9f);
            }
            return sky;
        }

        // 유리에 비친 실내 불빛 (비스듬한 옅은 띠)과 얼룩
        private static void GlassSheen(PixelCanvas p, int x0, int y0, int w, int h, int seed)
        {
            var rng = new System.Random(seed);
            int bands = 2;
            for (int b = 0; b < bands; b++)
            {
                float start = (float)rng.NextDouble() * w;
                for (int y = y0; y < y0 + h; y++)
                for (int k = 0; k < 2 + b; k++)
                {
                    int x = x0 + (int)(start + (y - y0) * 0.45f) % Mathf.Max(1, w) + k;
                    if (x < x0 + w) p.Blend(x, y, Rgb(196, 204, 206), 0.035f);
                }
            }
            PixelCanvas dust = PhotoSurface(w, h, Mat.Card, Rgb(128, 128, 128), seed + 3, 1.4f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (dust.Get(x, y).r > 168) p.Blend(x0 + x, y0 + y, Rgb(150, 146, 136), 0.12f);
        }

        private static void EntranceArt()
        {
            Color32 alu = Rgb(150, 152, 150);

            // 창 유리 한 장 (2026-12-06 다시 그림: 1.6 m × 1.3 m, 창턱 0.85 m). 틀·가운데 살·창턱은 상자(HallWindow)라 그림은 유리만 그린다.
            // 예전 그림은 밤 바깥이 너무 어두워 480×270 디더링에서 새까만 구멍이 됐고, 베이지 롤 블라인드는 분홍·노랑으로 깨졌다.
            // 그래서 바깥은 도시 불빛에 물든 흐린 밤(푸른 회색)으로 밝히고, 유리에 실내 형광등이 비친 띠를 얹는다. 블라인드는 회백색 가로 살.
            for (int v = 0; v < 3; v++)
            {
                const int w = 52, h = 42;
                PixelCanvas glass = HallNight(w, h, 8301 + v * 13, v == 1 ? 0.25f : 0.72f);
                // 유리에 비친 천장 형광등: 위쪽에 옅은 가로 띠 둘
                foreach (int row in new[] { h - 9, h - 15 })
                    for (int x = 3; x < w - 3; x++)
                    {
                        glass.Blend(x, row, Rgb(214, 218, 212), 0.2f);
                        glass.Blend(x, row - 1, Rgb(214, 218, 212), 0.08f);
                    }
                if (v == 2)
                {
                    // 반쯤 내린 가로 블라인드 (알루미늄 살 2 px + 틈 1 px). 아래 막대는 조금 더 두껍다.
                    const int top = h, bottom = 22;
                    PixelCanvas slats = PhotoSurface(w, top - bottom, Mat.Plastic, Rgb(168, 170, 166), 8333, 0.55f);
                    for (int y = 0; y < top - bottom; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 s = slats.Get(x, y);
                        if (y % 3 == 0) s = Rgb(s.r * 6 / 10, s.g * 6 / 10, s.b * 6 / 10); // 살 사이 틈 (그늘)
                        else if (y % 3 == 2) s = Rgb(Mathf.Min(255, s.r + 14), Mathf.Min(255, s.g + 14), Mathf.Min(255, s.b + 14)); // 살 윗면
                        glass.Set(x, bottom + y, s);
                    }
                    PhotoRect(glass, 0, bottom - 2, w, 2, Mat.Metal, Rgb(150, 152, 150), 8336);
                    ShadeRect(glass, 0, bottom - 3, w, 1, 0.72f);
                }
                GlassSheen(glass, 0, 0, w, h, 8350 + v * 11);
                GrimeUp(glass, 0.12f, 0.18f);
                Soften(glass, 0.18f);
                SaveRaw(glass, v == 2 ? "window_night_blind" : "window_night" + (v == 0 ? "" : "_b"));
            }

            // 자동 유리문 한 짝 (2.1 m 칸, 1.95 m 높이): 알루미늄 틀, 유리 너머 바람막이 공간과 바깥 문, 가운데 고무 패킹
            for (int leaf = 0; leaf < 2; leaf++)
            {
                PixelCanvas door = PhotoSurface(64, 60, Mat.Metal, alu, 8360 + leaf, 0.5f);
                PixelCanvas beyond = HallNight(58, 52, 8362 + leaf, leaf == 0 ? 0.8f : 0.1f); // 창과 같은 밤 (예전 NightOutside는 디더링 뒤 새까맸다)
                // 바람막이 공간 바닥(아래)과 바깥 문틀(세로 줄 둘)이 희미하게 보인다
                PhotoRect(beyond, 0, 0, 58, 8, Mat.Rubber, Rgb(40, 40, 38), 8364 + leaf);
                foreach (int fx in leaf == 0 ? new[] { 6, 40 } : new[] { 17, 51 })
                    PhotoRect(beyond, fx, 8, 2, 44, Mat.Metal, Rgb(64, 66, 66), 8366 + fx);
                PhotoRect(beyond, 0, 48, 58, 2, Mat.Metal, Rgb(64, 66, 66), 8368 + leaf);
                int gx = leaf == 0 ? 3 : 3;
                Paste(door, beyond, gx, 5);
                GlassSheen(door, gx, 5, 58, 52, 8370 + leaf);
                Relief(door, gx - 1, 4, 60, 54, true, 0.16f);
                // 문짝이 맞닿는 쪽 고무 패킹
                PhotoRect(door, leaf == 0 ? 62 : 0, 0, 2, 60, Mat.Rubber, Rgb(44, 44, 42), 8372 + leaf);
                // 아래 발판 레일
                PhotoRect(door, 0, 0, 64, 3, Mat.Metal, Rgb(120, 122, 120), 8374 + leaf);
                GrimeUp(door, 0.18f, 0.12f);
                SaveRaw(door, leaf == 0 ? "door_auto_l" : "door_auto_r");
            }

            // 자동문 위 구동부 덮개 (4.3 m × 0.15 m): 알루미늄, 가운데 감지기 창
            PixelCanvas header = PhotoSurface(96, 6, Mat.Metal, alu, 8380, 0.45f);
            PhotoRect(header, 44, 1, 8, 3, Mat.Plastic, Rgb(40, 36, 36), 8381);
            Relief(header, 0, 0, 96, 6, false, 0.12f);
            SaveRaw(header, "door_header");

            // 창턱 (돌)
            PixelCanvas sill = PhotoSurface(48, 6, Mat.Ceramic, Rgb(176, 170, 160), 8382, 0.7f);
            SaveRaw(sill, "sill_stone");

            // 알루미늄 (문틀 기둥, 손소독제 받침대)
            PixelCanvas aluminium = PhotoSurface(16, 32, Mat.Metal, alu, 8383, 0.5f);
            SaveRaw(aluminium, "alu_frame");

            // 손소독제 통 (흰 플라스틱 몸통, 아래 누르는 판)
            PixelCanvas sanitizer = PhotoSurface(12, 20, Mat.Plastic, Rgb(208, 208, 202), 8384);
            PhotoRect(sanitizer, 3, 4, 6, 5, Mat.Plastic, Rgb(150, 176, 190), 8385); // 투명창 너머 젤
            Relief(sanitizer, 3, 4, 6, 5, true, 0.12f);
            PhotoRect(sanitizer, 2, 0, 8, 2, Mat.Plastic, Rgb(120, 124, 124), 8386);
            CylinderShade(sanitizer, 0, 12, 0, 20, 0.84f, 0.3f);
            SaveRaw(sanitizer, "sanitizer_unit");

            // 우산꽂이 (스테인리스 원기둥): LowPolyProp 아틀라스
            PixelCanvas body = PhotoSurface(24, 24, Mat.Metal, Rgb(168, 170, 166), 8387, 0.55f);
            CylinderShade(body, 0, 24, 0, 24, 0.7f, 0.3f);
            GrimeUp(body, 0.2f, 0.3f);
            PixelCanvas lid = PhotoSurface(24, 24, Mat.Rubber, Rgb(36, 36, 34), 8388);
            PixelCanvas trim = PhotoSurface(24, 24, Mat.Metal, Rgb(190, 192, 188), 8389, 0.5f);
            var atlas = new PixelCanvas(48, 48, 1);
            Paste(atlas, body, 0, 0);
            Paste(atlas, lid, 24, 0);
            Paste(atlas, body, 0, 24);
            Paste(atlas, trim, 24, 24);
            SaveRaw(atlas, "mesh_umbrella_stand");
        }

        #endregion

        #region 표지

        // 표지판 판: 사진 재질 판에 Galmuri11 글자를 찍는다. 글자 폭에 맞춰 판 크기를 정한다.
        private static void SignBoard(string name, string text, Color32 board, Color32 ink, int scale, int seed, int padX = 8, int padY = 4)
        {
            int w = HangulText.Width(text) * scale + padX * 2, h = 11 * scale + padY * 2;
            PixelCanvas p = PhotoSurface(w, h, Mat.Plastic, board, seed, 0.4f);
            HangulText.Draw(p, padX, padY + scale, text, ink, 1f, scale);
            Relief(p, 0, 0, w, h, false, 0.12f);
            Soften(p, 0.12f);
            SaveRaw(p, name);
        }

        private static void HallSignArt()
        {
            Color32 navy = Rgb(38, 62, 102), white = Rgb(232, 232, 226);
            SignBoard("sign_central", "중앙진료부", navy, white, 1, 8401);
            SignBoard("sign_hang_central", "중앙진료부 ↑", navy, white, 2, 8402, 16, 5);
            SignBoard("sign_hang_desk", "접수 · 수납", navy, white, 2, 8403, 16, 5);
        }

        #endregion
    }
}
