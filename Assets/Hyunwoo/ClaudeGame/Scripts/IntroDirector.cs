using System.Collections;
using System.Collections.Generic;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Hyunwoo.Save;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // RealHyunzun_Main 도입부: 후문 물품 반입실에서 눈을 떠 중앙 홀에 들어서기까지.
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
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private Transform startPoint;

        [Header("처음 혈액 (눈은 0에서 시작한다)")]
        [SerializeField] private float startEye;
        [SerializeField] private float startLeg = 15f;
        [SerializeField] private float startHand = 5f;
        [SerializeField] private float startEar = 25f;
        [SerializeField] private float startBrain;

        [Header("문")]
        [SerializeField] private HeavyDoor heavyDoor;
        [SerializeField] private StoryGate hallGate;
        [SerializeField] private UseSpot accessPanel;

        [Header("관리실 CCTV")]
        [Tooltip("CAM 04 모니터 화면 상자")]
        [SerializeField] private RaycastBox2D hallMonitor;
        [Tooltip("0 잠김, 1 해제, 2·3 충격, 4·5 지직, 6 신호 없음")]
        [SerializeField] private Texture2D[] hallFeed;
        [SerializeField] private GameObject monitorGlow;
        [Tooltip("모니터를 들여다볼 때 서는 자리")]
        [SerializeField] private Transform monitorStand;
        [SerializeField] private Transform monitorFocus;
        [SerializeField, Min(0.05f)] private float monitorWidth = 0.3f;

        [Header("중앙홀 출입구")]
        [SerializeField] private Transform hallDoorPoint;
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
        private float? _volumeBeforeEarMute;
        private Transform _checkpoint;
        private bool _pausedForReading;
        private bool _inEvent;
        private bool _ending;
        private int _lastPacks;
        private float _nextStatus;
        private bool _heavyHintShown;
        private bool _packHintShown;

        public Stage CurrentStage { get; private set; }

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

        private void OnEnable()
        {
            if (_ear == null) return;
            _ear.OnBloodGaugeChanged += UpdateEarMute;
            UpdateEarMute();
        }

        private void OnDisable()
        {
            if (_ear != null) _ear.OnBloodGaugeChanged -= UpdateEarMute;
            RestoreHearingVolume();
        }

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
                heavyDoor.Failed += OnHeavyDoorFailed;
                heavyDoor.Opening += OnHeavyDoorOpening;
            }
            _lastPacks = inventory != null ? inventory.Count("blood-pack") : 0;
            StartCoroutine(Prologue());
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (heavyDoor != null)
            {
                heavyDoor.Failed -= OnHeavyDoorFailed;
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
            UpdatePacks();
            if (Time.unscaledTime >= _nextStatus)
            {
                _nextStatus = Time.unscaledTime + 0.2f;
                UpdateStatus();
            }
        }

        private void UpdateEarMute()
        {
            if (_ear.BloodGauge > 0f)
            {
                RestoreHearingVolume();
                return;
            }

            _volumeBeforeEarMute ??= AudioListener.volume;
            AudioListener.volume = 0f;
        }

        private void RestoreHearingVolume()
        {
            if (!_volumeBeforeEarMute.HasValue) return;
            AudioListener.volume = _volumeBeforeEarMute.Value;
            _volumeBeforeEarMute = null;
        }

        // 귀에 피가 모자라면 세상 소리가 먹먹하다. 관리실 기계음 같은 작은 소리는 귀가 있어야 또렷하다.
        private void UpdateHearing()
        {
            if (AudioHub.Instance == null || _inEvent) return;
            float ratio = _ear != null ? _ear.BloodGaugeRatio : 1f;
            AudioHub.Instance.Muffle = (1f - Mathf.SmoothStep(0f, 1f, ratio / 0.35f)) * 0.6f;
        }

        private void UpdatePacks()
        {
            if (inventory == null) return;
            int packs = inventory.Count("blood-pack");
            if (packs > _lastPacks && !_packHintShown)
            {
                _packHintShown = true;
                hud.Hint("혈액팩: 오른쪽 아래 팩을 마우스로 끌어 장기 위에 놓으면 그 장기에 피가 찬다", 12f);
            }
            _lastPacks = packs;
        }

        // 방화문 앞에서는 손에 모인 피를 오른쪽 위에 보여 준다.
        private void UpdateStatus()
        {
            if (hud == null) return;
            if (CurrentStage != Stage.HeavyDoor || heavyDoor == null || heavyDoor.Opened || heavyDoor.Hand == null)
            {
                hud.SetStatus(string.Empty);
                return;
            }
            float blood = heavyDoor.Hand.BloodGauge;
            bool enough = blood >= heavyDoor.RequiredBlood;
            string color = enough ? "#9FD08A" : "#C0473C";
            hud.SetStatus($"손 혈액 <color={color}>{blood:0}</color> / {heavyDoor.RequiredBlood:0}");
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

            // 글자 없이 검은 화면에서 서서히 밝아지며 시작한다. 바깥에서 셔터 빗장이 걸리는 소리만 난다.
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.ShutterSlam, 0.55f, 0.9f);
            yield return new WaitForSeconds(1.2f);
            yield return hud.FadeTo(0f, 3f);
            hud.Suppressed = false;
            LockPlayer(false);

            CurrentStage = Stage.Waking;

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

        // 창고 끝 방화문 앞. 오른쪽 위에 손 혈액이 뜨기 시작한다.
        public void OnNearHeavyDoor()
        {
            if (heavyDoor == null || heavyDoor.Opened || CurrentStage >= Stage.HeavyDoor) return;
            CurrentStage = Stage.HeavyDoor;
        }

        private void OnHeavyDoorFailed()
        {
            OnNearHeavyDoor();
            if (_heavyHintShown) return;
            _heavyHintShown = true;
            StartCoroutine(HeavyDoorHint());
        }

        private IEnumerator HeavyDoorHint()
        {
            yield return new WaitForSeconds(1.2f);
            hud.Hint("손을 클릭해 혈관을 잇고, 다른 장기의 혈관은 잠시 끊어라. 심장이 보내는 피가 손으로만 간다", 14f);
        }

        private void OnHeavyDoorOpening()
        {
            CurrentStage = Stage.StaffZone;
            hud.Hint("일반 문은 그냥 열린다. 이 문만 손의 힘이 필요했다", 6f);
            StartCoroutine(AfterHeavyDoor());
        }

        private IEnumerator AfterHeavyDoor()
        {
            yield return new WaitForSeconds(2.6f);
            // 철문 소리에 안쪽 어딘가에서 무언가 대답한다.
            if (AudioHub.Instance != null && ventPoint != null)
                AudioHub.Instance.PlayAt(ProcAudio.Knock, ventPoint.position, 0.55f, 0.8f, 26f);
            yield return new WaitForSeconds(5f);
            hud.Hint("뇌에 피가 돌면 왼쪽 위 미니맵이 켜지고, 기록물의 파란 밑줄 풀이가 보인다", 12f);
        }

        // 관리실 앞 복도: 기계음
        public void OnHearMachines()
        {
            hud.Hint("어디선가 기계가 웅웅거린다. 귀에 피가 돌면 작은 소리도 또렷해진다", 10f);
        }

        // 연결 통로 C 끝, 잠긴 H-1 앞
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
            if (AudioHub.Instance != null && hallDoorPoint != null)
                AudioHub.Instance.PlayAt(ProcAudio.MonsterStep, (Vector2)hallDoorPoint.position + Vector2.down * 3f, 0.35f, 0.9f, 14f);
        }

        // 관리실 출입 통제반 (UseSpot.onUsed)
        public void OnRemoteUnlock()
        {
            if (CurrentStage >= Stage.Unlocked) return;
            StartCoroutine(UnlockEvent());
        }

        private IEnumerator UnlockEvent()
        {
            _inEvent = true;
            CurrentStage = Stage.Unlocked;
            LockPlayer(true);
            hud.Suppressed = true;
            AudioHub audio = AudioHub.Instance;
            Vector2 panel = accessPanel != null ? (Vector2)accessPanel.transform.position : playerBody.position;

            // 1. 장치가 짧게 돈다.
            if (audio != null)
            {
                audio.PlayAt(ProcAudio.KeyPress, panel, 0.6f, 0.9f);
                audio.PlayAt(ProcAudio.Pump, panel, 0.45f, 1.5f, 8f);
            }
            yield return new WaitForSeconds(0.5f);

            // 2. CAM 04 화면을 들여다본다.
            yield return LookAtMonitor(0.9f);
            if (monitorGlow != null) monitorGlow.SetActive(true);
            yield return new WaitForSeconds(1.2f);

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
            yield return new WaitForSeconds(2.4f);

            // 4. 해제음과 불빛에 무언가 반응한다. 환기구 속을 기어 오는 소리, 그리고 카메라가 뜯겨 나간다.
            if (audio != null && ventPoint != null) audio.PlayAt(ProcAudio.VentCrawl, ventPoint.position, 0.9f, 1f, 24f);
            yield return new WaitForSeconds(1.1f);
            Vector2 cam = cameraPoint != null ? (Vector2)cameraPoint.position : panel;
            if (audio != null)
            {
                audio.PlayAt(ProcAudio.Slam, cam, 1f, 0.8f, 26f);
                audio.PlayAt(ProcAudio.Roar, cam, 0.85f, 1.05f, 26f);
            }
            for (int i = 0; i < 5; i++)
            {
                ShowFeed(2 + i % 2);
                yield return new WaitForSeconds(Random.Range(0.06f, 0.12f));
            }
            if (audio != null)
            {
                audio.PlayAt(ProcAudio.LightPop, cam, 0.9f, 0.9f, 22f);
                audio.PlayAt(ProcAudio.Buzz, panel, 0.45f, 0.7f, 6f);
            }
            SetActive(cameraIntact, false);
            SetActive(cameraBroken, true);
            for (float t = 0f; t < 1.1f; t += 0.07f)
            {
                ShowFeed(Random.value < 0.5f ? 4 : 5);
                yield return new WaitForSeconds(0.07f);
            }
            ShowFeed(6);
            yield return new WaitForSeconds(1.6f);

            // 5. 고개를 든다. 잠금은 풀린 채다.
            yield return ZoomTo(80f, 0.6f, true);
            hud.Suppressed = false;
            LockPlayer(false);
            _inEvent = false;
            hud.Hint("CAM 04가 끊겼다. 잠금은 풀린 채다", 7f);
        }

        // 연결 통로 B, 뜯긴 카메라 아래
        public void OnBrokenCamera()
        {
            if (CurrentStage != Stage.Unlocked) return;
            hud.Toast("천장 카메라가 받침째 뜯겨 나갔다. 환기구 덮개가 바닥에 떨어져 있다.", 4.5f);
        }

        // H-1을 지나 중앙 홀로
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

        private IEnumerator LookAtMonitor(float seconds)
        {
            if (monitorFocus == null) yield break;
            Vector2 from = playerBody.position;
            Vector2 to = monitorStand != null ? (Vector2)monitorStand.position : from;
            float startAngle = playerBody.rotation;
            for (float t = 0f; t < 1f; t += Time.fixedDeltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                Vector2 position = Vector2.Lerp(from, to, k);
                playerBody.MovePosition(position);
                Vector2 look = (Vector2)monitorFocus.position - position;
                float target = Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f;
                playerBody.rotation = Mathf.LerpAngle(startAngle, target, k);
                yield return new WaitForFixedUpdate();
            }
            float distance = Vector2.Distance(to, monitorFocus.position);
            // 화면이 시야의 80%쯤 차게 시야각을 좁힌다.
            float fov = 2f * Mathf.Atan(monitorWidth / 0.8f * 0.5f / Mathf.Max(0.1f, distance)) * Mathf.Rad2Deg;
            yield return ZoomTo(Mathf.Clamp(fov, 12f, 60f), 0.8f, false);
        }

        private IEnumerator ZoomTo(float fov, float seconds, bool reset)
        {
            if (view == null) yield break;
            float from = _zoom;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                _zoom = Mathf.Lerp(from, fov, Mathf.SmoothStep(0f, 1f, t));
                view.SetHideView(_zoom, 0f);
                yield return null;
            }
            _zoom = fov;
            if (reset) view.ResetHideView();
            else view.SetHideView(fov, 0f);
        }

        private float _zoom = 80f;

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
