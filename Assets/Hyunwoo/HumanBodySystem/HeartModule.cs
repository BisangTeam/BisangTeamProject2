using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem
{
    [DefaultExecutionOrder(-10)] 
    public class HeartModule : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float twoOrganNetGainPerSecond = 0.1f;
        [SerializeField, Min(0f)] private float defaultGetBloodValue = 5f;
        [SerializeField, Min(0.05f)] private float delaySeconds = 2f;

        [Header("기관을 많이 이으면 (과부하)")]
        [Tooltip("이 수 이상 이으면 심장이 버티지 못한다. 그보다 적으면 예전과 똑같이 나눠 준다")]
        [SerializeField, Min(2)] private int overloadFrom = 3;
        [Tooltip("과부하일 때 기관마다 받는 피 = 그 기관이 저절로 빠지는 양 × 이 값. 1보다 작으면 이어 둔 기관의 피가 조금씩 준다. " +
                 "overloadFrom개일 때가 첫 값이고, 하나 더 늘 때마다 다음 값을 쓴다 (마지막 값이 끝까지 간다)")]
        [SerializeField] private float[] overloadSupplyRatio = { 0.7f, 0.5f, 0.35f };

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
            if (Overloaded(out float ratio))
                DistributeOverloaded(ratio, pumped / advance, pulseStart, beats > 0 ? bloodPerBeat : 0f);
            else
                DistributeBlood(bloodPerBeat * pumped, pulseStart, beats > 0 ? bloodPerBeat : 0f);
            for (int i = 0; i < beats; i++) Beat?.Invoke();
        }

        // 이은 기관이 overloadFrom개 이상이면 과부하. 그 수에 맞는 비율을 돌려준다.
        private bool Overloaded(out float ratio)
        {
            ratio = 1f;
            int extra = _organs.Count - overloadFrom;
            if (extra < 0 || overloadSupplyRatio == null || overloadSupplyRatio.Length == 0) return false;
            ratio = Mathf.Max(0f, overloadSupplyRatio[Mathf.Min(extra, overloadSupplyRatio.Length - 1)]);
            return true;
        }

        // 과부하: 박동 모양(pumpShape, 한 박 평균 1)은 그대로 두고, 기관마다 저절로 빠지는 양의 ratio배만 보낸다.
        // ratio < 1이면 이어 둔 기관마다 (1 - ratio) × 빠지는 양만큼 1초에 준다.
        private void DistributeOverloaded(float ratio, float pumpShape, double? pulseStart, float bloodPerBeat)
        {
            float dt = Time.deltaTime;
            float bonusShare = _organs.Count > 0 ? bloodPerBeat * ratio / _organs.Count : 0f;
            foreach (var organ in _organs)
                organ.ReceiveFromHeart(organ.NaturalDrainPerSecond * ratio * pumpShape * dt, pulseStart, bonusShare * 0.5f);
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
