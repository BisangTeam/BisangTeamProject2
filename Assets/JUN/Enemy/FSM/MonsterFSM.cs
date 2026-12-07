using System;
using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.ClaudeGame;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

namespace Jun.Enemies
{
    public class MonsterFSM : MonoBehaviour
    {
        public enum State { Wander, Investigate, Chase, VentWatch, Search, Retreat }

        [SerializeField] private PlayerInteractor player;
        [SerializeField] private VentCrawler vent;
        [SerializeField] private Tilemap floor;
        [SerializeField] private LayerMask walls;
        [SerializeField] private LayerMask blockers;

        public float chaseSpeed = 3.2f;
        public float outpace = 1.12f;
        public float chaseRamp = 0.6f;
        public float noticeSeconds = 0.6f;
        public float trackSeconds = 4f;
        public float searchSeconds = 13f;

        public Vector2 target;
        public float speed;
        public float stareUntil;

        public Action<State, State> StateChanged;
        public Action Listening;
        public Action GaveUp;
        public Func<Vector2, bool> AllowPoint;

        private EnemyStateMachine stateMachine = new EnemyStateMachine();
        private Action<VentMouth> onVentEntered;
        private EnemyVisual visual;
        private float calmUntil;
        private float holdUntil;
        private bool wasInLocker;

        private List<Vector2> path = new List<Vector2>();
        private List<Vector3Int> reached = new List<Vector3Int>();
        private Dictionary<Vector3Int, Vector3Int> cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        private RaycastHit2D[] hits = new RaycastHit2D[16];
        private Vector3Int[] directions = { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };

        public State CurrentState { get { return stateMachine.CurrentType; } }
        public bool Hunting { get { return CurrentState == State.Chase; } }
        public bool Staring { get { return CurrentState == State.Chase && Time.time < stareUntil; } }
        public float DistanceToPlayer { get { return Vector2.Distance(transform.position, PlayerPosition); } }
        public Vector2 PlayerPosition { get { return player.Body.position; } }
        public float PlayerTopSpeed { get { return Mathf.Max(player.Move.MoveSpeed, player.Move.SprintSpeed); } }
        public bool Arrived { get { return path.Count == 0; } }
        public bool Holding { get { return Time.time < holdUntil; } }

        private void Awake()
        {
            visual = GetComponentInChildren<EnemyVisual>();

            stateMachine.AddState(State.Wander, new EnemyWanderState(this, stateMachine));
            stateMachine.AddState(State.Investigate, new EnemyInvestigateState(this, stateMachine));
            stateMachine.AddState(State.Chase, new EnemyChaseState(this, stateMachine));
            stateMachine.AddState(State.VentWatch, new EnemyVentWatchState(this, stateMachine));
            stateMachine.AddState(State.Search, new EnemySearchState(this, stateMachine));
            stateMachine.AddState(State.Retreat, new EnemyRetreatState(this, stateMachine));

            onVentEntered = mouth =>
            {
                if (CurrentState == State.Chase) ChangeState(State.VentWatch, mouth.RoomPoint);
            };
        }

        private void OnEnable()
        {
            NoiseBus.Heard += OnNoise;
            vent.Entered += onVentEntered;
            stateMachine.Initialize(State.Wander, this);
        }

        private void OnDisable()
        {
            NoiseBus.Heard -= OnNoise;
            vent.Entered -= onVentEntered;
        }

        private void Update()
        {
            if (player.Locked)
            {
                visual.SetWalking(false);
                return;
            }

            bool inLocker = player.Hiding.IsHidden;
            if (inLocker && !wasInLocker && CurrentState != State.Wander && CurrentState != State.Retreat)
                stateMachine.ChangeState(State.Wander);
            wasInLocker = inLocker;

            try
            {
                stateMachine.CurrentState.UpdateState();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                stateMachine.ChangeState(State.Wander);
            }

            Walk();
        }

        public void ChangeState(State next, Vector2 place)
        {
            target = place;
            stateMachine.ChangeState(next);
        }

        public void StartChase(float stare)
        {
            stareUntil = Time.time + stare;
            ChangeState(State.Chase, PlayerPosition);
        }

        public void Place(Vector2 position, float calmSeconds)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            calmUntil = Time.time + calmSeconds;
            ChangeState(State.Wander, position);
        }

        public void Hunt(float staredown)
        {
            calmUntil = 0f;
            StartChase(staredown);
        }

        public void ApplyPressure(ChasePressure p)
        {
            chaseSpeed = p.chaseFloor;
            outpace = p.outpace;
            chaseRamp = p.chaseRamp;
            noticeSeconds = p.noticeSeconds;
            trackSeconds = p.trackSeconds;
            searchSeconds = p.searchSeconds;
        }

        public void SetNoticing(bool noticing)
        {
            visual.SetNoticing(noticing);
        }

        public bool CanSeePlayer()
        {
            if (player.Hiding.IsHidden || VentCrawler.Inside) return false;

            float distance = Vector2.Distance(transform.position, PlayerPosition);
            bool calm = Time.time < calmUntil;
            if (calm && calmUntil - Time.time > 30f) return false;
            if (calm && distance > 2.2f) return false;
            if (distance > 5.5f) return false;
            return !Physics2D.Linecast(transform.position, PlayerPosition, walls);
        }

        public bool CanReachPlayer()
        {
            Vector3Int goal = Cell(PlayerPosition);
            if (!Walkable(goal)) return false;
            Flood(goal, true);
            return cameFrom.ContainsKey(goal);
        }

        private void OnNoise(Vector2 at, float radius)
        {
            if (Time.time < calmUntil) return;
            if (CurrentState != State.Wander && CurrentState != State.Investigate && CurrentState != State.Search) return;
            if (Vector2.Distance(transform.position, at) > radius) return;

            ChangeState(State.Investigate, at);
        }

        public void Hold(float seconds)
        {
            holdUntil = Mathf.Max(holdUntil, Time.time + seconds);
        }

        public void StopMoving()
        {
            holdUntil = 0f;
            path.Clear();
        }

        public bool GoTo(Vector2 to)
        {
            Vector3Int goal = Cell(to);
            Flood(goal, true);

            if (!cameFrom.ContainsKey(goal))
            {
                BuildPath(Nearest(to));
                return false;
            }

            BuildPath(goal);
            if (path.Count > 0) path[path.Count - 1] = to;
            else path.Add(to);
            return true;
        }

        public void GoSomewhereFar()
        {
            Flood(Vector3Int.zero, false);
            if (reached.Count < 2) return;
            BuildPath(reached[Random.Range(reached.Count / 2, reached.Count)]);
        }

        public void GoSomewhereNear(Vector2 center, float radius)
        {
            Flood(Vector3Int.zero, false);
            List<Vector3Int> near = reached.FindAll(cell => Vector2.Distance(Center(cell), center) <= radius);

            if (near.Count > 0) BuildPath(near[Random.Range(0, near.Count)]);
            else GoTo(center);
        }

        public void GoAwayFromPlayer()
        {
            Flood(Vector3Int.zero, false);
            if (reached.Count < 2) return;

            Vector3Int best = reached[Random.Range(1, reached.Count)];
            for (int i = 0; i < 20; i++)
            {
                Vector3Int cell = reached[Random.Range(1, reached.Count)];
                if (Vector2.Distance(Center(cell), PlayerPosition) > Vector2.Distance(Center(best), PlayerPosition)) best = cell;
            }
            BuildPath(best);
        }

        private void Flood(Vector3Int goal, bool stopAtGoal)
        {
            reached.Clear();
            cameFrom.Clear();
            Queue<Vector3Int> frontier = new Queue<Vector3Int>();

            Vector3Int start = Cell(transform.position);
            reached.Add(start);
            cameFrom[start] = start;
            frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                Vector3Int cell = frontier.Dequeue();
                if (stopAtGoal && cell == goal) return;

                Vector2 from = Center(cell);
                if (cell == start) from = transform.position;

                foreach (Vector3Int direction in directions)
                {
                    Vector3Int next = cell + direction;
                    if (cameFrom.ContainsKey(next) || !Walkable(next)) continue;
                    if (!CanPass(from, Center(next), out RaycastDoor2D door)) continue;

                    cameFrom[next] = cell;
                    reached.Add(next);
                    frontier.Enqueue(next);
                }
            }
        }

        private void BuildPath(Vector3Int end)
        {
            path.Clear();

            Vector3Int cell = end;
            while (cameFrom[cell] != cell)
            {
                path.Insert(0, Center(cell));
                cell = cameFrom[cell];
            }

            if (path.Count > 0 && !CanPass(transform.position, path[0], out RaycastDoor2D door))
                path.Insert(0, Center(Cell(transform.position)));
        }

        private Vector3Int Nearest(Vector2 to)
        {
            Vector3Int best = reached[0];
            foreach (Vector3Int cell in reached)
            {
                if (Vector2.Distance(Center(cell), to) < Vector2.Distance(Center(best), to)) best = cell;
            }
            return best;
        }

        private Vector3Int Cell(Vector2 world)
        {
            return floor.WorldToCell(world);
        }

        private Vector2 Center(Vector3Int cell)
        {
            return floor.GetCellCenterWorld(cell);
        }

        private bool Walkable(Vector3Int cell)
        {
            if (!floor.HasTile(cell)) return false;
            return AllowPoint == null || AllowPoint(Center(cell));
        }

        private bool CanPass(Vector2 from, Vector2 to, out RaycastDoor2D door)
        {
            door = null;
            if (from == to) return true;

            Vector2 delta = to - from;
            int count = Physics2D.defaultPhysicsScene.CircleCast(from, 0.16f, delta.normalized, delta.magnitude, hits, walls | blockers);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = hits[i].collider;
                if (hit.isTrigger || hit.attachedRigidbody == player.Body) continue;

                if (hit.TryGetComponent(out RaycastDoor2D found) && CanOpen(found))
                {
                    door = found;
                    continue;
                }
                return false;
            }
            return true;
        }

        private bool CanOpen(RaycastDoor2D door)
        {
            if (!door.isActiveAndEnabled || !door.CanToggle || door.IsOpen) return false;
            if (door.TryGetComponent(out StoryGate gate) && gate.Locked) return false;
            return true;
        }

        private void Walk()
        {
            if (Holding || Arrived)
            {
                visual.SetWalking(false);
                return;
            }

            Vector2 here = transform.position;
            Vector2 next = Vector2.MoveTowards(here, path[0], speed * Time.deltaTime);

            if (!CanPass(here, next, out RaycastDoor2D door))
            {
                path.Clear();
                visual.SetWalking(false);
                return;
            }

            if (door != null)
            {
                door.SetOpen(true);
                visual.SetWalking(false);
                return;
            }

            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if (next == path[0]) path.RemoveAt(0);
            visual.SetWalking(true);
        }
    }
}
