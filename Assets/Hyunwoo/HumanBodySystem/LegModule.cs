using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public class LegModule : AbstractViscera
    {
        [SerializeField] private PlayerMove playerMove;
        [SerializeField, Min(1f), InspectorName("달리기 속도 배율")] private float sprintSpeedMultiplier = 1.7f;
        [SerializeField, Min(1f), InspectorName("달리기 혈액 소모 배율")] private float sprintDrainMultiplier = 2f;
        [Tooltip("다리 혈액이 가장 낮은 단계일 때 A/D 회전 속도 배율. 가장 높은 단계에서는 1")]
        [SerializeField, Range(0.1f, 1f), InspectorName("피 없을 때 회전 속도 배율")] private float emptyTurnMultiplier = 0.45f;

        protected override float DrainRateMultiplier =>
            playerMove != null && playerMove.IsSprinting ? sprintDrainMultiplier : 1f;

        protected override void ApplyBloodStage(int index, float walkSpeed)
        {
            playerMove.MoveSpeed = walkSpeed;
            playerMove.SprintSpeed = BloodGauge > 0f ? walkSpeed * sprintSpeedMultiplier : 0f;
            playerMove.TurnSpeedMultiplier = TurnMultiplier(walkSpeed);
        }

        // 걷는 속도가 단계표의 어디쯤인지에 맞춰 회전도 같이 빨라진다.
        private float TurnMultiplier(float walkSpeed)
        {
            float slowest = wantGaugeList[0].abilityValue;
            float fastest = wantGaugeList[wantGaugeList.Count - 1].abilityValue;
            float t = Mathf.Approximately(slowest, fastest) ? 1f : Mathf.InverseLerp(slowest, fastest, walkSpeed);
            return Mathf.Lerp(emptyTurnMultiplier, 1f, t);
        }
    }
}
