using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 07 숨소리의 거리감 (2026-12-05). 숨소리는 07의 자식 LoudPlace에서 나고, 크기와 먹먹함은 원선호의 LoudPos가 정한다
    // (벽을 돌아가는 길 거리로 1.5~12유닛 사이를 곧게 줄이고, 귀의 피로만 높은 소리를 깎는다).
    // 그래서 귀에 피가 가득하면 멀리 있어도 높은 소리가 그대로 남아 가까이 있는 것처럼 들렸다.
    // LoudPos가 매 프레임 정한 값 위에 거리감(EventTuning '07 소리' → 거리감)을 한 번 더 건다. LoudPos는 고치지 않는다.
    //  · 크기: (가까운 거리 / 거리)^(줄어드는 정도 × 숨소리 거리감 세기). LoudPos가 이미 곧게 줄이므로 약하게 건다.
    //  · 높은 소리: 거리로 깎은 주파수와 LoudPos(귀)가 정한 주파수 가운데 낮은 쪽. 사이에 벽이 있으면 더 깎는다.
    // LoudPos가 Update에서 값을 정한 뒤에 돌도록 LateUpdate에서 고친다.
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public sealed class MonsterBreathDistance : MonoBehaviour
    {
        [Tooltip("소리를 듣는 자리. 비워 두면 AudioHub의 Listener (Map Player)")]
        [SerializeField] private Transform listener;
        [Tooltip("거리감 값과 벽 레이어를 읽을 07의 소리. 비워 두면 부모에서 찾는다")]
        [SerializeField] private MonsterSounds sounds;
        [Tooltip("벽이 생기거나 사라질 때 크기·높은 소리가 바뀌는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float smoothing = 0.2f;

        private static DistanceFeel _fallback;
        private AudioSource _source;
        private AudioLowPassFilter _filter;
        private float _gain = 1f, _cutoff = 22000f;
        private float _wroteVolume = -1f, _wroteCutoff = -1f;
        private float _baseVolume, _baseCutoff = 22000f;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _filter = GetComponent<AudioLowPassFilter>();
            if (sounds == null) sounds = GetComponentInParent<MonsterSounds>(true);
        }

        private void LateUpdate()
        {
            if (listener == null && AudioHub.Instance != null) listener = AudioHub.Instance.Listener;
            if (listener == null) return;

            // LoudPos가 이번 프레임에 값을 다시 정했으면 그 값을, 아니면(LoudPos가 꺼져 있으면) 지난번 바탕값을 쓴다.
            // 그래야 이미 줄인 값을 또 줄여 점점 작아지지 않는다.
            if (!Mathf.Approximately(_source.volume, _wroteVolume)) _baseVolume = _source.volume;
            if (!Mathf.Approximately(_filter.cutoffFrequency, _wroteCutoff)) _baseCutoff = _filter.cutoffFrequency;

            DistanceFeel feel = sounds != null ? sounds.Feel : (_fallback ??= new DistanceFeel());
            float share = sounds != null ? sounds.BreathRolloff : 0.6f;
            int walls = sounds != null ? sounds.WallMask : 1 << 3;
            Vector2 at = transform.position, ear = listener.position;
            float distance = Vector2.Distance(at, ear);
            float gain = feel.Gain(distance, 0f, share);
            float cutoff = feel.Cutoff(distance);
            // 숨소리의 벽 너머 크기는 LoudPos가 길 거리와 모퉁이로 이미 줄인다. 여기서는 높은 소리만 더 깎는다.
            if (walls != 0 && distance > 0.3f && Physics2D.Linecast(ear, at, walls)) cutoff *= feel.behindWallCutoff;

            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / smoothing);
            _gain = Mathf.Lerp(_gain, gain, blend);
            _cutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(_cutoff), Mathf.Log(cutoff), blend));

            _wroteVolume = _baseVolume * _gain;
            _wroteCutoff = Mathf.Clamp(Mathf.Min(_baseCutoff, _cutoff), 10f, 22000f);
            _source.volume = _wroteVolume;
            _filter.cutoffFrequency = _wroteCutoff;
        }
    }
}
