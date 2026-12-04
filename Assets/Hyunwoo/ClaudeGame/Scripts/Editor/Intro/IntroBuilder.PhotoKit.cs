using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 그림 방침: 실사 로우폴리 (저장소 맨 위 AGENTS.md, 예외 없음).
    //
    // 코드로 그리는 소품 그림의 바탕을 단색(Fill, Rect) 대신 사진 재질에서 떠서 원하는 색으로 다시 칠한다 (PhotoSurface).
    // 칠한 판 위의 틈·턱·손잡이는 검은 외곽선을 긋지 않고 밝기만 조금 바꿔 판다 (Relief, ShadeRect).
    // 새로 그리는 소품은 이 파일의 도구로 시작한다. 단색 Fill + 동그라미(Disc)로 모양을 내는 그림은 만들지 않는다.
    //
    // 사진 재질 (원본은 읽기만 한다):
    //   Paint   칠한 철판   원선호 '낡고 얼룩진 회색 페인트 벽면' 사진
    //   Metal   맨 쇠붙이   원선호 '낡은 산업용 금속 패널 벽면' 사진
    //   Plastic 플라스틱    Concrete024 사진 (결을 약하게)
    //   Ceramic 도기·법랑   Concrete024 사진 (결을 아주 약하게)
    //   Wood    나무        Planks012 사진
    //   Rubber  고무        Ground067 사진
    //   Card    골판지·종이 Ground033 사진
    // Raycasting2D/Textures의 Metal.png·Stone.png·Brick.png·Door.png는 사진이 아니라 만화풍 점 그림이라 쓰지 않는다.
    public static partial class IntroBuilder
    {
        private const string SeonhoTiles = "Assets/Seonho/04.Sprite/Tile/";
        private const string PaintPhoto = SeonhoTiles + "Ceil/낡고 얼룩진 회색 페인트 벽면 텍스처.png";
        private const string PanelPhoto = SeonhoTiles + "Ceil/낡은 산업용 금속 패널 벽면.png";
        private const string PlanksPhoto = PhotoDir + "WoodPlanks/Planks012_1K-PNG_Color.png";
        private const string SandPhoto = PhotoDir + "Sand/Ground033_1K-PNG_Color.png";
        private const string AppleLeafPhoto = PhotoDir + "TreeLeavesApple.png";
        private const string WallPropPhotos = "Assets/Hyunwoo/Raycasting2D/Textures/HospitalWallProps/";

        internal enum Mat
        {
            Paint,
            Metal,
            Plastic,
            Ceramic,
            Wood,
            Rubber,
            Card
        }

        #region 사진 재질 도구

        private static string MatPath(Mat m) => m switch
        {
            Mat.Paint => PaintPhoto,
            Mat.Metal => PanelPhoto,
            Mat.Wood => PlanksPhoto,
            Mat.Rubber => SoilPhoto,
            Mat.Card => SandPhoto,
            _ => ConcretePhoto
        };

        // 캔버스 한 칸에 사진 몇 픽셀을 넣는지 (클수록 결이 잘다)
        private static float MatZoom(Mat m) => m switch
        {
            Mat.Metal => 9f, Mat.Paint => 8f, Mat.Wood => 6f, Mat.Card => 5f, Mat.Rubber => 4f, _ => 3f
        };

        // 사진 밝기 결을 얼마나 남기는지
        private static float MatContrast(Mat m) => m switch
        {
            Mat.Metal => 0.9f, Mat.Paint => 1.05f, Mat.Wood => 0.9f, Mat.Card => 0.75f, Mat.Rubber => 0.6f, Mat.Ceramic => 0.32f, _ => 0.5f
        };

        // 사진 재질 판 (w×h). 평균 색이 color가 되게 다시 칠하고, 사진의 밝기 결(contrast배)과 색 얼룩(hue배)만 남긴다.
        internal static PixelCanvas PhotoSurface(int w, int h, Mat mat, Color32 color, int seed, float contrast = -1f, float hue = 0.35f)
        {
            string path = MatPath(mat);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var rng = new System.Random(seed);
            var crop = new Rect(0f, 0f, 1f, 1f);
            if (tex != null)
            {
                float zoom = MatZoom(mat);
                float cw = Mathf.Min(1f, w * zoom / tex.width), ch = Mathf.Min(1f, h * zoom / tex.height);
                crop = new Rect((float)rng.NextDouble() * (1f - cw), (float)rng.NextDouble() * (1f - ch), cw, ch);
            }
            PixelCanvas p = Photo(path, w, h, color, crop, seed);
            Recolor(p, color, contrast < 0f ? MatContrast(mat) : contrast, hue);
            return p;
        }

        private static void Recolor(PixelCanvas p, Color32 color, float contrast, float hue)
        {
            float mean = 0f;
            Vector3 meanRgb = Vector3.zero;
            int n = 0;
            foreach (Color32 c in p.C)
            {
                if (c.a == 0) continue;
                mean += Luma(c);
                meanRgb += new Vector3(c.r, c.g, c.b);
                n++;
            }
            if (n == 0)
            {
                p.Fill(color);
                return;
            }
            mean = Mathf.Max(1f, mean / n);
            meanRgb /= n;
            Vector3 meanChroma = meanRgb - Vector3.one * mean;
            for (int i = 0; i < p.C.Length; i++)
            {
                Color32 c = p.C[i];
                float l = Luma(c);
                float k = Mathf.Max(0.15f, 1f + (l / mean - 1f) * contrast);
                Vector3 chroma = new Vector3(c.r, c.g, c.b) - Vector3.one * l - meanChroma;
                p.C[i] = new Color32(Byte8(color.r * k + chroma.x * hue), Byte8(color.g * k + chroma.y * hue), Byte8(color.b * k + chroma.z * hue), 255);
            }
        }

        private static float Luma(Color32 c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
        private static byte Byte8(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);

        // 사진 재질 판을 p의 (x, y)에 붙인다.
        private static void PhotoRect(PixelCanvas p, int x, int y, int w, int h, Mat mat, Color32 color, int seed, float contrast = -1f) =>
            Paste(p, PhotoSurface(w, h, mat, color, seed, contrast), x, y);

        // 영역의 밝기만 k배 (틈은 검은 선 대신 조금 어둡게, 모서리는 조금 밝게)
        private static void ShadeRect(PixelCanvas p, int x, int y, int w, int h, float k)
        {
            for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                if (p.Inside(i, j) && p.Get(i, j).a > 0)
                    p.Scale(i, j, k);
        }

        // 얕은 턱(inset=false)이나 홈(inset=true). 빛은 왼쪽 위에서 온다. 외곽선 대신 쓴다.
        private static void Relief(PixelCanvas p, int x, int y, int w, int h, bool inset, float amount = 0.15f)
        {
            float hi = 1f + amount, lo = 1f - amount * 1.3f;
            if (inset) (hi, lo) = (lo, hi);
            ShadeRect(p, x, y + h - 1, w, 1, hi);
            ShadeRect(p, x, y, 1, h - 1, hi);
            ShadeRect(p, x + 1, y, w - 1, 1, lo);
            ShadeRect(p, x + w - 1, y + 1, 1, h - 2, lo);
        }

        // 칠한 경계를 살짝 뭉갠다 (점 그림처럼 딱딱한 경계를 사진처럼). 투명한 곳은 건드리지 않는다.
        private static void Soften(PixelCanvas p, float amount)
        {
            var src = (Color32[])p.C.Clone();
            for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                Color32 c = src[y * p.W + x];
                if (c.a == 0) continue;
                float r = 0f, g = 0f, b = 0f, wsum = 0f;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int sx = x + dx, sy = y + dy;
                    if (sx < 0 || sy < 0 || sx >= p.W || sy >= p.H) continue;
                    Color32 q = src[sy * p.W + sx];
                    if (q.a == 0) continue;
                    float wgt = dx == 0 && dy == 0 ? 4f : dx == 0 || dy == 0 ? 2f : 1f;
                    r += q.r * wgt;
                    g += q.g * wgt;
                    b += q.b * wgt;
                    wsum += wgt;
                }
                p.C[y * p.W + x] = new Color32(Byte8(Mathf.Lerp(c.r, r / wsum, amount)), Byte8(Mathf.Lerp(c.g, g / wsum, amount)),
                    Byte8(Mathf.Lerp(c.b, b / wsum, amount)), c.a);
            }
        }

        // 세운 면 아래쪽에 앉은 때와 그늘
        private static void GrimeUp(PixelCanvas p, float amount, float height = 0.28f)
        {
            for (int y = 0; y < p.H; y++)
            {
                float t = y / (float)Mathf.Max(1, p.H - 1);
                if (t >= height) break;
                float k = 1f - amount * Mathf.Pow(1f - t / height, 1.6f);
                for (int x = 0; x < p.W; x++)
                    if (p.Get(x, y).a > 0)
                        p.Scale(x, y, k * (0.96f + 0.08f * p.Rand()));
            }
        }

        // 앞에서 본 원기둥 면의 음영 (가운데가 밝고 양옆이 어둡다)
        private static void CylinderShade(PixelCanvas p, int x0, int w, int y0, int h, float edge = 0.6f, float light = 0.35f)
        {
            for (int x = x0; x < x0 + w; x++)
            {
                float u = (x - x0 + 0.5f) / w * 2f - 1f;
                float k = Mathf.Lerp(edge, 1.08f, Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)));
                if (Mathf.Abs(u + light) < 0.12f) k *= 1.18f; // 빛 받는 줄
                for (int y = y0; y < y0 + h; y++)
                    if (p.Inside(x, y) && p.Get(x, y).a > 0)
                        p.Scale(x, y, k);
            }
        }

        // 오래된 인화 사진: 대비가 낮고 누렇게 바랬고, 가장자리가 어둡고, 결이 거칠다.
        private static void PrintFade(PixelCanvas p, float fade, Color tint, float vignette, float grain)
        {
            for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                Color32 c = p.Get(x, y);
                if (c.a == 0) continue;
                float u = (x + 0.5f) / p.W * 2f - 1f, v = (y + 0.5f) / p.H * 2f - 1f;
                float vig = 1f - vignette * Mathf.Clamp01((u * u + v * v - 0.35f) / 1.4f);
                float n = 1f + (p.Rand() * 2f - 1f) * grain;
                float r = Mathf.Lerp(c.r, 150f, fade) * tint.r * vig * n;
                float g = Mathf.Lerp(c.g, 146f, fade) * tint.g * vig * n;
                float b = Mathf.Lerp(c.b, 136f, fade) * tint.b * vig * n;
                p.Set(x, y, new Color32(Byte8(r), Byte8(g), Byte8(b), c.a));
            }
        }

        // 사진 한 장에서 불투명한 부분만 잘라 w×h로 줄인다 (가장자리 투명 여백을 뺀다).
        private static PixelCanvas PhotoCut(string path, int w, int h, Color32 fallback, int seed, float pad = 0f)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return Photo(path, w, h, fallback, null, seed);
            if (!PhotoPixels.TryGetValue(path, out Color32[] src)) PhotoPixels[path] = src = PixelCanvas.ReadPixels(tex);
            int minX = tex.width, minY = tex.height, maxX = 0, maxY = 0;
            for (int y = 0; y < tex.height; y += 2)
            for (int x = 0; x < tex.width; x += 2)
            {
                if (src[y * tex.width + x].a < 128) continue;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
            if (maxX <= minX || maxY <= minY) return Photo(path, w, h, fallback, null, seed);
            var crop = Rect.MinMaxRect((minX - pad) / tex.width, (minY - pad) / tex.height, (maxX + 1 + pad) / tex.width, (maxY + 1 + pad) / tex.height);
            return Photo(path, w, h, fallback, crop, seed);
        }

        // 사진에서 바로 만든 그림: 저장할 때 사진 마감(PhotoFinish)을 다시 입히지 않는다.
        private static void SaveRaw(PixelCanvas p, string name, bool repeat = false)
        {
            PhotoFinish.Raw.Add(name.ToLowerInvariant());
            Save(p, name, repeat);
        }

        private static void SaveRawProp(PixelCanvas p, string name)
        {
            PhotoFinish.Raw.Add(name.ToLowerInvariant());
            p.Save(PropDir + name + ".png", false);
        }

        // 가장자리가 부드러운 모양 채우기용: 타원 안쪽이면 1, 바깥 1px에서 0으로
        private static float SoftEllipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float edge = 1f / Mathf.Max(1f, Mathf.Min(rx, ry));
            return Mathf.Clamp01((1f - d) / edge + 0.5f);
        }

        #endregion

        #region 병원 집기 (사진 재질)

        // FurnishArt의 EquipmentArt·PosterArt 뒤에 부른다. 예전 만화풍 그림을 사진 재질로 다시 그린 것들.
        private static void PhotoEquipmentArt()
        {
            CrashCartArt();
            MedWasteBinArt();
            ExtinguisherBoxArt();
            AedBoxArt();
            FirstAidArt();
            VendingArt(v => SaveRaw(v, "vending_plain"), false, 7710);
            DoorMetalArt();

            // 경광등: 사진(HospitalWallProps 16_emergency_light)을 그대로 줄여 쓴다
            PixelCanvas siren = PhotoCut(WallPropPhotos + "16_emergency_light.png", 24, 16, Rgb(120, 40, 34), 7740);
            Grade(siren, 0.8f, 0.85f, Color.white);
            SaveRaw(siren, "siren_red");

            // 손 씻기 안내: 사진 포스터(HospitalWallProps 10_poster_handwashing)
            PixelCanvas hands = PhotoCut(WallPropPhotos + "10_poster_handwashing.png", 96, 120, Rgb(210, 204, 186), 7741);
            Grade(hands, 0.86f, 0.8f, new Color(1f, 0.98f, 0.92f));
            SaveRaw(hands, "poster_hands");
        }

        // 응급 카트 앞면 (0.62 × 0.98 m): 빨간 칠 철판 서랍 다섯, 회색 플라스틱 윗판, 아래 고무 범퍼.
        // 칠은 바랬고 손 닿는 손잡이 둘레가 닳았다. 서랍 틈은 검은 선이 아니라 그늘이다.
        private static void CrashCartArt()
        {
            PixelCanvas p = PhotoSurface(48, 56, Mat.Paint, Rgb(116, 42, 36), 7406, 1.15f, 0.25f);
            PhotoRect(p, 0, 50, 48, 6, Mat.Plastic, Rgb(86, 88, 86), 7407);
            Relief(p, 0, 50, 48, 6, false, 0.1f);
            ShadeRect(p, 0, 49, 48, 1, 0.6f);
            PhotoRect(p, 0, 0, 48, 4, Mat.Rubber, Rgb(42, 42, 42), 7408);
            for (int d = 0; d < 5; d++)
            {
                int y = 5 + d * 9;
                ShadeRect(p, 1, y - 1, 46, 1, 0.58f);
                Relief(p, 2, y, 44, 8, false, 0.12f);
                ShadeRect(p, 12, y + 5, 24, 2, 0.6f);
                ShadeRect(p, 12, y + 4, 24, 1, 1.2f);
                for (int i = 0; i < 8; i++) p.Blend(p.Rand(13, 35), y + p.Rand(3, 8), Rgb(158, 116, 104), 0.22f);
            }
            // 맨 위 서랍의 이름표와 노란 잠금 봉인
            PhotoRect(p, 4, 42, 8, 3, Mat.Card, Rgb(196, 190, 170), 7409, 0.4f);
            p.Rect(5, 43, 5, 1, Rgb(112, 108, 98));
            p.Rect(40, 41, 2, 5, Rgb(176, 140, 44));
            p.Scratches(16, 0.16f);
            for (int i = 0; i < 4; i++) p.Drip(p.Rand(3, 45), p.Rand(18, 46), p.Rand(4, 10), Rgb(72, 34, 26), 0.3f);
            GrimeUp(p, 0.22f);
            Soften(p, 0.3f);
            SaveRaw(p, "crash_cart");
        }

        // 의료폐기물 통 (빨간 플라스틱, 뚜껑, 앞에 붙인 누런 표지)
        private static void MedWasteBinArt()
        {
            PixelCanvas p = PhotoSurface(24, 32, Mat.Plastic, Rgb(136, 58, 42), 7402, 0.55f);
            ShadeRect(p, 0, 26, 24, 6, 0.84f);
            ShadeRect(p, 0, 25, 24, 1, 0.62f);
            ShadeRect(p, 0, 31, 24, 1, 1.14f);
            for (int x = 3; x < 24; x += 6) ShadeRect(p, x, 3, 1, 20, 0.88f); // 몸통의 세로 골
            PhotoRect(p, 5, 9, 14, 11, Mat.Card, Rgb(196, 168, 74), 7403, 0.5f);
            // 표지의 생물재해 표시와 글줄: 이 크기에서는 작은 검은 얼룩과 줄로만 읽힌다
            p.Ring(12f, 16.5f, 1.8f, Rgb(40, 36, 28), 0.8f);
            p.Ring(10.4f, 14.2f, 1.5f, Rgb(40, 36, 28), 0.7f);
            p.Ring(13.6f, 14.2f, 1.5f, Rgb(40, 36, 28), 0.7f);
            p.Rect(7, 11, 10, 1, Rgb(96, 84, 52));
            // 귀퉁이가 들뜬 표지
            p.Blend(18, 19, Rgb(220, 206, 160), 0.6f);
            p.Scratches(6, 0.14f);
            GrimeUp(p, 0.2f);
            Soften(p, 0.35f);
            SaveRaw(p, "bin_med");
        }

        // 벽 소화기함: 빨간 칠 철틀, 유리문 안에 소화기, 위에 '소화기' 글자
        private static void ExtinguisherBoxArt()
        {
            PixelCanvas p = PhotoSurface(28, 52, Mat.Paint, Rgb(120, 36, 32), 7506, 1.05f, 0.25f);
            // 유리문 안: 어두운 함 속과 소화기 몸통
            PhotoRect(p, 3, 3, 22, 37, Mat.Paint, Rgb(54, 30, 28), 7516, 0.6f);
            Relief(p, 3, 3, 22, 37, true, 0.18f);
            var body = PhotoSurface(10, 24, Mat.Paint, Rgb(140, 40, 34), 7526, 0.8f, 0.2f);
            CylinderShade(body, 0, 10, 0, 24, 0.55f, 0.4f);
            Paste(p, body, 9, 6);
            p.Rect(10, 30, 8, 3, Rgb(40, 40, 40)); // 손잡이·밸브
            p.Rect(12, 33, 4, 2, Rgb(30, 30, 30));
            p.Rect(11, 19, 6, 5, Rgb(176, 170, 150)); // 사용법 딱지
            p.Line(18, 31, 21, 26, Rgb(30, 30, 30), 0.8f); // 호스
            p.Line(21, 26, 20, 12, Rgb(30, 30, 30), 0.8f);
            // 유리: 옅은 반사와 사선 빛
            p.RectBlend(3, 3, 22, 37, Rgb(150, 164, 164), 0.1f);
            p.Line(5, 36, 22, 10, Rgb(220, 228, 226), 0.16f);
            p.Line(5, 32, 18, 12, Rgb(220, 228, 226), 0.1f);
            // 위 글자판
            Relief(p, 2, 42, 24, 9, false, 0.1f);
            HangulText.Centered(p, 14, 42, "소화기", Rgb(206, 196, 178));
            p.Scratches(8, 0.15f);
            GrimeUp(p, 0.18f);
            Soften(p, 0.25f);
            SaveRaw(p, "extinguisher_box");
        }

        // 자동심장충격기 함: 흰 칠 철함, 위에 초록 띠와 AED 글자, 유리문 안에 노란 기계
        private static void AedBoxArt()
        {
            PixelCanvas p = PhotoSurface(32, 36, Mat.Paint, Rgb(184, 184, 176), 7507, 0.9f, 0.3f);
            PhotoRect(p, 0, 26, 32, 10, Mat.Paint, Rgb(46, 98, 66), 7517, 0.9f);
            Relief(p, 0, 26, 32, 10, false, 0.08f);
            p.Text(10, 29, "AED", Rgb(214, 212, 200));
            PhotoRect(p, 3, 3, 26, 21, Mat.Paint, Rgb(70, 72, 70), 7527, 0.5f);
            Relief(p, 3, 3, 26, 21, true, 0.18f);
            var machine = PhotoSurface(16, 13, Mat.Plastic, Rgb(176, 150, 58), 7537, 0.45f);
            Relief(machine, 0, 0, 16, 13, false, 0.12f);
            machine.Rect(3, 6, 6, 4, Rgb(44, 46, 44)); // 패드 그림 창
            machine.Rect(11, 7, 3, 3, Rgb(140, 50, 40)); // 전원 단추
            Paste(p, machine, 8, 6);
            p.RectBlend(3, 3, 26, 21, Rgb(160, 172, 172), 0.1f);
            p.Line(5, 22, 20, 5, Rgb(226, 232, 230), 0.14f);
            GrimeUp(p, 0.16f);
            Soften(p, 0.25f);
            SaveRaw(p, "aed_box");
        }

        // 벽 구급함: 누렇게 바랜 흰 법랑 철함, 빨간 십자, 위 경첩
        private static void FirstAidArt()
        {
            PixelCanvas p = PhotoSurface(28, 24, Mat.Paint, Rgb(196, 192, 180), 7508, 0.9f, 0.35f);
            Relief(p, 1, 1, 26, 21, false, 0.12f);
            ShadeRect(p, 0, 22, 28, 1, 0.7f);
            var cross = PhotoSurface(14, 14, Mat.Paint, Rgb(142, 42, 36), 7518, 0.7f, 0.2f);
            for (int y = 0; y < 14; y++)
            for (int x = 0; x < 14; x++)
            {
                bool bar = (x >= 4 && x < 10) || (y >= 4 && y < 10);
                if (bar) p.Set(7 + x, 4 + y, cross.Get(x, y));
            }
            p.Rect(3, 22, 3, 1, Rgb(90, 90, 86));
            p.Rect(22, 22, 3, 1, Rgb(90, 90, 86));
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(3, 25), p.Rand(8, 21), p.Rand(3, 7), Rgb(120, 84, 56), 0.28f);
            GrimeUp(p, 0.14f);
            Soften(p, 0.3f);
            SaveRaw(p, "first_aid");
        }

        // 음료 자판기 앞면 (0.92 × 1.85 m): 바랜 검붉은 칠 몸통, 위 큰 유리창 안에 견본 깡통 줄, 오른쪽 동전 판, 아래 꺼내는 구멍.
        // 깡통은 색이 바래 비슷비슷하고, 유리에 빛이 비스듬히 비친다. label이면 위 띠에 바랜 상표 자국을 남긴다.
        private static void VendingArt(System.Action<PixelCanvas> save, bool label, int seed)
        {
            PixelCanvas p = PhotoSurface(48, 96, Mat.Paint, Rgb(104, 36, 32), seed, 1.1f, 0.25f);
            // 견본 창
            PhotoRect(p, 4, 34, 31, 58, Mat.Paint, Rgb(22, 24, 26), seed + 1, 0.5f);
            Relief(p, 4, 34, 31, 58, true, 0.2f);
            Color32[] cans = { Rgb(150, 60, 50), Rgb(70, 96, 128), Rgb(170, 150, 80), Rgb(80, 120, 84), Rgb(176, 170, 156), Rgb(120, 70, 60) };
            for (int row = 0; row < 5; row++)
            {
                int y = 37 + row * 11;
                PhotoRect(p, 5, y - 1, 29, 1, Mat.Plastic, Rgb(120, 118, 110), seed + 10 + row, 0.3f); // 선반 턱
                for (int col = 0; col < 4; col++)
                {
                    var can = PhotoSurface(5, 7, Mat.Plastic, cans[(row * 3 + col * 2 + seed) % cans.Length], seed + 20 + row * 4 + col, 0.4f, 0.1f);
                    CylinderShade(can, 0, 5, 0, 7, 0.55f, 0.5f);
                    can.Rect(0, 6, 5, 1, Rgb(150, 150, 146)); // 뚜껑
                    Paste(p, can, 7 + col * 7, y + 1);
                    p.Rect(7 + col * 7, y - 1, 4, 1, Rgb(150, 146, 120)); // 값표
                }
            }
            p.RectBlend(4, 34, 31, 58, Rgb(140, 150, 156), 0.12f);
            p.Line(6, 88, 30, 42, Rgb(206, 214, 216), 0.18f);
            p.Line(8, 90, 32, 46, Rgb(206, 214, 216), 0.1f);
            // 동전 판 (회색 쇠판, 투입구, 반환 레버, 단추 한 줄)
            PhotoRect(p, 37, 54, 8, 26, Mat.Metal, Rgb(120, 122, 118), seed + 2);
            Relief(p, 37, 54, 8, 26, false, 0.12f);
            p.Rect(40, 72, 2, 5, Rgb(26, 26, 26));
            p.Rect(39, 64, 4, 2, Rgb(60, 60, 58));
            for (int y = 57; y < 62; y += 2) p.Rect(39, y, 4, 1, Rgb(84, 86, 84));
            // 아래 꺼내는 구멍과 위 띠
            PhotoRect(p, 6, 6, 34, 12, Mat.Plastic, Rgb(32, 32, 32), seed + 3, 0.4f);
            Relief(p, 6, 6, 34, 12, true, 0.22f);
            ShadeRect(p, 6, 16, 34, 2, 1.15f);
            PhotoRect(p, 4, 22, 36, 8, Mat.Plastic, Rgb(188, 184, 170), seed + 4, 0.4f);
            // 띠의 상표는 햇볕에 바래 붉은 얼룩만 남았다 (36픽셀 띠에 한글을 쓰면 '음료'가 '음표'처럼 뭉개진다)
            if (label)
            {
                p.RectBlend(9, 24, 26, 4, Rgb(150, 52, 44), 0.5f);
                p.RectBlend(12, 25, 9, 2, Rgb(120, 40, 36), 0.4f);
            }
            p.Scratches(18, 0.16f);
            GrimeUp(p, 0.24f, 0.2f);
            Soften(p, 0.25f);
            save(p);
        }

        // 맨 철문 (반입실·물류 통로·기계실): 회색 칠 철판, 아래 발판, 손잡이 쪽 밀판, 문틀 쪽 경첩 셋.
        // 예전에는 만화풍 Door.png였다.
        private static void DoorMetalArt()
        {
            PixelCanvas p = PhotoSurface(64, 64, Mat.Metal, Rgb(112, 116, 112), 7750, 0.9f, 0.3f);
            Relief(p, 2, 2, 60, 61, false, 0.1f);
            PhotoRect(p, 4, 3, 56, 9, Mat.Metal, Rgb(140, 140, 134), 7751, 0.7f); // 발판
            Relief(p, 4, 3, 56, 9, false, 0.1f);
            PhotoRect(p, 48, 24, 8, 14, Mat.Metal, Rgb(150, 150, 144), 7752, 0.6f); // 밀판
            Relief(p, 48, 24, 8, 14, false, 0.12f);
            p.Rect(50, 30, 4, 2, Rgb(56, 58, 56)); // 손잡이
            ShadeRect(p, 50, 29, 4, 1, 0.75f);
            foreach (int y in new[] { 10, 32, 54 }) p.Rect(3, y, 2, 4, Rgb(80, 82, 78)); // 경첩
            for (int i = 0; i < 5; i++) p.Drip(p.Rand(6, 58), p.Rand(30, 60), p.Rand(6, 16), Rgb(96, 66, 44), 0.3f);
            ShadeRect(p, 44, 20, 16, 22, 0.94f); // 손때
            p.Scratches(20, 0.18f);
            GrimeUp(p, 0.22f, 0.2f);
            Soften(p, 0.2f);
            SaveRaw(p, "door_metal");
        }

        #endregion

        #region 액자 사진

        // 벽 액자 속 그림 셋. 아이가 그린 듯한 그림이 아니라 바랜 인화 사진이다. 사진 조각을 이어 붙여 만든다.
        // (테두리와 속지는 PictureFrame이 두른다)
        private static void PhotoPictures()
        {
            LakePhotoArt();
            FlowerPhotoArt();
            StaffPhotoArt();
        }

        // 산과 호수: 흐린 하늘, 안개 낀 바위산(콘크리트 사진 결), 물가의 나무(나뭇잎 사진), 물에 비친 산, 앞 풀밭(잔디 사진)
        private static void LakePhotoArt()
        {
            const int w = 84, h = 60, horizon = 24;
            var p = new PixelCanvas(w, h, 7801);
            PixelCanvas rock = Photo(ConcretePhoto, w, 36, Rgb(90, 96, 96), new Rect(0.25f, 0.3f, 0.5f, 0.25f), 7801);
            PixelCanvas grass = Photo(GrassPhoto, w, 10, Rgb(70, 86, 52), new Rect(0.3f, 0.4f, 0.4f, 0.06f), 7802);
            PixelCanvas trees = Photo(LeafPhoto, w, 12, Rgb(50, 70, 44), new Rect(0.1f, 0.3f, 0.8f, 0.2f), 7803);
            float rockMean = 0f;
            foreach (Color32 c in rock.C) rockMean += Luma(c);
            rockMean = Mathf.Max(1f, rockMean / rock.C.Length);
            var ridge = new float[w];
            for (int x = 0; x < w; x++)
                ridge[x] = 11f + 9f * Mathf.Abs(Mathf.Sin(x * 0.055f + 0.5f)) + 3.5f * Mathf.Sin(x * 0.17f + 1.3f) + 1.2f * Mathf.Sin(x * 0.61f);
            Color32 skyTop = Rgb(118, 134, 146), haze = Rgb(176, 182, 182);
            Color MountainAt(int x, int y)
            {
                float above = y - horizon;
                if (above < 0f || above > ridge[x]) return Color.clear;
                float k = Luma(rock.Get(x, Mathf.Clamp((int)above, 0, rock.H - 1))) / rockMean;
                Color baseC = new Color(76 / 255f, 86 / 255f, 92 / 255f) * Mathf.Lerp(0.8f, 1.2f, Mathf.Clamp01((k - 0.7f) / 0.6f));
                if (above > ridge[x] * 0.7f && ridge[x] > 15f && k > 0.95f) baseC = Color.Lerp(baseC, new Color(0.82f, 0.83f, 0.82f), 0.7f);
                baseC = Color.Lerp(baseC, haze, 0.3f);
                baseC.a = 1f;
                return baseC;
            }
            Color SkyAt(int y) => Color.Lerp(haze, skyTop, Mathf.Clamp01((y - horizon) / (float)(h - horizon)));
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c;
                if (y >= horizon)
                {
                    Color m = MountainAt(x, y);
                    c = m.a > 0f ? m : SkyAt(y);
                }
                else if (y >= 9)
                {
                    // 물: 수평선 위를 거꾸로 비춘다. 어둡고 푸르고, 가로 물결에 흔들린다.
                    int my = horizon + (horizon - y);
                    int wob = Mathf.RoundToInt(Mathf.Sin(y * 1.7f + x * 0.05f) * 1.2f);
                    int mx = Mathf.Clamp(x + wob, 0, w - 1);
                    Color m = MountainAt(mx, my);
                    c = (m.a > 0f ? m : SkyAt(my)) * 0.72f;
                    c = Color.Lerp(c, new Color(0.3f, 0.38f, 0.42f), 0.25f);
                    if (((x * 7 + y * 13) % 11) == 0) c *= 1.12f;
                }
                else c = (Color)grass.Get(x, y) * 0.78f;
                c.a = 1f;
                p.Set(x, y, c);
            }
            // 물가의 나무 줄: 나뭇잎 사진을 수평선에 얹는다
            for (int y = 0; y < trees.H; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 t = trees.Get(x, y);
                float rise = 3f + 2.5f * Mathf.Sin(x * 0.21f) + 1.5f * Mathf.Sin(x * 0.53f + 2f);
                if (t.a < 140 || y > rise + 2f) continue;
                int py = horizon - 1 + y;
                p.Set(x, py, Tint(Rgb(t.r, t.g, t.b), 0.55f));
                p.Set(x, horizon - 2 - y, Tint(Rgb(t.r, t.g, t.b), 0.38f)); // 물에 비친 나무
            }
            Soften(p, 0.45f);
            PrintFade(p, 0.18f, new Color(1.05f, 1f, 0.86f), 0.35f, 0.06f);
            SaveRaw(p, "pic_lake");
        }

        // 꽃병 정물: 어두운 벽, 나무 탁자(나무판 사진), 유리 꽃병, 꽃과 잎(사과나무 잎 사진의 잎과 붉은 열매)
        private static void FlowerPhotoArt()
        {
            const int w = 60, h = 72;
            var p = new PixelCanvas(w, h, 7802);
            PixelCanvas wall = PhotoSurface(w, h, Mat.Paint, Rgb(84, 76, 64), 7811, 0.7f, 0.2f);
            Paste(p, wall, 0, 0);
            p.VGradient(0.8f, 1.08f);
            PixelCanvas table = PhotoSurface(w, 16, Mat.Wood, Rgb(104, 74, 50), 7812, 0.9f, 0.4f);
            Paste(p, table, 0, 0);
            ShadeRect(p, 0, 15, w, 1, 1.25f);
            // 탁자에 진 그림자
            for (int y = 8; y < 16; y++)
            for (int x = 30; x < 50; x++)
                p.Scale(x, y, 0.82f);
            // 유리 꽃병
            var vase = PhotoSurface(14, 22, Mat.Ceramic, Rgb(92, 112, 112), 7813, 0.4f, 0.2f);
            CylinderShade(vase, 0, 14, 0, 22, 0.55f, 0.45f);
            for (int y = 0; y < 9; y++) vase.RectBlend(0, y, 14, 1, Rgb(70, 86, 70), 0.35f); // 탁한 물
            Paste(p, vase, 23, 12);
            ShadeRect(p, 22, 33, 16, 2, 1.12f);
            // 꽃과 잎: 사과나무 잎 사진을 꽃다발 모양 안에만 깐다 (잎과 붉은 열매가 시든 꽃처럼 보인다)
            PixelCanvas bloom = Photo(AppleLeafPhoto, 44, 36, Rgb(80, 96, 60), new Rect(0.15f, 0.15f, 0.7f, 0.7f), 7814);
            for (int y = 0; y < 36; y++)
            for (int x = 0; x < 44; x++)
            {
                float m = SoftEllipse(x, y, 22f, 16f, 19f + 2.5f * Mathf.Sin(y * 0.7f), 15f);
                Color32 b = bloom.Get(x, y);
                if (m < 0.5f || b.a < 140) continue;
                p.Set(8 + x, 33 + y, Tint(Rgb(b.r, b.g, b.b), 0.62f));
            }
            for (int i = 0; i < 6; i++) p.Line(30, 33, 18 + i * 5, 40 + p.Rand(0, 4), Rgb(56, 70, 40), 0.6f); // 줄기
            Soften(p, 0.4f);
            PrintFade(p, 0.15f, new Color(1.06f, 1f, 0.84f), 0.4f, 0.06f);
            SaveRaw(p, "pic_flowers");
        }

        // 직원 단체 사진: 병원 현관 앞에 흰 가운 여섯. 맨 오른쪽 얼굴만 볼펜으로 지워져 있다.
        // 건물은 페인트 벽 사진, 바닥은 콘크리트 사진, 사람은 흐릿한 덩어리 (오래되고 초점이 나간 인화 사진)
        private static void StaffPhotoArt()
        {
            const int w = 84, h = 58;
            var p = new PixelCanvas(w, h, 7803);
            Paste(p, PhotoSurface(w, h, Mat.Paint, Rgb(170, 170, 162), 7821, 0.8f, 0.2f), 0, 0);
            Paste(p, PhotoSurface(w, 14, Mat.Plastic, Rgb(118, 116, 110), 7822, 0.8f), 0, 0);
            ShadeRect(p, 0, 50, w, 8, 0.86f); // 처마 그늘
            for (int wx = 10; wx < 76; wx += 11)
            {
                PhotoRect(p, wx, 38, 7, 10, Mat.Plastic, Rgb(88, 98, 106), 7823 + wx, 0.6f);
                Relief(p, wx, 38, 7, 10, true, 0.12f);
            }
            PhotoRect(p, 36, 14, 12, 20, Mat.Paint, Rgb(64, 70, 76), 7830, 0.6f); // 현관
            PixelCanvas coat = PhotoSurface(12, 22, Mat.Plastic, Rgb(214, 212, 204), 7831, 0.4f);
            for (int i = 0; i < 6; i++)
            {
                float cx = 9 + i * 13 + (i % 3 - 1) * 0.6f;
                bool back = i % 2 == 1;
                float feet = back ? 12f : 6f;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    // 다리 (어두운 바지)
                    if (fy > feet - 6f && fy < feet && Mathf.Abs(fx - cx) < 4.2f && Mathf.Abs(fx - cx) > 0.6f)
                        p.Set(x, y, Rgb(58, 58, 62));
                    // 가운: 어깨가 둥근 몸통
                    float body = SoftEllipse(fx, fy, cx, feet + 10f, 5.4f, 11f);
                    if (body > 0.5f && fy > feet - 0.5f && fy < feet + 19f)
                    {
                        Color32 cc = coat.Get(Mathf.Clamp(x - (int)cx + 6, 0, 11), Mathf.Clamp(y - (int)feet, 0, 21));
                        float shade = Mathf.Lerp(0.72f, 1.05f, Mathf.Clamp01(1f - Mathf.Abs(fx - cx + 1f) / 5.4f));
                        p.Set(x, y, Tint(cc, shade));
                    }
                    // 머리 (살빛, 위쪽 절반은 머리카락)
                    float head = SoftEllipse(fx, fy, cx, feet + 22.5f, 3.4f, 4f);
                    if (head > 0.5f)
                        p.Set(x, y, fy > feet + 23.5f ? Rgb(48, 40, 36) : Tint(Rgb(190, 164, 142), fx < cx ? 1.04f : 0.88f));
                }
                if (i < 5) continue;
                for (int s = 0; s < 16; s++)
                    p.Line((int)cx - 4 + p.Rand(0, 3), (int)feet + 19 + p.Rand(0, 3), (int)cx + 3 + p.Rand(0, 3), (int)feet + 25 + p.Rand(0, 3),
                        Rgb(30, 32, 70), 0.85f);
            }
            Soften(p, 0.55f);
            Soften(p, 0.3f);
            PrintFade(p, 0.22f, new Color(1.06f, 1f, 0.86f), 0.4f, 0.08f);
            p.Scratches(5, 0.25f);
            SaveRaw(p, "pic_staff");
        }

        #endregion

        #region 책상 위 물건·카트 (저폴리 메시와 상자 그림)

        // LowPolyFixtures와 IntroBuilder.DeskThings가 쓰는 그림. 메시 아틀라스는 왼쪽 아래 몸통, 오른쪽 아래 뚜껑, 왼쪽 위 앞 그림, 오른쪽 위 테두리.
        private static void SmallThingArt()
        {
            // 스테인리스 막대·판 (카트 다리, 무영등 기둥)
            PixelCanvas steel = PhotoSurface(16, 32, Mat.Metal, Rgb(164, 166, 162), 7901, 0.55f, 0.15f);
            for (int x = 0; x < 16; x++)
            {
                float k = 0.94f + 0.12f * Mathf.Sin(x * 1.7f);
                for (int y = 0; y < 32; y++) steel.Scale(x, y, k);
            }
            SaveRaw(steel, "steel_brushed");
            PixelCanvas shelf = PhotoSurface(48, 32, Mat.Metal, Rgb(170, 172, 168), 7902, 0.5f, 0.15f);
            for (int i = 0; i < 4; i++) shelf.Stain(shelf.Rand(6, 42), shelf.Rand(6, 26), shelf.Rand(3, 6), Rgb(120, 116, 104), 0.18f); // 물 자국
            Relief(shelf, 0, 0, 48, 32, true, 0.12f);
            shelf.Scratches(10, 0.12f);
            SaveRaw(shelf, "trolley_shelf");
            PixelCanvas lip = PhotoSurface(32, 8, Mat.Metal, Rgb(150, 152, 148), 7903, 0.5f);
            ShadeRect(lip, 0, 7, 32, 1, 1.2f);
            ShadeRect(lip, 0, 0, 32, 1, 0.7f);
            SaveRaw(lip, "trolley_lip");
            SaveRaw(PhotoSurface(8, 8, Mat.Rubber, Rgb(38, 38, 38), 7904), "rubber_dark");
            // 곡반 윗면: 콩팥 모양 오목한 스테인리스 그릇
            PixelCanvas dish = PhotoSurface(24, 16, Mat.Metal, Rgb(176, 178, 174), 7905, 0.45f);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 24; x++)
            {
                float m = SoftEllipse(x + 0.5f, y + 0.5f, 12f, 8f, 9.5f, 5.2f) - SoftEllipse(x + 0.5f, y + 0.5f, 12f, 12.5f, 4f, 3f) * 0.8f;
                if (m > 0.5f) dish.Scale(x, y, y > 8 ? 0.8f : 0.92f); // 오목한 안쪽: 위쪽 벽에 그늘
            }
            SaveRaw(dish, "dish_top");

            // 유리병 둘: 맑은 수액병, 갈색 시약병 (몸통에 종이 상표)
            GlassAtlas("mesh_bottle_clear", Rgb(168, 180, 176), Rgb(186, 192, 184), 0.55f, Rgb(212, 210, 200), true, 7910);
            GlassAtlas("mesh_bottle_brown", Rgb(84, 50, 28), Rgb(70, 40, 22), 0.7f, Rgb(40, 40, 40), true, 7911);
            // 비커와 삼각 플라스크 (맑은 유리, 액체는 탁한 색)
            GlassAtlas("mesh_beaker", Rgb(170, 182, 182), Rgb(150, 110, 60), 0.4f, Rgb(170, 182, 182), false, 7912);
            GlassAtlas("mesh_flask", Rgb(170, 182, 182), Rgb(90, 120, 80), 0.35f, Rgb(170, 182, 182), false, 7913);
            // 꽃병: 초록빛 유리, 고인 물
            GlassAtlas("mesh_vase", Rgb(104, 126, 116), Rgb(92, 104, 80), 0.45f, Rgb(104, 126, 116), false, 7914);

            // 머그잔: 바랜 흰 도기, 커피 자국이 흘러내렸다. 뚜껑 칸은 식은 커피.
            PixelCanvas mug = PhotoSurface(32, 32, Mat.Ceramic, Rgb(194, 188, 174), 7920, 0.4f, 0.2f);
            mug.RectBlend(0, 14, 32, 6, Rgb(120, 60, 50), 0.35f); // 바랜 무늬 띠
            for (int i = 0; i < 4; i++) mug.Drip(mug.Rand(2, 30), 31, mug.Rand(5, 14), Rgb(96, 64, 40), 0.35f);
            mug.RectBlend(0, 30, 32, 2, Rgb(110, 76, 50), 0.4f);
            PixelCanvas coffee = PhotoSurface(32, 32, Mat.Ceramic, Rgb(40, 28, 20), 7921, 0.3f);
            coffee.Rect(0, 0, 32, 18, Rgb(178, 172, 158)); // 목 칸(안 씀)은 도기 색
            PixelCanvas rim = PhotoSurface(32, 32, Mat.Ceramic, Rgb(200, 194, 180), 7922, 0.3f);
            SaveAtlas("mesh_mug", mug, coffee, rim, rim);

            // 현미경: 크림색 법랑 몸통, 검은 재물대·경통
            SaveRaw(PhotoSurface(16, 16, Mat.Ceramic, Rgb(190, 184, 166), 7930, 0.45f, 0.2f), "scope_body");
            PixelCanvas scopeDark = PhotoSurface(16, 16, Mat.Paint, Rgb(40, 42, 44), 7931, 0.6f);
            ShadeRect(scopeDark, 0, 15, 16, 1, 1.4f);
            SaveRaw(scopeDark, "scope_dark");
            PixelCanvas lens = PhotoSurface(8, 8, Mat.Metal, Rgb(150, 150, 146), 7932, 0.4f);
            SaveRaw(lens, "scope_chrome");

            // 시험관 꽂이: 흰 플라스틱 받침 (앞·옆·위), 시험관 줄 (투명 바탕, 아래는 검붉게 굳은 피, 위는 색 뚜껑)
            PixelCanvas rack = PhotoSurface(32, 8, Mat.Plastic, Rgb(196, 196, 190), 7940, 0.4f);
            Relief(rack, 0, 0, 32, 8, false, 0.12f);
            SaveRaw(rack, "rack_white");
            PixelCanvas rackTop = PhotoSurface(32, 12, Mat.Plastic, Rgb(200, 200, 194), 7941, 0.4f);
            for (int i = 0; i < 8; i++) rackTop.Rect(2 + i * 4, 5, 2, 2, Rgb(60, 52, 48));
            SaveRaw(rackTop, "rack_white_top");
            var tubes = new PixelCanvas(32, 16, 7942);
            tubes.Fill(Clear);
            Color32[] caps = { Rgb(128, 44, 40), Rgb(150, 132, 64), Rgb(90, 60, 110), Rgb(60, 90, 130), Rgb(120, 120, 116) };
            for (int i = 0; i < 8; i++)
            {
                int x = 2 + i * 4;
                if (i == 5) continue; // 하나는 빠졌다
                tubes.Rect(x, 0, 2, 13, Rgb(176, 188, 190, 255));
                int blood = i % 3 == 0 ? 8 : 5;
                tubes.Rect(x, 0, 2, blood, Rgb(96, 20, 20));
                tubes.Rect(x, blood, 2, 1, Rgb(140, 120, 90)); // 혈청 경계
                tubes.Rect(x, 13, 2, 3, caps[(i * 3) % caps.Length]);
                tubes.Scale(x + 1, 6, 0.85f);
            }
            SaveRaw(tubes, "rack_tubes");
        }

        // 유리 원기둥 아틀라스: 몸통(아래는 액체), 뚜껑(목·마개), 앞(상표 칸), 어깨. 유리는 옅고 가장자리가 짙다.
        private static void GlassAtlas(string name, Color32 glass, Color32 liquid, float fill, Color32 cap, bool labelled, int seed)
        {
            PixelCanvas body = PhotoSurface(32, 32, Mat.Ceramic, glass, seed, 0.3f, 0.2f);
            for (int y = 0; y < Mathf.RoundToInt(32 * fill); y++) body.RectBlend(0, y, 32, 1, liquid, 0.55f);
            ShadeRect(body, 0, Mathf.RoundToInt(32 * fill), 32, 1, 1.25f); // 액체 수면
            for (int x = 0; x < 32; x += 8) ShadeRect(body, x + 2, 2, 1, 28, 1.18f); // 유리에 비친 빛 줄
            if (labelled)
            {
                body.RectBlend(0, 8, 32, 12, Rgb(206, 200, 182), 0.85f);
                for (int l = 0; l < 3; l++) body.Rect(4, 11 + l * 3, 14, 1, Rgb(110, 106, 96));
            }
            PixelCanvas lid = PhotoSurface(32, 32, Mat.Plastic, cap, seed + 1, 0.3f);
            PixelCanvas shoulder = PhotoSurface(32, 32, Mat.Ceramic, Tint(glass, 0.9f), seed + 2, 0.3f, 0.2f);
            SaveAtlas(name, body, lid, body, shoulder);
        }

        #endregion

        #region 공용 소품 면 (Textures/Props)

        // 두 옛 씬(ClaudeGameBuilder, Claude2Builder)과 병원 맵이 같이 쓰는 소품 면. 예전 만화풍 그림을 사진 재질로 다시 그렸다.
        // PropPhotoFronts에서 부르고, Claude2Builder.BuildArt도 부른다.
        internal static void PropPhotoArt()
        {
            VendingArt(p => SaveRawProp(p, "vending_front"), true, 2509);
            PixelCanvas vendSide = PhotoSurface(40, 96, Mat.Paint, Rgb(96, 34, 30), 2510, 1.1f, 0.25f);
            ShadeRect(vendSide, 0, 0, 40, 6, 0.6f);
            GrimeUp(vendSide, 0.2f, 0.2f);
            vendSide.Scratches(12, 0.14f);
            SaveRawProp(vendSide, "vending_side");

            ValveArt();
            WheelArt();
            GaugePanelArt();
            DrumArt();
            JerryCanArt();

            PixelCanvas lever = PhotoSurface(8, 8, Mat.Paint, Rgb(126, 40, 34), 710, 0.8f);
            Relief(lever, 0, 0, 8, 8, false, 0.2f);
            SaveRawProp(lever, "lever");
        }

        // 밸브 손잡이: 돌아가는 네 장면. 빨간 칠이 벗겨진 주철 바퀴 (테·살 넷·가운데 축). 투명 바탕.
        private static void ValveArt()
        {
            PixelCanvas iron = PhotoSurface(32, 32, Mat.Paint, Rgb(118, 42, 34), 2601, 1.2f, 0.3f);
            PixelCanvas bare = PhotoSurface(32, 32, Mat.Metal, Rgb(70, 62, 56), 2602, 0.9f);
            for (int f = 0; f < 4; f++)
            {
                var p = new PixelCanvas(32, 32, 2601 + f);
                p.Fill(Clear);
                float turn = f * 22.5f * Mathf.Deg2Rad;
                var light = new Vector2(-0.6f, 0.8f);
                for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    Vector2 d = new(x + 0.5f - 16f, y + 0.5f - 16f);
                    float r = d.magnitude;
                    float shade = 0f;
                    bool solid = false;
                    if (Mathf.Abs(r - 12.4f) < 1.9f)
                    {
                        solid = true;
                        shade = Vector2.Dot(d.normalized * Mathf.Sign(r - 12.4f), light) * 0.3f; // 둥근 테의 턱
                    }
                    else if (r < 3.4f)
                    {
                        solid = true;
                        shade = Vector2.Dot(d / 3.4f, light) * 0.35f;
                    }
                    else if (r < 12.4f)
                    {
                        // 살 넷 = 축을 지나는 두 직선. 두 직선까지 거리 중 가까운 쪽
                        float a = Mathf.Atan2(d.y, d.x) - turn;
                        if (Mathf.Min(Mathf.Abs(Mathf.Sin(a)), Mathf.Abs(Mathf.Cos(a))) * r < 1.15f)
                        {
                            solid = true;
                            shade = -0.05f;
                        }
                    }
                    if (!solid) continue;
                    Color32 c = iron.Get(x, y);
                    // 손이 닿는 테 바깥은 칠이 벗겨져 쇠가 드러났다
                    if (r > 12.4f && Luma(iron.Get((x * 3) % 32, (y * 5) % 32)) > 70f) c = Color32.Lerp(c, bare.Get(x, y), 0.6f);
                    p.Set(x, y, Tint(c, 1f + shade));
                }
                SaveRawProp(p, "valve_" + f);
            }
        }

        // 휠체어 바퀴 (옆에서 본 원): 검은 고무 타이어, 쇠 테, 가는 살. 투명 바탕.
        private static void WheelArt()
        {
            PixelCanvas tyre = PhotoSurface(32, 32, Mat.Rubber, Rgb(34, 34, 34), 2508, 0.6f);
            PixelCanvas metal = PhotoSurface(32, 32, Mat.Metal, Rgb(150, 152, 148), 2518, 0.6f);
            var p = new PixelCanvas(32, 32, 2508);
            p.Fill(Clear);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                Vector2 d = new(x + 0.5f - 16f, y + 0.5f - 16f);
                float r = d.magnitude;
                if (r < 15.2f && r >= 12.6f) p.Set(x, y, Tint(tyre.Get(x, y), r > 14.2f ? 0.85f : 1.1f));
                else if (r < 12.6f && r >= 11.4f) p.Set(x, y, metal.Get(x, y));
                else if (r < 2.4f) p.Set(x, y, Tint(metal.Get(x, y), 0.8f));
                else if (r < 11.4f)
                {
                    float a = Mathf.Atan2(d.y, d.x);
                    if (Mathf.Abs(Mathf.Sin(a * 6f)) * r < 0.6f) p.Set(x, y, Tint(metal.Get(x, y), 0.9f));
                }
            }
            SaveRawProp(p, "wheel");
        }

        // 발전기 계기판: 0 꺼짐, 1~4 연료 눈금. 진회색 칠 철판에 둥근 유리 계기(누렇게 바랜 눈금판, 가는 바늘)와 표시등 둘.
        private static void GaugePanelArt()
        {
            for (int state = 0; state <= 4; state++)
            {
                PixelCanvas p = PhotoSurface(48, 40, Mat.Paint, Rgb(52, 58, 54), 2210, 1.1f, 0.25f);
                Relief(p, 1, 1, 46, 38, false, 0.1f);
                // 계기: 쇠 테 (위 밝고 아래 어둡게), 눈금판은 가장자리로 갈수록 어둡다
                for (int y = 0; y < 40; y++)
                for (int x = 0; x < 48; x++)
                {
                    Vector2 d = new(x + 0.5f - 16f, y + 0.5f - 20f);
                    float r = d.magnitude;
                    if (r < 11.5f && r >= 10f) p.Set(x, y, Tint(Rgb(130, 132, 128), 1f + d.y / 30f - d.x / 60f));
                    else if (r < 10f)
                    {
                        Color32 face = state == 0 ? Rgb(132, 126, 108) : Rgb(196, 186, 154);
                        p.Set(x, y, Tint(face, 1f - r / 40f));
                    }
                }
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.Lerp(200f, -20f, i / 8f) * Mathf.Deg2Rad;
                    int len = i % 2 == 0 ? 2 : 1;
                    for (int k = 0; k < len; k++)
                        p.Blend(16 + Mathf.RoundToInt(Mathf.Cos(a) * (8.5f - k)), 20 + Mathf.RoundToInt(Mathf.Sin(a) * (8.5f - k)),
                            i == 0 ? Rgb(150, 50, 40) : Rgb(50, 46, 40), 0.85f);
                }
                p.Text(10, 9, "E   F", state == 0 ? Rgb(70, 66, 58) : Rgb(60, 56, 48), 0.85f);
                float value = state == 0 ? 0f : (state - 0.5f) / 4f;
                float angle = Mathf.Lerp(200f, -20f, value) * Mathf.Deg2Rad;
                p.Line(16, 20, 16 + Mathf.RoundToInt(Mathf.Cos(angle) * 7.5f), 20 + Mathf.RoundToInt(Mathf.Sin(angle) * 7.5f), Rgb(40, 36, 32), 0.9f);
                p.Set(16, 20, Rgb(30, 30, 30));
                // 유리에 비친 빛
                for (int i = 0; i < 6; i++) p.Blend(10 + i, 26 - i / 2, Rgb(236, 236, 226), 0.25f);
                // 표시등 둘: 쇠 테 안의 둥근 유리. 켜진 등만 밝다.
                PilotLamp(p, 37, 28, state == 0 ? Rgb(40, 54, 44) : Rgb(120, 220, 150), state != 0);
                PilotLamp(p, 37, 16, state == 1 ? Rgb(220, 70, 54) : Rgb(60, 40, 36), state == 1);
                PhotoRect(p, 32, 5, 10, 4, Mat.Metal, Rgb(120, 122, 118), 2219, 0.6f); // 이름판
                p.Scratches(8, 0.14f);
                Soften(p, 0.2f);
                SaveRawProp(p, "gen_panel_" + state);
            }

            static void PilotLamp(PixelCanvas p, int cx, int cy, Color32 glass, bool lit)
            {
                for (int y = cy - 4; y <= cy + 4; y++)
                for (int x = cx - 4; x <= cx + 4; x++)
                {
                    Vector2 d = new(x + 0.5f - cx, y + 0.5f - cy);
                    float r = d.magnitude;
                    if (r < 4f && r >= 3f) p.Set(x, y, Tint(Rgb(140, 142, 138), 1f + d.y / 12f));
                    else if (r < 3f)
                    {
                        float k = lit ? 1.2f - r / 6f : 0.9f + d.y / 12f;
                        p.Set(x, y, Tint(glass, k));
                    }
                }
                p.Blend(cx - 1, cy + 1, Rgb(240, 240, 230), lit ? 0.6f : 0.25f);
            }
        }

        // 경유 드럼통: 바랜 남색 칠 철통, 굴림 띠 둘, 흘러내린 녹, 스프레이로 쓴 '경유'. 윗면은 테와 마개 둘.
        private static void DrumArt()
        {
            PixelCanvas p = PhotoSurface(48, 64, Mat.Paint, Rgb(48, 62, 84), 2301, 1.2f, 0.3f);
            foreach (int y in new[] { 14, 46 })
            {
                ShadeRect(p, 0, y, 48, 1, 0.6f);
                ShadeRect(p, 0, y + 1, 48, 2, 1.18f);
                ShadeRect(p, 0, y + 3, 48, 1, 0.75f);
            }
            CylinderShade(p, 0, 48, 0, 64, 0.62f, 0.4f);
            HangulText.Centered(p, 24, 27, "경유", Rgb(178, 176, 160));
            for (int i = 0; i < 30; i++) p.Blend(p.Rand(14, 34), p.Rand(26, 38), Rgb(48, 62, 84), 0.5f); // 글자가 닳았다
            for (int i = 0; i < 8; i++) p.Drip(p.Rand(1, 47), p.Rand(40, 63), p.Rand(8, 24), Rgb(110, 70, 44), 0.45f);
            p.Scratches(18, 0.18f);
            GrimeUp(p, 0.2f, 0.2f);
            Soften(p, 0.2f);
            SaveRawProp(p, "drum_side");

            p = PhotoSurface(32, 32, Mat.Paint, Rgb(50, 64, 86), 2302, 1.1f, 0.3f);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float r = new Vector2(x + 0.5f - 16f, y + 0.5f - 16f).magnitude;
                if (r > 13.5f && r < 15.5f) p.Scale(x, y, r < 14.5f ? 1.2f : 0.7f); // 테
            }
            foreach (var (bx, by, br) in new[] { (22f, 10f, 2.6f), (9f, 21f, 1.8f) })
                for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    if (SoftEllipse(x + 0.5f, y + 0.5f, bx, by, br, br) > 0.5f)
                        p.Set(x, y, Tint(Rgb(120, 118, 110), y > by ? 1.1f : 0.85f));
            p.Stain(14, 16, 6, Rgb(30, 26, 20), 0.45f);
            Soften(p, 0.2f);
            SaveRawProp(p, "drum_top");
        }

        // 철제 기름통(제리캔): 바랜 빨간 칠. 옆면의 X자는 칠한 선이 아니라 눌러 찍은 골 (빛 받는 쪽 밝고 반대쪽 어둡다).
        private static void JerryCanArt()
        {
            PixelCanvas p = PhotoSurface(32, 40, Mat.Paint, Rgb(118, 40, 34), 2303, 1.15f, 0.3f);
            for (int i = 0; i <= 24; i++)
            {
                int x = 4 + i, y1 = 6 + i, y2 = 30 - i;
                p.Scale(x, y1, 1.2f);
                p.Scale(x, y1 - 1, 0.72f);
                p.Scale(x, y2, 1.2f);
                p.Scale(x, y2 - 1, 0.72f);
            }
            Relief(p, 1, 1, 30, 34, false, 0.14f);
            PhotoRect(p, 6, 34, 20, 4, Mat.Paint, Rgb(96, 32, 28), 2313, 0.9f); // 손잡이
            Relief(p, 6, 34, 20, 4, false, 0.12f);
            p.Scratches(12, 0.18f);
            GrimeUp(p, 0.2f);
            Soften(p, 0.2f);
            SaveRawProp(p, "can_front");
            p = PhotoSurface(16, 40, Mat.Paint, Rgb(108, 36, 30), 2304, 1.15f, 0.3f);
            Relief(p, 0, 1, 16, 34, false, 0.12f);
            GrimeUp(p, 0.2f);
            SaveRawProp(p, "can_side");
            p = PhotoSurface(32, 16, Mat.Paint, Rgb(110, 36, 30), 2305, 1.1f, 0.3f);
            PhotoRect(p, 4, 6, 10, 4, Mat.Metal, Rgb(70, 72, 70), 2315, 0.6f); // 주둥이
            Relief(p, 4, 6, 10, 4, false, 0.15f);
            SaveRawProp(p, "can_top");
        }

        #endregion
    }
}
