using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public sealed class HandModule : AbstractViscera
    {
        [SerializeField, Min(0f)] private float bloodPerMark = 5f;

        [Header("소모 배율 (기본 소모량에 곱한다)")]
        [Tooltip("손을 쓰지 않을 때")]
        [SerializeField, Min(0f)] private float idleDrainMultiplier = 0.5f;
        [Tooltip("환풍구를 기거나 문을 열고 미는 따위로 손을 쓸 때")]
        [SerializeField, Min(0f)] private float useDrainMultiplier = 1f;
        [Tooltip("한 번 누르는 조작(문 열기, 손자국)을 한 뒤 '쓰는 중'으로 치는 시간(초)")]
        [SerializeField, Min(0f)] private float useLinger = 0.6f;

        private static HandModule _active;
        private bool _markAbilityEnabled;
        private float _usedUntil = float.NegativeInfinity;

        public bool CanMark => _markAbilityEnabled && BloodGauge >= bloodPerMark;
        public bool InUse => Time.time < _usedUntil;

        protected override float DrainRateMultiplier => InUse ? useDrainMultiplier : idleDrainMultiplier;

        private void OnEnable() => _active = this;

        private void OnDisable()
        {
            if (_active == this) _active = null;
        }

        // 손을 쓰는 동안 매 프레임 부르거나, 한 번 누르는 조작이면 한 번 부른다.
        public void MarkUsed(float seconds = 0f)
        {
            _usedUntil = Mathf.Max(_usedUntil, Time.time + Mathf.Max(seconds, useLinger));
        }

        // 손 참조가 없는 곳(문 열기 따위)에서 부른다.
        public static void MarkActiveUsed(float seconds = 0f)
        {
            if (_active != null) _active.MarkUsed(seconds);
        }

        public void SpendBloodForMark()
        {
            BloodGauge -= bloodPerMark;
            MarkUsed();
        }

        protected override void ApplyBloodStage(int index, float abilityValue)
        {
            _markAbilityEnabled = abilityValue > 0f;
        }
    }
}
