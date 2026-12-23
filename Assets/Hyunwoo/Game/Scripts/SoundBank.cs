using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 발소리는 한 걸음씩 잘라 놓고 나머지 효과음은 바로 재생할 클립을 넣는다.
    [CreateAssetMenu(fileName = "ClaudeSoundBank", menuName = "Claude Game/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public static SoundBank Active { get; private set; }

        [Header("플레이어")]
        [SerializeField] private AudioClip[] walkSteps;
        [Tooltip("달리기. 뛰는 동안 반복한다.")]
        [SerializeField] private AudioClip run;
        [Tooltip("호흡 소리(달리기 이후). 2026-12-04부터 거친 호흡 파일(hasin2004-breathing-fast)을 쓴다. 앞은 거칠고 뒤로 갈수록 차분해진다")]
        [SerializeField] private AudioClip outOfBreath;
        [Tooltip("거친 호흡. 숨어 있는데 07이 가까울 때")]
        [SerializeField] private AudioClip breathingFast;
        [SerializeField] private AudioClip wallHit;
        [SerializeField] private AudioClip heartbeat;
        [SerializeField] private AudioClip tinnitus;
        [Tooltip("종이 소리(문서 꺼낼 때)")]
        [SerializeField] private AudioClip paper;

        [Header("문과 장치")]
        [SerializeField] private AudioClip doorOpen;
        [SerializeField] private AudioClip gateOpen;
        [SerializeField] private AudioClip gateClose;
        [Tooltip("충격음. 쇳소리 세 번")]
        [SerializeField] private AudioClip metalClangs;
        [SerializeField] private AudioClip slam;
        [Tooltip("상호작용: 물건 줍기")]
        [SerializeField] private AudioClip pickup;
        [Tooltip("상호작용: 버튼, 키패드")]
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip lightSwitch;
        [SerializeField] private AudioClip machine;

        [Header("배경")]
        [SerializeField] private AudioClip ambience;
        [SerializeField] private AudioClip powerBuzz;
        [SerializeField] private AudioClip airVent;
        [SerializeField] private AudioClip waterDrip;
        [Tooltip("물속 먹먹한 소리. 귀에 피가 모자랄 때")]
        [SerializeField] private AudioClip underwater;

        [Header("07")]
        [SerializeField] private AudioClip monsterBreath;
        [SerializeField] private AudioClip[] monsterFootsteps;
        [Tooltip("돌아다닐 때 가끔 내는 그르렁")]
        [SerializeField] private AudioClip monsterGrowl;
        [Tooltip("플레이어를 발견했을 때")]
        [SerializeField] private AudioClip monsterSpotted;
        [SerializeField] private AudioClip monsterAppear;
        [SerializeField] private AudioClip monsterRoar;
        [Tooltip("쫓기는 동안 깔리는 배경음")]
        [SerializeField] private AudioClip chase;

        [Header("몸과 알림")]
        [SerializeField] private AudioClip bloodWarning;
        [SerializeField] private AudioClip missionComplete;
        [Tooltip("미니맵 구역 발견")]
        [SerializeField] private AudioClip mapUnfold;
        [Tooltip("신체 부위 활성화(혈관 연결)")]
        [SerializeField] private AudioClip vesselOn;
        [Tooltip("신체 부위 비활성화(혈관 해제)")]
        [SerializeField] private AudioClip vesselOff;
        [Tooltip("장기 관련 소리. 주사기로 피를 넣을 때")]
        [SerializeField] private AudioClip gulp;

        public AudioClip Step => NextStep(walkSteps, ref _lastStep);
        public AudioClip MonsterStep => NextStep(monsterFootsteps, ref _lastMonsterStep);
        public AudioClip Run => run;
        public AudioClip OutOfBreath => outOfBreath;
        public AudioClip BreathingFast => breathingFast;
        public AudioClip WallHit => wallHit;
        public AudioClip Heartbeat => heartbeat;
        public AudioClip Tinnitus => tinnitus;
        public AudioClip Paper => paper;

        public AudioClip DoorOpen => doorOpen;
        public AudioClip GateOpen => gateOpen;
        public AudioClip GateClose => gateClose;
        public AudioClip Slam => slam;
        public AudioClip Clangs => metalClangs;
        public AudioClip Pickup => pickup;
        public AudioClip Click => click;
        public AudioClip LightSwitch => lightSwitch;
        public AudioClip Machine => machine;

        public AudioClip Ambience => ambience;
        public AudioClip PowerBuzz => powerBuzz;
        public AudioClip AirVent => airVent;
        public AudioClip WaterDrip => waterDrip;
        public AudioClip Underwater => underwater;

        public AudioClip MonsterBreath => monsterBreath;
        public AudioClip MonsterGrowl => monsterGrowl;
        public AudioClip MonsterSpotted => monsterSpotted;
        public AudioClip MonsterAppear => monsterAppear;
        public AudioClip MonsterRoar => monsterRoar;
        public AudioClip Chase => chase;

        public AudioClip BloodWarning => bloodWarning;
        public AudioClip MissionComplete => missionComplete;
        public AudioClip MapUnfold => mapUnfold;
        public AudioClip VesselOn => vesselOn;
        public AudioClip VesselOff => vesselOff;
        public AudioClip Gulp => gulp;

        private int _lastStep = -1;
        private int _lastMonsterStep = -1;

        public void Activate()
        {
            Active = this;
        }

        public void Deactivate()
        {
            if (Active == this) Active = null;
        }

        private static AudioClip NextStep(AudioClip[] clips, ref int previous)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];

            int index = Random.Range(0, clips.Length);
            if (index == previous) index = (index + Random.Range(1, clips.Length)) % clips.Length;
            previous = index;
            return clips[index];
        }
    }
}
