using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    // LateUpdate에서 심장(-10)이 공급한 혈액까지 반영한 뒤 1인칭 화면(0)을 그린다.
    [DefaultExecutionOrder(-5)]
    public class EyeModule : AbstractViscera
    {
        [SerializeField] private RaycastRenderer2D raycastRenderer;
        [SerializeField] private bool smoothBloodVision;

        private const float MinimumVisionRatio = 0.27f;
        private const float VisionResponseSeconds = 0.15f;
        private const float FullVisionRecoverySeconds = 0.8f;
        private const float PulseBandWidth = 3f * (1f - MinimumVisionRatio);
        private float? _visionGauge;
        private float? _currentShadowStrength;
        private float _adaptedBloodRatio;

        private void LateUpdate()
        {
            if (raycastRenderer == null) return;

            _adaptedBloodRatio = Mathf.Min(BloodGaugeRatio, _adaptedBloodRatio + Time.deltaTime / FullVisionRecoverySeconds);
            raycastRenderer.EyeVisibility = GetVisionRatio(_adaptedBloodRatio);
        }

        private static float GetVisionRatio(float bloodRatio) => Mathf.Lerp(MinimumVisionRatio, 1f, bloodRatio);

        protected override float GetAbilityGauge()
        {
            float ratio = BloodGaugeRatio;
            float visionGauge = Capacity * GetVisionRatio(ratio);
            if (smoothBloodVision && ConnectedToHeart && _visionGauge.HasValue)
            {
                // 한 박동 안의 출렁임은 무시하되, 피가 비거나 가득 차면 시야도 끝값에 닿는다.
                float upperBound = visionGauge + PulseBandWidth * ratio;
                visionGauge = Mathf.Clamp(_visionGauge.Value, upperBound - PulseBandWidth, upperBound);
            }
            _visionGauge = visionGauge;
            return visionGauge;
        }

        protected override void ApplyBloodStage(int index, float abilityValue)
        {
            if (raycastRenderer == null) return;

            float target = abilityValue;
            if (index > 0)
            {
                GaugeStruct previous = wantGaugeList[index - 1];
                float fraction = Mathf.InverseLerp(previous.needBloodGauge, wantGaugeList[index].needBloodGauge, _visionGauge.Value);
                target = Mathf.Lerp(previous.abilityValue, abilityValue, fraction);
            }

            // 혈액팩처럼 한 번에 많이 채워도 화면은 잠깐에 걸쳐 적응한다.
            float blend = 1f - Mathf.Exp(-Time.deltaTime / VisionResponseSeconds);
            float strength = Mathf.Lerp(_currentShadowStrength ?? target, target, blend);
            _currentShadowStrength = strength;
            raycastRenderer.ShadowStrength = strength;
        }
    }
}
