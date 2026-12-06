using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 플레이어 몸에서 나는 소리: 뛰는 발소리, 뛰고 난 뒤의 가쁜 숨(많이 뛸수록 거칠고 크게), 숨어서 참는 숨, 벽에 부딪히는 소리.
    // 걷는 발소리는 보폭에 맞춰 PlayerInteractor가 한 발씩 낸다.
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerSounds : MonoBehaviour
    {
        [SerializeField] private PlayerMove move;
        [SerializeField] private HidingController2D hiding;
        [SerializeField] private StalkerAI stalker;
        [SerializeField, Tooltip("JUN의 07. 연결돼 있으면 stalker 대신 이것을 본다")] private TemporaryMonsterAI enemy;

        [Header("크기")]
        [SerializeField, Range(0f, 1f)] private float runVolume = 0.5f;
        [Tooltip("숨찬 소리가 가장 거칠 때의 크기. 덜 뛰었으면 작고 차분하게 시작한다")]
        [SerializeField, Range(0f, 1f)] private float tiredVolume = 0.62f;
        [SerializeField, Range(0f, 1f)] private float hiddenVolume = 0.38f;
        [SerializeField, Range(0f, 1f)] private float bumpVolume = 0.65f;

        [Header("언제")]
        [Tooltip("이만큼(초) 뛰면 멈춘 뒤 숨이 가쁘다")]
        [SerializeField, Min(0.5f)] private float tiredAfter = 2f;
        [Tooltip("숨찬 소리 파일에서 가장 차분한 숨이 시작하는 곳 (초). 조금 뛰었으면 이 근처부터, 많이 뛰었으면 맨 앞(가장 거친 숨)부터 튼다")]
        [SerializeField, Min(0f)] private float calmBreathAt = 6.5f;
        [Tooltip("숨어 있을 때 07이 이 거리 안이면 숨이 거칠어진다")]
        [SerializeField, Min(1f)] private float scaredDistance = 8f;
        [Tooltip("벽 쪽으로 이 속도 이상 부딪히면 소리를 낸다")]
        [SerializeField, Min(0.1f)] private float bumpSpeed = 1.4f;

        private Rigidbody2D _body;
        private AudioSource _run;
        private AudioSource _tired;
        private AudioSource _hidden;
        private float _exertion;
        private float _nextBump;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (move == null) move = GetComponent<PlayerMove>();
            if (hiding == null) hiding = GetComponent<HidingController2D>();
        }

        private void Start()
        {
            SoundBank bank = SoundBank.Active;
            if (bank == null) return;
            _run = Loop("Run", bank.Run);
            _tired = Loop("Out Of Breath", bank.OutOfBreath);
            // 숨찬 소리는 되감지 않는다. 다 들으면 그때 지친 만큼의 자리에서 다시 튼다 (Pant).
            if (_tired != null) _tired.loop = false;
            _hidden = Loop("Held Breath", bank.BreathingFast);
        }

        private AudioSource Loop(string sourceName, AudioClip clip)
        {
            if (clip == null) return null;
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = true;
            source.clip = clip;
            source.volume = 0f;
            return source;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool paused = Time.timeScale <= 0f;
            bool hidden = hiding != null && hiding.IsHidden;
            if (AudioHub.Instance != null) AudioHub.Instance.Hidden = hidden;
            bool sprinting = !paused && !hidden && move != null && move.CanMove && move.IsSprinting
                             && _body.linearVelocity.sqrMagnitude > 0.06f;

            if (!paused)
                _exertion = sprinting
                    ? Mathf.Min(_exertion + Time.deltaTime, tiredAfter * 3f)
                    : Mathf.Max(0f, _exertion - Time.deltaTime * 0.35f);

            // 뛰는 동안에도 조금 들리고, 멈추면 크게 몰아쉰다. 숨어 있으면 참는다.
            float tired = Mathf.Clamp01((_exertion - tiredAfter * 0.4f) / tiredAfter);
            if (sprinting) tired *= 0.35f;
            if (hidden) tired *= 0.3f;

            float scared = 0f;
            if (hidden && enemy != null && enemy.isActiveAndEnabled)
            {
                scared = 1f - Mathf.Clamp01(enemy.DistanceToPlayer / scaredDistance);
                if (enemy.CurrentState is TemporaryMonsterAI.State.Chase or TemporaryMonsterAI.State.Search)
                    scared = Mathf.Max(scared, 0.45f);
                // 07이 바로 앞에서 들여다보면 숨을 죽인다.
                if (enemy.Checking != null && enemy.DistanceToPlayer < 1.6f) scared = 0.15f;
            }
            else if (hidden && stalker != null && stalker.isActiveAndEnabled && stalker.Current != StalkerAI.Mode.Dormant)
            {
                scared = 1f - Mathf.Clamp01(stalker.DistanceToPlayer / scaredDistance);
                if (stalker.Current == StalkerAI.Mode.Chase || stalker.Current == StalkerAI.Mode.Search) scared = Mathf.Max(scared, 0.45f);
            }

            Fade(_run, sprinting ? runVolume : 0f, sprinting ? 3f : 2.5f, dt);
            Pant(paused ? 0f : tired, dt);
            Fade(_hidden, paused ? 0f : scared * hiddenVolume, 0.6f, dt);
        }

        // 숨찬 소리. 파일이 앞은 거칠고 뒤로 갈수록 가라앉으므로, 얼마나 지쳤는지에 따라 시작하는 곳을 고르고
        // 그대로 흘려 들려주면 숨이 저절로 가라앉는다. 지칠수록 크고 조금 빠르게(음높이), 가라앉을수록 작고 느리게.
        private void Pant(float tired, float dt)
        {
            if (_tired == null) return;
            float strength = Mathf.Sqrt(Mathf.Clamp01(tired));
            float target = strength * tiredVolume;
            _tired.pitch = Mathf.Lerp(0.95f, 1.07f, strength);
            _tired.volume = Mathf.MoveTowards(_tired.volume, target, (target > _tired.volume ? 0.9f : 0.35f) * dt);
            if (_tired.volume > 0.001f && !_tired.isPlaying)
            {
                float length = _tired.clip.length;
                _tired.time = Mathf.Clamp(Mathf.Lerp(calmBreathAt, 0f, strength), 0f, length * 0.9f);
                _tired.Play();
            }
            else if (_tired.volume <= 0.001f && _tired.isPlaying) _tired.Stop();
        }

        private static void Fade(AudioSource source, float target, float speed, float dt)
        {
            if (source == null) return;
            source.volume = Mathf.MoveTowards(source.volume, target, speed * dt);
            if (source.volume > 0.001f && !source.isPlaying)
            {
                // 매번 같은 곳에서 시작하면 티가 나서 아무 데서나 시작한다.
                source.time = Random.Range(0f, source.clip.length * 0.8f);
                source.Play();
            }
            else if (source.volume <= 0.001f && source.isPlaying) source.Stop();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Time.time < _nextBump || AudioHub.Instance == null || collision.contactCount == 0) return;
            // 벽을 스치는 건 빼고, 벽 쪽으로 들이받은 속도만 본다.
            float into = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
            if (into < bumpSpeed) return;
            _nextBump = Time.time + 0.45f;
            float volume = Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(bumpSpeed, 4.5f, into)) * bumpVolume;
            SoundBank bank = SoundBank.Active;
            AudioClip clip = bank != null && bank.WallHit != null ? bank.WallHit : ProcAudio.Knock;
            AudioHub.Instance.Play2D(clip, volume, Random.Range(0.92f, 1.06f));
        }
    }
}
