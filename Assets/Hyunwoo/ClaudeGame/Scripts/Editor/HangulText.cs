using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 기록물 화면과 같은 Galmuri11 픽셀 글꼴로 텍스처에 한글을 찍는다.
    // 11px로 설계된 글꼴이라 11px로 뽑으면 번짐 없이 점 단위로 떨어진다.
    public static class HangulText
    {
        private const string FontPath = "Assets/Hyunwoo/Raycasting2D/Documents/Fonts/Galmuri11.ttf";
        public const int Size = 11;

        private static Font _font;

        private static Font Font => _font != null ? _font : _font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

        public static int Width(string text)
        {
            if (Font == null || string.IsNullOrEmpty(text)) return 0;
            Font.RequestCharactersInTexture(text, Size, FontStyle.Normal);
            int width = 0;
            foreach (char ch in text)
                width += Font.GetCharacterInfo(ch, out CharacterInfo info, Size, FontStyle.Normal) ? info.advance : Size / 2;
            return width;
        }

        // (x, y)는 글줄의 바닥선 왼쪽. scale을 2로 주면 점 하나를 2x2로 찍는다 (간판용).
        // jitter를 주면 글자마다 위아래로 1px씩 흔들려 손글씨처럼 보인다.
        public static void Draw(PixelCanvas canvas, int x, int y, string text, Color32 color, float alpha = 1f, int scale = 1,
            int jitter = 0)
        {
            if (Font == null || string.IsNullOrEmpty(text)) return;
            Font.RequestCharactersInTexture(text, Size, FontStyle.Normal);
            var atlas = (Texture2D)Font.material.mainTexture;
            Color32[] pixels = PixelCanvas.ReadPixels(atlas);
            int aw = atlas.width, ah = atlas.height;

            int cursor = x;
            foreach (char ch in text)
            {
                if (!Font.GetCharacterInfo(ch, out CharacterInfo info, Size, FontStyle.Normal))
                {
                    cursor += Size / 2 * scale;
                    continue;
                }
                int dy = jitter > 0 ? canvas.Rand(-jitter, jitter + 1) : 0;
                int gw = info.glyphWidth, gh = info.glyphHeight;
                for (int gy = 0; gy < gh; gy++)
                for (int gx = 0; gx < gw; gx++)
                {
                    float fx = (gx + 0.5f) / gw, fy = (gy + 0.5f) / gh;
                    // 아틀라스 안에서 글자가 돌아가 있을 수 있으니 네 모서리 uv를 보간한다.
                    Vector2 bottom = Vector2.Lerp(info.uvBottomLeft, info.uvBottomRight, fx);
                    Vector2 top = Vector2.Lerp(info.uvTopLeft, info.uvTopRight, fx);
                    Vector2 uv = Vector2.Lerp(bottom, top, fy);
                    int px = Mathf.Clamp((int)(uv.x * aw), 0, aw - 1), py = Mathf.Clamp((int)(uv.y * ah), 0, ah - 1);
                    if (pixels[py * aw + px].a < 110) continue;
                    int ox = cursor + (info.minX + gx) * scale, oy = y + (info.minY + gy + dy) * scale;
                    for (int sy = 0; sy < scale; sy++)
                    for (int sx = 0; sx < scale; sx++)
                        canvas.Blend(ox + sx, oy + sy, color, alpha);
                }
                cursor += info.advance * scale;
            }
        }

        public static void Centered(PixelCanvas canvas, int cx, int y, string text, Color32 color, float alpha = 1f, int scale = 1) =>
            Draw(canvas, cx - Width(text) * scale / 2, y, text, color, alpha, scale);
    }
}
