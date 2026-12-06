using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 병원 미닫이문이 열리고 닫힐 때 나는 소리. 문(RaycastDoor2D)과 같은 물체에 붙는다 (빌더 BuildDoors가 붙인다).
    // 누가 움직였든(플레이어, 07, 빗장·장치) 문이 열리거나 닫히기 시작하면 낸다. 제자리로 바로 옮긴 것(RestoreOpen)은 소리 없이 넘어간다.
    //  · 소리는 팀이 모은 미닫이문 소리(SoundBank slidingDoor, 여는 소리와 닫는 소리)를 문이 움직이는 시간에 맞게 잘라 쓴다.
    //  · 무거운 철문은 낮고 느리게, 끝에 쇠 걸리는 소리를 겹친다. 유리문은 조금 가볍게.
    //  · 07이 밀어 여는 문은 MonsterSounds가 쾅 소리를 더한다.
    [RequireComponent(typeof(RaycastDoor2D))]
    public sealed class DoorVoice : MonoBehaviour
    {
        public enum Weight
        {
            Light,
            Glass,
            Heavy
        }

        [SerializeField] private Weight weight = Weight.Light;
        [SerializeField, Range(0f, 1.5f)] private float volume = 0.7f;
        [Tooltip("이 거리 밖에서는 들리지 않는다 (유닛)")]
        [SerializeField, Min(2f)] private float hearRange = 14f;

        private static readonly Dictionary<AudioClip, AudioClip> Trimmed = new();
        private RaycastDoor2D _door;
        private bool _target;
        private bool _ready;

        private void Awake() => _door = GetComponent<RaycastDoor2D>();

        private void OnEnable() => _ready = false;

        // 문이 꺼져 있어도(잠긴 문) 상태를 따라간다. 잠긴 동안에는 움직이지 않으니 소리도 나지 않는다.
        private void Update()
        {
            if (_door == null) return;
            bool target = _door.TargetOpen;
            if (!_ready)
            {
                _ready = true;
                _target = target;
                return;
            }
            if (target == _target) return;
            _target = target;
            if (!_door.IsMoving) return;
            Play(target);
        }

        private void Play(bool opening)
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null) return;
            if (hub.Listener != null && Vector2.Distance(hub.Listener.position, transform.position) > hearRange) return;
            SoundBank bank = SoundBank.Active;
            AudioClip slide = bank != null ? (opening ? bank.GateOpen : bank.GateClose) : null;
            if (slide == null) slide = opening ? ProcAudio.Creak : ProcAudio.Clunk;
            float seconds = weight == Weight.Heavy ? 1.9f : 1.15f;
            float pitch = weight switch
            {
                Weight.Heavy => Random.Range(0.7f, 0.78f),
                Weight.Glass => Random.Range(1.08f, 1.16f),
                _ => Random.Range(0.94f, 1.04f)
            };
            float level = volume * (weight == Weight.Heavy ? 1.1f : 1f);
            Vector2 at = _door.InteractionPosition;
            hub.PlayAt(Trim(slide, seconds), at, level, pitch, hearRange);
            // 손잡이·걸쇠가 맞물리는 소리. 무거운 문은 끝에 쇠가 걸린다.
            if (!opening || weight == Weight.Heavy)
                hub.PlayAt(ProcAudio.Clunk, at, level * (weight == Weight.Heavy ? 0.7f : 0.35f), weight == Weight.Heavy ? 0.62f : 1.25f, hearRange);
        }

        // 문은 1초 남짓이면 다 열리는데 받아 온 소리는 길다. 앞부분만 잘라 끝을 줄인다.
        private static AudioClip Trim(AudioClip clip, float seconds)
        {
            if (clip == null || clip.length <= seconds + 0.05f) return clip;
            if (Trimmed.TryGetValue(clip, out AudioClip done) && done != null) return done;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            int channels = clip.channels, frames = Mathf.Min(clip.samples, Mathf.RoundToInt(seconds * clip.frequency));
            var all = new float[clip.samples * channels];
            if (!clip.GetData(all, 0))
            {
                Trimmed[clip] = clip;
                return clip;
            }
            var data = new float[frames * channels];
            System.Array.Copy(all, data, data.Length);
            int fade = Mathf.RoundToInt(0.3f * clip.frequency);
            for (int f = Mathf.Max(0, frames - fade); f < frames; f++)
            {
                float g = (frames - f) / (float)fade;
                for (int c = 0; c < channels; c++) data[f * channels + c] *= g;
            }
            AudioClip result = AudioClip.Create(clip.name + "_door", frames, channels, clip.frequency, false);
            result.SetData(data, 0);
            Trimmed[clip] = result;
            return result;
        }
    }
}
