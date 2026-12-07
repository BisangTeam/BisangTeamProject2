using UnityEngine;

namespace Hyunwoo.HumanBodySystem.Motion
{
    public sealed class BrainThrobMotion : OrganMotion
    {
        [SerializeField, Min(0f), Tooltip("박동 팽창")] private float pulseSwell = 0.027f;
        [SerializeField, Min(0f), Tooltip("호흡으로 변하는 크기")] private float breath = 0.0072f;
        [SerializeField, Min(0.5f), Tooltip("호흡 주기 (초)")] private float breathPeriod = 4.2f;
        [SerializeField, Min(0f), Tooltip("충전 중 추가 박동 크기")] private float fillBuzz = 0.0108f;
        [SerializeField, Min(0f), Tooltip("빈 혈액 수축")] private float emptyShrink = 0.025f;

        protected override Vector2 DefaultPivot => new(0.5f, 0.1f);

        protected override OrganPose Evaluate(float deltaTime)
        {
            float breathWave = Mathf.Sin(Time.time * 2f * Mathf.PI / breathPeriod);
            float size = 1f + breath * breathWave - emptyShrink * (1f - Vitality);
            size += Pulse * (pulseSwell + fillBuzz * Filling);
            OrganPose pose = OrganPose.Rest;
            pose.Scale = Vector2.one * size;
            return pose;
        }
    }
}
