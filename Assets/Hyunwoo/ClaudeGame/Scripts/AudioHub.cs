using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 배경 소음, 2D 효과음, 위치가 있는 효과음을 한 곳에서 낸다.
    public sealed class AudioHub : MonoBehaviour
    {
        public static AudioHub Instance { get; private set; }

        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.9f;
        [SerializeField] private AudioClip pageTurn;

        [Header("멀리서 들리는 소리")]
        [SerializeField] private Transform listener;
        [SerializeField] private Vector2 distantInterval = new(28f, 55f);
        [SerializeField] private Transform[] distantPoints;

        private readonly List<AudioSource> _pool = new();
        private AudioSource _ambience;
        private AudioSource _ui;
        private float _nextDistant;
        private int _cursor;

        public AudioClip PageTurn => pageTurn;
        public bool DistantSounds { get; set; } = true;

        private void Awake()
        {
            Instance = this;
            _ambience = MakeSource("Ambience", 0f);
            _ambience.clip = ProcAudio.RoomTone;
            _ambience.loop = true;
            _ambience.volume = ambienceVolume;
            _ambience.Play();
            _ui = MakeSource("UI", 0f);
            for (int i = 0; i < 10; i++) _pool.Add(MakeSource("Spatial " + i, 1f));
            _nextDistant = Time.time + Random.Range(distantInterval.x, distantInterval.y) * 0.5f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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

        public void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            _ui.pitch = pitch;
            _ui.PlayOneShot(clip, volume * effectsVolume);
        }

        public AudioSource PlayAt(AudioClip clip, Vector2 position, float volume = 1f, float pitch = 1f, float maxDistance = 18f)
        {
            if (clip == null) return null;
            AudioSource source = _pool[_cursor];
            _cursor = (_cursor + 1) % _pool.Count;
            source.Stop();
            source.loop = false;
            source.transform.position = new Vector3(position.x, position.y, 0f);
            source.clip = clip;
            source.volume = volume * effectsVolume;
            source.pitch = pitch;
            source.maxDistance = maxDistance;
            source.Play();
            return source;
        }

        // 경보처럼 일정 시간 반복되는 소리. 끝나면 풀로 돌아간다.
        public AudioSource LoopAt(AudioClip clip, Vector2 position, float volume, float seconds, float maxDistance = 30f)
        {
            AudioSource source = PlayAt(clip, position, volume, 1f, maxDistance);
            if (source == null) return null;
            source.loop = true;
            if (seconds > 0f) StartCoroutine(StopLater(source, clip, seconds));
            return source;
        }

        private System.Collections.IEnumerator StopLater(AudioSource source, AudioClip clip, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (source != null && source.clip == clip) source.loop = false;
        }

        public void SetAmbience(float volumeScale) => _ambience.volume = ambienceVolume * volumeScale;

        private void Update()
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
