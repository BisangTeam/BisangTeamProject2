using System.Collections;
using System.Collections.Generic;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame
{
    // 이야기 흐름을 묶는다. 시작 → 병동에서 07 목격 → 기계실 장치 해제 → 탐색 → 관제실 설비 → 엔딩.
    // 임무 목록·괴물 등장 연출은 PSW의 MissionManager/MonsterDirector2D가, 장기·혈관은 기존 신체 시스템이 맡는다.
    public sealed class HospitalDirector : StoryDirectorBase
    {
        public static HospitalDirector Instance { get; private set; }

        [Header("플레이어")]
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private PlayerMove playerMove;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private HidingController2D hiding;
        [SerializeField] private WalkFeedback walkFeedback;
        [SerializeField] private Heart heartControl;
        [SerializeField] private institution[] sockets;
        [SerializeField] private MiniMapFog minimapFog;
        [SerializeField] private RaycastDocumentReader reader;
        [SerializeField] private HudOverlay hud;
        [SerializeField] private OutputUnlock unlock;
        [SerializeField] private HeartbeatAudio heartbeatAudio;
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField, Range(0f, 1f)] private float poweredAmbient = 0.6f;
        [SerializeField, Range(0f, 1f)] private float emergencyCutAmbient = 0.4f;
        [SerializeField] private Transform startPoint;

        [Header("임무")]
        [SerializeField] private MissionManager missions;
        [SerializeField] private MonsterDirector2D monsterDirector;
        [SerializeField] private MissionDataSO glimpseMission;

        [Header("07")]
        [SerializeField] private StalkerAI stalker;
        [SerializeField] private MonsterChase2D legacyChase;
        [SerializeField] private Transform monsterWake;
        [SerializeField] private Transform[] monsterRetreats;
        [SerializeField] private Transform hiddenEndingEntry;
        [SerializeField] private Transform hiddenEndingStand;

        [Header("문")]
        [SerializeField] private StoryGate serviceDoor;
        [SerializeField] private StoryGate lobbyShutter;
        [SerializeField] private StoryGate wardFireDoor;
        [SerializeField] private StoryGate machineGate;

        [Header("전원")]
        [SerializeField] private GameObject[] poweredLights;
        [SerializeField] private GameObject[] wardLights;
        [SerializeField] private ConsoleScreen facilityA;
        [SerializeField] private ConsoleScreen facilityB;
        [SerializeField] private Transform facilityAPoint;
        [SerializeField] private Transform normalEndingExit;
        [SerializeField] private AudioSource machineHum;

        [Header("배전실")]
        [SerializeField] private BreakerSwitch[] breakers;
        [SerializeField, Range(1, 4)] private int syncBreaker = 3;
        [SerializeField] private Transform relayRoom;
        [SerializeField] private GameObject[] cutByBreaker1;
        [SerializeField] private GameObject[] cutByBreaker2;

        [Header("기록물")]
        [SerializeField] private DocumentWritingDataSO openingOrder;
        [SerializeField] private DocumentWritingDataSO reportComplete;
        [SerializeField] private DocumentWritingDataSO reportFailed;
        [SerializeField] private DocumentWritingDataSO followUpOrder;

        private readonly Dictionary<System.Type, institution> _socketByOrgan = new();
        private Transform _checkpoint;
        private bool _ending;
        private bool _dying;

        public bool LinkCut { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            RecordLog.Clear();
            foreach (institution socket in sockets)
                if (socket != null && socket.Organ != null) _socketByOrgan[socket.Organ.GetType()] = socket;
        }

        private void Start()
        {
            _checkpoint = startPoint;
            if (minimapFog != null) minimapFog.ResetMap();
            foreach (GameObject group in poweredLights)
                if (group != null) group.SetActive(false);
            if (stalker != null) stalker.Caught += OnCaught;
            foreach (BreakerSwitch breaker in breakers)
                if (breaker != null) breaker.Pulled += OnBreaker;
            if (missions != null) missions.MissionChanged += OnMissionChanged;
            if (facilityA != null) facilityA.Show(0);
            if (facilityB != null) facilityB.Show(0);
            StartCoroutine(Intro());
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this) Instance = null;
            if (missions != null) missions.MissionChanged -= OnMissionChanged;
        }

        public override void SetCheckpoint(Transform point)
        {
            if (point != null) _checkpoint = point;
        }

        #region 시작과 병동

        private IEnumerator Intro()
        {
            LockPlayer(true);
            hud.SetFade(1f);
            yield return null;

            yield return hud.Caption("11월 29일 03:52", "국립해안의료원 본관 · 정문 안쪽", 2.4f);
            StartCoroutine(hud.FadeTo(0f, 1.8f));
            yield return new WaitForSeconds(1.2f);

            OpenRecord(openingOrder);
            yield return new WaitUntil(() => !RaycastPaperView.IsReading);

            // 명령서를 내려놓은 순간의 몸 상태. 읽는 동안 줄어든 피는 다시 채워 둔다.
            SetBlood<EyeModule>(85f);
            SetBlood<LegModule>(70f);
            SetBlood<BrainModule>(35f);
            SetBlood<EarModule>(30f);
            SetBlood<HandModule>(20f);
            LockPlayer(false);

            yield return new WaitForSeconds(0.4f);
            Connect<LegModule>();
            yield return new WaitForSeconds(0.5f);
            Connect<EyeModule>();
            hud.Hint("W S 이동 · A D 회전 · Shift 달리기 · F 조사/문 · J 읽은 기록", 16f);
            yield return new WaitForSeconds(18f);
            hud.Hint("장기를 클릭해 혈관을 잇거나 끊는다", 12f);
            yield return new WaitForSeconds(30f);
            hud.Hint("손에 피가 돌면 M으로 벽에 손자국을 남긴다", 10f);
        }

        private void OnMissionChanged(MissionDataSO mission)
        {
            if (mission != null && mission == glimpseMission) StartCoroutine(Glimpse());
        }

        private IEnumerator Glimpse()
        {
            // 괴물의 이동은 StoryMissionSO와 MonsterDirector2D가 맡고, 여기서는 빛과 소리만 더한다.
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Swell, 0.75f);
            heartbeatAudio.Boost = 0.35f;
            for (int i = 0; i < 7; i++)
            {
                SetActive(wardLights, i % 2 == 1);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.16f));
            }
            SetActive(wardLights, true);
            yield return new WaitForSeconds(4f);
            heartbeatAudio.Boost = 0f;
        }

        public void OnNurseSwitch()
        {
            serviceDoor.Unlock(false);
            if (AudioHub.Instance != null)
            {
                AudioHub.Instance.Play2D(ProcAudio.Clunk, 0.8f);
                AudioHub.Instance.PlayAt(ProcAudio.Beep, serviceDoor.transform.position, 0.9f, 1f, 40f);
            }
            hud.Toast("로비 쪽 문의 잠금이 풀렸다.");
        }

        #endregion

        #region 첫 설비

        public void OnFacilityA()
        {
            if (PowerOn) return;
            StartCoroutine(PowerOnSequence());
        }

        private IEnumerator PowerOnSequence()
        {
            PowerOn = true;
            if (facilityA != null) facilityA.Show(1);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.PowerUp, 1f);
            yield return new WaitForSeconds(0.9f);

            // 출력 제한이 풀린 몸: 심장이 세게 뛰고 연결된 장기에 피가 한꺼번에 몰린다.
            unlock.Release();
            heartbeatAudio.Boost = 0.45f;
            if (walkFeedback != null) walkFeedback.PlayBump();
            foreach (institution socket in sockets)
                if (socket != null && socket.Connected && socket.Organ != null) socket.Organ.BloodGauge += 30f;

            yield return new WaitForSeconds(1.6f);
            foreach (GameObject group in poweredLights) StartCoroutine(FlickerOn(group));
            StartCoroutine(AmbientTo(poweredAmbient, 2.5f));
            if (machineHum != null) machineHum.Play();
            Rumble(lobbyShutter);
            Rumble(machineGate);
            lobbyShutter.Unlock(true);
            machineGate.Unlock(true);
            wardFireDoor.Unlock(false);
            SetCheckpoint(facilityAPoint);

            yield return new WaitForSeconds(2.4f);
            // 같은 순간 07도 깨어난다.
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Roar, monsterWake.position, 1f, 0.92f, 48f);
            if (monsterDirector != null) monsterDirector.enabled = false;
            stalker.SpeedScale = 1.12f;
            stalker.SenseScale = 1.1f;
            stalker.Activate(monsterWake.position, 14f);

            yield return new WaitForSeconds(3f);
            heartbeatAudio.Boost = 0f;
        }

        private void Rumble(StoryGate gate)
        {
            if (gate != null && AudioHub.Instance != null)
                AudioHub.Instance.PlayAt(ProcAudio.Rumble, gate.transform.position, 0.9f, 1f, 30f);
        }

        private IEnumerator FlickerOn(GameObject group)
        {
            if (group == null) yield break;
            var lights = new List<GameObject>();
            foreach (Transform child in group.transform) lights.Add(child.gameObject);
            foreach (GameObject light in lights) light.SetActive(false);
            group.SetActive(true);
            foreach (GameObject light in lights)
            {
                yield return new WaitForSeconds(Random.Range(0.05f, 0.35f));
                StartCoroutine(Stutter(light));
            }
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

        private static IEnumerator Stutter(GameObject light)
        {
            int flashes = Random.Range(1, 4);
            for (int i = 0; i < flashes; i++)
            {
                light.SetActive(true);
                yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
                light.SetActive(false);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.2f));
            }
            light.SetActive(true);
        }

        #endregion

        #region 배전실

        private void OnBreaker(BreakerSwitch breaker)
        {
            if (breaker.Number == syncBreaker)
            {
                // 외부 동기 회선. 조용히 끊긴다.
                LinkCut = true;
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.PowerDown, breaker.transform.position, 0.35f, 1.3f);
                return;
            }

            if (AudioHub.Instance != null) AudioHub.Instance.LoopAt(ProcAudio.Alarm, relayRoom.position, 0.85f, 7f, 45f);
            NoiseBus.Emit(relayRoom.position, 80f);
            if (breaker.Number == 1)
            {
                SetActive(cutByBreaker1, false);
                StartCoroutine(AmbientTo(emergencyCutAmbient, 0.4f));
            }
            if (breaker.Number == 2) SetActive(cutByBreaker2, false);
            hud.Toast(breaker.Number == 4 ? "경보가 울린다. 냉각 계통인 것 같다." : "어딘가의 불이 꺼지고 경보가 울린다.");
        }

        #endregion

        #region 엔딩

        public void OnFacilityB()
        {
            if (_ending) return;
            _ending = true;
            StartCoroutine(LinkCut ? HiddenEnding() : NormalEnding());
        }

        private IEnumerator NormalEnding()
        {
            LockPlayer(true);
            hud.Suppressed = true;
            stalker.Hold();
            if (monsterRetreats.Length > 0) stalker.Warp(monsterRetreats[0].position);
            facilityB.Show(1);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.PowerUp, 0.9f);
            yield return new WaitForSeconds(2f);

            // 수신소가 제어권을 가져간다. 혈관이 저절로 빠지고 다른 순서로 다시 꽂힌다.
            foreach (institution socket in sockets)
            {
                if (socket == null || !socket.HasVessel) continue;
                socket.IsRelease();
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.9f);
            heartbeatAudio.Boost = 0.3f;
            Connect<LegModule>();
            yield return new WaitForSeconds(0.45f);
            Connect<EyeModule>();
            yield return new WaitForSeconds(0.45f);
            Connect<HandModule>();

            float startAngle = playerBody.rotation;
            Vector2 toExit = (Vector2)normalEndingExit.position - playerBody.position;
            float targetAngle = Mathf.Atan2(toExit.y, toExit.x) * Mathf.Rad2Deg - 90f;
            for (float t = 0f; t < 5f; t += Time.fixedDeltaTime)
            {
                float k = t / 5f;
                Pull<BrainModule>(0f, k);
                Pull<EarModule>(0f, k);
                Pull<LegModule>(100f, k);
                Pull<EyeModule>(100f, k);
                Pull<HandModule>(100f, k);
                if (t > 2f)
                    playerBody.MoveRotation(Mathf.LerpAngle(startAngle, targetAngle, Mathf.SmoothStep(0f, 1f, (t - 2f) / 3f)));
                yield return new WaitForFixedUpdate();
            }
            for (float t = 0f; t < 2.2f; t += Time.fixedDeltaTime)
            {
                playerBody.MovePosition(playerBody.position + (Vector2)playerBody.transform.up * (0.9f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }

            if (AudioHub.Instance != null) AudioHub.Instance.SetAmbience(0f);
            yield return hud.FadeTo(1f, 2.2f);
            yield return new WaitForSeconds(1.2f);
            yield return ReadAndWait(reportComplete);
            yield return EndCard("이관", "관리번호 12 — 응답 정상");
        }

        private IEnumerator HiddenEnding()
        {
            LockPlayer(true);
            hud.Suppressed = true;
            facilityB.Show(2);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.PowerDown, 0.9f);
            if (machineHum != null) machineHum.Stop();
            yield return new WaitForSeconds(2.6f);

            // 07이 들어와서 멈춰 선다. 더는 지킬 이유가 없다.
            if (legacyChase != null) legacyChase.SetHiddenPlayer(true, false);
            stalker.Hold();
            stalker.Warp(hiddenEndingEntry.position);
            stalker.Stroll(hiddenEndingStand.position, 0.7f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.MonsterBreath, hiddenEndingEntry.position, 0.6f, 0.9f);

            float startAngle = playerBody.rotation;
            Vector2 toMonster = (Vector2)hiddenEndingStand.position - playerBody.position;
            float targetAngle = Mathf.Atan2(toMonster.y, toMonster.x) * Mathf.Rad2Deg - 90f;
            for (float t = 0f; t < 2.5f; t += Time.fixedDeltaTime)
            {
                playerBody.MoveRotation(Mathf.LerpAngle(startAngle, targetAngle, Mathf.SmoothStep(0f, 1f, t / 2.5f)));
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(5.5f);
            stalker.Stroll(hiddenEndingEntry.position + (hiddenEndingEntry.position - hiddenEndingStand.position).normalized * 4f, 0.6f);
            yield return new WaitForSeconds(3.5f);

            if (AudioHub.Instance != null) AudioHub.Instance.SetAmbience(0.4f);
            yield return hud.FadeTo(1f, 2.6f);
            yield return new WaitForSeconds(1.2f);
            yield return ReadAndWait(reportFailed);
            yield return new WaitForSeconds(0.6f);
            yield return ReadAndWait(followUpOrder);
            yield return EndCard("잔류", "원내 잔류 개체 2");
        }

        private IEnumerator EndCard(string title, string line)
        {
            hud.HoldCaption(title, line + "\n\n\nR  처음부터");
            yield return new WaitUntil(() => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame);
            Restart();
        }

        private void Restart()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.path);
#endif
        }

        #endregion

        #region 사망과 재시작

        private void OnCaught()
        {
            if (_dying || _ending) return;
            StartCoroutine(Death());
        }

        private IEnumerator Death()
        {
            _dying = true;
            LockPlayer(true);
            if (hiding != null && hiding.IsHidden) hiding.TryHandleInteraction();
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Sting, 1f);
            StartCoroutine(hud.Flash(HospitalPalette.BloodBright, 0.8f, 0.6f));
            yield return hud.FadeTo(1f, 0.35f);
            stalker.Sleep();
            yield return new WaitForSeconds(1.4f);

            playerBody.position = _checkpoint.position;
            playerBody.rotation = _checkpoint.eulerAngles.z;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.transform.SetPositionAndRotation(_checkpoint.position, _checkpoint.rotation);
            SetBloodAtLeast<EyeModule>(60f);
            SetBloodAtLeast<LegModule>(60f);

            Transform far = Farthest(monsterRetreats, _checkpoint.position);
            stalker.Activate(far != null ? (Vector2)far.position : (Vector2)monsterWake.position, 12f);

            yield return hud.Caption("", "다시", 0.6f, 0.4f);
            yield return hud.FadeTo(0f, 1.2f);
            LockPlayer(false);
            _dying = false;
        }

        private static Transform Farthest(Transform[] points, Vector2 from)
        {
            Transform best = null;
            float distance = -1f;
            foreach (Transform point in points)
            {
                if (point == null) continue;
                float d = Vector2.Distance(point.position, from);
                if (d <= distance) continue;
                distance = d;
                best = point;
            }
            return best;
        }

        #endregion

        #region 도구

        private void LockPlayer(bool locked)
        {
            playerMove.CanMove = !locked;
            interactor.Locked = locked;
            if (heartControl != null) heartControl.enabled = !locked;
        }

        private void OpenRecord(DocumentWritingDataSO record)
        {
            if (record == null || reader == null) return;
            Canvas canvas = reader.GetComponentInParent<Canvas>();
            reader.OpenDocument(record, canvas != null ? canvas.rootCanvas.worldCamera : null);
            RecordLog.MarkRead(record);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(AudioHub.Instance.PageTurn, 0.7f);
        }

        private IEnumerator ReadAndWait(DocumentWritingDataSO record)
        {
            OpenRecord(record);
            yield return null;
            yield return new WaitUntil(() => !RaycastPaperView.IsReading);
        }

        private institution Socket<T>() where T : AbstractViscera =>
            _socketByOrgan.TryGetValue(typeof(T), out institution socket) ? socket : null;

        private void Connect<T>() where T : AbstractViscera
        {
            institution socket = Socket<T>();
            if (socket != null && !socket.HasVessel) socket.ConnectToHeart(Camera.main);
        }

        private void SetBlood<T>(float value) where T : AbstractViscera
        {
            institution socket = Socket<T>();
            if (socket != null && socket.Organ != null) socket.Organ.BloodGauge = value;
        }

        private void SetBloodAtLeast<T>(float value) where T : AbstractViscera
        {
            institution socket = Socket<T>();
            if (socket != null && socket.Organ != null) socket.Organ.BloodGauge = Mathf.Max(socket.Organ.BloodGauge, value);
        }

        private void Pull<T>(float target, float amount) where T : AbstractViscera
        {
            institution socket = Socket<T>();
            if (socket == null || socket.Organ == null) return;
            socket.Organ.BloodGauge = Mathf.Lerp(socket.Organ.BloodGauge, target, Mathf.Clamp01(amount * 0.08f + 0.02f));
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
