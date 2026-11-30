using UnityEngine;
using UnityEngine.Events;

namespace Hyunwoo.ClaudeGame
{
    public enum CueSound
    {
        None,
        Knock,
        Creak,
        LightPop,
        Breath,
        DoorBang,
        MonsterStep,
        Swell,
        PhoneRing,
        VentCrawl,
        Drip,
        Roar,
        MonitorBeep
    }

    // 플레이어가 처음 밟을 때 한 번만 일어나는 연출. 소리, 전등 끄기, 체크포인트를 묶어서 쓴다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class StoryCue : MonoBehaviour
    {
        [SerializeField] private CueSound sound;
        [SerializeField] private Transform soundAt;
        [SerializeField, Range(0f, 1.5f)] private float volume = 0.8f;
        [SerializeField, Min(0f)] private float delay;
        [SerializeField] private GameObject[] turnOff;
        [SerializeField] private bool checkpoint;
        [SerializeField] private Transform checkpointPoint;
        [SerializeField] private bool onlyAfterPower;
        [SerializeField] private bool onlyBeforePower;
        [Tooltip("지정하면 이 임무가 진행 중일 때만 일어난다")]
        [SerializeField] private MissionDataSO requireMission;
        [SerializeField] private UnityEvent onTriggered = new();

        private bool _done;

        private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_done || other.GetComponentInParent<PlayerInteractor>() == null) return;
            StoryDirectorBase director = StoryDirectorBase.Current;
            if (director == null) return;
            if (onlyAfterPower && !director.PowerOn) return;
            if (onlyBeforePower && director.PowerOn) return;
            if (requireMission != null && (MissionManager.instance == null ||
                                           MissionManager.instance.GetcurrentMission() != requireMission)) return;
            _done = true;
            if (checkpoint) director.SetCheckpoint(checkpointPoint != null ? checkpointPoint : transform);
            if (delay > 0f) Invoke(nameof(Fire), delay);
            else Fire();
        }

        private void Fire()
        {
            if (turnOff != null)
                foreach (GameObject target in turnOff)
                    if (target != null) target.SetActive(false);

            AudioClip clip = sound switch
            {
                CueSound.Knock => ProcAudio.Knock,
                CueSound.Creak => ProcAudio.Creak,
                CueSound.LightPop => ProcAudio.LightPop,
                CueSound.Breath => ProcAudio.MonsterBreath,
                CueSound.DoorBang => ProcAudio.DoorBang,
                CueSound.MonsterStep => ProcAudio.MonsterStep,
                CueSound.Swell => ProcAudio.Swell,
                CueSound.PhoneRing => ProcAudio.PhoneRing,
                CueSound.VentCrawl => ProcAudio.VentCrawl,
                CueSound.Drip => ProcAudio.Drip,
                CueSound.Roar => ProcAudio.Roar,
                CueSound.MonitorBeep => ProcAudio.MonitorBeep,
                _ => null
            };
            if (clip != null && AudioHub.Instance != null)
            {
                Vector2 at = soundAt != null ? soundAt.position : transform.position;
                if (sound == CueSound.Swell) AudioHub.Instance.Play2D(clip, volume);
                else AudioHub.Instance.PlayAt(clip, at, volume, Random.Range(0.92f, 1.04f), 22f);
            }
            onTriggered.Invoke();
        }
    }
}
