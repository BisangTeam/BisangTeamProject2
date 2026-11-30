using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    public enum ProcLoopClip
    {
        MonsterBreath,
        PowerHum,
        RoomTone,
        GeneratorRun,
        MonitorBeep
    }

    // 합성한 반복음을 같은 오브젝트의 AudioSource에 넣는다. LoudPos(귀)의 음원도 이걸로 채운다.
    [RequireComponent(typeof(AudioSource))]
    public sealed class ProcLoop : MonoBehaviour
    {
        [SerializeField] private ProcLoopClip clip;
        [SerializeField] private bool playOnStart = true;

        private void Awake()
        {
            var source = GetComponent<AudioSource>();
            source.resource = null;
            source.clip = clip switch
            {
                ProcLoopClip.MonsterBreath => ProcAudio.MonsterBreath,
                ProcLoopClip.PowerHum => ProcAudio.PowerHum,
                ProcLoopClip.GeneratorRun => ProcAudio.GeneratorRun,
                ProcLoopClip.MonitorBeep => ProcAudio.MonitorBeep,
                _ => ProcAudio.RoomTone
            };
            source.loop = true;
            if (playOnStart) source.Play();
        }
    }
}
