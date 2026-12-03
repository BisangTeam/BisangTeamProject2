using System.Collections;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Hyunwoo.ClaudeGame
{
    // 벽에 거는 액자. 인스펙터의 '그림' 칸에 사진을 넣으면 테두리와 속지를 둘러 한 장으로 합쳐 벽에 건다.
    // 사진은 Read/Write를 켜지 않아도 된다. 플레이를 시작할 때 한 번 읽어 와 합친다.
    // 사진 비율은 그대로 지킨다. '그림 비율에 맞춤'을 끄면 정해 둔 너비 안에 사진을 다 넣고 남는 곳을 속지로 채운다.
    //
    // '다가가면 떨어짐'을 켠 액자는 플레이어가 액자 앞쪽에서 가림 없이 가까이 오면 한 번 떨어진다.
    // 아랫단이 잠깐 흔들리고, 못이 빠져 벽을 타고 내려온 뒤, 아랫단이 복도 쪽으로 미끄러지며 그림이 위를 보게 눕는다.
    // 걸려 있을 때는 벽 장식(RaycastWallDecoration2D)으로, 떨어지는 동안과 누운 뒤에는 얇은 상자(RaycastBox2D)로 그린다.
    [RequireComponent(typeof(RaycastWallDecoration2D))]
    public sealed class PictureFrame : MonoBehaviour
    {
        public enum FrameStyle
        {
            [InspectorName("짙은 나무")] DarkWood,
            [InspectorName("밝은 나무")] LightWood,
            [InspectorName("금색")] Gold,
            [InspectorName("검은 테")] Black,
            [InspectorName("흰 테")] White
        }

        private enum State { Hanging, Falling, Lying }

        [Header("그림")]
        [Tooltip("액자에 넣을 사진이나 그림. 원본 비율을 지켜 속지 안에 다 들어가게 맞춘다")]
        [SerializeField] private Texture2D picture;
        [SerializeField] private FrameStyle frameStyle = FrameStyle.DarkWood;
        [Tooltip("사진 둘레의 속지 색")]
        [SerializeField] private Color matColor = new(0.85f, 0.82f, 0.74f);
        [Tooltip("0이면 깨끗하고, 클수록 사진이 누렇게 바래고 가장자리가 어두워진다")]
        [SerializeField, Range(0f, 1f)] private float age = 0.3f;
        [Tooltip("유리를 끼운 액자. 비스듬한 반사 줄이 생기고, 떨어지면 금이 간다")]
        [SerializeField] private bool glass = true;

        [Header("크기 (벽 높이 1 = 2.1m)")]
        [Tooltip("액자 전체 높이")]
        [SerializeField, Min(0.05f)] private float height = 0.32f;
        [Tooltip("켜면 너비를 사진 비율에 맞춘다. 끄면 아래 '너비'를 쓰고, 남는 곳은 속지로 채운다")]
        [SerializeField] private bool fitToPicture = true;
        [SerializeField, Min(0.05f)] private float width = 0.4f;
        [Tooltip("바닥에서 액자 아랫단까지")]
        [SerializeField, Min(0f)] private float elevation = 0.48f;
        [Tooltip("테두리 두께")]
        [SerializeField, Range(0f, 0.1f)] private float frameThickness = 0.022f;
        [Tooltip("속지 두께. 0이면 사진이 테두리에 바로 붙는다")]
        [SerializeField, Range(0f, 0.15f)] private float matThickness = 0.028f;

        [Header("다가가면 떨어짐")]
        [SerializeField] private bool dropOnApproach;
        [Tooltip("액자 앞쪽에서 이 거리 안으로 들어오면 떨어진다. 벽 뒤나 닫힌 문 너머에서는 떨어지지 않는다")]
        [SerializeField, Min(0.2f)] private float triggerDistance = 1.5f;
        [Tooltip("떨어지기 전에 흔들리는 시간(초)")]
        [SerializeField, Min(0f)] private float shakeSeconds = 0.7f;
        [Tooltip("벽을 타고 내려온 뒤 바닥에 눕기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float tipSeconds = 0.32f;
        [Tooltip("바닥에 눕는 순간 나는 소리. 비우면 합성한 소리(나무 부딪힘과 유리 깨짐)를 쓴다")]
        [SerializeField] private AudioClip landSound;
        [SerializeField, Range(0f, 1.5f)] private float landVolume = 0.8f;
        [Tooltip("떨어진 소리를 07이 듣는 반경 (유닛)")]
        [SerializeField, Min(0f)] private float landNoise = 4f;
        [Tooltip("시선을 가리는 벽 층")]
        [SerializeField] private LayerMask wallMask = 1 << 3;

        private const float PixelsPerUnit = 330f;
        private const int MaxPixels = 168;
        private const float Thickness = 0.012f; // 액자 두께 (유닛, 약 2.5cm)
        private const float WallGap = 0.012f; // 벽 장식이 벽에서 떨어져 있는 거리

        private RaycastWallDecoration2D _decor;
        private RaycastBox2D _body;
        private Texture2D _face, _lying, _edge;
        private Vector2 _size;
        private Vector2 _wallPoint;
        private Rigidbody2D _player;
        private State _state;
        private bool _dirty;
        private float _nextCheck;

        public Texture2D Picture => picture;
        public bool Fallen => _state != State.Hanging;
        public Vector2 Size => FrameSize(picture);

        // 다른 스크립트(빌더 포함)가 그림만 바꿀 때
        public void SetPicture(Texture2D newPicture)
        {
            picture = newPicture;
            if (Application.isPlaying) _dirty = true;
            else ShowInEditor();
        }

        private void Awake()
        {
            _decor = GetComponent<RaycastWallDecoration2D>();
        }

        private void Start()
        {
            FindWall();
            Compose();
            PlayerInteractor player = FindAnyObjectByType<PlayerInteractor>();
            if (player != null) _player = player.Body != null ? player.Body : player.GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            if (_state != State.Hanging) return;
            if (_dirty)
            {
                _dirty = false;
                Compose();
            }
            if (!dropOnApproach || _player == null || Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.08f;
            if (PlayerInFront()) StartCoroutine(Fall());
        }

        private void OnValidate()
        {
            if (Application.isPlaying) _dirty = true;
            else ShowInEditor();
        }

        #region 크기와 그림 합치기

        private Vector2 FrameSize(Texture pic)
        {
            if (!fitToPicture || pic == null || pic.height <= 0) return new Vector2(width, height);
            float border = frameThickness + matThickness;
            float innerH = Mathf.Max(0.02f, height - 2f * border);
            return new Vector2(innerH * pic.width / pic.height + 2f * border, height);
        }

        // 에디터에서는 원본 사진을 벽 장식에 그대로 건다 (씬 창 미리보기용). 합친 그림은 플레이할 때 만든다.
        private void ShowInEditor()
        {
            if (_decor == null) _decor = GetComponent<RaycastWallDecoration2D>();
            if (_decor == null) return;
            Vector2 size = FrameSize(picture);
            _decor.Configure(picture != null ? picture : _decor.Image, size.x, size.y, elevation);
        }

        private void Compose()
        {
            if (_decor == null) _decor = GetComponent<RaycastWallDecoration2D>();
            Release();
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

        private Color32 FrameColor() => frameStyle switch
        {
            FrameStyle.DarkWood => new Color32(78, 52, 34, 255),
            FrameStyle.LightWood => new Color32(150, 112, 72, 255),
            FrameStyle.Gold => new Color32(168, 136, 64, 255),
            FrameStyle.Black => new Color32(36, 34, 34, 255),
            _ => new Color32(208, 204, 194, 255)
        };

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
                Destroy(copy);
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
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(px);
            tex.Apply(false, false); // 렌더러가 픽셀을 읽어 가야 하므로 읽기 가능으로 둔다
            return tex;
        }

        private static Color32 Shade(Color32 c, float k) =>
            new((byte)Mathf.Clamp(c.r * k, 0f, 255f), (byte)Mathf.Clamp(c.g * k, 0f, 255f), (byte)Mathf.Clamp(c.b * k, 0f, 255f), 255);

        private static void Mul(Color32[] px, int w, int x, int y, float k) => px[y * w + x] = Shade(px[y * w + x], k);

        private void Release()
        {
            if (_face != null) Destroy(_face);
            if (_lying != null) Destroy(_lying);
            if (_edge != null) Destroy(_edge);
        }

        private void OnDestroy()
        {
            if (Application.isPlaying) Release();
        }

        #endregion

        #region 떨어지기

        private void FindWall()
        {
            Vector2 normal = transform.up;
            _wallPoint = (Vector2)transform.position - normal * WallGap;
            RaycastHit2D hit = Physics2D.Raycast((Vector2)transform.position + normal * 0.2f, -normal, 0.5f, wallMask);
            if (hit.collider != null) _wallPoint = hit.point;
        }

        private bool PlayerInFront()
        {
            Vector2 at = transform.position;
            Vector2 player = _player.position;
            Vector2 to = player - at;
            if (to.sqrMagnitude > triggerDistance * triggerDistance) return false;
            if (Vector2.Dot(to, transform.up) < 0.05f) return false;
            return !Physics2D.Linecast(player, at + (Vector2)transform.up * 0.04f, wallMask);
        }

        // 떨어뜨린다. 연출에서 직접 부를 수도 있다.
        public void Drop()
        {
            if (_state != State.Hanging || !Application.isPlaying) return;
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            _state = State.Falling;
            Vector2 normal = transform.up;
            Vector2 at = transform.position;

            // 1. 아랫단이 좌우로 흔들린다. 못에 걸린 테가 벽을 두어 번 두드린다.
            float t = 0f;
            int taps = 0;
            while (t < shakeSeconds)
            {
                float k = t / Mathf.Max(0.01f, shakeSeconds);
                _decor.SetSway(_size.x * (0.025f + 0.05f * k), 5.5f + 3f * k);
                if (taps < 3 && t >= taps * shakeSeconds / 3f)
                {
                    taps++;
                    Play(ProcAudio.Knock, at, 0.16f + 0.05f * taps, Random.Range(1.7f, 1.95f));
                }
                t += Time.deltaTime;
                yield return null;
            }
            _decor.SetSway(0f, 0f);

            // 2. 못이 빠진다. 벽을 타고 그대로 내려온다.
            _decor.enabled = false;
            _body = MakeBody();
            const float gravity = 9.8f / 2.1f; // 유닛/초²
            Play(ProcAudio.Creak, at, 0.25f, 2.1f);
            for (float fall = 0f; 0.5f * gravity * fall * fall < elevation; fall += Time.deltaTime)
            {
                SetBody(0f, elevation - 0.5f * gravity * fall * fall);
                yield return null;
            }
            SetBody(0f, 0f);
            Play(ProcAudio.Knock, at, 0.5f, 1.35f);

            // 3. 윗단은 벽을 따라 내려오고 아랫단은 복도 쪽으로 빠지며 눕는다.
            t = 0f;
            while (t < tipSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / tipSeconds);
                SetBody(k * k * 90f, 0f);
                yield return null;
            }
            SetBody(90f, 0f);
            _state = State.Lying;

            Vector2 rest = _wallPoint + normal * (0.003f + _size.y * 0.5f);
            if (landSound != null) Play(landSound, rest, landVolume, Random.Range(0.95f, 1.05f));
            else
            {
                Play(ProcAudio.Slam, rest, 0.55f * landVolume, 1.4f);
                if (glass) Play(ProcAudio.LightPop, rest, 0.6f * landVolume, Random.Range(1.1f, 1.25f));
            }
            NoiseBus.Emit(rest, landNoise);
        }

        private RaycastBox2D MakeBody()
        {
            var go = new GameObject("Frame (떨어짐)");
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.identity;
            return go.AddComponent<RaycastBox2D>();
        }

        // angle: 0이면 벽에 붙어 선 모양, 90이면 그림이 위를 보고 누운 모양. 그 사이는 기울어진 판을 감싸는 상자로 그린다.
        private void SetBody(float angle, float bottom)
        {
            Vector2 normal = transform.up;
            float rad = angle * Mathf.Deg2Rad;
            float depth = Mathf.Max(Thickness, _size.y * Mathf.Sin(rad));
            float tall = Mathf.Max(Thickness, _size.y * Mathf.Cos(rad));
            bool lying = angle >= 89.9f;
            _body.transform.position = _wallPoint + normal * (0.003f + depth * 0.5f);
            _body.Configure(new Vector2(_size.x, depth), bottom, tall, FrameColor(),
                lying ? _edge : _face, _edge, _edge, angle > 0f ? _lying : _edge, true);
        }

        private static void Play(AudioClip clip, Vector2 at, float volume, float pitch)
        {
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(clip, at, volume, pitch, 14f);
        }

        #endregion

#if UNITY_EDITOR
        // 씬에서 손으로 걸 때: 등 뒤의 벽을 찾아 붙이고, 벽과 나란히 돌린다.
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
#endif
    }
}
