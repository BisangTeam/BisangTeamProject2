using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    public enum ProcLoopClip
    {
        MonsterBreath,
        PowerHum,
        RoomTone,
        GeneratorRun,
        MonitorBeep,
        AirVent,
        WaterDrip
    }

    // 반복음을 같은 오브젝트의 AudioSource에 넣는다. 팀이 모은 소리가 있으면 그것을, 없으면 합성음을 쓴다.
    // LoudPos(귀)의 음원도 이걸로 채운다.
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
                ProcLoopClip.AirVent => SoundBank.Active != null && SoundBank.Active.AirVent != null
                    ? SoundBank.Active.AirVent : ProcAudio.RoomTone,
                ProcLoopClip.WaterDrip => ProcAudio.Drip,
                _ => ProcAudio.RoomTone
            };
            source.loop = true;
            if (!playOnStart) return;
            // 같은 소리를 내는 음원이 여럿이어도 박자가 겹치지 않게 아무 데서나 시작한다.
            if (source.clip != null) source.time = Random.Range(0f, source.clip.length * 0.9f);
            source.Play();
        }
    }
}
