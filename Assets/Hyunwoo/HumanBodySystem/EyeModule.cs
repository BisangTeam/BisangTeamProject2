using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public class EyeModule : AbstractViscera
    {
        [SerializeField] private RaycastRenderer2D raycastRenderer;
        [SerializeField] private bool smoothBloodVision;

        private const float VisionResponseSeconds = 0.15f;
        private float? _currentShadowStrength;

        protected override void WorkFunction(int index, float abillityValue)
        {
            if (!smoothBloodVision)
            {
                raycastRenderer.ShadowStrength = abillityValue;
                return;
            }

            float target = abillityValue;
            if (index > 0)
            {
                GaugeStruct previous = wantGaugeList[index - 1];
                float fraction = Mathf.InverseLerp(previous.needBloodGauge, wantGaugeList[index].needBloodGauge, BloodGauge);
                target = Mathf.Lerp(previous.abillityValue, abillityValue, fraction);
            }

            // 혈액팩처럼 한 번에 많이 채워도 화면은 잠깐에 걸쳐 적응한다.
            float blend = 1f - Mathf.Exp(-Time.deltaTime / VisionResponseSeconds);
            float strength = Mathf.Lerp(_currentShadowStrength ?? target, target, blend);
            _currentShadowStrength = strength;
            raycastRenderer.ShadowStrength = strength;
        }
    }
}
