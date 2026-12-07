using System.Collections;
using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // RealHyunzun_Main 도입부: 후문 물품 반입실에서 눈을 떠 메인 홀에 들어서기까지.
    // 괴물은 한 번도 화면에 나오지 않는다. 소리와 흔적, 그리고 관리실 CCTV가 끊기는 것으로만 있다는 걸 안다.
    // 맵과 오브젝트 배치는 Editor/Intro/IntroBuilder가 만든다 (메뉴 Tools/Claude Game/Rebuild Intro (Main)).
    public sealed class IntroDirector : StoryDirectorBase
    {
        public enum Stage
        {
            Waking,
            LoadingBay,
            Storage,
            HeavyDoor,
            StaffZone,
            HallDoorFound,
            Unlocked,
            Hall
        }

        public const string HallDoorSeenFlag = "hall_door_seen";

        [Header("이벤트 조절")]
        [Tooltip("큰 소리, 07이 나오는 때, 07의 추격 값을 모아 둔 에셋. HospitalFlow도 이것을 읽는다. 비어 있으면 코드 기본값으로 움직인다.\n메뉴 Tools/Claude Game/이벤트 조절 (Main)으로도 연다.")]
        [SerializeField] private EventTuning tuning;

        [Header("플레이어")]
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private PlayerMove playerMove;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Heart heartControl;
        [SerializeField] private institution[] sockets;
        [SerializeField] private MiniMapFog minimapFog;
        [SerializeField] private RaycastDocumentReader reader;
        [SerializeField] private HudOverlay hud;
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField] private Transform startPoint;

        [Header("처음 혈액 (눈은 0에서 시작한다)")]
        [SerializeField] private float startEye;
        [SerializeField] private float startLeg = 15f;
        [SerializeField] private float startHand = 5f;
        [SerializeField] private float startEar = 25f;
        [SerializeField] private float startBrain;

        [Header("시작 문서")]
        [Tooltip("게임을 켜면 검은 화면 가운데에 먼저 뜨는 임무 문서. 클릭해서 다 넘기면 깨어난다. 비우면 바로 깨어난다.")]
        [SerializeField] private Seonho._09.SO.Scripts.DocumentWritingDataSO openingRecord;
        [Tooltip("시작·엔딩 문서를 읽는 동안 깔리는 바람 소리 크기 (0이면 없음)")]
        [SerializeField, Range(0f, 0.5f)] private float briefingWind = 0.14f;

        [Header("안내")]
        [Tooltip("처음 눈을 떴을 때 한 번 띄우는 말")]
        [SerializeField] private string startMessage = "기관을 눌러 혈액을 공급할 수 있다.";

        [Header("귀")]
        [Tooltip("귀에 피가 하나도 없을 때 전체 소리 크기 (아주 먹먹하게는 들린다)")]
        [SerializeField, Range(0f, 1f)] private float deafVolume = 0.3f;
        [Tooltip("귀 피가 이 비율까지 차면 완전히 또렷하다")]
        [SerializeField, Range(0.1f, 1f)] private float clearAt = 0.7f;

        [Header("문")]
        [SerializeField] private HeavyDoor heavyDoor;
        [SerializeField] private StoryGate hallGate;
        [Tooltip("관리실 출입 통제반 (메인 홀 출입문 번호를 넣는 숫자판)")]
        [SerializeField] private NumberPadSpot accessPad;

        [Header("관리실 CCTV")]
        [Tooltip("CAM 04 모니터 화면 상자")]
        [SerializeField] private RaycastBox2D hallMonitor;
        [Tooltip("0 잠김, 1 해제, 2·3 충격, 4·5 지직, 6 신호 없음")]
        [SerializeField] private Texture2D[] hallFeed;
        [SerializeField] private GameObject monitorGlow;

        [Header("메인 홀 출입구")]
        [SerializeField] private Transform hallDoorPoint;
        [Tooltip("014번 문 너머 메인 홀 안쪽. 문을 처음 봤을 때 여기서 발소리가 난다")]
        [SerializeField] private Transform hallBeyond;
        [SerializeField] private GameObject lampLocked;
        [SerializeField] private GameObject lampOpen;
        [SerializeField] private Transform cameraPoint;
        [SerializeField] private Transform ventPoint;
        [SerializeField] private GameObject[] cameraIntact;
        [SerializeField] private GameObject[] cameraBroken;

        [Header("밝기")]
        [SerializeField, Range(0f, 1f)] private float backAmbient = 0.4f;
        [SerializeField, Range(0f, 1f)] private float hallAmbient = 0.62f;
        [SerializeField] private GameObject[] hallLights;

        internal institution EyeSocket { get; private set; }
        internal institution LegSocket { get; private set; }
        internal institution HandSocket { get; private set; }
        internal institution EarSocket { get; private set; }
        internal institution BrainSocket { get; private set; }
        private float? _baseVolume;
        private Transform _checkpoint;
        private bool _pausedForReading;
        private JanggiGuage[] _organGauges;
        private float _organContrast = -1f;

        public Stage CurrentStage { get; private set; }
        public EventTuning Tuning => tuning != null ? tuning : EventTuning.Fallback;
        // 마지막 체크포인트. 메인 홀 이후 진행(HospitalFlow)이 잡혔을 때 여기로 되돌린다.
        public Transform Checkpoint => _checkpoint;

        protected override void Awake()
        {
            base.Awake();
            RecordLog.Clear();
            StoryFlags.Clear();
            PowerOn = false;
            foreach (institution socket in sockets)
            {
                if (socket == null) continue;
                switch (socket.Organ)
                {
                    case EyeModule _: EyeSocket = socket; break;
                    case LegModule _: LegSocket = socket; break;
                    case HandModule _: HandSocket = socket; break;
                    case EarModule _: EarSocket = socket; break;
                    case BrainModule _: BrainSocket = socket; break;
                }
            }
        }

        private void OnDisable() => RestoreHearingVolume();

        private void Start()
        {
            _checkpoint = startPoint;
            if (minimapFog != null) minimapFog.ResetMap();
            if (view != null) view.AmbientBrightness = backAmbient;
            SetActive(cameraBroken, false);
            SetActive(cameraIntact, true);
            if (lampOpen != null) lampOpen.SetActive(false);
            if (lampLocked != null) lampLocked.SetActive(true);
            ShowFeed(0);
            if (heavyDoor != null)
            {
                heavyDoor.Failed += OnNearHeavyDoor;
                heavyDoor.Opening += OnHeavyDoorOpening;
            }
#if UNITY_EDITOR
            if (PreviewOnStart != HorrorMoment.None)
            {
                StartCoroutine(PlayHorrorPreview(PreviewOnStart));
                return;
            }
#endif
            StartCoroutine(Prologue());
        }

#if UNITY_EDITOR
        public enum HorrorMoment { None, Cctv, Grate, Elevator }
        public HorrorMoment PreviewOnStart { private get; set; }

        private IEnumerator PlayHorrorPreview(HorrorMoment moment)
        {
            // 기관의 Start가 기본 혈액량을 넣고, HUD와 07이 초기화된 다음 재생한다.
            yield return null;
            foreach (var socket in new[] { EyeSocket, EarSocket })
            {
                socket.Organ.BloodGauge = socket.Organ.Capacity;
                socket.Organ.SetDrainPerSecond(0f);
            }
            hud.Suppressed = false;
            hud.SetFade(0f);
            LockPlayer(false);

            if (moment == HorrorMoment.Cctv)
            {
                Transform monitor = hallMonitor.transform;
                PlaceForPreview(monitor.position + monitor.up * 1.1f, monitor.position);
                accessPad.OnSolved();
                yield break;
            }

            CurrentStage = Stage.Hall;
            GetComponent<UndergroundFlow>().PreviewEncounter(moment, interactor);
        }

        internal void PlaceForPreview(Vector2 at, Vector2 lookAt)
        {
            float angle = Vector2.SignedAngle(Vector2.up, lookAt - at);
            playerBody.position = at;
            playerBody.rotation = angle;
            playerBody.transform.SetPositionAndRotation(new Vector3(at.x, at.y, playerBody.transform.position.z),
                Quaternion.Euler(0f, 0f, angle));
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
            Physics2D.SyncTransforms();
        }
#endif

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (heavyDoor != null)
            {
                heavyDoor.Failed -= OnNearHeavyDoor;
                heavyDoor.Opening -= OnHeavyDoorOpening;
            }
            if (_pausedForReading) Time.timeScale = 1f;
        }

        public override void SetCheckpoint(Transform point)
        {
            if (point != null) _checkpoint = point;
        }

        #region 매 프레임

        private void Update()
        {
            // 기록을 펼친 동안은 몸도 멈춘다.
            bool reading = RaycastPaperView.IsReading;
            if (reading != _pausedForReading)
            {
                _pausedForReading = reading;
                Time.timeScale = reading ? 0f : 1f;
            }

            // 시작·엔딩 문서를 읽는 동안은 귀에 피가 얼마나 있든 또렷하게 듣는다.
            if (OpsBriefing.Showing)
            {
                RestoreHearingVolume();
                if (AudioHub.Instance != null) AudioHub.Instance.Muffle = 0f;
            }
            else UpdateHearing();
            UpdateOrganContrast();
        }

        // 오른쪽 몸 화면에서 장기에 찬 피가 빈 부분과 얼마나 또렷이 갈릴지. EventTuning 값을 바꾸면 플레이 중에도 바로 바뀐다.
        private void UpdateOrganContrast()
        {
            float contrast = Tuning.organFillContrast;
            if (contrast == _organContrast) return;
            _organContrast = contrast;
            _organGauges ??= FindObjectsByType<JanggiGuage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (JanggiGuage gauge in _organGauges)
                if (gauge != null) gauge.FillContrast = contrast;
        }

        // 귀에 피가 없으면 아주 작고 먹먹하게만 들리고, 피가 찰수록 크고 또렷해진다. 끊기지 않고 이어서 바뀐다.
        private void UpdateHearing()
        {
            if (EarSocket == null) return;
            float clarity = Mathf.Sqrt(Mathf.Clamp01(EarSocket.Organ.BloodGaugeRatio / clearAt));
            _baseVolume ??= AudioListener.volume;
            AudioListener.volume = _baseVolume.Value * Mathf.Lerp(deafVolume, 1f, clarity);
            if (AudioHub.Instance != null) AudioHub.Instance.Muffle = 1f - clarity;
        }

        private void RestoreHearingVolume()
        {
            if (!_baseVolume.HasValue) return;
            AudioListener.volume = _baseVolume.Value;
            _baseVolume = null;
        }

        #endregion

        #region 흐름

        private IEnumerator Prologue()
        {
            LockPlayer(true);
            // 첫 프레임에 시작 구역의 이름이 뜨지 않도록 HUD를 먼저 숨긴다.
            hud.Suppressed = true;
            hud.SetFade(1f);
            // 장기의 Start가 기본 혈액을 넣은 다음에 덮어쓴다.
            yield return null;
            SetBlood(EyeSocket, startEye);
            SetBlood(LegSocket, startLeg);
            SetBlood(HandSocket, startHand);
            SetBlood(EarSocket, startEar);
            SetBlood(BrainSocket, startBrain);

            // 검은 화면 가운데에 임무 문서(OPS-08-001)가 먼저 뜬다. 클릭해서 다 넘기면 종이가 내려가고 깨어난다.
            if (openingRecord != null)
                yield return OpsBriefing.Play(openingRecord, OpsBriefing.Finish.Continue, briefingWind);

            // 셔터가 잠기는 소리 뒤에 검은 화면이 서서히 밝아진다.
            Tuning.wakeShutter.Play(ProcAudio.ShutterSlam);
            yield return new WaitForSeconds(1.2f);
            yield return hud.FadeTo(0f, 3f);
            hud.Suppressed = false;
            LockPlayer(false);

            CurrentStage = Stage.Waking;
            // 이 씬에서 띄우는 안내는 이것과 무거운 문 실패, 후문, 구역 이름뿐이다.
            hud.Toast(startMessage, 6f);

            if (EyeSocket != null)
            {
                AbstractViscera eye = EyeSocket.Organ;
                yield return new WaitUntil(() => eye.BloodGauge >= 30f || eye.ConnectedToHeart && eye.BloodGauge >= 12f);
            }
            if (CurrentStage == Stage.Waking) CurrentStage = Stage.LoadingBay;
        }

        // 전실 → 창고
        public void OnEnterStorage()
        {
            if (CurrentStage > Stage.Storage) return;
            CurrentStage = Stage.Storage;
        }

        public void OnNearHeavyDoor()
        {
            if (heavyDoor == null || heavyDoor.Opened || CurrentStage >= Stage.HeavyDoor) return;
            CurrentStage = Stage.HeavyDoor;
        }

        private void OnHeavyDoorOpening()
        {
            CurrentStage = Stage.StaffZone;
            StartCoroutine(AfterHeavyDoor());
        }

        private IEnumerator AfterHeavyDoor()
        {
            HeavyDoorAnswer answer = Tuning.heavyDoorAnswer;
            yield return new WaitForSeconds(answer.delay);
            // 철문 소리에 안쪽 어딘가에서 무언가 대답한다.
            if (ventPoint != null) answer.knock.PlayAt(ProcAudio.Knock, ventPoint.position);
        }

        // 관리실로 내려가는 통로 입구. 기계음은 관리실 장비에서 나고, 따로 글로 알려 주지 않는다.
        public void OnHearMachines()
        {
        }

        // 직원 전용 복도 동쪽 끝, 잠긴 014번 중앙 홀 연결 출입문 앞
        public void OnHallDoorSeen()
        {
            if (CurrentStage >= Stage.HallDoorFound) return;
            CurrentStage = Stage.HallDoorFound;
            StoryFlags.Raise(HallDoorSeenFlag);
            StartCoroutine(BehindTheDoor());
        }

        private IEnumerator BehindTheDoor()
        {
            HallDoorStep step = Tuning.hallDoorStep;
            yield return new WaitForSeconds(step.delay);
            if (hallBeyond != null) step.step.PlayAt(ProcAudio.MonsterStep, hallBeyond.position);
        }

        // 관리실 출입 통제반에 중앙 홀 연결 출입문 식별번호(014)를 넣었을 때 (NumberPadSpot.onSolved). 연출은 바로 시작한다.
        public void OnRemoteUnlock()
        {
            if (CurrentStage >= Stage.Unlocked) return;
            StartCoroutine(UnlockEvent());
        }

        // 숫자판 바로 옆이 CAM 04 모니터다. 고개만 조금 돌리면 화면이 보인다. 시점은 붙잡지 않는다.
        private IEnumerator UnlockEvent()
        {
            CurrentStage = Stage.Unlocked;
            CameraRip rip = Tuning.cameraRip;
            Vector2 panel = accessPad != null ? (Vector2)accessPad.transform.position : playerBody.position;

            // 1. 장치가 짧게 돈다.
            rip.pump.PlayAt(ProcAudio.Pump, panel);
            if (monitorGlow != null) monitorGlow.SetActive(true);
            yield return new WaitForSeconds(rip.unlockAfter);

            // 3. 문 쪽에서 잠금이 풀린다. 표시등이 바뀐다.
            if (hallGate != null) hallGate.Unlock(false);
            if (lampLocked != null) lampLocked.SetActive(false);
            if (lampOpen != null) lampOpen.SetActive(true);
            ShowFeed(1);
            if (hallDoorPoint != null)
            {
                rip.doorClunk.PlayAt(ProcAudio.Clunk, hallDoorPoint.position);
                rip.doorAccept.PlayAt(ProcAudio.Accept, hallDoorPoint.position);
            }
            rip.monitorBeep.PlayAt(ProcAudio.MonitorBeep, panel);
            yield return new WaitForSeconds(rip.crawlAfter);

            // 4. 해제음과 불빛에 무언가 반응한다. 환기구 속을 기어 오는 소리, 그리고 카메라가 뜯겨 나간다.
            // CctvDread가 붙어 있으면 쾅 앞을 비우고, 화면이 끊긴 뒤의 연출을 이어 간다 (없으면 예전 그대로).
            TryGetComponent(out CctvDread dread);
            if (ventPoint != null) rip.ventCrawl.PlayAt(ProcAudio.VentCrawl, ventPoint.position);
            if (dread != null) dread.Hush();
            yield return new WaitForSeconds(rip.ripAfter);
            Vector2 cam = cameraPoint != null ? (Vector2)cameraPoint.position : panel;
            rip.slam.PlayAt(ProcAudio.Slam, cam);
            rip.roar.PlayAt(ProcAudio.Roar, cam);
            if (dread != null) dread.Struck();
            for (int i = 0; i < 4; i++)
            {
                ShowFeed(2 + i % 2);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.09f));
            }
            rip.lightPop.PlayAt(ProcAudio.LightPop, cam);
            rip.monitorBuzz.PlayAt(ProcAudio.Buzz, panel);
            SetActive(cameraIntact, false);
            SetActive(cameraBroken, true);
            for (float t = 0f; t < 0.6f; t += 0.06f)
            {
                ShowFeed(Random.value < 0.5f ? 4 : 5);
                yield return new WaitForSeconds(0.06f);
            }
            ShowFeed(6);
            // 5. 잠금은 풀린 채다. 화면이 끊긴 것만으로 알게 한다.
            if (dread != null) yield return dread.Aftermath();
        }

        // 직원 전용 복도, 뜯긴 카메라 아래. 쓰러진 비품함과 깨진 등으로 보여 주고 글은 띄우지 않는다.
        public void OnBrokenCamera()
        {
        }

        // 014번 문을 지나 메인 홀로
        public void OnEnterHall()
        {
            if (CurrentStage != Stage.Unlocked) return;
            CurrentStage = Stage.Hall;
            StartCoroutine(EnterHall());
        }

        private IEnumerator EnterHall()
        {
            EnterHall enter = Tuning.enterHall;
            SetActive(hallLights, true);
            StartCoroutine(AmbientTo(hallAmbient, 2.5f));
            enter.swell.Play(ProcAudio.Swell);
            // 도입부는 여기서 끝난다. 제목 화면 없이 그대로 이어서 논다.
            yield return new WaitForSeconds(enter.doorCloseAfter);
            if (hallGate != null && hallGate.Door != null)
            {
                hallGate.Door.SetOpen(false);
                enter.doorSlam.PlayAt(ProcAudio.Slam, hallGate.transform.position);
            }
        }

        #endregion

        #region CCTV

        private void ShowFeed(int index)
        {
            if (hallMonitor == null || hallFeed == null || index < 0 || index >= hallFeed.Length || hallFeed[index] == null) return;
            BoxSkin.SetFront(hallMonitor, hallFeed[index]);
        }

        #endregion

        #region 도구

        // 지하 연출(UndergroundFlow)이 엘리베이터와 엔딩에서 쓴다.
        internal Heart HeartControl => heartControl;
        public HudOverlay Hud => hud;
        public float BriefingWind => briefingWind;
        public RaycastRenderer2D View => view;
        public IReadOnlyList<institution> Sockets => sockets;
        public void HoldPlayer(bool locked) => LockPlayer(locked);

        private void LockPlayer(bool locked)
        {
            playerMove.CanMove = !locked;
            interactor.Locked = locked;
            if (heartControl != null) heartControl.enabled = !locked;
        }

        private static void SetBlood(institution socket, float value)
        {
            if (socket != null) socket.Organ.BloodGauge = value;
        }

        private IEnumerator AmbientTo(float target, float seconds)
        {
            if (view == null) yield break;
            float start = view.AmbientBrightness;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                view.AmbientBrightness = Mathf.Lerp(start, target, t);
                yield return null;
            }
            view.AmbientBrightness = target;
        }

        private static void SetActive(GameObject[] targets, bool active)
        {
            if (targets == null) return;
            foreach (GameObject target in targets)
                if (target != null) target.SetActive(active);
        }

        #endregion
    }
}
