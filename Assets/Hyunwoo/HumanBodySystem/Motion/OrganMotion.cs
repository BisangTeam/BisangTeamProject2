using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.HumanBodySystem.Motion
{
    public struct OrganPose
    {
        /// <summary>장기 루트 기준 이동량.</summary>
        public Vector2 Offset;
        /// <summary>움직임 중심 기준 회전(도). 양수는 반시계 방향.</summary>
        public float Angle;
        /// <summary>움직임 중심 기준 크기 배율.</summary>
        public Vector2 Scale;

        public static OrganPose Rest => new OrganPose { Scale = Vector2.one };
    }

    /// <summary>
    /// 장기 그림에 혈액 상태를 따라가는 미세한 움직임을 준다.
    /// 장기 루트는 MedicalHover 떨림과 혈관 연결 판정이 쓰므로, 그 아래 Frame과 Mask만 함께 움직인다.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class OrganMotion : MonoBehaviour
    {
        [SerializeField] private AbstractViscera organ;
        [SerializeField, Tooltip("함께 움직일 그림. 비워 두면 자식 Frame과 Mask를 쓴다.")]
        private RectTransform[] parts;
        [SerializeField, Tooltip("움직임 중심 (그림 안 0~1)")]
        private Vector2 pivot = new(0.5f, 0.5f);

        [Header("혈액 반응")]
        [SerializeField, Min(1f), Tooltip("최대 반응 충전 속도 (초당 %)")]
        private float fullReactionFillRate = 35f;
        [SerializeField, Min(0f), Tooltip("심장에서 출발한 파동이 장기에 도착하는 데 걸리는 박자 수")]
        private float pulseArrivalDelay = 0.9f;

        private readonly Queue<double> _arrivalBeats = new();
        private Vector2[] _restPositions;
        private Quaternion[] _restRotations;
        private Vector3[] _restScales;
        private float _lastBloodRatio;
        private float _ignoreFillUntil;

        protected float Vitality { get; private set; }
        protected float Filling { get; private set; }
        protected float Pulse { get; private set; }
        protected virtual Vector2 DefaultPivot => new(0.5f, 0.5f);

        protected virtual void Reset()
        {
            organ = GetComponent<AbstractViscera>();
            pivot = DefaultPivot;
        }

        protected virtual void Awake()
        {
            if (organ == null) organ = GetComponent<AbstractViscera>();
            if (parts == null || parts.Length == 0)
                parts = new[] { transform.Find("Frame") as RectTransform, transform.Find("Mask") as RectTransform };

            _restPositions = new Vector2[parts.Length];
            _restRotations = new Quaternion[parts.Length];
            _restScales = new Vector3[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                _restPositions[i] = parts[i].anchoredPosition;
                _restRotations[i] = parts[i].localRotation;
                _restScales[i] = parts[i].localScale;
            }
        }

        protected virtual void OnEnable()
        {
            if (organ == null) return;
            organ.BloodSupplied += OnBloodSupplied;
            Vitality = _lastBloodRatio = organ.BloodGaugeRatio;
            Filling = Pulse = 0f;
            // 씬 시작 때 기본 혈액량을 복원하는 동작은 충전 연출에서 제외한다.
            _ignoreFillUntil = Time.time + 0.25f;
        }

        protected virtual void OnDisable()
        {
            if (organ != null) organ.BloodSupplied -= OnBloodSupplied;
            _arrivalBeats.Clear();
            Apply(OrganPose.Rest);
        }

        private void OnBloodSupplied()
        {
            _arrivalBeats.Enqueue(organ.LastPulseBeat + pulseArrivalDelay);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (organ == null || dt <= 0f) return;

            float blood = organ.BloodGaugeRatio;
            Vitality = Mathf.MoveTowards(Vitality, blood, dt * 3f);
            Filling = Mathf.MoveTowards(Filling, 0f, dt * 4f);
            if (Time.time >= _ignoreFillUntil && blood > _lastBloodRatio)
            {
                float gainedPerSecond = (blood - _lastBloodRatio) * 100f / dt;
                Filling = Mathf.Max(Filling, Mathf.Clamp01(gainedPerSecond / fullReactionFillRate));
            }
            _lastBloodRatio = blood;

            Pulse = Mathf.MoveTowards(Pulse, 0f, dt * 4f);
            if (!organ.ConnectedToHeart) _arrivalBeats.Clear();
            while (_arrivalBeats.Count > 0 && organ.HeartBeatsElapsed >= _arrivalBeats.Peek())
            {
                _arrivalBeats.Dequeue();
                Pulse = 1f;
            }
            Apply(Evaluate(dt));
        }

        private void Apply(OrganPose pose)
        {
            if (parts == null || _restScales == null) return;
            Quaternion turn = Quaternion.Euler(0f, 0f, pose.Angle);
            for (int i = 0; i < parts.Length; i++)
            {
                RectTransform part = parts[i];
                if (part == null) continue;

                Vector3 restScale = _restScales[i];
                Vector3 scale = new(restScale.x * pose.Scale.x, restScale.y * pose.Scale.y, restScale.z);
                Quaternion rotation = _restRotations[i] * turn;
                // 움직임 중심이 제자리에 남도록 회전과 크기 변화로 밀린 만큼 위치를 되돌린다.
                Rect rect = part.rect;
                Vector3 center = new((pivot.x - part.pivot.x) * rect.width, (pivot.y - part.pivot.y) * rect.height, 0f);
                Vector3 drift = _restRotations[i] * Vector3.Scale(restScale, center) - rotation * Vector3.Scale(scale, center);

                part.anchoredPosition = _restPositions[i] + (Vector2)drift + pose.Offset;
                part.localRotation = rotation;
                part.localScale = scale;
            }
        }

        protected abstract OrganPose Evaluate(float deltaTime);

    }
}
