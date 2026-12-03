using System.Collections;
using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame
{
    // 메인 홀 이후의 진행 (RealHyunzun_Main). 목표 HUD는 없다. 장소·소리·장치의 상태로만 알리고, 기록을 읽는 것은 진행 조건이 아니다.
    //  · 병동에 들어서면 07이 깨어나 병동을 돈다.
    //  · 환자 이송 통로로 진료동에 들어서면 07은 병동에 남는다 (플레이어 눈에 띄지 않을 때 치운다. 병동에 돌아가면 다시 깨운다).
    //  · 진료동 관리실 호출 장치 → 엘리베이터 홀 출입문 해제, 엘리베이터가 지하에서 올라오고, 의료기기 준비실에서 07이 튀어나온다.
    //  · 엘리베이터가 도착하면 문이 열린다. 안의 버튼으로 지하에 내려간다.
    //  · 지하는 처음엔 조용하다. 어두운 수용실 C 앞에 가면 07이 문을 부수고 나오고, 내부 조종실 사이렌이 울리며 회수 통로가 열린다.
    //  · 내부 조종실 장치 → 뒤에서 차단문이 닫히고 사이렌·07 소리가 멎는다. 화면에 "실험체 회수 완료". 07은 보이지 않게 치운다.
    //  · 최종 설비실 장치를 켜면 일반 엔딩. 정지 경위서의 순서(3번 차단기 → 비상 정지 레버)를 따라 하면 숨겨진 엔딩.
    public sealed class HospitalFlow : MonoBehaviour
    {
        public enum Stage
        {
            Hall,
            Ward,
            Clinic,
            ElevatorCalled,
            ElevatorReady,
            Basement,
            Breach,
            Recovered,
            Ended
        }

        public const string BreakerFlag = "final_breaker_3";
        public const string NormalEndingFlag = "ending_normal";
        public const string HiddenEndingFlag = "ending_hidden";

        [Header("플레이어")]
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private PlayerMove playerMove;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private HidingController2D hiding;
        [SerializeField] private HudOverlay hud;
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField] private IntroDirector director;
        [SerializeField] private LayerMask wallMask;

        [Header("07")]
        [SerializeField] private StalkerAI monster;
        [SerializeField] private Rect[] wardArea;
        [SerializeField] private Rect[] clinicArea;
        [SerializeField] private Rect[] basementArea;
        [Tooltip("병동에 처음 들어설 때 07이 깨어나는 곳 (입구에서 먼 쪽)")]
        [SerializeField] private Transform wardWake;
        [SerializeField] private Transform prepBurst;
        [SerializeField] private Transform darkBurst;
        [SerializeField] private Transform waypointRoot;

        [Header("진료동")]
        [SerializeField] private StoryGate shortcutGate;
        [SerializeField] private StoryGate prepGate;
        [SerializeField] private StoryGate elevatorHallGate;
        [SerializeField] private GameObject[] securityLocked;
        [SerializeField] private GameObject[] securityOpen;
        [Tooltip("엘리베이터 문 위 층 표시. 아래층부터 (B2, B1, 1)")]
        [SerializeField] private GameObject[] indicator;
        [SerializeField] private AudioSource shaft;

        [Header("엘리베이터")]
        [SerializeField] private StoryGate carGateUp;
        [SerializeField] private StoryGate carGateDown;
        [SerializeField] private Rect carUp;
        [Tooltip("1층 엘리베이터 칸 → 지하 엘리베이터 칸")]
        [SerializeField] private Vector2 carOffset;
        [SerializeField] private Transform basementCheckpoint;
        [SerializeField, Range(0f, 1f)] private float basementAmbient = 0.34f;

        [Header("지하")]
        [SerializeField] private StoryGate darkGate;
        [SerializeField] private StoryGate recoveryGate;
        [SerializeField] private StoryGate blastGate;
        [SerializeField] private StoryGate controlExitGate;
        [SerializeField] private StoryGate finalWestGate;
        [SerializeField] private AudioSource siren;
        [SerializeField] private GameObject[] sirenLights;
        [SerializeField] private Rect controlRoom;
        [SerializeField] private ConsoleScreen recoveryScreen;
        [SerializeField] private Transform recoveryCheckpoint;

        [Header("최종 설비실")]
        [SerializeField] private ConsoleScreen finalScreen;
        [Tooltip("차단기 번호마다 꺼지는 등 (0번 칸은 비워 둔다)")]
        [SerializeField] private GameObject[] breakerLights;
        [SerializeField] private UnityEvent onNormalEnding = new();
        [SerializeField] private UnityEvent onHiddenEnding = new();

        [Header("밝기")]
        [Tooltip("구역마다 바라는 주변 밝기. 메인 홀에 들어선 뒤부터 플레이어가 선 구역을 따라 천천히 바꾼다.")]
        [SerializeField] private Rect[] ambientRects;
        [SerializeField] private float[] ambientLevels;

        private bool _catching;
        private bool _breaker3;
        private float _inWardFor;

        public Stage Current { get; private set; } = Stage.Hall;
        public bool CarReady => Current == Stage.ElevatorReady;

        // 소리 크기, 07이 나오는 때, 07의 추격 값은 IntroDirector에 연결된 EventTuning 에셋에서 읽는다.
        private EventTuning T => director != null ? director.Tuning : EventTuning.Fallback;

        private void Awake()
        {
            if (monster != null) monster.Tuning = T.monster;
        }

        private void Start()
        {
            if (monster != null)
            {
                monster.Caught += OnCaught;
                monster.ModeChanged += OnMonsterMode;
                monster.AllowPoint = Allowed;
                monster.gameObject.SetActive(false);
            }
            if (blastGate != null) blastGate.Unlock(true);
            SetAll(securityOpen, false);
            SetAll(securityLocked, true);
            SetAll(sirenLights, false);
            ShowFloor(0);
        }

        private void OnDestroy()
        {
            if (monster == null) return;
            monster.Caught -= OnCaught;
            monster.ModeChanged -= OnMonsterMode;
        }

        private void Update()
        {
            UpdateAmbient();
            if (monster == null || _catching || Current is Stage.Hall or Stage.Ended) return;
            if (Current is Stage.Ward or Stage.Clinic) KeepMonsterInWard();
        }

        private void UpdateAmbient()
        {
            if (view == null || ambientRects == null || director == null || director.CurrentStage != IntroDirector.Stage.Hall) return;
            if (Current == Stage.Ended) return;
            Vector2 player = playerBody.position;
            for (int i = 0; i < ambientRects.Length && i < ambientLevels.Length; i++)
            {
                if (!ambientRects[i].Contains(player)) continue;
                view.AmbientBrightness = Mathf.MoveTowards(view.AmbientBrightness, ambientLevels[i], Time.deltaTime * 0.25f);
                return;
            }
        }

        // 진료동 호출 전까지 07은 병동 몫이다.
        private void KeepMonsterInWard()
        {
            Vector2 player = playerBody.position;
            bool inWard = Inside(wardArea, player);
            _inWardFor = inWard ? _inWardFor + Time.deltaTime : 0f;
            bool awake = monster.gameObject.activeSelf;
            WardWake wake = T.wardWake;
            if (!awake && _inWardFor > wake.rewakeAfter)
            {
                monster.Activate(FarPoint(wardArea, player, wake.rewakeDistance), wake.rewakeGrace);
                return;
            }
            if (!awake || Current != Stage.Clinic || !Inside(clinicArea, player)) return;
            if (monster.Current is StalkerAI.Mode.Chase or StalkerAI.Mode.Investigate || monster.SeesPlayer) return;
            if (monster.DistanceToPlayer < 6f || Visible(monster.transform.position)) return;
            Park();
        }

        #region 병동·진료동

        public void EnterWard()
        {
            if (Current != Stage.Hall) return;
            Current = Stage.Ward;
            if (monster == null) return;
            WardWake wake = T.wardWake;
            monster.Activate(wardWake != null ? (Vector2)wardWake.position : FarPoint(wardArea, playerBody.position, 8f), wake.grace);
            // 멀리서 문이 한 번 부딪히는 소리. 이 층에 무언가 있다는 것만 알린다.
            if (wardWake != null) wake.doorBang.PlayAt(ProcAudio.DoorBang, wardWake.position);
        }

        public void EnterClinic()
        {
            if (Current is Stage.Hall or Stage.Ward) Current = Stage.Clinic;
        }

        // 진료동 쪽에서 빗장을 풀면 메인 홀과 바로 이어진다.
        public void OpenShortcut()
        {
            if (shortcutGate == null || !shortcutGate.Locked) return;
            shortcutGate.Unlock(true);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, shortcutGate.transform.position, 0.9f, 0.8f);
            NoiseBus.Emit(shortcutGate.transform.position, 5f);
        }

        // 진료동 관리실 장치: 엘리베이터를 부른다.
        public void CallElevator()
        {
            if (Current >= Stage.ElevatorCalled) return;
            Current = Stage.ElevatorCalled;
            if (elevatorHallGate != null) elevatorHallGate.Unlock(false);
            SetAll(securityLocked, false);
            SetAll(securityOpen, true);
            if (elevatorHallGate != null) T.elevator.accepted.PlayAt(ProcAudio.Accept, elevatorHallGate.transform.position);
            StartCoroutine(ElevatorRises());
            StartCoroutine(PrepBurst());
        }

        private IEnumerator ElevatorRises()
        {
            if (shaft != null)
            {
                shaft.clip = ProcAudio.Rumble;
                shaft.loop = true;
                shaft.Play();
            }
            ElevatorCall call = T.elevator;
            int floors = indicator != null ? indicator.Length : 0;
            for (int i = 0; i < floors; i++)
            {
                ShowFloor(i);
                if (i < floors - 1) yield return new WaitForSeconds(call.travelSeconds / Mathf.Max(1, floors - 1));
            }
            if (floors == 0) yield return new WaitForSeconds(call.travelSeconds);
            if (shaft != null) shaft.Stop();
            if (carGateUp != null)
            {
                call.arriveBeep.PlayAt(ProcAudio.Beep, carGateUp.transform.position);
                call.arriveRumble.PlayAt(ProcAudio.Rumble, carGateUp.transform.position);
            }
            yield return new WaitForSeconds(0.6f);
            if (carGateUp != null) carGateUp.Unlock(true);
            Current = Stage.ElevatorReady;
        }

        // 관리실 바로 옆 준비실 문이 안에서 부서지듯 열리고 07이 나온다.
        private IEnumerator PrepBurst()
        {
            PrepBurst burst = T.prepBurst;
            yield return new WaitForSeconds(burst.delay);
            if (monster == null || prepBurst == null) yield break;
            burst.slam.PlayAt(ProcAudio.Slam, prepBurst.position);
            burst.roar.PlayAt(ProcAudio.Roar, prepBurst.position);
            if (prepGate != null) prepGate.Unlock(true);
            monster.Activate(prepBurst.position, burst.grace);
            if (burst.headToPlayer) monster.Investigate(playerBody.position);
        }

        #endregion

        #region 엘리베이터

        public void RideDown()
        {
            if (!CarReady || _catching) return;
            if (!carUp.Contains(playerBody.position))
            {
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Buzz, playerBody.position, 0.4f);
                return;
            }
            StartCoroutine(Descend());
        }

        private IEnumerator Descend()
        {
            Current = Stage.Basement;
            Lock(true);
            if (carGateUp != null) carGateUp.Lock("");
            if (AudioHub.Instance != null)
            {
                AudioHub.Instance.Play2D(ProcAudio.Slam, 0.5f, 1.3f);
                AudioHub.Instance.Play2D(ProcAudio.Rumble, 0.8f, 0.8f);
                AudioHub.Instance.SetChase(0f);
            }
            yield return new WaitForSeconds(0.5f);
            if (monster != null)
            {
                monster.Sleep();
                monster.gameObject.SetActive(false);
            }
            yield return hud.FadeTo(1f, 1.4f);
            Teleport(playerBody.position + carOffset, playerBody.rotation);
            if (view != null) view.AmbientBrightness = basementAmbient;
            if (director != null && basementCheckpoint != null) director.SetCheckpoint(basementCheckpoint);
            yield return new WaitForSeconds(1.6f);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Beep, 0.6f, 1.1f);
            yield return hud.FadeTo(0f, 1.2f);
            if (carGateDown != null) carGateDown.Unlock(true);
            Lock(false);
        }

        #endregion

        #region 지하

        // 어두운 수용실 C 앞: 07이 문을 부수고 나온다. 내부 조종실에서 사이렌이 울리고 회수 통로가 열린다.
        public void Breach()
        {
            if (Current != Stage.Basement) return;
            Current = Stage.Breach;
            Breach breach = T.breach;
            if (darkGate != null)
            {
                breach.slam.PlayAt(ProcAudio.Slam, darkGate.transform.position);
                breach.roar.PlayAt(ProcAudio.Roar, darkGate.transform.position);
                darkGate.Unlock(true);
            }
            if (monster != null && darkBurst != null)
            {
                // 문이 열리는 소리를 듣고 돌아설 틈은 준다.
                monster.Activate(darkBurst.position, breach.grace);
                if (breach.headToPlayer) monster.Investigate(playerBody.position);
            }
            StartCoroutine(SirenLater(breach.sirenAfter));
        }

        private IEnumerator SirenLater(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (Current != Stage.Breach) yield break;
            Breach breach = T.breach;
            if (siren != null)
            {
                siren.clip = ProcAudio.Alarm;
                siren.loop = true;
                siren.volume = breach.sirenVolume;
                siren.Play();
            }
            SetAll(sirenLights, true);
            if (recoveryGate != null)
            {
                recoveryGate.Unlock(true);
                breach.gateClunk.PlayAt(ProcAudio.Clunk, recoveryGate.transform.position);
            }
        }

        // 내부 조종실 회수 장치
        public void Recover()
        {
            if (Current != Stage.Breach) return;
            StartCoroutine(Recovery());
        }

        private IEnumerator Recovery()
        {
            Current = Stage.Recovered;
            Recovery recovery = T.recovery;
            bool monsterInside = monster != null && monster.gameObject.activeSelf && controlRoom.Contains(monster.transform.position);
            if (blastGate != null)
            {
                blastGate.Lock("");
                recovery.blastSlam.PlayAt(ProcAudio.ShutterSlam, blastGate.transform.position);
            }
            if (siren != null) siren.Stop();
            SetAll(sirenLights, false);
            if (AudioHub.Instance != null) AudioHub.Instance.SetChase(0f);
            recovery.powerDown.Play(ProcAudio.PowerDown);
            if (recoveryScreen != null) recoveryScreen.Show(1);
            if (monster != null && monster.gameObject.activeSelf)
            {
                // 조종실 안까지 따라 들어왔으면 잠깐 불이 나간 사이에 치운다.
                bool seen = monsterInside || Visible(monster.transform.position);
                if (seen) yield return hud.FadeTo(0.92f, 0.12f);
                monster.Sleep();
                monster.gameObject.SetActive(false);
                if (seen)
                {
                    yield return new WaitForSeconds(0.5f);
                    yield return hud.FadeTo(0f, 0.7f);
                }
            }
            if (director != null && recoveryCheckpoint != null) director.SetCheckpoint(recoveryCheckpoint);
            yield return new WaitForSeconds(recovery.exitAfter);
            if (controlExitGate != null)
            {
                controlExitGate.Unlock(false);
                recovery.exitClunk.PlayAt(ProcAudio.Clunk, controlExitGate.transform.position);
            }
            if (finalWestGate != null) finalWestGate.Unlock(false);
        }

        #endregion

        #region 최종 설비실

        public void PullBreaker(int number)
        {
            if (breakerLights != null && number >= 0 && number < breakerLights.Length && breakerLights[number] != null)
                breakerLights[number].SetActive(false);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.PowerDown, 0.35f, 1.3f);
            if (number != 3) return;
            _breaker3 = true;
            StoryFlags.Raise(BreakerFlag);
            if (finalScreen != null) finalScreen.Show(1);
        }

        // 최종 장치를 켠다: 제어 신호가 다시 나간다 (일반 엔딩).
        public void FinalDevice()
        {
            if (Current == Stage.Ended) return;
            StartCoroutine(Ending(false));
        }

        // 3번 차단기를 내린 뒤 비상 정지 레버: 예비 전원까지 끊겨 다시 켤 수 없다 (숨겨진 엔딩).
        public void EmergencyStop()
        {
            if (Current == Stage.Ended || !_breaker3) return;
            StartCoroutine(Ending(true));
        }

        private IEnumerator Ending(bool hidden)
        {
            Current = Stage.Ended;
            Lock(true);
            StoryFlags.Raise(hidden ? HiddenEndingFlag : NormalEndingFlag);
            if (finalScreen != null) finalScreen.Show(hidden ? 3 : 2);
            if (AudioHub.Instance != null)
            {
                if (hidden) AudioHub.Instance.Play2D(ProcAudio.PowerDown, 0.9f, 0.7f);
                else
                {
                    AudioHub.Instance.Play2D(ProcAudio.PowerUp, 0.8f, 0.9f);
                    AudioHub.Instance.Play2D(ProcAudio.Swell, 0.6f);
                }
            }
            if (hidden && view != null) StartCoroutine(Dim(view.AmbientBrightness, 0.05f, 2.5f));
            yield return new WaitForSeconds(hidden ? 3.2f : 2.4f);
            hud.Suppressed = true;
            yield return hud.FadeTo(1f, hidden ? 3.5f : 2f);
            if (hidden) onHiddenEnding.Invoke();
            else onNormalEnding.Invoke();

            // 다른 연출이 붙어 있지 않으면 검은 화면에서 다시 시작할 수 있게만 해 둔다. 제목이나 결과 문구는 띄우지 않는다.
            yield return new WaitForSeconds(1.5f);
            hud.HoldCaption(string.Empty, "R  처음부터");
            yield return new WaitUntil(() => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame);
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.path);
#endif
        }

        private IEnumerator Dim(float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                view.AmbientBrightness = Mathf.Lerp(from, to, t);
                yield return null;
            }
            view.AmbientBrightness = to;
        }

        #endregion

        #region 잡혔을 때

        private void OnCaught()
        {
            if (_catching || Current == Stage.Ended) return;
            StartCoroutine(CaughtRoutine());
        }

        // 마지막 체크포인트에서 다시 시작한다. 이미 연 문과 장치 상태는 그대로 둔다.
        private IEnumerator CaughtRoutine()
        {
            _catching = true;
            Lock(true);
            Caught caught = T.caught;
            caught.roar.Play(ProcAudio.Roar);
            if (AudioHub.Instance != null) AudioHub.Instance.SetChase(0f);
            StartCoroutine(hud.Flash(new Color32(120, 0, 0, 255), 0.8f, 0.5f));
            yield return hud.FadeTo(1f, 0.7f);
            if (hiding != null && hiding.IsHidden) hiding.TryHandleInteraction();
            Transform checkpoint = director != null ? director.Checkpoint : null;
            if (checkpoint != null) Teleport(checkpoint.position, checkpoint.eulerAngles.z);

            monster.Sleep();
            monster.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.9f);
            Vector2 player = playerBody.position;
            switch (Current)
            {
                case Stage.Ward:
                case Stage.Clinic:
                    if (Inside(wardArea, player) || Current == Stage.Ward)
                        monster.Activate(FarPoint(wardArea, player, caught.respawnDistance), caught.respawnGrace);
                    break;
                case Stage.ElevatorCalled:
                case Stage.ElevatorReady:
                    monster.Activate(FarPoint(clinicArea, player, caught.respawnDistance), caught.respawnGrace);
                    break;
                case Stage.Breach:
                    monster.Activate(darkBurst != null ? (Vector2)darkBurst.position : FarPoint(basementArea, player, caught.respawnDistance),
                        caught.respawnGrace);
                    break;
            }
            yield return hud.FadeTo(0f, 1.2f);
            Lock(false);
            _catching = false;
        }

        #endregion

        #region 도구

        private void OnMonsterMode(StalkerAI.Mode mode)
        {
            if (AudioHub.Instance == null) return;
            ChaseMusic music = T.chaseMusic;
            AudioHub.Instance.SetChase(mode == StalkerAI.Mode.Chase ? music.chase : mode == StalkerAI.Mode.Search ? music.search : 0f);
        }

        private bool Allowed(Vector2 point)
        {
            Rect[] area = Current switch
            {
                Stage.Ward or Stage.Clinic => wardArea,
                Stage.ElevatorCalled or Stage.ElevatorReady => clinicArea,
                Stage.Basement or Stage.Breach => basementArea,
                _ => null
            };
            return area == null || Inside(area, point);
        }

        private static bool Inside(Rect[] area, Vector2 point)
        {
            if (area == null) return false;
            foreach (Rect rect in area)
                if (rect.Contains(point)) return true;
            return false;
        }

        // 구역 안 배회 지점 가운데 플레이어에게서 minDistance 이상 떨어진 곳 하나.
        private Vector2 FarPoint(Rect[] area, Vector2 from, float minDistance)
        {
            var candidates = new List<Vector2>();
            if (waypointRoot != null)
                foreach (Transform point in waypointRoot)
                    if (Inside(area, point.position) && Vector2.Distance(point.position, from) >= minDistance) candidates.Add(point.position);
            if (candidates.Count > 0) return candidates[Random.Range(0, candidates.Count)];
            return area != null && area.Length > 0 ? area[0].center : from;
        }

        private bool Visible(Vector2 point)
        {
            Vector2 player = playerBody.position;
            if (Vector2.Distance(point, player) > 10f) return false;
            return !Physics2D.Linecast(player, point, wallMask);
        }

        private void Park()
        {
            monster.Sleep();
            monster.gameObject.SetActive(false);
            if (AudioHub.Instance != null) AudioHub.Instance.SetChase(0f);
        }

        private void Teleport(Vector2 position, float angle)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.position = position;
            playerBody.rotation = angle;
            playerBody.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            Physics2D.SyncTransforms();
        }

        private void Lock(bool locked)
        {
            if (playerMove != null) playerMove.CanMove = !locked;
            if (interactor != null) interactor.Locked = locked;
        }

        private void ShowFloor(int index)
        {
            if (indicator == null) return;
            for (int i = 0; i < indicator.Length; i++)
                if (indicator[i] != null) indicator[i].SetActive(i == index);
        }

        private static void SetAll(GameObject[] targets, bool active)
        {
            if (targets == null) return;
            foreach (GameObject target in targets)
                if (target != null) target.SetActive(active);
        }

        #endregion
    }
}
