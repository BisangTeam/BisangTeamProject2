using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem.Motion
{
    /// <summary>걸음에 맞춰 근육이 수축하고, 혈액이 부족하면 가늘어진다.</summary>
    public sealed class LegFlexMotion : OrganMotion
    {
        [SerializeField] private PlayerMove player;
        [SerializeField, Min(0f), Tooltip("걷기 근육 수축")] private float walkFlex = 0.009f;
        [SerializeField, Min(0f), Tooltip("달리기 근육 수축")] private float sprintFlex = 0.021f;
        [SerializeField, Min(0.1f), Tooltip("걸음 빈도 (Hz)")] private float stepFrequency = 1.8f;
        [SerializeField, Min(0.1f), Tooltip("달리기 걸음 빈도 (Hz)")] private float sprintStepFrequency = 3f;
        [SerializeField, Min(0f), Tooltip("걸음 흔들림 각도")] private float stepSwing = 0.36f;
        [SerializeField, Min(0f), Tooltip("충전 중 추가 박동 수축")] private float fillFlutter = 0.0072f;
        [SerializeField, Min(0f), Tooltip("박동 수축")] private float pulseFlex = 0.0072f;
        [SerializeField, Min(0f), Tooltip("빈 혈액 위축")] private float emptyThin = 0.03f;

        private Rigidbody2D _body;
        private float _stepPhase;

        protected override Vector2 DefaultPivot => new(0.4f, 0.9f);

        protected override void Awake()
        {
            base.Awake();
            if (player == null) player = FindAnyObjectByType<PlayerMove>();
            if (player != null) _body = player.GetComponent<Rigidbody2D>();
        }

        protected override OrganPose Evaluate(float deltaTime)
        {
            bool walking = player != null && player.isActiveAndEnabled && _body != null && _body.linearVelocity.sqrMagnitude > 0.01f;
            bool sprinting = walking && player.IsSprinting;
            float stride = 0f;
            if (walking)
            {
                float stepRate = sprinting ? sprintStepFrequency : stepFrequency;
                _stepPhase = Mathf.Repeat(_stepPhase + deltaTime * stepRate, 1f);
                stride = Mathf.Sin(_stepPhase * 2f * Mathf.PI);
            }

            float flex = Mathf.Abs(stride) * (sprinting ? sprintFlex : walkFlex);
            flex += Pulse * (pulseFlex + fillFlutter * Filling);
            float thin = emptyThin * (1f - Vitality);
            OrganPose pose = OrganPose.Rest;
            pose.Scale = new Vector2(1f + flex - thin, 1f - 0.6f * flex);
            pose.Angle = stepSwing * stride;
            return pose;
        }
    }
}
