using System;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // RealHyunzun_Main의 연출 이벤트(큰 소리, 07이 튀어나오는 순간)와 07의 추격을 한곳에서 조절한다.
    // IntroDirector와 HospitalFlow, 그리고 HospitalFlow가 깨우는 07(StalkerAI)이 이 값을 읽는다.
    // 에셋이라서 플레이 중에 바꿔도 바로 반영되고, 플레이를 멈춰도 바꾼 값이 남는다. 씬을 다시 빌드해도 지워지지 않는다.
    [CreateAssetMenu(fileName = "EventTuning", menuName = "Claude Game/Event Tuning")]
    public sealed class EventTuning : ScriptableObject
    {
        [Header("07")]
        [Tune("07 움직임과 감각")] public MonsterTuning monster = new();
        [Tune("추격 음악 크기")] public ChaseMusic chaseMusic = new();

        [Header("도입부 (472번 문까지)")]
        [Tune("눈 뜰 때 셔터 소리")] public FlatSound wakeShutter = new(0.55f, 0.9f);
        [Tune("철문을 연 뒤 안쪽 노크")] public HeavyDoorAnswer heavyDoorAnswer = new();
        [Tune("472번 문 너머 발소리")] public HallDoorStep hallDoorStep = new();
        [Tune("번호를 넣은 뒤 카메라가 뜯김")] public CameraRip cameraRip = new();
        [Tune("메인 홀에 들어설 때")] public EnterHall enterHall = new();

        [Header("메인 홀 이후")]
        [Tune("병동에 들어서면 07이 깨어남")] public WardWake wardWake = new();
        [Tune("엘리베이터 호출")] public ElevatorCall elevator = new();
        [Tune("준비실에서 07이 튀어나옴")] public PrepBurst prepBurst = new();
        [Tune("수용실 C에서 07이 문을 부숨")] public Breach breach = new();
        [Tune("회수 장치")] public Recovery recovery = new();
        [Tune("07에게 잡혔을 때")] public Caught caught = new();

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

    [Serializable]
    public sealed class ChaseMusic
    {
        [Tune("쫓길 때", 0f, 1f)] public float chase = 1f;
        [Tune("놓치고 수색할 때", 0f, 1f)] public float search = 0.35f;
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
        [Tune("잠금이 풀리기까지 (초)")] public float unlockAfter = 0.5f;
        [Tune("472번 문 잠금 풀림")] public EventSound doorClunk = new(1f, 0.8f, 24f);
        [Tune("해제 신호음")] public EventSound doorAccept = new(1f, 1f, 24f);
        [Tune("모니터 삑")] public EventSound monitorBeep = new(0.35f, 1.3f, 6f);
        [Tune("기어 오는 소리까지 (초)")] public float crawlAfter = 1f;
        [Tune("환기구 속 기어 오는 소리")] public EventSound ventCrawl = new(0.9f, 1.2f, 24f);
        [Tune("카메라가 뜯기기까지 (초)")] public float ripAfter = 0.45f;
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
        [Tune("깨어난 뒤 봐주는 시간 (초)"), Tooltip("이 시간 동안 07은 플레이어를 봐도 쫓지 않고, 소리를 듣지 않고, 잡지 않는다")]
        public float grace = 6f;
        [Tune("멀리서 문 부딪히는 소리")] public EventSound doorBang = new(0.75f, 0.9f, 22f);
        [Tune("다시 깨우기까지 (초)"), Tooltip("진료동에 가 있는 동안 치워 둔 07을, 플레이어가 병동에 이 시간만큼 머물면 다시 깨운다")]
        public float rewakeAfter = 1.5f;
        [Tune("다시 깨울 때 최소 거리"), Tooltip("플레이어에게서 이만큼 떨어진 배회 지점에서 깨어난다")]
        public float rewakeDistance = 7f;
        [Tune("다시 깨운 뒤 봐주는 시간 (초)")] public float rewakeGrace = 4f;
    }

    [Serializable]
    public sealed class ElevatorCall
    {
        [Tune("호출 수락음")] public EventSound accepted = new(0.8f, 1f, 14f);
        [Tune("엘리베이터가 올라오는 시간 (초)"), Tooltip("호출하고 나서 문이 열릴 때까지 버텨야 하는 시간")]
        public float travelSeconds = 26f;
        [Tune("도착 신호음")] public EventSound arriveBeep = new(0.9f, 1.25f, 16f);
        [Tune("도착 덜컹")] public EventSound arriveRumble = new(0.5f, 1.5f, 12f);
    }

    [Serializable]
    public sealed class PrepBurst
    {
        [Tune("호출하고 나서 (초)")] public float delay = 3.5f;
        [Tune("문 부서지는 소리")] public EventSound slam = new(1f, 0.8f, 24f);
        [Tune("포효")] public EventSound roar = new(1f, 0.95f, 26f);
        [Tune("나온 뒤 봐주는 시간 (초)"), Tooltip("이 시간 동안 07은 플레이어를 봐도 쫓지 않고, 소리를 듣지 않고, 잡지 않는다")]
        public float grace = 0.5f;
        [Tune("곧장 플레이어 쪽으로"), Tooltip("끄면 나와서 그냥 배회한다")]
        public bool headToPlayer = true;
    }

    [Serializable]
    public sealed class Breach
    {
        [Tune("문 부서지는 소리")] public EventSound slam = new(1f, 0.7f, 26f);
        [Tune("포효")] public EventSound roar = new(1f, 0.9f, 30f);
        [Tune("나온 뒤 봐주는 시간 (초)"), Tooltip("문이 부서지는 소리를 듣고 돌아설 틈")]
        public float grace = 1.1f;
        [Tune("곧장 플레이어 쪽으로"), Tooltip("끄면 나와서 그냥 배회한다")]
        public bool headToPlayer = true;
        [Tune("사이렌까지 (초)")] public float sirenAfter = 1.2f;
        [Tune("사이렌 볼륨", 0f, 1f)] public float sirenVolume = 0.85f;
        [Tune("회수 통로 열림")] public EventSound gateClunk = new(1f, 0.7f, 20f);
    }

    [Serializable]
    public sealed class Recovery
    {
        [Tune("차단문 닫힘")] public EventSound blastSlam = new(1f, 0.8f, 26f);
        [Tune("사이렌 꺼짐")] public FlatSound powerDown = new(0.6f, 0.9f);
        [Tune("출구가 열리기까지 (초)")] public float exitAfter = 1.4f;
        [Tune("출구 열림")] public EventSound exitClunk = new(0.9f, 0.9f, 12f);
    }

    [Serializable]
    public sealed class Caught
    {
        [Tune("잡힐 때 포효")] public FlatSound roar = new(1f, 1.05f);
        [Tune("다시 깨어날 때 최소 거리"), Tooltip("체크포인트로 돌아간 뒤 07이 플레이어에게서 이만큼 떨어진 곳에서 다시 깨어난다")]
        public float respawnDistance = 8f;
        [Tune("다시 깨어난 뒤 봐주는 시간 (초)")] public float respawnGrace = 5f;
    }

    #endregion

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
