using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // JUN의 07(TemporaryMonsterAI)에 소리를 붙인다. 움직임은 건드리지 않고, 하는 짓을 보고 소리만 낸다.
    //  · 걸으면 발소리. 쫓을 때는 크고 보폭이 길고 바닥을 찍는 쿵 소리가 겹쳐 멀리서도 뛰어오는 것이 들린다. 등 뒤로 다가올 때는 작다.
    //  · 눈이 마주치면 발견 소리. 등 뒤에서 덮치거나 다시 찾았을 때도 내지만 6초 안에 또 내지는 않는다.
    //  · 멈춰 서서 귀를 기울이면 냄새 맡는 소리, 숨을 곳을 들여다보면 덜컹, 숨은 플레이어를 찾으면 쾅.
    //  · 놓치고 물러날 때 길게 울부짖는다. 그 밖에 쫓지 않을 때 가끔 그르렁.
    //  · 앞을 막은 문을 밀어 열면 문 부딪히는 소리.
    //  · 거리감 (2026-12-05): 모든 소리가 멀수록 작고 높은 소리가 깎여 둔하게, 벽 너머면 더 먹먹하게 들린다 (DistanceFeel).
    //    귀에 피가 가득해도 멀리 있는 07은 멀게 들린다. 귀의 피는 들리는 끝 거리만 늘린다.
    // 계속 나는 숨소리는 자식 LoudPlace(ProcLoop)가 낸다 (거리감은 MonsterBreathDistance). 값은 EventTuning의 '07 소리' (HospitalFlow가 넣어 준다).
    [RequireComponent(typeof(TemporaryMonsterAI))]
    public sealed class MonsterSounds : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float stride = 0.8f;
        [Tooltip("소리를 가리는 벽 (벽 타일맵·닫힌 문). 비워 두면 벽 너머도 그대로 들린다")]
        [SerializeField] private LayerMask wallMask = 1 << 3;

        public EnemySoundTuning Tuning { get; set; }
        public DistanceFeel Feel => T.distance;
        public float BreathRolloff => T.breathRolloff;
        public int WallMask => wallMask;

        private static EnemySoundTuning _fallback;
        private TemporaryMonsterAI _ai;
        private readonly List<RaycastDoor2D> _closedNear = new();
        private Vector3 _last;
        private float _walked;
        private float _nextGrowl;
        private float _nextSpotted;

        private EnemySoundTuning T => Tuning ?? (_fallback ??= new EnemySoundTuning());

        private void Awake() => _ai = GetComponent<TemporaryMonsterAI>();

        private void OnEnable()
        {
            _last = transform.position;
            _walked = 0f;
            _closedNear.Clear();
            _nextGrowl = Time.time + Random.Range(T.growlEvery.x, T.growlEvery.y) * 0.5f;
            _ai.StateChanged += OnStateChanged;
            _ai.Listening += OnListening;
            _ai.SpotChecked += OnSpotChecked;
            _ai.Found += OnFound;
            _ai.GaveUp += OnGaveUp;
        }

        private void OnDisable()
        {
            _ai.StateChanged -= OnStateChanged;
            _ai.Listening -= OnListening;
            _ai.SpotChecked -= OnSpotChecked;
            _ai.Found -= OnFound;
            _ai.GaveUp -= OnGaveUp;
        }

        private void Update()
        {
            // 잡히는 장면 동안은 시간이 멈춘다.
            if (Time.deltaTime <= 0f) return;
            AudioHub hub = AudioHub.Instance;
            if (hub == null) return;
            Vector2 at = transform.position;
            TemporaryMonsterAI.State state = _ai.CurrentState;

            Steps(hub, at, state);
            bool quiet = state is TemporaryMonsterAI.State.Chase or TemporaryMonsterAI.State.Notice or TemporaryMonsterAI.State.Stalk;
            if (!quiet && Time.time >= _nextGrowl)
            {
                _nextGrowl = Time.time + Random.Range(T.growlEvery.x, T.growlEvery.y);
                Vector2 ear = hub.Listener != null ? (Vector2)hub.Listener.position : at;
                if (T.distance.Shape(at, ear, 22f, wallMask, out float gain, out float cutoff))
                    hub.PlayShaped(ProcAudio.Growl, at, Random.Range(0.55f, 0.85f) * gain, Random.Range(0.86f, 1.04f), cutoff);
            }
            Doors(at);
        }

        private void OnStateChanged(TemporaryMonsterAI.State before, TemporaryMonsterAI.State now)
        {
            Vector2 at = transform.position;
            if (now == TemporaryMonsterAI.State.Notice)
            {
                _nextSpotted = Time.time + 6f;
                T.spotted.PlayFar(ProcAudio.Spotted, at, T.distance, wallMask, 0.05f, LoudCall);
            }
            else if (now == TemporaryMonsterAI.State.Chase && before != TemporaryMonsterAI.State.Notice && Time.time >= _nextSpotted)
            {
                _nextSpotted = Time.time + 6f;
                T.spotted.PlayFar(ProcAudio.Spotted, at, T.distance, wallMask, 0.05f, LoudCall);
            }
        }

        private void OnListening()
        {
            T.sniff.PlayFar(ProcAudio.Sniff, transform.position, T.distance, wallMask, 0.06f);
            // 냄새를 맡는 동안은 그르렁거리지 않는다.
            _nextGrowl = Mathf.Max(_nextGrowl, Time.time + 3f);
        }

        private void OnSpotChecked(HidingSpot2D spot)
        {
            if (spot != null) T.spotRattle.PlayFar(ProcAudio.Rattle, spot.transform.position, T.distance, wallMask, 0.05f);
        }

        private void OnFound(HidingSpot2D spot)
        {
            Vector2 at = spot != null ? (Vector2)spot.transform.position : (Vector2)transform.position;
            T.spotSlam.PlayFar(ProcAudio.Slam, at, T.distance, wallMask, 0.04f, LoudCall);
        }

        private void OnGaveUp()
        {
            T.giveUp.PlayFar(ProcAudio.Roar, transform.position, T.distance, wallMask, 0.04f, LoudCall);
            _nextGrowl = Time.time + Random.Range(T.growlEvery.x, T.growlEvery.y);
        }

        private void Steps(AudioHub hub, Vector2 at, TemporaryMonsterAI.State state)
        {
            float moved = Vector2.Distance(at, _last);
            _last = at;
            // 다른 자리로 옮겨진 것은 걸음이 아니다.
            if (moved > 1f || moved < 0.0001f) return;
            bool chasing = state == TemporaryMonsterAI.State.Chase;
            // 소리 난 곳으로 확인하러 갈 때도 걷지 않고 달려간다.
            bool rushing = chasing || state == TemporaryMonsterAI.State.Investigate;
            _walked += moved;
            if (_walked < (chasing ? stride * 1.35f : stride)) return;
            _walked = 0f;
            if (T.stepVolume <= 0f) return;
            float volume = T.stepVolume * (chasing ? 1.8f : rushing ? 1.3f : state == TemporaryMonsterAI.State.Stalk ? 0.75f : 1f);

            // 거리에 따른 크기와 둔해짐은 거리감(DistanceFeel)이 정한다: 거리가 두 배면 절반 가까이로 작아지고,
            // 멀수록 높은 소리가 깎여 쿵쿵 낮게만 들리고, 벽 너머면 더 작고 먹먹하다. 걷는 발소리는 더 빨리 작아지고,
            // 뛰어오는 쿵 소리는 멀리까지 간다. 가까우면 더 크게 내고 낮은 울림을 겹쳐 '바로 옆이다'를 알게 한다.
            // 들리는 끝 거리는 귀의 피로 달라진다. 유니티의 거리 감쇠는 끄고(AudioHub.PlayShaped) 좌우 방향감만 쓴다.
            Vector2 ear = hub.Listener != null ? (Vector2)hub.Listener.position : at;
            float distance = Vector2.Distance(at, ear);
            float walkRange = Mathf.Max(1f, T.stepRange), runRange = Mathf.Max(walkRange, T.runRange);
            float range = (chasing ? runRange : rushing ? Mathf.Lerp(walkRange, runRange, 0.5f) : walkRange) * EarReach();
            if (!T.distance.Shape(at, ear, range, wallMask, out float far, out float cutoff, rushing ? 1f : WalkRolloff)) return;
            float near = T.stepNearRange > 0f ? Mathf.Clamp01(1f - distance / T.stepNearRange) : 0f;
            float gain = far * (1f + T.stepNearBoost * near * near);
            hub.PlayShaped(ProcAudio.MonsterStep, at, Mathf.Min(1f, volume * gain), Random.Range(0.82f, 0.98f), cutoff);
            if (near > 0f)
                hub.PlayShaped(ProcAudio.MonsterStep, at, Mathf.Min(1f, volume * near * near * 0.9f), Random.Range(0.5f, 0.58f), cutoff);
            // 뛰어올 때는 바닥을 세게 찍는 쿵 소리를 겹친다. 멀리서도 (높은 소리가 깎인 채) 낮게 울린다.
            if (rushing && T.runVolume > 0f)
                hub.PlayShaped(ProcAudio.MonsterRun, at, Mathf.Min(1f, T.runVolume * (chasing ? 1f : 0.6f) * Mathf.Pow(far, 0.7f)),
                    Random.Range(0.9f, 1.08f), cutoff);
        }

        // 걷는 발소리는 거리에 따라 더 빨리 작아진다 (조용히 걷는 소리는 멀리 가지 않는다).
        private const float WalkRolloff = 1.25f;
        // 울부짖음·발견 소리·사물함을 쾅 치는 소리는 큰 소리라 멀리까지 간다.
        private const float LoudCall = 0.75f;
        private EarModule _ear;
        private bool _earLooked;

        // 귀의 피 0: 들리는 거리 55%, 가득: 125%
        private float EarReach()
        {
            if (!_earLooked)
            {
                _earLooked = true;
                _ear = FindFirstObjectByType<EarModule>(FindObjectsInactive.Include);
            }
            return _ear != null ? Mathf.Lerp(0.55f, 1.25f, Mathf.Clamp01(_ear.BloodGaugeRatio)) : 1f;
        }

        // 가까이 있던 닫힌 문이 열리기 시작하면 07이 민 것이다.
        private void Doors(Vector2 at)
        {
            for (int i = _closedNear.Count - 1; i >= 0; i--)
            {
                RaycastDoor2D door = _closedNear[i];
                if (door == null)
                {
                    _closedNear.RemoveAt(i);
                    continue;
                }
                if (!door.IsClosed && door.TargetOpen)
                {
                    T.doorBang.PlayFar(ProcAudio.DoorBang, door.InteractionPosition, T.distance, wallMask);
                    _closedNear.RemoveAt(i);
                }
                else if (Vector2.Distance(door.InteractionPosition, at) > 1.2f) _closedNear.RemoveAt(i);
            }
            foreach (RaycastDoor2D door in RaycastDoor2D.Active)
            {
                if (door == null || !door.IsClosed || door.gameObject.scene != gameObject.scene) continue;
                if (Vector2.Distance(door.InteractionPosition, at) > 0.9f || _closedNear.Contains(door)) continue;
                _closedNear.Add(door);
            }
        }
    }
}
