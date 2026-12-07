using Hyunwoo._Scripts.Gameplay;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public class LegModule : AbstractViscera
    {
        [SerializeField] private PlayerMove playerMove;
        [SerializeField, Min(1f)] private float sprintSpeedMultiplier = 1.7f;
        [SerializeField, Range(0.1f, 1f)] private float emptyTurnMultiplier = 0.45f;

        [Header("소모 배율 (기본 소모량에 곱한다)")]
        [SerializeField, Min(0f)] private float idleDrainMultiplier = 0.5f;
        [SerializeField, Min(0f)] private float walkDrainMultiplier = 1f;
        [SerializeField, Min(0f)] private float runDrainMultiplier = 1.5f;

        protected override float DrainRateMultiplier
        {
            get
            {
                if (playerMove == null || !playerMove.isActiveAndEnabled) return idleDrainMultiplier;
                if (playerMove.IsSprinting) return runDrainMultiplier;
                return playerMove.IsWalking ? walkDrainMultiplier : idleDrainMultiplier;
            }
        }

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
