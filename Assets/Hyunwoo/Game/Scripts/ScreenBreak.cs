using System.Collections;
using Jun.Display;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 화면 전체(왼쪽 CRT 화면과 오른쪽 장기 판)를 뚫고 나오는 공포 연출. 공포 연출 씬(RealHyunzun_Main_Horror)에만 있다.
    // 저해상도 카메라(Main Camera)가 그리는 캔버스라 게임 화면과 같이 480×270으로 줄고 디더링된다.
    // 그림은 JUN의 Monster3 얼굴·손·몸통을 줄여 구운 것(Intro/Textures/scare_*)이고, 피와 가장자리 어둠은 사진 결로 칠한 판이다.
    // 모두 정적 함수로 부른다. 씬에 이 컴포넌트가 없으면 아무 일도 없다.
    //  · Burst: 화면을 얼려 유리처럼 금 가게 하고, 조각이 쏟아지는 틈으로 얼굴이 입을 벌리며 튀어나온다. 끝나면 금 간 자국이 남는다.
    //  · Creep / Withdraw: 긴 손가락이 화면 가장자리를 넘어 기어 들어온다 (빠르게 부르면 움켜쥔다).
    //  · Drag: 위에서 손이 화면을 짚고 끌어내려 피 묻은 손가락 자국을 남긴다. 자국은 흘러내리다 마른다.
    //  · Subliminal / Haunt: 한두 프레임만 얼굴이 비친다.
    //  · Shudder: 화면이 잠깐 멈추고 가로로 찢어진다.
    //  · Heart / Calm: 심장 소리에 맞춰 화면 가장자리가 검붉게 조여 온다.
    //  · Lurk: 어둠 속에 얼굴이 디더링 점으로 조금씩 떠오른다.  · Standing: 불이 번쩍하는 순간 바로 앞에 서 있는 몸.
    [DefaultExecutionOrder(70)]
    public sealed class ScreenBreak : MonoBehaviour
    {
        public enum Edge
        {
            Left,
            Right,
            Top,
            Bottom
        }

        [Header("그림 (JUN의 Monster3를 줄여 구운 것)")]
        [Tooltip("입을 벌리며 다가오는 얼굴 9장")]
        [SerializeField] private Texture2D[] face;
        [Tooltip("Reach, Curl, Unfold, Spread, Sweep. 손목이 왼쪽, 손끝이 오른쪽")]
        [SerializeField] private Texture2D[] hands;
        [SerializeField] private Texture2D torso;
        [Tooltip("사진 결로 칠한 피 (읽기 가능해야 한다)")]
        [SerializeField] private Texture2D blood;
        [Tooltip("가장자리 어둠 (가운데가 투명)")]
        [SerializeField] private Texture2D vignette;

        [Header("소리")]
        [SerializeField] private AudioClip scream;
        [SerializeField] private AudioClip roar;
        [SerializeField] private AudioClip appear;
        [SerializeField] private AudioClip heartbeat;
        [SerializeField] private AudioClip breath;
        [SerializeField] private AudioClip growl;

        [Header("세기")]
        [SerializeField, Range(0f, 1f)] private float screamVolume = 1f;
        [SerializeField, Range(0.05f, 0.6f)] private float lurkPeak = 0.3f;
        [SerializeField] private int sortingOrder = 120;

        // 버스트가 화면을 가리는 시간 (얼림 1프레임 + 금 + 얼굴 + 암전)
        public const float BurstTakeover = 0.02f + CrackHold + Lunge + LungeHold + CutBlack;
        private const float CrackHold = 0.15f, Lunge = 0.4f, LungeHold = 0.2f, CutBlack = 0.14f;
        private const float HandLength = 0.82f;
        private const int SmearW = 240, SmearH = 135;

        // Spread 손의 손끝 (그림 안 비율, 왼쪽 아래가 0)
        private static readonly Vector2[] SpreadTips = { new(0.63f, 0.96f), new(0.89f, 0.65f), new(0.9f, 0.1f) };

        // 손 그림마다 가장 먼 손끝이 그림 가로의 어디쯤인지 (Reach, Curl, Unfold, Spread, Sweep)
        private static readonly float[] TipReach = { 0.8f, 0.83f, 0.98f, 0.92f, 1f };

        private static ScreenBreak _instance;

        private Canvas _canvas;
        private int _layer;
        private Camera _cam;
        private LeftViewSignal _view;
        private RawImage _void, _face, _ghost, _flashFace, _torso, _smear, _vignette, _flash;
        private ShardGraphic _shards;
        private CrackLines _cracks;
        private readonly Hand[] _hands = new Hand[3];
        private AudioSource _voice, _beat, _breath;

        private RenderTexture _grab;
        private bool _wantGrab, _grabbed, _bursting, _shuddering;
        private Vector2[,] _glass;
        private int _crackSeed;
        private float[] _dryNoise;
        private Coroutine _scarFade, _haunt, _calm;

        private float _bpm, _bpmTarget, _bpmRate = 1f, _heart, _heartTarget, _heartRate = 1f, _nextBeat, _pulse, _dub, _afterglow;
        private bool _lurkOn;
        private float _lurk, _lurkTime;

        private Texture2D _smearTex;
        private Color32[] _smearPx, _bloodPx;
        private bool _smearDirty;
        private float _smearAlpha, _smearHoldUntil;

        private sealed class Hand
        {
            public RawImage Image;
            public Edge Edge;
            public float Along, Reach, Target, Speed, NextTwitch, NextTremble;
            public int Pose, Alt;
            public bool Manual;
            public Vector2 Tremble;
        }

        #region 부르는 곳

        public static bool Active => _instance != null && _instance.isActiveAndEnabled;

        // 화면을 깨고 얼굴이 튀어나온다. viewport는 화면 전체 기준 0~1. 화면을 가리는 시간(초)을 돌려준다.
        public static float Burst(Vector2 viewport, bool drag = false)
        {
            if (!Active || _instance._bursting) return 0f;
            _instance.StartCoroutine(_instance.BurstRoutine(viewport, drag));
            return BurstTakeover;
        }

        // 손가락이 가장자리를 넘어 들어온다. along은 그 변을 따라 0~1, reach는 화면 높이에 대한 비율.
        public static void Creep(Edge edge, float along, float reach, float seconds, int pose = 0)
        {
            if (Active) _instance.CreepIn(edge, along, reach, seconds, pose);
        }

        public static void Withdraw(float seconds = 0.12f)
        {
            if (!Active) return;
            foreach (Hand h in _instance._hands)
            {
                if (h == null || h.Manual || !h.Image.enabled) continue;
                h.Target = 0f;
                h.Speed = Mathf.Max(h.Speed, h.Reach / Mathf.Max(0.02f, seconds));
            }
        }

        // 위에서 손이 화면을 짚고 끌어내린다. along은 화면 가로 0~1.
        public static void Drag(float along)
        {
            if (!Active) return;
            Hand h = _instance.FreeHand();
            if (h != null) _instance.StartCoroutine(_instance.DragRoutine(h, Mathf.Clamp(along, 0.12f, 0.88f)));
        }

        public static void Subliminal(int frames = 2, float alpha = 0.8f)
        {
            if (Active && !_instance._bursting) _instance.StartCoroutine(_instance.FlashFace(frames, alpha));
        }

        public static void Haunt(float seconds, float minGap = 0.26f, float maxGap = 0.7f)
        {
            if (!Active) return;
            if (_instance._haunt != null) _instance.StopCoroutine(_instance._haunt);
            _instance._haunt = _instance.StartCoroutine(_instance.HauntRoutine(seconds, minGap, maxGap));
        }

        public static void Shudder(float seconds)
        {
            if (Active && !_instance._bursting && !_instance._shuddering) _instance.StartCoroutine(_instance.ShudderRoutine(seconds));
        }

        // 심장 박동. strength 0이면 멎는다. ramp초에 걸쳐 빠르기와 세기가 바뀐다.
        public static void Heart(float bpm, float strength, float ramp = 1f)
        {
            if (!Active) return;
            ScreenBreak s = _instance;
            if (s._calm != null)
            {
                s.StopCoroutine(s._calm);
                s._calm = null;
            }
            s.SetHeart(bpm, strength, ramp);
        }

        // after초 뒤 fade초에 걸쳐 심장 소리가 가라앉는다.
        public static void Calm(float after, float fade)
        {
            if (!Active) return;
            ScreenBreak s = _instance;
            if (s._calm != null) s.StopCoroutine(s._calm);
            s._calm = s.StartCoroutine(s.CalmRoutine(after, fade));
        }

        public static void Lurk(bool on)
        {
            if (!Active) return;
            if (on && !_instance._lurkOn)
            {
                _instance._lurkTime = 0f;
                if (_instance.appear != null) _instance._voice.PlayOneShot(_instance.appear, 0.35f);
            }
            _instance._lurkOn = on;
        }

        public static void Standing(float seconds)
        {
            if (Active) _instance.StartCoroutine(_instance.StandingRoutine(seconds));
        }

        // 왼쪽 화면(JUN의 LeftViewSignal) 가운데가 전체 화면에서 어디인지 (0~1).
        public static Vector2 ViewCenter
        {
            get
            {
                var fallback = new Vector2(0.36f, 0.5f);
                if (!Active) return fallback;
                ScreenBreak s = _instance;
                if (s._view == null) s._view = FindFirstObjectByType<LeftViewSignal>();
                if (s._view == null) return fallback;
                var rect = (RectTransform)s._view.transform;
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Canvas root = rect.GetComponentInParent<Canvas>();
                if (root != null) root = root.rootCanvas;
                Camera cam = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                float w = cam != null ? cam.pixelWidth : Screen.width, h = cam != null ? cam.pixelHeight : Screen.height;
                if (w < 1f || h < 1f) return fallback;
                return new Vector2((a.x + b.x) * 0.5f / w, (a.y + b.y) * 0.5f / h);
            }
        }

        public void Configure(Texture2D[] faceFrames, Texture2D[] handPoses, Texture2D body, Texture2D bloodGrain, Texture2D edgeDark,
            AudioClip jumpScare, AudioClip roarClip, AudioClip appearClip, AudioClip beatClip, AudioClip breathClip, AudioClip growlClip)
        {
            face = faceFrames;
            hands = handPoses;
            torso = body;
            blood = bloodGrain;
            vignette = edgeDark;
            scream = jumpScare;
            roar = roarClip;
            appear = appearClip;
            heartbeat = beatClip;
            breath = breathClip;
            growl = growlClip;
        }

        #endregion

        #region 만들기

        private void Awake()
        {
            _instance = this;
            _cam = FindCamera();
            var root = new GameObject("Screen Break Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            // 저해상도 카메라는 UI 층만 그린다. 그 카메라가 그리는 층에 둔다.
            _layer = LayerMask.NameToLayer("UI");
            if (_cam != null && (_cam.cullingMask & (1 << Mathf.Max(0, _layer))) == 0)
                for (int i = 0; i < 32; i++)
                    if ((_cam.cullingMask & (1 << i)) != 0)
                    {
                        _layer = i;
                        break;
                    }
            if (_layer < 0) _layer = 0;
            root.layer = _layer;
            _canvas = root.GetComponent<Canvas>();
            if (_cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = _cam;
                _canvas.planeDistance = 30f;
            }
            else _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 아래에서 위로: 암흑, 얼굴, 얼린 화면 조각, 금, 어둠 속 얼굴, 서 있는 몸, 피, 손, 순간 얼굴, 가장자리 어둠, 섬광
            _void = Layer<RawImage>("Void");
            _void.color = Color.black;
            _face = Layer<RawImage>("Face");
            _shards = Layer<ShardGraphic>("Frozen Shards");
            _cracks = Layer<CrackLines>("Cracks");
            _ghost = Layer<RawImage>("Lurking Face");
            _torso = Layer<RawImage>("Standing Body");
            _smear = Layer<RawImage>("Blood Smear");
            for (int i = 0; i < _hands.Length; i++) _hands[i] = new Hand { Image = Layer<RawImage>("Hand " + i) };
            _flashFace = Layer<RawImage>("Subliminal Face");
            _vignette = Layer<RawImage>("Heart Vignette");
            _vignette.texture = vignette;
            _flash = Layer<RawImage>("Flash");

            _smearTex = new Texture2D(SmearW, SmearH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Blood Smear (runtime)"
            };
            _smearPx = new Color32[SmearW * SmearH];
            _smearTex.SetPixels32(_smearPx);
            _smearTex.Apply();
            _smear.texture = _smearTex;
            _bloodPx = blood != null && blood.isReadable ? blood.GetPixels32() : null;
            // 세로로 길게 끌린 결: 가로로는 빨리, 세로로는 천천히 바뀌는 얼룩.
            _dryNoise = new float[SmearW * SmearH];
            for (int y = 0; y < SmearH; y++)
            for (int x = 0; x < SmearW; x++)
                _dryNoise[y * SmearW + x] = Mathf.Lerp(0.25f, 1.15f, Mathf.PerlinNoise(x * 0.55f + 13.1f, y * 0.09f + 7.7f))
                                             * Random.Range(0.8f, 1.1f);

            _voice = NewSource();
            _beat = NewSource();
            _breath = NewSource();
            _breath.loop = true;
        }

        private T Layer<T>(string layerName) where T : Graphic
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_canvas.transform, false);
            go.layer = _layer;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.GetComponent<T>();
            graphic.raycastTarget = false;
            graphic.enabled = false;
            return graphic;
        }

        private AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            // 쾅 뒤의 먹먹함(ScareFx.Muffle)에도 비명과 심장 소리는 머릿속에서 그대로 들린다.
            source.bypassListenerEffects = true;
            source.bypassReverbZones = true;
            source.priority = 0;
            return source;
        }

        private static Camera FindCamera()
        {
            var output = FindFirstObjectByType<LowResCameraOutput>();
            if (output != null && output.TryGetComponent(out Camera camera)) return camera;
            return Camera.main;
        }

        private void OnEnable() => RenderPipelineManager.endCameraRendering += OnEndCamera;

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            StopAllCoroutines();
            _bursting = _shuddering = _wantGrab = false;
            _haunt = _scarFade = _calm = null;
            _lurkOn = false;
            _lurk = _heart = _heartTarget = _afterglow = 0f;
            if (_breath != null) _breath.Stop();
            foreach (Graphic g in new Graphic[] { _void, _face, _shards, _cracks, _ghost, _torso, _smear, _flashFace, _vignette, _flash })
                if (g != null) g.enabled = false;
            foreach (Hand h in _hands)
                if (h != null)
                {
                    h.Image.enabled = false;
                    h.Manual = false;
                }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_grab != null)
            {
                _grab.Release();
                Destroy(_grab);
            }
            if (_smearTex != null) Destroy(_smearTex);
        }

        private Rect Area
        {
            get
            {
                Rect r = ((RectTransform)_canvas.transform).rect;
                return r.width > 1f ? r : new Rect(-960f, -540f, 1920f, 1080f);
            }
        }

        // 저해상도 화면 한 픽셀이 캔버스로 몇 단위인지
        private float Grid => Area.height / 270f;

        private Vector2 ToCanvas(Vector2 viewport)
        {
            Rect r = Area;
            return new Vector2(r.xMin + viewport.x * r.width, r.yMin + viewport.y * r.height);
        }

        private float FaceAspect => face != null && face.Length > 0 && face[0] != null ? (float)face[0].width / face[0].height : 1.5f;

        private Texture2D Pose(int index) => hands != null && hands.Length > 0 ? hands[Mathf.Clamp(index, 0, hands.Length - 1)] : null;

        private static void Place(RawImage image, Vector2 center, Vector2 size, float angle)
        {
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = center;
            rect.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        #endregion

        #region 화면 얼리기

        // 이번 프레임의 화면(왼쪽 화면 + 장기 판)을 그대로 떠 둔다. 저해상도 카메라가 다 그린 직후에 복사한다.
        private IEnumerator Capture()
        {
            _grabbed = false;
            if (_cam == null || _cam.targetTexture == null) yield break;
            _wantGrab = true;
            for (int i = 0; i < 3 && _wantGrab; i++) yield return null;
            _wantGrab = false;
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (!_wantGrab || camera != _cam) return;
            RenderTexture source = camera.targetTexture;
            if (source == null) return;
            if (_grab == null || _grab.width != source.width || _grab.height != source.height)
            {
                if (_grab != null)
                {
                    _grab.Release();
                    Destroy(_grab);
                }
                RenderTextureDescriptor descriptor = source.descriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                descriptor.useMipMap = false;
                descriptor.autoGenerateMips = false;
                _grab = new RenderTexture(descriptor) { name = "Screen Break Grab", filterMode = FilterMode.Point };
                _grab.Create();
            }
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, _grab);
            RenderTexture.active = previous;
            _wantGrab = false;
            _grabbed = true;
        }

        #endregion

        #region 버스트

        private IEnumerator BurstRoutine(Vector2 viewport, bool drag)
        {
            _bursting = true;
            _flashFace.enabled = false;
            if (_scarFade != null)
            {
                StopCoroutine(_scarFade);
                _scarFade = null;
            }
            yield return Capture();
            Rect r = Area;
            float grid = Grid;
            Vector2 at = ToCanvas(viewport);
            BuildGlass(at, r);
            _cracks.Clear();
            AddCracks(_glass.GetLength(1) - 1, grid);

            _void.color = Color.black;
            _void.enabled = true;
            _shards.Source = _grab;
            _shards.enabled = _grabbed;
            _shards.SetVerticesDirty();
            _cracks.enabled = true;
            _cracks.canvasRenderer.SetAlpha(1f);
            _cracks.SetVerticesDirty();
            if (scream != null) _voice.PlayOneShot(scream, screamVolume);
            _flash.color = new Color(1f, 0.97f, 0.93f, 0.85f);
            _flash.enabled = true;
            yield return null;
            _flash.enabled = false;

            // 1. 금 간 채로 떤다.
            for (float t = 0f; t < CrackHold; t += Time.unscaledDeltaTime)
            {
                Vector2 shake = Random.insideUnitCircle * Mathf.Lerp(7f, 2f, t / CrackHold) * grid;
                _shards.rectTransform.anchoredPosition = shake;
                _cracks.rectTransform.anchoredPosition = shake;
                yield return null;
            }

            // 2. 조각이 쏟아지고, 그 틈의 어둠에서 얼굴이 입을 벌리며 튀어나온다.
            _cracks.enabled = false;
            _cracks.rectTransform.anchoredPosition = Vector2.zero;
            bool hasFace = face != null && face.Length > 0 && face[0] != null;
            _face.enabled = hasFace;
            _face.color = Color.white;
            _face.uvRect = new Rect(0f, 0f, 1f, 1f);
            if (roar != null) _voice.PlayOneShot(roar, 0.55f);
            bool red = false;
            for (float t = 0f; t < Lunge + LungeHold; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime;
                foreach (ShardGraphic.Shard s in _shards.Pieces)
                {
                    s.Velocity.y -= 2600f * dt;
                    s.Offset += s.Velocity * dt;
                    s.Spin += s.SpinRate * dt;
                    s.Scale += s.Grow * dt;
                    // 앞으로 날아오는 조각은 빛을 덜 받는다.
                    byte k = (byte)Mathf.Max(40, s.Tint.r - Mathf.RoundToInt(220f * dt));
                    s.Tint = new Color32(k, k, (byte)Mathf.Min(255, k + 6), 255);
                }
                _shards.rectTransform.anchoredPosition = Random.insideUnitCircle * 3f * grid;
                _shards.SetVerticesDirty();
                if (hasFace)
                {
                    float k = Mathf.Clamp01(t / Lunge);
                    int frame = Mathf.Min(face.Length - 1, Mathf.FloorToInt(k * face.Length));
                    _face.texture = face[frame];
                    float width = r.width * 1.08f * Mathf.Lerp(0.92f, 1.24f, k * k);
                    Vector2 pos = Vector2.Lerp(at * 0.55f, Vector2.zero, Mathf.SmoothStep(0f, 1f, k));
                    pos += Random.insideUnitCircle * (k < 1f ? 4f : 12f) * grid;
                    Place(_face, pos, new Vector2(width, width / FaceAspect), Random.Range(-1.5f, 1.5f) * k);
                    if (k >= 1f && !red)
                    {
                        red = true;
                        StartCoroutine(Flash(new Color(0.5f, 0.02f, 0.03f, 0.5f), 2));
                        ScareFx.Jolt(1f, 0.6f);
                    }
                }
                yield return null;
            }

            // 3. 뚝 끊긴다.
            _shards.enabled = false;
            _face.enabled = false;
            _shards.rectTransform.anchoredPosition = Vector2.zero;
            yield return new WaitForSecondsRealtime(CutBlack);
            _void.enabled = false;

            // 4. 돌아온 화면에 금 간 자국이 남는다.
            _cracks.Clear();
            AddCracks(4, grid);
            _cracks.enabled = true;
            _cracks.canvasRenderer.SetAlpha(0.85f);
            if (_scarFade != null) StopCoroutine(_scarFade);
            _scarFade = StartCoroutine(FadeScar(2.6f, 5.5f));
            _afterglow = 0.95f;
            _bursting = false;
            if (drag) Drag(viewport.x + Random.Range(-0.08f, 0.08f));
        }

        // 맞은 자리에서 방사로 뻗은 금과 몇 겹의 둘레 금으로 화면을 조각낸다.
        private void BuildGlass(Vector2 at, Rect r)
        {
            _shards.Pieces.Clear();
            float h = r.height;
            int rays = Random.Range(12, 16);
            float[] rings = { 0f, 0.045f, 0.12f, 0.25f, 0.46f, 0.8f, 4f };
            _glass = new Vector2[rays, rings.Length];
            _crackSeed = Random.Range(1, int.MaxValue);
            float baseAngle = Random.value * Mathf.PI * 2f;
            var angles = new float[rays];
            for (int i = 0; i < rays; i++) angles[i] = baseAngle + (i + Random.Range(-0.32f, 0.32f)) * Mathf.PI * 2f / rays;
            for (int i = 0; i < rays; i++)
            for (int j = 0; j < rings.Length; j++)
            {
                bool fixedRing = j == 0 || j == rings.Length - 1;
                float radius = rings[j] * h * (fixedRing ? 1f : Random.Range(0.78f, 1.25f));
                // 금은 곧게 뻗지 않고 조금씩 꺾인다.
                float a = angles[i] + (j == 0 ? 0f : Random.Range(-0.07f, 0.07f));
                _glass[i, j] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            for (int i = 0; i < rays; i++)
            {
                int n = (i + 1) % rays;
                for (int j = 0; j < rings.Length - 1; j++)
                {
                    Vector2[] corners = j == 0
                        ? new[] { _glass[i, 0], _glass[i, 1], _glass[n, 1] }
                        : new[] { _glass[i, j], _glass[i, j + 1], _glass[n, j + 1], _glass[n, j] };
                    var shard = new ShardGraphic.Shard(corners, r);
                    Vector2 away = shard.Center - at;
                    float dist = away.magnitude;
                    away = dist > 0.01f ? away / dist : Random.insideUnitCircle.normalized;
                    float close = Mathf.Clamp01(1f - dist / (0.6f * h));
                    // 금 사이가 한두 픽셀 벌어져 그 틈으로 어둠이 보인다.
                    shard.Offset = away * Random.Range(0.6f, 2.2f) * Grid;
                    shard.Velocity = away * Random.Range(300f, 1100f) * (0.4f + close) + Vector2.up * Random.Range(0f, 260f);
                    shard.SpinRate = Random.Range(-2.4f, 2.4f) * (0.3f + close);
                    shard.Grow = close * Random.Range(0.4f, 1.6f);
                    // 유리 면마다 빛을 받는 각도가 달라 밝기가 조금씩 다르다.
                    byte light = (byte)Random.Range(178, 256);
                    shard.Tint = new Color32(light, light, (byte)Mathf.Min(255, light + 8), 255);
                    _shards.Pieces.Add(shard);
                }
            }
        }

        // 금: 빛 받은 날 한 줄과 오른쪽 아래로 한 픽셀 내려앉은 그늘 한 줄.
        private void AddCracks(int maxRing, float grid)
        {
            if (_glass == null) return;
            int rays = _glass.GetLength(0), rings = Mathf.Min(maxRing, _glass.GetLength(1) - 1);
            // 유리와 남는 자국이 같은 금이 되게, 한 번 깨질 때마다 정한 씨앗으로 그린다.
            var rng = new System.Random(_crackSeed);
            float R() => (float)rng.NextDouble();
            float h = Area.height;
            Vector2 drop = new Vector2(grid, -grid);
            // 금 한 줄: 곧게 긋지 않고 몇 마디로 꺾고, 마디마다 빛 받는 정도가 다르다. 바깥으로 갈수록 가늘고 흐리다.
            void Crack(Vector2 a, Vector2 b, float px, float light)
            {
                int parts = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a, b) / (h * 0.04f)), 1, 6);
                Vector2 side = Vector2.Perpendicular((b - a).normalized);
                Vector2 from = a;
                for (int k = 1; k <= parts; k++)
                {
                    Vector2 to = k == parts ? b : Vector2.Lerp(a, b, (float)k / parts) + side * ((R() - 0.5f) * h * 0.012f);
                    float shine = light * Mathf.Lerp(0.45f, 1f, R());
                    var glint = new Color32(196, 204, 202, (byte)(255f * Mathf.Clamp01(shine)));
                    var shade = new Color32(5, 5, 6, (byte)(170f * Mathf.Clamp01(light + 0.2f)));
                    _cracks.Add(from + drop, to + drop, px * grid, shade);
                    if (R() > 0.12f) _cracks.Add(from, to, px * grid, glint);
                    from = to;
                }
            }
            for (int i = 0; i < rays; i++)
            {
                int n = (i + 1) % rays;
                // 방사로 뻗은 금: 몇 줄은 중간에서 멎는다.
                int reach = R() < 0.3f ? Mathf.Max(2, rings - 1 - rng.Next(0, 2)) : rings;
                for (int j = 0; j < reach; j++)
                {
                    float fade = 1f - (float)j / Mathf.Max(1, rings);
                    Crack(_glass[i, j], _glass[i, j + 1], Mathf.Lerp(1.05f, 1.8f, fade), Mathf.Lerp(0.45f, 0.95f, fade));
                    // 가지
                    if (j > 0 && R() < 0.35f)
                    {
                        Vector2 a = Vector2.Lerp(_glass[i, j], _glass[i, j + 1], 0.3f + 0.4f * R());
                        Vector2 dir = (_glass[i, j + 1] - _glass[i, j]);
                        float turn = (R() < 0.5f ? -1f : 1f) * Mathf.Lerp(25f, 60f, R());
                        Vector2 b = a + (Vector2)(Quaternion.Euler(0f, 0f, turn) * dir) * Mathf.Lerp(0.2f, 0.45f, R());
                        Crack(a, b, 1.05f, 0.5f * fade + 0.2f);
                    }
                }
                // 둘레 금은 맞은 자리 가까이에서만 거의 다 이어지고, 바깥은 군데군데만 있다.
                for (int j = 1; j < rings; j++)
                    if (R() < (j == 1 ? 0.85f : j == 2 ? 0.55f : 0.3f))
                        Crack(_glass[i, j], _glass[n, j], 1.05f, j == 1 ? 0.8f : 0.5f);
            }
            // 맞은 자리의 잔금
            Vector2 at = _glass[0, 0];
            float spall = h * 0.045f;
            for (int i = 0; i < 22; i++)
            {
                Vector2 a = at + new Vector2(R() - 0.5f, R() - 0.5f) * 2f * spall;
                Vector2 b = a + new Vector2(R() - 0.5f, R() - 0.5f) * 1.4f * spall;
                Crack(a, b, 1.05f, 0.75f);
            }
            _cracks.SetVerticesDirty();
        }

        private IEnumerator FadeScar(float hold, float fade)
        {
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                // 금 사이로 가끔 빛이 번쩍인다.
                _cracks.canvasRenderer.SetAlpha(Random.value < 0.05f ? 1f : 0.85f);
                yield return null;
            }
            for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
            {
                _cracks.canvasRenderer.SetAlpha(0.85f * (1f - t / fade));
                yield return null;
            }
            _cracks.enabled = false;
            _scarFade = null;
        }

        private IEnumerator Flash(Color color, int frames)
        {
            _flash.color = color;
            _flash.enabled = true;
            for (int i = 0; i < frames; i++) yield return null;
            _flash.enabled = false;
        }

        #endregion

        #region 찢김, 순간 얼굴, 서 있는 몸

        private IEnumerator ShudderRoutine(float seconds)
        {
            _shuddering = true;
            yield return Capture();
            if (!_grabbed || _bursting)
            {
                _shuddering = false;
                yield break;
            }
            Rect r = Area;
            _shards.Pieces.Clear();
            for (float y = r.yMin; y < r.yMax;)
            {
                float y1 = Mathf.Min(r.yMax, y + r.height * Random.Range(0.03f, 0.15f));
                _shards.Pieces.Add(new ShardGraphic.Shard(new[]
                {
                    new Vector2(r.xMin, y), new Vector2(r.xMin, y1), new Vector2(r.xMax, y1), new Vector2(r.xMax, y)
                }, r));
                y = y1;
            }
            _shards.Source = _grab;
            _void.color = Color.black;
            _void.enabled = true;
            _shards.enabled = true;
            for (float t = 0f; t < seconds && !_bursting; t += Time.unscaledDeltaTime)
            {
                float roll = Random.Range(-2f, 2f) * Grid;
                foreach (ShardGraphic.Shard s in _shards.Pieces)
                {
                    s.Offset = new Vector2(Random.value < 0.45f ? Random.Range(-0.06f, 0.06f) * r.width : 0f, roll);
                    byte k = (byte)(Random.value < 0.2f ? Random.Range(90, 160) : 255);
                    s.Tint = new Color32(k, k, k, 255);
                }
                _shards.SetVerticesDirty();
                yield return null;
            }
            if (!_bursting)
            {
                _shards.enabled = false;
                _void.enabled = false;
            }
            _shuddering = false;
        }

        private IEnumerator FlashFace(int frames, float alpha)
        {
            if (face == null || face.Length == 0) yield break;
            Rect r = Area;
            _flashFace.texture = face[Random.Range(Mathf.Max(0, face.Length - 4), face.Length)];
            float width = r.width * Random.Range(0.95f, 1.4f);
            var pos = new Vector2(Random.Range(-0.12f, 0.12f) * r.width, Random.Range(-0.1f, 0.1f) * r.height);
            Place(_flashFace, pos, new Vector2(width, width / FaceAspect), Random.Range(-8f, 8f));
            _flashFace.uvRect = Random.value < 0.4f ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
            _flashFace.color = new Color(1f, 1f, 1f, alpha);
            _flashFace.enabled = true;
            for (int i = 0; i < frames; i++) yield return null;
            _flashFace.enabled = false;
        }

        private IEnumerator HauntRoutine(float seconds, float minGap, float maxGap)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return new WaitForSecondsRealtime(Random.Range(minGap, maxGap));
                if (_bursting || Time.unscaledTime >= end) continue;
                yield return FlashFace(Random.Range(1, 3), Random.Range(0.45f, 0.9f));
                if (Random.value < 0.35f) ScareFx.Jolt(0.35f, 0.25f);
            }
            _haunt = null;
        }

        private IEnumerator StandingRoutine(float seconds)
        {
            if (torso == null) yield break;
            Rect r = Area;
            float height = r.height * 1.3f, width = height * torso.width / torso.height;
            // 목이 눈높이(화면 높이 80%)쯤에 오고 허리 아래는 화면 밖이다.
            var center = new Vector2(Random.Range(-0.05f, 0.05f) * r.width, r.yMin + height * 0.5f - r.height * 0.18f);
            Place(_torso, center, new Vector2(width, height), 0f);
            _torso.texture = torso;
            _torso.color = new Color(0.85f, 0.82f, 0.8f, 1f);
            _torso.enabled = true;
            yield return new WaitForSecondsRealtime(seconds);
            _torso.enabled = false;
        }

        #endregion

        #region 손

        private Hand FreeHand()
        {
            Hand best = null;
            foreach (Hand h in _hands)
            {
                if (!h.Image.enabled) return h;
                if (!h.Manual && (best == null || h.Reach < best.Reach)) best = h;
            }
            return best;
        }

        private void CreepIn(Edge edge, float along, float reach, float seconds, int pose)
        {
            Hand h = FreeHand();
            Texture2D tex = Pose(pose);
            if (h == null || tex == null) return;
            h.Manual = false;
            h.Edge = edge;
            h.Along = along;
            h.Reach = 0f;
            h.Target = reach;
            h.Speed = reach / Mathf.Max(0.03f, seconds);
            h.Pose = pose;
            h.Alt = pose switch { 0 => 1, 1 => 0, 2 => 3, 3 => 2, _ => pose };
            h.NextTwitch = Time.unscaledTime + Random.Range(0.3f, 0.8f);
            h.Image.texture = tex;
            h.Image.color = Color.white;
            h.Image.enabled = true;
            PlaceHand(h, 0f);
            if (seconds > 1f && growl != null) _voice.PlayOneShot(growl, 0.22f);
        }

        // 손목(그림 왼쪽 가운데)은 가장자리 바깥, 손끝은 화면 안쪽을 향한다. reach는 화면 높이에 대한 비율로 들어온 길이.
        private void PlaceHand(Hand h, float reach)
        {
            Rect r = Area;
            Texture tex = h.Image.texture;
            float length = r.height * HandLength;
            float thick = tex != null ? length * tex.height / tex.width : length * 0.66f;
            // reach는 손끝까지 잰다. 그림 오른쪽의 빈 자리만큼 더 밀어 넣는다.
            int pose = System.Array.IndexOf(hands ?? System.Array.Empty<Texture2D>(), tex as Texture2D);
            float tip = pose >= 0 && pose < TipReach.Length ? TipReach[pose] : 1f;
            float inside = reach * r.height + (1f - tip) * length;
            if (reach <= 0f) inside = 0f;
            RectTransform rect = h.Image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(length, thick);
            Vector2 pos;
            float angle;
            bool mirror = false;
            switch (h.Edge)
            {
                case Edge.Left:
                    pos = new Vector2(r.xMin - length + inside, Mathf.Lerp(r.yMin, r.yMax, h.Along));
                    angle = 0f;
                    break;
                case Edge.Right:
                    pos = new Vector2(r.xMax + length - inside, Mathf.Lerp(r.yMin, r.yMax, h.Along));
                    angle = 180f;
                    mirror = true;
                    break;
                case Edge.Top:
                    pos = new Vector2(Mathf.Lerp(r.xMin, r.xMax, h.Along), r.yMax + length - inside);
                    angle = -90f;
                    break;
                default:
                    pos = new Vector2(Mathf.Lerp(r.xMin, r.xMax, h.Along), r.yMin - length + inside);
                    angle = 90f;
                    mirror = true;
                    break;
            }
            h.Image.uvRect = mirror ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);
            rect.anchoredPosition = pos + h.Tremble;
            rect.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        // 그림 안의 한 점(왼쪽 아래 0, 오른쪽 위 1)이 캔버스 어디에 있는지
        private Vector2 HandPoint(Hand h, Vector2 uv)
        {
            RectTransform rect = h.Image.rectTransform;
            Vector2 size = rect.sizeDelta;
            if (h.Image.uvRect.height < 0f) uv.y = 1f - uv.y;
            Vector2 local = new Vector2(uv.x * size.x, (uv.y - 0.5f) * size.y);
            float a = rect.localEulerAngles.z * Mathf.Deg2Rad;
            return rect.anchoredPosition + new Vector2(local.x * Mathf.Cos(a) - local.y * Mathf.Sin(a), local.x * Mathf.Sin(a) + local.y * Mathf.Cos(a));
        }

        private void HandsStep(float dt, float now)
        {
            float grid = Grid;
            foreach (Hand h in _hands)
            {
                if (h == null || !h.Image.enabled || h.Manual) continue;
                h.Reach = Mathf.MoveTowards(h.Reach, h.Target, h.Speed * dt);
                if (h.Target <= 0f && h.Reach <= 0.0001f)
                {
                    h.Image.enabled = false;
                    continue;
                }
                // 손가락이 오므렸다 폈다 한다.
                if (now >= h.NextTwitch && h.Reach >= h.Target * 0.5f && h.Target > 0f)
                {
                    h.Image.texture = Pose(h.Image.texture == Pose(h.Pose) ? h.Alt : h.Pose);
                    h.NextTwitch = now + Random.Range(0.18f, 0.9f);
                }
                if (now >= h.NextTremble)
                {
                    h.Tremble = Random.insideUnitCircle * grid * 0.8f;
                    h.NextTremble = now + 0.06f;
                }
                PlaceHand(h, h.Reach);
            }
        }

        private IEnumerator DragRoutine(Hand h, float along)
        {
            Texture2D tex = Pose(3);
            if (tex == null) yield break;
            h.Manual = true;
            h.Edge = Edge.Top;
            h.Along = along;
            h.Tremble = Vector2.zero;
            h.Image.texture = tex;
            h.Image.color = Color.white;
            h.Image.enabled = true;
            Rect r = Area;
            float grip = HandLength * 0.42f;

            // 1. 철썩 짚는다.
            for (float t = 0f; t < 0.07f; t += Time.unscaledDeltaTime)
            {
                PlaceHand(h, grip * t / 0.07f);
                yield return null;
            }
            PlaceHand(h, grip);
            AudioHub hub = AudioHub.Instance;
            if (hub != null)
            {
                hub.Play2D(ProcAudio.Knock, 0.75f, 0.55f);
                hub.Play2D(ProcAudio.Slam, 0.3f, 1.4f);
            }
            ScareFx.Jolt(0.45f, 0.4f);
            var tips = new Vector2[SpreadTips.Length];
            for (int i = 0; i < tips.Length; i++)
            {
                tips[i] = HandPoint(h, SpreadTips[i]);
                Splat(tips[i], 3.2f);
            }
            _smearAlpha = 1f;
            _smearHoldUntil = float.MaxValue;
            _smear.enabled = true;

            // 2. 움켜쥔 채 잠깐 멈춘다.
            yield return new WaitForSecondsRealtime(0.32f);

            // 3. 끌어내린다. 손가락마다 핏자국이 남는다.
            hub?.Play2D(ProcAudio.DuctHand, 0.6f, 0.7f);
            const float pull = 1.15f;
            // 손목은 끝까지 화면 밖에 있다 (그림이 잘린 자리가 보이지 않게).
            float drop = HandLength * TipReach[3] - 0.04f - grip;
            float drift = Random.Range(-0.025f, 0.025f);
            // 손가락마다 묻은 피의 양이 다르다.
            var load = new float[tips.Length];
            for (int i = 0; i < load.Length; i++) load[i] = Random.Range(0.7f, 1.25f);
            for (float t = 0f; t < pull; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / pull);
                h.Along = along + drift * k + Mathf.Sin(k * Mathf.PI) * 0.008f;
                PlaceHand(h, grip + drop * k);
                for (int i = 0; i < tips.Length; i++)
                {
                    Vector2 next = HandPoint(h, SpreadTips[i]);
                    // 처음엔 굵고 진하다가, 피가 말라 가며 가늘어지고 끊긴다.
                    float left = Mathf.Clamp01(load[i] - k * 0.85f);
                    StampLine(tips[i], next, Mathf.Lerp(1.1f, 2.8f, left), Mathf.Lerp(0.45f, 1f, left));
                    tips[i] = next;
                }
                yield return null;
            }

            // 4. 떼고 사라진다.
            for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
            {
                h.Image.color = new Color(1f, 1f, 1f, 1f - t / 0.15f);
                yield return null;
            }
            h.Image.enabled = false;
            h.Manual = false;

            // 5. 손끝 자리에서 피가 흘러내린다.
            float drip = r.height;
            var heads = new Vector2[tips.Length * 2];
            var speed = new float[heads.Length];
            var life = new float[heads.Length];
            for (int i = 0; i < heads.Length; i++)
            {
                heads[i] = tips[i % tips.Length] + new Vector2(Random.Range(-1.5f, 1.5f) * Grid, 0f);
                speed[i] = drip * Random.Range(0.012f, 0.05f);
                life[i] = i < tips.Length ? Random.Range(1.2f, 3.6f) : Random.Range(0f, 2f);
            }
            for (float t = 0f; t < 3.6f; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < heads.Length; i++)
                {
                    if (t > life[i]) continue;
                    Vector2 next = heads[i] + Vector2.down * speed[i] * dt * Mathf.Lerp(1f, 0.3f, t / life[i]);
                    StampLine(heads[i], next, 1.15f, 0.95f);
                    heads[i] = next;
                }
                yield return null;
            }
            _smearHoldUntil = Time.unscaledTime + 4f;
        }

        #endregion

        #region 피

        private void Splat(Vector2 canvas, float radius)
        {
            Stamp(canvas, radius, 0.95f);
            for (int i = 0; i < 6; i++) Stamp(canvas + Random.insideUnitCircle * radius * 1.6f * Grid * 0.5f, Random.Range(0.8f, 1.6f), 0.85f);
        }

        private void StampLine(Vector2 from, Vector2 to, float radius, float strength)
        {
            Rect r = Area;
            float texel = r.height / SmearH;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / (texel * 0.5f)));
            for (int i = 1; i <= steps; i++)
            {
                // 짓누른 힘이 고르지 않아 자국 폭이 조금씩 흔들린다.
                float wobble = 1f + Random.Range(-0.25f, 0.2f);
                Stamp(Vector2.Lerp(from, to, (float)i / steps), radius * wobble, strength);
            }
        }

        // radius는 피 텍스처(240×135) 픽셀 단위
        private void Stamp(Vector2 canvas, float radius, float strength)
        {
            Rect r = Area;
            float fx = (canvas.x - r.xMin) / r.width * SmearW, fy = (canvas.y - r.yMin) / r.height * SmearH;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(fx - radius - 1f)), x1 = Mathf.Min(SmearW - 1, Mathf.CeilToInt(fx + radius + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(fy - radius - 1f)), y1 = Mathf.Min(SmearH - 1, Mathf.CeilToInt(fy + radius + 1f));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - fx) * (x + 0.5f - fx) + (y + 0.5f - fy) * (y + 0.5f - fy));
                // 피부 결과 마른 자리: 텍셀마다 묻는 양이 다르다 (흐린 곳은 아예 비어 결이 생긴다).
                float dry = _dryNoise[y * SmearW + x];
                float a = Mathf.Clamp01(Mathf.Clamp01((radius - d) * 1.4f + 0.3f) * strength * dry);
                if (a < 0.12f) continue;
                Color32 b = _bloodPx != null && _bloodPx.Length > 0
                    ? _bloodPx[(y % blood.height) * blood.width + (x % blood.width)]
                    : new Color32((byte)Random.Range(62, 92), 8, 10, 255);
                ref Color32 p = ref _smearPx[y * SmearW + x];
                // 같은 자리를 여러 번 지나도 더 진해지지 않는다 (덧칠하면 결이 사라져 납작한 막대가 된다).
                byte alpha = (byte)(a * 235f);
                if (alpha <= p.a) continue;
                // 갓 묻은 피: 얇게 묻은 곳은 선홍빛, 진하게 고인 곳은 검붉다. 가장자리 왼쪽 위에 젖은 빛이 맺힌다.
                // (판의 색은 검붉은 페인트 결이라, 그대로 쓰면 어두운 화면에서 디더링 후 검정과 구별되지 않는다.)
                float tone = Mathf.Lerp(2.05f, 1.35f, a);
                if (radius - d < 0.9f && x + 0.5f < fx && y + 0.5f > fy && dry > 0.85f) tone *= 1.35f;
                p = new Color32((byte)Mathf.Min(255f, b.r * tone), (byte)Mathf.Min(255f, b.g * tone * 1.1f),
                    (byte)Mathf.Min(255f, b.b * tone * 1.1f), alpha);
            }
            _smearDirty = true;
        }

        private void SmearStep(float dt, float now)
        {
            if (!_smear.enabled) return;
            if (now > _smearHoldUntil)
            {
                _smearAlpha -= dt / 6f;
                if (_smearAlpha <= 0f)
                {
                    System.Array.Clear(_smearPx, 0, _smearPx.Length);
                    _smearDirty = true;
                    _smear.enabled = false;
                    _smearHoldUntil = float.MaxValue;
                }
            }
            _smear.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_smearAlpha));
            if (_smearDirty)
            {
                _smearTex.SetPixels32(_smearPx);
                _smearTex.Apply(false);
                _smearDirty = false;
            }
        }

        #endregion

        #region 심장, 어둠 속 얼굴

        private void SetHeart(float bpm, float strength, float ramp)
        {
            float r = Mathf.Max(0.05f, ramp);
            if (_bpm <= 1f) _bpm = Mathf.Max(1f, bpm);
            _bpmTarget = Mathf.Max(0f, bpm);
            _heartTarget = Mathf.Clamp01(strength);
            _bpmRate = Mathf.Abs(_bpmTarget - _bpm) / r + 1f;
            _heartRate = Mathf.Abs(_heartTarget - _heart) / r + 0.01f;
        }

        private IEnumerator CalmRoutine(float after, float fade)
        {
            if (after > 0f) yield return new WaitForSecondsRealtime(after);
            SetHeart(Mathf.Max(60f, _bpm * 0.7f), 0f, fade);
            _calm = null;
        }

        private void HeartStep(float dt, float now)
        {
            if (_bpmTarget > 1f) _bpm = Mathf.MoveTowards(_bpm, _bpmTarget, _bpmRate * dt);
            _heart = Mathf.MoveTowards(_heart, _heartTarget, _heartRate * dt);
            if (_heart > 0.02f && _bpm > 1f)
            {
                if (now >= _nextBeat)
                {
                    if (heartbeat != null)
                    {
                        _beat.pitch = Mathf.Lerp(0.95f, 1.18f, Mathf.InverseLerp(70f, 160f, _bpm));
                        _beat.PlayOneShot(heartbeat, Mathf.Lerp(0.3f, 1f, _heart));
                    }
                    _pulse = 1f;
                    _dub = now + 60f / _bpm * 0.32f;
                    _nextBeat = now + 60f / _bpm;
                }
                if (_dub > 0f && now >= _dub)
                {
                    _pulse = Mathf.Max(_pulse, 0.65f);
                    _dub = 0f;
                }
            }
            else _nextBeat = now;
            _pulse = Mathf.Max(0f, _pulse - dt * 3.2f);
            _afterglow = Mathf.Max(0f, _afterglow - dt * 0.42f);
            // 박동마다 가장자리가 확 조여 들었다가 풀린다.
            float alpha = Mathf.Clamp01(_heart * (0.55f + 0.75f * _pulse) + _afterglow);
            _vignette.enabled = alpha > 0.005f && vignette != null;
            _vignette.color = new Color(1f, 1f, 1f, alpha);
        }

        private void LurkStep(float dt, float now)
        {
            _lurk = Mathf.MoveTowards(_lurk, _lurkOn ? 1f : 0f, dt * (_lurkOn ? 0.22f : 6f));
            if (_lurkOn) _lurkTime += dt;
            if (breath != null)
            {
                if (_lurk > 0.01f && !_breath.isPlaying)
                {
                    _breath.clip = breath;
                    _breath.Play();
                }
                _breath.volume = _lurk * 0.38f;
                if (_lurk <= 0.01f && _breath.isPlaying) _breath.Stop();
            }
            // 불이 번쩍 들어오는 순간에는 어둠 속 얼굴이 사라지고, 그 자리에 선 몸만 보인다.
            bool show = _lurk > 0.001f && face != null && face.Length > 6 && !_bursting && !_torso.enabled;
            _ghost.enabled = show;
            if (!show) return;
            // 아주 천천히 입이 벌어진다.
            _ghost.texture = face[Mathf.Clamp(3 + Mathf.FloorToInt(_lurkTime / 1.8f), 3, 6)];
            Rect r = Area;
            float width = r.width * Mathf.Lerp(0.9f, 1.25f, Mathf.Clamp01(_lurkTime / 8f));
            var drift = new Vector2(Mathf.Sin(now * 0.7f) * 0.012f * r.width, Mathf.Sin(now * 0.43f + 1f) * 0.01f * r.height);
            Place(_ghost, drift, new Vector2(width, width / FaceAspect), 0f);
            float flicker = Random.value < 0.05f ? 0f : 1f;
            _ghost.color = new Color(1f, 1f, 1f, _lurk * lurkPeak * flicker);
        }

        #endregion

        private void Update()
        {
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            HeartStep(dt, now);
            LurkStep(dt, now);
            HandsStep(dt, now);
            SmearStep(dt, now);
        }
    }
}
