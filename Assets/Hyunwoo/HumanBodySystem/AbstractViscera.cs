using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.HumanBodySystem
{
    [Serializable]
    public struct GaugeStruct
    {
        public float needBloodGauge;
        [FormerlySerializedAs("abillityValue")] public float abilityValue;
    }

    public abstract class AbstractViscera : MonoBehaviour, IBloodReservoir
    {
        [Header("기관별 혈액 최대치")]
        [SerializeField, Min(0.01f)] private float maxGauge = 100f;

        [Header("게임 시작 시 기관별 혈액량")]
        [FormerlySerializedAs("defaultBloodGague"), SerializeField] private float startingBlood;

        [Header("1회 혈액 소모량")]
        [SerializeField, Min(0f)] protected float reduceGauge = 1f;

        [Header("혈액 소모 간격(초)")]
        [SerializeField, Min(0.05f)] protected float updateTime = 0.1f;
        
        [Header("기관별 능력 단계 수 && 각 단계에 필요한 최소 혈액량")]
        [SerializeField] protected List<GaugeStruct> wantGaugeList; 

        [Header("Components")]
        [SerializeField] private JanggiGuage gaugeUI;
        
        private HeartModule _heartModule;
        private float _bloodGauge;

        private float _elapsed;
        public float Capacity => maxGauge;
        internal float NaturalDrainPerSecond => reduceGauge / Mathf.Max(0.05f, updateTime);
        internal bool FirstBeatPending { get; set; }
        public float BloodGaugeRatio => Capacity > 0f ? BloodGauge / Capacity : 0f;
        public event Action OnBloodGaugeChanged;
        public float BloodGauge
        {
            get => _bloodGauge;
            set
            {
                float previous = _bloodGauge;
                _bloodGauge = Mathf.Clamp(value, 0f, Capacity);
                if (!Mathf.Approximately(previous, _bloodGauge))
                    OnBloodGaugeChanged?.Invoke();
            }
        }

        internal double HeartBeatsElapsed => _heartModule != null ? _heartModule.ElapsedBeats : 0d;
        internal double LastPulseBeat { get; private set; } = double.NegativeInfinity;
        public bool ConnectedToHeart => _heartModule != null && _heartModule.IsConnected(this);
        public event Action BloodSupplied;
        protected virtual float DrainRateMultiplier => 1f;
        protected virtual float GetAbilityGauge() => BloodGauge;

        public void InsertBlood(float value)
        {
            BloodGauge += value;
        }

        private void Start()
        {
            if (gaugeUI != null) OnBloodGaugeChanged += RefreshGauge;
            BloodGauge = startingBlood;
            RefreshGauge();
        }
        
        private void Update()
        {
            if (reduceGauge <= 0f) return;
            float interval = Mathf.Max(0.05f, updateTime);
            _elapsed += Time.deltaTime * DrainRateMultiplier;
            int ticks = Mathf.FloorToInt(_elapsed / interval);
            if (ticks == 0) return;
            _elapsed -= ticks * interval;
            BloodGauge -= ticks * reduceGauge;
        }

        private void RefreshGauge()
        {
            if (gaugeUI != null) gaugeUI.Gauge = 100f * BloodGaugeRatio;
        }

        internal void ReceiveFromHeart(float share, double? pulseStart, float firstBeatBonus)
        {
            if (FirstBeatPending && firstBeatBonus > 0f)
            {
                share += firstBeatBonus;
                FirstBeatPending = false;
            }
            if (share <= 0f || BloodGauge >= Capacity) return;
            BloodGauge += share;
            // 연결 직후 첫 혈류를 바로 보여주고, 이후에는 심장의 큰 박동에 맞춘다.
            if (!pulseStart.HasValue && !double.IsNegativeInfinity(LastPulseBeat)) return;
            LastPulseBeat = pulseStart ?? HeartBeatsElapsed;
            BloodSupplied?.Invoke();
        }

        public void ApplyAbility()
        {
            if (wantGaugeList == null || wantGaugeList.Count == 0) return;
            float gauge = GetAbilityGauge();
            int index = 0;
            while (index < wantGaugeList.Count - 1 && gauge > wantGaugeList[index].needBloodGauge)
                index++;
            ApplyBloodStage(index, wantGaugeList[index].abilityValue);
        }
        
        protected abstract void ApplyBloodStage(int index, float abilityValue);

        internal void SetHeart(HeartModule heart)
        {
            _heartModule = heart;
        }

        internal void SetDrainRelativeTo(AbstractViscera reference, float ratio)
        {
            updateTime = reference.updateTime;
            reduceGauge = reference.reduceGauge * ratio;
        }

        public void ConnectionBlood()
        {
            if (_heartModule != null && _heartModule.Connect(this))
                FirstBeatPending = true;
        }

        public void DisConnectionBlood()
        {
            if (_heartModule != null) _heartModule.Disconnect(this);
            FirstBeatPending = false;
            LastPulseBeat = double.NegativeInfinity;
        }
        protected virtual void OnDestroy()
        {
            DisConnectionBlood();
            OnBloodGaugeChanged -= RefreshGauge;
        }
    }
}
