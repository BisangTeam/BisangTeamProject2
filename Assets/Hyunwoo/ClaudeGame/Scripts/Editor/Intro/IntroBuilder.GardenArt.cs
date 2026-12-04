using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 중앙 정원 그림. 그림 방침(실사 로우폴리, 저장소 맨 위 AGENTS.md)에 따라 사진을 줄여서 만든다.
    // 사진 출처: 팀이 들여온 Retro Shaders Pro의 데모 텍스처 (ambientCG 사진 Bark006·Grass001·Ground067·Concrete024, 담쟁이 잎 TreeLeaves),
    // 원선호의 금속 패널 사진(Seonho/04.Sprite/Tile/Ceil, 읽기만 한다). 사진이 없으면 비슷한 색의 얼룩으로 대신하고 빌드 보고에 적는다.
    //
    // - plant_atlas_green / plant_atlas_dry: LowPolyPlant 한 장 텍스처 (128x128, 64칸 넷)
    //     왼쪽 위 = 빽빽한 잎, 오른쪽 위 = 그늘진 잎, 왼쪽 아래 = 나무껍질, 오른쪽 아래 = 잎 가지(투명 바탕)
    // - grass_card_1~3: 풀 한 포기 판 (투명 바탕). 풀잎 색은 잔디 사진에서 뽑는다.
    // - floor_garden(바닥 타일), planter_stone·planter_soil(화단), path_stone(디딤돌), wall_court(양옆 벽), decal_leaves(떨어진 잎),
    //   garden_lamp_glass·garden_lamp_glass_off·garden_metal(정원등)
    public static partial class IntroBuilder
    {
        private const string PhotoDir = "Assets/Retro Shaders Pro/Demo/Textures/";
        private const string LeafPhoto = PhotoDir + "TreeLeaves.png";
        private const string BarkPhoto = PhotoDir + "Bark/Bark006_1K-PNG_Color.png";
        private const string GrassPhoto = PhotoDir + "Grass/Grass001_1K-PNG_Color.png";
        private const string SoilPhoto = PhotoDir + "Ground/Ground067_1K-PNG_Color.png";
        private const string ConcretePhoto = PhotoDir + "Concrete/Concrete024_1K-PNG_Color.png";
        // 쇠판 사진 (원선호의 금속 패널 사진). 예전에는 만화풍 점 그림인 Raycasting2D/Textures/Metal.png를 썼다.
        private const string MetalPhoto = "Assets/Seonho/04.Sprite/Tile/Ceil/낡은 산업용 금속 패널 벽면.png";

        #region 사진 다루기

        // 한 번 그릴 때 같은 사진을 여러 번 읽지 않게 둔다. 그리기를 시작할 때마다 비운다.
        private static readonly System.Collections.Generic.Dictionary<string, Color32[]> PhotoPixels = new();

        // 사진을 영역 평균으로 줄인다. 투명한 곳의 색이 섞여 테두리가 검어지지 않게 알파로 가중한다.
        // crop은 사진에서 떼어 올 부분(0~1). 사진이 없으면 fallback 색에 얼룩만 넣는다.
        internal static PixelCanvas Photo(string path, int w, int h, Color32 fallback, Rect? crop = null, int seed = 11)
        {
            var canvas = new PixelCanvas(w, h, seed);
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (source == null)
            {
                Report.AppendLine($"사진 텍스처 없음: {path} (대신 단색에 얼룩)");
                canvas.Fill(fallback);
                canvas.Mottle(0.15f, Mathf.Max(2, w / 8));
                canvas.Noise(0.08f);
                return canvas;
            }
            if (!PhotoPixels.TryGetValue(path, out Color32[] src))
                PhotoPixels[path] = src = PixelCanvas.ReadPixels(source);
            int sw = source.width, sh = source.height;
            Rect r = crop ?? new Rect(0f, 0f, 1f, 1f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = Mathf.Clamp((int)((r.x + r.width * x / w) * sw), 0, sw - 1);
                int x1 = Mathf.Clamp(Mathf.Max(x0 + 1, (int)((r.x + r.width * (x + 1) / w) * sw)), 1, sw);
                int y0 = Mathf.Clamp((int)((r.y + r.height * y / h) * sh), 0, sh - 1);
                int y1 = Mathf.Clamp(Mathf.Max(y0 + 1, (int)((r.y + r.height * (y + 1) / h) * sh)), 1, sh);
                float cr = 0f, cg = 0f, cb = 0f, ca = 0f;
                int n = 0;
                for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    Color32 p = src[j * sw + i];
                    cr += p.r * p.a;
                    cg += p.g * p.a;
                    cb += p.b * p.a;
                    ca += p.a;
                    n++;
                }
                canvas.C[y * w + x] = ca > 0f
                    ? new Color32((byte)(cr / ca), (byte)(cg / ca), (byte)(cb / ca), (byte)(ca / n))
                    : new Color32(0, 0, 0, 0);
            }
            return canvas;
        }

        // 사진 색을 정원 밤빛에 맞춘다: 밝기(gain), 채도(saturation), 색 곱(tint).
        private static void Grade(PixelCanvas p, float gain, float saturation, Color tint)
        {
            for (int i = 0; i < p.C.Length; i++)
            {
                Color32 c = p.C[i];
                if (c.a == 0) continue;
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                p.C[i] = new Color32(
                    (byte)Mathf.Clamp((l + (c.r - l) * saturation) * gain * tint.r, 0f, 255f),
                    (byte)Mathf.Clamp((l + (c.g - l) * saturation) * gain * tint.g, 0f, 255f),
                    (byte)Mathf.Clamp((l + (c.b - l) * saturation) * gain * tint.b, 0f, 255f), c.a);
            }
        }

        // 알파가 반 넘는 곳만 찍는다. 뒤집기·90도 돌리기로 같은 도장이 되풀이돼 보이지 않게 한다.
        private static void Stamp(PixelCanvas dst, PixelCanvas stamp, int ox, int oy, float shade, Color mul, bool wrap)
        {
            bool flipX = dst.Rand() < 0.5f, flipY = dst.Rand() < 0.5f, turn = stamp.W == stamp.H && dst.Rand() < 0.5f;
            for (int y = 0; y < stamp.H; y++)
            for (int x = 0; x < stamp.W; x++)
            {
                int sx = flipX ? stamp.W - 1 - x : x, sy = flipY ? stamp.H - 1 - y : y;
                if (turn) (sx, sy) = (sy, sx);
                Color32 c = stamp.Get(sx, sy);
                if (c.a < 128) continue;
                var t = new Color32((byte)Mathf.Clamp(c.r * shade * mul.r, 0f, 255f), (byte)Mathf.Clamp(c.g * shade * mul.g, 0f, 255f),
                    (byte)Mathf.Clamp(c.b * shade * mul.b, 0f, 255f), 255);
                int dx = ox + x, dy = oy + y;
                if (wrap) SetWrap(dst, dx, dy, t);
                else dst.Set(dx, dy, t);
            }
        }

        // 이어 붙여도 이음매가 없는 값 노이즈 (0~1)
        private static float[,] WrapNoise(int w, int h, int cell, int seed)
        {
            var rng = new System.Random(seed);
            int gw = Mathf.Max(1, w / cell), gh = Mathf.Max(1, h / cell);
            var grid = new float[gw, gh];
            for (int i = 0; i < gw; i++)
            for (int j = 0; j < gh; j++) grid[i, j] = (float)rng.NextDouble();
            var result = new float[w, h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x / (float)cell, fy = y / (float)cell;
                int ix = (int)fx, iy = (int)fy;
                float tx = Mathf.SmoothStep(0f, 1f, fx - ix), ty = Mathf.SmoothStep(0f, 1f, fy - iy);
                float a = grid[ix % gw, iy % gh], b = grid[(ix + 1) % gw, iy % gh];
                float c = grid[ix % gw, (iy + 1) % gh], d = grid[(ix + 1) % gw, (iy + 1) % gh];
                result[x, y] = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
            }
            return result;
        }

        private static void Paste(PixelCanvas dst, PixelCanvas src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++)
            for (int x = 0; x < src.W; x++) dst.Set(ox + x, oy + y, src.Get(x, y));
        }

        #endregion

        // 타일보다 먼저 있어야 해서 GardenSurfaces에서 부른다.
        // 정원 바닥 (이어 붙는 64x64, 한 칸 2.1 m): 웃자란 잔디 사진 사이로 흙 사진이 군데군데 드러난다.
        private static void GardenFloor()
        {
            PhotoPixels.Clear();
            PixelCanvas grass = Photo(GrassPhoto, 64, 64, Rgb(66, 84, 46), null, 7101);
            PixelCanvas soil = Photo(SoilPhoto, 64, 64, Rgb(84, 70, 52), null, 7101);
            float[,] big = WrapNoise(64, 64, 16, 7101), small = WrapNoise(64, 64, 8, 7102);
            var p = new PixelCanvas(64, 64, 7101);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float m = big[x, y] * 0.7f + small[x, y] * 0.3f;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 0.74f, m));
                p.C[y * 64 + x] = Color32.Lerp(grass.Get(x, y), soil.Get(x, y), t);
            }
            Grade(p, 0.78f, 0.8f, Color.white);
            Save(p, "floor_garden", true);
        }

        private static void GardenPhotoArt()
        {
            PhotoPixels.Clear();
            PlantAtlas("plant_atlas_green", 7140, new Color(0.84f, 1f, 0.8f), new Color(0.78f, 0.95f, 0.86f));
            PlantAtlas("plant_atlas_dry", 7141, new Color(0.98f, 1f, 0.66f), new Color(1.02f, 0.86f, 0.6f));
            GrassCard("grass_card_1", 7150, 0.15f);
            GrassCard("grass_card_2", 7151, 0.45f);
            GrassCard("grass_card_3", 7152, 0.8f);

            // 화단 테두리: 조립식 콘크리트 블록. 밑동에 이끼, 위에서 흘러내린 물때.
            PixelCanvas p = Photo(ConcretePhoto, 64, 16, Rgb(112, 110, 102), new Rect(0f, 0.3f, 1f, 0.25f), 7105);
            Grade(p, 0.5f, 0.5f, new Color(1.06f, 1f, 0.88f));
            for (int x = 15; x < 64; x += 16)
            for (int y = 0; y < 16; y++) p.Blend(x, y, Rgb(40, 40, 36), 0.55f);
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 64; x++) p.Blend(x, y, Rgb(52, 62, 38), (0.5f - y * 0.12f) * (0.6f + 0.4f * p.Rand()));
            for (int i = 0; i < 6; i++) p.Drip(p.Rand(0, 64), 15, p.Rand(5, 12), Rgb(58, 56, 50), 0.3f);
            Save(p, "planter_stone");

            // 화단 흙: 젖은 흙 사진, 떨어진 잎 몇 장
            p = Photo(SoilPhoto, 32, 32, Rgb(70, 58, 44), new Rect(0.2f, 0.2f, 0.5f, 0.5f), 7106);
            Grade(p, 0.55f, 0.8f, Color.white);
            PixelCanvas litter = Photo(LeafPhoto, 6, 6, Rgb(80, 70, 40), null, 7106);
            for (int i = 0; i < 5; i++)
                Stamp(p, litter, p.Rand(0, 28), p.Rand(0, 28), 0.7f, new Color(1.25f, 0.8f, 0.45f), true);
            Save(p, "planter_soil");

            // 디딤돌: 모서리가 불규칙한 납작한 콘크리트 판. 가장자리는 조금 어둡고 틈에 이끼가 낀다.
            p = new PixelCanvas(40, 40, 7126);
            p.Fill(Clear);
            PixelCanvas slab = Photo(ConcretePhoto, 40, 40, Rgb(116, 114, 104), new Rect(0.55f, 0.1f, 0.3f, 0.3f), 7126);
            Grade(slab, 0.56f, 0.45f, new Color(1.04f, 1f, 0.9f));
            var corners = new float[9];
            for (int i = 0; i < corners.Length; i++) corners[i] = p.Rand(15f, 19f);
            for (int y = 0; y < 40; y++)
            for (int x = 0; x < 40; x++)
            {
                float dx = x + 0.5f - 20f, dy = y + 0.5f - 20f;
                float a = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 1f) % 1f * corners.Length;
                int k = (int)a;
                float edge = Mathf.Lerp(corners[k], corners[(k + 1) % corners.Length], a - k);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > edge) continue;
                Color32 c = slab.Get(x, y);
                if (edge - d < 2f) c = Tint(c, 0.72f);
                if (edge - d < 3.5f && p.Rand() < 0.3f) c = Color32.Lerp(c, Rgb(58, 74, 42), 0.6f);
                p.Set(x, y, c);
            }
            Save(p, "path_stone");

            CourtWall();

            // 떨어진 잎: 담쟁이 잎 사진을 시든 색으로 물들여 흩는다
            p = new PixelCanvas(48, 48, 7125);
            p.Fill(Clear);
            Color[] dead = { new(1.3f, 0.85f, 0.45f), new(1.15f, 0.95f, 0.5f), new(1.05f, 0.7f, 0.42f), new(0.9f, 0.9f, 0.55f) };
            for (int i = 0; i < 24; i++)
            {
                var crop = new Rect(p.Rand() * 0.75f, p.Rand() * 0.75f, 0.2f, 0.2f);
                PixelCanvas leaf = Photo(LeafPhoto, 7, 7, Rgb(110, 80, 40), crop, 7125 + i);
                float an = p.Rand() * Mathf.PI * 2f, dist = Mathf.Sqrt(p.Rand()) * 18f;
                Stamp(p, leaf, 20 + (int)(Mathf.Cos(an) * dist), 20 + (int)(Mathf.Sin(an) * dist), p.Rand(0.55f, 0.8f), dead[p.Rand(0, dead.Length)], false);
            }
            Save(p, "decal_leaves");

            // 정원등: 칠이 벗겨진 짙은 철 기둥, 젖빛 유리 등갓 (켜진 것과 꺼진 것)
            p = Photo(MetalPhoto, 16, 32, Rgb(40, 42, 40), new Rect(0f, 0f, 0.5f, 1f), 7127);
            Grade(p, 0.4f, 0.3f, new Color(0.9f, 1f, 0.95f));
            Save(p, "garden_metal");
            foreach (bool lit in new[] { true, false })
            {
                p = new PixelCanvas(16, 16, lit ? 7128 : 7129);
                for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - 8f) / 8f;
                    float v = Mathf.Abs(y + 0.5f - 7f) / 8f;
                    float glow = Mathf.Clamp01(1f - (d * d * 0.6f + v * v * 0.5f));
                    Color32 c = lit
                        ? Color32.Lerp(Rgb(196, 150, 92), Rgb(255, 240, 200), glow)
                        : Color32.Lerp(Rgb(46, 48, 46), Rgb(84, 86, 80), glow * 0.7f);
                    p.Set(x, y, c);
                }
                p.Noise(0.04f);
                for (int i = 0; i < 6; i++) p.Blend(p.Rand(0, 16), p.Rand(0, 5), Rgb(60, 52, 40), 0.5f);
                Save(p, lit ? "garden_lamp_glass" : "garden_lamp_glass_off");
            }
        }

        // 저폴리 식물 한 장 텍스처. 빽빽한 잎은 어두운 속 위에 잎 사진 덩어리를 세 겹 찍어 만든다 (아래 겹일수록 어둡다).
        private static void PlantAtlas(string name, int seed, Color leafTint, Color shadeTint)
        {
            var atlas = new PixelCanvas(128, 128, seed);
            atlas.Fill(Clear);
            PixelCanvas stamp = Photo(LeafPhoto, 22, 22, Rgb(70, 96, 46), null, seed);
            Paste(atlas, FoliageCell(seed, stamp, leafTint, 1f), 0, 64);
            Paste(atlas, FoliageCell(seed + 1, stamp, shadeTint, 0.78f), 64, 64);

            PixelCanvas bark = Photo(BarkPhoto, 64, 64, Rgb(84, 74, 62), null, seed);
            Grade(bark, 0.62f, 0.7f, new Color(1f, 0.93f, 0.84f));
            // 껍질 틈에 낀 이끼
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                if (atlas.Rand() < 0.08f) bark.Blend(x, y, Rgb(58, 74, 44), 0.5f);
            Paste(atlas, bark, 0, 0);

            PixelCanvas spray = Photo(LeafPhoto, 64, 64, Rgb(70, 96, 46), null, seed);
            for (int i = 0; i < spray.C.Length; i++)
            {
                Color32 c = spray.C[i];
                if (c.a < 110)
                {
                    spray.C[i] = Clear;
                    continue;
                }
                spray.C[i] = new Color32((byte)Mathf.Clamp(c.r * leafTint.r, 0f, 255f), (byte)Mathf.Clamp(c.g * leafTint.g, 0f, 255f),
                    (byte)Mathf.Clamp(c.b * leafTint.b, 0f, 255f), 255);
            }
            Grade(spray, 1f, 0.8f, Color.white);
            Paste(atlas, spray, 64, 0);
            Save(atlas, name);
        }

        private static PixelCanvas FoliageCell(int seed, PixelCanvas stamp, Color tint, float light)
        {
            const int size = 64;
            var cell = new PixelCanvas(size, size, seed);
            cell.Fill(new Color32((byte)(28 * tint.r), (byte)(40 * tint.g), (byte)(22 * tint.b), 255));
            float[] shades = { 0.55f, 0.82f, 1.12f };
            int[] steps = { 9, 10, 12 };
            for (int layer = 0; layer < shades.Length; layer++)
            {
                int step = steps[layer];
                for (int gy = 0; gy < size; gy += step)
                for (int gx = 0; gx < size; gx += step)
                {
                    // 가장 밝은 겹은 군데군데 비워 빛이 덜 닿는 곳을 남긴다
                    if (layer == shades.Length - 1 && cell.Rand() < 0.35f) continue;
                    int x = gx + cell.Rand(-step / 2, step / 2 + 1) - stamp.W / 2;
                    int y = gy + cell.Rand(-step / 2, step / 2 + 1) - stamp.H / 2;
                    Stamp(cell, stamp, x, y, shades[layer] * light * cell.Rand(0.85f, 1.15f), tint, true);
                }
            }
            Grade(cell, 1f, 0.82f, Color.white);
            return cell;
        }

        private static float Rand(this PixelCanvas p, float min, float max) => min + (max - min) * p.Rand();

        // 풀 한 포기 판 (64x64, 투명 바탕). 아래는 그늘져 어둡고, 끝으로 갈수록 가늘고 밝다. dryShare만큼 마른 풀.
        private static void GrassCard(string name, int seed, float dryShare)
        {
            const int w = 64, h = 64;
            var p = new PixelCanvas(w, h, seed);
            p.Fill(Clear);
            PixelCanvas pool = Photo(GrassPhoto, 16, 16, Rgb(70, 96, 46), new Rect(0.1f, 0.1f, 0.4f, 0.4f), seed);
            Color32 straw = Rgb(150, 134, 88), strawD = Rgb(112, 98, 66);
            for (int b = 0; b < 95; b++)
            {
                float x0 = w * 0.5f + (p.Rand() + p.Rand() + p.Rand() - 1.5f) * w * 0.62f;
                int len = (int)(h * p.Rand(0.4f, 1f));
                float lean = (p.Rand() - 0.5f) * 0.8f * len;
                Color32 col = Tint(pool.Get(p.Rand(0, 16), p.Rand(0, 16)), p.Rand(0.8f, 1.25f));
                bool dry = p.Rand() < dryShare;
                if (dry) col = Color32.Lerp(col, p.Rand() < 0.5f ? straw : strawD, p.Rand(0.55f, 0.85f));
                float width0 = p.Rand() < 0.3f ? 2.4f : 1.5f;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    float x = x0 + lean * t * t;
                    float half = Mathf.Lerp(width0, 0.6f, t) * 0.5f;
                    float shade = Mathf.Lerp(0.42f, 1.08f, Mathf.Pow(t, 0.7f));
                    for (int xx = Mathf.RoundToInt(x - half); xx <= Mathf.RoundToInt(x + half); xx++)
                        p.Set(xx, i, Tint(col, shade * (xx > x ? 0.84f : 1f)));
                }
                // 마른 풀 끝의 이삭
                if (dry && p.Rand() < 0.3f)
                {
                    int tx = Mathf.RoundToInt(x0 + lean), ty = len - 1;
                    p.Set(tx, ty, strawD);
                    p.Set(tx, ty - 1, straw);
                    p.Set(tx + (lean > 0 ? 1 : -1), ty - 2, strawD);
                }
            }
            Grade(p, 0.86f, 0.85f, Color.white);
            Save(p, name);
        }

        // 정원 양옆 벽 (64x64, 2.1 m): 비에 바랜 바깥 회벽 사진. 밑동은 물때와 이끼, 위에서 흘러내린 얼룩, 아래에서 담쟁이가 타고 오른다.
        private static void CourtWall()
        {
            PixelCanvas p = Photo(ConcretePhoto, 64, 64, Rgb(168, 162, 146), null, 7109);
            Grade(p, 0.9f, 0.45f, new Color(1.02f, 1f, 0.94f));
            float[,] damp = WrapNoise(64, 64, 8, 7109);
            for (int x = 0; x < 64; x++)
            {
                int rise = 6 + (int)(damp[x, 0] * 12f);
                for (int y = 0; y < rise; y++)
                {
                    float t = 1f - y / (float)rise;
                    p.Blend(x, y, Rgb(60, 66, 44), 0.6f * t);
                }
            }
            for (int i = 0; i < 7; i++) p.Drip(p.Rand(0, 64), 63, p.Rand(18, 44), Rgb(96, 92, 80), 0.32f);

            PixelCanvas clump = Photo(LeafPhoto, 9, 9, Rgb(54, 78, 40), null, 7109);
            foreach (int root in new[] { 9, 41 })
            {
                float x = root;
                int top = 38 + root % 13;
                for (int y = 0; y < top; y++)
                {
                    x += (p.Rand() - 0.5f) * 1.4f;
                    p.Blend((int)x, y, Rgb(62, 50, 38), 0.85f);
                    if (y % 3 != 0) continue;
                    float side = p.Rand() < 0.5f ? -1f : 1f;
                    Stamp(p, clump, (int)(x + side * p.Rand(1f, 4f)) - 4, y - 4, p.Rand(0.55f, 0.95f), new Color(0.86f, 1f, 0.8f), true);
                }
            }
            Save(p, "wall_court");
        }
    }
}
