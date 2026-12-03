using Hyunwoo.HumanBodySystem;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Hyunwoo.ClaudeGame
{
    // 손의 피를 써서 미는 바퀴 달린 소품: 환자 이송용 카트(들것)와 휠체어.
    //  · 카트: 손잡이 쪽에서 F를 누르고 있는 동안 정해 둔 자리(주차 지점) 쪽으로 조금씩 민다. 손잡이를 잡은 플레이어도 같이 간다.
    //          손을 떼거나 손의 피가 바닥나면 그 자리에 서고, 다시 누르면 남은 거리부터 민다. 끝까지 밀면 그 자리에 선다.
    //  · 휠체어: F를 한 번 누르면 플레이어가 미는 쪽(상하좌우 가운데 가까운 쪽)으로 굴러가다 선다. 카트보다 빠르고 피가 덜 든다.
    // 둘 다 실제로 움직인 거리만큼만 손의 피를 쓴다. 벽이나 다른 물건에 막혀 움직이지 못하면 피도 쓰지 않는다.
    // 바퀴 소리는 07도 듣는다.
    [DefaultExecutionOrder(60)] // PlayerMove가 FixedUpdate에서 속도를 0으로 둔 다음에 플레이어를 함께 옮긴다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class HandPushable : FacingInteractable
    {
        public enum Style
        {
            [InspectorName("길게 눌러 목표 지점까지 (카트)")] Hold,
            [InspectorName("한 번 눌러 굴리기 (휠체어)")] Shove
        }

        [SerializeField] private Style style = Style.Shove;
        [Tooltip("비우면 씬에서 찾는다")]
        [SerializeField] private HandModule hand;

        [Header("카트: 길게 눌러 목표 지점까지")]
        [Tooltip("다 밀었을 때 카트가 설 자리. 카트는 지금 자리에서 이 지점 쪽으로 곧게 움직인다")]
        [SerializeField] private Transform parkPoint;
        [Tooltip("손잡이(밀기 안내가 뜨는 자리)가 카트 끝에서 떨어진 거리")]
        [SerializeField, Min(0f)] private float handleGap = 0.1f;

        [Header("휠체어: 한 번에 굴러가는 거리")]
        [SerializeField, Min(0.05f)] private float shoveDistance = 0.7f;

        [Header("공통")]
        [Tooltip("움직이는 빠르기 (유닛/초). 휠체어는 밀자마자 이 빠르기로 나가 점점 느려진다")]
        [SerializeField, Min(0.05f)] private float speed = 0.45f;
        [Tooltip("1유닛(2.1m) 움직일 때 손에서 빠지는 피")]
        [SerializeField, Min(0f)] private float bloodPerUnit = 14f;
        [Tooltip("바퀴 소리. 비우면 합성한 소리를 쓴다")]
        [SerializeField] private AudioClip wheelSound;
        [SerializeField, Range(0f, 1.5f)] private float wheelVolume = 0.55f;
        [SerializeField, Range(0.3f, 2f)] private float wheelPitch = 1f;
        [Tooltip("굴러가는 소리를 07이 듣는 반경 (유닛)")]
        [SerializeField, Min(0f)] private float noise = 3f;
        [Tooltip("손에 피가 없어 밀지 못할 때 띄우는 말. 비우면 띄우지 않는다")]
        [SerializeField] private string noBloodMessage = "손에 혈액량이 부족합니다";
        [Tooltip("막는 것으로 보는 층 (벽, 문, 다른 소품)")]
        [SerializeField] private LayerMask blockingMask = (1 << 0) | (1 << 3);
        [Tooltip("카트가 주차 지점에 닿았을 때")]
        [SerializeField] private UnityEvent onParked = new();

        private const float Skin = 0.012f;

        private readonly RaycastHit2D[] _hits = new RaycastHit2D[16];
        private BoxCollider2D _box;
        private ContactFilter2D _filter;
        private PlayerInteractor _pusher;
        private AudioSource _wheels;
        private Vector2 _dir;
        private bool _holding, _parked, _rolling, _blocked;
        private float _ramp, _speedNow, _nextNoise, _nextRefusal;
        private float _rollDistance, _rollTime, _rollDone;

        public bool Parked => _parked;
        public bool Moving => _rolling || (_holding && _speedNow > 0.01f);
        public override bool OpensDoor => true; // E로는 반응하지 않는다
        public override string Prompt => style == Style.Hold ? "길게 눌러 밀기" : "밀기";

        public override bool CanInteract => base.CanInteract && (style == Style.Hold ? parkPoint != null && !_parked : !_rolling);

        // 카트는 주차 지점 반대쪽 끝(손잡이)을 봐야 민다.
        public override Vector2 FocusPoint
        {
            get
            {
                if (style != Style.Hold || parkPoint == null || _box == null) return transform.position;
                Vector2 dir = PushDirection();
                return Center - dir * (HalfLength(dir) + handleGap);
            }
        }

        private Vector2 Center => transform.TransformPoint(_box != null ? _box.offset : Vector2.zero);

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
            _filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = blockingMask };
        }

        private void Start()
        {
            if (hand == null) hand = FindAnyObjectByType<HandModule>();
            _wheels = gameObject.AddComponent<AudioSource>();
            _wheels.playOnAwake = false;
            _wheels.loop = true;
            _wheels.clip = wheelSound != null ? wheelSound : ProcAudio.WheelRoll;
            _wheels.spatialBlend = 1f;
            _wheels.rolloffMode = AudioRolloffMode.Linear;
            _wheels.minDistance = 1f;
            _wheels.maxDistance = 9f;
            _wheels.dopplerLevel = 0f;
            _wheels.volume = 0f;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract) return;
            _pusher = interactor;
            if (hand == null || hand.BloodGauge <= 0.01f)
            {
                Refuse(true);
                return;
            }
            if (style == Style.Hold) BeginHold();
            else BeginShove(interactor);
        }

        #region 카트

        private Vector2 PushDirection()
        {
            Vector2 to = (Vector2)parkPoint.position - Center;
            return to.sqrMagnitude > 0.000001f ? to.normalized : (Vector2)transform.up;
        }

        private float Remaining => parkPoint == null ? 0f : Vector2.Dot((Vector2)parkPoint.position - Center, _dir);

        private void BeginHold()
        {
            _dir = PushDirection();
            if (Remaining <= 0.003f)
            {
                Park();
                return;
            }
            _holding = true;
            _ramp = 0f;
            _blocked = false;
            _pusher.HoldStill(0.15f);
            Play(ProcAudio.Clunk, 0.35f, 0.75f);
        }

        private void Update()
        {
            if (!_holding) return;
            _pusher.HoldStill(0.15f);
            if (PushHeld()) return;
            StopHold();
        }

        private void StopHold()
        {
            _holding = false;
            _speedNow = 0f;
        }

        private void FixedUpdate()
        {
            if (_holding) StepHold(Time.fixedDeltaTime);
            else if (_rolling) StepRoll(Time.fixedDeltaTime);
            UpdateWheels();
        }

        private void StepHold(float dt)
        {
            float remaining = Remaining;
            if (remaining <= 0.003f)
            {
                Park();
                return;
            }

            // 처음 한 뼘은 무겁다.
            _ramp = Mathf.MoveTowards(_ramp, 1f, dt / 0.4f);
            float want = Mathf.Min(speed * Mathf.Lerp(0.3f, 1f, _ramp) * dt, remaining);
            if (bloodPerUnit > 0f) want = Mathf.Min(want, hand.BloodGauge / bloodPerUnit);
            float step = Mathf.Min(Clearance(_dir, want, true), PlayerClearance(_dir, want));
            if (step < 0.0003f)
            {
                if (!_blocked && hand.BloodGauge > 0.01f) Play(ProcAudio.Knock, 0.3f, 0.8f);
                _blocked = true;
                _speedNow = 0f;
                if (hand.BloodGauge <= 0.01f) OutOfBlood();
                return;
            }
            _blocked = false;
            Move(step);
            MovePusher(step, dt);
            _speedNow = step / dt;
            EmitNoise();
            if (hand.BloodGauge <= 0.01f) OutOfBlood();
        }

        // 손에 피가 다 빠졌다. 그 자리에 선다.
        private void OutOfBlood()
        {
            StopHold();
            Refuse(false);
        }

        private void Park()
        {
            StopHold();
            _parked = true;
            Play(ProcAudio.Clunk, 0.6f, 0.62f);
            NoiseBus.Emit(Center, noise);
            onParked.Invoke();
        }

        private void MovePusher(float step, float dt)
        {
            Rigidbody2D body = _pusher != null ? _pusher.Body : null;
            if (body == null) return;
            if (body.bodyType == RigidbodyType2D.Dynamic) body.linearVelocity = _dir * (step / dt);
            else body.MovePosition(body.position + _dir * step);
        }

        private float PlayerClearance(Vector2 dir, float want)
        {
            Rigidbody2D body = _pusher != null ? _pusher.Body : null;
            if (body == null) return want;
            float radius = body.TryGetComponent(out CircleCollider2D circle) ? circle.radius * Mathf.Abs(body.transform.lossyScale.x) : 0.2f;
            int n = Physics2D.CircleCast(body.position, radius * 0.95f, dir, _filter, _hits, want + Skin);
            float best = want;
            for (int i = 0; i < n; i++)
            {
                Collider2D c = _hits[i].collider;
                if (c == null || c.attachedRigidbody == body || c.transform.IsChildOf(transform) || _hits[i].distance <= 0.0001f) continue;
                best = Mathf.Min(best, _hits[i].distance - Skin);
            }
            return Mathf.Max(0f, best);
        }

        #endregion

        #region 휠체어

        private void BeginShove(PlayerInteractor interactor)
        {
            // 플레이어에게서 휠체어 쪽, 상하좌우 가운데 가까운 쪽으로 민다.
            Vector2 away = Center - interactor.Body.position;
            if (away.sqrMagnitude < 0.0001f) away = interactor.transform.up;
            _dir = Mathf.Abs(away.x) >= Mathf.Abs(away.y) ? new Vector2(Mathf.Sign(away.x), 0f) : new Vector2(0f, Mathf.Sign(away.y));

            float distance = shoveDistance;
            if (bloodPerUnit > 0f) distance = Mathf.Min(distance, hand.BloodGauge / bloodPerUnit);
            distance = Mathf.Min(distance, Clearance(_dir, distance, false));
            if (distance < 0.03f)
            {
                // 막혀 있다. 피를 쓰지 않고 덜컹거리기만 한다.
                if (Time.time >= _nextRefusal)
                {
                    _nextRefusal = Time.time + 0.4f;
                    Play(ProcAudio.Knock, 0.32f, 1.15f);
                    NoiseBus.Emit(Center, noise * 0.5f);
                }
                return;
            }
            _rolling = true;
            _rollDistance = distance;
            _rollTime = 0f;
            _rollDone = 0f;
            _pusher.HoldStill(0.25f);
            Play(ProcAudio.Clunk, 0.3f, 1.25f);
            NoiseBus.Emit(Center, noise);
            _nextNoise = Time.time + 0.5f;
        }

        // 밀자마자 가장 빠르고 점점 느려진다.
        private void StepRoll(float dt)
        {
            float duration = 2f * _rollDistance / speed;
            _rollTime += dt;
            float k = Mathf.Clamp01(_rollTime / duration);
            float target = _rollDistance * (1f - (1f - k) * (1f - k));
            float want = target - _rollDone;
            if (bloodPerUnit > 0f) want = Mathf.Min(want, hand.BloodGauge / bloodPerUnit);
            float step = Mathf.Min(want, Clearance(_dir, want, false));
            bool stopped = k >= 1f;
            if (want > 0.0005f && step < want * 0.5f)
            {
                // 굴러가다 무언가에 부딪혔다.
                Play(ProcAudio.Knock, 0.4f, 1.05f);
                NoiseBus.Emit(Center, noise);
                stopped = true;
            }
            if (step > 0f)
            {
                Move(step);
                _rollDone += step;
            }
            _speedNow = step / dt;
            EmitNoise();
            if (!stopped && hand.BloodGauge > 0.01f) return;
            _rolling = false;
            _speedNow = 0f;
        }

        #endregion

        #region 공통

        private void Move(float step)
        {
            transform.position += (Vector3)(_dir * step);
            if (bloodPerUnit > 0f && hand != null) hand.BloodGauge = Mathf.Max(0f, hand.BloodGauge - step * bloodPerUnit);
        }

        // 이 소품의 충돌 상자를 dir로 밀어 봤을 때 걸리지 않고 갈 수 있는 거리
        private float Clearance(Vector2 dir, float want, bool ignorePusher)
        {
            Vector2 size = Vector2.Scale(_box.size, (Vector2)transform.lossyScale) - new Vector2(0.02f, 0.02f);
            int n = Physics2D.BoxCast(Center, size, transform.eulerAngles.z, dir, _filter, _hits, want + Skin);
            float best = want;
            for (int i = 0; i < n; i++)
            {
                Collider2D c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (ignorePusher && _pusher != null && c.attachedRigidbody != null && c.attachedRigidbody == _pusher.Body) continue;
                // 처음부터 맞닿아 있는 것(옆 벽 따위)은 앞을 막지 않는다.
                if (_hits[i].distance <= 0.0001f) continue;
                best = Mathf.Min(best, _hits[i].distance - Skin);
            }
            return Mathf.Max(0f, best);
        }

        private float HalfLength(Vector2 dir)
        {
            Vector2 half = Vector2.Scale(_box.size, (Vector2)transform.lossyScale) * 0.5f;
            return Mathf.Abs(Vector2.Dot(transform.right, dir)) * half.x + Mathf.Abs(Vector2.Dot(transform.up, dir)) * half.y;
        }

        private void EmitNoise()
        {
            if (_speedNow < 0.02f || Time.time < _nextNoise) return;
            _nextNoise = Time.time + 0.6f;
            NoiseBus.Emit(Center, noise);
        }

        private void UpdateWheels()
        {
            if (_wheels == null) return;
            float target = Mathf.Clamp01(_speedNow / Mathf.Max(0.05f, speed)) * wheelVolume;
            _wheels.volume = Mathf.MoveTowards(_wheels.volume, target, Time.fixedDeltaTime * 3f);
            _wheels.pitch = wheelPitch * Mathf.Lerp(0.85f, 1.1f, Mathf.Clamp01(_speedNow / Mathf.Max(0.05f, speed)));
            if (_wheels.volume > 0.001f && !_wheels.isPlaying)
            {
                _wheels.time = Random.Range(0f, _wheels.clip.length * 0.8f);
                _wheels.Play();
            }
            else if (_wheels.volume <= 0.001f && _wheels.isPlaying) _wheels.Stop();
        }

        private void Refuse(bool sound)
        {
            if (Time.time < _nextRefusal) return;
            _nextRefusal = Time.time + 2f;
            if (sound) Play(ProcAudio.Knock, 0.25f, 0.9f);
            if (!string.IsNullOrEmpty(noBloodMessage) && HudOverlay.Instance != null) HudOverlay.Instance.Toast(noBloodMessage, 3f);
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(clip, Center, volume, pitch * Random.Range(0.96f, 1.04f), 12f);
        }

        private static bool PushHeld()
        {
            Keyboard keys = Keyboard.current;
            return keys != null && keys.fKey.isPressed;
        }

        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (style != Style.Hold || parkPoint == null) return;
            Gizmos.color = new Color(0.4f, 1f, 0.5f);
            Gizmos.DrawLine(transform.position, parkPoint.position);
            Gizmos.DrawWireSphere(parkPoint.position, 0.06f);
            if (_box == null) _box = GetComponent<BoxCollider2D>();
            Gizmos.color = new Color(1f, 0.75f, 0.3f);
            Gizmos.DrawWireSphere(FocusPoint, 0.05f);
        }
#endif
    }
}
