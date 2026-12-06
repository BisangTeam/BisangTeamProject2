using System;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Display;
using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 07이 가까이 있다는 것을 소리 말고 눈으로도 느끼게 한다. 벽 너머에 있어도 그렇다.
    //  · 07 근처 전등이 흔들린다. 가까울수록 자주 꺼지고, 쫓을 때는 더 넓게 흔들린다 (RaycastLight2D.Disturbance).
    //  · 왼쪽 화면(JUN의 LeftViewSignal)이 07이 가까울수록 지직거린다. 눈이 마주치는 순간 추적 띠가 한 번 굴러간다.
    // 값은 EventTuning의 '07이 가까울 때' (HospitalFlow가 넣어 준다). 07이 꺼지면 전등과 화면을 되돌린다.
    [RequireComponent(typeof(TemporaryMonsterAI))]
    public sealed class MonsterPresence : MonoBehaviour
    {
        [SerializeField, Tooltip("비워 두면 씬에서 찾는다")] private LeftViewSignal signal;

        public EnemyPresence Tuning { get; set; }

        private static EnemyPresence _fallback;
        private TemporaryMonsterAI _ai;
        private Func<Vector2, float, float> _disturb;
        private Vector2 _at;
        private float _rage;
        private float _burstUntil;

        private EnemyPresence T => Tuning ?? (_fallback ??= new EnemyPresence());

        private void Awake()
        {
            _ai = GetComponent<TemporaryMonsterAI>();
            _disturb = Disturb;
            if (signal == null) signal = FindFirstObjectByType<LeftViewSignal>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            _at = transform.position;
            _rage = 0f;
            RaycastLight2D.Disturbance = _disturb;
            _ai.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (RaycastLight2D.Disturbance == _disturb) RaycastLight2D.Disturbance = null;
            _ai.StateChanged -= OnStateChanged;
            if (signal != null) signal.Interference = 0f;
        }

        private void Update()
        {
            _at = transform.position;
            bool hunting = _ai.Hunting;
            // 쫓기 시작하면 금방 오르고, 놓치면 천천히 가라앉는다.
            _rage = Mathf.MoveTowards(_rage, hunting ? 1f : 0f, Time.unscaledDeltaTime * (hunting ? 2f : 0.2f));
            if (signal == null) return;
            if (Time.timeScale <= 0f)
            {
                signal.Interference = 0f;
                return;
            }
            float near = 1f - Mathf.Clamp01(_ai.DistanceToPlayer / Mathf.Max(0.5f, T.signalRange * (1f + 0.3f * _rage)));
            float flutter = Mathf.PerlinNoise(Time.time * 6.1f, 3.7f);
            float level = near * near * T.signalStrength * Mathf.Lerp(0.4f, 1f, flutter);
            if (Time.time < _burstUntil) level = Mathf.Max(level, T.noticeRoll);
            signal.Interference = level;
        }

        private void OnStateChanged(TemporaryMonsterAI.State before, TemporaryMonsterAI.State now)
        {
            if (now != TemporaryMonsterAI.State.Notice || T.noticeRoll <= 0f) return;
            _burstUntil = Time.time + 0.45f;
            if (signal != null) signal.Roll();
        }

        // 전등 자리와 시간으로 밝기 배율을 낸다. 멀면 1(그대로).
        private float Disturb(Vector2 light, float time)
        {
            float range = T.lightRange * (1f + 0.4f * _rage);
            float distance = Vector2.Distance(light, _at);
            if (range <= 0f || distance >= range) return 1f;
            float near = Mathf.SmoothStep(0f, 1f, 1f - distance / range);
            // 전등마다 다른 박자로 끊긴다. 가까울수록 꺼져 있는 시간이 길다.
            float noise = Mathf.PerlinNoise(light.x * 1.7f + time * 9f, light.y * 1.3f + time * 2f);
            float off = noise < Mathf.Lerp(0.3f, 0.6f, near) ? 0.06f : 1f;
            float target = off * Mathf.Lerp(1f, 0.55f, near);
            return Mathf.Lerp(1f, target, T.lightStrength * near);
        }
    }
}
