#if UNITY_EDITOR
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame
{
    public sealed partial class PictureFrame
    {
        private const float PixelsPerUnit = 330f;
        private const int MaxPixels = 168;
        private bool _ownsPreview;

        public void SetPicture(Texture2D newPicture)
        {
            picture = newPicture;
            if (Application.isPlaying) BakeArtwork();
            else ShowInEditor();
        }

        private void OnValidate()
        {
            if (Application.isPlaying) return;
            ShowInEditor();
        }

        private void ShowInEditor()
        {
            if (_decor == null) _decor = GetComponent<RaycastWallDecoration2D>();
            if (_decor == null) return;
            Vector2 size = FrameSize(picture);
            _decor.Configure(picture != null ? picture : _decor.Image, size.x, size.y, elevation);
        }

        internal void BakeArtwork()
        {
            if (_decor == null) _decor = GetComponent<RaycastWallDecoration2D>();
            ReleasePreview();
            _ownsPreview = Application.isPlaying;
            _size = FrameSize(picture);
            float ppu = Mathf.Min(PixelsPerUnit, MaxPixels / Mathf.Max(_size.x, _size.y));
            int w = Mathf.Max(8, Mathf.RoundToInt(_size.x * ppu));
            int h = Mathf.Max(8, Mathf.RoundToInt(_size.y * ppu));
            int frame = frameThickness > 0f ? Mathf.Max(2, Mathf.RoundToInt(frameThickness * ppu)) : 0;
            int mat = matThickness > 0f ? Mathf.Max(1, Mathf.RoundToInt(matThickness * ppu)) : 0;

            var px = new Color32[w * h];
            var rng = new System.Random(name.GetHashCode() ^ Mathf.RoundToInt(transform.position.x * 97f + transform.position.y * 31f));
            PaintFrame(px, w, h, frame, rng);
            PaintMat(px, w, h, frame, mat, rng);
            RectInt inner = new(frame + mat, frame + mat, w - 2 * (frame + mat), h - 2 * (frame + mat));
            PaintPicture(px, w, inner, rng);
            if (glass) PaintGlare(px, w, h, frame);

            _face = MakeTexture(px, w, h, "Frame " + name);
            _lying = MakeTexture(Rotate180(glass ? Cracked(px, w, h, frame, rng) : px), w, h, "Frame (누움) " + name);
            Color32 edge = Shade(FrameColor(), 0.75f);
            _edge = MakeTexture(new[] { edge, edge, edge, edge }, 2, 2, "Frame Edge " + name);

            _decor.Configure(_face, _size.x, _size.y, elevation);
        }

        private void PaintFrame(Color32[] px, int w, int h, int frame, System.Random rng)
        {
            if (frame <= 0) return;
            Color32 baseC = FrameColor();
            bool wood = frameStyle is FrameStyle.DarkWood or FrameStyle.LightWood;
            float grainSeed = (float)rng.NextDouble() * 10f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int d = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                if (d >= frame) continue;
                bool horizontal = Mathf.Min(y, h - 1 - y) <= Mathf.Min(x, w - 1 - x);
                float along = horizontal ? x : y;
                float k = 1f;
                if (wood) k += 0.1f * Mathf.Sin(along * 0.9f + grainSeed + d * 2.1f) + 0.06f * (float)(rng.NextDouble() - 0.5);
                else if (frameStyle == FrameStyle.Gold) k += 0.12f * Mathf.Sin(along * 0.5f + d) + 0.05f * (float)(rng.NextDouble() - 0.5);
                else k += 0.04f * (float)(rng.NextDouble() - 0.5);
                // 바깥 모서리는 위·왼쪽이 밝고, 안쪽 모서리는 반대로 밝다 (볼록한 테).
                bool top = y > h / 2 ? h - 1 - y == d : false;
                bool left = x < w / 2 ? x == d : false;
                if (d == 0) k *= top || left ? 1.25f : 0.7f;
                else if (d == frame - 1) k *= top || left ? 0.72f : 1.15f;
                px[y * w + x] = Shade(baseC, k);
            }
        }

        private void PaintMat(Color32[] px, int w, int h, int frame, int mat, System.Random rng)
        {
            Color32 m = matColor;
            for (int y = frame; y < h - frame; y++)
            for (int x = frame; x < w - frame; x++)
            {
                float k = 1f + 0.035f * (float)(rng.NextDouble() - 0.5);
                // 테두리가 속지 위쪽과 왼쪽에 그림자를 드리운다.
                if (y == h - frame - 1 || x == frame) k *= 0.8f;
                px[y * w + x] = Shade(m, k);
            }
            // 사진 둘레의 얇은 홈
            if (mat <= 1) return;
            int x0 = frame + mat - 1, y0 = frame + mat - 1, x1 = w - frame - mat, y1 = h - frame - mat;
            for (int x = x0; x <= x1; x++)
            {
                Mul(px, w, x, y0, 0.86f);
                Mul(px, w, x, y1, 0.86f);
            }
            for (int y = y0; y <= y1; y++)
            {
                Mul(px, w, x0, y, 0.86f);
                Mul(px, w, x1, y, 0.86f);
            }
        }

        private void PaintPicture(Color32[] px, int w, RectInt inner, System.Random rng)
        {
            if (inner.width <= 0 || inner.height <= 0) return;
            if (picture == null) return;
            // 비율을 지켜 안쪽 칸에 다 들어가게 맞추고 가운데에 둔다.
            float aspect = picture.width / (float)picture.height;
            int pw = inner.width, ph = Mathf.RoundToInt(pw / aspect);
            if (ph > inner.height)
            {
                ph = inner.height;
                pw = Mathf.Max(1, Mathf.RoundToInt(ph * aspect));
            }
            int ox = inner.x + (inner.width - pw) / 2, oy = inner.y + (inner.height - ph) / 2;
            Color32[] src = ReadScaled(picture, pw, ph);
            if (src == null) return;

            float sepia = age * 0.55f;
            for (int y = 0; y < ph; y++)
            for (int x = 0; x < pw; x++)
            {
                Color32 c = src[y * pw + x];
                float r = c.r, g = c.g, b = c.b;
                if (sepia > 0f)
                {
                    float l = 0.3f * r + 0.59f * g + 0.11f * b;
                    r = Mathf.Lerp(r, l * 1.08f + 12f, sepia);
                    g = Mathf.Lerp(g, l * 0.98f + 4f, sepia);
                    b = Mathf.Lerp(b, l * 0.78f, sepia);
                }
                // 가장자리를 조금 어둡게
                float dx = (x + 0.5f) / pw - 0.5f, dy = (y + 0.5f) / ph - 0.5f;
                float k = 1f - age * 0.75f * (dx * dx + dy * dy) - age * 0.06f * (float)rng.NextDouble();
                Color32 back = px[(oy + y) * w + ox + x];
                float a = c.a / 255f;
                px[(oy + y) * w + ox + x] = new Color32(
                    (byte)Mathf.Clamp(Mathf.Lerp(back.r, r * k, a), 0f, 255f),
                    (byte)Mathf.Clamp(Mathf.Lerp(back.g, g * k, a), 0f, 255f),
                    (byte)Mathf.Clamp(Mathf.Lerp(back.b, b * k, a), 0f, 255f), 255);
            }
        }

        // 유리에 비친 비스듬한 빛줄 두 가닥
        private static void PaintGlare(Color32[] px, int w, int h, int frame)
        {
            for (int y = frame; y < h - frame; y++)
            for (int x = frame; x < w - frame; x++)
            {
                float s = x + (h - y) * 0.7f;
                float band = w * 0.28f;
                float alpha = 0f;
                if (s > band && s < band + w * 0.09f) alpha = 0.1f;
                else if (s > band + w * 0.13f && s < band + w * 0.16f) alpha = 0.06f;
                if (alpha <= 0f) continue;
                Color32 c = px[y * w + x];
                px[y * w + x] = new Color32((byte)Mathf.Lerp(c.r, 255f, alpha), (byte)Mathf.Lerp(c.g, 255f, alpha), (byte)Mathf.Lerp(c.b, 255f, alpha), 255);
            }
        }

        // 떨어진 뒤의 그림: 한 점에서 퍼지는 금
        private static Color32[] Cracked(Color32[] source, int w, int h, int frame, System.Random rng)
        {
            var px = (Color32[])source.Clone();
            int cx = frame + (int)((w - 2 * frame) * (0.3f + 0.4f * (float)rng.NextDouble()));
            int cy = frame + (int)((h - 2 * frame) * (0.25f + 0.35f * (float)rng.NextDouble()));
            int rays = 5 + rng.Next(0, 3);
            for (int i = 0; i < rays; i++)
            {
                float angle = (i + (float)rng.NextDouble() * 0.6f) / rays * Mathf.PI * 2f;
                float x = cx, y = cy;
                int length = (int)(Mathf.Max(w, h) * (0.35f + 0.5f * (float)rng.NextDouble()));
                for (int s = 0; s < length; s++)
                {
                    angle += ((float)rng.NextDouble() - 0.5f) * 0.5f;
                    x += Mathf.Cos(angle);
                    y += Mathf.Sin(angle);
                    int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y);
                    if (ix < frame || iy < frame || ix >= w - frame || iy >= h - frame) break;
                    Color32 c = px[iy * w + ix];
                    px[iy * w + ix] = new Color32((byte)Mathf.Lerp(c.r, 236f, 0.55f), (byte)Mathf.Lerp(c.g, 236f, 0.55f), (byte)Mathf.Lerp(c.b, 232f, 0.55f), 255);
                }
            }
            return px;
        }

        private static Color32[] Rotate180(Color32[] px)
        {
            var result = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) result[i] = px[px.Length - 1 - i];
            return result;
        }

        // 아무 텍스처나 w×h로 줄여 읽는다. 큰 사진을 점 하나씩 골라 줄이면 멀리서 반짝거리므로 영역 평균을 낸다.
        private static Color32[] ReadScaled(Texture2D source, int w, int h)
        {
            int sw = 0, sh = 0;
            Color32[] src = null;
            if (source.isReadable && source.width * source.height <= 512 * 512)
            {
                try
                {
                    src = source.GetPixels32();
                    sw = source.width;
                    sh = source.height;
                }
                catch (UnityException)
                {
                    src = null;
                }
            }

            if (src == null)
            {
                // Read/Write가 꺼진 사진은 GPU에서 한 번 그려 읽어 온다. 영역 평균을 위해 4배 크기까지만 줄여 둔다.
                sw = Mathf.Clamp(w * 4, 1, source.width);
                sh = Mathf.Clamp(h * 4, 1, source.height);
                RenderTexture rt = RenderTexture.GetTemporary(sw, sh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture previous = RenderTexture.active;
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(sw, sh, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, sw, sh), 0, 0);
                copy.Apply();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                src = copy.GetPixels32();
                if (Application.isPlaying) Destroy(copy);
                else DestroyImmediate(copy);
            }

            var result = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = x * sw / w, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / w);
                int y0 = y * sh / h, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / h);
                float r = 0, g = 0, b = 0, a = 0;
                int n = 0;
                for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    Color32 p = src[j * sw + i];
                    r += p.r;
                    g += p.g;
                    b += p.b;
                    a += p.a;
                    n++;
                }
                result[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
            }
            return result;
        }

        private static Texture2D MakeTexture(Color32[] px, int w, int h, string textureName)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = textureName,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.None
            };
            tex.SetPixels32(px);
            tex.Apply(false, false); // 렌더러가 픽셀을 읽어 가야 하므로 읽기 가능으로 둔다
            return tex;
        }

        private static Color32 Shade(Color32 c, float k) =>
            new((byte)Mathf.Clamp(c.r * k, 0f, 255f), (byte)Mathf.Clamp(c.g * k, 0f, 255f), (byte)Mathf.Clamp(c.b * k, 0f, 255f), 255);

        private static void Mul(Color32[] px, int w, int x, int y, float k) => px[y * w + x] = Shade(px[y * w + x], k);

        private void ReleasePreview()
        {
            if (!_ownsPreview) return;
            if (_face != null) Destroy(_face);
            if (_lying != null) Destroy(_lying);
            if (_edge != null) Destroy(_edge);
            _ownsPreview = false;
        }

        private void OnDestroy() => ReleasePreview();

        [ContextMenu("벽에 붙이기")]
        private void SnapToWall()
        {
            Vector2 at = transform.position;
            Vector2 best = Vector2.zero;
            float bestDistance = float.MaxValue;
            Vector2 bestNormal = transform.up;
            foreach (Vector2 dir in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                RaycastHit2D hit = Physics2D.Raycast(at, dir, 1.2f, wallMask);
                if (hit.collider == null || hit.distance >= bestDistance) continue;
                bestDistance = hit.distance;
                best = hit.point;
                bestNormal = -dir;
            }
            if (bestDistance == float.MaxValue)
            {
                Debug.LogWarning("가까운 벽을 찾지 못했다 (1.2유닛 안).", this);
                return;
            }
            Undo.RecordObject(transform, "액자 벽에 붙이기");
            transform.position = best + bestNormal * WallGap;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(bestNormal.y, bestNormal.x) * Mathf.Rad2Deg - 90f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!dropOnApproach) return;
            Gizmos.color = new Color(1f, 0.4f, 0.3f, 0.8f);
            Vector3 at = transform.position;
            const int steps = 24;
            Vector3 previous = at + transform.right * triggerDistance;
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.PI * i / steps;
                Vector3 next = at + (transform.right * Mathf.Cos(a) + transform.up * Mathf.Sin(a)) * triggerDistance;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }

    // 빌드에 들어가는 씬 사본에 완성된 텍스처를 담는다. 작업 중인 씬 파일은 저장하지 않는다.
    internal sealed class PictureFrameSceneBaker : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PictureFrame frame in root.GetComponentsInChildren<PictureFrame>(true))
                    frame.BakeArtwork();
            }
        }
    }
}
#endif
