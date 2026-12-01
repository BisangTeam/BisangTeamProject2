using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;
using Object = UnityEngine.Object;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 관리실 모니터에 나오는 CCTV 화면.
    // 플레이 모드에서 실제 레이캐스트 화면을 카메라 자리·높이에서 찍어(Capture~/raw_*.png) CCTV처럼 가공한다.
    // 그래서 CAM 04 화면 속 H-1과 표시등은 실제 통로와 같다. 찍은 게 없으면 대신 단순한 그림을 쓴다.
    //   메뉴 Tools/Claude Game/Intro/Capture CCTV Frames (플레이 모드에서)
    public static partial class IntroBuilder
    {
        private const int FeedW = 128, FeedH = 96;
        private static string CaptureDir => Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, Root + "Capture~");

        private static readonly string[] HallFeedNames =
            { "feed_h1_0", "feed_h1_1", "feed_h1_2", "feed_h1_3", "feed_h1_4", "feed_h1_5", "feed_h1_6" };

        private static List<Texture2D> HallFeedTextures()
        {
            var list = new List<Texture2D>();
            foreach (string name in HallFeedNames) list.Add(T(name));
            return list;
        }

        #region 굽기

        // 찍어 둔 원본으로 모니터 화면만 다시 만든다. 씬은 같은 텍스처를 가리키므로 다시 짓지 않아도 된다.
        [MenuItem("Tools/Claude Game/Intro/Rebake CCTV Screens")]
        public static void RebakeCctv()
        {
            PendingTextures.Clear();
            BakeCctv();
            ImportPending();
        }

        private static void BakeCctv()
        {
            Color32[] locked = Feed("raw_h1_locked", "CAM 04", "중앙홀 출입구", "03:26:52", HallFallback(false));
            Color32[] open = Feed("raw_h1_open", "CAM 04", "중앙홀 출입구", "03:26:58", HallFallback(true));
            SaveFeed(locked, "feed_h1_0");
            SaveFeed(open, "feed_h1_1");
            SaveFeed(Knocked(open, 7f, new Vector2(10f, -9f), 0.35f, 101), "feed_h1_2");
            SaveFeed(Knocked(open, -23f, new Vector2(-6f, -26f), 0.6f, 102), "feed_h1_3");
            SaveFeed(Static(103, 0.25f), "feed_h1_4");
            SaveFeed(Static(104, 0.6f), "feed_h1_5");
            SaveFeed(NoSignal("CAM 04"), "feed_h1_6");

            SaveFeed(Feed("raw_cam01", "CAM 01", "후문 반입실", "03:26:50", RoomFallback(201)), "feed_cam01");
            SaveFeed(Feed("raw_cam02", "CAM 02", "의료용품 창고", "03:26:51", RoomFallback(202)), "feed_cam02");
            SaveFeed(NoSignal("CAM 03"), "feed_cam03");
            SaveFeed(Off(), "feed_cam05");
        }

        private static void SaveFeed(Color32[] pixels, string name)
        {
            var p = new PixelCanvas(FeedW, FeedH, name.GetHashCode());
            Array.Copy(pixels, p.C, pixels.Length);
            p.Save(Tex + name + ".png", false);
        }

        // 찍어 둔 화면이 있으면 잘라서 CCTV 색으로, 없으면 대신 그림
        private static Color32[] Feed(string raw, string cam, string place, string time, Color32[] fallback)
        {
            // 중앙홀 카메라는 문과 표시등이 크게 보이게 더 좁게 자른다.
            bool hall = raw.StartsWith("raw_h1");
            Color32[] picture = LoadRaw(raw, hall ? 0.66f : 0.8f, hall ? 0.45f : 0.42f) ?? fallback;
            var p = new PixelCanvas(FeedW, FeedH, raw.GetHashCode());
            for (int i = 0; i < picture.Length; i++)
            {
                Color32 s = picture[i];
                float lum = (0.3f * s.r + 0.59f * s.g + 0.11f * s.b) / 255f;
                lum = Mathf.Pow(Mathf.Clamp01(lum * 1.8f), 0.8f);
                Color32 col = new((byte)(lum * 200f), (byte)(lum * 232f), (byte)(lum * 210f), 255);
                // 표시등의 빨강·초록만 색을 남긴다.
                if (s.r > 70 && s.r > s.g * 1.7f && s.r > s.b * 1.7f) col = new Color32(255, (byte)(60 + lum * 40), 50, 255);
                else if (s.g > 70 && s.g > s.r * 1.5f && s.g > s.b * 1.3f) col = new Color32(80, 255, (byte)(100 + lum * 40), 255);
                p.C[i] = col;
            }
            if (hall) BloomLamp(p, picture);
            Vignette(p);
            Scanlines(p, raw.GetHashCode());
            p.Text(3, FeedH - 8, cam, new Color32(230, 236, 230, 255));
            p.Disc(FeedW - 17, FeedH - 6, 1.6f, new Color32(255, 50, 40, 255));
            p.Text(FeedW - 14, FeedH - 8, "REC", new Color32(230, 236, 230, 255));
            p.Text(FeedW - 35, 3, time, new Color32(220, 226, 220, 255));
            HangulText.Draw(p, 3, 3, place, new Color32(220, 226, 220, 255), 0.9f);
            return p.C;
        }

        // 저해상도로 줄이면 표시등이 한두 점뿐이라 색이 바뀐 걸 알아보기 어렵다. 문 왼쪽(동쪽 벽)에서
        // 가장 진한 빨강·초록 점을 찾아 CCTV 화면에서 번지듯 키운다.
        private static void BloomLamp(PixelCanvas p, Color32[] source)
        {
            int best = -1;
            float bestScore = 25f;
            bool green = false;
            for (int y = FeedH / 5; y < FeedH * 4 / 5; y++)
            for (int x = FeedW / 5; x < FeedW * 3 / 5; x++)
            {
                Color32 s = source[y * FeedW + x];
                float red = s.r - Mathf.Max(s.g, s.b), grn = s.g - Mathf.Max(s.r, s.b);
                float score = Mathf.Max(red, grn);
                if (score <= bestScore) continue;
                bestScore = score;
                best = y * FeedW + x;
                green = grn > red;
            }
            if (best < 0) return;
            float cx = best % FeedW + 0.5f, cy = best / FeedW + 0.5f;
            Color32 led = green ? new Color32(110, 255, 140, 255) : new Color32(255, 80, 60, 255);
            for (int y = (int)cy - 5; y <= cy + 5; y++)
            for (int x = (int)cx - 5; x <= cx + 5; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                if (d < 1.6f) p.Set(x, y, new Color32(255, 255, 230, 255));
                else if (d < 2.6f) p.Set(x, y, led);
                else if (d < 5f) p.Blend(x, y, led, 0.55f * (1f - (d - 2.6f) / 2.4f));
            }
        }

        private static Color32[] LoadRaw(string name, float zoom, float centerY)
        {
            string path = Path.Combine(CaptureDir, name + ".png");
            if (!File.Exists(path)) return null;
            var raw = new Texture2D(2, 2);
            raw.LoadImage(File.ReadAllBytes(path));
            int w = raw.width, h = raw.height;
            Color32[] src = raw.GetPixels32();
            Object.DestroyImmediate(raw);

            // 위에서 내려다보는 카메라처럼 아래쪽을 4:3으로 잘라 줄인다.
            float cropW = w * zoom, cropH = Mathf.Min(h, cropW * 0.75f);
            float cx = w * 0.5f, cy = Mathf.Clamp(h * centerY, cropH * 0.5f, h - cropH * 0.5f);
            var output = new Color32[FeedW * FeedH];
            for (int y = 0; y < FeedH; y++)
            for (int x = 0; x < FeedW; x++)
            {
                float x0 = cx - cropW * 0.5f + cropW * x / FeedW, x1 = cx - cropW * 0.5f + cropW * (x + 1) / FeedW;
                float y0 = cy - cropH * 0.5f + cropH * y / FeedH, y1 = cy - cropH * 0.5f + cropH * (y + 1) / FeedH;
                float r = 0, g = 0, b = 0;
                int n = 0;
                for (int sy = (int)y0; sy < Mathf.Max((int)y0 + 1, (int)y1); sy++)
                for (int sx = (int)x0; sx < Mathf.Max((int)x0 + 1, (int)x1); sx++)
                {
                    Color32 s = src[Mathf.Clamp(sy, 0, h - 1) * w + Mathf.Clamp(sx, 0, w - 1)];
                    r += s.r;
                    g += s.g;
                    b += s.b;
                    n++;
                }
                output[y * FeedW + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
            }
            return output;
        }

        private static void Vignette(PixelCanvas p)
        {
            for (int y = 0; y < FeedH; y++)
            for (int x = 0; x < FeedW; x++)
            {
                float dx = (x - FeedW * 0.5f) / (FeedW * 0.5f), dy = (y - FeedH * 0.5f) / (FeedH * 0.5f);
                p.Scale(x, y, Mathf.Lerp(1f, 0.45f, Mathf.Clamp01((dx * dx + dy * dy - 0.35f) * 0.9f)));
            }
        }

        private static void Scanlines(PixelCanvas p, int seed)
        {
            var rng = new System.Random(seed);
            for (int y = 0; y < FeedH; y++)
            {
                float k = y % 2 == 0 ? 0.86f : 1f;
                for (int x = 0; x < FeedW; x++) p.Scale(x, y, k * (0.94f + (float)rng.NextDouble() * 0.12f));
            }
        }

        // 카메라가 얻어맞아 돌아간 화면: 기울고 밀리고, 옆으로 번지고, 줄이 찢어진다.
        private static Color32[] Knocked(Color32[] source, float degrees, Vector2 shift, float tear, int seed)
        {
            var rng = new System.Random(seed);
            var output = new Color32[source.Length];
            float rad = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            var center = new Vector2(FeedW * 0.5f, FeedH * 0.5f);
            for (int y = 0; y < FeedH; y++)
            {
                int rowShift = rng.NextDouble() < tear * 0.3f ? rng.Next(-18, 18) : 0;
                for (int x = 0; x < FeedW; x++)
                {
                    Vector2 d = new Vector2(x + rowShift, y) - center - shift;
                    var s = new Vector2(cos * d.x + sin * d.y, -sin * d.x + cos * d.y) + center;
                    // 가로로 번진다
                    float r = 0, g = 0, b = 0;
                    for (int k = 0; k < 5; k++)
                    {
                        Color32 c = Sample(source, (int)s.x - k * 2, (int)s.y);
                        r += c.r;
                        g += c.g;
                        b += c.b;
                    }
                    float flash = 1.25f + (float)rng.NextDouble() * tear;
                    output[y * FeedW + x] = new Color32((byte)Mathf.Min(255, r / 5 * flash), (byte)Mathf.Min(255, g / 5 * flash), (byte)Mathf.Min(255, b / 5 * flash), 255);
                }
            }
            // 찢어진 띠
            for (int band = 0; band < 3 + (int)(tear * 6); band++)
            {
                int y0 = rng.Next(0, FeedH), height = rng.Next(1, 4);
                for (int y = y0; y < Mathf.Min(FeedH, y0 + height); y++)
                for (int x = 0; x < FeedW; x++)
                {
                    byte v = (byte)rng.Next(120, 255);
                    output[y * FeedW + x] = new Color32(v, v, v, 255);
                }
            }
            return output;
        }

        private static Color32 Sample(Color32[] source, int x, int y) =>
            x < 0 || y < 0 || x >= FeedW || y >= FeedH ? new Color32(6, 8, 8, 255) : source[y * FeedW + x];

        private static Color32[] Static(int seed, float roll)
        {
            var rng = new System.Random(seed);
            var output = new Color32[FeedW * FeedH];
            int bar = (int)(FeedH * roll);
            for (int y = 0; y < FeedH; y++)
            for (int x = 0; x < FeedW; x++)
            {
                float v = (float)rng.NextDouble();
                if (Mathf.Abs(y - bar) < 6) v = v * 0.5f + 0.5f;
                byte b = (byte)(v * 210f);
                output[y * FeedW + x] = new Color32(b, (byte)(b * 1.05f), b, 255);
            }
            return output;
        }

        private static Color32[] NoSignal(string cam)
        {
            var p = new PixelCanvas(FeedW, FeedH, cam.GetHashCode());
            p.Fill(new Color32(18, 26, 34, 255));
            p.Noise(0.15f);
            p.Frame(8, 34, FeedW - 16, 28, new Color32(120, 140, 150, 255));
            HangulText.Centered(p, FeedW / 2, 45, "신호 없음", new Color32(210, 220, 225, 255));
            p.Text(3, FeedH - 8, cam, new Color32(170, 180, 186, 255));
            p.TextCentered(FeedW / 2, 22, "NO SIGNAL", new Color32(120, 140, 150, 255));
            return p.C;
        }

        private static Color32[] Off()
        {
            var p = new PixelCanvas(FeedW, FeedH, 9905);
            p.Fill(new Color32(10, 12, 12, 255));
            p.Line(10, 80, 50, 20, new Color32(40, 46, 46, 255), 0.5f);
            p.Line(16, 82, 56, 22, new Color32(40, 46, 46, 255), 0.3f);
            p.Text(3, 3, "CAM 05", new Color32(50, 56, 56, 255));
            return p.C;
        }

        // 찍은 화면이 없을 때: 통로 끝 문과 옆 표시등
        private static Color32[] HallFallback(bool open)
        {
            var p = new PixelCanvas(FeedW, FeedH, open ? 301 : 300);
            p.Fill(new Color32(30, 32, 30, 255));
            for (int y = 0; y < 40; y++)
            {
                int inset = (40 - y) / 2;
                p.Rect(inset, y, FeedW - inset * 2, 1, new Color32((byte)(60 + y), (byte)(62 + y), (byte)(56 + y), 255));
            }
            p.Rect(48, 30, 30, 44, new Color32(110, 106, 92, 255));
            p.Rect(62, 30, 2, 44, new Color32(40, 40, 40, 255));
            p.Rect(52, 54, 8, 10, new Color32(30, 36, 38, 255));
            p.Rect(66, 54, 8, 10, new Color32(30, 36, 38, 255));
            p.Disc(86, 52, 2.4f, open ? new Color32(70, 255, 110, 255) : new Color32(255, 60, 44, 255));
            p.Noise(0.1f);
            return p.C;
        }

        private static Color32[] RoomFallback(int seed)
        {
            var p = new PixelCanvas(FeedW, FeedH, seed);
            p.Fill(new Color32(40, 42, 40, 255));
            p.Rect(0, 0, FeedW, 34, new Color32(70, 70, 64, 255));
            for (int i = 0; i < 5; i++) p.Rect(p.Rand(0, 110), p.Rand(20, 50), p.Rand(10, 30), p.Rand(10, 30), new Color32(90, 86, 76, 255));
            p.Mottle(0.2f, 10);
            return p.C;
        }

        #endregion

        #region 플레이 모드에서 찍기

        private struct Shot
        {
            public string Name;
            public Vector2 From;   // 설계 좌표
            public Vector2 LookAt; // 설계 좌표
            public float Height;   // 눈높이 더하기 (벽 높이 1 기준)
            public bool HallOpen;
        }

        private static readonly Shot[] Shots =
        {
            new() { Name = "raw_h1_locked", From = new Vector2(13.35f, 17.12f), LookAt = new Vector2(12.6f, 19.5f), Height = 0.34f },
            new() { Name = "raw_h1_open", From = new Vector2(13.35f, 17.12f), LookAt = new Vector2(12.6f, 19.5f), Height = 0.34f, HallOpen = true },
            new() { Name = "raw_cam01", From = new Vector2(2.25f, 5.75f), LookAt = new Vector2(6.3f, 2.5f), Height = 0.36f },
            new() { Name = "raw_cam02", From = new Vector2(15.75f, 2.25f), LookAt = new Vector2(12.0f, 5.5f), Height = 0.36f }
        };

        private static int _shot = -1;
        private static int _wait;

        [MenuItem("Tools/Claude Game/Intro/Capture CCTV Frames (플레이 모드에서)")]
        public static void CaptureCctv()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("RealHyunzun_Main을 플레이한 상태에서 실행하세요.");
                return;
            }
            Directory.CreateDirectory(CaptureDir);
            _shot = 0;
            _wait = 0;
            EditorApplication.update -= StepCapture;
            EditorApplication.update += StepCapture;
        }

        public static bool CaptureRunning => _shot >= 0;

        private static void StepCapture()
        {
            if (!Application.isPlaying || _shot < 0 || _shot >= Shots.Length)
            {
                FinishCapture();
                return;
            }
            Shot shot = Shots[_shot];
            if (_wait == 0) Prepare(shot);
            if (++_wait < 6) return;
            Grab(shot.Name);
            _wait = 0;
            _shot++;
            if (_shot >= Shots.Length) FinishCapture();
        }

        private static void Prepare(Shot shot)
        {
            var player = GameObject.Find("Left/Map Player");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 from = P(shot.From.x, shot.From.y);
            Vector2 look = P(shot.LookAt.x, shot.LookAt.y) - from;
            float angle = Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f;
            body.position = from;
            body.rotation = angle;
            player.transform.SetPositionAndRotation(from, Quaternion.Euler(0f, 0f, angle));
            foreach (var eye in Object.FindObjectsByType<EyeModule>(FindObjectsSortMode.None)) eye.BloodGauge = eye.Capacity;
            SetHeight(shot.Height);
            SetActiveByName("H-1 Lock (잠김)", !shot.HallOpen);
            SetActiveByName("H-1 Lock (해제)", shot.HallOpen);
        }

        private static void Grab(string name)
        {
            var view = Object.FindAnyObjectByType<RaycastRenderer2D>();
            var raw = view != null ? (RawImage)typeof(RaycastRenderer2D).GetField("rawImage", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(view) : null;
            if (raw == null || raw.texture is not Texture2D texture)
            {
                Debug.LogWarning("레이캐스트 화면을 찾지 못함");
                return;
            }
            File.WriteAllBytes(Path.Combine(CaptureDir, name + ".png"), texture.EncodeToPNG());
            Debug.Log("CCTV 찍음: " + name);
        }

        private static void FinishCapture()
        {
            EditorApplication.update -= StepCapture;
            _shot = -1;
            if (!Application.isPlaying) return;
            SetHeight(0f);
            SetActiveByName("H-1 Lock (잠김)", true);
            SetActiveByName("H-1 Lock (해제)", false);
            PendingTextures.Clear();
            BakeCctv();
            ImportPending();
            Debug.Log("CCTV 화면을 다시 구웠습니다. 플레이를 멈추면 원래 상태로 돌아갑니다.");
        }

        private static void SetHeight(float offset)
        {
            var pulse = Object.FindAnyObjectByType<LowBloodPulse>(FindObjectsInactive.Include);
            if (pulse == null) return;
            FieldInfo field = typeof(LowBloodPulse).GetField("<HeightOffset>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(pulse, offset);
        }

        private static void SetActiveByName(string name, bool active)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name) t.gameObject.SetActive(active);
        }

        #endregion
    }
}
