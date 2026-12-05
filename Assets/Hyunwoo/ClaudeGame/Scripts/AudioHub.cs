using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 배경 소음, 2D 효과음, 위치가 있는 효과음을 한 곳에서 낸다.
    // 팀이 모은 소리(SoundBank)를 가장 먼저 켜야 다른 컴포넌트가 Awake에서 꺼내 쓸 수 있다.
    [DefaultExecutionOrder(-200)]
    public sealed class AudioHub : MonoBehaviour
    {
        public static AudioHub Instance { get; private set; }

        [SerializeField] private SoundBank bank;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.9f;
        [SerializeField] private AudioClip pageTurn;

        [Header("추격 배경음과 먹먹함")]
        [SerializeField, Range(0f, 1f)] private float chaseVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float underwaterVolume = 0.35f;
        [SerializeField, Range(200f, 4000f)] private float muffledCutoff = 700f;

        [Header("숨어서 귀 기울이기")]
        [Tooltip("숨어 있을 때 방 울림 크기 (평소 대비). 낮출수록 07의 숨소리·발소리가 또렷하다.")]
        [SerializeField, Range(0f, 1f)] private float hiddenAmbience = 0.35f;
        [Tooltip("숨어 있을 때 추격 배경음 크기 (평소 대비)")]
        [SerializeField, Range(0f, 1f)] private float hiddenChase = 0.45f;

        [Header("멀리서 들리는 소리")]
        [SerializeField] private Transform listener;
        [SerializeField] private Vector2 distantInterval = new(28f, 55f);
        [SerializeField] private Transform[] distantPoints;

        private readonly List<AudioSource> _pool = new();
        // 위치가 있는 효과음마다 저역 통과 필터. 07 소리는 거리로 높은 소리를 깎고(PlayShaped), 나머지는 늘 열어 둔다.
        private readonly List<AudioLowPassFilter> _poolFilters = new();
        private readonly List<AudioSource> _flat = new();
        private AudioSource _ambience;
        private AudioSource _chase;
        private AudioSource _underwater;
        private AudioSource _long;
        private Coroutine _fading;
        private AudioLowPassFilter _earFilter;
        private float _nextDistant;
        private int _cursor;
        private int _flatCursor;
        private float _chaseTarget;
        private float _muffle;
        private float _ambienceScale = 1f;
        private float _listening;

        public AudioClip PageTurn => bank != null && bank.Paper != null ? bank.Paper : pageTurn;
        public bool DistantSounds { get; set; } = true;

        // 0이면 맑게, 1이면 물속처럼 먹먹하게. 귀의 피가 빠지는 연출이나 붙잡혔을 때 쓴다.
        public float Muffle { get; set; }

        // 사물함 같은 데 숨어 있으면 바깥 소리가 조금 막힌다.
        public bool Hidden { get; set; }
        // 소리를 듣는 자리 (Map Player)
        public Transform Listener => listener;

        private void Awake()
        {
            Instance = this;
            if (bank != null) bank.Activate();
            _ambience = MakeSource("Ambience", 0f);
            _ambience.clip = ProcAudio.RoomTone;
            _ambience.loop = true;
            _ambience.volume = ambienceVolume;
            _ambience.Play();
            for (int i = 0; i < 4; i++) _flat.Add(MakeSource("UI " + i, 0f));
            for (int i = 0; i < 10; i++)
            {
                AudioSource spatial = MakeSource("Spatial " + i, 1f);
                AudioLowPassFilter filter = spatial.gameObject.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = 22000f;
                _pool.Add(spatial);
                _poolFilters.Add(filter);
            }
            _chase = MakeLoop("Chase", bank != null ? bank.Chase : null);
            _underwater = MakeLoop("Underwater", bank != null ? bank.Underwater : null);
            _nextDistant = Time.time + Random.Range(distantInterval.x, distantInterval.y) * 0.5f;
        }

        private void Start()
        {
            // 귀 필터는 전체 소리가 모이는 리스너에 단다. 꺼 둔 리스너(Main Camera·미니맵)에 달면 아무것도 걸러지지 않는다.
            AudioListener ear = null;
            if (listener != null && listener.TryGetComponent(out AudioListener own) && own.isActiveAndEnabled) ear = own;
            if (ear == null)
                foreach (AudioListener candidate in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                    if (candidate.isActiveAndEnabled)
                    {
                        ear = candidate;
                        break;
                    }
            if (ear == null) return;
            if (!ear.TryGetComponent(out _earFilter)) _earFilter = ear.gameObject.AddComponent<AudioLowPassFilter>();
            _earFilter.cutoffFrequency = 22000f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (bank != null) bank.Deactivate();
        }

        private AudioSource MakeSource(string sourceName, float spatial)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 18f;
            source.dopplerLevel = 0f;
            return source;
        }

        private AudioSource MakeLoop(string sourceName, AudioClip clip)
        {
            if (clip == null) return null;
            AudioSource source = MakeSource(sourceName, 0f);
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            return source;
        }

        public void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            // 음높이를 바꿔 내는 소리끼리 섞이지 않게 2D 음원도 돌려 쓴다.
            AudioSource source = _flat[_flatCursor];
            for (int i = 0; i < _flat.Count && source.isPlaying && !Mathf.Approximately(source.pitch, pitch); i++)
            {
                _flatCursor = (_flatCursor + 1) % _flat.Count;
                source = _flat[_flatCursor];
            }
            source.pitch = pitch;
            source.PlayOneShot(clip, volume * effectsVolume);
        }

        // 긴 소리를 잠깐만 틀고 서서히 줄인다. 이명처럼 끝까지 들을 필요가 없는 것에 쓴다.
        public void Play2DFor(AudioClip clip, float volume, float seconds, float fade)
        {
            if (clip == null) return;
            // 짧은 효과음 음원과 따로 둔다. 볼륨을 줄여 가는 동안 다른 소리가 같이 작아지지 않게.
            if (_long == null) _long = MakeSource("Long 2D", 0f);
            if (_fading != null) StopCoroutine(_fading);
            _long.Stop();
            _long.clip = clip;
            _long.volume = volume * effectsVolume;
            _long.Play();
            _fading = StartCoroutine(FadeOut(_long, seconds, fade));
        }

        private IEnumerator FadeOut(AudioSource source, float hold, float fade)
        {
            yield return new WaitForSecondsRealtime(hold);
            float start = source.volume;
            for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(start, 0f, t / fade);
                yield return null;
            }
            source.Stop();
            source.clip = null;
            _fading = null;
        }

        public AudioSource PlayAt(AudioClip clip, Vector2 position, float volume = 1f, float pitch = 1f, float maxDistance = 18f)
        {
            if (clip == null) return null;
            int slot = _cursor;
            AudioSource source = _pool[slot];
            _cursor = (_cursor + 1) % _pool.Count;
            source.Stop();
            _poolFilters[slot].cutoffFrequency = 22000f;
            _lastSlot = slot;
            source.loop = false;
            source.transform.position = new Vector3(position.x, position.y, 0f);
            source.clip = clip;
            source.volume = volume * effectsVolume;
            source.pitch = pitch;
            source.maxDistance = maxDistance;
            source.Play();
            return source;
        }

        // 거리감을 부르는 쪽이 정한 소리 (07 소리, DistanceFeel). 크기와 저역 통과 주파수를 그대로 쓰고,
        // 유니티의 거리 감쇠는 끈다(아주 먼 maxDistance). 좌우 방향감만 유니티가 맡는다.
        public AudioSource PlayShaped(AudioClip clip, Vector2 position, float volume, float pitch, float cutoff)
        {
            AudioSource source = PlayAt(clip, position, Mathf.Min(volume, 1f / Mathf.Max(0.01f, effectsVolume)), pitch, ShapedDistance);
            if (source != null) _poolFilters[_lastSlot].cutoffFrequency = Mathf.Clamp(cutoff, 10f, 22000f);
            return source;
        }

        private const float ShapedDistance = 400f;
        private int _lastSlot;

        // 경보처럼 일정 시간 반복되는 소리. 끝나면 풀로 돌아간다.
        public AudioSource LoopAt(AudioClip clip, Vector2 position, float volume, float seconds, float maxDistance = 30f)
        {
            AudioSource source = PlayAt(clip, position, volume, 1f, maxDistance);
            if (source == null) return null;
            source.loop = true;
            if (seconds > 0f) StartCoroutine(StopLater(source, clip, seconds));
            return source;
        }

        private IEnumerator StopLater(AudioSource source, AudioClip clip, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (source != null && source.clip == clip) source.loop = false;
        }

        public void SetAmbience(float volumeScale)
        {
            _ambienceScale = volumeScale;
            ApplyAmbience();
        }

        private void ApplyAmbience() =>
            _ambience.volume = ambienceVolume * _ambienceScale * Mathf.Lerp(1f, hiddenAmbience, _listening);

        // 07에게 쫓기면 1, 놓치고 찾는 동안은 조금, 평소엔 0
        public void SetChase(float level) => _chaseTarget = Mathf.Clamp01(level);

        private void Update()
        {
            UpdateLayers();
            UpdateDistant();
        }

        private void UpdateLayers()
        {
            float dt = Time.unscaledDeltaTime;
            // 숨으면 바깥 소리 가운데 방 울림과 추격 음악부터 줄여, 귀(EarModule)로 07이 어디 있는지 가늠할 수 있게 한다.
            _listening = Mathf.MoveTowards(_listening, Hidden ? 1f : 0f, dt * 1.2f);
            ApplyAmbience();
            if (_chase != null)
            {
                float target = _chaseTarget * chaseVolume * Mathf.Lerp(1f, hiddenChase, _listening);
                // 쫓길 때는 빨리 올라오고, 끝나면 천천히 빠진다.
                _chase.volume = Mathf.MoveTowards(_chase.volume, target, dt * (target > _chase.volume ? 0.6f : 0.12f));
                if (_chase.volume > 0.001f && !_chase.isPlaying)
                {
                    _chase.time = Random.Range(0f, _chase.clip.length * 0.6f);
                    _chase.Play();
                }
                else if (_chase.volume <= 0.001f && _chase.isPlaying) _chase.Stop();
            }

            float muffle = Mathf.Max(Mathf.Clamp01(Muffle), Hidden ? 0.3f : 0f);
            _muffle = Mathf.MoveTowards(_muffle, muffle, dt * 0.8f);
            if (_earFilter != null)
                _earFilter.cutoffFrequency = Mathf.Lerp(22000f, muffledCutoff, Mathf.Pow(_muffle, 0.5f));
            if (_underwater != null)
            {
                // 물속 소리는 많이 먹먹할 때만 깔린다.
                _underwater.volume = Mathf.Clamp01((_muffle - 0.5f) * 2f) * underwaterVolume;
                if (_underwater.volume > 0.001f && !_underwater.isPlaying) _underwater.Play();
                else if (_underwater.volume <= 0.001f && _underwater.isPlaying) _underwater.Stop();
            }
        }

        private void UpdateDistant()
        {
            if (!DistantSounds || listener == null || distantPoints == null || distantPoints.Length == 0) return;
            if (Time.time < _nextDistant) return;
            _nextDistant = Time.time + Random.Range(distantInterval.x, distantInterval.y);

            // 플레이어와 적당히 떨어진 곳에서 삐걱이거나 두드리는 소리를 낸다.
            Transform best = null;
            for (int tries = 0; tries < 6 && best == null; tries++)
            {
                Transform point = distantPoints[Random.Range(0, distantPoints.Length)];
                float distance = Vector2.Distance(point.position, listener.position);
                if (distance > 5f && distance < 16f) best = point;
            }
            if (best == null) return;
            AudioClip clip = Random.value < 0.6f ? ProcAudio.Creak : ProcAudio.Knock;
            PlayAt(clip, best.position, Random.Range(0.35f, 0.6f), Random.Range(0.85f, 1.1f), 20f);
        }
    }
}
