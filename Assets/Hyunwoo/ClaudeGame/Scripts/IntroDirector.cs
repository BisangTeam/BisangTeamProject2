using System.Collections;
using System.Collections.Generic;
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
        [Tooltip("472번 문 너머 메인 홀 안쪽. 문을 처음 봤을 때 여기서 발소리가 난다")]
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

        private readonly Dictionary<System.Type, institution> _socketByOrgan = new();
        private AbstractViscera _ear;
        private float? _baseVolume;
        private Transform _checkpoint;
        private bool _pausedForReading;
        private bool _ending;

        public Stage CurrentStage { get; private set; }
        // 마지막 체크포인트. 메인 홀 이후 진행(HospitalFlow)이 잡혔을 때 여기로 되돌린다.
        public Transform Checkpoint => _checkpoint;

        protected override void Awake()
        {
            base.Awake();
            RecordLog.Clear();
            StoryFlags.Clear();
            PowerOn = false;
            foreach (institution socket in sockets)
                if (socket != null && socket.Organ != null) _socketByOrgan[socket.Organ.GetType()] = socket;
            _ear = Organ<EarModule>();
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
            StartCoroutine(Prologue());
        }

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

            UpdateHearing();
        }

        // 귀에 피가 없으면 아주 작고 먹먹하게만 들리고, 피가 찰수록 크고 또렷해진다. 끊기지 않고 이어서 바뀐다.
        private void UpdateHearing()
        {
            if (_ear == null) return;
            float clarity = Mathf.Sqrt(Mathf.Clamp01(_ear.BloodGaugeRatio / clearAt));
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
            SetBlood<EyeModule>(startEye);
            SetBlood<LegModule>(startLeg);
            SetBlood<HandModule>(startHand);
            SetBlood<EarModule>(startEar);
            SetBlood<BrainModule>(startBrain);

            // 셔터가 잠기는 소리 뒤에 검은 화면이 서서히 밝아진다.
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.ShutterSlam, 0.55f, 0.9f);
            yield return new WaitForSeconds(1.2f);
            yield return hud.FadeTo(0f, 3f);
            hud.Suppressed = false;
            LockPlayer(false);

            CurrentStage = Stage.Waking;
            // 이 씬에서 띄우는 안내는 이것과 무거운 문 실패, 후문, 구역 이름뿐이다.
            hud.Toast(startMessage, 6f);

            AbstractViscera eye = Organ<EyeModule>();
            yield return new WaitUntil(() => eye == null || eye.BloodGauge >= 30f || Connected<EyeModule>() && eye.BloodGauge >= 12f);
            CurrentStage = Stage.LoadingBay;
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
            yield return new WaitForSeconds(2.6f);
            // 철문 소리에 안쪽 어딘가에서 무언가 대답한다.
            if (AudioHub.Instance != null && ventPoint != null)
                AudioHub.Instance.PlayAt(ProcAudio.Knock, ventPoint.position, 0.55f, 0.8f, 26f);
        }

        // 관리실로 내려가는 통로 입구. 기계음은 관리실 장비에서 나고, 따로 글로 알려 주지 않는다.
        public void OnHearMachines()
        {
        }

        // 출입 전실, 잠긴 472번 문 앞
        public void OnHallDoorSeen()
        {
            if (CurrentStage >= Stage.HallDoorFound) return;
            CurrentStage = Stage.HallDoorFound;
            StoryFlags.Raise(HallDoorSeenFlag);
            StartCoroutine(BehindTheDoor());
        }

        private IEnumerator BehindTheDoor()
        {
            yield return new WaitForSeconds(3.5f);
            if (AudioHub.Instance != null && hallBeyond != null)
                AudioHub.Instance.PlayAt(ProcAudio.MonsterStep, hallBeyond.position, 0.35f, 0.9f, 14f);
        }

        // 관리실 출입 통제반에 메인 홀 출입문 번호를 넣었을 때 (NumberPadSpot.onSolved)
        public void OnRemoteUnlock()
        {
            if (CurrentStage >= Stage.Unlocked) return;
            StartCoroutine(UnlockEvent());
        }

        // 숫자판 바로 옆이 CAM 04 모니터다. 고개만 조금 돌리면 화면이 보인다. 시점은 붙잡지 않는다.
        private IEnumerator UnlockEvent()
        {
            CurrentStage = Stage.Unlocked;
            AudioHub audio = AudioHub.Instance;
            Vector2 panel = accessPad != null ? (Vector2)accessPad.transform.position : playerBody.position;

            // 1. 장치가 짧게 돈다.
            if (audio != null) audio.PlayAt(ProcAudio.Pump, panel, 0.45f, 1.5f, 8f);
            if (monitorGlow != null) monitorGlow.SetActive(true);
            yield return new WaitForSeconds(0.5f);

            // 3. 문 쪽에서 잠금이 풀린다. 표시등이 바뀐다.
            if (hallGate != null) hallGate.Unlock(false);
            if (lampLocked != null) lampLocked.SetActive(false);
            if (lampOpen != null) lampOpen.SetActive(true);
            ShowFeed(1);
            if (audio != null && hallDoorPoint != null)
            {
                audio.PlayAt(ProcAudio.Clunk, hallDoorPoint.position, 1f, 0.8f, 24f);
                audio.PlayAt(ProcAudio.Accept, hallDoorPoint.position, 1f, 1f, 24f);
            }
            if (audio != null) audio.PlayAt(ProcAudio.MonitorBeep, panel, 0.35f, 1.3f, 6f);
            yield return new WaitForSeconds(1.0f);

            // 4. 해제음과 불빛에 무언가 반응한다. 환기구 속을 기어 오는 소리, 그리고 카메라가 뜯겨 나간다.
            if (audio != null && ventPoint != null) audio.PlayAt(ProcAudio.VentCrawl, ventPoint.position, 0.9f, 1.2f, 24f);
            yield return new WaitForSeconds(0.45f);
            Vector2 cam = cameraPoint != null ? (Vector2)cameraPoint.position : panel;
            if (audio != null)
            {
                audio.PlayAt(ProcAudio.Slam, cam, 1f, 0.8f, 26f);
                audio.PlayAt(ProcAudio.Roar, cam, 0.85f, 1.05f, 26f);
            }
            for (int i = 0; i < 4; i++)
            {
                ShowFeed(2 + i % 2);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.09f));
            }
            if (audio != null)
            {
                audio.PlayAt(ProcAudio.LightPop, cam, 0.9f, 0.9f, 22f);
                audio.PlayAt(ProcAudio.Buzz, panel, 0.45f, 0.7f, 6f);
            }
            SetActive(cameraIntact, false);
            SetActive(cameraBroken, true);
            for (float t = 0f; t < 0.6f; t += 0.06f)
            {
                ShowFeed(Random.value < 0.5f ? 4 : 5);
                yield return new WaitForSeconds(0.06f);
            }
            ShowFeed(6);
            // 5. 잠금은 풀린 채다. 화면이 끊긴 것만으로 알게 한다.
        }

        // 출입 전실, 뜯긴 카메라 아래. 쓰러진 비품함과 깨진 등으로 보여 주고 글은 띄우지 않는다.
        public void OnBrokenCamera()
        {
        }

        // 472번 문을 지나 메인 홀로
        public void OnEnterHall()
        {
            if (_ending || CurrentStage < Stage.Unlocked) return;
            _ending = true;
            StartCoroutine(EnterHall());
        }

        private IEnumerator EnterHall()
        {
            CurrentStage = Stage.Hall;
            SetActive(hallLights, true);
            StartCoroutine(AmbientTo(hallAmbient, 2.5f));
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Swell, 0.45f);
            // 도입부는 여기서 끝난다. 제목 화면 없이 그대로 이어서 논다.
            yield return new WaitForSeconds(2.8f);
            if (hallGate != null && hallGate.Door != null)
            {
                hallGate.Door.SetOpen(false);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Slam, hallGate.transform.position, 0.6f, 1.1f);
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

        private void LockPlayer(bool locked)
        {
            playerMove.CanMove = !locked;
            interactor.Locked = locked;
            if (heartControl != null) heartControl.enabled = !locked;
        }

        private institution Socket<T>() where T : AbstractViscera =>
            _socketByOrgan.TryGetValue(typeof(T), out institution socket) ? socket : null;

        private AbstractViscera Organ<T>() where T : AbstractViscera
        {
            institution socket = Socket<T>();
            return socket != null ? socket.Organ : null;
        }

        private bool Connected<T>() where T : AbstractViscera
        {
            AbstractViscera organ = Organ<T>();
            return organ != null && organ.ConnectedToHeart;
        }

        private void SetBlood<T>(float value) where T : AbstractViscera
        {
            AbstractViscera organ = Organ<T>();
            if (organ != null) organ.BloodGauge = value;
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
