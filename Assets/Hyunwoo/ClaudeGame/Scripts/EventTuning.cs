using System;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // RealHyunzun_Main의 연출 이벤트(큰 소리, 07이 튀어나오는 순간)와 07이 나오는 때를 한곳에서 조절한다.
    // IntroDirector와 HospitalFlow, 그리고 07에 붙은 MonsterSounds·MonsterPresence가 이 값을 읽는다.
    // 07의 움직임·시야·잡는 장면은 JUN의 Enemy 1 프리팹(TemporaryMonsterAI, MonsterCapture) 값을 쓴다. 여기서 바꾸지 않는다.
    // 에셋이라서 플레이 중에 바꿔도 바로 반영되고, 플레이를 멈춰도 바꾼 값이 남는다. 씬을 다시 빌드해도 지워지지 않는다.
    [CreateAssetMenu(fileName = "EventTuning", menuName = "Claude Game/Event Tuning")]
    public sealed class EventTuning : ScriptableObject
    {
        [Header("07 (움직임·시야는 Assets/JUN/Enemy/Enemy 1 프리팹에서 조절)")]
        [Tune("07 소리")] public EnemySoundTuning enemySounds = new();
        [Tune("07이 가까울 때 (전등·화면)")] public EnemyPresence presence = new();
        [Tune("추격 음악 크기")] public ChaseMusic chaseMusic = new();
        // 예전 07(StalkerAI)의 값. Main 씬은 이제 쓰지 않지만, StalkerAI를 쓰는 다른 씬 코드가 이 형식을 참조해서 남겨 둔다.
        [HideInInspector] public MonsterTuning monster = new();

        [Header("도입부 (014번 문까지)")]
        [Tune("눈 뜰 때 셔터 소리")] public FlatSound wakeShutter = new(0.55f, 0.9f);
        [Tune("철문을 연 뒤 안쪽 노크")] public HeavyDoorAnswer heavyDoorAnswer = new();
        [Tune("014번 문 너머 발소리")] public HallDoorStep hallDoorStep = new();
        [Tune("번호를 넣은 뒤 카메라가 뜯김")] public CameraRip cameraRip = new();
        [Tune("메인 홀에 들어설 때")] public EnterHall enterHall = new();

        [Header("메인 홀 이후")]
        [Tune("1구역에 들어서면 07이 깨어남")] public WardWake wardWake = new();
        [Tune("07에게 잡혔을 때")] public Caught caught = new();

        [Header("07 추격 난이도 (구역마다)")]
        [Tune("1구역 (병동)"), Tooltip("2026-12-04 사용자 요청으로 2구역보다 아주 조금 쉽다: 조금 느리고, 노려보는 시간이 길고, 놓친 뒤 덜 따라온다")]
        public ChasePressure zone1Chase = new(3.2f, 1.12f, 0.6f, 0.6f, 4f, 13f, 0.55f);
        [Tune("2구역 (중앙진료부)")] public ChasePressure zone2Chase = new(3.4f, 1.2f, 0.5f, 0.5f, 4.5f, 14f, 0.6f);
        [Tune("엘리베이터 첫 추격"), Tooltip("엘리베이터가 올라오는 동안. 달리기보다 조금 느려서 기둥을 돌며 버틸 수 있다. 다리 피가 떨어지면 잡힌다")]
        public ScriptedChase liftChase = new(new ChasePressure(2.3f, 0.88f, 1f, 0.9f, 60f, 6f, 0f), 13f, 2.5f);
        [Tune("지하 마지막 추격"), Tooltip("어두운 수용 구역에서 내부 조종실까지")]
        public ScriptedChase b2Chase = new(new ChasePressure(2.4f, 0.9f, 0.7f, 0.35f, 60f, 6f, 0f), 0.4f, 2f);

        [Header("지하 (3구역)")]
        [Tune("엘리베이터 · 회수 · 최종 설비")] public Underground underground = new();

        [Header("오른쪽 몸 화면")]
        [Tune("장기에 찬 피 또렷함", 0.8f, 1.5f), Tooltip("피가 든 장기에서 아직 안 찬 위쪽을 얼마나 어둡게 덮을지. 1이면 PSW 원래 값, 1.25면 찬 부분이 1.2배쯤 또렷하다. 1.3을 넘기면 빈 부분이 피 없는 장기보다 어두워진다")]
        public float organFillContrast = 1.25f;

        private static EventTuning _fallback;

        // 에셋이 연결돼 있지 않으면 여기 적힌 기본값으로 움직인다.
        public static EventTuning Fallback
        {
            get
            {
                if (_fallback != null) return _fallback;
                _fallback = CreateInstance<EventTuning>();
                _fallback.name = "EventTuning (기본값)";
                _fallback.hideFlags = HideFlags.HideAndDontSave;
                return _fallback;
            }
        }
    }

    #region 소리

    // 그 자리에서 나서 멀어질수록 작아지는 소리
    [Serializable]
    public sealed class EventSound
    {
        [Tune("소리 파일"), Tooltip("비워 두면 기본 소리 (사운드 뱅크에 넣은 팀 소리, 없으면 합성음)")]
        public AudioClip clip;
        [Tune("볼륨", 0f, 1.5f), Tooltip("0이면 소리를 내지 않는다")]
        public float volume = 1f;
        [Tune("높낮이", 0.3f, 2f), Tooltip("1이 원래 소리. 낮을수록 굵고 느리다")]
        public float pitch = 1f;
        [Tune("들리는 거리"), Tooltip("이 거리(유닛)보다 멀면 들리지 않는다")]
        public float range = 18f;

        public EventSound() { }

        public EventSound(float volume, float pitch, float range)
        {
            this.volume = volume;
            this.pitch = pitch;
            this.range = range;
        }

        public void PlayAt(AudioClip fallback, Vector2 at, float pitchJitter = 0f)
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null || volume <= 0f) return;
            float jitter = pitchJitter > 0f ? UnityEngine.Random.Range(-pitchJitter, pitchJitter) : 0f;
            hub.PlayAt(clip != null ? clip : fallback, at, volume, pitch + jitter, Mathf.Max(1f, range));
        }

        // 07 소리처럼 거리감(DistanceFeel)으로 크기와 높은 소리를 정해 낸다. 들리는 거리(range) 끝에서 사라진다.
        public void PlayFar(AudioClip fallback, Vector2 at, DistanceFeel feel, int wallMask, float pitchJitter = 0f, float rolloffScale = 1f)
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null || volume <= 0f) return;
            if (feel == null || hub.Listener == null)
            {
                PlayAt(fallback, at, pitchJitter);
                return;
            }
            if (!feel.Shape(at, hub.Listener.position, Mathf.Max(1f, range), wallMask, out float gain, out float cutoff, rolloffScale)) return;
            float jitter = pitchJitter > 0f ? UnityEngine.Random.Range(-pitchJitter, pitchJitter) : 0f;
            hub.PlayShaped(clip != null ? clip : fallback, at, volume * gain, pitch + jitter, cutoff);
        }
    }

    // 소리의 거리감 (2026-12-05). 귀에 피가 가득하면 먹먹함이 없어져, 멀리 있는 07도 바로 옆처럼 또렷하고 크게 들렸다
    // (거리로 곧게만 줄여서 가까이에서는 거리가 두 배가 되어도 크기가 거의 같았다).
    // 실제 소리처럼 (1) 거리가 두 배가 되면 크기가 절반 가까이로 줄고 (2) 멀수록 높은 소리가 빠져 뭉개지고
    // (3) 플레이어와 소리 사이에 벽이 있으면 한 번 더 작고 먹먹해진다.
    // 귀의 피는 이 거리감을 그대로 두고 들리는 끝 거리만 늘린다 (MonsterSounds.EarReach). 귀가 비면 전체가 먹먹해진다 (IntroDirector).
    [Serializable]
    public sealed class DistanceFeel
    {
        [Tune("가장 크게 들리는 거리"), Tooltip("이 거리(유닛) 안에서는 원래 크기 그대로 또렷하게 들린다. 1유닛 = 2.1m")]
        public float near = 1.5f;
        [Tune("거리에 따라 줄어드는 정도", 0f, 1.5f), Tooltip("1이면 실제 소리처럼 거리가 두 배일 때 크기가 절반. 0이면 거리로 줄지 않는다")]
        public float rolloff = 0.85f;
        [Tune("멀리서 남는 높은 소리 (Hz)", 300f, 22000f), Tooltip("아래 거리만큼 멀어지면 이 주파수 위가 깎여 둔하게 들린다")]
        public float farCutoff = 1400f;
        [Tune("가장 둔하게 들리는 거리"), Tooltip("이 거리(유닛)에서 위 주파수까지 깎인다. 가까울수록 덜 깎인다")]
        public float dullAt = 12f;
        [Tune("벽 너머 크기", 0f, 1f), Tooltip("플레이어와 소리 사이에 벽이 있으면 크기를 이만큼으로")]
        public float behindWall = 0.65f;
        [Tune("벽 너머 높은 소리", 0.05f, 1f), Tooltip("벽이 있으면 남은 높은 소리를 이만큼으로 더 깎는다")]
        public float behindWallCutoff = 0.45f;

        // 0~1. near 안은 1, 그 밖은 (near / 거리)^rolloff. 들리는 끝 거리(range)의 마지막 40%에서 0으로 부드럽게 사라진다.
        public float Gain(float distance, float range, float rolloffScale = 1f)
        {
            float n = Mathf.Max(0.1f, near);
            float g = Mathf.Pow(n / Mathf.Max(distance, n), Mathf.Max(0f, rolloff * rolloffScale));
            if (range > 0f) g *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(range * 0.6f, range, distance));
            return g;
        }

        // 저역 통과 주파수: near에서 22000Hz, dullAt에서 farCutoff. 주파수는 비율로 줄어 귀에 고르게 둔해진다.
        public float Cutoff(float distance)
        {
            float t = Mathf.InverseLerp(near, Mathf.Max(near + 0.1f, dullAt), distance);
            return 22000f * Mathf.Pow(Mathf.Clamp(farCutoff, 300f, 22000f) / 22000f, t);
        }

        // 소리 자리와 듣는 자리로 크기 배율과 저역 통과 주파수를 정한다. 들리지 않을 만큼 작으면 false.
        // rolloffScale가 1보다 크면 더 빨리 작아지고(걷는 발소리), 작으면 멀리까지 간다(울부짖음처럼 큰 소리).
        public bool Shape(Vector2 at, Vector2 ear, float range, int wallMask, out float gain, out float cutoff, float rolloffScale = 1f)
        {
            float distance = Vector2.Distance(at, ear);
            gain = Gain(distance, range, rolloffScale);
            cutoff = Cutoff(distance);
            if (gain <= 0.003f) return false;
            if (wallMask != 0 && distance > 0.3f && Physics2D.Linecast(ear, at, wallMask))
            {
                gain *= behindWall;
                cutoff *= behindWallCutoff;
            }
            return gain > 0.003f;
        }
    }

    // 어디서 나는지 없이 화면 전체에 들리는 소리
    [Serializable]
    public sealed class FlatSound
    {
        [Tune("소리 파일"), Tooltip("비워 두면 기본 소리 (사운드 뱅크에 넣은 팀 소리, 없으면 합성음)")]
        public AudioClip clip;
        [Tune("볼륨", 0f, 1.5f), Tooltip("0이면 소리를 내지 않는다")]
        public float volume = 1f;
        [Tune("높낮이", 0.3f, 2f), Tooltip("1이 원래 소리. 낮을수록 굵고 느리다")]
        public float pitch = 1f;

        public FlatSound() { }

        public FlatSound(float volume, float pitch)
        {
            this.volume = volume;
            this.pitch = pitch;
        }

        public void Play(AudioClip fallback)
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null || volume <= 0f) return;
            hub.Play2D(clip != null ? clip : fallback, volume, pitch);
        }
    }

    #endregion

    #region 07

    [Serializable]
    public sealed class MonsterTuning
    {
        [Tune("배회 속도")] public float wanderSpeed = 0.95f;
        [Tune("소리 확인 속도"), Tooltip("소리를 듣고 확인하러 갈 때. 놓친 뒤 주변을 뒤질 때는 이 속도의 0.8배")]
        public float investigateSpeed = 1.5f;
        [Tune("추격 속도"), Tooltip("플레이어 걷기와 비교해 정한다. 너무 빠르면 숨을 곳까지 못 간다")]
        public float chaseSpeed = 1.95f;

        [Tune("시야 거리")] public float sightRange = 6.5f;
        [Tune("시야각", 30f, 360f)] public float sightAngle = 130f;
        [Tune("등 뒤 감지 거리"), Tooltip("이 거리 안이면 시야각 밖(등 뒤)에 있어도 알아챈다")]
        public float closeSense = 1.2f;
        [Tune("청력"), Tooltip("문·장치·발소리가 들리는 반경에 곱한다. 2면 두 배 멀리서 듣고, 0이면 듣지 못한다")]
        public float hearing = 1f;

        [Tune("잡히는 거리")] public float catchDistance = 0.42f;
        [Tune("놓친 뒤 수색까지 (초)"), Tooltip("플레이어가 시야에서 사라지고 이 시간이 지나면 쫓기를 멈추고 마지막으로 본 곳 주변을 뒤진다")]
        public float loseSightTime = 3.2f;
        [Tune("수색 시간 (초)")] public float searchTime = 10f;
        [Tune("최대 추격 시간 (초)"), Tooltip("이보다 오래 쫓았는데 못 잡으면 멀리 물러난다")]
        public float chaseGiveUp = 30f;

        [Tune("몰래 다가오는 간격 (초)"), Tooltip("배회하다가 이 간격(최소, 최대)마다 플레이어에게서 보이지 않는 가까운 곳으로 온다")]
        public Vector2 stalkEvery = new(45f, 80f);
        [Tune("배회 중 멈춰 서는 확률", 0f, 1f)] public float pauseChance = 0.4f;
        [Tune("그르렁 간격 (초)"), Tooltip("쫓지 않을 때 이 간격(최소, 최대)마다 그르렁거린다")]
        public Vector2 growlEvery = new(16f, 32f);
        [Tune("플레이어를 발견한 소리"), Tooltip("높낮이는 매번 ±0.05 안에서 조금씩 달라진다. 8초 안에 다시 발견하면 내지 않는다")]
        public EventSound spotted = new(1f, 0.97f, 30f);
    }

    // JUN의 07은 소리를 내지 않으므로 MonsterSounds가 대신 낸다. 귀로 07을 찾을 수 있게.
    [Serializable]
    public sealed class EnemySoundTuning
    {
        [Tune("발소리 크기", 0f, 1.5f), Tooltip("걸을 때. 쫓을 때는 이보다 커진다. 0이면 발소리를 내지 않는다")]
        public float stepVolume = 0.5f;
        [Tune("발소리 들리는 거리"), Tooltip("귀에 피가 가득할 때는 이보다 조금 멀리, 비었을 때는 절반 남짓까지만 들린다. 멀수록 아주 빠르게 작아진다")]
        public float stepRange = 16f;
        [Tune("가까울 때 발소리 키움", 0f, 2f), Tooltip("아래 거리 안으로 들어오면 발소리를 이만큼 더 키우고 낮고 무거운 울림을 겹친다")]
        public float stepNearBoost = 0.8f;
        [Tune("발소리가 무겁게 울리는 거리")] public float stepNearRange = 2.8f;
        [Tune("뛰어올 때 쿵쿵 소리 크기", 0f, 1.5f), Tooltip("쫓아 뛰어오거나 소리 난 곳으로 달려갈 때 걸음마다 바닥을 세게 찍는 소리를 겹친다. 0이면 겹치지 않는다")]
        public float runVolume = 0.9f;
        [Tune("뛰어오는 발소리 들리는 거리"), Tooltip("쫓아 뛰어올 때는 걸을 때보다 멀리서 들리고, 거리에 따라 천천히 작아져 다가오는 것이 들린다")]
        public float runRange = 24f;
        [Tune("그르렁 간격 (초)"), Tooltip("쫓지 않을 때 이 간격(최소, 최대)마다 그르렁거린다")]
        public Vector2 growlEvery = new(16f, 32f);
        [Tune("플레이어를 발견한 소리"), Tooltip("눈이 마주칠 때는 늘 낸다. 등 뒤에서 덮치거나 다시 찾았을 때는 6초 안에 또 내지 않는다. 높낮이는 매번 ±0.05 안에서 조금씩 달라진다")]
        public EventSound spotted = new(1f, 0.97f, 30f);
        [Tune("문을 밀어 여는 소리")] public EventSound doorBang = new(0.6f, 1f, 20f);
        [Tune("멈춰 서서 냄새 맡는 소리"), Tooltip("배회하다 멈춰 귀를 기울일 때, 놓친 자리를 뒤질 때")]
        public EventSound sniff = new(0.55f, 1f, 11f);
        [Tune("숨을 곳을 들여다볼 때 덜컹"), Tooltip("수색하며 사물함·책상 앞에 섰을 때 한 번")]
        public EventSound spotRattle = new(0.5f, 0.85f, 12f);
        [Tune("숨은 플레이어를 찾았을 때"), Tooltip("사물함 문을 잡아 뜯기 직전")]
        public EventSound spotSlam = new(1f, 0.9f, 20f);
        [Tune("놓치고 물러날 때 울부짖음")] public EventSound giveUp = new(0.75f, 0.78f, 30f);
        [Tune("거리감"), Tooltip("발소리·그르렁·울부짖음·숨소리가 멀수록 작고 둔하게, 벽 너머면 더 먹먹하게 들린다. 귀에 피가 가득해도 그렇다")]
        public DistanceFeel distance = new();
        [Tune("숨소리 거리감 세기", 0f, 1f), Tooltip("숨소리는 선호 님의 LoudPos가 이미 길 거리로 줄이므로, 위 '거리에 따라 줄어드는 정도'를 이만큼만 더 건다")]
        public float breathRolloff = 0.6f;
    }

    // 07이 가까이 있으면 전등이 흔들리고 왼쪽 화면(JUN의 CRT)이 지직거린다. 벽 너머에 있어도 그렇다.
    [Serializable]
    public sealed class EnemyPresence
    {
        [Tune("전등이 흔들리는 거리")] public float lightRange = 4.5f;
        [Tune("전등 흔들림 세기", 0f, 1f), Tooltip("0이면 전등은 그대로, 1이면 가장 가까울 때 거의 꺼진다")]
        public float lightStrength = 0.85f;
        [Tune("화면이 지직거리는 거리")] public float signalRange = 5f;
        [Tune("화면 지직거림 세기", 0f, 1f)] public float signalStrength = 0.75f;
        [Tune("눈이 마주칠 때 화면 띠", 0f, 1f), Tooltip("0이면 띠를 굴리지 않는다")]
        public float noticeRoll = 1f;
    }

    [Serializable]
    public sealed class ChaseMusic
    {
        [Tune("쫓길 때", 0f, 1f)] public float chase = 1f;
        [Tune("놓치고 수색할 때", 0f, 1f), Tooltip("07이 플레이어를 놓친 자리 주변을 뒤지는 동안")]
        public float search = 0.35f;
    }

    #endregion

    #region 도입부

    [Serializable]
    public sealed class HeavyDoorAnswer
    {
        [Tune("철문이 열리고 나서 (초)")] public float delay = 2.6f;
        [Tune("환기구 쪽 노크")] public EventSound knock = new(0.55f, 0.8f, 26f);
    }

    [Serializable]
    public sealed class HallDoorStep
    {
        [Tune("문 앞에 서고 나서 (초)")] public float delay = 3.5f;
        [Tune("문 너머 발소리")] public EventSound step = new(0.35f, 0.9f, 14f);
    }

    [Serializable]
    public sealed class CameraRip
    {
        [Tune("숫자판 장치 도는 소리")] public EventSound pump = new(0.45f, 1.5f, 8f);
        [Tune("잠금이 풀리기까지 (초)")] public float unlockAfter = 0f;
        [Tune("014번 문 잠금 풀림")] public EventSound doorClunk = new(1f, 0.8f, 24f);
        [Tune("해제 신호음")] public EventSound doorAccept = new(1f, 1f, 24f);
        [Tune("모니터 삑")] public EventSound monitorBeep = new(0.35f, 1.3f, 6f);
        [Tune("기어 오는 소리까지 (초)")] public float crawlAfter = 0.15f;
        [Tune("환기구 속 기어 오는 소리")] public EventSound ventCrawl = new(0.9f, 1.2f, 24f);
        [Tune("카메라가 뜯기기까지 (초)")] public float ripAfter = 0.3f;
        [Tune("카메라 뜯기는 충격")] public EventSound slam = new(1f, 0.8f, 26f);
        [Tune("포효")] public EventSound roar = new(0.85f, 1.05f, 26f);
        [Tune("전등 터짐")] public EventSound lightPop = new(0.9f, 0.9f, 22f);
        [Tune("모니터 지직")] public EventSound monitorBuzz = new(0.45f, 0.7f, 6f);
    }

    [Serializable]
    public sealed class EnterHall
    {
        [Tune("들어설 때 깔리는 소리")] public FlatSound swell = new(0.45f, 1f);
        [Tune("뒤에서 문이 닫히기까지 (초)")] public float doorCloseAfter = 2.8f;
        [Tune("문 닫히는 소리")] public EventSound doorSlam = new(0.6f, 1.1f, 18f);
    }

    #endregion

    #region 메인 홀 이후

    [Serializable]
    public sealed class WardWake
    {
        [Tune("깨어난 뒤 봐주는 시간 (초)"), Tooltip("이 시간 동안 07은 플레이어를 봐도 쫓지 않는다. 쫓지 않으니 잡지도 않는다")]
        public float grace = 6f;
        [Tune("멀리서 문 부딪히는 소리")] public EventSound doorBang = new(0.75f, 0.9f, 22f);
        [Tune("다시 깨우기까지 (초)"), Tooltip("플레이어가 메인 홀로 물러난 사이 치워 둔 07을, 다시 1구역에 이 시간만큼 머물면 깨운다")]
        public float rewakeAfter = 1.5f;
        [Tune("다시 깨울 때 최소 거리"), Tooltip("플레이어에게서 이만큼 떨어진 배회 지점에서 깨어난다")]
        public float rewakeDistance = 7f;
        [Tune("다시 깨운 뒤 봐주는 시간 (초)")] public float rewakeGrace = 4f;
    }

    [Serializable]
    public sealed class Caught
    {
        // 잡히는 장면과 그 소리는 JUN의 MonsterCapture가 낸다. 예전 값은 남겨만 둔다.
        [HideInInspector] public FlatSound roar = new(1f, 1.05f);
        [Tune("다시 깨어날 때 최소 거리"), Tooltip("체크포인트로 돌아간 뒤 07이 플레이어에게서 이만큼 떨어진 곳에서 다시 깨어난다")]
        public float respawnDistance = 8f;
        [Tune("다시 깨어난 뒤 봐주는 시간 (초)")] public float respawnGrace = 5f;
    }

    // 07이 쫓을 때의 세기. HospitalFlow가 구역에 들어설 때마다 07(TemporaryMonsterAI)에 넣는다.
    // 07의 쫓는 최고 속도는 '쫓는 최저 속도'와 '플레이어가 지금 낼 수 있는 달리기 속도 × 배율' 가운데 큰 쪽이다.
    // 다리 피가 가득일 때 플레이어의 달리기는 초당 2.9칸쯤이다.
    [Serializable]
    public sealed class ChasePressure
    {
        [Tune("쫓는 최저 속도 (칸/초)")] public float chaseFloor = 3.4f;
        [Tune("달리기 대비 배율", 0.6f, 1.5f), Tooltip("1보다 작으면 다리 피가 넉넉할 때 달려서 떼어 낼 수 있다")]
        public float outpace = 1.2f;
        [Tune("최고 속도까지 (초)")] public float chaseRamp = 0.5f;
        [Tune("눈이 마주친 뒤 노려보는 시간 (초)")] public float noticeSeconds = 0.5f;
        [Tune("놓친 뒤에도 어디 있는지 아는 시간 (초)")] public float trackSeconds = 4.5f;
        [Tune("놓친 자리를 뒤지는 시간 (초)")] public float searchSeconds = 14f;
        [Tune("근처를 맴돌 확률", 0f, 1f)] public float lurkChance = 0.6f;

        public ChasePressure() { }

        public ChasePressure(float floor, float outpace, float ramp, float notice, float track, float search, float lurk)
        {
            chaseFloor = floor;
            this.outpace = outpace;
            chaseRamp = ramp;
            noticeSeconds = notice;
            trackSeconds = track;
            searchSeconds = search;
            lurkChance = lurk;
        }
    }

    // 연출로 시작하는 추격 (엘리베이터를 기다릴 때, 지하 수용 구역).
    [Serializable]
    public sealed class ScriptedChase
    {
        [Tune("07의 세기")] public ChasePressure pressure = new();
        [Tune("시작까지 (초)"), Tooltip("엘리베이터는 호출한 뒤, 지하는 수용 구역 안쪽에 닿은 뒤")]
        public float delay = 10f;
        [Tune("나타나서 달려들기까지 (초)"), Tooltip("문을 부수고 나온 07이 이만큼 서서 노려본다. 그동안 도망칠 틈이 생긴다")]
        public float stare = 2f;
        [Tune("문 부수는 소리")] public EventSound burst = new(1f, 0.85f, 26f);
        [Tune("잡힌 뒤 다시 나오기까지 (초)"), Tooltip("체크포인트로 돌아간 뒤 07이 처음 나온 자리에서 다시 달려 나오기까지. 지하 추격은 수용 구역 안쪽에 다시 닿아야 나온다")]
        public float rehunt = 6f;

        public ScriptedChase() { }

        public ScriptedChase(ChasePressure pressure, float delay, float stare)
        {
            this.pressure = pressure;
            this.delay = delay;
            this.stare = stare;
        }
    }

    #endregion

    // 엘리베이터를 타고 내려가기, 지하 내부 조종실의 회수, 최종 설비 연출 (UndergroundFlow).
    [Serializable]
    public sealed class Underground
    {
        [Tune("문 닫힌 엘리베이터를 07이 두드리는 소리")] public EventSound liftBang = new(0.95f, 0.85f, 16f);
        [Tune("두드리다 물러나기까지 (초)")] public float liftBangSeconds = 3f;
        [Tune("내려가는 시간 (초)"), Tooltip("B2 버튼을 누른 뒤 지하 문이 열리기까지. 화면이 검은 채 모터 소리만 난다")]
        public float descendSeconds = 8f;
        [Tune("내려가는 모터 소리")] public EventSound descent = new(0.55f, 0.75f, 12f);
        [Tune("회수 통로 차단문 닫히는 소리")] public EventSound shutterSlam = new(1.1f, 0.8f, 30f);
        [Tune("회수 장치 도는 소리")] public EventSound recallHum = new(0.7f, 0.6f, 14f);
        [Tune("설비 통로 문이 열리기까지 (초)"), Tooltip("회수 장치를 켜고 '실험체 회수'가 뜬 뒤")]
        public float plantDoorDelay = 3.5f;
        [Tune("수용 구역 사이렌 크기", 0f, 1f)] public float sirenVolume = 0.45f;
    }

    // 인스펙터에 한글 이름을 띄운다. 범위를 주면 float는 슬라이더로 보인다. (그리는 쪽은 Editor/TuneDrawer.cs)
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TuneAttribute : PropertyAttribute
    {
        public readonly string Text;
        public readonly bool HasRange;
        public readonly float Min;
        public readonly float Max;

        public TuneAttribute(string text) => Text = text;

        public TuneAttribute(string text, float min, float max)
        {
            Text = text;
            HasRange = true;
            Min = min;
            Max = max;
        }
    }
}
