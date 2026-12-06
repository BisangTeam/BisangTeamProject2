using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    [DefaultExecutionOrder(-10)] // 장기가 혈액을 소모한 뒤, 혈관과 게이지를 그리기 전에 공급한다.
    public class HeartModule : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float twoOrganNetGainPerSecond = 0.1f;
        [SerializeField, Min(0f)] private float defaultGetBloodValue = 5f;
        [SerializeField, Min(0.05f)] private float delaySeconds = 2f;

        private readonly HashSet<AbstractViscera> _organs = new();
        private Heartbeat _heartbeat;
        private float? _supplyPerSecond;
        internal double ElapsedBeats { get; private set; }
        public event Action Beat;

        internal bool IsConnected(AbstractViscera organ) => _organs.Contains(organ);
        internal bool Connect(AbstractViscera organ) => _organs.Add(organ);
        internal void Disconnect(AbstractViscera organ) => _organs.Remove(organ);

        internal void ConfigureSupply(float eyeDrainPerSecond)
        {
            _supplyPerSecond = 2f * (eyeDrainPerSecond + twoOrganNetGainPerSecond);
        }

        private void Awake() => _heartbeat = GetComponent<Heartbeat>();

        private void LateUpdate()
        {
            float advance;
            float pumped;
            float phase;
            int beats;
            if (_heartbeat != null)
            {
                if (!_heartbeat.isActiveAndEnabled) return;
                advance = _heartbeat.BeatAdvance;
                beats = _heartbeat.StrongBeatsThisFrame;
                phase = _heartbeat.PhaseSinceStrongBeat;
                pumped = PumpedAt(phase) - PumpedAt(phase - advance);
            }
            else
            {
                advance = Time.deltaTime / Mathf.Max(0.05f, delaySeconds);
                double next = ElapsedBeats + advance;
                beats = (int)(Math.Floor(next) - Math.Floor(ElapsedBeats));
                phase = (float)(next - Math.Floor(next));
                pumped = advance;
            }

            if (advance <= 0f) return;
            ElapsedBeats += advance;
            double? pulseStart = beats > 0 ? ElapsedBeats - phase : null;
            float bloodPerBeat = _supplyPerSecond.HasValue
                ? _supplyPerSecond.Value * (Time.deltaTime / advance)
                : defaultGetBloodValue;
            DistributeBlood(bloodPerBeat * pumped, pulseStart, beats > 0 ? bloodPerBeat : 0f);
            for (int i = 0; i < beats; i++) Beat?.Invoke();
        }

        private static float PumpedAt(float phase)
        {
            float cycles = Mathf.Floor(phase);
            float fraction = phase - cycles;
            return cycles + 0.4f * fraction + 0.6f * Mathf.SmoothStep(0f, 1f, fraction / 0.35f);
        }

        public void DistributeBlood(float total) => DistributeBlood(total, ElapsedBeats, 0f);

        private void DistributeBlood(float total, double? pulseStart, float firstBeatBonus)
        {
            if (total <= 0f || _organs.Count == 0) return;

            float share = total / _organs.Count;
            float bonusShare = firstBeatBonus / _organs.Count;
            foreach (var organ in _organs)
                organ.ReceiveFromHeart(share, pulseStart, bonusShare);
        }
    }
}
