using System;
using System.Collections;
using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Hyunwoo.ClaudeGame
{
    // 환풍구 안에서 엎드려 기어간다. Map Player에 붙는다.
    //  · 다리가 아니라 손으로 몸을 끌고 간다. 손에 피가 많을수록 빠르고, 기어간 거리만큼 손의 피가 빠진다.
    //    피가 바닥나도 멈추지는 않고 아주 느리게 긴다. 처음 들어가면 "손에 혈액을 넣으면 빨라진다."가 한 번 뜬다.
    //  · 철창이 박힌 구멍 앞에서는 철창에 얼굴을 대고 아래 방을 내다본다 (바닥 높이 눈, 고개만 조금 돌린다).
    //    그 앞을 07이 지나가면 보인다. 07이 철창 바로 앞에 오래 머물면 철창을 내리쳐 물러나게 된다 (VentStalker).
    //  · 덕트 바닥의 쪽지(VentNote)는 가까이 가서 읽는다.
    //  · 손을 한 번 뻗어 끌 때마다 철판을 짚는 소리가 난다. 서두르면(달리기 키) 빠르지만 피가 더 든다.
    //    덕트 안의 소리는 아래층의 07에게 들리지 않는다. 환풍구에 오르면 07은 따라오지 못한다 (2026-12-04).
    //  · 앞은 거의 보이지 않는다. 길은 뇌(VentMap)로, 07이 어디 있는지는 귀로 짐작한다.
    //  · 안에 있는 동안 걷기·문·숨기·손자국은 멈추고 몸 충돌체를 끈다. 방의 트리거도 밟지 않는다.
    [DefaultExecutionOrder(50)] // Player.cs가 입력을 PlayerMove에 적은 다음에 읽는다.
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class VentCrawler : MonoBehaviour
    {
        [SerializeField] private VentNetwork network;
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField] private PlayerMove move;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private HandModule hand;
        [SerializeField] private HudOverlay hud;
        [SerializeField] private Collider2D bodyCollider;
        [Tooltip("덕트 안에 있는 동안 끄는 것 (숨기, 문 열기, 손자국 따위). 나오면 원래대로 돌린다")]
        [SerializeField] private Behaviour[] pauseInside;

        [Header("기어가기")]
        [Tooltip("보통 기어가는 빠르기 (유닛/초). 손을 뻗는 사이 몸이 멈칫하므로 실제 평균은 이 값의 0.55배쯤이다")]
        [SerializeField, Min(0.05f)] private float crawlSpeed = 1.8f;
        [Tooltip("달리기 키를 누르고 앞으로 서둘러 길 때의 빠르기")]
        [SerializeField, Min(0.05f)] private float hurrySpeed = 2.7f;
        [Tooltip("멈춰 있다가 제 빠르기에 이르는 가속 (유닛/초²)")]
        [SerializeField, Min(0.5f)] private float acceleration = 7f;
        [SerializeField, Range(0.1f, 1f)] private float backSpeed = 0.5f;
        [SerializeField, Min(10f)] private float turnSpeed = 110f;
        [SerializeField, Range(0.05f, 0.22f)] private float bodyRadius = 0.13f;
        [Tooltip("손을 한 번 뻗어 끄는 거리 (유닛)")]
        [SerializeField, Min(0.05f)] private float strokeLength = 0.5f;
        [Tooltip("1유닛(2.1m) 기어갈 때 손에서 빠지는 피")]
        [SerializeField, Min(0f)] private float bloodPerUnit = 6f;
        [SerializeField, Min(1f)] private float hurryBloodMultiplier = 1.8f;
        [Tooltip("손의 피가 이만큼 이상이면 제 빠르기로 긴다. 적으면 그만큼 느려진다")]
        [SerializeField, Min(1f)] private float fullSpeedBlood = 30f;
        [Tooltip("손에 피가 하나도 없을 때의 빠르기 (제 빠르기에 곱한다)")]
        [SerializeField, Range(0.05f, 1f)] private float emptySpeed = 0.22f;
        [Tooltip("처음 들어갔을 때 한 번 띄우는 말")]
        [SerializeField] private string bloodHint = "손에 혈액을 넣으면 빨라진다.";

        [Header("철창 너머 보기")]
        [Tooltip("내다볼 때 눈높이 (벽 높이 1 기준). 철창은 벽 아래쪽에 있다")]
        [SerializeField, Range(0.04f, 0.3f)] private float peekEye = 0.13f;
        [SerializeField, Range(40f, 110f)] private float peekFieldOfView = 72f;
        [Tooltip("철창에 얼굴을 댄 채 고개를 돌릴 수 있는 각도")]
        [SerializeField, Range(5f, 80f)] private float peekTurnLimit = 38f;
        [Tooltip("창살 그림 (팀이 만든 철창 IronGrille의 창살)")]
        [SerializeField] private Texture2D barTexture;

        [Header("소리")]
        [SerializeField, Range(0f, 1.5f)] private float volume = 0.7f;

        [Header("화면")]
        [SerializeField, Range(40f, 110f)] private float insideFieldOfView = 74f;
        [Tooltip("처음 들어갔을 때 한 번 띄우는 구역 이름")]
        [SerializeField] private string areaTitle = "환풍구";

        private Rigidbody2D _body;
        private readonly List<Behaviour> _paused = new();
        private bool _frozen, _wasAllowedToMove, _wasInteracting, _colliderWasEnabled;
        private float _speed, _stroke, _nextPop, _peekTurn;
        private bool _titled;
        private VentMouth _peek;

        // 창살은 눈앞 BarDepth에 BarSpacing 간격으로 선다. 구멍은 너비 0.42, 높이 0.03~0.24 (벽 아래 환기구 크기).
        private const float BarDepth = 0.15f, BarSpacing = 0.06f, BarWidth = 0.012f, OpenHalf = 0.21f;
        private const float OpenBottom = 0.03f, OpenTop = 0.24f;

        public static bool Inside { get; private set; }
        public static VentCrawler Instance { get; private set; }

        public bool Busy { get; private set; }
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public Vector2 Forward => Dir(_body != null ? _body.rotation : transform.eulerAngles.z);
        public bool Crawling => Inside && _speed > 0.05f;
        public VentMouth EnteredFrom { get; private set; }
        public VentNetwork Network => network;
        // 철창 너머를 내다보는 중이면 그 구멍
        public VentMouth PeekingAt => _peek;
        public bool Peeking => _peek != null;

        public event Action<VentMouth> Entered;
        public event Action<Vector2> Exited;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            Instance = this;
            Inside = false;
            if (move == null) move = GetComponent<PlayerMove>();
            if (interactor == null) interactor = GetComponent<PlayerInteractor>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (hand == null) hand = FindFirstObjectByType<HandModule>(FindObjectsInactive.Include);
            if (hud == null) hud = HudOverlay.Instance;
        }

        private void OnDisable()
        {
            if (Instance != this || (!Inside && !Busy && !_frozen)) return;
            StopAllCoroutines();
            if (Inside) LeaveState();
            Freeze(false);
            Busy = false;
            if (hud != null) hud.SetFade(0f);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Inside = false;
        }

        #region 들어가기·나오기

        public void Enter(VentMouth mouth)
        {
            if (Inside || Busy || mouth == null || network == null || !network.Ready) return;
            StartCoroutine(EnterRoutine(mouth));
        }

        private IEnumerator EnterRoutine(VentMouth mouth)
        {
            Busy = true;
            Freeze(true);
            if (hud == null) hud = HudOverlay.Instance;

            // 철망 앞에 쪼그려 앉아 철망 쪽을 본다.
            Vector2 start = _body.position;
            float startAngle = _body.rotation;
            float faceWall = startAngle + Mathf.DeltaAngle(startAngle, mouth.RoomFacing + 180f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                Pose(Vector2.Lerp(start, mouth.RoomPoint, k), Mathf.Lerp(startAngle, faceWall, k));
                yield return null;
            }

            // 처음에는 손끝으로 나사를 비틀어 철망을 뗀다. 뗀 뒤로는 바로 들어간다.
            if (!mouth.Opened)
            {
                Play3D(ProcAudio.GrillePry, mouth.transform.position, 0.75f, Random.Range(0.95f, 1.05f));
                NoiseBus.Emit(mouth.RoomPoint, 3f);
                yield return new WaitForSeconds(1.05f);
                mouth.SetOpen(true);
            }
            else Play3D(ProcAudio.Clunk, mouth.transform.position, 0.35f, 1.3f);

            // 머리부터 밀어 넣는다.
            Play2D(ProcAudio.DuctHand, 0.45f, 0.95f);
            yield return Fade(0f, 1f, 0.4f);

            Inside = true;
            EnteredFrom = mouth;
            SetColliders(false);
            Vector2 open = network.OpenDirection(mouth.VentPoint);
            Pose(mouth.VentPoint, Angle(open));
            if (view != null)
            {
                view.SceneOverride = network;
                view.SetHideView(insideFieldOfView, 0f);
            }
            if (AudioHub.Instance != null) AudioHub.Instance.Hidden = true;
            _speed = 0f;
            _stroke = 0f;
            Entered?.Invoke(mouth);

            Play2D(ProcAudio.DuctHand, 0.5f, 0.85f);
            yield return new WaitForSeconds(0.18f);
            Play2D(ProcAudio.DuctPop, 0.3f, 1.05f);
            yield return Fade(1f, 0f, 0.55f);

            if (!_titled && hud != null)
            {
                _titled = true;
                hud.AreaTitle(areaTitle);
                if (!string.IsNullOrEmpty(bloodHint)) hud.Toast(bloodHint, 4f);
            }
            Busy = false;
        }

        // 철창에 얼굴을 댄다. 덕트 대신 방을 그리고, 눈을 바닥 높이로 내리고, 창살을 화면에 덧그린다.
        private IEnumerator PeekRoutine(VentMouth mouth)
        {
            Busy = true;
            _speed = 0f;
            Play2D(ProcAudio.DuctHand, 0.28f, 0.92f);
            yield return Fade(0f, 1f, 0.25f);

            _peek = mouth;
            _peekTurn = 0f;
            mouth.ShowBars(false);
            if (view != null)
            {
                view.SceneOverride = null;
                view.EyeHeightOverride = peekEye + mouth.OpeningLift;
                view.SetHideView(peekFieldOfView, 0f);
                view.AfterDraw -= DrawBars; // 다른 쪽(증기 SteamVeil)도 이 훅을 쓰므로 덮어쓰지 않고 더한다.
                view.AfterDraw += DrawBars;
            }
            // 철창 너머 방 소리는 막힘 없이 들린다.
            if (AudioHub.Instance != null) AudioHub.Instance.Hidden = false;
            network.Bob = 0f;
            Pose(mouth.PeekPoint, mouth.RoomFacing);
            Play3D(ProcAudio.Rattle, mouth.RoomPoint, 0.12f, 1.9f);
            yield return Fade(1f, 0f, 0.35f);
            Busy = false;
        }

        private IEnumerator UnpeekRoutine(bool shoved)
        {
            Busy = true;
            VentMouth mouth = _peek;
            if (shoved && hud != null) hud.SetFade(1f);
            else yield return Fade(0f, 1f, 0.22f);
            StopPeek();
            if (mouth != null) Pose(mouth.VentPoint, Angle(-(Vector2)mouth.transform.up));
            yield return new WaitForSeconds(shoved ? 0.35f : 0.05f);
            yield return Fade(1f, 0f, shoved ? 0.7f : 0.35f);
            Busy = false;
        }

        // 07이 철창을 내리쳤다. 얼굴을 떼고 덕트 안으로 물러난다.
        public void ShoveFromBars()
        {
            if (_peek == null || !Inside) return;
            Vector2 at = _peek.RoomPoint;
            StopAllCoroutines();
            if (AudioHub.Instance != null)
            {
                AudioHub.Instance.PlayAt(ProcAudio.ShutterSlam, at, 1f, 1.25f, 14f);
                AudioHub.Instance.PlayAt(ProcAudio.Rattle, at, 1f, 0.8f, 14f);
            }
            if (hud != null) hud.StartCoroutine(hud.Flash(new Color32(120, 10, 8, 255), 0.55f, 0.5f));
            StartCoroutine(UnpeekRoutine(true));
        }

        private void StopPeek()
        {
            if (_peek == null) return;
            _peek.ShowBars(true);
            _peek = null;
            if (view != null)
            {
                view.EyeHeightOverride = null;
                view.AfterDraw -= DrawBars;
                if (Inside)
                {
                    view.SceneOverride = network;
                    view.SetHideView(insideFieldOfView, 0f);
                }
            }
            if (AudioHub.Instance != null) AudioHub.Instance.Hidden = Inside;
        }

        private IEnumerator ExitRoutine(VentMouth mouth)
        {
            Busy = true;
            _speed = 0f;
            Play2D(ProcAudio.DuctPop, 0.35f, 0.9f);
            yield return Fade(0f, 1f, 0.4f);

            if (!mouth.Opened) mouth.SetOpen(true);
            LeaveState();
            Pose(mouth.RoomPoint, mouth.RoomFacing);
            Freeze(false);
            Play3D(ProcAudio.Clunk, mouth.transform.position, 0.5f, 0.9f);
            Play3D(ProcAudio.Rattle, mouth.transform.position, 0.3f, 1.4f);
            NoiseBus.Emit(mouth.RoomPoint, 3.2f);
            Exited?.Invoke(mouth.RoomPoint);

            yield return Fade(1f, 0f, 0.5f);
            Busy = false;
        }

        // 연출이 끼어들어 바로 꺼낼 때 (체크포인트로 옮기기 따위)
        public void LeaveNow(Vector2 at, float facing)
        {
            if (!Inside) return;
            StopAllCoroutines();
            LeaveState();
            Pose(at, facing);
            Freeze(false);
            Busy = false;
            if (hud != null) hud.SetFade(0f);
        }

        private void LeaveState()
        {
            Inside = false;
            StopPeek();
            if (network != null) network.Bob = 0f;
            if (view != null)
            {
                if (ReferenceEquals(view.SceneOverride, network)) view.SceneOverride = null;
                view.ResetHideView();
            }
            if (AudioHub.Instance != null) AudioHub.Instance.Hidden = false;
            SetColliders(true);
        }

        private void Freeze(bool frozen)
        {
            if (_frozen == frozen) return;
            _frozen = frozen;
            if (frozen)
            {
                _wasAllowedToMove = move != null && move.CanMove;
                _wasInteracting = interactor != null && interactor.enabled;
                _paused.Clear();
                if (pauseInside != null)
                    foreach (Behaviour behaviour in pauseInside)
                        if (behaviour != null && behaviour.enabled) _paused.Add(behaviour);
            }
            if (move != null) move.CanMove = !frozen && _wasAllowedToMove;
            if (interactor != null) interactor.enabled = !frozen && _wasInteracting;
            foreach (Behaviour behaviour in _paused)
                if (behaviour != null) behaviour.enabled = !frozen;
        }

        private void SetColliders(bool on)
        {
            if (bodyCollider != null)
            {
                if (!on) _colliderWasEnabled = bodyCollider.enabled;
                bodyCollider.enabled = on && _colliderWasEnabled;
            }
            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
                _body.angularVelocity = 0f;
            }
        }

        #endregion

        #region 기어가기

        private void Update()
        {
            if (!Inside || Busy || network == null || Time.timeScale <= 0f || RaycastPaperView.IsReading) return;
            Keyboard keys = Keyboard.current;
            bool use = keys != null && (keys.fKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame);
            Vector2 input = move != null ? move.MoveDir : Vector2.zero;
            float turn = move != null ? move.TurnDir : 0f;

            if (Peeking)
            {
                UpdatePeek(input, turn, use);
                return;
            }
            bool hurry = move != null && move.SprintHeld && input.y > 0.1f;
            Crawl(input, turn, hurry);
            InteractInDuct(use);
        }

        private void Crawl(Vector2 input, float turn, bool hurry)
        {
            float dt = Time.deltaTime;
            float angle = _body.rotation - turn * turnSpeed * dt;
            bool moving = input.sqrMagnitude > 0.01f;
            float blood = hand != null ? hand.BloodGauge : fullSpeedBlood;
            float handSpeed = Mathf.Lerp(emptySpeed, 1f, blood / fullSpeedBlood);
            float targetSpeed = moving ? handSpeed * (hurry ? hurrySpeed : crawlSpeed) : 0f;
            _speed = Mathf.MoveTowards(_speed, targetSpeed, dt * acceleration);

            // 한 손으로 끌어당긴 뒤, 다음 손을 뻗는 동안 속도를 줄인다.
            float wave = Mathf.Sin(Mathf.PI * _stroke);
            float pull = Mathf.Lerp(0.3f, 1f, wave * wave);
            Vector2 local = new(input.x * 0.45f, input.y < 0f ? input.y * backSpeed : input.y);
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.ClampMagnitude(local, 1f);
            Vector2 from = _body.position;
            Vector2 to = Slide(from, direction * (_speed * pull * dt));
            float distance = Vector2.Distance(from, to);
            if (distance > 0f) FinishStroke(to, distance, hurry);
            else if (moving && _speed > 0.05f) _speed *= 0.5f;

            float sway = Mathf.Clamp01(_speed / crawlSpeed);
            network.Bob = (hurry ? 0.02f : 0.013f) * Mathf.Sin(2f * Mathf.PI * _stroke) * sway;
            Pose(to, angle);
        }

        private void FinishStroke(Vector2 position, float distance, bool hurry)
        {
            _stroke += distance / strokeLength;
            while (_stroke >= 1f)
            {
                _stroke--;
                Stroke(position, hurry);
            }
            if (hand != null && bloodPerUnit > 0f)
            {
                float cost = distance * bloodPerUnit * (hurry ? hurryBloodMultiplier : 1f);
                hand.BloodGauge = Mathf.Max(0f, hand.BloodGauge - cost);
            }
        }

        private void InteractInDuct(bool use)
        {
            if (hud == null) return;
            VentNote note = network.NearestNote(_body.position, 0.36f);
            if (note != null)
            {
                hud.OfferPrompt(RecordLog.HasRead(note.Record) ? "F  쪽지 다시 읽기" : "F  쪽지 읽기");
                if (use) note.Read();
                return;
            }

            VentMouth mouth = network.NearestMouth(_body.position, 0.42f);
            if (mouth == null) return;
            hud.OfferPrompt(mouth.Barred ? "F  철창 너머 보기" : "F  환풍구에서 나가기");
            if (use) StartCoroutine(mouth.Barred ? PeekRoutine(mouth) : ExitRoutine(mouth));
        }

        // 철창에 얼굴을 댄 채: 고개만 조금 돌린다. F·E나 뒤로 가기로 물러난다.
        private void UpdatePeek(Vector2 input, float turn, bool use)
        {
            float dt = Time.deltaTime;
            _peekTurn = Mathf.Clamp(_peekTurn - (turn + input.x * 0.6f) * turnSpeed * 0.55f * dt, -peekTurnLimit, peekTurnLimit);
            Pose(_peek.PeekPoint, _peek.RoomFacing + _peekTurn);
            if (hud != null) hud.OfferPrompt("F  물러나기");
            if (use || input.y < -0.5f) StartCoroutine(UnpeekRoutine(false));
        }

        // 눈앞의 창살과 구멍 테두리. 방 불빛을 등져 검게 보이고 가장자리만 희미하게 빛난다.
        private void DrawBars(RaycastRenderResources resources, RaycastView2D v)
        {
            if (_peek == null) return;
            Color32[] bar = barTexture != null ? resources.GetTexturePixels(barTexture) : null;
            Color32[] pixels = resources.Pixels;
            int w = v.Width, h = v.Height;
            Vector2 baseForward = Dir(_peek.RoomFacing);
            var baseRight = new Vector2(baseForward.y, -baseForward.x);
            float eye = v.EyeHeight;
            float lift = _peek.OpeningLift, openBottom = OpenBottom + lift, openTop = OpenTop + lift;
            var frame = new Color32(12, 11, 10, 255);
            for (int x = 0; x < w; x++)
            {
                Vector2 dir = v.GetDirection(x);
                float toward = Vector2.Dot(dir, baseForward);
                if (toward <= 0.05f) continue;
                float t = BarDepth / toward;
                float lateral = Vector2.Dot(dir * t, baseRight);
                float depth = t * Vector2.Dot(dir, v.Forward);
                float perPixel = depth / v.PixelLength;

                if (Mathf.Abs(lateral) > OpenHalf)
                {
                    // 구멍 밖: 덕트 끝 벽 (거의 검다)
                    for (int y = 0; y < h; y++) pixels[y * w + x] = frame;
                    continue;
                }
                float k = (lateral + OpenHalf) / BarSpacing;
                float nearest = Mathf.Round(k);
                float off = (k - nearest) * BarSpacing;
                bool onBar = nearest > 0.5f && nearest < OpenHalf * 2f / BarSpacing - 0.5f && Mathf.Abs(off) < BarWidth * 0.5f;
                bool jamb = Mathf.Abs(lateral) > OpenHalf - 0.012f;
                float u = Mathf.Clamp01(off / BarWidth + 0.5f);
                for (int y = 0; y < h; y++)
                {
                    int index = y * w + x;
                    float z = eye + (y + 0.5f - v.Horizon) * perPixel;
                    if (z < openBottom || z > openTop || jamb)
                    {
                        pixels[index] = Darken(pixels[index], frame, 0.9f);
                        continue;
                    }
                    if (!onBar) continue;
                    Color32 behind = pixels[index];
                    Color32 iron = bar != null
                        ? bar[Mathf.Min((int)((z - openBottom) / (openTop - openBottom) * barTexture.height), barTexture.height - 1) * barTexture.width +
                              Mathf.Min((int)(u * barTexture.width), barTexture.width - 1)]
                        : new Color32(60, 56, 52, 255);
                    float rim = Mathf.Abs(u - 0.5f) > 0.36f ? 0.22f : 0.04f;
                    pixels[index] = new Color32(
                        (byte)Mathf.Min(255, iron.r * 0.22f + behind.r * rim),
                        (byte)Mathf.Min(255, iron.g * 0.22f + behind.g * rim),
                        (byte)Mathf.Min(255, iron.b * 0.22f + behind.b * rim), 255);
                }
            }
        }

        private static Color32 Darken(Color32 c, Color32 to, float k) =>
            new((byte)Mathf.Lerp(c.r, to.r, k), (byte)Mathf.Lerp(c.g, to.g, k), (byte)Mathf.Lerp(c.b, to.b, k), 255);

        private Vector2 Slide(Vector2 from, Vector2 step)
        {
            Vector2 p = from;
            var x = new Vector2(p.x + step.x, p.y);
            if (network.Fits(x, bodyRadius)) p = x;
            var y = new Vector2(p.x, p.y + step.y);
            if (network.Fits(y, bodyRadius)) p = y;
            return p;
        }

        // 손 하나를 뻗어 몸을 끈다.
        // 2026-12-04부터 덕트 안의 소리는 07에게 들리지 않는다 (환풍구에 오른 플레이어를 07이 따라오지 못한다).
        // 플레이어에게만 들리고, 07은 들어간 구멍까지 와서 냄새를 맡다가 물러난다 (VentStalker → TemporaryMonsterAI.LoseTrail).
        private void Stroke(Vector2 at, bool hurry)
        {
            Play2D(ProcAudio.DuctHand, hurry ? 0.5f : 0.34f, Random.Range(0.88f, 1.14f));
            if (network.At(at) == VentNetwork.Cell.Grate)
            {
                // 철망이 몸무게에 덜컹인다.
                Play2D(ProcAudio.Rattle, hurry ? 0.32f : 0.2f, Random.Range(1.5f, 1.8f));
            }
            if (Time.time < _nextPop || Random.value > (hurry ? 0.35f : 0.14f)) return;
            // 철판이 우그러지는 소리
            _nextPop = Time.time + 1.2f;
            Play2D(ProcAudio.DuctPop, 0.32f, Random.Range(0.85f, 1.15f));
        }

        #endregion

        #region 도구

        private void Pose(Vector2 position, float angle)
        {
            _body.position = position;
            _body.rotation = angle;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            if (hud == null) yield break;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                hud.SetFade(Mathf.SmoothStep(from, to, t / seconds));
                yield return null;
            }
            hud.SetFade(to);
        }

        private void Play2D(AudioClip clip, float level, float pitch)
        {
            if (AudioHub.Instance != null && clip != null) AudioHub.Instance.Play2D(clip, level * volume, pitch);
        }

        private void Play3D(AudioClip clip, Vector2 at, float level, float pitch)
        {
            if (AudioHub.Instance != null && clip != null) AudioHub.Instance.PlayAt(clip, at, level * volume, pitch, 10f);
        }

        // transform.up이 앞이다.
        private static Vector2 Dir(float angle) => Quaternion.Euler(0f, 0f, angle) * Vector3.up;
        private static float Angle(Vector2 forward) => Vector2.SignedAngle(Vector2.up, forward);

        #endregion
    }
}
