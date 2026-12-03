using System;
using System.Collections.Generic;
using Hyunwoo.ClaudeGame;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

namespace Jun.Enemies
{
    // 07의 움직임. 바닥 칸(Tilemap) 위를 너비 우선 탐색으로 다닌다.
    //  · 배회: 맵을 돌아다니다가 자주 플레이어 근처의, 플레이어 눈에는 띄지 않는 곳을 지나간다. 가끔 멈춰 서서 귀를 기울인다.
    //  · 소리: 뛰는 발소리, 문, 밀리는 가구 소리(NoiseBus)를 들으면 그 자리로 확인하러 가서 주변을 뒤진다.
    //  · 눈이 마주침: 플레이어 화면에 07이 어둡지 않게 보이면 07도 플레이어를 본 것이다. 잠깐 멈춰 노려본 뒤 쫓는다.
    //  · 등 뒤: 07만 플레이어를 보고 플레이어는 07을 못 봤으면 천천히 다가온다. 바짝 붙으면 덮치고, 그사이 돌아보면 눈이 마주친다.
    //  · 추격: 한 번 쫓기 시작하면 놓지 않는다. 플레이어가 낼 수 있는 속도보다 빠르다.
    //    시야에서 사라져도 trackSeconds 동안은 어디 있는지 안다. 보는 앞에서 숨으면 끌어낸다.
    //    못 본 사이 숨었으면 마지막 자리 주변을 뒤지며 숨을 곳을 하나씩 들여다본다. 들여다보는 앞에서 시선을 돌리면 들킨다.
    //  · 놓치면 멀리 물러나 한동안 돌아다닌다.
    // 잡는 장면은 같은 물체의 MonsterCapture가 맡는다 (쫓는 중에 닿으면 잡힌다).
    public sealed class TemporaryMonsterAI : MonoBehaviour
    {
        public enum State { Wander, Chase, Investigate, Stalk, Notice, Search }
        public State CurrentState { get; private set; }

        [SerializeField] private PlayerInteractor player;
        [SerializeField] private Tilemap floor;
        [SerializeField] private LayerMask walls;
        [SerializeField, Tooltip("선택. 벽 말고도 지나가지 못하는 층 (침대·캐비닛 같은 가구). 시야는 가리지 않는다. 비워 두면 벽만 막는다.")]
        private LayerMask blockers;
        [SerializeField, Tooltip("플레이어가 보는 화면. 07이 화면에 보였는지(눈이 마주쳤는지) 잰다. 비워 두면 씬에서 찾는다.")]
        private RaycastRenderer2D view;

        [Header("속도")]
        [SerializeField, Min(.1f)] private float wanderSpeed = .9f;
        [SerializeField, Min(.1f), Tooltip("소리를 확인하러 갈 때. 주변을 뒤질 때는 이 속도의 0.8배")]
        private float investigateSpeed = 1.6f;
        [SerializeField, Min(.1f), Tooltip("플레이어 등 뒤로 다가갈 때")]
        private float stalkSpeed = 1.3f;
        [SerializeField, Min(.1f), Tooltip("쫓을 때의 가장 낮은 최고 속도")]
        private float chaseSpeed = 3.4f;
        [SerializeField, Min(1f), Tooltip("쫓을 때는 플레이어가 지금 낼 수 있는 가장 빠른 속도(달리기)의 이 배보다 느리지 않다")]
        private float outpace = 1.2f;
        [SerializeField, Min(0f), Tooltip("쫓기 시작해서 최고 속도에 이르기까지 (초)")]
        private float chaseRamp = .5f;

        [Header("감각")]
        [SerializeField, Min(.1f), Tooltip("07이 스스로 플레이어를 알아보는 거리. 등 뒤도 본다")]
        private float sightRange = 5.5f;
        [SerializeField, Min(.1f), Tooltip("플레이어 화면에 07이 보이면 이 거리까지는 눈이 마주친 것으로 친다")]
        private float eyeContactRange = 9f;
        [SerializeField, Min(.1f), Tooltip("이 거리 안에서 플레이어를 보면 노려보지 않고 바로 덮친다")]
        private float closeRange = 1.5f;
        [SerializeField, Min(0f), Tooltip("소리가 들리는 반경에 곱한다. 0이면 듣지 못한다")]
        private float hearing = 1f;
        [SerializeField, Min(0f), Tooltip("눈이 마주친 뒤 멈춰 노려보는 시간 (초)")]
        private float noticeSeconds = .5f;
        [SerializeField, Min(1), Tooltip("플레이어 화면에 이만큼(픽셀) 넘게 어둡지 않게 보여야 플레이어가 07을 본 것이다")]
        private int seenPixels = 8;

        [Header("추격과 수색")]
        [SerializeField, Min(0f), Tooltip("시야에서 사라진 뒤에도 플레이어가 어디 있는지 아는 시간 (초)")]
        private float trackSeconds = 4.5f;
        [SerializeField, Min(1f), Tooltip("놓친 자리 주변을 뒤지는 시간 (초)")]
        private float searchSeconds = 14f;
        [SerializeField, Min(1f), Tooltip("놓친 자리에서 이 거리 안을 뒤지고 숨을 곳을 들여다본다")]
        private float searchRadius = 4f;
        [SerializeField, Min(1f), Tooltip("갈 수 없는 곳(구역 밖)에 있는 플레이어를 이만큼 노려보다 포기한다 (초)")]
        private float unreachableGiveUp = 6f;
        [SerializeField, Min(0f), Tooltip("숨을 곳을 들여다보는 동안 안에서 시선을 이만큼(도) 넘게 돌리면 들킨다")]
        private float fidgetLimit = 6f;

        [Header("배회")]
        [SerializeField, Range(0f, 1f), Tooltip("다음 목적지를 플레이어 근처의, 플레이어에게 보이지 않는 곳으로 잡을 확률")]
        private float lurkChance = .6f;
        [SerializeField, Tooltip("플레이어 근처로 올 때 플레이어와의 거리 (최소, 최대)")]
        private Vector2 lurkDistance = new(4f, 9f);
        [SerializeField, Min(0f), Tooltip("플레이어를 놓친 뒤 멀리 물러나 있는 시간 (초)")]
        private float reliefSeconds = 25f;
        [SerializeField, Range(0f, 1f), Tooltip("목적지에 닿으면 멈춰 서서 귀를 기울일 확률")]
        private float pauseChance = .45f;

        private enum Errand { None, Roam, Investigate, Look, Spot }

        private const float ThinkInterval = .1f, RepathInterval = .2f, EdgeLifetime = 2f;
        private const byte MinBrightness = 26;
        private static readonly Vector3Int[] Neighbors =
            { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };
        private readonly List<Vector3Int> reachable = new();
        private readonly Dictionary<Vector3Int, Vector3Int> previous = new();
        private readonly Dictionary<(Vector3Int, int), bool> edges = new();
        private readonly Stack<Vector2> route = new();
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private readonly List<HidingSpot2D> spots = new();
        private readonly HashSet<HidingSpot2D> checkedSpots = new();
        private PhysicsScene2D physicsScene;
        private EnemyVisual visual;
        private RaycastSprite2D billboard;
        private MonsterCapture capture;
        private Errand errand;
        private HidingSpot2D errandSpot, checking;
        private Vector2 known, searchCenter;
        private float nextThink, repathAt, edgesSince, calmUntil, stateSince, holdUntil, trackUntil, searchUntil,
            reliefUntil, unreachableSince = -1f, chaseStarted, lastSeenAt = float.NegativeInfinity, dragAt = -1f,
            lastLookOffset, fidget, speed;
        private bool sawHide, wasHidden, started;

        // 선택 사항. 다른 씬의 진행 스크립트가 넣어 주면 이 안의 칸으로만 다닌다 (RealHyunzun_Main은 1구역).
        public Func<Vector2, bool> AllowPoint { get; set; }

        // 선택 사항. true를 돌려주는 동안 플레이어가 숨은 것으로 본다 (보이지 않고 소리로만 찾는다). RealHyunzun_Main의 환풍구가 쓴다.
        public Func<bool> Concealed { get; set; }

        // 07이 지금 플레이어를 보고 있는가 (눈이 마주쳤거나, 등 뒤에서 보고 있거나)
        public bool SeesPlayer { get; private set; }
        // 쫓거나 노려보는 중. 이때 닿으면 잡힌다 (Notice 중에는 아직 잡지 않는다).
        public bool Hunting => CurrentState is State.Chase or State.Notice;
        // 수색하며 들여다보고 있는 숨을 곳
        public HidingSpot2D Checking => checking;
        public float DistanceToPlayer => player && player.Body
            ? Vector2.Distance(transform.position, player.Body.position) : float.PositiveInfinity;

        // 소리와 연출이 듣는 일들. MonsterSounds·MonsterPresence가 쓴다.
        public event Action<State, State> StateChanged;
        public event Action Listening;
        public event Action<HidingSpot2D> SpotChecked;
        public event Action<HidingSpot2D> Found;
        public event Action GaveUp;

        // 선택 사항. 괴물을 다른 자리에 옮겨 놓는다. 가던 길을 버리고, calmSeconds 동안은 보지도 듣지도 않는다.
        public void Place(Vector2 position, float calmSeconds)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            float now = Time.time;
            ResetErrands();
            sawHide = false;
            dragAt = -1f;
            unreachableSince = -1f;
            calmUntil = now + calmSeconds;
            nextThink = 0f;
            SetState(State.Wander, now);
        }

        private bool Allowed(Vector2 point) => AllowPoint == null || AllowPoint(point);
        private bool Hidden => (player.Hiding && player.Hiding.IsHidden) || (Concealed != null && Concealed());

        // 선택 사항. seconds 동안 그 자리에 서 있게 한다 (환풍구 철망에 팔을 뻗는 동안). 생각과 듣기는 그대로 한다.
        public void Hold(float seconds) => holdUntil = Mathf.Max(holdUntil, Time.time + seconds);

        private void Awake()
        {
            visual = GetComponentInChildren<EnemyVisual>();
            billboard = GetComponentInChildren<RaycastSprite2D>(true);
            capture = GetComponent<MonsterCapture>();
        }

        private void Start()
        {
            physicsScene = gameObject.scene.GetPhysicsScene2D();
            if (!view) view = FindFirstObjectByType<RaycastRenderer2D>();
            foreach (var spot in FindObjectsByType<HidingSpot2D>(FindObjectsSortMode.None))
                if (spot.gameObject.scene == gameObject.scene) spots.Add(spot);
            started = true;
        }

        private void OnEnable() => NoiseBus.Heard += OnNoise;

        private void OnDisable()
        {
            NoiseBus.Heard -= OnNoise;
            CurrentState = State.Wander;
            SeesPlayer = false;
            ResetErrands();
            sawHide = false;
            nextThink = 0f;
            SetWalking(false, 1f);
        }

        private void Update()
        {
            float now = Time.time, deltaTime = Time.deltaTime;
            if (!started || !player || !player.Body || !floor || deltaTime <= 0f)
            {
                SetWalking(false, 1f);
                return;
            }
            // 컷신·숫자판처럼 플레이어가 묶여 있으면 그 자리에 선다. 하던 일은 잊지 않는다.
            if (player.Locked)
            {
                SetWalking(false, 1f);
                return;
            }

            Vector2 position = transform.position;
            TrackHiding(now);
            if (now >= nextThink)
            {
                nextThink = now + ThinkInterval;
                if (now - edgesSince > EdgeLifetime)
                {
                    edges.Clear();
                    edgesSince = now;
                }
                Think(position, now);
            }
            bool moved = now >= holdUntil && route.Count > 0 && Move(position, deltaTime);
            SetWalking(moved, Mathf.Clamp(speed / wanderSpeed, .8f, 2.4f));
        }

        #region 판단

        private void Think(Vector2 position, float now)
        {
            Vector2 target = player.Body.position;
            float distance = Vector2.Distance(position, target);
            bool calm = now < calmUntil;
            // 갈 수 없는 곳(구역 밖)에 있는 플레이어를 포기하고 물러나는 동안은 다시 쳐다보지 않는다.
            bool ignore = now < reliefUntil && !Allowed(target);
            bool clear = !calm && !ignore && !Hidden && distance <= Mathf.Max(sightRange, eyeContactRange) &&
                         !physicsScene.Linecast(position, target, walls);
            bool eyeContact = clear && distance <= eyeContactRange && PlayerSeesMe(position, target);
            bool sees = clear && distance <= sightRange;
            SeesPlayer = eyeContact || sees;
            if (SeesPlayer)
            {
                known = target;
                lastSeenAt = now;
            }

            // 도착
            if (errand != Errand.None && route.Count == 0) Arrive(now);

            switch (CurrentState)
            {
                case State.Wander:
                case State.Investigate:
                    if (React(eyeContact, sees, distance, now)) return;
                    if (CurrentState == State.Wander && errand == Errand.None && now >= holdUntil) PickWander(position, now);
                    break;

                case State.Stalk:
                    if (eyeContact)
                    {
                        StartNotice(now);
                        return;
                    }
                    if (sees && (distance <= closeRange || now - stateSince > 7f))
                    {
                        StartChase(now);
                        return;
                    }
                    if (!sees && now - lastSeenAt > 1.5f)
                    {
                        Investigate(position, known, now);
                        return;
                    }
                    if (now >= repathAt)
                    {
                        repathAt = now + RepathInterval;
                        RouteTo(position, known, true);
                    }
                    speed = stalkSpeed;
                    break;

                case State.Notice:
                    route.Clear();
                    speed = 0f;
                    if (now >= holdUntil) StartChase(now);
                    break;

                case State.Chase:
                    Chase(position, target, now);
                    break;

                case State.Search:
                    // 이미 찾는 중이라 다시 보이면 노려보지 않고 곧장 덮친다.
                    if (eyeContact || sees)
                    {
                        StartChase(now);
                        return;
                    }
                    Search(position, now);
                    break;
            }
        }

        // 배회·확인 중에 플레이어를 봤을 때. 상태가 바뀌었으면 true.
        private bool React(bool eyeContact, bool sees, float distance, float now)
        {
            if (eyeContact)
            {
                if (distance <= closeRange) StartChase(now);
                else StartNotice(now);
                return true;
            }
            if (!sees) return false;
            if (distance <= closeRange) StartChase(now);
            else
            {
                ResetErrands();
                SetState(State.Stalk, now);
            }
            return true;
        }

        private void Chase(Vector2 position, Vector2 target, float now)
        {
            float ramp = chaseRamp <= 0f ? 1f : Mathf.Clamp01((now - chaseStarted) / chaseRamp);
            float top = chaseSpeed;
            if (player.Move) top = Mathf.Max(top, Mathf.Max(player.Move.MoveSpeed, player.Move.SprintSpeed) * outpace);
            speed = Mathf.Lerp(stalkSpeed, top, ramp);

            // 보는 앞에서 숨었다: 숨은 곳 앞까지 가서 끌어낸다.
            if (Hidden && sawHide && player.Hiding.ActiveSpot)
            {
                HidingSpot2D spot = player.Hiding.ActiveSpot;
                Vector2 front = Front(spot);
                if (Vector2.Distance(position, front) <= .6f)
                {
                    route.Clear();
                    if (dragAt < 0f)
                    {
                        dragAt = now + .35f;
                        Found?.Invoke(spot);
                    }
                    else if (now >= dragAt) DragOut();
                    return;
                }
                if (now >= repathAt || route.Count == 0)
                {
                    repathAt = now + RepathInterval;
                    RouteTo(position, front, true);
                }
                return;
            }
            dragAt = -1f;

            if (SeesPlayer) trackUntil = now + trackSeconds;
            bool tracking = now < trackUntil && !Hidden;
            if (tracking) known = target;

            if (now >= repathAt || route.Count == 0)
            {
                repathAt = now + RepathInterval;
                bool exact = RouteTo(position, known, true);
                if (exact) unreachableSince = -1f;
                else if (unreachableSince < 0f) unreachableSince = now;
                else if (now - unreachableSince > unreachableGiveUp)
                {
                    GiveUp(now);
                    return;
                }
            }

            if (!tracking && (route.Count == 0 || Vector2.Distance(position, known) < .35f))
                StartSearch(known, now, searchSeconds);
        }

        private void Search(Vector2 position, float now)
        {
            speed = investigateSpeed * .8f;
            if (checking)
            {
                if (Hidden && player.Hiding.ActiveSpot == checking)
                {
                    // 들여다보는 앞에서 안의 시선이 움직이면 들킨다.
                    float offset = player.Hiding.CabinetLookOffset;
                    fidget += Mathf.Abs(offset - lastLookOffset);
                    lastLookOffset = offset;
                    if (fidget > fidgetLimit)
                    {
                        sawHide = true;
                        StartChase(now);
                        return;
                    }
                }
                if (now < holdUntil) return;
                checking = null;
            }
            if (now < holdUntil || errand != Errand.None) return;
            if (now >= searchUntil)
            {
                GiveUp(now);
                return;
            }

            // 다음에 볼 곳: 아직 안 본 숨을 곳, 아니면 근처 아무 데나
            HidingSpot2D next = Random.value < .65f ? NearSpot(searchCenter) : null;
            if (next)
            {
                checkedSpots.Add(next);
                if (RouteTo(position, Front(next), false))
                {
                    errand = Errand.Spot;
                    errandSpot = next;
                    return;
                }
            }
            if (PickNear(position, searchCenter, searchRadius, out Vector3Int cell))
            {
                BuildRoute(cell, null);
                errand = Errand.Look;
            }
            else holdUntil = now + 1f;
        }

        private void Arrive(float now)
        {
            Errand done = errand;
            HidingSpot2D spot = errandSpot;
            errand = Errand.None;
            errandSpot = null;
            switch (done)
            {
                case Errand.Roam:
                    if (Random.value >= pauseChance) break;
                    holdUntil = now + Random.Range(1.5f, 3.5f);
                    Listening?.Invoke();
                    break;
                case Errand.Investigate:
                    StartSearch(searchCenter, now, searchSeconds * .5f);
                    break;
                case Errand.Look:
                    holdUntil = now + Random.Range(.8f, 1.8f);
                    if (Random.value < .5f) Listening?.Invoke();
                    break;
                case Errand.Spot:
                    if (!spot) break;
                    checking = spot;
                    holdUntil = now + Random.Range(2.2f, 3.4f);
                    fidget = 0f;
                    lastLookOffset = player.Hiding ? player.Hiding.CabinetLookOffset : 0f;
                    SpotChecked?.Invoke(spot);
                    break;
            }
        }

        private void TrackHiding(float now)
        {
            bool hidden = Hidden;
            if (hidden && !wasHidden)
            {
                // 쫓거나 노려보거나 다가가던 중에 방금 본 플레이어가 숨었다면 숨는 것을 본 것이다.
                sawHide = (CurrentState is State.Chase or State.Notice or State.Stalk) && now - lastSeenAt < .6f;
                if (!sawHide && player.Hiding.ActiveSpot) known = Front(player.Hiding.ActiveSpot);
            }
            if (!hidden)
            {
                sawHide = false;
                dragAt = -1f;
            }
            wasHidden = hidden;
        }

        private void OnNoise(Vector2 at, float radius)
        {
            if (!isActiveAndEnabled || !started || Time.time < calmUntil) return;
            if (CurrentState is State.Chase or State.Notice or State.Stalk) return;
            // 멈춰 서서 귀를 기울이는 중에는 더 멀리서도 듣는다.
            float ear = hearing * (Time.time < holdUntil ? 1.5f : 1f);
            if (Vector2.Distance(transform.position, at) > radius * ear) return;
            Vector2 position = transform.position;
            if (CurrentState == State.Search)
            {
                searchCenter = at;
                searchUntil = Mathf.Max(searchUntil, Time.time + 6f);
                checking = null;
                holdUntil = 0f;
                RouteTo(position, at, true);
                if (route.Count > 0) errand = Errand.Look;
                return;
            }
            Investigate(position, at, Time.time);
        }

        #endregion

        #region 상태 바꾸기

        private void SetState(State next, float now)
        {
            State before = CurrentState;
            CurrentState = next;
            stateSince = now;
            if (before != next) StateChanged?.Invoke(before, next);
        }

        private void ResetErrands()
        {
            route.Clear();
            errand = Errand.None;
            errandSpot = null;
            checking = null;
            holdUntil = 0f;
            repathAt = 0f;
        }

        private void StartNotice(float now)
        {
            ResetErrands();
            holdUntil = now + noticeSeconds;
            SetState(State.Notice, now);
        }

        private void StartChase(float now)
        {
            ResetErrands();
            chaseStarted = now;
            trackUntil = now + trackSeconds;
            unreachableSince = -1f;
            dragAt = -1f;
            SetState(State.Chase, now);
        }

        private void Investigate(Vector2 position, Vector2 at, float now)
        {
            ResetErrands();
            searchCenter = at;
            speed = investigateSpeed;
            SetState(State.Investigate, now);
            RouteTo(position, at, true);
            errand = Errand.Investigate;
        }

        private void StartSearch(Vector2 center, float now, float seconds)
        {
            ResetErrands();
            searchCenter = center;
            searchUntil = now + seconds;
            checkedSpots.Clear();
            holdUntil = now + Random.Range(.6f, 1.2f);
            SetState(State.Search, now);
            Listening?.Invoke();
        }

        private void GiveUp(float now)
        {
            ResetErrands();
            reliefUntil = now + reliefSeconds;
            unreachableSince = -1f;
            holdUntil = now + 1.2f;
            SetState(State.Wander, now);
            GaveUp?.Invoke();
        }

        private void DragOut()
        {
            dragAt = -1f;
            sawHide = false;
            player.Hiding.LeaveNow();
            Physics2D.SyncTransforms();
            if (capture) capture.TryCapture();
        }

        #endregion

        #region 보기

        // 플레이어 화면에 07이 어둡지 않게 그려졌는가. 화면을 못 찾으면 플레이어가 07 쪽을 보고 있는지로 대신한다.
        private bool PlayerSeesMe(Vector2 position, Vector2 target)
        {
            if (view && view.isActiveAndEnabled && billboard && billboard.isActiveAndEnabled)
                return view.VisiblePixels(billboard, MinBrightness) >= seenPixels;
            float half = (view ? view.FieldOfView : 70f) * .5f;
            return Vector2.Angle(player.transform.up, position - target) <= half;
        }

        // 숨을 곳 문 앞. 나오는 자리(ExitPoint)는 사물함 바로 안쪽이라, 들어가는 쪽에서 나오는 쪽으로 반 칸 더 나와 선다.
        private static Vector2 Front(HidingSpot2D spot)
        {
            if (!spot.ExitPoint) return spot.transform.position;
            Vector2 exit = spot.ExitPoint.position;
            Vector2 out_ = spot.EnterPoint ? exit - (Vector2)spot.EnterPoint.position : Vector2.zero;
            return out_.sqrMagnitude > .0001f ? exit + out_.normalized * .55f : exit;
        }

        private HidingSpot2D NearSpot(Vector2 center)
        {
            HidingSpot2D pick = null;
            int seen = 0;
            foreach (var spot in spots)
            {
                if (!spot || !spot.isActiveAndEnabled || checkedSpots.Contains(spot)) continue;
                Vector2 front = Front(spot);
                if (Vector2.Distance(front, center) > searchRadius || !Allowed(front)) continue;
                // 가까운 것부터가 아니라 아무거나 하나. 플레이어가 숨은 곳을 먼저 볼 수도, 마지막에 볼 수도 있다.
                if (Random.Range(0, ++seen) == 0) pick = spot;
            }
            return pick;
        }

        #endregion

        #region 길 찾기

        private Vector2 Center(Vector3Int cell) => floor.GetCellCenterWorld(cell);
        private bool Walkable(Vector3Int cell) => floor.HasTile(cell) && Allowed(Center(cell));

        private void Flood(Vector3Int start, Vector2 position, Vector3Int? stopAt)
        {
            previous.Clear();
            reachable.Clear();
            previous.Add(start, start);
            reachable.Add(start);
            for (int i = 0; i < reachable.Count; i++)
            {
                var cell = reachable[i];
                if (stopAt.HasValue && cell == stopAt.Value) break;
                for (int d = 0; d < Neighbors.Length; d++)
                {
                    var next = cell + Neighbors[d];
                    if (previous.ContainsKey(next) || !Walkable(next)) continue;
                    // 서 있는 칸은 칸 한가운데가 가구에 덮여 있을 수 있어서 지금 자리에서 잰다.
                    bool open = cell == start ? CanTraverse(position, Center(next), out _) : Edge(cell, d);
                    if (!open) continue;
                    previous.Add(next, cell);
                    reachable.Add(next);
                }
            }
        }

        private bool Edge(Vector3Int cell, int direction)
        {
            var key = (cell, direction);
            if (edges.TryGetValue(key, out bool open)) return open;
            open = CanTraverse(Center(cell), Center(cell + Neighbors[direction]), out _);
            edges[key] = open;
            return open;
        }

        // goal까지 길을 만든다. 갈 수 없으면 nearest일 때 가장 가까이 갈 수 있는 칸까지 간다. goal에 닿는 길이면 true.
        private bool RouteTo(Vector2 position, Vector2 goal, bool nearest)
        {
            route.Clear();
            var start = floor.WorldToCell(position);
            if (!floor.HasTile(start)) return false;
            var goalCell = floor.WorldToCell(goal);
            bool goalOpen = floor.HasTile(goalCell) && Allowed(goal);
            if (goalOpen && (goalCell - start).sqrMagnitude <= 1 && CanTraverse(position, goal, out _))
            {
                route.Push(goal);
                return true;
            }

            Flood(start, position, goalOpen ? goalCell : null);
            bool exact = goalOpen && previous.ContainsKey(goalCell);
            Vector3Int end = goalCell;
            if (!exact)
            {
                if (!nearest) return false;
                float best = float.MaxValue;
                foreach (var cell in reachable)
                {
                    float d = (Center(cell) - goal).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    end = cell;
                }
                if (end == start) return false;
            }
            BuildRoute(end, exact ? goal : null, position);
            return exact;
        }

        private void BuildRoute(Vector3Int end, Vector2? finalPoint) => BuildRoute(end, finalPoint, transform.position);

        // 마지막 Flood 결과로 end까지 길을 쌓는다.
        private void BuildRoute(Vector3Int end, Vector2? finalPoint, Vector2 position)
        {
            route.Clear();
            if (!previous.ContainsKey(end)) return;
            var start = reachable[0];
            if (finalPoint.HasValue) route.Push(finalPoint.Value);
            for (var cell = end; cell != start; cell = previous[cell])
                route.Push(Center(cell));
            if (route.Count > 0 && !CanTraverse(position, route.Peek(), out _)) route.Push(Center(start));
        }

        private void PickWander(Vector2 position, float now)
        {
            var start = floor.WorldToCell(position);
            if (!floor.HasTile(start)) return;
            Flood(start, position, null);
            if (reachable.Count < 2) return;
            Vector2 target = player.Body.position;
            Vector3Int goal;
            if (now < reliefUntil) goal = Farthest(target);
            else if (Random.value >= lurkChance || !Lurk(target, out goal))
                // 너비 우선 순서라 뒤쪽 절반이 더 먼 곳이다.
                goal = reachable[Random.Range(reachable.Count / 2, reachable.Count)];
            BuildRoute(goal, null, position);
            errand = Errand.Roam;
            speed = wanderSpeed;
        }

        // 플레이어에게서 lurkDistance만큼 떨어져 있고 플레이어 자리에서 보이지 않는 칸
        private bool Lurk(Vector2 target, out Vector3Int goal)
        {
            goal = default;
            float best = float.MaxValue, middle = (lurkDistance.x + lurkDistance.y) * .5f;
            for (int i = 0; i < 32; i++)
            {
                var cell = reachable[Random.Range(1, reachable.Count)];
                Vector2 center = Center(cell);
                float distance = Vector2.Distance(center, target);
                if (distance < lurkDistance.x || distance > lurkDistance.y) continue;
                if (!physicsScene.Linecast(center, target, walls)) continue;
                float score = Mathf.Abs(distance - middle) + Random.Range(0f, 2f);
                if (score >= best) continue;
                best = score;
                goal = cell;
            }
            return best < float.MaxValue;
        }

        private Vector3Int Farthest(Vector2 target)
        {
            Vector3Int goal = reachable[^1];
            float best = -1f;
            for (int i = 0; i < 24; i++)
            {
                var cell = reachable[Random.Range(1, reachable.Count)];
                float score = Vector2.Distance(Center(cell), target) + Random.Range(0f, 3f);
                if (score <= best) continue;
                best = score;
                goal = cell;
            }
            return goal;
        }

        private bool PickNear(Vector2 position, Vector2 center, float radius, out Vector3Int goal)
        {
            goal = default;
            var start = floor.WorldToCell(position);
            if (!floor.HasTile(start)) return false;
            Flood(start, position, null);
            for (int i = 0; i < 24 && reachable.Count > 1; i++)
            {
                var cell = reachable[Random.Range(1, reachable.Count)];
                if (Vector2.Distance(Center(cell), center) > radius) continue;
                goal = cell;
                return true;
            }
            return false;
        }

        #endregion

        #region 걷기

        // 한 프레임에 갈 거리를 다 쓴다. 길목 점에 닿고 남은 거리는 다음 점으로 이어 간다 (프레임이 낮아도 속도가 같게).
        private bool Move(Vector2 position, float deltaTime)
        {
            Vector2 start = position;
            float step = speed * deltaTime;
            while (step > .0001f && route.Count > 0)
            {
                Vector2 goal = route.Peek();
                Vector2 next = Vector2.MoveTowards(position, goal, step);
                if (!floor.HasTile(floor.WorldToCell(next)) || !CanTraverse(position, next, out var door))
                {
                    route.Clear();
                    break;
                }
                if (door)
                {
                    door.SetOpen(true);
                    break;
                }
                step -= Vector2.Distance(position, next);
                position = next;
                if (next != goal) break;
                route.Pop();
            }
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            return position != start;
        }

        private bool CanTraverse(Vector2 from, Vector2 to, out RaycastDoor2D door)
        {
            door = null;
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < .000001f) return true;
            int count = physicsScene.CircleCast(from, .16f, delta.normalized, delta.magnitude, hits, walls | blockers);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider;
                if (collider.isTrigger) continue;
                // 가구 층에 플레이어 몸도 있을 수 있다. 쫓아가는 길을 플레이어가 막지는 않는다.
                if (player && collider.attachedRigidbody && collider.attachedRigidbody == player.Body) continue;
                if (!collider.TryGetComponent(out RaycastDoor2D candidate) || !candidate.isActiveAndEnabled ||
                    !candidate.CanToggle || candidate.IsOpen ||
                    (candidate.TryGetComponent(out StoryGate gate) && gate.Locked)) return false;
                if (!door) door = candidate;
            }
            return true;
        }

        private void SetWalking(bool walking, float pace)
        {
            if (visual) visual.SetWalking(walking, pace);
        }

        #endregion
    }
}
