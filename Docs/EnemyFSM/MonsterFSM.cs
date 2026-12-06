using Hyunwoo.ClaudeGame;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

namespace Jun.Enemies
{
    // 07(괴물)의 행동을 FSM(유한 상태 기계)으로 짠 것.
    // 07은 언제나 아래 State 가운데 딱 하나에 있고, 상태마다 하는 일이 정해져 있다.
    //
    // 같은 클래스(MonsterFSM)를 네 파일에 나눠 담았다 (partial class).
    //   MonsterFSM.cs         ← 이 파일. 상태 목록, 매 프레임 순서, 상태 바꾸기, 상태마다 하는 일
    //   MonsterFSM.Senses.cs  ← 보기, 듣기, 환풍구에 들어가는 것 알아채기
    //   MonsterFSM.Path.cs    ← 길찾기와 걷기
    //   MonsterFSM.Links.cs   ← 다른 코드(HospitalFlow, 소리, 잡기 장면)가 07에게 시키거나 물어보는 것
    public sealed partial class MonsterFSM : MonoBehaviour
    {
        public enum State
        {
            Wander,      // 배회: 구역 안을 돌아다닌다
            Investigate, // 확인: 소리 난 곳으로 간다
            Notice,      // 노려보기: 플레이어를 보고 잠깐 멈춘다 (도망칠 틈)
            Chase,       // 추격: 쫓는다. 닿으면 MonsterCapture가 잡는다
            VentWatch,   // 환풍구 앞: 플레이어가 들어간 구멍 앞에서 올려다본다
            Search,      // 수색: 놓친 자리 주변을 돌아다닌다
            Retreat,     // 물러나기: 먼 곳으로 가서 한동안 쫓지 않는다
        }

        #region 인스펙터에서 정하는 값

        [Header("연결")]
        [SerializeField] private PlayerInteractor player;
        [SerializeField, Tooltip("플레이어의 환풍구 기어가기. 들어가는 순간을 알려 준다")]
        private VentCrawler vent;
        [SerializeField, Tooltip("바닥 타일맵. 07은 타일이 깔린 칸으로만 다닌다")]
        private Tilemap floor;
        [SerializeField, Tooltip("벽 층. 시야를 가리고 길을 막는다")]
        private LayerMask walls;
        [SerializeField, Tooltip("가구 층. 길만 막고 시야는 가리지 않는다")]
        private LayerMask blockers;

        [Header("속도 (칸/초, 1칸 = 2.1 m)")]
        [SerializeField] private float wanderSpeed = 0.9f;
        [SerializeField] private float investigateSpeed = 1.6f;
        [SerializeField] private float searchSpeed = 1.3f;
        [SerializeField] private float retreatSpeed = 1.2f;
        [SerializeField, Tooltip("쫓는 최저 속도")] private float chaseSpeed = 3.2f;
        [SerializeField, Tooltip("쫓을 때는 플레이어가 낼 수 있는 가장 빠른 속도의 이 배보다 느리지 않다")]
        private float outpace = 1.12f;
        [SerializeField, Tooltip("쫓기 시작해서 최고 속도까지 걸리는 시간 (초)")]
        private float chaseRamp = 0.6f;

        [Header("감각")]
        [SerializeField, Tooltip("이 거리 안이고 사이에 벽이 없으면 플레이어를 본다")]
        private float sightRange = 5.5f;
        [SerializeField, Tooltip("소리가 들리는 반경에 곱한다. 0이면 못 듣는다")]
        private float hearing = 1f;

        [Header("시간 (초)")]
        [SerializeField] private float noticeSeconds = 0.6f;
        [SerializeField, Tooltip("시야에서 사라진 뒤에도 플레이어가 어디 있는지 아는 시간")]
        private float trackSeconds = 4f;
        [SerializeField] private float searchSeconds = 13f;
        [SerializeField, Tooltip("환풍구 구멍 앞에 서서 올려다보는 시간")]
        private float ventWatchSeconds = 5f;
        [SerializeField] private float retreatSeconds = 25f;
        [SerializeField, Tooltip("갈 수 없는 곳(구역 밖)에 있는 플레이어를 이만큼 쫓다가 포기한다")]
        private float unreachableGiveUp = 6f;

        [Header("돌아다니기")]
        [SerializeField, Range(0f, 1f), Tooltip("배회하다 목적지에 닿으면 멈춰 귀를 기울일 확률")]
        private float pauseChance = 0.45f;
        [SerializeField, Tooltip("수색할 때 놓친 자리에서 이 거리 안을 뒤진다")]
        private float searchRadius = 4f;

        #endregion

        public State CurrentState { get; private set; } = State.Wander;

        // 상태들이 같이 쓰는 값
        private float stateTime;              // 지금 상태에 들어온 지 몇 초
        private Vector2 target;               // 지금 상태의 목표 자리: 소리 난 곳, 마지막으로 본 곳, 환풍구 구멍 앞 따위
        private float deadline;               // 지금 상태를 끝낼 시각 (노려보기·환풍구 앞·수색·물러나기가 쓴다)
        private float speed;                  // 지금 걷는 속도
        private float calmUntil;              // 이 시각까지는 플레이어를 보지 않고 소리도 무시한다 (깨어난 직후 봐주는 시간)
        private float lastSeenTime;           // 플레이어를 마지막으로 본 시각
        private float unreachableSince = -1f; // 쫓는 곳까지 길이 없기 시작한 시각 (-1이면 길이 있다)
        private bool wasInLocker;             // 지난 프레임에 플레이어가 사물함 안에 있었나

        private PhysicsScene2D physicsScene;
        private EnemyVisual visual;

        #region 켜고 끄기

        private void Awake()
        {
            physicsScene = gameObject.scene.GetPhysicsScene2D();
            visual = GetComponentInChildren<EnemyVisual>();
        }

        private void OnEnable()
        {
            NoiseBus.Heard += OnNoise;
            if (vent != null) vent.Entered += OnPlayerEnteredVent;
            if (floor != null) ChangeState(State.Wander, transform.position); // 켜지면 배회부터
        }

        private void OnDisable()
        {
            NoiseBus.Heard -= OnNoise;
            if (vent != null) vent.Entered -= OnPlayerEnteredVent;
            path.Clear();
            SetWalking(false);
            if (visual != null) visual.SetNoticing(false);
        }

        #endregion

        #region 매 프레임

        private void Update()
        {
            if (player == null || player.Body == null || floor == null) return;

            // 컷신·숫자판처럼 플레이어가 묶여 있으면 07도 그 자리에 선다. 상태는 그대로 둔다.
            if (player.Locked)
            {
                SetWalking(false);
                return;
            }

            stateTime += Time.deltaTime;

            // 1) 어느 상태에서든 같은 규칙: 플레이어가 사물함에 숨는 순간 07은 배회로 돌아간다.
            //    사물함에는 들여다볼 구멍이 없고, 07은 숨은 플레이어를 찾지 않는다.
            bool inLocker = PlayerInLocker;
            bool justHid = inLocker && !wasInLocker;
            wasInLocker = inLocker;
            if (justHid && CurrentState != State.Wander && CurrentState != State.Retreat)
                ChangeState(State.Wander);

            // 2) 지금 상태가 할 일
            switch (CurrentState)
            {
                case State.Wander: UpdateWander(); break;
                case State.Investigate: UpdateInvestigate(); break;
                case State.Notice: UpdateNotice(); break;
                case State.Chase: UpdateChase(); break;
                case State.VentWatch: UpdateVentWatch(); break;
                case State.Search: UpdateSearch(); break;
                case State.Retreat: UpdateRetreat(); break;
            }

            // 3) 상태가 정해 둔 길(path)을 따라 한 프레임만큼 걷는다
            Walk();
        }

        #endregion

        #region 상태 바꾸기

        private void ChangeState(State next) => ChangeState(next, target);

        // 상태를 바꾸는 곳은 여기 하나뿐이다. place는 새 상태의 목표 자리(target)가 된다.
        private void ChangeState(State next, Vector2 place)
        {
            State before = CurrentState;
            ExitState(before);

            CurrentState = next;
            target = place;
            stateTime = 0f;
            waitUntil = 0f; // 서 있던 것을 푼다
            path.Clear();   // 가던 길을 버린다
            EnterState(next);

            if (before != next) StateChanged?.Invoke(before, next);
        }

        // 상태에 들어갈 때 한 번
        private void EnterState(State state)
        {
            switch (state)
            {
                case State.Wander:
                    speed = wanderSpeed;
                    GoSomewhereFar();
                    break;

                case State.Investigate:
                    speed = investigateSpeed;
                    GoTo(target);
                    break;

                case State.Notice:
                    deadline = Time.time + noticeSeconds;
                    if (visual != null) visual.SetNoticing(true); // 고개를 갸웃하는 몸짓
                    break;

                case State.Chase:
                    lastSeenTime = Time.time;
                    unreachableSince = -1f;
                    nextRepath = 0f; // 길은 UpdateChase가 바로 만든다
                    break;

                case State.VentWatch:
                    speed = investigateSpeed;
                    deadline = float.MaxValue; // 구멍 앞에 닿아야 시계가 돌기 시작한다
                    GoTo(target);
                    break;

                case State.Search:
                    speed = searchSpeed;
                    deadline = Time.time + searchSeconds;
                    Wait(Random.Range(0.6f, 1.2f)); // 놓친 자리에서 잠깐 서서
                    Listening?.Invoke();            // 냄새를 맡는다
                    GoSomewhereNear(target, searchRadius);
                    break;

                case State.Retreat:
                    speed = retreatSpeed;
                    deadline = Time.time + retreatSeconds;
                    GaveUp?.Invoke(); // 울부짖는다
                    GoAwayFromPlayer();
                    break;
            }
        }

        // 상태에서 나갈 때 한 번
        private void ExitState(State state)
        {
            switch (state)
            {
                case State.Notice:
                case State.VentWatch:
                    if (visual != null) visual.SetNoticing(false);
                    break;
            }
        }

        #endregion

        #region 상태마다 매 프레임 하는 일

        private void UpdateWander()
        {
            if (CanSeePlayer())
            {
                ChangeState(State.Notice, PlayerPosition);
                return;
            }

            // 목적지에 닿았으면 가끔 멈춰 귀를 기울이고, 다음 목적지를 정한다 (서 있는 시간이 끝나면 걷는다).
            if (Arrived && !Waiting)
            {
                if (Random.value < pauseChance)
                {
                    Wait(Random.Range(1.5f, 3.5f));
                    Listening?.Invoke();
                }
                GoSomewhereFar();
            }
        }

        private void UpdateInvestigate()
        {
            if (CanSeePlayer())
            {
                ChangeState(State.Notice, PlayerPosition);
                return;
            }

            // 소리 난 곳에 닿으면 그 주변을 뒤진다.
            if (Arrived) ChangeState(State.Search, target);
        }

        private void UpdateNotice()
        {
            // 걷지 않고 서서 노려보기만 한다. 시간이 다 되면 쫓는다.
            if (Time.time >= deadline) ChangeState(State.Chase, PlayerPosition);
        }

        private void UpdateChase()
        {
            // 보이거나, 놓친 지 trackSeconds가 안 됐으면 플레이어가 어디 있는지 안다.
            if (CanSeePlayer()) lastSeenTime = Time.time;
            bool knowsWhere = Time.time - lastSeenTime < trackSeconds;
            if (knowsWhere) target = PlayerPosition;

            speed = ChaseSpeedNow();

            // 플레이어가 움직이니 0.25초마다 길을 새로 만든다.
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + 0.25f;
                bool reachable = GoTo(target);
                if (reachable) unreachableSince = -1f;
                else if (unreachableSince < 0f) unreachableSince = Time.time;
                else if (Time.time - unreachableSince > unreachableGiveUp)
                {
                    ChangeState(State.Retreat); // 갈 수 없는 곳에 있다. 포기한다
                    return;
                }
            }

            // 어디 있는지 모르게 됐고, 마지막으로 안 자리에 닿았으면 주변을 뒤진다.
            if (!knowsWhere && Arrived) ChangeState(State.Search, target);
        }

        private void UpdateVentWatch()
        {
            // 플레이어가 다시 내려와 보이면 곧장 쫓는다.
            if (CanSeePlayer())
            {
                ChangeState(State.Chase, PlayerPosition);
                return;
            }

            if (!Arrived) return; // 아직 구멍 앞으로 가는 중

            if (deadline == float.MaxValue)
            {
                // 막 닿았다: 올려다보기 시작한다
                deadline = Time.time + ventWatchSeconds;
                if (visual != null) visual.SetNoticing(true);
                Listening?.Invoke();
            }
            else if (Time.time >= deadline) ChangeState(State.Retreat);
        }

        private void UpdateSearch()
        {
            // 찾던 중이라 다시 보이면 노려보지 않고 곧장 쫓는다.
            if (CanSeePlayer())
            {
                ChangeState(State.Chase, PlayerPosition);
                return;
            }

            if (Time.time >= deadline)
            {
                ChangeState(State.Retreat);
                return;
            }

            // 한 곳에 닿으면 잠깐 둘러보고 근처 다른 곳으로 간다. target은 놓친 자리(수색의 가운데)다.
            if (Arrived && !Waiting)
            {
                Wait(Random.Range(0.8f, 1.8f));
                GoSomewhereNear(target, searchRadius);
            }
        }

        private void UpdateRetreat()
        {
            // 물러나는 동안은 플레이어를 보지도 듣지도 않는다.
            if (Time.time >= deadline)
            {
                ChangeState(State.Wander);
                return;
            }

            if (Arrived && !Waiting) GoAwayFromPlayer();
        }

        // 쫓는 속도: 시작하고 chaseRamp초 동안 searchSpeed에서 최고 속도까지 오른다.
        // 최고 속도는 chaseSpeed와 (플레이어의 가장 빠른 속도 × outpace) 가운데 큰 쪽이라, 달려서는 떼어 낼 수 없다.
        private float ChaseSpeedNow()
        {
            float top = chaseSpeed;
            if (player.Move != null)
                top = Mathf.Max(top, Mathf.Max(player.Move.MoveSpeed, player.Move.SprintSpeed) * outpace);
            float ramp = chaseRamp > 0f ? Mathf.Clamp01(stateTime / chaseRamp) : 1f;
            return Mathf.Lerp(searchSpeed, top, ramp);
        }

        #endregion
    }
}
