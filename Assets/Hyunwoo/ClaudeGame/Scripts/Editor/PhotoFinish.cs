using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 그림 방침(실사 로우폴리, 저장소 맨 위 AGENTS.md)에 맞추는 마감.
    // 코드로 칠한 소품 텍스처에 사진의 결과 때를 입힌다. PixelCanvas.Save가 저장 직전에 부른다.
    //
    // 칠한 모양(서랍, 손잡이, 글자)은 그대로 두고, 재질 사진에서 떼어 온
    //   1) 잔결: 사진 밝기를 주변 평균으로 나눈 값 (칠이 벗겨진 자국, 나뭇결, 천의 올)
    //   2) 큰 얼룩: 사진 밝기를 크게 흐린 값 (때, 물 자국)
    // 을 곱하고, 채도를 낮추고, 세운 면은 아래쪽을 어둡게 한다.
    //
    // 소품 폴더(Textures/Props, Intro/Textures)의 그림만 손본다. 재질은 파일 이름으로 고른다 (Classify).
    // 사진에서 바로 만든 그림(정원), 화면·표시등처럼 빛나는 그림, 피 자국은 건드리지 않는다.
    internal static class PhotoFinish
    {
        internal enum Finish
        {
            None,
            Paint, // 칠한 철판: 사물함, 캐비닛, 기계, 문, 카트
            Wood, // 나무, 합판
            Fabric, // 천, 비닐 시트
            Card, // 골판지
            Plastic, // 플라스틱, 도기, 고무
            Paper // 종이, 표지판, 게시물 (글자가 읽혀야 한다)
        }

        private const string Furniture = "Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/";
        private const string Retro = "Assets/Retro Shaders Pro/Demo/Textures/";

        // 사진 한 군데: 경로와 쓸 수 있는 영역(UV, 왼쪽 아래 기준)
        private readonly struct Spot
        {
            public readonly string Path;
            public readonly Rect Area;

            public Spot(string path, float x, float y, float w, float h)
            {
                Path = path;
                Area = new Rect(x, y, w, h);
            }
        }

        // zoom: 캔버스 한 칸에 사진 몇 칸을 넣을지 (영역이 모자라면 줄인다)
        private sealed class Recipe
        {
            public Spot[] Spots;
            public float Zoom;
            public float Grain;
            public float Grime;
            public float Saturation;
            public Color Tint;
            public float Shade; // 세운 면 아래쪽 그늘
            public float Hue; // 사진의 색 얼룩을 옮기는 정도
            public float Knee; // 채도(최대-최소)가 이 값을 넘으면 넘는 만큼 절반으로 줄인다. 0이면 안 줄인다 (글자·표지)
        }

        // 칠한 철판: 얼룩지고 칠이 벗겨진 페인트 면 사진 (원선호의 벽·천장 사진을 읽기만 한다. 원본은 바꾸지 않는다)
        private const string SeonhoTile = "Assets/Seonho/04.Sprite/Tile/";
        private static readonly Spot[] PaintSpots =
        {
            new(SeonhoTile + "Ceil/낡고 얼룩진 회색 페인트 벽면 텍스처.png", 0f, 0f, 1f, 1f),
            new(SeonhoTile + "Floor/낡은 병원 천장의 벗겨진 페인트.png", 0f, 0f, 1f, 1f)
        };

        private static readonly Dictionary<Finish, Recipe> Recipes = new()
        {
            [Finish.Paint] = new Recipe
            {
                Spots = PaintSpots, Zoom = 12f, Grain = 1.3f, Grime = 1.7f, Saturation = 0.8f, Hue = 0.9f,
                Tint = new Color(1f, 0.985f, 0.95f), Shade = 0.2f, Knee = 62f
            },
            [Finish.Wood] = new Recipe
            {
                Spots = new[] { new Spot(Retro + "WoodPlanks/Planks012_1K-PNG_Color.png", 0f, 0f, 1f, 1f) },
                Zoom = 7f, Grain = 0.9f, Grime = 0.45f, Saturation = 0.85f, Hue = 0.6f, Tint = new Color(1f, 0.98f, 0.94f), Shade = 0.14f, Knee = 72f
            },
            [Finish.Fabric] = new Recipe
            {
                // 낡은 병상 매트리스 윗면 (회색 천, 얼룩)
                Spots = new[] { new Spot(Furniture + "WardBed.png", 0.40f, 0.635f, 0.48f, 0.105f) },
                Zoom = 2f, Grain = 1.3f, Grime = 0.9f, Saturation = 0.8f, Hue = 0.5f, Tint = new Color(1f, 0.98f, 0.94f), Shade = 0.12f, Knee = 58f
            },
            [Finish.Card] = new Recipe
            {
                Spots = new[] { new Spot(Retro + "Sand/Ground033_1K-PNG_Color.png", 0f, 0f, 1f, 1f) },
                Zoom = 5f, Grain = 0.9f, Grime = 0.6f, Saturation = 0.85f, Hue = 0.5f, Tint = new Color(1f, 0.97f, 0.92f), Shade = 0.12f, Knee = 72f
            },
            [Finish.Plastic] = new Recipe
            {
                Spots = new[] { new Spot(Retro + "Concrete/Concrete024_1K-PNG_Color.png", 0f, 0f, 1f, 1f) },
                Zoom = 3f, Grain = 0.75f, Grime = 0.6f, Saturation = 0.85f, Hue = 0.3f, Tint = new Color(1f, 0.985f, 0.95f), Shade = 0.14f, Knee = 62f
            },
            [Finish.Paper] = new Recipe
            {
                Spots = new[] { new Spot(Retro + "Concrete/Concrete024_1K-PNG_Color.png", 0f, 0f, 1f, 1f) },
                Zoom = 2f, Grain = 0.35f, Grime = 0.45f, Saturation = 0.86f, Hue = 0.2f, Tint = new Color(1f, 0.98f, 0.92f), Shade = 0f
            }
        };

        private static readonly string[] Folders =
        {
            "Assets/Hyunwoo/ClaudeGame/Textures/Props/",
            "Assets/Hyunwoo/ClaudeGame/Intro/Textures/"
        };

        private static readonly Dictionary<string, (Color32[] pixels, int w, int h)> Photos = new();

        // 꺼 두면 칠한 그림을 그대로 저장한다 (비교용).
        internal static bool Enabled = true;

        // 사진에서 바로 만든 그림 이름 (마감을 다시 입히지 않는다)
        internal static readonly HashSet<string> Raw = new();

        internal static void Apply(PixelCanvas p, string assetPath, bool repeat)
        {
            if (!Enabled) return;
            string path = assetPath.Replace('\\', '/');
            string folder = null;
            foreach (string f in Folders)
                if (path.StartsWith(f) && path.IndexOf('/', f.Length) < 0)
                    folder = f;
            if (folder == null) return;
            string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (Raw.Contains(name)) return;
            Finish finish = Classify(name);
            if (finish == Finish.None) return;
            Run(p, Recipes[finish], name, repeat, !name.Contains("top") && !name.StartsWith("decal"));
        }

        // 빌더가 직접 재질을 정해 부른다 (메시 그림의 칸 하나 따위). 저장 때의 마감과 같다.
        internal static void Apply(PixelCanvas p, Finish finish, string seedName, bool repeat = false, bool upright = true)
        {
            if (!Enabled || finish == Finish.None) return;
            Run(p, Recipes[finish], seedName, repeat, upright);
        }

        internal static Finish Classify(string n)
        {
            // 사진에서 바로 만든 그림, 저폴리 메시 그림
            if (n.StartsWith("mesh_") || n.StartsWith("plant") || n.StartsWith("grass_card") || n.StartsWith("planter") ||
                n.StartsWith("garden_") || n.StartsWith("floor_") || n.StartsWith("wall_court") || n.StartsWith("path_stone") ||
                n.StartsWith("decal_leaves") || n.StartsWith("sky_") || n == "soil")
                return Finish.None;
            // 빛나는 화면·표시등, 유리·거울, 피와 액체
            if (n.StartsWith("feed_") || n.StartsWith("final_") || n.StartsWith("recover_") || n.StartsWith("console_on") ||
                n.StartsWith("console_off") || n.StartsWith("console_nocarrier") || n.StartsWith("cctv_on") || n.StartsWith("cctv_off") ||
                n.StartsWith("monitor_") || n.StartsWith("call_") || n.StartsWith("lock_") || n.StartsWith("ind_") ||
                n.StartsWith("access_") || n.StartsWith("siren") || n.StartsWith("gen_panel") || n.StartsWith("tv_") ||
                n.StartsWith("phone_wall_ring") || n.StartsWith("printer_front_busy") || n.StartsWith("elev_panel") ||
                n.Contains("glass") || n.StartsWith("mirror") || n == "clear" || n.StartsWith("broken_window") ||
                n.StartsWith("blood") || n.StartsWith("decal_blood") || n.StartsWith("decal_drag") || n.StartsWith("puddle") ||
                n.StartsWith("item_") || n.StartsWith("scrawl") || n.StartsWith("iv_bag"))
                return Finish.None;
            if (n.StartsWith("sign_") || n.StartsWith("notice_") || n.StartsWith("poster_") || n.StartsWith("paper_") ||
                n.StartsWith("board_") || n.StartsWith("pic_") || n.StartsWith("frame_") || n.StartsWith("printout_") ||
                n.StartsWith("bulletin") || n.StartsWith("whiteboard") || n.StartsWith("queue_board") || n.StartsWith("decal_papers") ||
                n.StartsWith("nameplate"))
                return Finish.Paper;
            if (n.Contains("curtain") || n.StartsWith("sheet_") || n.Contains("cloth") || n.StartsWith("chair_") ||
                n.StartsWith("hamper") || n.Contains("linen") || n.StartsWith("bag_") || n.StartsWith("strap") ||
                n.StartsWith("optable_pad") || n.StartsWith("stretcher_top") || n.StartsWith("mat_") || n.StartsWith("bench_seat") ||
                n.StartsWith("gown"))
                return Finish.Fabric;
            if (n.StartsWith("carton")) return Finish.Card;
            if (n.Contains("wood") || n.StartsWith("desk_top") || n.StartsWith("desk_edge") || n.StartsWith("bookcase") ||
                n.StartsWith("crate") || n.StartsWith("stool") || n.StartsWith("wall_shelf") || n.StartsWith("magazine"))
                return Finish.Wood;
            if (n.StartsWith("sink") || n.StartsWith("pot") || n.StartsWith("mug") || n.StartsWith("vase") || n.StartsWith("sharps") ||
                n.StartsWith("sanitizer") || n.StartsWith("bin_") || n.StartsWith("tube_rack") || n.StartsWith("keyboard") ||
                n.StartsWith("phone") || n.StartsWith("scale") || n.StartsWith("water_cooler") || n.StartsWith("wet_floor") ||
                n.StartsWith("desk_lamp") || n.StartsWith("microscope") || n.StartsWith("wheel") || n.StartsWith("printer") ||
                n.StartsWith("debris") || n.StartsWith("first_aid") || n.StartsWith("handrail"))
                return Finish.Plastic;
            return Finish.Paint;
        }

        private static void Run(PixelCanvas p, Recipe recipe, string name, bool repeat, bool upright)
        {
            int w = p.W, h = p.H;
            var rng = new System.Random(Stable(name));
            Spot spot = recipe.Spots[rng.Next(recipe.Spots.Length)];
            float[][] photo = Window(spot, w, h, recipe.Zoom, rng);
            if (photo == null) return;
            if (repeat)
                foreach (float[] channel in photo)
                    Seamless(channel, w, h);
            else if (recipe.Knee > 0f)
                SoftenOutline(p);
            float[] lum = photo[0];

            int radius = Mathf.Max(2, Mathf.Min(w, h) / 5);
            float[] blur = Blur(lum, w, h, radius, repeat);
            float mean = 0f;
            var meanRgb = Vector3.zero;
            for (int i = 0; i < blur.Length; i++)
            {
                mean += blur[i];
                meanRgb += new Vector3(photo[1][i], photo[2][i], photo[3][i]);
            }
            mean = Mathf.Max(1e-3f, mean / blur.Length);
            meanRgb /= blur.Length;
            float meanLum = Mathf.Max(1e-3f, 0.3f * meanRgb.x + 0.59f * meanRgb.y + 0.11f * meanRgb.z);

            Color32[] c = p.C;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Color32 px = c[i];
                if (px.a == 0) continue;
                float grain = Mathf.Clamp(lum[i] / Mathf.Max(1e-3f, blur[i]), 0.55f, 1.5f);
                float grime = Mathf.Clamp(blur[i] / mean, 0.45f, 1.5f);
                float k = Mathf.Max(0.2f, 1f + (grain - 1f) * recipe.Grain) * Mathf.Max(0.3f, 1f + (grime - 1f) * recipe.Grime);
                if (upright && !repeat && recipe.Shade > 0f)
                {
                    float t = y / (float)Mathf.Max(1, h - 1);
                    if (t < 0.22f) k *= 1f - recipe.Shade * Sq(1f - t / 0.22f);
                }
                float r = px.r * k, g = px.g * k, b = px.b * k;
                // 사진의 색 얼룩(녹, 물때)을 칠 위에 옮긴다. 밝기 차이는 위에서 곱했으니 색 쪽만 더한다.
                float pl = 0.3f * photo[1][i] + 0.59f * photo[2][i] + 0.11f * photo[3][i];
                float scale = (px.r + px.g + px.b) / (3f * meanLum);
                r += (photo[1][i] - pl - (meanRgb.x - meanLum)) * recipe.Hue * scale;
                g += (photo[2][i] - pl - (meanRgb.y - meanLum)) * recipe.Hue * scale;
                b += (photo[3][i] - pl - (meanRgb.z - meanLum)) * recipe.Hue * scale;
                float l = 0.3f * r + 0.59f * g + 0.11f * b;
                r = (l + (r - l) * recipe.Saturation) * recipe.Tint.r;
                g = (l + (g - l) * recipe.Saturation) * recipe.Tint.g;
                b = (l + (b - l) * recipe.Saturation) * recipe.Tint.b;
                if (recipe.Knee > 0f)
                {
                    // 칠한 색이 지나치게 진하면(만화풍) 낡은 칠처럼 바래게 한다. 덜 진한 색은 그대로 둔다.
                    float chroma = Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b));
                    if (chroma > recipe.Knee)
                    {
                        float s = (recipe.Knee + (chroma - recipe.Knee) * 0.5f) / chroma;
                        l = 0.3f * r + 0.59f * g + 0.11f * b;
                        r = l + (r - l) * s;
                        g = l + (g - l) * s;
                        b = l + (b - l) * s;
                    }
                }
                c[i] = new Color32(B(r), B(g), B(b), px.a);
            }
        }

        // 그림 둘레에 그은 1px 검은 외곽선(만화풍)을 그늘진 모서리로 바꾼다. 안쪽 2px 색을 조금 어둡게 해서 놓는다.
        private static void SoftenOutline(PixelCanvas p)
        {
            int w = p.W, h = p.H;
            if (w < 8 || h < 8) return;
            for (int x = 0; x < w; x++)
            {
                Fix(x, 0, x, 2);
                Fix(x, h - 1, x, h - 3);
            }
            for (int y = 1; y < h - 1; y++)
            {
                Fix(0, y, 2, y);
                Fix(w - 1, y, w - 3, y);
            }

            void Fix(int x, int y, int ix, int iy)
            {
                Color32 edge = p.Get(x, y), inner = p.Get(ix, iy);
                if (edge.a == 0 || inner.a == 0) return;
                float le = 0.3f * edge.r + 0.59f * edge.g + 0.11f * edge.b, li = 0.3f * inner.r + 0.59f * inner.g + 0.11f * inner.b;
                if (le >= li * 0.62f) return;
                p.Set(x, y, new Color32(B(inner.r * 0.74f), B(inner.g * 0.74f), B(inner.b * 0.74f), edge.a));
            }
        }

        // 사진 영역에서 캔버스 크기만큼(zoom배) 아무 자리를 떼어 영역 평균으로 줄인다. [밝기, R, G, B]
        private static float[][] Window(Spot spot, int w, int h, float zoom, System.Random rng)
        {
            if (!Photos.TryGetValue(spot.Path, out var photo))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(spot.Path);
                if (tex == null)
                {
                    Debug.LogWarning("사진 마감: 사진이 없음 " + spot.Path);
                    return null;
                }
                photo = (PixelCanvas.ReadPixels(tex), tex.width, tex.height);
                Photos[spot.Path] = photo;
            }
            float areaW = spot.Area.width * photo.w, areaH = spot.Area.height * photo.h;
            float z = Mathf.Min(zoom, areaW / w, areaH / h);
            float winW = w * z, winH = h * z;
            float x0 = spot.Area.x * photo.w + (float)rng.NextDouble() * (areaW - winW);
            float y0 = spot.Area.y * photo.h + (float)rng.NextDouble() * (areaH - winH);
            bool flip = rng.Next(2) == 0;
            var lum = new float[w * h];
            var red = new float[w * h];
            var green = new float[w * h];
            var blue = new float[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx0 = (int)(x0 + x * z), sx1 = Mathf.Max(sx0 + 1, (int)(x0 + (x + 1) * z));
                int sy0 = (int)(y0 + y * z), sy1 = Mathf.Max(sy0 + 1, (int)(y0 + (y + 1) * z));
                float sr = 0f, sg = 0f, sb = 0f, weight = 0f;
                for (int j = sy0; j < sy1; j++)
                for (int i = sx0; i < sx1; i++)
                {
                    Color32 q = photo.pixels[Mathf.Clamp(j, 0, photo.h - 1) * photo.w + Mathf.Clamp(i, 0, photo.w - 1)];
                    if (q.a < 128) continue;
                    sr += q.r;
                    sg += q.g;
                    sb += q.b;
                    weight += 1f;
                }
                int o = y * w + (flip ? w - 1 - x : x);
                if (weight <= 0f)
                {
                    red[o] = green[o] = blue[o] = lum[o] = 128f;
                    continue;
                }
                red[o] = sr / weight;
                green[o] = sg / weight;
                blue[o] = sb / weight;
                lum[o] = 0.3f * red[o] + 0.59f * green[o] + 0.11f * blue[o];
            }
            return new[] { lum, red, green, blue };
        }

        // 이어 붙이는 그림: 가장자리 쪽은 반 칸 밀어 놓은 그림과 섞어서 이음매를 없앤다.
        private static void Seamless(float[] lum, int w, int h)
        {
            var copy = (float[])lum.Clone();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float wx = Mathf.Min(x + 0.5f, w - x - 0.5f) / (w * 0.5f);
                float wy = Mathf.Min(y + 0.5f, h - y - 0.5f) / (h * 0.5f);
                float t = Mathf.Clamp01(Mathf.Min(wx, wy) * 1.6f);
                float shifted = copy[((y + h / 2) % h) * w + (x + w / 2) % w];
                lum[y * w + x] = Mathf.Lerp(shifted, copy[y * w + x], t);
            }
        }

        private static float[] Blur(float[] src, int w, int h, int r, bool wrap)
        {
            var tmp = new float[w * h];
            var dst = new float[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0f;
                for (int k = -r; k <= r; k++) s += src[y * w + Index(x + k, w, wrap)];
                tmp[y * w + x] = s / (2 * r + 1);
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0f;
                for (int k = -r; k <= r; k++) s += tmp[Index(y + k, h, wrap) * w + x];
                dst[y * w + x] = s / (2 * r + 1);
            }
            return dst;
        }

        private static int Index(int i, int n, bool wrap) => wrap ? ((i % n) + n) % n : Mathf.Clamp(i, 0, n - 1);
        private static float Sq(float v) => v * v;
        private static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);

        private static int Stable(string s)
        {
            unchecked
            {
                int hash = 23;
                foreach (char ch in s) hash = hash * 31 + ch;
                return hash & 0x7fffffff;
            }
        }
    }
}
