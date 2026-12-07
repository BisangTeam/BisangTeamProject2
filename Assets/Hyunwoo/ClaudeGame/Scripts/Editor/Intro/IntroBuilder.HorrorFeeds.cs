using System.IO;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;
using Object = UnityEngine.Object;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 공포 연출(CctvDread)에서 다시 켜진 CAM 04가 보여 주는 화면: 관리실 북쪽 벽 환풍구 구멍 안, 바닥 높이에서 본 관리실.
    // 실제 레이캐스트 화면을 그 자리에서 찍어(Capture~/raw_vent_kwan.png) CCTV 색으로 가공하고, 가장자리에 구멍 테두리를 어둡게 앉힌다.
    // 두 장(a, b)은 조금씩 어긋나 있어 번갈아 보여 주면 손에 든 카메라처럼 흔들린다.
    //   메뉴 Tools/Hyunwoo/공포 연출/관리실 환풍구 화면 찍기 (플레이 모드에서)
    public static partial class IntroBuilder
    {
        internal const string VentFeedA = "feed_vent_kwan_a", VentFeedB = "feed_vent_kwan_b";
        private const string VentRaw = "raw_vent_kwan";

        [MenuItem("Tools/Hyunwoo/공포 연출/관리실 환풍구 화면 굽기")]
        public static void BakeVentFeed()
        {
            PendingTextures.Clear();
            Color32[] picture = Feed(VentRaw, "CAM 04", "", "", HallFallback(false));
            SaveFeed(Rec(HoleRim(Shifted(picture, 0, 0), 1701)), VentFeedA);
            SaveFeed(Rec(HoleRim(Shifted(picture, 2, -1), 1702)), VentFeedB);
            ImportPending();
        }

        // 녹화 중 빨간 점. 구멍 테두리에 가리지 않게 안쪽에 다시 찍는다.
        private static Color32[] Rec(Color32[] pixels)
        {
            var p = new PixelCanvas(FeedW, FeedH, 1703);
            System.Array.Copy(pixels, p.C, pixels.Length);
            // Feed()가 모서리에 찍은 점은 구멍 테두리 안이라 지운다.
            for (int y = FeedH - 11; y < FeedH; y++)
            for (int x = FeedW - 11; x < FeedW; x++)
                p.Set(x, y, new Color32(5, 6, 6, 255));
            p.Disc(FeedW - 19, FeedH - 15, 1.7f, new Color32(220, 48, 40, 255));
            return p.C;
        }

        public static bool VentRawExists => File.Exists(Path.Combine(CaptureDir, VentRaw + ".png"));

        private static Color32[] Shifted(Color32[] source, int dx, int dy)
        {
            var output = new Color32[source.Length];
            for (int y = 0; y < FeedH; y++)
            for (int x = 0; x < FeedW; x++)
                output[y * FeedW + x] = Sample(source, x - dx, y - dy);
            return output;
        }

        // 렌즈 바로 앞 구멍 테두리: 둘레가 고르지 않게 어둡고, 안쪽 경계만 흐릿하게 빛을 받는다.
        private static Color32[] HoleRim(Color32[] source, int seed)
        {
            var rng = new System.Random(seed);
            float wobbleA = (float)rng.NextDouble() * 6f, wobbleB = (float)rng.NextDouble() * 6f;
            var output = new Color32[source.Length];
            for (int y = 0; y < FeedH; y++)
            for (int x = 0; x < FeedW; x++)
            {
                float u = (x + 0.5f) / FeedW * 2f - 1f, v = (y + 0.5f) / FeedH * 2f - 1f;
                float angle = Mathf.Atan2(v, u);
                // 철판을 뜯어낸 네모난 구멍. 날이 잘게 일그러져 있다.
                float jag = 0.018f * Mathf.Sin(angle * 9f + wobbleA) + 0.012f * Mathf.Sin(angle * 23f + wobbleB)
                            + 0.02f * ((float)rng.NextDouble() - 0.5f);
                float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u * 0.98f), 8f) + Mathf.Pow(Mathf.Abs(v * 1.04f), 8f), 0.125f) + jag;
                // 렌즈에 너무 가까워 초점이 맞지 않는 날: 넓고 흐리게 어두워진다. 아래쪽 날이 더 가깝다.
                float near = v < 0f ? -0.05f * v : 0f;
                float dark = Mathf.InverseLerp(0.8f - near, 1.0f - near, d);
                Color32 c = source[y * FeedW + x];
                // 바닥 높이라 방이 어둡게 찍힌다. 작은 모니터에서도 책상과 의자가 알아보이게 밝힌다.
                float keep = Mathf.Lerp(1.6f, 0.04f, Mathf.SmoothStep(0f, 1f, dark));
                // 경계 바로 안쪽의 얇은 띠: 구멍 날이 모니터 불빛을 받는다.
                float edge = Mathf.Clamp01(1f - Mathf.Abs(d - (0.9f - near)) / 0.025f) * 0.14f;
                output[y * FeedW + x] = new Color32(
                    (byte)Mathf.Clamp(c.r * keep + 120 * edge, 0, 255),
                    (byte)Mathf.Clamp(c.g * keep + 136 * edge, 0, 255),
                    (byte)Mathf.Clamp(c.b * keep + 122 * edge, 0, 255), 255);
            }
            return output;
        }

        #region 플레이 모드에서 찍기

        private static int _ventWait = -1;
        private static Vector2 _ventFrom, _ventLook;

        [MenuItem("Tools/Hyunwoo/공포 연출/관리실 환풍구 화면 찍기 (플레이 모드에서)")]
        public static void CaptureVentFeed()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("연출 씬을 플레이한 상태에서 실행하세요.");
                return;
            }
            VentMouth mouth = null;
            foreach (VentMouth m in Object.FindObjectsByType<VentMouth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m.RoomName == "관리실") mouth = m;
            var pad = GameObject.Find("Use · 출입 통제반 숫자판");
            if (mouth == null || pad == null)
            {
                Debug.LogWarning("관리실 환풍구나 숫자판을 찾지 못했습니다.");
                return;
            }
            // 구멍 바로 앞(방 쪽)에서, 숫자판 앞에 설 사람 쪽을 본다. 환풍구의 위쪽(up)이 방을 향한다.
            Vector2 into = mouth.transform.up;
            _ventFrom = (Vector2)mouth.transform.position + into * 0.1f;
            _ventLook = pad.transform.position;
            Directory.CreateDirectory(CaptureDir);
            _ventWait = 0;
            EditorApplication.update -= StepVentCapture;
            EditorApplication.update += StepVentCapture;
        }

        public static bool VentCaptureRunning => _ventWait >= 0;

        private static void StepVentCapture()
        {
            if (!Application.isPlaying)
            {
                EditorApplication.update -= StepVentCapture;
                _ventWait = -1;
                return;
            }
            var player = GameObject.Find("Left/Map Player");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 look = _ventLook - _ventFrom;
            float angle = Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f;
            body.position = _ventFrom;
            body.rotation = angle;
            player.transform.SetPositionAndRotation(_ventFrom, Quaternion.Euler(0f, 0f, angle));
            foreach (var eye in Object.FindObjectsByType<EyeModule>(FindObjectsSortMode.None)) eye.BloodGauge = eye.Capacity;
            SetHeight(-0.33f);
            if (++_ventWait < 8) return;
            Grab(VentRaw);
            SetHeight(0f);
            EditorApplication.update -= StepVentCapture;
            _ventWait = -1;
            BakeVentFeed();
            Debug.Log("관리실 환풍구 화면을 찍고 구웠습니다: " + VentFeedA + ", " + VentFeedB);
        }

        #endregion
    }
}
