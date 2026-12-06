using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 녹음한 소리가 설정되어 있으면 그 소리를, 비어 있으면 미리 저장한 효과음을 재생한다.
    public static class ProcAudio
    {
        private static readonly Dictionary<string, AudioClip> Effects = new();

        public static AudioClip RoomTone => RecordedOrEffect(SoundBank.Active?.Ambience, nameof(RoomTone));
        public static AudioClip PowerHum => RecordedOrEffect(SoundBank.Active?.PowerBuzz, nameof(PowerHum));
        public static AudioClip PowerUp => Effect(nameof(PowerUp));
        public static AudioClip PowerDown => Effect(nameof(PowerDown));
        public static AudioClip Clunk => RecordedOrEffect(SoundBank.Active?.LightSwitch, nameof(Clunk));
        public static AudioClip Alarm => Effect(nameof(Alarm));
        public static AudioClip DoorBang => RecordedOrEffect(SoundBank.Active?.DoorOpen, nameof(DoorBang));
        public static AudioClip Slam => RecordedOrEffect(SoundBank.Active?.Slam, "DoorBang");
        public static AudioClip Rattle => Effect(nameof(Rattle));
        public static AudioClip MonsterBreath => RecordedOrEffect(SoundBank.Active?.MonsterBreath, nameof(MonsterBreath));
        public static AudioClip MonsterStep => RecordedOrEffect(SoundBank.Active?.MonsterStep, nameof(MonsterStep));
        public static AudioClip Sniff => Effect(nameof(Sniff));
        public static AudioClip Growl => RecordedOrEffect(SoundBank.Active?.MonsterGrowl, "Roar");
        public static AudioClip Spotted => RecordedOrEffect(SoundBank.Active?.MonsterSpotted, "Sting");
        public static AudioClip Roar => RecordedOrEffect(SoundBank.Active?.MonsterRoar, nameof(Roar));
        public static AudioClip Sting => RecordedOrEffect(SoundBank.Active?.MonsterAppear, nameof(Sting));
        public static AudioClip Swell => Effect(nameof(Swell));
        public static AudioClip Footstep => RecordedOrEffect(SoundBank.Active?.Step, nameof(Footstep));
        public static AudioClip Creak => Effect(nameof(Creak));
        public static AudioClip Knock => RecordedOrEffect(SoundBank.Active?.WallHit, nameof(Knock));
        public static AudioClip LightPop => Effect(nameof(LightPop));
        public static AudioClip HeartThump => RecordedOrEffect(SoundBank.Active?.Heartbeat, nameof(HeartThump));
        public static AudioClip Rumble => RecordedOrEffect(SoundBank.Active?.GateOpen, nameof(Rumble));
        public static AudioClip Beep => Effect(nameof(Beep));
        public static AudioClip Pickup => RecordedOrEffect(SoundBank.Active?.Pickup, nameof(Pickup));
        public static AudioClip Buzz => Effect(nameof(Buzz));
        public static AudioClip Accept => Effect(nameof(Accept));
        public static AudioClip KeyPress => RecordedOrEffect(SoundBank.Active?.Click, nameof(KeyPress));
        public static AudioClip FuelPour => Effect(nameof(FuelPour));
        public static AudioClip GeneratorStart => Effect(nameof(GeneratorStart));
        public static AudioClip GeneratorRun => RecordedOrEffect(SoundBank.Active?.Machine, nameof(GeneratorRun));
        public static AudioClip Pump => Effect(nameof(Pump));
        public static AudioClip ValveSqueal => Effect(nameof(ValveSqueal));
        public static AudioClip DrawerSlide => Effect(nameof(DrawerSlide));
        public static AudioClip PhoneRing => Effect(nameof(PhoneRing));
        public static AudioClip Drip => RecordedOrEffect(SoundBank.Active?.WaterDrip, nameof(Drip));
        public static AudioClip EngineAway => Effect(nameof(EngineAway));
        public static AudioClip ShutterSlam => RecordedOrEffect(SoundBank.Active?.Clangs, nameof(ShutterSlam));
        public static AudioClip VentCrawl => Effect(nameof(VentCrawl));
        public static AudioClip DuctHand => Effect(nameof(DuctHand));
        public static AudioClip DuctPop => Effect(nameof(DuctPop));
        public static AudioClip GrillePry => Effect(nameof(GrillePry));
        public static AudioClip MonitorBeep => Effect(nameof(MonitorBeep));
        public static AudioClip WheelRoll => Effect(nameof(WheelRoll));
        public static AudioClip PrinterRun => Effect(nameof(PrinterRun));
        public static AudioClip PhoneCall => Effect(nameof(PhoneCall));
        public static AudioClip CaptureShriek => Effect(nameof(CaptureShriek));
        public static AudioClip TvStatic => Effect(nameof(TvStatic));
        public static AudioClip MonsterRun => Effect(nameof(MonsterRun));

        private static AudioClip RecordedOrEffect(AudioClip recording, string effect)
        {
            return recording != null ? recording : Effect(effect);
        }

        private static AudioClip Effect(string name)
        {
            if (!Effects.TryGetValue(name, out AudioClip clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>("HospitalEffects/" + name);
                Effects[name] = clip;
            }
            return clip;
        }
    }
}
