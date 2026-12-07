using Hyunwoo._Scripts.Write;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo._Scripts.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMove : MonoBehaviour
    {
        [field: SerializeField, Min(0f)] public float MoveSpeed = 3f;
        [SerializeField, Min(0f)] private float turnSpeed = 120f;
        [SerializeField, Range(0.1f, 1f)] private float backwardSpeedMultiplier = 0.7f;
        [SerializeField] private WalkFeedback Walk;
        [Header("달리기 지침")]
        [SerializeField, Min(0.1f), Tooltip("숨이 다 찬 상태에서 이만큼(칸) 달리면 지친다. 달리기 속도와 상관없이 거리로 잰다")]
        private float sprintDistance = 15f;
        [SerializeField, Min(0.1f), Tooltip("숨이 다 빈 상태에서 다 차기까지 (초). 달리지 않는 동안 찬다")]
        private float recoverSeconds = 5f;
        [SerializeField, Range(0f, 1f), Tooltip("지친 뒤 숨이 이 비율만큼 차야 다시 달릴 수 있다")]
        private float sprintAgainAt = 0.4f;
        [SerializeField, Range(0.1f, 1f), Tooltip("지쳐 있는 동안 걷는 속도 배율")]
        private float tiredSpeedMultiplier = 0.85f;
        private static readonly Rigidbody2D.SlideMovement WallSlide = new()
        {
            maxIterations = 3,
            gravity = Vector2.zero,
            surfaceAnchor = Vector2.zero,
            surfaceUp = Vector2.zero,
            surfaceSlideAngle = 90f,
            useSimulationMove = true
        };

        public Vector2 MoveDir { get; set; }
        public float TurnDir { get; set; }
        public bool CanMove { get; set; } = true;
        public bool SprintHeld { get; set; }
        public float SprintSpeed { get; set; }
        public float TurnSpeedMultiplier { get; set; } = 1f;
        public bool IsSprinting { get; private set; }
        public bool IsWalking { get; private set; }
        public float Stamina { get; private set; } = 1f;
        public bool Exhausted { get; private set; }

        private Rigidbody2D _rb;
        private Vector2 _lastPosition;
        private bool _wasWalking;
        private bool _lastStepWasSprint;
        
        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
            if (_rb.bodyType == RigidbodyType2D.Dynamic)
                _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _lastPosition = _rb.position;
        }

        private void FixedUpdate()
        {
            bool acceptsInput = CanMove && !RaycastPaperView.IsReading;
            if (acceptsInput && TurnDir != 0f)
                _rb.rotation -= TurnDir * turnSpeed * TurnSpeedMultiplier * Time.fixedDeltaTime;
            Vector2 input = acceptsInput ? MoveDir : Vector2.zero;
            float step = Vector2.Distance(_rb.position, _lastPosition);
            bool moved = step > 0.001f;
            IsSprinting = _lastStepWasSprint && moved;
            _lastPosition = _rb.position;
            UpdateStamina(step);

            bool sprint = input != Vector2.zero && SprintHeld && SprintSpeed > 0f && !Exhausted;
            float speed = sprint ? SprintSpeed : MoveSpeed;
            if (Exhausted) speed *= tiredSpeedMultiplier;
            if (input.y < 0f) speed *= backwardSpeedMultiplier;
            Vector2 velocity = _rb.GetRelativeVector(input) * speed;
            if (_rb.bodyType == RigidbodyType2D.Kinematic && velocity != Vector2.zero)
                _rb.Slide(velocity, Time.fixedDeltaTime, WallSlide);
            else
                _rb.linearVelocity = velocity;
            _lastStepWasSprint = sprint;

            bool walking = input != Vector2.zero && moved;
            IsWalking = walking;
            if (walking) Walk?.PlayStep();
            else if (_wasWalking) Walk?.StopStep();
            _wasWalking = walking;
        }

        private void UpdateStamina(float step)
        {
            if (IsSprinting) Stamina = Mathf.Max(0f, Stamina - step / sprintDistance);
            else Stamina = Mathf.Min(1f, Stamina + Time.fixedDeltaTime / recoverSeconds);

            if (Stamina <= 0f) Exhausted = true;
            else if (Exhausted && Stamina >= sprintAgainAt) Exhausted = false;
        }
    }
}
