using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 기존 씬의 카메라 높이 연결점. CCTV 촬영 도구가 촬영할 때만 눈높이를 바꾼다.
    public sealed class LowBloodPulse : MonoBehaviour
    {
        public float HeightOffset { get; private set; }

        public void SetCaptureHeight(float heightOffset)
        {
            HeightOffset = heightOffset;
        }
    }
}
