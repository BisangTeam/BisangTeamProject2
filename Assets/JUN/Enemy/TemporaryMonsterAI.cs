using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.ClaudeGame;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Jun.Enemies
{
    // 07의 뼈대. 판단·감각·길찾기는 TemporaryMonsterAI.Hospital.cs에 있다.
    public sealed partial class TemporaryMonsterAI : MonoBehaviour
    {
        public enum State { Wander, Chase, Investigate, Stalk, Notice, Search }
        public State CurrentState { get; private set; }

        [SerializeField] private PlayerInteractor player;
        [SerializeField] private Tilemap floor;
        [SerializeField] private LayerMask walls;
        [SerializeField, Tooltip("선택. 벽 말고도 지나가지 못하는 층 (침대·캐비닛 같은 가구). 시야는 가리지 않는다. 비워 두면 벽만 막는다.")]
        private LayerMask blockers;
        [SerializeField, Min(.1f)] private float wanderSpeed = .85f;
        [SerializeField, Min(.1f)] private float chaseSpeed = 1.45f;
        [SerializeField, Min(.1f)] private float closeRange = 1.1f;
        [SerializeField, Min(.1f)] private float sightRange = 4f;

        private static readonly Vector3Int[] Neighbors =
            { Vector3Int.right, Vector3Int.up, Vector3Int.left, Vector3Int.down };
        private readonly List<Vector3Int> reachable = new();
        private readonly Dictionary<Vector3Int, Vector3Int> previous = new();
        private readonly Stack<Vector2> route = new();
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private PhysicsScene2D physicsScene;
        private EnemyVisual visual;

        // 선택 사항. 다른 씬의 진행 스크립트가 넣어 주면 이 안의 칸으로만 다닌다 (RealHyunzun_Main은 1구역).
        public System.Func<Vector2, bool> AllowPoint { get; set; }

        // 선택 사항. 괴물을 다른 자리에 옮겨 놓는다. 가던 길을 버리고, calmSeconds 동안은 플레이어를 봐도 쫓지 않는다.
        public void Place(Vector2 position, float calmSeconds)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            ResetHospitalPosition(calmSeconds);
        }

        private bool Allowed(Vector2 point) => AllowPoint == null || AllowPoint(point);

        private void Start()
        {
            physicsScene = gameObject.scene.GetPhysicsScene2D();
            visual = GetComponentInChildren<EnemyVisual>();
            StartHospitalSearch();
        }

        private void OnEnable() => NoiseBus.Heard += OnNoise;

        private void Update() => StepHospitalSearch(Time.time, Time.deltaTime);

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
            ResetHospitalSearch();
            CurrentState = State.Wander;
            route.Clear();
            if (visual) visual.SetWalking(false);
        }
    }
}
