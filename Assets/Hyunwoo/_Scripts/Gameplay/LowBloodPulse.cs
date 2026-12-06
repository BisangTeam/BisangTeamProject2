using UnityEngine;

namespace Hyunwoo._Scripts.Gameplay
{
    public sealed class LowBloodPulse : MonoBehaviour
    {
        public float HeightOffset { get; private set; }

        public void SetCaptureHeight(float heightOffset)
        {
            HeightOffset = heightOffset;
        }
    }
}