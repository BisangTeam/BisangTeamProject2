using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 심장 UI의 큰 박동에 맞춰 낮은 박동음을 낸다. 07이 가까울수록 커진다.
    public sealed class HeartbeatAudio : MonoBehaviour
    {
        [SerializeField] private Heartbeat heartbeat;
        [SerializeField] private StalkerAI stalker;
        [SerializeField, Range(0f, 1f)] private float calmVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float nearVolume = 0.7f;
        [SerializeField, Min(1f)] private float nearDistance = 7f;

        public float Boost { get; set; }

        private void OnEnable()
        {
            if (heartbeat != null) heartbeat.StrongBeat += Thump;
        }

        private void OnDisable()
        {
            if (heartbeat != null) heartbeat.StrongBeat -= Thump;
        }

        private void Thump()
        {
            if (AudioHub.Instance == null) return;
            float near = 0f;
            if (stalker != null && stalker.isActiveAndEnabled && stalker.Current != StalkerAI.Mode.Dormant)
                near = 1f - Mathf.Clamp01(stalker.DistanceToPlayer / nearDistance);
            float volume = Mathf.Clamp01(Mathf.Lerp(calmVolume, nearVolume, near) + Boost);
            AudioHub.Instance.Play2D(ProcAudio.HeartThump, volume, Random.Range(0.96f, 1.02f));
        }
    }
}
