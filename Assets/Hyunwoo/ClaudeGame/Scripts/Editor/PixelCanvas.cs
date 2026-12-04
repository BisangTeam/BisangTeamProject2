using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 소품 텍스처를 그리는 작은 픽셀 캔버스. 좌표는 텍스처와 같이 왼쪽 아래가 (0,0).
    public sealed class PixelCanvas
    {
        public readonly int W;
        public readonly int H;
        public readonly Color32[] C;
        private readonly System.Random _rng;

        public PixelCanvas(int width, int height, int seed)
        {
            W = width;
            H = height;
            C = new Color32[width * height];
            _rng = new System.Random(seed);
        }

        public float Rand() => (float)_rng.NextDouble();
        public int Rand(int min, int max) => _rng.Next(min, max);

        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public Color32 Get(int x, int y) => C[y * W + x];

        public void Set(int x, int y, Color32 c)
        {
            if (Inside(x, y)) C[y * W + x] = c;
        }

        public void Blend(int x, int y, Color32 c, float alpha)
        {
            if (!Inside(x, y)) return;
            Color32 b = C[y * W + x];
            C[y * W + x] = new Color32(
                (byte)Mathf.Lerp(b.r, c.r, alpha), (byte)Mathf.Lerp(b.g, c.g, alpha),
                (byte)Mathf.Lerp(b.b, c.b, alpha), (byte)Mathf.Max(b.a, Mathf.Lerp(b.a, c.a, alpha)));
        }

        public void Fill(Color32 c)
        {
            for (int i = 0; i < C.Length; i++) C[i] = c;
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++) Set(i, j, c);
        }

        public void RectBlend(int x, int y, int w, int h, Color32 c, float alpha)
        {
            for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++) Blend(i, j, c, alpha);
        }

        public void Frame(int x, int y, int w, int h, Color32 c)
        {
            Rect(x, y, w, 1, c);
            Rect(x, y + h - 1, w, 1, c);
            Rect(x, y, 1, h, c);
            Rect(x + w - 1, y, 1, h, c);
        }

        // 왼쪽·위는 밝게, 오른쪽·아래는 어둡게 1px 테두리
        public void Bevel(int x, int y, int w, int h, float light = 1.18f, float dark = 0.7f)
        {
            for (int i = x; i < x + w; i++)
            {
                Scale(i, y + h - 1, light);
                Scale(i, y, dark);
            }
            for (int j = y; j < y + h; j++)
            {
                Scale(x, j, light);
                Scale(x + w - 1, j, dark);
            }
        }

        public void Scale(int x, int y, float k)
        {
            if (!Inside(x, y)) return;
            Color32 c = C[y * W + x];
            C[y * W + x] = new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255),
                (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        }

        public void Noise(float amount)
        {
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (C[y * W + x].a > 0) Scale(x, y, 1f + (Rand() * 2f - 1f) * amount);
        }

        // 큰 덩어리 얼룩(값 노이즈)
        public void Mottle(float amount, int cell)
        {
            int gw = W / cell + 2, gh = H / cell + 2;
            var grid = new float[gw, gh];
            for (int i = 0; i < gw; i++)
            for (int j = 0; j < gh; j++) grid[i, j] = Rand() * 2f - 1f;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x / (float)cell, fy = y / (float)cell;
                int ix = (int)fx, iy = (int)fy;
                float tx = Mathf.SmoothStep(0, 1, fx - ix), ty = Mathf.SmoothStep(0, 1, fy - iy);
                float v = Mathf.Lerp(Mathf.Lerp(grid[ix, iy], grid[ix + 1, iy], tx),
                    Mathf.Lerp(grid[ix, iy + 1], grid[ix + 1, iy + 1], tx), ty);
                if (C[y * W + x].a > 0) Scale(x, y, 1f + v * amount);
            }
        }

        public void VGradient(float bottom, float top)
        {
            for (int y = 0; y < H; y++)
            {
                float k = Mathf.Lerp(bottom, top, y / (float)Mathf.Max(1, H - 1));
                for (int x = 0; x < W; x++) Scale(x, y, k);
            }
        }

        public void Clear(int x, int y, int w, int h) => Rect(x, y, w, h, new Color32(0, 0, 0, 0));

        public void Stain(float cx, float cy, float radius, Color32 c, float alpha)
        {
            for (int y = (int)(cy - radius - 1); y <= cy + radius + 1; y++)
            for (int x = (int)(cx - radius - 1); x <= cx + radius + 1; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) / radius;
                float wobble = 0.75f + 0.35f * Rand();
                if (d < wobble) Blend(x, y, c, alpha * (1f - d / wobble * 0.6f));
            }
        }

        public void Ring(float cx, float cy, float radius, Color32 c, float alpha)
        {
            for (int y = (int)(cy - radius - 1); y <= cy + radius + 1; y++)
            for (int x = (int)(cx - radius - 1); x <= cx + radius + 1; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - radius);
                if (d < 0.7f) Blend(x, y, c, alpha * (1f - d) * (0.6f + 0.4f * Rand()));
            }
        }

        // 그림 방침(AGENTS.md): 잎·덤불·나무·구름·이끼를 단색 동그라미를 겹쳐 만들지 않는다. 그런 그림이면 저장할 때 경고한다.
        private int _leafDiscs;

        public void Disc(float cx, float cy, float radius, Color32 c)
        {
            if (radius >= 1.5f && c.g > c.r + 8 && c.g >= c.b) _leafDiscs++;
            for (int y = (int)(cy - radius - 1); y <= cy + radius + 1; y++)
            for (int x = (int)(cx - radius - 1); x <= cx + radius + 1; x++)
                if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) <= radius) Set(x, y, c);
        }

        // 위에서 아래로 흘러내린 녹·물 자국
        public void Drip(int x, int top, int length, Color32 c, float alpha)
        {
            for (int i = 0; i < length; i++)
            {
                float a = alpha * (1f - i / (float)length) * (0.7f + 0.3f * Rand());
                Blend(x, top - i, c, a);
                if (Rand() < 0.25f) Blend(x + (Rand() < 0.5f ? -1 : 1), top - i, c, a * 0.5f);
            }
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c, float alpha = 1f)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Blend(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), c, alpha);
            }
        }

        public void Scratches(int count, float alpha)
        {
            for (int k = 0; k < count; k++)
            {
                int x = Rand(0, W), y = Rand(0, H), len = Rand(2, 7);
                int dx = Rand(-1, 2), dy = Rand(0, 2) == 0 ? 1 : -1;
                for (int i = 0; i < len; i++) Scale(x + dx * i, y + dy * i, 1f + alpha);
            }
        }

        // 3x5 비트맵 글꼴 (대문자·숫자·몇몇 기호)
        private static readonly Dictionary<char, string> Glyphs = new()
        {
            ['A'] = "010101111101101", ['B'] = "110101110101110", ['C'] = "011100100100011", ['D'] = "110101101101110",
            ['E'] = "111100110100111", ['F'] = "111100110100100", ['G'] = "011100101101011", ['H'] = "101101111101101",
            ['I'] = "111010010010111", ['J'] = "001001001101010", ['K'] = "101101110101101", ['L'] = "100100100100111",
            ['M'] = "101111111101101", ['N'] = "110101101101101", ['O'] = "010101101101010", ['P'] = "110101110100100",
            ['Q'] = "010101101110011", ['R'] = "110101110101101", ['S'] = "011100010001110", ['T'] = "111010010010010",
            ['U'] = "101101101101111", ['V'] = "101101101101010", ['W'] = "101101111111101", ['X'] = "101101010101101",
            ['Y'] = "101101010010010", ['Z'] = "111001010100111", ['0'] = "111101101101111", ['1'] = "010110010010111",
            ['2'] = "110001010100111", ['3'] = "110001010001110", ['4'] = "101101111001001", ['5'] = "111100110001110",
            ['6'] = "011100110101010", ['7'] = "111001010010010", ['8'] = "010101010101010", ['9'] = "010101011001110",
            ['-'] = "000000111000000", [':'] = "000010000010000", ['.'] = "000000000000010", ['>'] = "100010001010100",
            ['/'] = "001001010100100", [' '] = "000000000000000"
        };

        public int TextWidth(string text) => text.Length * 4 - 1;

        public void Text(int x, int y, string text, Color32 c, float alpha = 1f)
        {
            foreach (char ch in text.ToUpperInvariant())
            {
                if (Glyphs.TryGetValue(ch, out string g))
                    for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                        if (g[row * 3 + col] == '1') Blend(x + col, y + 4 - row, c, alpha);
                x += 4;
            }
        }

        public void TextCentered(int cx, int y, string text, Color32 c, float alpha = 1f) =>
            Text(cx - TextWidth(text) / 2, y, text, c, alpha);

        public Texture2D Save(string assetPath, bool repeat)
        {
            if (_leafDiscs >= 4)
                Debug.LogWarning($"그림 방침 위반 의심: {assetPath}에 초록 동그라미 {_leafDiscs}개. 잎·덤불을 단색 동그라미로 그리지 말고 " +
                                 "사진(TreeLeaves, Grass001)과 LowPolyPlant를 쓴다 (AGENTS.md \"실사 로우폴리\").");
            // 소품 그림에는 사진의 결과 때를 입힌다 (그림 방침: 실사 로우폴리, AGENTS.md).
            PhotoFinish.Apply(this, assetPath, repeat);
            string full = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(C);
            tex.Apply();
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            ClaudeGameBuilder.PendingTextures.Add((assetPath, repeat));
            return null;
        }

        public static PixelCanvas From(Texture2D source, int width, int height)
        {
            // 큰 사진 텍스처를 영역 평균으로 줄인다. 점 필터로 줄이면 멀리서 반짝거린다.
            var canvas = new PixelCanvas(width, height, 1);
            Color32[] src = ReadPixels(source);
            int sw = source.width, sh = source.height;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int x0 = x * sw / width, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / width);
                int y0 = y * sh / height, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / height);
                float r = 0, g = 0, b = 0, a = 0;
                int n = 0;
                for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    Color32 p = src[j * sw + i];
                    r += p.r; g += p.g; b += p.b; a += p.a;
                    n++;
                }
                canvas.C[y * width + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
            }
            return canvas;
        }

        public static Color32[] ReadPixels(Texture2D source)
        {
            if (source.isReadable) return source.GetPixels32();
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] pixels = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            return pixels;
        }
    }
}
