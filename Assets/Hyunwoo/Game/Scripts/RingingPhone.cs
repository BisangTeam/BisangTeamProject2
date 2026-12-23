using System.Collections;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 갑자기 울리는 전화기. 1회 구역 트리거(StoryCue)의 onTriggered에 Ring()을 걸어 둔다.
    // 울리는 동안 본체 램프가 벨에 맞춰 깜빡이고, 벨 소리는 전화기 자리에서 난다. 벨마다 07이 들을 수 있는 소리를 낸다.
    // 울리는 동안 앞에서 F를 누르면 받는다. 벨이 바로 멎고 수화기 너머 소리가 한 번 들린다. 듣는 동안은 움직이지 못하고, F로 내려놓을 수 있다.
    // 받지 않으면 정한 횟수만큼 울리고 멎는다. 어느 쪽이든 한 번 끝난 전화는 다시 울리지 않는다.
    // 귀에 피가 없으면 소리만 작아진다(IntroDirector가 전체 소리를 줄인다). 램프는 그대로 깜빡인다.
    public sealed class RingingPhone : FacingInteractable
    {
        [Header("벨")]
        [Tooltip("비우면 합성한 옛날 내선 전화 벨(두 번 울리고 쉰다)을 쓴다")]
        [SerializeField] private AudioClip ringSound;
        [SerializeField, Range(0f, 1.5f)] private float ringVolume = 0.9f;
        [SerializeField, Min(1f)] private float ringRange = 16f;
        [Tooltip("벨이 울리기 시작하는 간격(초)")]
        [SerializeField, Min(0.5f)] private float ringInterval = 3.4f;
        [Tooltip("받지 않으면 이만큼 울리고 멎는다")]
        [SerializeField, Min(1)] private int ringCount = 7;
        [Tooltip("벨 한 번에 07이 듣는 반경 (유닛)")]
        [SerializeField, Min(0f)] private float ringNoise = 7f;

        [Header("램프")]
        [Tooltip("울릴 때 켜고 끄는 빛 (작은 RaycastLight2D 오브젝트)")]
        [SerializeField] private GameObject lamp;
        [Tooltip("벽 전화기면 벽 장식, 책상 전화기면 상자. 둘 중 하나만 넣는다")]
        [SerializeField] private RaycastWallDecoration2D wallLook;
        [SerializeField] private RaycastBox2D boxLook;
        [SerializeField] private Texture2D idleTexture;
        [Tooltip("램프에 불이 들어온 그림")]
        [SerializeField] private Texture2D ringingTexture;

        [Header("받았을 때")]
        [Tooltip("수화기 너머 소리. 비우면 합성한 소리(숨소리 섞인 잡음, 끊김, 통화 중 신호)를 쓴다")]
        [SerializeField] private AudioClip answerSound;
        [SerializeField, Range(0f, 1.5f)] private float answerVolume = 0.85f;

        private AudioSource _bell, _receiver;
        private Coroutine _ringing, _call;
        private PlayerInteractor _listener;
        private bool _done, _isRinging, _inCall, _lampOn;
        private float _ringStarted;

        public bool IsRinging => _isRinging;
        public bool Finished => _done && !_inCall;
        public override bool OpensDoor => true;
        public override string Prompt => _inCall ? "내려놓기" : "받기";
        public override bool CanInteract => base.CanInteract && (_isRinging || _inCall);

        private void Awake()
        {
            _bell = MakeSource("Bell", 1f);
            _bell.rolloffMode = AudioRolloffMode.Linear;
            _bell.minDistance = 1.2f;
            _bell.maxDistance = ringRange;
            _receiver = MakeSource("Receiver", 0f);
            // 수화기 소리: 낮은 소리와 높은 소리를 깎아 전화 음질로 만든다.
            _receiver.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 420f;
            _receiver.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3200f;
            SetLamp(false);
        }

        private AudioSource MakeSource(string sourceName, float spatial)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial;
            source.dopplerLevel = 0f;
            return source;
        }

        // 트리거에서 부른다. 이미 울렸거나 받은 전화는 다시 울리지 않는다.
        public void Ring()
        {
            if (_done || _isRinging || !isActiveAndEnabled) return;
            _ringing = StartCoroutine(RingRoutine());
        }

        private IEnumerator RingRoutine()
        {
            _isRinging = true;
            AudioClip clip = ringSound != null ? ringSound : ProcAudio.PhoneRing;
            for (int i = 0; i < ringCount; i++)
            {
                _ringStarted = Time.time;
                _bell.Stop();
                _bell.clip = clip;
                _bell.volume = ringVolume;
                _bell.pitch = 1f;
                _bell.Play();
                NoiseBus.Emit(transform.position, ringNoise);
                yield return new WaitForSeconds(ringInterval);
            }
            _bell.Stop();
            _isRinging = false;
            _done = true;
            SetLamp(false);
            _ringing = null;
        }

        private void Update()
        {
            if (_inCall && (_listener == null || _listener.Locked)) EndCall(false);
            if (!_isRinging) return;
            // 합성 벨은 0~0.4초, 0.6~1.0초에 울린다. 램프도 그때 켠다. 다른 벨 소리면 1초 켜고 쉰다.
            float t = Time.time - _ringStarted;
            bool on = ringSound != null ? t < 1f : t < 0.4f || (t > 0.6f && t < 1.0f);
            if (on != _lampOn) SetLamp(on);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (_inCall)
            {
                EndCall(true);
                return;
            }
            if (!_isRinging) return;
            if (_ringing != null) StopCoroutine(_ringing);
            _ringing = null;
            _bell.Stop();
            _isRinging = false;
            _done = true;
            SetLamp(false);
            _call = StartCoroutine(Answer(interactor));
        }

        private IEnumerator Answer(PlayerInteractor interactor)
        {
            _inCall = true;
            _listener = interactor;
            if (interactor.Move != null) interactor.Move.CanMove = false;
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 0.45f, 1.5f, 8f);
            yield return new WaitForSeconds(0.25f);
            AudioClip clip = answerSound != null ? answerSound : ProcAudio.PhoneCall;
            _receiver.clip = clip;
            _receiver.volume = answerVolume;
            _receiver.Play();
            yield return new WaitForSeconds(clip.length);
            EndCall(true);
        }

        private void EndCall(bool hangUpSound)
        {
            if (!_inCall) return;
            _inCall = false;
            if (_call != null) StopCoroutine(_call);
            _call = null;
            _receiver.Stop();
            if (hangUpSound && AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 0.5f, 1.3f, 8f);
            if (_listener != null && !_listener.Locked && _listener.Move != null) _listener.Move.CanMove = true;
            _listener = null;
        }

        private void SetLamp(bool on)
        {
            _lampOn = on;
            if (lamp != null) lamp.SetActive(on);
            Texture2D look = on ? ringingTexture : idleTexture;
            if (look == null) return;
            if (wallLook != null) wallLook.Configure(look, wallLook.Width, wallLook.Height, wallLook.Elevation);
            if (boxLook != null)
                boxLook.Configure(boxLook.Size, boxLook.Elevation, boxLook.Height, boxLook.FallbackColor, look, boxLook.BackTexture,
                    boxLook.SideTexture, boxLook.TopTexture, boxLook.DrawTop);
        }
    }
}
