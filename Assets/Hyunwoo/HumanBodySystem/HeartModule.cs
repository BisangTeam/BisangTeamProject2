using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    // 심장은 한 번 뛸 때마다 bloodPerBeat만큼 피를 보내고, 이어 둔 기관 수로 똑같이 나눈다.
    // 그래서 차는 빠르기는 심박수를 따른다: 1초에 bloodPerBeat × BPM / 60.
    // 기본값(1박 11, 평소 60 BPM)이면 눈 + 귀 둘을 이었을 때 눈이 1초에 0.5씩만 겨우 찬다 (2026-12-07 밸런스).
    [DefaultExecutionOrder(-10)]
    public class HeartModule : MonoBehaviour
    {
        [Tooltip("한 번 뛸 때 보내는 피. 이어 둔 기관 수로 정확히 나눈다")]
        [SerializeField, Min(0f)] private float bloodPerBeat = 11f;
        [Tooltip("Heartbeat가 없을 때 한 박 간격(초)")]
        [SerializeField, Min(0.05f)] private float delaySeconds = 1f;

        private readonly HashSet<AbstractViscera> _organs = new();
        private Heartbeat _heartbeat;
        internal double ElapsedBeats { get; private set; }
        public float BloodPerBeat => bloodPerBeat;
        public event Action Beat;

        internal bool IsConnected(AbstractViscera organ) => _organs.Contains(organ);
        internal bool Connect(AbstractViscera organ) => _organs.Add(organ);
        internal void Disconnect(AbstractViscera organ) => _organs.Remove(organ);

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
            // pumped는 박동 모양을 따라 한 박 동안 합이 1이 된다. 그래서 1초에 보내는 피는 심박수에 비례한다.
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
