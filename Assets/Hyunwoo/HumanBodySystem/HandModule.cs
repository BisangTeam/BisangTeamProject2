using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public sealed class HandModule : AbstractViscera
    {
        [SerializeField, Min(0f)] private float bloodPerMark = 5f;
        private bool _markAbilityEnabled;

        public bool CanMark => _markAbilityEnabled && BloodGauge >= bloodPerMark;

        public void SpendBloodForMark()
        {
            BloodGauge -= bloodPerMark;
        }

        protected override void ApplyBloodStage(int index, float abilityValue)
        {
            _markAbilityEnabled = abilityValue > 0f;
        }
    }
}
