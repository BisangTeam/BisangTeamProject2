using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 심장 UI의 큰 박동에 맞춰 낮은 박동음을 낸다. 07이 가까울수록 커지고, 쫓기거나 07이 숨은 곳을 뒤질 때는 크게 뛴다.
    // 예전 07(StalkerAI)과 JUN의 07(TemporaryMonsterAI) 중 연결된 것을 본다.
    public sealed class HeartbeatAudio : MonoBehaviour
    {
        [SerializeField] private Heartbeat heartbeat;
        [SerializeField] private StalkerAI stalker;
        [SerializeField] private TemporaryMonsterAI enemy;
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

        private float Near()
        {
            if (enemy != null && enemy.isActiveAndEnabled)
            {
                float near = 1f - Mathf.Clamp01(enemy.DistanceToPlayer / nearDistance);
                if (enemy.Hunting) near = Mathf.Max(near, 0.85f);
                else if (enemy.CurrentState == TemporaryMonsterAI.State.Search) near = Mathf.Max(near, 0.5f);
                if (enemy.Checking != null) near = 1f;
                return near;
            }
            if (stalker != null && stalker.isActiveAndEnabled && stalker.Current != StalkerAI.Mode.Dormant)
                return 1f - Mathf.Clamp01(stalker.DistanceToPlayer / nearDistance);
            return 0f;
        }

        private void Thump()
        {
            if (AudioHub.Instance == null) return;
            float volume = Mathf.Clamp01(Mathf.Lerp(calmVolume, nearVolume, Near()) + Boost);
            AudioHub.Instance.Play2D(ProcAudio.HeartThump, volume, Random.Range(0.96f, 1.02f));
        }
    }
}
