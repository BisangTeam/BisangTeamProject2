using UnityEngine;

namespace Hyunwoo.HumanBodySystem.Motion
{
    // 귀는 혈액이 줄면 처지고, 공급 박동이 도착하면 잠깐 들린다.
    public sealed class EarTwitchMotion : OrganMotion
    {
        [SerializeField, Min(0f), Tooltip("평소 기울임 각도")] private float idleSway = 0.72f;
        [SerializeField, Min(0f), Tooltip("박동 씰룩임 각도")] private float pulseTwitch = 1.08f;
        [SerializeField, Min(0f), Tooltip("충전 중 추가 박동 각도")] private float fillTwitch = 2.16f;
        [SerializeField, Tooltip("빈 혈액 처짐 각도")] private float emptyDroop = 1f;

        protected override Vector2 DefaultPivot => new(0.12f, 0.45f);

        protected override OrganPose Evaluate(float deltaTime)
        {
            OrganPose pose = OrganPose.Rest;
            float sway = Mathf.Sin(Time.time * 2f) * idleSway;
            pose.Angle = sway + Pulse * (pulseTwitch + fillTwitch * Filling) - emptyDroop * (1f - Vitality);
            return pose;
        }
    }
}
