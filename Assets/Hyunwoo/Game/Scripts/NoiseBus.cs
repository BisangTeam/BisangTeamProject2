using System;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 플레이어 발소리, 문, 차단기 경보처럼 07이 들을 수 있는 소리를 알린다.
    public static class NoiseBus
    {
        public static event Action<Vector2, float> Heard;

        public static void Emit(Vector2 position, float radius)
        {
            if (radius > 0f) Heard?.Invoke(position, radius);
        }
    }
}
