using System.Collections;
using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame
{
    // 2구역 끝 엘리베이터부터 지하 연구부(3구역) 엔딩까지 (RealHyunzun_Main). 목표 HUD는 없다. 소리, 불빛, 장치 화면으로만 알린다.
    //  · 첫 추격: 증축 관제실의 원격 개방 장치가 엘리베이터를 부르면(ElevatorArrival.onCalled) 잠시 뒤 07이 보관소 비상문을 부수고 나온다.
    //    엘리베이터가 올라오는 동안 버티다가 칸 안에 들어서면 문이 닫히고 추격이 끝난다. 07은 문을 몇 번 두드리다 물러난다.
    //    잡히면 증축 관제실로 돌아가고, 잠시 뒤 07이 같은 자리에서 다시 나온다.
    //  · 칸 안의 B2 버튼은 문이 닫힌 뒤에야 듣는다(진행 표시 zone3_ready). 누르면 화면이 검은 채 내려가 지하 승강장에서 문이 열린다.
    //  · 지하에서는 처음에 07이 나오지 않는다. 어두운 수용 구역 안쪽에 닿으면 수용실 C 문이 안에서 부서지고 마지막 추격이 시작된다.
    //    동시에 회수 통로 문이 열리고, 통로에 붉은 유도등이 켜지고, 내부 조종실에서 사이렌이 운다 (수용 위반 대응 수칙 H_19 그대로).
    //    잡히면 수용 구역 입구로 돌아가고, 다시 안쪽에 닿으면 07이 다시 나온다.
    //  · 내부 조종실의 회수 장치를 켜면 뒤쪽 차단문이 닫히고, 불이 한 번 꺼졌다 켜지는 사이 07이 사라진다. 화면에 '실험체 회수'가 뜨고
    //    잠시 뒤 설비 통로 문이 열린다.
    //  · 최종 설비실: 조작대의 '설비 재가동'을 누르면 일반 엔딩(외부 제어). 3번 차단기를 내려 예비 전원으로 넘긴 뒤 비상 정지 레버를
    //    당기면 히든 엔딩(연결 차단). 뇌에 피가 있는지는 보지 않는다. 플레이어가 그 자리에서 한 행동만 본다.
    public sealed class UndergroundFlow : MonoBehaviour
    {
        public const string BoardedFlag = "zone3_ready";
        public const string BreachFlag = "b2_breach";
        public const string ReserveFlag = "b2_reserve";

        [Header("연결")]
        [SerializeField] private HospitalFlow flow;
        [SerializeField] private IntroDirector director;
        [SerializeField] private Rigidbody2D playerBody;

        [Header("엘리베이터 첫 추격 (2구역)")]
        [SerializeField] private ElevatorArrival lift;
        [Tooltip("1층 전용 엘리베이터 문")]
        [SerializeField] private StoryGate liftDoor;
        [Tooltip("07이 부수고 나오는 문 (보관소 비상문)")]
        [SerializeField] private StoryGate liftBurstDoor;
        [Tooltip("07이 나오는 자리 (보관소 비상문 안쪽)")]
        [SerializeField] private Transform liftFrom;
        [Tooltip("엘리베이터를 부른 뒤 잡히면 돌아가는 곳")]
        [SerializeField] private Transform liftCheckpoint;
        [Tooltip("엘리베이터 칸 (유니티 좌표). 도착한 뒤 여기 들어서면 문이 닫힌다")]
        [SerializeField] private Rect liftCar;
        [Tooltip("첫 추격 동안 07이 다니는 곳 (엘리베이터 칸과 문 칸은 뺀다)")]
        [SerializeField] private Rect[] liftArea;
        [Tooltip("엘리베이터를 부른 뒤 07이 문을 부수고 나오기까지 초. 0보다 작으면 EventTuning(liftChase.delay) 값을 쓴다")]
        [SerializeField] private float liftChaseDelay = -1f;

        [Header("엘리베이터 첫 추격 연출 (철창에 부딪힌 뒤 옆문을 부순다)")]
        [Tooltip("격리 처치실 문 앞. 07이 지나가는 길")]
        [SerializeField] private Transform rushVia;
        [Tooltip("제어실 남쪽 철창 앞 (복도 쪽). 07이 달려와 부딪힌다. 비우면 예전처럼 바로 쫓는다")]
        [SerializeField] private Transform grateFront;
        [Tooltip("철창 옆 잠긴 문. 07이 몇 번 치다 부수고 들어온다")]
        [SerializeField] private StoryGate breakDoor;
        [Tooltip("07이 문을 칠 때 서는 곳 (복도 쪽)")]
        [SerializeField] private Transform breakFront;
        [Tooltip("문 안쪽을 막고 있던 것 (쓰러진 비품장). 07이 문을 부수면 안으로 밀려나고 더는 막지 않는다")]
        [SerializeField] private Transform breakBlocker;
        [SerializeField, Min(1f)] private float rushSpeed = 6.5f;
        [SerializeField, Min(1)] private int breakHits = 3;
        [SerializeField, Min(0f)] private float grateContactHold;
        [Tooltip("철창을 붙잡고 미는 시간 (grateContactHold 뒤로 더). grateContactHold가 0이면 쓰지 않는다")]
        [SerializeField, Min(0f)] private float gratePressExtra = 1.05f;
        [Tooltip("07이 격리 처치실 문을 열기 전에 비우는 시간 (불이 나가고 조용한 동안). grateContactHold가 0이면 쓰지 않는다")]
        [SerializeField, Min(0f)] private float grateLeadIn;
        [Tooltip("문간에 서 있는 시간. grateContactHold가 0이면 쓰지 않는다")]
        [SerializeField, Min(0f)] private float grateDoorwayPause = 0.62f;

        [Header("내려가기")]
        [SerializeField] private Transform b2Arrival;
        [SerializeField] private StoryGate b2Door;
        [SerializeField] private Transform b2Checkpoint;
        [Tooltip("지하 엘리베이터 칸 안의 층 표시 (0 = 1층, 1 = B1, 2 = B2)")]
        [SerializeField] private ConsoleScreen b2Indicator;

        [Header("지하 마지막 추격")]
        [Tooltip("여기(유니티 좌표)에 닿으면 07이 나온다. 수용 구역 안쪽")]
        [SerializeField] private Rect holdingTrigger;
        [SerializeField] private Rect[] b2Area;
        [Tooltip("07이 나오는 자리 (수용실 C 안)")]
        [SerializeField] private Transform b2From;
        [SerializeField] private StoryGate cellDoor;
        [Tooltip("회수 통로 문. 수용 위반이 나면 저절로 열린다")]
        [SerializeField] private StoryGate passageDoor;
        [SerializeField] private GameObject[] guideLights;
        [SerializeField] private AudioSource siren;
        [Tooltip("전실 안쪽 문. 수용 위반이 나면 등 뒤에서 닫혀 잠기고, 잡혀서 전실로 돌아가면 다시 열린다")]
        [SerializeField] private StoryGate holdingDoor;
        [Tooltip("수용 위반이 나면 끄는 것 (수용실 C 안 숨소리 따위)")]
        [SerializeField] private GameObject[] offOnBreach;

        [Header("지하 마지막 추격 등장 (2026-12-07)")]
        [Tooltip("수용 구역 복도 등. 07이 나오기 전에 깜빡이다 꺼지고, 문이 부서지는 순간 번쩍 켜진다. 비우면 예전처럼 바로 나온다")]
        [SerializeField] private GameObject[] holdingLamps;
        [Tooltip("문이 부서지기 전에 안에서 몇 번 치는지 (처음 한 번만. 잡힌 뒤 다시 나올 때는 바로 부순다)")]
        [SerializeField, Min(0)] private int cellBangs = 3;
        [Tooltip("문간에 선 07이 플레이어를 노려보는 시간 (초). 그다음 달려든다")]
        [SerializeField, Min(0f)] private float breachStare = 1.4f;

        [Header("회수 (내부 조종실)")]
        [Tooltip("회수 통로 차단문. 회수 장치를 켜면 닫힌다")]
        [SerializeField] private StoryGate shutter;
        [Tooltip("0 대기, 1 수용 위반, 2 실험체 회수")]
        [SerializeField] private ConsoleScreen recallScreen;
        [SerializeField] private StoryGate plantDoor;
        [SerializeField] private Transform controlCheckpoint;

        [Header("최종 설비")]
        [Tooltip("0 주 전원, 1 예비 전원, 2 재가동 · 신호 송출, 3 외부 제어 연결 차단")]
        [SerializeField] private ConsoleScreen finalScreen;
        [SerializeField] private BreakerSwitch[] breakers;
        [Tooltip("1번 차단기가 끄는 설비실 천장등")]
        [SerializeField] private GameObject[] roomLights;
        [Tooltip("예비 전원으로 넘어가면 켜지는 붉은 등")]
        [SerializeField] private GameObject[] reserveLights;
        [SerializeField] private AudioSource machineHum;
        [Tooltip("2번 차단기가 끄는 환기 소리")]
        [SerializeField] private AudioSource ventilation;
        [Tooltip("재가동하면 켜지는 화면들 (0 꺼짐, 1 신호)")]
        [SerializeField] private ConsoleScreen[] signalScreens;
        [Tooltip("일반 엔딩에서 몸이 걸어 나가는 곳 (설비실 문 칸). 이 점의 위쪽(up)이 문을 지나가는 방향이다")]
        [SerializeField] private Transform normalExit;
        [Tooltip("일반 엔딩에서 몸이 지나가는 문 (설비실 문). 플레이어가 닫아 두었으면 몸이 문 앞에 멈춰 연다")]
        [SerializeField] private RaycastDoor2D exitDoor;

        [Header("히든 엔딩 (2026-12-07)")]
        [Tooltip("비상 정지 레버. 3번 차단기를 내리면 이 자리에서 잠금 풀리는 소리가 난다")]
        [SerializeField] private Transform stopLever;
        [Tooltip("연결이 끊긴 뒤 07이 설비실 문간에 왔다가 걸어 나가는 곳 (설비 통로 안쪽)")]
        [SerializeField] private Transform hiddenLeave;
        [Tooltip("어둠 속 문간의 07을 비추는 희미한 등. 처음엔 꺼 둔다")]
        [SerializeField] private GameObject hiddenDoorLight;

        [Header("승강기 버튼 (2026-12-07)")]
        [Tooltip("문이 닫혀 B2 버튼을 누를 수 있게 되면 켜지는 버튼 불빛")]
        [SerializeField] private GameObject[] liftButtonGlow;

        [Header("엔딩 문서")]
        [Tooltip("일반 엔딩: 화면이 어두워진 뒤 가운데에 뜨는 문서. 클릭해서 다 넘기면 몇 초 뒤 게임이 꺼진다. 비우면 예전처럼 한 줄과 R 다시 시작")]
        [SerializeField] private Seonho._09.SO.Scripts.DocumentWritingDataSO normalRecord;
        [Tooltip("히든 엔딩 문서")]
        [SerializeField] private Seonho._09.SO.Scripts.DocumentWritingDataSO hiddenRecord;

        private enum Lift { Idle, Waiting, Chasing, Boarded, Down }
        private enum BasementEncounter { Waiting, Chasing, Recalled }

        private Lift _lift = Lift.Idle;
        private BasementEncounter _basement = BasementEncounter.Waiting;
        private bool _ending;

        private EventTuning T => director != null ? director.Tuning : EventTuning.Fallback;
        private Underground U => T.underground;
        private HudOverlay Hud => director != null ? director.Hud : HudOverlay.Instance;

        private void Start()
        {
            if (flow != null) flow.ScriptedRespawn += OnScriptedRespawn;
            foreach (BreakerSwitch breaker in breakers)
                if (breaker != null) breaker.Pulled += OnBreaker;
            SetActive(guideLights, false);
            SetActive(reserveLights, false);
            SetActive(liftButtonGlow, false);
            if (hiddenDoorLight != null) hiddenDoorLight.SetActive(false);
            if (siren != null)
            {
                siren.clip = ProcAudio.Alarm;
                siren.loop = true;
                siren.playOnAwake = false;
            }
            if (machineHum != null)
            {
                machineHum.clip = ProcAudio.PowerHum;
                machineHum.loop = true;
                machineHum.Play();
            }
            // 회수 통로 차단문은 처음에 열려 있다. 회수 장치가 닫는다.
            if (shutter != null)
            {
                shutter.Unlock(false);
                shutter.Door.RestoreOpen(true);
            }
            if (recallScreen != null) recallScreen.Show(0);
            if (finalScreen != null) finalScreen.Show(0);
            if (b2Indicator != null) b2Indicator.Show(0);
            foreach (ConsoleScreen screen in signalScreens)
                if (screen != null) screen.Show(0);
        }

        private void OnDestroy()
        {
            if (flow != null) flow.ScriptedRespawn -= OnScriptedRespawn;
            foreach (BreakerSwitch breaker in breakers)
                if (breaker != null) breaker.Pulled -= OnBreaker;
        }

        private void Update()
        {
            if (playerBody == null || _ending) return;
            Vector2 player = playerBody.position;
            if ((_lift is Lift.Waiting or Lift.Chasing) && lift != null && lift.Arrived && liftCar.Contains(player)) Board();
            if (_lift == Lift.Down && _basement == BasementEncounter.Waiting && holdingTrigger.Contains(player) && !VentCrawler.Inside)
                StartCoroutine(StartB2Chase());
        }

        #region 첫 추격과 엘리베이터

#if UNITY_EDITOR
        internal void PreviewEncounter(IntroDirector.HorrorMoment moment, PlayerInteractor interactor)
        {
            if (moment == IntroDirector.HorrorMoment.Grate)
            {
                Vector2 atDesk = Vector2.MoveTowards(grateFront.position, liftCheckpoint.position, 1.65f);
                director.PlaceForPreview(atDesk, grateFront.position);
                if (interactor.FindTarget() is UseSpot controlSwitch) controlSwitch.Interact(interactor);
                if (!lift.Called) lift.Call();
                return;
            }

            director.PlaceForPreview(liftCar.center, liftDoor.transform.position);
            _lift = Lift.Boarded;
            StoryFlags.Raise(BoardedFlag);
            Descend();
        }
#endif

        // ElevatorArrival.onCalled. 엘리베이터가 올라오기 시작했다.
        public void OnElevatorCalled()
        {
            if (_lift != Lift.Idle) return;
            _lift = Lift.Waiting;
            if (director != null && liftCheckpoint != null) director.SetCheckpoint(liftCheckpoint);
            float delay = liftChaseDelay >= 0f ? liftChaseDelay : T.liftChase.delay;
            if (grateFront != null)
            {
                if (breakDoor != null) _breakDoorMessage = breakDoor.LockedMessage;
                _rush = StartCoroutine(GrateRush(delay, true));
            }
            else StartCoroutine(LiftChaseAfter(delay, true));
        }

        private Coroutine _rush;
        private string _breakDoorMessage;
        internal float GratePressureTime => grateContactHold > 0f ? grateContactHold + gratePressExtra : 0f;
        internal MonsterFSM GrateMonster => flow != null ? flow.Monster : null;
        internal bool HoldingGrate { get; private set; }
        // 철창 연출의 박자. HorrorGrateImpact가 듣고 불빛·몸 반응을 맞춘다. 듣는 게 없으면 예전과 같다.
        //  · GrateRushStarting(처음인지): 07이 격리 처치실 안에 멈춰 있고 아직 문이 열리기 전. 여기서 grateLeadIn초를 비운다.
        //  · GrateCharge: 문간에 서 있던 07이 철창으로 달려들기 시작한다.
        //  · GrateStruck: 철창에 부딪힌 순간. · GrateReleased: 철창을 놓았다.
        public event System.Action<bool> GrateRushStarting;
        public event System.Action GrateCharge;
        public event System.Action GrateStruck;
        public event System.Action GrateReleased;

        // 07이 격리 처치실에서 튀어나와 제어실 철창까지 달려와 부딪힌다 (쿵). 곧바로 철창 옆 잠긴 문으로 가서
        // 몇 번 치다 부수고 들어온다. 그 전에 플레이어가 환풍구에 들어가면 문을 그만 치고 07의 추격에 맡긴다.
        // 이 연출부터 엘리베이터에 탈 때까지 추격 음악이 계속 깔린다. 잡히면 체크포인트에서 이 연출부터 다시 한다.
        private IEnumerator GrateRush(float delay, bool first)
        {
            if (flow == null) yield break;
            bool pressOnBars = grateContactHold > 0f;
            flow.ForceChaseMusic = !pressOnBars;
            yield return new WaitForSeconds(delay);
            while (flow.Capturing) yield return null;
            if (!first) yield return new WaitForSeconds(0.8f);
            if (_lift is not (Lift.Waiting or Lift.Chasing) || flow.InScriptedChase) yield break;
            MonsterFSM monster = flow.Monster;
            if (monster == null) yield break;
            _lift = Lift.Chasing;
            if (liftBurstDoor != null && !pressOnBars) liftBurstDoor.Unlock(true);
            Vector2 from = liftFrom != null ? (Vector2)liftFrom.position : playerBody.position;
            flow.BeginScriptedChase(T.liftChase, liftArea, from, !pressOnBars, false);
            yield return null;
            Freeze(monster, from);
            EnemyVisual visual = monster.GetComponentInChildren<EnemyVisual>();
            if (pressOnBars)
            {
                // 문이 열리기 전에 한 박자 비운다 (불이 나가고 아무 소리도 없는 동안).
                GrateRushStarting?.Invoke(first);
                if (grateLeadIn > 0f) yield return new WaitForSeconds(grateLeadIn);
                if (liftBurstDoor != null) liftBurstDoor.Unlock(true);
                AudioHub.Instance?.PlayAt(ProcAudio.Clunk, from, 0.42f, 0.74f, 18f);
            }
            else
                AudioHub.Instance?.PlayAt(ProcAudio.Roar, from, 0.9f, 1f, 24f);
            yield return new WaitForSeconds(pressOnBars ? 0.74f : 0.25f);

            // 1) 철창까지 달려와 부딪힌다
            if (rushVia != null) yield return Run(monster, visual, rushVia.position, null, pressOnBars ? 0.55f : 1f);
            // The silhouette stops in the doorway long enough to be mistaken for a bystander.
            if (pressOnBars && rushVia != null) yield return new WaitForSeconds(grateDoorwayPause);
            if (pressOnBars) GrateCharge?.Invoke();
            yield return Run(monster, visual, grateFront.position, null, pressOnBars ? 1.55f : 1f);
            Vector2 grate = grateFront.position;
            HoldingGrate = pressOnBars;
            GrateStruck?.Invoke();
            if (AudioHub.Instance != null)
            {
                if (!pressOnBars) AudioHub.Instance.PlayAt(ProcAudio.Slam, grate, 1f, 0.7f, 30f);
                AudioHub.Instance.PlayAt(ProcAudio.ShutterSlam, grate, 1f, 0.8f, 30f);
            }
            if (pressOnBars)
            {
                yield return new WaitForSeconds(grateContactHold);
                AudioHub.Instance?.PlayAt(ProcAudio.DuctHand, grate, 0.58f, 0.68f, 14f);
                yield return new WaitForSeconds(GratePressureTime - grateContactHold);
                HoldingGrate = false;
                GrateReleased?.Invoke();
                flow.ForceChaseMusic = true;
            }
            Vector2 back = from - grate;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector2.down;
            yield return Run(monster, visual, grate + back * 0.3f, null, 3f);
            yield return new WaitForSeconds(0.2f);

            // 2) 곧바로 옆 잠긴 문을 쳐서 부순다. 그 전에 환풍구로 들어가면 07에게 맡긴다.
            if (breakDoor != null && breakDoor.Locked && breakFront != null)
            {
                yield return Run(monster, visual, breakFront.position, () => VentCrawler.Inside);
                Vector2 door = breakDoor.transform.position;
                Vector2 stand = breakFront.position;
                if (pressOnBars && !VentCrawler.Inside)
                {
                    AudioHub.Instance?.PlayAt(ProcAudio.Clunk, door, 0.52f, 1.23f, 16f);
                    yield return new WaitForSeconds(0.48f);
                }
                for (int hit = 0; hit < breakHits && !VentCrawler.Inside; hit++)
                {
                    yield return Run(monster, visual, Vector2.MoveTowards(stand, door, 0.22f), null, 5f);
                    if (AudioHub.Instance != null)
                    {
                        bool last = hit == breakHits - 1;
                        AudioHub.Instance.PlayAt(ProcAudio.Slam, door, last ? 1f : 0.9f, Random.Range(0.75f, 0.85f), 26f);
                        if (last) AudioHub.Instance.PlayAt(ProcAudio.ShutterSlam, door, 1f, 0.7f, 30f);
                    }
                    yield return Run(monster, visual, stand, null, 2f);
                    if (hit < breakHits - 1)
                    {
                        float pause = pressOnBars
                            ? (hit == breakHits - 2 ? 1.12f : 0.20f)
                            : Random.Range(0.45f, 0.65f);
                        yield return new WaitForSeconds(pause);
                    }
                }
                if (!VentCrawler.Inside)
                {
                    breakDoor.Unlock(true);
                    PushBlocker(true);
                }
            }

            // 3) 이제 07이 쫓는다 (환풍구에 있으면 07이 알아서 길을 바꾼다).
            _rush = null;
            if (_lift == Lift.Chasing && flow.InScriptedChase && monster.isActiveAndEnabled) monster.Hunt(0f);
        }

        private static void Freeze(MonsterFSM monster, Vector2 at)
        {
            monster.Place(at, 9999f);
            monster.Hold(9999f);
        }

        // 07을 직접 옮긴다 (판단은 Freeze로 멈춰 둔 채). abort가 참이 되면 멈춘다.
        private IEnumerator Run(MonsterFSM monster, EnemyVisual visual, Vector2 to, System.Func<bool> abort, float speedScale = 1f)
        {
            while (monster != null && monster.isActiveAndEnabled)
            {
                if (abort != null && abort()) break;
                Vector3 at = monster.transform.position;
                Vector2 next = Vector2.MoveTowards(at, to, rushSpeed * speedScale * Time.deltaTime);
                monster.transform.position = new Vector3(next.x, next.y, at.z);
                if (visual != null) visual.SetWalking(true);
                if ((next - to).sqrMagnitude < 0.0001f) break;
                yield return null;
            }
            if (visual != null) visual.SetWalking(false);
        }

        private void RelockBreakDoor()
        {
            PushBlocker(false);
            if (breakDoor == null || breakDoor.Locked) return;
            breakDoor.Lock(_breakDoorMessage ?? "");
        }

        private Vector3 _blockerPos;
        private Quaternion _blockerRot;
        private bool _blockerSaved;

        private void PushBlocker(bool pushed)
        {
            if (breakBlocker == null) return;
            if (!_blockerSaved)
            {
                _blockerPos = breakBlocker.position;
                _blockerRot = breakBlocker.rotation;
                _blockerSaved = true;
            }
            Vector3 into = breakDoor != null ? _blockerPos - breakDoor.transform.position : Vector3.up;
            into.z = 0f;
            into = into.sqrMagnitude > 0.0001f ? into.normalized : Vector3.up;
            breakBlocker.SetPositionAndRotation(pushed ? _blockerPos + into * 0.6f : _blockerPos,
                pushed ? _blockerRot * Quaternion.Euler(0f, 0f, 22f) : _blockerRot);
            foreach (Collider2D c in breakBlocker.GetComponentsInChildren<Collider2D>(true)) c.enabled = !pushed;
        }

        private IEnumerator LiftChaseAfter(float seconds, bool burst)
        {
            yield return new WaitForSeconds(seconds);
            if (_lift is not (Lift.Waiting or Lift.Chasing) || flow == null || flow.InScriptedChase) yield break;
            if (burst && liftBurstDoor != null) liftBurstDoor.Unlock(true);
            _lift = Lift.Chasing;
            flow.BeginScriptedChase(T.liftChase, liftArea, liftFrom != null ? (Vector2)liftFrom.position : playerBody.position, burst);
        }

        private void Board()
        {
            bool chasing = _lift == Lift.Chasing;
            _lift = Lift.Boarded;
            if (_rush != null)
            {
                StopCoroutine(_rush);
                _rush = null;
            }
            HoldingGrate = false;
            if (flow != null) flow.ForceChaseMusic = false;
            StartCoroutine(BoardRoutine(chasing));
        }

        private IEnumerator BoardRoutine(bool chasing)
        {
            if (liftDoor != null)
            {
                liftDoor.Door.SetOpen(false);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.ShutterSlam, liftDoor.transform.position, 0.5f, 1.25f);
            }
            if (chasing && flow != null && flow.Monster != null) flow.Monster.Hold(U.liftBangSeconds + 1f);
            yield return new WaitForSeconds(0.9f);
            if (liftDoor != null) liftDoor.Lock("");
            StoryFlags.Raise(BoardedFlag);
            // 버튼판의 B2에 불이 들어온다 (이제 누를 수 있다).
            SetActive(liftButtonGlow, true);
            if (AudioHub.Instance != null && liftButtonGlow != null && liftButtonGlow.Length > 0 && liftButtonGlow[0] != null)
                AudioHub.Instance.PlayAt(ProcAudio.Beep, liftButtonGlow[0].transform.position, 0.45f, 1.1f, 6f);
            if (!chasing || flow == null)
            {
                if (flow != null && flow.InScriptedChase) flow.EndScriptedChase(true);
                yield break;
            }
            // 닫힌 문을 몇 번 두드리다 물러난다.
            Vector2 at = liftDoor != null ? (Vector2)liftDoor.transform.position : playerBody.position;
            for (float t = 0f; t < U.liftBangSeconds; t += 0.8f)
            {
                U.liftBang.PlayAt(ProcAudio.DoorBang, at, 0.08f);
                yield return new WaitForSeconds(Random.Range(0.6f, 1.0f));
            }
            flow.EndScriptedChase(true);
        }

        // 칸 안의 B2 버튼. 문이 닫힌 뒤에만 눌린다 (UseSpot의 진행 표시 zone3_ready).
        public void Descend()
        {
            if (_lift != Lift.Boarded) return;
            _lift = Lift.Down;
            StartCoroutine(DescendRoutine());
        }

        private IEnumerator DescendRoutine()
        {
            director.HoldPlayer(true);
            if (flow != null && flow.InScriptedChase) flow.EndScriptedChase(true);
            SetActive(liftButtonGlow, false);
            Vector2 car = playerBody.position;
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, car, 0.7f, 0.8f);
            yield return new WaitForSeconds(0.6f);
            U.descent.PlayAt(ProcAudio.EngineAway, car);
            AudioSource rumble = AudioHub.Instance != null
                ? AudioHub.Instance.LoopAt(ProcAudio.Rumble, car, U.descent.volume, U.descendSeconds, 10f) : null;
            // LiftStallScare가 붙어 있으면 내려가다 멈추고, 어둠 속에서 머리 위를 긁는다 (없으면 예전 그대로).
            if (TryGetComponent(out LiftStallScare stall))
                yield return stall.Play(liftDoor != null ? (Vector2)liftDoor.transform.position : car, rumble, Hud);
            if (Hud != null) yield return Hud.FadeTo(1f, 1.6f);

            // 검은 화면 동안 지하 칸으로 옮긴다.
            Teleport(b2Arrival);
            if (director != null && b2Checkpoint != null) director.SetCheckpoint(b2Checkpoint);
            if (flow != null) flow.EnterZone3();
            float rest = Mathf.Max(1f, U.descendSeconds - 3.2f);
            if (b2Indicator != null) b2Indicator.Show(1);
            if (AudioHub.Instance != null) AudioHub.Instance.LoopAt(ProcAudio.Rumble, playerBody.position, U.descent.volume * 0.8f, rest, 10f);
            yield return new WaitForSeconds(rest * 0.5f);
            if (b2Indicator != null) b2Indicator.Show(2);
            yield return new WaitForSeconds(rest * 0.5f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Accept, playerBody.position, 0.6f, 0.7f);
            if (Hud != null) yield return Hud.FadeTo(0f, 1.6f);
            if (b2Door != null)
            {
                b2Door.Unlock(true);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.ShutterSlam, b2Door.transform.position, 0.4f, 1.3f);
            }
            director.HoldPlayer(false);
        }

        private void Teleport(Transform point)
        {
            if (point == null || playerBody == null) return;
            playerBody.position = point.position;
            playerBody.rotation = point.eulerAngles.z;
            playerBody.transform.SetPositionAndRotation(point.position, point.rotation);
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
            Physics2D.SyncTransforms();
        }

        #endregion

        #region 지하 마지막 추격과 회수

        // 수용 구역 안쪽 끝에 닿으면 (2026-12-07 다시 짬):
        //  1. 등 뒤 전실 문이 쾅 닫혀 잠긴다. 복도 등이 깜빡이다 꺼지고 조용해진다.
        //  2. 지나온 수용실 C 문을 안에서 친다. 점점 세게 (처음 한 번만).
        //  3. 용접된 문이 부서지는 순간 복도 등이 번쩍 켜지고, 07이 문간(복도 쪽)에 서서 플레이어를 노려본다. 사이렌이 운다.
        //  4. 노려보던 07이 달려든다. 회수 통로 쪽으로만 도망칠 수 있다.
        // 예전에는 07이 수용실 안쪽에서 나와 플레이어가 등지고 있는 동안 아무도 못 보고 추격이 시작됐다.
        private IEnumerator StartB2Chase()
        {
            _basement = BasementEncounter.Chasing;
            ScriptedChase chase = T.b2Chase;
            bool first = !StoryFlags.Has(BreachFlag);
            bool staged = holdingLamps != null && holdingLamps.Length > 0;
            AudioHub hub = AudioHub.Instance;
            yield return new WaitForSeconds(chase.delay);
            if (_basement != BasementEncounter.Chasing || flow == null) yield break;

            // 1. 전실로 돌아가는 문이 등 뒤에서 닫힌다. 회수 통로 쪽으로만 갈 수 있다.
            if (holdingDoor != null && !holdingDoor.Locked)
            {
                holdingDoor.Lock("");
                if (hub != null) hub.PlayAt(ProcAudio.ShutterSlam, holdingDoor.transform.position, 0.7f, 1.1f);
            }
            Vector2 cell = cellDoor != null ? (Vector2)cellDoor.transform.position : playerBody.position;
            if (staged)
            {
                if (hub != null) hub.SetAmbience(0.25f);
                yield return FlickerLamps(first ? 1.1f : 0.5f);
                SetActive(holdingLamps, false);
                // 바탕 밝기도 거의 끈다 (등만 꺼서는 복도가 그대로 보였다).
                flow.HoldAmbient(0.1f, 2f);
                if (hub != null) hub.PlayAt(ProcAudio.LightPop, cell, 0.5f, 0.8f, 14f);
                yield return new WaitForSeconds(first ? 0.9f : 0.3f);

                // 2. 안에서 문을 친다 (처음 한 번만).
                if (first)
                    for (int hit = 0; hit < cellBangs; hit++)
                    {
                        float k = cellBangs > 1 ? hit / (cellBangs - 1f) : 1f;
                        if (hub != null) hub.PlayAt(ProcAudio.DoorBang, cell, Mathf.Lerp(0.55f, 1f, k), Mathf.Lerp(0.9f, 0.72f, k), 24f);
                        ScareFx.Jolt(Mathf.Lerp(0.2f, 0.55f, k), 0.4f);
                        if (ScreenBreak.Active) ScreenBreak.Shudder(0.08f + 0.1f * k);
                        NoiseBus.Emit(cell, 3f);
                        yield return new WaitForSeconds(hit < cellBangs - 2 ? 1.05f : 0.6f);
                    }
            }

            // 처음 한 번: 수용 위반. 회수 통로가 열리고 유도등과 사이렌이 켜진다.
            if (first)
            {
                StoryFlags.Raise(BreachFlag);
                if (passageDoor != null) passageDoor.Unlock(true);
                SetActive(guideLights, true);
                if (siren != null)
                {
                    siren.volume = U.sirenVolume;
                    siren.Play();
                }
                if (recallScreen != null) recallScreen.Show(1);
                SetActive(offOnBreach, false);
            }

            // 3. 문이 부서진다. 07은 문간(복도 쪽)에 선다.
            if (cellDoor != null) cellDoor.Unlock(true);
            Vector2 inside = b2From != null ? (Vector2)b2From.position : cell;
            Vector2 outward = cell - inside;
            outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector2.up;
            // 문간 바로 바깥(0.55)은 벽 모서리에 걸려 07이 길을 못 찾았다. 복도 안쪽으로 0.9 나와 선다.
            Vector2 doorway = staged ? cell + outward * 0.9f : inside;
            if (staged && hub != null)
            {
                hub.PlayAt(ProcAudio.Slam, cell, 1f, 0.7f, 30f);
                hub.PlayAt(ProcAudio.ShutterSlam, cell, 1f, 0.62f, 30f);
                ScareFx.Jolt(0.9f, 0.8f);
                if (ScreenBreak.Active) ScreenBreak.Heart(150f, 0.8f, 0.2f);
            }
            float stare = staged ? breachStare : chase.stare;
            flow.BeginScriptedChase(chase, b2Area, doorway, !staged, false);
            yield return null;
            if (flow.Monster != null && flow.Monster.isActiveAndEnabled) flow.Monster.Hunt(stare);
            if (!staged) yield break;
            // 번쩍 켜진 등 아래 문간에 07이 서 있다.
            SetActive(holdingLamps, true);
            flow.HoldAmbient(0.42f, 4f);
            if (hub != null)
            {
                hub.PlayAt(ProcAudio.Roar, doorway, 1f, 0.85f, 30f);
                hub.SetAmbience(1f);
            }
            yield return FlickerLamps(0.35f);
            SetActive(holdingLamps, true);
            flow.HoldAmbient(-1f);
        }

        private IEnumerator FlickerLamps(float seconds)
        {
            if (holdingLamps == null) yield break;
            for (float t = 0f; t < seconds; t += 0.07f)
            {
                foreach (GameObject lamp in holdingLamps)
                    if (lamp != null) lamp.SetActive(Random.value < 0.5f);
                yield return new WaitForSeconds(0.07f);
            }
        }

        private void OnScriptedRespawn()
        {
            if (_lift == Lift.Chasing && grateFront != null)
            {
                // 제어실로 돌아갔다. 부순 문을 다시 닫아 걸고, 07이 튀어나오는 연출부터 다시 한다.
                if (_rush != null) StopCoroutine(_rush);
                HoldingGrate = false;
                RelockBreakDoor();
                flow.EndScriptedChase(false);
                _rush = StartCoroutine(GrateRush(0f, false));
                return;
            }
            if (_lift == Lift.Chasing)
            {
                // 증축 관제실로 돌아갔다. 07은 보관소 비상문 안쪽에 서 있다가 잠시 뒤 다시 나온다.
                StartCoroutine(LiftChaseAfter(T.liftChase.rehunt, false));
                // BeginScriptedChase를 다시 부를 수 있게 지금 추격은 끝낸다 (07은 치우지 않는다).
                flow.EndScriptedChase(false);
                return;
            }
            if (_basement == BasementEncounter.Chasing)
            {
                // 수용 구역 입구로 돌아갔다. 07은 치우고, 다시 안쪽에 닿으면 수용실 C에서 다시 나온다.
                _basement = BasementEncounter.Waiting;
                flow.EndScriptedChase(true);
                if (holdingDoor != null) holdingDoor.Unlock(true);
                SetActive(holdingLamps, true);
                flow.HoldAmbient(-1f);
                if (AudioHub.Instance != null) AudioHub.Instance.SetAmbience(1f);
            }
        }

        // 내부 조종실 회수 장치 (진행 표시 b2_breach가 있어야 눌린다).
        public void Recall()
        {
            if (_basement == BasementEncounter.Recalled) return;
            _basement = BasementEncounter.Recalled;
            StartCoroutine(RecallRoutine());
        }

        private IEnumerator RecallRoutine()
        {
            if (shutter != null)
            {
                shutter.Lock("");
                U.shutterSlam.PlayAt(ProcAudio.ShutterSlam, shutter.transform.position);
                NoiseBus.Emit(shutter.transform.position, 4f);
            }
            // 불이 한 번 꺼졌다 켜지는 사이 07이 사라진다. 쓰러지거나 죽는 모습은 보이지 않는다.
            if (Hud != null) Hud.SetFade(0.92f);
            if (flow != null) flow.EndScriptedChase(true);
            if (siren != null) siren.Stop();
            SetActive(guideLights, false);
            U.recallHum.PlayAt(ProcAudio.PowerDown, playerBody.position);
            yield return new WaitForSeconds(0.45f);
            if (Hud != null) Hud.SetFade(0f);
            if (recallScreen != null) recallScreen.Show(2);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Accept, recallScreen != null ? (Vector2)recallScreen.transform.position : playerBody.position, 0.7f, 0.8f);
            if (director != null && controlCheckpoint != null) director.SetCheckpoint(controlCheckpoint);
            yield return new WaitForSeconds(U.plantDoorDelay);
            if (plantDoor != null)
            {
                plantDoor.Unlock(true);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, plantDoor.transform.position, 0.9f, 0.8f);
            }
        }

        #endregion

        #region 최종 설비와 엔딩

        private void OnBreaker(BreakerSwitch breaker)
        {
            if (_ending || breaker == null) return;
            switch (breaker.Number)
            {
                case 1:
                    // 설비실 천장등. 화면 불빛만 남는다.
                    SetActive(roomLights, false);
                    if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.LightPop, breaker.transform.position, 0.6f);
                    break;
                case 2:
                    if (ventilation != null) ventilation.Stop();
                    break;
                case 3:
                    // 주 전원이 끊기고 예비 전원으로 넘어간다. 그때부터 비상 정지 레버가 풀린다 (정지 경위서 H_16).
                    StoryFlags.Raise(ReserveFlag);
                    if (finalScreen != null) finalScreen.Show(1);
                    SetActive(reserveLights, true);
                    if (machineHum != null) machineHum.pitch = 0.8f;
                    if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.PowerDown, breaker.transform.position, 0.7f, 1.2f);
                    // 레버 쪽에서 걸쇠가 빠지는 소리가 난다 (주 전원이 살아 있는 동안 레버를 잡아 두던 잠금).
                    if (stopLever != null) StartCoroutine(LeverReleased());
                    break;
            }
        }

        private IEnumerator LeverReleased()
        {
            yield return new WaitForSeconds(0.9f);
            if (_ending || AudioHub.Instance == null) yield break;
            AudioHub.Instance.PlayAt(ProcAudio.Clunk, stopLever.position, 0.8f, 1.35f, 10f);
            if (Hud != null) Hud.Toast("벽의 비상 정지 레버 쪽에서 걸쇠가 빠지는 소리가 났다.", 4f);
        }

        // 조작대 '설비 재가동'. 최종 설비 작동 지침이 시키는 대로 한다.
        public void Reactivate()
        {
            if (_ending) return;
            _ending = true;
            StartCoroutine(NormalEnding());
        }

        // 비상 정지 레버. 3번 차단기를 내린 뒤에만 움직이고, 손에 피가 넉넉해야 끝까지 당긴다.
        public void CutLink()
        {
            if (_ending) return;
            _ending = true;
            StartCoroutine(HiddenEnding());
        }

        private IEnumerator NormalEnding()
        {
            director.HoldPlayer(true);
            if (Hud != null) Hud.Suppressed = true;
            if (finalScreen != null) finalScreen.Show(2);
            foreach (ConsoleScreen screen in signalScreens)
                if (screen != null) screen.Show(1);
            if (machineHum != null) machineHum.pitch = 1.15f;
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.PowerUp, 0.9f);
            yield return new WaitForSeconds(2f);

            // 신호가 들어온다. 꽂아 둔 혈관이 저절로 빠지고, 설비가 정한 순서로 다시 꽂힌다.
            foreach (institution socket in director.Sockets)
            {
                if (socket == null || !socket.HasVessel) continue;
                socket.IsRelease();
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.9f);
            Connect(director.LegSocket);
            yield return new WaitForSeconds(0.45f);
            Connect(director.EyeSocket);
            yield return new WaitForSeconds(0.45f);
            Connect(director.HandSocket);

            // 몸은 문 앞(방 쪽) → 문 칸 → 설비 통로 순서로 걷는다. 곧장 한 방향으로 밀면 비스듬히 선 자리에서 문틀에 걸린다.
            Vector2 exit = normalExit != null ? (Vector2)normalExit.position : playerBody.position + (Vector2)playerBody.transform.up * 2f;
            Vector2 through = normalExit != null ? (Vector2)normalExit.up : (Vector2)playerBody.transform.up;
            Vector2 doorstep = exit - through * 0.75f;
            float startAngle = playerBody.rotation;
            Vector2 toStep = doorstep - playerBody.position;
            float targetAngle = AngleOf(toStep.sqrMagnitude > 0.01f ? toStep : through);
            for (float t = 0f; t < 5f; t += Time.fixedDeltaTime)
            {
                float k = t / 5f;
                Pull(director.BrainSocket, 0f, k);
                Pull(director.EarSocket, 0f, k);
                Pull(director.LegSocket, 100f, k);
                Pull(director.EyeSocket, 100f, k);
                Pull(director.HandSocket, 100f, k);
                if (t > 2f)
                    playerBody.MoveRotation(Mathf.LerpAngle(startAngle, targetAngle, Mathf.SmoothStep(0f, 1f, (t - 2f) / 3f)));
                yield return new WaitForFixedUpdate();
            }
            yield return WalkTo(doorstep, 4f);
            // 플레이어가 설비실 문을 닫아 두었으면 문 앞에서 멈춰 손으로 연다.
            if (exitDoor != null && !exitDoor.IsOpen)
            {
                yield return TurnTo(AngleOf(through), 0.8f);
                yield return new WaitForSeconds(0.35f);
                exitDoor.SetOpen(true);
                for (float t = 0f; t < 1.6f && !exitDoor.IsOpen; t += Time.deltaTime)
                    yield return null;
            }
            yield return WalkTo(exit, 2f);
            // 문을 지나 설비 통로로 나가는 동안 화면이 꺼진다.
            if (AudioHub.Instance != null) AudioHub.Instance.SetAmbience(0f);
            Coroutine fade = Hud != null ? StartCoroutine(Hud.FadeTo(1f, 2.2f)) : null;
            yield return WalkTo(exit + through * 1.4f, 2.2f);
            if (fade != null) yield return fade;
            yield return new WaitForSeconds(1.2f);
            yield return EndCard("신호 수신 정상", normalRecord);
        }

        // 히든 엔딩 (2026-12-07 다시 짬). 엔딩 문서(OPS-08-001_Failure)대로: 설비가 멈추고 외부 연결 복구가 실패한다.
        // 08(플레이어)은 07과 같은 '통제되지 않는 실험체'가 되어 시설 안에 남는다.
        //  1. 송출 장치가 멎고 불이 꺼진다. 붉은 예비 등도 하나씩 꺼지고, 문간 쪽 등 하나만 꺼질 듯 깜빡인다.
        //  2. 회수 장치가 잡아 두던 것이 풀린다. 멀리서 차단문이 열리고, 발소리가 설비 통로를 따라 다가온다. 몸이 저절로 문 쪽을 본다.
        //  3. 깜빡이는 불빛 속 문간에 07이 선다. 08을 오래 바라보지만 달려들지 않는다. 둘 다 이제 아무의 명령도 받지 않는다.
        //  4. 07이 돌아서 어둠 속으로 걸어 나간다. 혼자 남은 방에 심장 소리만 들리다 화면이 꺼진다.
        private IEnumerator HiddenEnding()
        {
            director.HoldPlayer(true);
            if (Hud != null) Hud.Suppressed = true;
            AudioHub hub = AudioHub.Instance;
            if (finalScreen != null) finalScreen.Show(3);
            if (hub != null) hub.Play2D(ProcAudio.PowerDown, 0.9f);
            if (machineHum != null) machineHum.Stop();
            if (ventilation != null) ventilation.Stop();
            SetActive(roomLights, false);
            foreach (ConsoleScreen screen in signalScreens)
                if (screen != null) screen.Show(0);
            yield return new WaitForSeconds(1.4f);

            // 1. 예비 전원까지 끊긴다. 붉은 등이 하나씩 꺼진다.
            foreach (GameObject lamp in reserveLights)
            {
                if (lamp == null) continue;
                lamp.SetActive(false);
                if (hub != null) hub.PlayAt(ProcAudio.LightPop, lamp.transform.position, 0.4f, 0.8f);
                yield return new WaitForSeconds(0.5f);
            }
            if (hub != null) hub.SetAmbience(0.15f);
            // 바탕 밝기도 낮춘다. 문간 등과 통로 등만 남아 07이 그림자처럼 보인다.
            if (flow != null) flow.HoldAmbient(0.22f, 0.5f);
            Coroutine flicker = hiddenDoorLight != null ? StartCoroutine(FlickerDoorLight()) : null;
            yield return new WaitForSeconds(1.6f);

            MonsterFSM monster = flow != null ? flow.Monster : null;
            Vector2 doorway = normalExit != null ? (Vector2)normalExit.position : playerBody.position + (Vector2)playerBody.transform.up * 2f;
            Vector2 through = normalExit != null ? (Vector2)normalExit.up : (Vector2)playerBody.transform.up;
            Vector2 away = hiddenLeave != null ? (Vector2)hiddenLeave.position : doorway + through * 3f;
            if (monster != null)
            {
                // 2. 멀리서 차단문이 풀리고, 무언가 다가온다.
                Vector2 farDoor = shutter != null ? (Vector2)shutter.transform.position : away;
                if (hub != null) hub.PlayAt(ProcAudio.Clunk, farDoor, 0.9f, 0.6f, 30f);
                yield return new WaitForSeconds(1.2f);
                if (exitDoor != null && !exitDoor.IsOpen) exitDoor.SetOpen(true);
                for (int i = 0; i < 5; i++)
                {
                    if (hub != null) hub.PlayAt(ProcAudio.MonsterStep, Vector2.Lerp(away, doorway, i / 4f), Mathf.Lerp(0.35f, 0.8f, i / 4f), 0.9f, 20f);
                    if (i == 1) StartCoroutine(TurnTo(AngleOf(doorway - playerBody.position), 1.6f));
                    yield return new WaitForSeconds(0.62f);
                }

                // 3. 문간에 선다.
                monster.gameObject.SetActive(true);
                monster.Place(away, 9999f);
                monster.Hold(9999f);
                EnemyVisual visual = monster.GetComponentInChildren<EnemyVisual>();
                Vector2 stand = doorway - through * 0.2f;
                yield return Run(monster, visual, stand, null, 0.22f);
                if (visual != null) visual.SetNoticing(true);
                if (hub != null) hub.PlayAt(ProcAudio.MonsterBreath, stand, 0.6f, 0.85f, 10f);
                if (ScreenBreak.Active) ScreenBreak.Heart(96f, 0.55f, 1.2f);
                yield return new WaitForSeconds(3.2f);
                if (visual != null) visual.SetNoticing(false);
                yield return new WaitForSeconds(0.6f);

                // 4. 돌아서 어둠 속으로 걸어 나간다.
                yield return Run(monster, visual, away, null, 0.2f);
                monster.gameObject.SetActive(false);
            }
            if (flicker != null) StopCoroutine(flicker);
            if (hiddenDoorLight != null) hiddenDoorLight.SetActive(false);
            if (hub != null) hub.PlayAt(ProcAudio.LightPop, doorway, 0.3f, 0.7f);
            yield return new WaitForSeconds(2.2f);
            if (Hud != null) yield return Hud.FadeTo(1f, 2.6f);
            if (ScreenBreak.Active) ScreenBreak.Calm(0f, 1f);
            yield return new WaitForSeconds(1.2f);
            yield return EndCard("외부 신호 없음", hiddenRecord);
        }

        // 문간 쪽 마지막 등. 꺼질 듯 말 듯 깜빡인다 (켜진 때가 더 길다).
        private IEnumerator FlickerDoorLight()
        {
            while (true)
            {
                hiddenDoorLight.SetActive(true);
                yield return new WaitForSeconds(Random.Range(0.25f, 0.9f));
                hiddenDoorLight.SetActive(false);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.16f));
            }
        }

        // 엔딩 문서가 있으면 검은 화면 가운데에 띄우고, 다 읽으면 화면이 다시 어두워지며 게임이 꺼진다 (OpsBriefing).
        // 없으면 예전처럼 설비 화면에 뜨던 한 줄과 다시 시작하는 키만 남긴다. 엔딩 이름 같은 제목 카드는 띄우지 않는다.
        private IEnumerator EndCard(string line, Seonho._09.SO.Scripts.DocumentWritingDataSO record)
        {
            if (record != null)
            {
                float wind = director != null ? director.BriefingWind : 0.14f;
                yield return OpsBriefing.Play(record, OpsBriefing.Finish.Quit, wind);
                yield break;
            }
            if (Hud != null) Hud.HoldCaption(line, "R  처음부터");
            yield return new WaitUntil(() => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame);
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.path);
#endif
        }

        // 엔딩에서 몸이 저절로 걷는다. 목표 쪽으로 돌면서 다가가고, 무엇에 막혀 못 가면 시간이 다 될 때 그만둔다.
        private IEnumerator WalkTo(Vector2 target, float maxSeconds, float speed = 0.9f)
        {
            for (float t = 0f; t < maxSeconds; t += Time.fixedDeltaTime)
            {
                Vector2 to = target - playerBody.position;
                float distance = to.magnitude;
                if (distance < 0.05f) yield break;
                playerBody.MoveRotation(Mathf.MoveTowardsAngle(playerBody.rotation, AngleOf(to), 240f * Time.fixedDeltaTime));
                playerBody.MovePosition(Vector2.MoveTowards(playerBody.position, target, speed * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
        }

        private IEnumerator TurnTo(float angle, float maxSeconds)
        {
            for (float t = 0f; t < maxSeconds && Mathf.Abs(Mathf.DeltaAngle(playerBody.rotation, angle)) > 1f; t += Time.fixedDeltaTime)
            {
                playerBody.MoveRotation(Mathf.MoveTowardsAngle(playerBody.rotation, angle, 240f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
        }

        // 몸의 앞(transform.up)이 dir을 보게 하는 회전값
        private static float AngleOf(Vector2 dir) => Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;

        private static void Connect(institution socket)
        {
            if (socket != null && !socket.HasVessel) socket.ConnectToHeart(Camera.main);
        }

        private static void Pull(institution socket, float target, float amount)
        {
            if (socket == null) return;
            AbstractViscera organ = socket.Organ;
            organ.BloodGauge = Mathf.Lerp(organ.BloodGauge, target, amount * 0.08f + 0.02f);
        }

        #endregion

        private static void SetActive(IEnumerable<GameObject> targets, bool active)
        {
            if (targets == null) return;
            foreach (GameObject target in targets)
                if (target != null) target.SetActive(active);
        }
    }
}
