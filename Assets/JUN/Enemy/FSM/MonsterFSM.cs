using System;
using System.Collections.Generic;
using Hyunwoo.ClaudeGame;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Jun.Enemies
{
    public partial class MonsterFSM : MonoBehaviour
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

        public State CurrentState { get; private set; }
        public event Action<State, State> StateChanged;

        internal Vector2 target;
        internal float speed;
        internal float stareUntil;

        private Dictionary<State, MonsterState> states;
        private MonsterState current;
        private Action<VentMouth> onVentEntered;
        private float calmUntil;
        private bool wasInLocker;
        private PhysicsScene2D physicsScene;
        private EnemyVisual visual;

        private void Awake()
        {
            physicsScene = gameObject.scene.GetPhysicsScene2D();
            visual = GetComponentInChildren<EnemyVisual>();

            states = new Dictionary<State, MonsterState>
            {
                { State.Wander, new WanderState(this) },
                { State.Investigate, new InvestigateState(this) },
                { State.Chase, new ChaseState(this) },
                { State.VentWatch, new VentWatchState(this) },
                { State.Search, new SearchState(this) },
                { State.Retreat, new RetreatState(this) },
            };

            onVentEntered = mouth =>
            {
                if (CurrentState == State.Chase) ChangeState(State.VentWatch, mouth.RoomPoint);
            };
        }

        private void OnEnable()
        {
            NoiseBus.Heard += OnNoise;
            if (vent != null) vent.Entered += onVentEntered;
            if (floor != null) ChangeState(State.Wander, transform.position);
        }

        private void OnDisable()
        {
            NoiseBus.Heard -= OnNoise;
            if (vent != null) vent.Entered -= onVentEntered;
            path.Clear();
            SetWalking(false);
            SetNoticing(false);
        }

        private void Update()
        {
            if (player == null || player.Body == null || floor == null) return;

            if (player.Locked)
            {
                SetWalking(false);
                return;
            }

            bool inLocker = PlayerInLocker;
            if (inLocker && !wasInLocker && CurrentState != State.Wander && CurrentState != State.Retreat)
                ChangeState(State.Wander);
            wasInLocker = inLocker;

            try
            {
                current.Update();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                ChangeState(State.Wander);
            }

            Walk();
        }

        internal void ChangeState(State next, Vector2 place)
        {
            target = place;
            ChangeState(next);
        }

        internal void ChangeState(State next)
        {
            State before = CurrentState;
            current?.Exit();

            CurrentState = next;
            current = states[next];
            waitUntil = 0f;
            path.Clear();
            current.Enter();

            if (before != next) StateChanged?.Invoke(before, next);
        }

        internal void StartChase(float stare)
        {
            stareUntil = Time.time + stare;
            ChangeState(State.Chase, PlayerPosition);
        }
    }
}
