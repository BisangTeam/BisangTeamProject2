using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMove : MonoBehaviour
    {
        [field:SerializeField, Min(0f)] public float MoveSpeed = 3f;
        [SerializeField, Min(0f)] private float turnSpeed = 120f;
        [Tooltip("뒤로 걸을 때(S) 속도 배율")]
        [SerializeField, Range(0.1f, 1f)] private float backwardSpeedMultiplier = 0.7f;
        [SerializeField] private WalkFeedback Walk;
        // 위에서 본 맵이므로 모든 방향의 벽을 같은 방식으로 따라간다.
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
        // 다리 혈액에 따라 LegModule이 정한다. 1이면 turnSpeed 그대로.
        public float TurnSpeedMultiplier { get; set; } = 1f;
        public bool IsSprinting { get; private set; }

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
            bool moved = Vector2.Distance(_rb.position, _lastPosition) > 0.001f;
            IsSprinting = _lastStepWasSprint && moved;
            _lastPosition = _rb.position;

            bool sprint = input != Vector2.zero && SprintHeld && SprintSpeed > 0f;
            float speed = sprint ? SprintSpeed : MoveSpeed;
            if (input.y < 0f) speed *= backwardSpeedMultiplier;
            Vector2 velocity = _rb.GetRelativeVector(input) * speed;
            if (_rb.bodyType == RigidbodyType2D.Kinematic && velocity != Vector2.zero)
                _rb.Slide(velocity, Time.fixedDeltaTime, WallSlide);
            else
                _rb.linearVelocity = velocity;
            _lastStepWasSprint = sprint;

            bool walking = input != Vector2.zero && moved;
            if (walking) Walk?.PlayStep();
            else if (_wasWalking) Walk?.StopStep();
            _wasWalking = walking;
        }
        
        private void OnDisable()
        {
            _rb.linearVelocity = Vector2.zero;
            if (_wasWalking && Walk != null && Walk.isActiveAndEnabled) Walk.StopStep();
            _wasWalking = false;
            _lastStepWasSprint = false;
            IsSprinting = false;
        }
    }
}
