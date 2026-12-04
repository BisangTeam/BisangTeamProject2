using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 팀이 디스코드 #사운드 포럼에 상황별로 모아 둔 소리들.
    // AudioHub가 켜질 때 활성화되고, 비어 있는 칸은 ProcAudio의 합성음이 대신 낸다.
    [CreateAssetMenu(fileName = "ClaudeSoundBank", menuName = "Claude Game/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public static SoundBank Active { get; private set; }

        [Header("플레이어")]
        [Tooltip("걷기. 한 발씩 잘라서 보폭에 맞춰 낸다.")]
        [SerializeField] private AudioClip walk;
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
        [Tooltip("미닫이문. 여는 소리와 닫는 소리가 한 파일에 있다.")]
        [SerializeField] private AudioClip slidingDoor;
        [Tooltip("충격음. 쇳소리 세 번")]
        [SerializeField] private AudioClip metalClangs;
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
        [SerializeField] private AudioClip monsterSteps;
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

        [System.NonSerialized] private readonly Dictionary<string, AudioClip> _clean = new();
        [System.NonSerialized] private List<AudioClip> _steps = new();
        [System.NonSerialized] private List<AudioClip> _monsterSteps = new();
        [System.NonSerialized] private List<AudioClip> _clangs = new();
        [System.NonSerialized] private List<AudioClip> _sliding = new();
        [System.NonSerialized] private int _lastStep = -1;
        [System.NonSerialized] private int _lastMonsterStep = -1;

        public AudioClip Step => PickFrom(_steps, ref _lastStep);
        public AudioClip MonsterStep => PickFrom(_monsterSteps, ref _lastMonsterStep);
        public AudioClip Run => run;
        public AudioClip OutOfBreath => Cleaned(outOfBreath);
        public AudioClip BreathingFast => Cleaned(breathingFast);
        public AudioClip WallHit => Cleaned(wallHit);
        public AudioClip Heartbeat => Cleaned(heartbeat);
        public AudioClip Tinnitus => Cleaned(tinnitus);
        public AudioClip Paper => Cleaned(paper);

        public AudioClip DoorOpen => Cleaned(doorOpen);
        public AudioClip GateOpen => _sliding.Count > 0 ? _sliding[0] : null;
        public AudioClip GateClose => _sliding.Count > 1 ? _sliding[1] : null;
        public AudioClip Slam => _clangs.Count > 0 ? _clangs[0] : null;
        public AudioClip Clangs => Cleaned(metalClangs);
        public AudioClip Pickup => Cleaned(pickup);
        public AudioClip Click => Cleaned(click);
        public AudioClip LightSwitch => Cleaned(lightSwitch);
        public AudioClip Machine => Cleaned(machine);

        public AudioClip Ambience => ambience;
        public AudioClip PowerBuzz => powerBuzz;
        public AudioClip AirVent => airVent;
        public AudioClip WaterDrip => Cleaned(waterDrip);
        public AudioClip Underwater => underwater;

        public AudioClip MonsterBreath => Cleaned(monsterBreath);
        public AudioClip MonsterGrowl => Cleaned(monsterGrowl);
        public AudioClip MonsterSpotted => Cleaned(monsterSpotted);
        public AudioClip MonsterAppear => Cleaned(monsterAppear);
        public AudioClip MonsterRoar => Cleaned(monsterRoar);
        public AudioClip Chase => chase;

        public AudioClip BloodWarning => Cleaned(bloodWarning);
        public AudioClip MissionComplete => Cleaned(missionComplete);
        public AudioClip MapUnfold => Cleaned(mapUnfold);
        public AudioClip VesselOn => Cleaned(vesselOn);
        public AudioClip VesselOff => Cleaned(vesselOff);
        public AudioClip Gulp => Cleaned(gulp);

        // 씬이 시작할 때 한 번. 자르고 키우는 일을 미리 끝내서 게임 중에 끊기지 않게 한다.
        public void Activate()
        {
            Active = this;
            _clean.Clear();
            _steps = walk != null ? SoundCut.Split(walk, 0.3f, 0.55f, 0.2f) : new List<AudioClip>();
            _monsterSteps = monsterSteps != null ? SoundCut.Split(monsterSteps, 0.3f, 0.7f, 0.26f) : new List<AudioClip>();
            _clangs = metalClangs != null ? SoundCut.Split(metalClangs, 1f, 4.5f, 0.34f) : new List<AudioClip>();
            _sliding = slidingDoor != null ? SoundCut.Split(slidingDoor, 0.8f, 2.4f, 0.26f) : new List<AudioClip>();

            Prepare(wallHit, 0.3f);
            Prepare(heartbeat, 0.34f);
            Prepare(tinnitus, 0.12f, trim: false);
            Prepare(paper, 0.22f);
            Prepare(doorOpen, 0.3f);
            Prepare(metalClangs, 0.32f);
            Prepare(pickup, 0.24f);
            Prepare(click, 0.22f);
            Prepare(lightSwitch, 0.24f);
            Prepare(machine, 0.2f, trim: false);
            Prepare(waterDrip, 0.18f, trim: false);
            Prepare(breathingFast, 0.16f, trim: false);
            Prepare(outOfBreath, 0.16f, trim: false);
            Prepare(monsterBreath, 0.24f, trim: false);
            Prepare(monsterGrowl, 0.34f);
            Prepare(monsterSpotted, 0.36f);
            Prepare(monsterAppear, 0.32f);
            Prepare(monsterRoar, 0.36f);
            Prepare(bloodWarning, 0.26f);
            Prepare(missionComplete, 0.24f);
            Prepare(mapUnfold, 0.2f);
            Prepare(vesselOn, 0.2f);
            Prepare(vesselOff, 0.2f);
            Prepare(gulp, 0.24f);
        }

        public void Deactivate()
        {
            if (Active == this) Active = null;
        }

        private void Prepare(AudioClip clip, float loudness, bool trim = true)
        {
            if (clip == null || _clean.ContainsKey(clip.name)) return;
            _clean[clip.name] = SoundCut.Clean(clip, loudness, trim);
        }

        private AudioClip Cleaned(AudioClip clip)
        {
            if (clip == null) return null;
            return _clean.TryGetValue(clip.name, out AudioClip done) && done != null ? done : clip;
        }

        // 같은 조각이 두 번 연달아 나오지 않게 고른다.
        private static AudioClip PickFrom(List<AudioClip> clips, ref int last)
        {
            if (clips == null || clips.Count == 0) return null;
            if (clips.Count == 1) return clips[0];
            int i;
            if (last < 0 || last >= clips.Count) i = Random.Range(0, clips.Count);
            else
            {
                i = Random.Range(0, clips.Count - 1);
                if (i >= last) i++;
            }
            last = i;
            return clips[i];
        }
    }
}
