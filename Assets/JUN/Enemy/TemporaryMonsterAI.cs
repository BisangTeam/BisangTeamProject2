using System.Collections.Generic;
using Hyunwoo.ClaudeGame;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Jun.Enemies
{
    public sealed partial class TemporaryMonsterAI : MonoBehaviour
    {
        public enum State { Wander, Chase, Investigate, Stalk, Notice, Search }
        public State CurrentState { get; private set; }

        [SerializeField] private bool useHospitalSearch;
        [SerializeField] private PlayerInteractor player;
        [SerializeField] private Tilemap floor;
        [SerializeField] private LayerMask walls;
        [SerializeField, Tooltip("선택. 벽 말고도 지나가지 못하는 층 (침대·캐비닛 같은 가구). 시야는 가리지 않는다. 비워 두면 벽만 막는다.")]
        private LayerMask blockers;
        [SerializeField, Min(.1f)] private float wanderSpeed = .85f;
        [SerializeField, Min(.1f)] private float chaseSpeed = 1.45f;
        [SerializeField, Min(.1f)] private float closeRange = 1.1f;
        [SerializeField, Min(.1f)] private float sightRange = 4f;
        [SerializeField, Range(0, 100), Tooltip("시야 안의 플레이어를 4초마다 추적할 확률(%)")]
        private int chaseChance = 20;
        [SerializeField, Min(.25f)] private float chaseSeconds = 2f;

        private const float RollInterval = 4f, ChaseCooldown = 6f, NoticeSeconds = .35f;
        private static readonly Vector3Int[] Neighbors =
            { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };
        private readonly List<Vector3Int> reachable = new();
        private readonly Dictionary<Vector3Int, Vector3Int> previous = new();
        private readonly Stack<Vector2> route = new();
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private PhysicsScene2D physicsScene;
        private EnemyVisual visual;
        private Vector2 lastSeen;
        private float nextLook, nextRoll, chaseUntil, chaseAllowedAt;
        private bool noticing;

        // 선택 사항. 다른 씬의 진행 스크립트가 넣어 주면 이 안의 칸으로만 다닌다 (RealHyunzun_Main은 1구역).
        public System.Func<Vector2, bool> AllowPoint { get; set; }

        // 선택 사항. 괴물을 다른 자리에 옮겨 놓는다. 가던 길을 버리고, calmSeconds 동안은 플레이어를 봐도 쫓지 않는다.
        public void Place(Vector2 position, float calmSeconds)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            if (useHospitalSearch)
            {
                ResetHospitalPosition(calmSeconds);
                return;
            }
            if (noticing) SetNoticing(false);
            CurrentState = State.Wander;
            route.Clear();
            nextLook = 0f;
            chaseAllowedAt = Time.time + calmSeconds;
            nextRoll = chaseAllowedAt + RollInterval;
        }

        private bool Allowed(Vector2 point) => AllowPoint == null || AllowPoint(point);

        private void Start()
        {
            physicsScene = gameObject.scene.GetPhysicsScene2D();
            visual = GetComponentInChildren<EnemyVisual>();
            if (useHospitalSearch) StartHospitalSearch();
        }

        private void OnEnable()
        {
            nextRoll = Time.time + RollInterval;
            if (useHospitalSearch) NoiseBus.Heard += OnNoise;
        }

        private void Update()
        {
            if (useHospitalSearch) StepHospitalSearch(Time.time, Time.deltaTime);
            else Step(Time.time, Time.deltaTime);
        }

        private void Step(float now, float deltaTime)
        {
            if (!player || !floor || player.Locked || deltaTime <= 0f)
            {
                if (noticing && (!player || !floor || player.Locked)) SetNoticing(false);
                if (CurrentState == State.Chase) EndChase(now);
                nextRoll = now + RollInterval;
                if (visual) visual.SetWalking(false);
                return;
            }

            Vector2 position = transform.position;
            if (now >= nextLook || (CurrentState == State.Chase && now >= chaseUntil))
            {
                nextLook = now + .2f;
                ChooseRoute(position, now);
            }
            bool moved = route.Count > 0 && Move(position, deltaTime);
            if (visual) visual.SetWalking(moved);
        }

        private void ChooseRoute(Vector2 position, float now)
        {
            Vector2 target = player.Body.position;
            float distanceSq = (target - position).sqrMagnitude;
            bool hidden = player.Hiding && player.Hiding.IsHidden;
            float viewRange = Mathf.Max(closeRange, sightRange);
            bool visible = !hidden && distanceSq <= viewRange * viewRange && !physicsScene.Linecast(position, target, walls);
            bool roll = now >= nextRoll;
            if (roll) nextRoll = now + RollInterval;

            if (noticing || (CurrentState == State.Wander && visible && now >= chaseAllowedAt &&
                (distanceSq <= closeRange * closeRange || (roll && Random.Range(0, 100) < chaseChance))))
            {
                if (!noticing && visual && visual.isActiveAndEnabled)
                {
                    lastSeen = target;
                    route.Clear();
                    SetNoticing(true);
                    nextLook = now + NoticeSeconds;
                    return;
                }
                SetNoticing(false);
                if (!hidden)
                {
                    CurrentState = State.Chase;
                    chaseUntil = now + chaseSeconds;
                }
            }
            if (CurrentState == State.Chase)
            {
                if (visible) lastSeen = target;
                if (now < chaseUntil && !hidden && (visible || (lastSeen - position).sqrMagnitude > .04f) &&
                    FindRoute(position)) return;
                EndChase(now);
            }
            if (route.Count == 0) FindRoute(position);
        }

        private void SetNoticing(bool active)
        {
            noticing = active;
            if (visual) visual.SetNoticing(active);
        }

        private void EndChase(float now)
        {
            CurrentState = State.Wander;
            chaseAllowedAt = now + ChaseCooldown;
            nextRoll = chaseAllowedAt + RollInterval;
            route.Clear();
        }

        private bool FindRoute(Vector2 position)
        {
            route.Clear();
            var start = floor.WorldToCell(position);
            if (!floor.HasTile(start)) return false;
            bool chasing = CurrentState == State.Chase;
            var goal = floor.WorldToCell(lastSeen);
            if (chasing && floor.HasTile(goal) && (goal - start).sqrMagnitude <= 1 && Allowed(lastSeen) &&
                CanTraverse(position, lastSeen, out _))
            {
                route.Push(lastSeen);
                return true;
            }

            previous.Clear();
            reachable.Clear();
            previous.Add(start, start);
            reachable.Add(start);
            for (int i = 0; i < reachable.Count; i++)
            {
                var cell = reachable[i];
                if (chasing && cell == goal) break;
                // 서 있는 칸은 칸 한가운데가 가구에 덮여 있을 수 있어서 지금 자리에서 잰다.
                Vector2 center = cell == start ? position : (Vector2)floor.GetCellCenterWorld(cell);
                foreach (var direction in Neighbors)
                {
                    var next = cell + direction;
                    if (previous.ContainsKey(next) || !floor.HasTile(next) || !Allowed(floor.GetCellCenterWorld(next)) ||
                        !CanTraverse(center, floor.GetCellCenterWorld(next), out _)) continue;
                    previous.Add(next, cell);
                    reachable.Add(next);
                }
            }

            if (chasing)
            {
                if (!previous.ContainsKey(goal)) return false;
                route.Push(lastSeen);
            }
            else
            {
                if (reachable.Count < 2) return false;
                // Breadth-first order puts the more distant destinations in the second half.
                goal = reachable[Random.Range(reachable.Count / 2, reachable.Count)];
            }
            for (var cell = goal; cell != start; cell = previous[cell])
                route.Push(floor.GetCellCenterWorld(cell));
            if (!CanTraverse(position, route.Peek(), out _)) route.Push(floor.GetCellCenterWorld(start));
            return true;
        }

        private bool Move(Vector2 position, float dt)
        {
            Vector2 goal = route.Peek();
            float speed = CurrentState == State.Chase ? chaseSpeed : wanderSpeed;
            Vector2 next = Vector2.MoveTowards(position, goal, speed * dt);
            if (!floor.HasTile(floor.WorldToCell(next)) || !CanTraverse(position, next, out var door))
            {
                route.Clear();
                return false;
            }
            if (door)
            {
                door.SetOpen(true);
                return false;
            }
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if (next == goal) route.Pop();
            return next != position;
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

        private void OnDisable()
        {
            if (useHospitalSearch) ResetHospitalSearch();
            if (noticing) SetNoticing(false);
            CurrentState = State.Wander;
            route.Clear();
            nextLook = chaseAllowedAt = 0f;
            if (visual) visual.SetWalking(false);
        }
    }
}
