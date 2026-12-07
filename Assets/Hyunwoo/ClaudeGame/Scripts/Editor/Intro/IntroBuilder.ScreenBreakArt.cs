using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // ScreenBreak(화면 밖 공포 연출)가 쓰는 그림을 굽는다. 결과는 Intro/Textures/scare_*.png.
    //  · 얼굴 9장, 손 5장, 몸통: JUN의 Monster3 그림(Assets/JUN/Enemy/Capture)을 영역 평균으로 줄인다.
    //    팀원이 그린 몬스터 그림이라 그대로 쓰고, JUN의 파일과 가져오기 설정은 읽기만 한다.
    //  · 피와 가장자리 어둠: 사진 결(PhotoSurface)을 검붉게 다시 칠한 판.
    //   메뉴 Tools/Hyunwoo/공포 연출/화면 밖 연출 그림 굽기
    public static partial class IntroBuilder
    {
        internal const string ScareFacePrefix = "scare_face_", ScareTorso = "scare_torso";
        internal const string ScareBlood = "scare_blood", ScareVignette = "scare_vignette";
        internal static readonly string[] ScareHandPoses = { "Reach", "Curl", "Unfold", "Spread", "Sweep" };
        internal static string ScareHand(string pose) => "scare_hand_" + pose.ToLowerInvariant();
        private const string JunCapture = "Assets/JUN/Enemy/Capture/";

        [MenuItem("Tools/Hyunwoo/공포 연출/화면 밖 연출 그림 굽기")]
        public static void BakeScreenBreakArt()
        {
            PendingTextures.Clear();
            // 얼굴 한 장(1152×768)을 384×256으로: 화면을 가득 채워도 게임 화면 한 픽셀보다 조금 굵다.
            BakeSheet(JunCapture + "Monster3-Face-Lunge.png", s => s.name.StartsWith("Face_", StringComparison.Ordinal),
                s => ScareFacePrefix + s.name.Substring(5), 1f / 3f);
            BakeSheet(JunCapture + "Grip.png", s => ScareHandPoses.Contains(s.name), s => ScareHand(s.name), 0.25f);
            BakeWhole(JunCapture + "Monster3-UpperBody.png", ScareTorso, 0.2f);
            BakeBlood();
            BakeVignette();
            ImportPending();
        }

        private static void BakeSheet(string path, Func<Sprite, bool> pick, Func<Sprite, string> name, float scale)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) throw new InvalidOperationException(path + "을 찾지 못했습니다.");
            Color32[] src = PixelCanvas.ReadPixels(tex);
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Where(pick).ToArray();
            if (sprites.Length == 0) throw new InvalidOperationException(path + "에서 쓸 조각을 찾지 못했습니다.");
            foreach (Sprite sprite in sprites)
            {
                Rect t = sprite.textureRect;
                var r = new RectInt(Mathf.RoundToInt(t.x), Mathf.RoundToInt(t.y), Mathf.RoundToInt(t.width), Mathf.RoundToInt(t.height));
                int w = Mathf.Max(8, Mathf.RoundToInt(r.width * scale)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * scale));
                SaveRaw(ScareGrade(Shrink(src, tex.width, r, w, h)), name(sprite));
            }
        }

        private static void BakeWhole(string path, string name, float scale)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) throw new InvalidOperationException(path + "을 찾지 못했습니다.");
            Color32[] src = PixelCanvas.ReadPixels(tex);
            var r = new RectInt(0, 0, tex.width, tex.height);
            SaveRaw(ScareGrade(Shrink(src, tex.width, r, Mathf.RoundToInt(tex.width * scale), Mathf.RoundToInt(tex.height * scale))), name);
        }

        // 알파 가중 영역 평균: 투명한 바탕의 검은색이 가장자리로 번져 외곽선처럼 보이지 않게 한다.
        private static PixelCanvas Shrink(Color32[] src, int sw, RectInt r, int w, int h)
        {
            var p = new PixelCanvas(w, h, 1);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = r.x + x * r.width / w, x1 = Mathf.Max(x0 + 1, r.x + (x + 1) * r.width / w);
                int y0 = r.y + y * r.height / h, y1 = Mathf.Max(y0 + 1, r.y + (y + 1) * r.height / h);
                float cr = 0f, cg = 0f, cb = 0f, ca = 0f;
                int n = 0;
                for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    Color32 c = src[j * sw + i];
                    cr += c.r * (float)c.a;
                    cg += c.g * (float)c.a;
                    cb += c.b * (float)c.a;
                    ca += c.a;
                    n++;
                }
                p.C[y * w + x] = ca <= 0f
                    ? new Color32(0, 0, 0, 0)
                    : new Color32((byte)(cr / ca), (byte)(cg / ca), (byte)(cb / ca), (byte)(ca / n));
            }
            return p;
        }

        // 깨끗한 그림 티가 나지 않게 병원 조명 쪽으로 조금 어둡고 바래게 한다.
        private static PixelCanvas ScareGrade(PixelCanvas p)
        {
            for (int i = 0; i < p.C.Length; i++)
            {
                Color32 c = p.C[i];
                float l = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f);
                p.C[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.Lerp(c.r, l, 0.15f) * 0.9f, 0, 255),
                    (byte)Mathf.Clamp(Mathf.Lerp(c.g, l, 0.15f) * 0.9f, 0, 255),
                    (byte)Mathf.Clamp(Mathf.Lerp(c.b, l, 0.15f) * 0.92f, 0, 255), c.a);
            }
            return p;
        }

        // 피: 낡은 페인트 사진의 결을 검붉게. 반복해서 찍으므로 이어 붙여도 티 나지 않게 반복 텍스처로 둔다.
        private static void BakeBlood()
        {
            PixelCanvas p = PhotoSurface(128, 128, Mat.Paint, new Color32(78, 9, 11, 255), 7711, 1.3f, 0.15f);
            SaveRaw(p, ScareBlood, true);
        }

        // 가장자리 어둠: 흙 사진의 결을 거의 검게 칠하고, 가운데로 갈수록 투명하다. 결이 어두운 곳이 더 짙다.
        private static void BakeVignette()
        {
            const int w = 192, h = 108;
            PixelCanvas p = PhotoSurface(w, h, Mat.Rubber, new Color32(62, 8, 10, 255), 7712, 1.1f, 0.2f);
            float mean = 0f;
            foreach (Color32 c in p.C) mean += c.r + c.g + c.b;
            mean = Mathf.Max(1f, mean / p.C.Length);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Color32 c = p.C[i];
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(u * u * 0.8f + v * v * 1.15f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1.2f, d));
                float grain = (c.r + c.g + c.b) / mean;
                a *= Mathf.Clamp(1.25f - 0.4f * grain, 0.6f, 1.2f);
                p.C[i] = new Color32(c.r, c.g, c.b, (byte)(Mathf.Clamp01(a) * 245f));
            }
            SaveRaw(p, ScareVignette);
        }

        internal static bool ScreenBreakArtExists =>
            T(ScareFacePrefix + "08") != null && T(ScareHand("Spread")) != null && T(ScareTorso) != null
            && T(ScareBlood) != null && T(ScareVignette) != null;
    }
}
