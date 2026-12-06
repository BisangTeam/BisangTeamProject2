using UnityEngine;

namespace Hyunwoo.HumanBodySystem.Motion
{
    // 손은 손목을 중심으로 떤다. 떨림은 충전할 때 커지고 피가 부족하면 손끝이 처진다.
    public sealed class HandTremorMotion : OrganMotion
    {
        [SerializeField, Min(0f), Tooltip("평소 떨림 각도. 혈액이 없으면 두 배로 굵게 떤다.")] private float idleTremor = 0.27f;
        [SerializeField, Min(0f), Tooltip("혈액 충전 떨림 각도")] private float fillTremor = 1.44f;
        [SerializeField, Min(0.1f), Tooltip("떨림 속도 (Hz)")] private float tremorFrequency = 9f;
        [SerializeField, Min(0f), Tooltip("박동 경련 각도")] private float pulseTwitch = 0.72f;
        [SerializeField, Tooltip("빈 혈액 처짐 각도")] private float emptyDroop = 1.2f;

        protected override Vector2 DefaultPivot => new(0.93f, 0.45f);

        protected override OrganPose Evaluate(float deltaTime)
        {
            float shake = Mathf.Sin(Time.time * 2f * Mathf.PI * tremorFrequency);
            float weakness = 1f - Vitality;
            float strength = idleTremor * (1f + weakness) + fillTremor * Filling;
            OrganPose pose = OrganPose.Rest;
            pose.Angle = shake * strength + pulseTwitch * Pulse + emptyDroop * weakness;
            return pose;
        }
    }
}
