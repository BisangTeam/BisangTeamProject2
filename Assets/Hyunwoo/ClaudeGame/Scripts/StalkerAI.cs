using System;
using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.AI;

namespace Hyunwoo.ClaudeGame
{
    // 07의 행동. 배회 → 소리 추적 → 추격 → 수색을 오간다.
    // 직접 마주치는 시간보다 '어딘가에 있다'는 시간이 길도록, 놓치면 금방 포기하고
    // 가끔 플레이어 근처의 보이지 않는 곳을 지나간다.
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class StalkerAI : MonoBehaviour
    {
        public enum Mode
        {
            Dormant,
            Wander,
            Investigate,
            Chase,
            Search,
            Passive
        }

        [SerializeField] private Transform player;
        [SerializeField] private HidingController2D hiding;
        [Tooltip("Heartbeat와 HidingController2D가 참조하는 기존 컴포넌트. 직접 쫓지는 않게 꺼 둔다.")]
        [SerializeField] private MonsterChase2D legacyChase;
        [SerializeField] private LayerMask wallMask;
        [SerializeField] private Transform waypointRoot;

        // RealHyunzun_Main에서는 아래 값 대신 EventTuning 에셋의 '07 움직임과 감각'을 쓴다 (HospitalFlow가 넣어 준다).
        [Header("속도 (Main 씬은 EventTuning 에셋 값을 쓴다)")]
        [SerializeField, Min(0.1f)] private float wanderSpeed = 1.05f;
        [SerializeField, Min(0.1f)] private float investigateSpeed = 1.6f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 2.15f;

        [Header("감각")]
        [SerializeField, Min(0.5f)] private float sightRange = 6.5f;
        [SerializeField, Range(30f, 360f)] private float sightAngle = 130f;
        [SerializeField, Min(0f)] private float closeSense = 1.2f;
        [SerializeField, Min(0f)] private float hearing = 1f;

        [Header("추격과 수색")]
        [SerializeField, Min(0.1f)] private float catchDistance = 0.42f;
        [SerializeField, Min(0.1f)] private float loseSightTime = 3.2f;
        [SerializeField, Min(1f)] private float searchTime = 10f;
        [SerializeField, Min(5f)] private float chaseGiveUp = 30f;

        [Header("압박")]
        [SerializeField] private Vector2 stalkEvery = new(45f, 80f);

        [Header("소리")]
        [Tooltip("돌아다니다 가끔 그르렁거리는 간격(초)")]
        [SerializeField] private Vector2 growlEvery = new(16f, 32f);
        [SerializeField, Range(0f, 1f)] private float pauseChance = 0.4f;

        private NavMeshAgent _agent;
        private Transform[] _points = Array.Empty<Transform>();
        private Mode _mode = Mode.Dormant;
        private Vector2 _lastSeen;
        private Vector2 _searchCenter;
        private Vector2 _facing = Vector2.down;
        private float _lostFor;
        private float _repathAt;
        private float _pauseUntil;
        private float _nextStalk;
        private float _graceUntil;
        private float _searchUntil;
        private float _chaseStarted;
        private float _stride;
        private float _lookSwing;
        private float _nextGrowl;
        private float _nextSpotted;
        private bool _sawHide;
        private bool _wasHidden;
        private bool _seesPrevious;
        private bool _pausedHere;
        private Transform _lastPoint;
        private readonly Queue<Vector2> _route = new();
        private Action _routeDone;
        private bool _onRoute;

        public Mode Current => _mode;
        public bool SeesPlayer { get; private set; }
        public Vector2 Facing => _facing;
        public float SpeedScale { get; set; } = 1f;
        public float SenseScale { get; set; } = 1f;
        // 플레이어가 잠긴 안전실 안에 있으면 보이지도 잡히지도 않는다.
        public bool PlayerSheltered { get; set; }
        // 배회 지점 거르기: 다른 층이거나 불이 켜진 곳은 감독이 막는다.
        public Func<Vector2, bool> AllowPoint { get; set; }
        public float DistanceToPlayer => player != null ? Vector2.Distance(transform.position, player.position) : float.PositiveInfinity;

        // 넣어 주면 인스펙터 값 대신 이것을 읽는다. 에셋 안의 값을 그대로 가리키므로 플레이 중에 바꿔도 바로 반영된다.
        public MonsterTuning Tuning { get; set; }

        private float WanderSpeed => Tuning != null ? Tuning.wanderSpeed : wanderSpeed;
        private float InvestigateSpeed => Tuning != null ? Tuning.investigateSpeed : investigateSpeed;
        private float ChaseSpeed => Tuning != null ? Tuning.chaseSpeed : chaseSpeed;
        private float SightRange => Tuning != null ? Tuning.sightRange : sightRange;
        private float SightAngle => Tuning != null ? Tuning.sightAngle : sightAngle;
        private float CloseSense => Tuning != null ? Tuning.closeSense : closeSense;
        private float Hearing => Tuning != null ? Tuning.hearing : hearing;
        private float CatchDistance => Tuning != null ? Tuning.catchDistance : catchDistance;
        private float LoseSightTime => Tuning != null ? Tuning.loseSightTime : loseSightTime;
        private float SearchTime => Tuning != null ? Tuning.searchTime : searchTime;
        private float ChaseGiveUp => Tuning != null ? Tuning.chaseGiveUp : chaseGiveUp;
        private Vector2 StalkEvery => Tuning != null ? Tuning.stalkEvery : stalkEvery;
        private Vector2 GrowlEvery => Tuning != null ? Tuning.growlEvery : growlEvery;
        private float PauseChance => Tuning != null ? Tuning.pauseChance : pauseChance;

        public event Action Caught;
        public event Action<Mode> ModeChanged;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            if (legacyChase != null) legacyChase.enabled = false;
            if (waypointRoot != null)
            {
                _points = new Transform[waypointRoot.childCount];
                for (int i = 0; i < _points.Length; i++) _points[i] = waypointRoot.GetChild(i);
            }
        }

        private void OnEnable() => NoiseBus.Heard += OnNoise;
        private void OnDisable() => NoiseBus.Heard -= OnNoise;

        #region 외부 제어

        public void Activate(Vector2 at, float grace)
        {
            gameObject.SetActive(true);
            if (legacyChase != null) legacyChase.enabled = false;
            Warp(at);
            _route.Clear();
            _routeDone = null;
            _onRoute = false;
            _graceUntil = Time.time + grace;
            _nextStalk = Time.time + UnityEngine.Random.Range(StalkEvery.x, StalkEvery.y);
            _nextGrowl = Time.time + UnityEngine.Random.Range(GrowlEvery.x, GrowlEvery.y) * 0.5f;
            SetMode(Mode.Wander);
            PickWander(false);
        }

        // 연출 감독이 07을 꺼 둔 채 시작하면 Awake 전에 불릴 수 있다.
        private NavMeshAgent Agent => _agent != null ? _agent : _agent = GetComponent<NavMeshAgent>();

        public void Sleep()
        {
            _ = Agent;
            SetMode(Mode.Dormant);
            if (_agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;
        }

        public bool Warp(Vector2 at)
        {
            Agent.enabled = true;
            if (!NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"07을 {at} 근처 NavMesh에 놓을 수 없습니다.", this);
                transform.position = at;
                return false;
            }
            _agent.Warp(hit.position);
            _agent.ResetPath();
            return true;
        }

        // 연출용: 쫓지 않고 지정한 곳으로 걷거나 멈춰 선다.
        public void Stroll(Vector2 to, float speed)
        {
            _ = Agent;
            SetMode(Mode.Passive);
            if (!_agent.enabled || !_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            _agent.speed = speed;
            _agent.SetDestination(to);
        }

        public void Hold()
        {
            _ = Agent;
            SetMode(Mode.Passive);
            if (_agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;
        }

        // 정해 둔 길을 따라 걷는다. 걷는 동안에도 보고 듣는다. 쫓기 시작하면 길은 버린다.
        public void FollowRoute(IEnumerable<Vector2> points, Action finished = null)
        {
            gameObject.SetActive(true);
            _route.Clear();
            foreach (Vector2 point in points) _route.Enqueue(point);
            _routeDone = finished;
            _onRoute = true;
            _graceUntil = 0f;
            SetMode(Mode.Wander);
            NextRoutePoint();
        }

        private void NextRoutePoint()
        {
            if (_route.Count > 0)
            {
                Go(_route.Dequeue(), WanderSpeed);
                return;
            }
            _onRoute = false;
            Action done = _routeDone;
            _routeDone = null;
            done?.Invoke();
        }

        public void Investigate(Vector2 at)
        {
            if (_mode is Mode.Dormant or Mode.Passive) return;
            _searchCenter = at;
            SetMode(Mode.Investigate);
            Go(at, InvestigateSpeed);
        }

        #endregion

        private void Update()
        {
            if (_mode == Mode.Dormant || !_agent.enabled || !_agent.isOnNavMesh) return;

            UpdateFacing();
            UpdateFootsteps();
            UpdateGrowl();
            OpenDoorsAhead();
            if (_mode == Mode.Passive) return;

            TrackHiding();
            bool sees = Time.time >= _graceUntil && CanSeePlayer();
            SeesPlayer = sees;
            if (sees)
            {
                _lastSeen = player.position;
                _lostFor = 0f;
                if (_mode != Mode.Chase) StartChase();
            }
            _seesPrevious = sees;

            switch (_mode)
            {
                case Mode.Wander: UpdateWander(); break;
                case Mode.Investigate: UpdateInvestigate(); break;
                case Mode.Chase: UpdateChase(sees); break;
                case Mode.Search: UpdateSearch(); break;
            }

            TryCatch();
        }

        private void UpdateWander()
        {
            _agent.speed = WanderSpeed * SpeedScale;
            if (!Reached()) return;
            if (_onRoute)
            {
                NextRoutePoint();
                return;
            }
            if (Time.time < _pauseUntil)
            {
                LookAround(0.5f);
                return;
            }
            if (!_pausedHere && UnityEngine.Random.value < PauseChance)
            {
                _pausedHere = true;
                _pauseUntil = Time.time + UnityEngine.Random.Range(1.5f, 4f);
                return;
            }
            _pausedHere = false;
            bool stalk = Time.time >= _nextStalk;
            if (stalk) _nextStalk = Time.time + UnityEngine.Random.Range(StalkEvery.x, StalkEvery.y);
            PickWander(stalk);
        }

        private void UpdateInvestigate()
        {
            _agent.speed = InvestigateSpeed * SpeedScale;
            if (Reached()) StartSearch(_searchCenter);
        }

        private void UpdateChase(bool sees)
        {
            _agent.speed = ChaseSpeed * SpeedScale;
            if (sees)
            {
                if (Time.time >= _repathAt)
                {
                    _repathAt = Time.time + 0.15f;
                    Go(_lastSeen, ChaseSpeed);
                }
                return;
            }

            _lostFor += Time.deltaTime;
            if (Time.time >= _repathAt)
            {
                _repathAt = Time.time + 0.3f;
                Go(_lastSeen, ChaseSpeed);
            }

            bool tooLong = Time.time - _chaseStarted > ChaseGiveUp;
            if (tooLong)
            {
                // 오래 쫓았는데 놓쳤다면 멀리 물러나서 다시 배회한다.
                SetMode(Mode.Wander);
                PickFar();
                return;
            }
            if (_lostFor > LoseSightTime || Reached()) StartSearch(_lastSeen);
        }

        private void UpdateSearch()
        {
            _agent.speed = InvestigateSpeed * 0.8f * SpeedScale;
            if (Time.time > _searchUntil)
            {
                SetMode(Mode.Wander);
                PickFar();
                return;
            }
            if (!Reached()) return;
            if (Time.time < _pauseUntil)
            {
                LookAround(1.4f);
                return;
            }
            if (UnityEngine.Random.value < 0.5f) _pauseUntil = Time.time + UnityEngine.Random.Range(0.8f, 2f);
            Vector2 random = _searchCenter + UnityEngine.Random.insideUnitCircle * 3f;
            if (NavMesh.SamplePosition(random, out NavMeshHit hit, 1.2f, NavMesh.AllAreas))
                Go(hit.position, InvestigateSpeed * 0.8f);
        }

        private void StartChase()
        {
            _route.Clear();
            _routeDone = null;
            _onRoute = false;
            _chaseStarted = Time.time;
            _repathAt = 0f;
            // 들켰다는 걸 소리로 먼저 알려 준다. 잠깐 놓쳤다 다시 본 것까지 매번 울리지는 않는다.
            if (AudioHub.Instance != null && Time.time >= _nextSpotted)
            {
                _nextSpotted = Time.time + 8f;
                if (Tuning != null) Tuning.spotted.PlayAt(ProcAudio.Spotted, transform.position, 0.05f);
                else AudioHub.Instance.PlayAt(ProcAudio.Spotted, transform.position, 1f, UnityEngine.Random.Range(0.92f, 1.02f), 30f);
            }
            SetMode(Mode.Chase);
        }

        private void StartSearch(Vector2 center)
        {
            _searchCenter = center;
            _searchUntil = Time.time + SearchTime;
            _pauseUntil = Time.time + UnityEngine.Random.Range(0.8f, 1.6f);
            SetMode(Mode.Search);
        }

        private void PickWander(bool stalk)
        {
            if (_points.Length == 0) return;
            Transform choice = stalk ? StalkPoint() : null;
            if (choice == null)
            {
                for (int tries = 0; tries < 8; tries++)
                {
                    Transform candidate = _points[UnityEngine.Random.Range(0, _points.Length)];
                    float distance = Vector2.Distance(candidate.position, transform.position);
                    if (candidate == _lastPoint || distance < 3f || !Allowed(candidate)) continue;
                    choice = candidate;
                    break;
                }
            }
            if (choice == null) choice = AnyAllowed();
            if (choice == null) return;
            _lastPoint = choice;
            Go(choice.position, WanderSpeed);
        }

        private void PickFar()
        {
            Transform far = null;
            float best = -1f;
            foreach (Transform point in _points)
            {
                if (!Allowed(point)) continue;
                float distance = Vector2.Distance(point.position, player.position) + UnityEngine.Random.Range(0f, 3f);
                if (distance <= best) continue;
                best = distance;
                far = point;
            }
            if (far == null) return;
            _lastPoint = far;
            Go(far.position, WanderSpeed);
        }

        // 플레이어에게서 보이지 않는, 가까운 배회 지점
        private Transform StalkPoint()
        {
            Transform best = null;
            float bestScore = float.MaxValue;
            foreach (Transform point in _points)
            {
                float distance = Vector2.Distance(point.position, player.position);
                if (distance < 3.5f || distance > 10f || !Allowed(point)) continue;
                if (!Physics2D.Linecast(point.position, player.position, wallMask)) continue;
                float score = distance + UnityEngine.Random.Range(0f, 2.5f);
                if (score >= bestScore) continue;
                bestScore = score;
                best = point;
            }
            return best;
        }

        private bool Allowed(Transform point) => AllowPoint == null || AllowPoint(point.position);

        private Transform AnyAllowed()
        {
            int start = UnityEngine.Random.Range(0, Mathf.Max(1, _points.Length));
            for (int i = 0; i < _points.Length; i++)
            {
                Transform point = _points[(start + i) % _points.Length];
                if (Allowed(point)) return point;
            }
            return null;
        }

        private void Go(Vector2 at, float speed)
        {
            if (!_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            _agent.speed = speed * SpeedScale;
            if (NavMesh.SamplePosition(at, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);
        }

        private bool Reached() =>
            !_agent.pathPending && (!_agent.hasPath || _agent.remainingDistance <= 0.25f);

        private void OnNoise(Vector2 position, float radius)
        {
            if (_mode is Mode.Dormant or Mode.Passive || Time.time < _graceUntil) return;
            if (_mode == Mode.Chase && SeesPlayer) return;
            if (Vector2.Distance(transform.position, position) > radius * Hearing * SenseScale) return;
            Investigate(position);
        }

        private void TrackHiding()
        {
            bool hidden = hiding != null && hiding.IsHidden;
            if (hidden && !_wasHidden) _sawHide = _mode == Mode.Chase && _seesPrevious;
            if (!hidden) _sawHide = false;
            _wasHidden = hidden;
        }

        private bool CanSeePlayer()
        {
            if (player == null || PlayerSheltered) return false;
            bool hidden = hiding != null && hiding.IsHidden;
            if (hidden && !_sawHide) return false;

            Vector2 offset = (Vector2)player.position - (Vector2)transform.position;
            float distance = offset.magnitude;
            if (distance > SightRange * SenseScale) return false;
            if (!hidden && distance > CloseSense && Vector2.Angle(_facing, offset) > SightAngle * 0.5f) return false;
            return !Physics2D.Linecast(transform.position, player.position, wallMask);
        }

        private void TryCatch()
        {
            if (Time.time < _graceUntil || player == null || PlayerSheltered) return;
            bool hidden = hiding != null && hiding.IsHidden;
            if (hidden && !_sawHide) return;
            float radius = hidden ? 0.85f : CatchDistance;
            if (DistanceToPlayer > radius || Physics2D.Linecast(transform.position, player.position, wallMask)) return;
            Hold();
            Caught?.Invoke();
        }

        private void UpdateFacing()
        {
            Vector2 velocity = _agent.velocity;
            if (_mode == Mode.Passive && player != null && velocity.sqrMagnitude < 0.01f)
            {
                Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
                _facing = Vector3.Slerp(_facing, toPlayer, Time.deltaTime * 2f);
                return;
            }
            if (velocity.sqrMagnitude > 0.02f)
                _facing = Vector3.Slerp(_facing, velocity.normalized, Time.deltaTime * 6f);
        }

        private void LookAround(float speed)
        {
            _lookSwing += Time.deltaTime * speed;
            float angle = Mathf.Sin(_lookSwing) * 70f * Time.deltaTime;
            _facing = Quaternion.Euler(0f, 0f, angle) * _facing;
        }

        private void UpdateFootsteps()
        {
            float speed = _agent.velocity.magnitude;
            if (speed < 0.2f) return;
            _stride += speed * Time.deltaTime;
            if (_stride < 0.8f) return;
            _stride = 0f;
            if (AudioHub.Instance == null) return;
            float volume = Mathf.Lerp(0.45f, 0.95f, Mathf.InverseLerp(WanderSpeed, ChaseSpeed, speed));
            AudioHub.Instance.PlayAt(ProcAudio.MonsterStep, transform.position, volume, UnityEngine.Random.Range(0.82f, 0.98f), 16f);
        }

        private void UpdateGrowl()
        {
            if (_mode == Mode.Chase || _mode == Mode.Passive || Time.time < _nextGrowl) return;
            _nextGrowl = Time.time + UnityEngine.Random.Range(GrowlEvery.x, GrowlEvery.y);
            if (AudioHub.Instance == null || DistanceToPlayer > 20f) return;
            AudioHub.Instance.PlayAt(ProcAudio.Growl, transform.position, UnityEngine.Random.Range(0.55f, 0.85f),
                UnityEngine.Random.Range(0.86f, 1.04f), 22f);
        }

        private void OpenDoorsAhead()
        {
            foreach (RaycastDoor2D door in RaycastDoor2D.Active)
            {
                if (door == null || !door.IsClosed || door.gameObject.scene != gameObject.scene) continue;
                if (Vector2.Distance(door.InteractionPosition, transform.position) > 0.8f) continue;
                Vector2 toDoor = door.InteractionPosition - (Vector2)transform.position;
                if (_agent.velocity.sqrMagnitude > 0.01f && Vector2.Dot(toDoor, _agent.velocity) < 0f) continue;
                door.SetOpen(true);
                if (AudioHub.Instance != null)
                    AudioHub.Instance.PlayAt(ProcAudio.DoorBang, door.InteractionPosition, _mode == Mode.Chase ? 1f : 0.6f, 1f, 20f);
            }
        }

        private void SetMode(Mode mode)
        {
            if (_mode == mode) return;
            _mode = mode;
            ModeChanged?.Invoke(mode);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, SightRange);
            Gizmos.DrawRay(transform.position, (Vector3)_facing * 1.2f);
        }
    }
}
