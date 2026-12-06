using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 멸균실·기계실의 증기. 플레이어가 증기 구역(areas, 유니티 좌표) 안에 있으면 화면이 거리만큼 뿌옇게 흐려진다.
    //  · 렌더러가 다 그린 뒤(AfterDraw) 깊이 버퍼를 보고 먼 것일수록 증기 색에 묻는다. 가까운 것은 보이고 멀리는 보이지 않는다.
    //  · 증기는 천천히 일렁이고, 가끔 멸균기가 증기를 뿜을 때(burst) 잠깐 짙어진다. 그때 쉭 소리가 난다.
    //  · 환풍구 안에서는 그리지 않는다. 소리(기계음)는 그대로 들리니 귀와 미니맵으로 길을 찾는다.
    public sealed class SteamVeil : MonoBehaviour
    {
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField] private Transform player;
        [Tooltip("증기가 차 있는 곳 (유니티 좌표)")]
        [SerializeField] private Rect[] areas;
        [Tooltip("구역마다 짙기 0~1")]
        [SerializeField] private float[] density;
        [Tooltip("구역 밖으로 이만큼(유닛)까지 옅게 번진다")]
        [SerializeField, Min(0.1f)] private float edge = 1.2f;
        [SerializeField] private Color32 color = new(112, 116, 112, 255);
        [Tooltip("이 거리(유닛)에서 증기가 63%쯤 덮는다")]
        [SerializeField, Min(0.2f)] private float thickness = 1.8f;
        [Header("뿜기")]
        [SerializeField] private Transform[] vents;
        [SerializeField, Min(1f)] private float burstEvery = 11f;
        [SerializeField] private AudioSource hiss;

        private const int Lut = 256;
        private const float LutRange = 12f;
        private readonly float[] _fog = new float[Lut];
        private float[] _col = new float[0];
        private float[] _row = new float[0];
        private float _level, _burst, _nextBurst;
        private float _builtThickness = -1f;

        private void OnEnable()
        {
            if (view != null) view.AfterDraw += Draw;
            _nextBurst = Time.time + burstEvery * 0.5f;
        }

        private void OnDisable()
        {
            if (view != null) view.AfterDraw -= Draw;
        }

        private void Update()
        {
            if (player == null) return;
            Vector2 p = player.position;
            float target = 0f;
            for (int i = 0; areas != null && i < areas.Length; i++)
            {
                float d = Distance(areas[i], p);
                if (d >= edge) continue;
                float k = density != null && i < density.Length ? density[i] : 0.7f;
                target = Mathf.Max(target, k * (1f - d / edge));
            }
            if (Time.time >= _nextBurst)
            {
                _nextBurst = Time.time + burstEvery * Random.Range(0.7f, 1.3f);
                if (target > 0.05f) Burst();
            }
            _burst = Mathf.MoveTowards(_burst, 0f, Time.deltaTime * 0.35f);
            float sway = 0.88f + Mathf.Sin(Time.time * 0.37f) * 0.08f + Mathf.Sin(Time.time * 1.1f) * 0.04f;
            float goal = Mathf.Clamp01(target * sway + _burst * target);
            _level = Mathf.MoveTowards(_level, goal, Time.deltaTime * 0.6f);
            if (hiss != null) hiss.volume = Mathf.Lerp(hiss.volume, 0.15f + _burst * 0.5f, Time.deltaTime * 2f);
        }

        // 가장 가까운 분출구에서 증기를 뿜는다.
        private void Burst()
        {
            _burst = 0.45f;
            if (vents == null || vents.Length == 0 || AudioHub.Instance == null) return;
            Transform nearest = null;
            float best = float.MaxValue;
            foreach (Transform v in vents)
            {
                if (v == null) continue;
                float d = ((Vector2)v.position - (Vector2)player.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    nearest = v;
                }
            }
            if (nearest != null) AudioHub.Instance.PlayAt(ProcAudio.ValveSqueal, nearest.position, 0.45f, 0.55f, 14f);
        }

        private static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private void Draw(RaycastRenderResources resources, RaycastView2D v)
        {
            if (_level < 0.01f || VentCrawler.Inside) return;
            Color32[] pixels = resources.Pixels;
            float[] depths = resources.Depths;
            int width = v.Width, height = resources.Height;
            if (pixels == null || depths == null || width * height > pixels.Length) return;

            if (!Mathf.Approximately(_builtThickness, thickness))
            {
                _builtThickness = thickness;
                for (int i = 0; i < Lut; i++) _fog[i] = 1f - Mathf.Exp(-(i + 0.5f) * (LutRange / Lut) / thickness);
            }
            if (_col.Length != width) _col = new float[width];
            if (_row.Length != height) _row = new float[height];
            float t = Time.time;
            // 옆으로 흐르는 결과 위로 오르는 결. 열·줄로 나눠 미리 재 둔다.
            for (int x = 0; x < width; x++)
                _col[x] = 0.82f + 0.18f * Mathf.Sin(x * 0.043f + t * 0.55f + Mathf.Sin(x * 0.011f - t * 0.2f) * 2.2f);
            for (int y = 0; y < height; y++)
                _row[y] = 0.85f + 0.15f * Mathf.Sin(y * 0.09f - t * 0.9f);

            float level = _level;
            int cr = color.r, cg = color.g, cb = color.b;
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                float ry = _row[y] * level;
                for (int x = 0; x < width; x++)
                {
                    int i = row + x;
                    float d = depths[i];
                    int bucket = d >= LutRange ? Lut - 1 : (int)(d * (Lut / LutRange));
                    if (bucket < 0) bucket = 0;
                    float f = _fog[bucket] * ry * _col[x];
                    if (f <= 0.004f) continue;
                    if (f > 1f) f = 1f;
                    Color32 c = pixels[i];
                    c.r = (byte)(c.r + (cr - c.r) * f);
                    c.g = (byte)(c.g + (cg - c.g) * f);
                    c.b = (byte)(c.b + (cb - c.b) * f);
                    pixels[i] = c;
                }
            }
        }
    }
}
