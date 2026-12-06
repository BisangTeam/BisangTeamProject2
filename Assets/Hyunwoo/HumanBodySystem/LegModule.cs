using Hyunwoo._Scripts.Gameplay;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public class LegModule : AbstractViscera
    {
        [SerializeField] private PlayerMove playerMove;
        [SerializeField, Min(1f)] private float sprintSpeedMultiplier = 1.7f;
        [SerializeField, Min(1f)] private float sprintDrainMultiplier = 2f;
        [SerializeField, Range(0.1f, 1f)] private float emptyTurnMultiplier = 0.45f;

        protected override float DrainRateMultiplier =>
            playerMove != null && playerMove.IsSprinting ? sprintDrainMultiplier : 1f;

        protected override void ApplyBloodStage(int index, float walkSpeed)
        {
            playerMove.MoveSpeed = walkSpeed;
            playerMove.SprintSpeed = BloodGauge > 0f ? walkSpeed * sprintSpeedMultiplier : 0f;
            playerMove.TurnSpeedMultiplier = TurnMultiplier(walkSpeed);
        }

        private float TurnMultiplier(float walkSpeed)
        {
            float slowest = wantGaugeList[0].abilityValue;
            float fastest = wantGaugeList[wantGaugeList.Count - 1].abilityValue;
            float t = Mathf.Approximately(slowest, fastest) ? 1f : Mathf.InverseLerp(slowest, fastest, walkSpeed);
            return Mathf.Lerp(emptyTurnMultiplier, 1f, t);
        }
    }
}
