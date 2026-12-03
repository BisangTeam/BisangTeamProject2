using System;
using System.Collections;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Hyunwoo.ClaudeGame
{
    // 환풍구 안에서 엎드려 기어간다. Map Player에 붙는다.
    //  · 다리가 아니라 손으로 몸을 끌고 간다. 손에 피가 있어야 앞으로 간다. 피가 적을수록 느리고, 기어간 거리만큼 손의 피가 빠진다.
    //    피가 바닥나면 꼼짝 못 하고 "손에 혈액량이 부족합니다"가 뜬다.
    //  · 손을 한 번 뻗어 끌 때마다 철판을 짚는 소리가 나고, 아래층의 07이 그 소리를 듣는다.
    //    서두르면(달리기 키) 빠르지만 소리가 크고 피가 더 든다. 철망 위를 지나면 철망이 덜컹거려 더 크게 들린다.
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
        [SerializeField, Min(0.05f)] private float crawlSpeed = 0.62f;
        [SerializeField, Min(0.05f)] private float hurrySpeed = 0.95f;
        [SerializeField, Range(0.1f, 1f)] private float backSpeed = 0.5f;
        [SerializeField, Min(10f)] private float turnSpeed = 110f;
        [SerializeField, Range(0.05f, 0.22f)] private float bodyRadius = 0.13f;
        [Tooltip("손을 한 번 뻗어 끄는 거리 (유닛)")]
        [SerializeField, Min(0.05f)] private float strokeLength = 0.26f;
        [Tooltip("1유닛(2.1m) 기어갈 때 손에서 빠지는 피")]
        [SerializeField, Min(0f)] private float bloodPerUnit = 6f;
        [SerializeField, Min(1f)] private float hurryBloodMultiplier = 1.8f;
        [Tooltip("손의 피가 이만큼 이상이면 제 빠르기로 긴다. 적으면 그만큼 느려진다")]
        [SerializeField, Min(1f)] private float fullSpeedBlood = 30f;
        [SerializeField] private string noBloodMessage = "손에 혈액량이 부족합니다";

        [Header("소리 (07이 듣는 반경, 유닛)")]
        [SerializeField, Min(0f)] private float strokeNoise = 2.4f;
        [SerializeField, Min(0f)] private float hurryNoise = 4.6f;
        [SerializeField, Min(0f)] private float grateNoise = 3.6f;
        [SerializeField, Range(0f, 1.5f)] private float volume = 0.7f;

        [Header("화면")]
        [SerializeField, Range(40f, 110f)] private float insideFieldOfView = 74f;
        [Tooltip("처음 들어갔을 때 한 번 띄우는 구역 이름")]
        [SerializeField] private string areaTitle = "환풍구";

        private Rigidbody2D _body;
        private bool[] _pausedWas;
        private float _speed, _stroke, _nextRefusal, _nextPop;
        private bool _titled;

        public static bool Inside { get; private set; }
        public static VentCrawler Instance { get; private set; }

        public bool Busy { get; private set; }
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public Vector2 Forward => Dir(_body != null ? _body.rotation : transform.eulerAngles.z);
        public bool Crawling => Inside && _speed > 0.05f;
        public VentMouth EnteredFrom { get; private set; }
        public float EnteredAt { get; private set; } = float.NegativeInfinity;
        public VentNetwork Network => network;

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
            if (Inside) LeaveState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
                float k = Smooth(t / 0.35f);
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
            EnteredAt = Time.time;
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
            }
            Busy = false;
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

        // 07이 철망이나 구멍으로 끌어내린다. 화면이 번쩍 흔들리고 아래 방 그 자리에 떨어진다. 그 다음은 caught가 맡는다 (잡히는 장면).
        public bool PullDown(Vector2 at, float facing, Action caught)
        {
            if (!Inside || Busy) return false;
            StopAllCoroutines();
            StartCoroutine(PullRoutine(at, facing, caught));
            return true;
        }

        private IEnumerator PullRoutine(Vector2 at, float facing, Action caught)
        {
            Busy = true;
            _speed = 0f;
            Play2D(ProcAudio.ShutterSlam, 0.9f, 1.15f);
            Play2D(ProcAudio.DuctPop, 0.7f, 0.7f);
            for (float t = 0f; t < 0.28f; t += Time.deltaTime)
            {
                if (network != null) network.Bob = Random.Range(-0.06f, 0.06f);
                if (hud != null) hud.SetFade(Mathf.Clamp01(t / 0.28f));
                yield return null;
            }
            if (hud != null) hud.SetFade(1f);
            LeaveState();
            Pose(at, facing);
            Freeze(false);
            Busy = false;
            if (hud != null) hud.SetFade(0f);
            caught?.Invoke();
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
            if (move != null) move.CanMove = !frozen;
            if (interactor != null) interactor.enabled = !frozen;
            if (pauseInside == null) return;
            if (frozen)
            {
                _pausedWas = new bool[pauseInside.Length];
                for (int i = 0; i < pauseInside.Length; i++)
                {
                    if (pauseInside[i] == null) continue;
                    _pausedWas[i] = pauseInside[i].enabled;
                    pauseInside[i].enabled = false;
                }
                return;
            }
            for (int i = 0; i < pauseInside.Length; i++)
                if (pauseInside[i] != null) pauseInside[i].enabled = _pausedWas == null || i >= _pausedWas.Length || _pausedWas[i];
        }

        private void SetColliders(bool on)
        {
            if (bodyCollider != null) bodyCollider.enabled = on;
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
            if (!Inside || Busy || network == null) return;
            if (Time.timeScale <= 0f || RaycastPaperView.IsReading) return;
            float dt = Time.deltaTime;

            float angle = _body.rotation - (move != null ? move.TurnDir : 0f) * turnSpeed * dt;
            Vector2 input = move != null ? move.MoveDir : Vector2.zero;
            bool wants = input.sqrMagnitude > 0.01f;
            bool hurry = wants && move != null && move.SprintHeld && input.y > 0.1f;

            float blood = hand != null ? hand.BloodGauge : fullSpeedBlood;
            float target = 0f;
            if (wants && blood > 0.01f)
                target = (hurry ? hurrySpeed : crawlSpeed) * Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(blood / fullSpeedBlood));
            else if (wants) Refuse();
            _speed = Mathf.MoveTowards(_speed, target, dt * 2.6f);

            // 손을 뻗어 끌 때 몸이 앞으로 쏠리고, 다음 손을 뻗는 동안은 거의 멈춘다.
            float pull = 0.3f + 0.7f * Mathf.Pow(Mathf.Sin(Mathf.PI * _stroke), 2f);
            Vector2 forward = Dir(angle);
            var right = new Vector2(forward.y, -forward.x);
            var local = new Vector2(input.x * 0.45f, input.y < 0f ? input.y * backSpeed : input.y);
            if (local.sqrMagnitude > 1f) local.Normalize();
            Vector2 step = (right * local.x + forward * local.y) * (_speed * pull * dt);

            Vector2 from = _body.position;
            Vector2 to = Slide(from, step);
            float moved = (to - from).magnitude;
            if (moved > 0f)
            {
                _stroke += moved / strokeLength;
                while (_stroke >= 1f)
                {
                    _stroke -= 1f;
                    Stroke(to, hurry);
                }
                if (hand != null && bloodPerUnit > 0f)
                    hand.BloodGauge = Mathf.Max(0f, hand.BloodGauge - moved * bloodPerUnit * (hurry ? hurryBloodMultiplier : 1f));
            }
            else if (wants && _speed > 0.05f && step.sqrMagnitude > 0f) _speed *= 0.5f; // 벽에 머리를 박았다

            float sway = Mathf.Clamp01(_speed / crawlSpeed);
            network.Bob = (hurry ? 0.02f : 0.013f) * Mathf.Sin(2f * Mathf.PI * _stroke) * sway;
            Pose(to, angle);

            // 방으로 내려가는 구멍
            VentMouth mouth = network.NearestMouth(to, 0.42f);
            if (mouth == null || hud == null) return;
            hud.OfferPrompt("F  환풍구에서 나가기");
            Keyboard keys = Keyboard.current;
            if (keys != null && (keys.fKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame)) StartCoroutine(ExitRoutine(mouth));
        }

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
        private void Stroke(Vector2 at, bool hurry)
        {
            Play2D(ProcAudio.DuctHand, hurry ? 0.5f : 0.34f, Random.Range(0.88f, 1.14f));
            float radius = hurry ? hurryNoise : strokeNoise;
            Vector2 heardAt = at;
            if (network.At(at) == VentNetwork.Cell.Grate && network.NearestGrate(at, network.CellSize, out Vector2 grate))
            {
                // 철망이 몸무게에 덜컹인다. 아래 방에서는 그 철망 자리에서 소리가 난다.
                radius = Mathf.Max(radius, grateNoise);
                heardAt = grate;
                Play2D(ProcAudio.Rattle, hurry ? 0.32f : 0.2f, Random.Range(1.5f, 1.8f));
            }
            NoiseBus.Emit(heardAt, radius);
            if (Time.time < _nextPop || Random.value > (hurry ? 0.35f : 0.14f)) return;
            // 철판이 우그러지는 소리. 꽤 멀리까지 울린다.
            _nextPop = Time.time + 1.2f;
            Play2D(ProcAudio.DuctPop, 0.32f, Random.Range(0.85f, 1.15f));
            NoiseBus.Emit(heardAt, radius + 1.4f);
        }

        private void Refuse()
        {
            if (Time.time < _nextRefusal) return;
            _nextRefusal = Time.time + 3.5f;
            if (hud != null && !string.IsNullOrEmpty(noBloodMessage)) hud.Toast(noBloodMessage, 3f);
            // 힘없이 철판만 긁는다.
            Play2D(ProcAudio.DuctHand, 0.14f, 0.78f);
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
                hud.SetFade(Mathf.Lerp(from, to, Smooth(t / seconds)));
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
        private static Vector2 Dir(float angle)
        {
            float r = angle * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(r), Mathf.Cos(r));
        }

        private static float Angle(Vector2 forward) => Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 90f;
        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        #endregion
    }
}
