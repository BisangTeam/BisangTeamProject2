using Seonho._01.Scripts.StereophonicSound;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    public class EarModule : AbstractViscera
    {
        [SerializeField] private LoudPos loudPos;

        protected override void ApplyBloodStage(int index, float abilityValue)
        {
            loudPos.EarBlood = BloodGaugeRatio;
        }
    }
}