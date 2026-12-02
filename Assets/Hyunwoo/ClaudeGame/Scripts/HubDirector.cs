using System.Collections;
using System.Collections.Generic;
using System.Text;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame
{
    // RealHyunzun_Claude 2의 흐름.
    // 후송(응급실) → 방재실 발전기 → 서관·외래·지하를 돌며 열쇠 모으기 → 명령 2-가(기계실) → 연구동 → 명령 2-나(관제실) → 엔딩.
    // 방재실과 발전기가 거점이다. 연료가 떨어지면 불이 꺼지고 07이 사냥을 시작하므로, 탐색 사이사이 돌아와야 한다.
    public sealed class HubDirector : StoryDirectorBase
    {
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
        [SerializeField] private KeyRing keyRing;
        [SerializeField] private Transform startPoint;

        [Header("전원")]
        [SerializeField] private Generator generator;
        [SerializeField] private GameObject[] poweredLights;
        [Tooltip("전원이 있을 때 07이 배회 지점으로 고르지 않는 칸 영역 (불이 밝은 곳)")]
        [SerializeField] private RectInt[] litZones;
        [SerializeField, Range(0f, 1f)] private float darkAmbient = 0.5f;
        [SerializeField, Range(0f, 1f)] private float poweredAmbient = 0.66f;
        [SerializeField, Range(0f, 1f)] private float blackoutAmbient = 0.36f;

        [Header("임무")]
        [SerializeField] private MissionManager missions;
        [SerializeField] private MonsterDirector2D monsterDirector;

        [Header("07")]
        [SerializeField] private StalkerAI stalker;
        [SerializeField] private MonsterChase2D legacyChase;
        [SerializeField] private Transform[] groundRetreats;
        [SerializeField] private Transform[] basementRetreats;
        [Tooltip("이 x보다 오른쪽은 지하층")]
        [SerializeField] private float basementFromX = 60f;
        [SerializeField] private Transform groundStairs;
        [SerializeField] private Transform basementStairs;

        [Header("문")]
        [SerializeField] private StoryGate erExit;
        [SerializeField] private StoryGate eastShutter;
        [SerializeField] private StoryGate northShutter;
        [SerializeField] private StoryGate researchWest;
        [SerializeField] private StoryGate researchEast;
        [SerializeField] private StoryGate controlDoor;
        [SerializeField] private StoryGate wardBackDoor;

        [Header("연출 지점")]
        [SerializeField] private Transform wardGlimpseFrom;
        [SerializeField] private Transform wardGlimpseTo;
        [SerializeField] private Transform showerWall;
        [SerializeField] private Transform showerApproach;
        [SerializeField] private Transform researchDoorway;
        [SerializeField] private Transform researchLeave;
        [SerializeField] private GameObject[] wardLights;
        [SerializeField] private GameObject[] basementLights;

        [Header("설비")]
        [SerializeField] private ConsoleScreen facilityA;
        [SerializeField] private ConsoleScreen facilityB;
        [SerializeField] private AudioSource machineHum;
        [SerializeField] private Transform facilityAPoint;
        [SerializeField] private BreakerSwitch[] breakers;
        [SerializeField, Range(1, 4)] private int syncBreaker = 3;
        [SerializeField] private Transform relayRoom;
        [SerializeField] private GameObject[] cutByBreaker1;
        [SerializeField] private GameObject[] cutByBreaker2;
        [SerializeField] private Transform normalEndingExit;
        [SerializeField] private Transform hiddenEndingEntry;
        [SerializeField] private Transform hiddenEndingStand;

        [Header("기록물")]
        [SerializeField] private DocumentWritingDataSO openingOrder;
        [SerializeField] private DocumentWritingDataSO reportComplete;
        [SerializeField] private DocumentWritingDataSO reportFailed;
        [SerializeField] private DocumentWritingDataSO followUpOrder;

        private readonly Dictionary<System.Type, institution> _socketByOrgan = new();
        private Transform _checkpoint;
        private bool _monsterAwake;
        private bool _limiterReleased;
        private bool _ending;
        private bool _dying;
        private bool _pausedForReading;
        private bool _missionDirty;
        private MissionDataSO _lastMission;
        private bool _fuelHintShown;
        private float _nextHunt;
        private float _nextStatus;
        private float _floorSplitSince;
        private bool _wasSplit;
        private NavMeshPath _path;

        public bool LinkCut { get; private set; }
        private bool Blackout => _monsterAwake && generator != null && generator.EverStarted && !generator.Running;

        protected override void Awake()
        {
            base.Awake();
            RecordLog.Clear();
            StoryFlags.Clear();
            foreach (institution socket in sockets)
                if (socket != null && socket.Organ != null) _socketByOrgan[socket.Organ.GetType()] = socket;
        }

        private void Start()
        {
            _checkpoint = startPoint;
            if (minimapFog != null) minimapFog.ResetMap();
            SetActive(poweredLights, false);
            if (view != null) view.AmbientBrightness = darkAmbient;
            if (facilityA != null) facilityA.Show(0);
            if (facilityB != null) facilityB.Show(0);

            stalker.Caught += OnCaught;
            stalker.ModeChanged += OnStalkerMode;
            stalker.AllowPoint = AllowMonsterPoint;
            generator.RunningChanged += OnPowerChanged;
            foreach (BreakerSwitch breaker in breakers)
                if (breaker != null) breaker.Pulled += OnBreaker;
            _lastMission = missions.GetcurrentMission();
            missions.MissionChanged += OnMissionChanged;
            StoryFlags.Raised += OnFlag;
            keyRing.Changed += UpdateStatus;
            Stairs.Used += OnStairs;
            StartCoroutine(Prologue());
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            StoryFlags.Raised -= OnFlag;
            Stairs.Used -= OnStairs;
            if (missions != null) missions.MissionChanged -= OnMissionChanged;
            // 기록을 읽다가 씬을 나가도 시간이 멈춘 채로 남지 않게 한다.
            if (_pausedForReading) Time.timeScale = 1f;
        }

        public override void SetCheckpoint(Transform point)
        {
            if (point != null) _checkpoint = point;
        }

        #region 매 프레임

        private void Update()
        {
            // 기록을 펼친 동안은 몸도 발전기도 07도 멈춘다. 읽을 거리가 많아서 시간에 쫓기지 않게 한다.
            bool reading = RaycastPaperView.IsReading;
            if (reading != _pausedForReading && !_ending)
            {
                _pausedForReading = reading;
                Time.timeScale = reading ? 0f : 1f;
            }

            if (Time.unscaledTime >= _nextStatus)
            {
                _nextStatus = Time.unscaledTime + 0.25f;
                UpdateStatus();
            }
            if (!_monsterAwake || _ending || _dying || Time.timeScale <= 0f) return;
            UpdateHunt();
            UpdateFloors();
        }

        private void LateUpdate()
        {
            if (!_missionDirty) return;
            _missionDirty = false;
            ApplyFlagsToMission();
        }

        private void UpdateStatus()
        {
            if (hud == null) return;
            // 첫 줄은 발전기 연료, 그 아래로 소지품을 한 줄에 하나씩
            var line = new StringBuilder();
            if (generator != null && generator.EverStarted)
            {
                int bars = Mathf.CeilToInt(generator.Fuel / 20f);
                line.Append(generator.Running ? "발전기 " : "<color=#C0473C>발전기 정지</color> ");
                for (int i = 0; i < 5; i++) line.Append(i < bars ? '■' : '□');
            }
            string items = keyRing != null ? keyRing.Summary("\n") : string.Empty;
            if (items.Length > 0)
            {
                if (line.Length > 0) line.Append('\n');
                line.Append(items);
            }
            hud.SetStatus(line.ToString());
        }

        // 정전 중에는 07이 플레이어 쪽으로 계속 다가온다.
        private void UpdateHunt()
        {
            if (!Blackout || Time.time < _nextHunt) return;
            _nextHunt = Time.time + Random.Range(11f, 17f);
            if (stalker.Current is StalkerAI.Mode.Chase or StalkerAI.Mode.Passive or StalkerAI.Mode.Dormant) return;
            if (IsBasement(stalker.transform.position) != IsBasement(playerBody.position)) return;
            Vector2 near = playerBody.position + Random.insideUnitCircle * 3.5f;
            stalker.Investigate(near);
        }

        // 층이 갈리면 한동안 기다렸다가 계단으로 따라온다.
        private void UpdateFloors()
        {
            bool split = IsBasement(stalker.transform.position) != IsBasement(playerBody.position);
            if (split && !_wasSplit) _floorSplitSince = Time.time;
            _wasSplit = split;
            if (!split || stalker.Current == StalkerAI.Mode.Chase) return;

            float wait = Blackout ? 25f : 75f;
            if (Time.time - _floorSplitSince < wait) return;
            FollowDownOrUp();
        }

        private void FollowDownOrUp()
        {
            bool playerBelow = IsBasement(playerBody.position);
            Transform arrival = playerBelow ? basementStairs : groundStairs;
            if (arrival == null) return;
            stalker.Activate(arrival.position, 3f);
            stalker.Investigate(playerBody.position + Random.insideUnitCircle * 2f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Slam, arrival.position, 0.9f, 0.95f, 26f);
            _floorSplitSince = Time.time;
            _wasSplit = false;
        }

        private bool IsBasement(Vector2 position) => position.x >= basementFromX;

        private bool AllowMonsterPoint(Vector2 point)
        {
            if (IsBasement(point) != IsBasement(stalker.transform.position)) return false;
            if (PowerOn && litZones != null)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));
                foreach (RectInt zone in litZones)
                    if (zone.Contains(cell)) return false;
            }
            // 잠긴 문 너머는 길이 끊겨 있다. 닿을 수 있는 곳만 고른다.
            return Reachable(stalker.transform.position, point);
        }

        private bool Reachable(Vector2 from, Vector2 to)
        {
            _path ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out NavMeshHit a, 1f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(to, out NavMeshHit b, 1f, NavMesh.AllAreas)) return false;
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete;
        }

        #endregion

        #region 임무와 진행 표시

        // 진행 표시가 먼저 올라가 있을 수 있다 (예: 임무가 오기 전에 주운 경유 통). 바뀐 임무에 다시 채운다.
        private void OnMissionChanged(MissionDataSO mission)
        {
            _missionDirty = true;
            // 임무 하나를 끝내고 다음으로 넘어갈 때 알림음
            if (mission != _lastMission && AudioHub.Instance != null && SoundBank.Active != null)
                AudioHub.Instance.Play2D(SoundBank.Active.MissionComplete, 0.55f);
            _lastMission = mission;
        }

        private void OnFlag(string flag)
        {
            _missionDirty = true;
            if (flag == "fuel" && !_fuelHintShown)
            {
                _fuelHintShown = true;
                hud.Hint("경유 통은 방재실 발전기에 붓는다", 9f);
            }
        }

        // 현재 임무의 목표마다 "올라간 진행 표시 수"까지만 채운다. 몇 번 불러도 결과가 같다.
        private void ApplyFlagsToMission()
        {
            for (int guard = 0; guard < 8; guard++)
            {
                MissionDataSO mission = missions.GetcurrentMission();
                if (mission == null) break;
                bool changed = false;
                for (int i = 0; i < mission.objectives.Count && !changed; i++)
                {
                    MissionObjective objective = mission.objectives[i];
                    if (objective.eventType != MissionEventType.GameFlag) continue;
                    int target = Mathf.Min(objective.requiredCount, StoryFlags.Count(objective.targetId));
                    while (missions.GetcurrentMission() == mission && missions.GetCurrentCount(i) < target)
                        missions.ProcessAction(MissionEventType.GameFlag, objective.targetId);
                    changed = missions.GetcurrentMission() != mission;
                }
                if (!changed) break;
            }
            hud.RefreshObjective();
        }

        #endregion

        #region 후송 (응급실)

        private IEnumerator Prologue()
        {
            LockPlayer(true);
            hud.SetFade(1f);
            stalker.Sleep();
            stalker.gameObject.SetActive(false);
            yield return null;

            // 검은 화면에서: 들것을 내려놓고 차가 떠난다. 하역장 셔터가 내려온다.
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.EngineAway, 0.85f);
            yield return hud.Caption("11월 29일 03:41", "국립해안의료원 · 응급 후송로", 3.2f);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.ShutterSlam, 0.7f);
            yield return new WaitForSeconds(1.8f);
            StartCoroutine(hud.FadeTo(0f, 2.4f));
            yield return new WaitForSeconds(1.6f);

            OpenRecord(openingOrder);
            yield return new WaitUntil(() => !RaycastPaperView.IsReading);

            SetBlood<EyeModule>(85f);
            SetBlood<LegModule>(70f);
            SetBlood<BrainModule>(40f);
            SetBlood<EarModule>(30f);
            SetBlood<HandModule>(20f);
            LockPlayer(false);
            yield return new WaitForSeconds(0.4f);
            Connect<LegModule>();
            yield return new WaitForSeconds(0.5f);
            Connect<EyeModule>();

            hud.Hint("W S 이동 · A D 회전 · Shift 달리기 · F 조사/문 · J 읽은 기록", 16f);
            yield return new WaitForSeconds(18f);
            hud.Hint("장기를 클릭해 혈관을 잇거나 끊는다. 뇌를 이으면 기록의 밑줄이 보인다", 12f);
            yield return new WaitForSeconds(40f);
            hud.Hint("기록에 붙은 사진과 도면은 마우스 휠로 넘겨 본다", 10f);
        }

        // 응급 처치 구역 안으로 들어서면 07이 저 끝에서 잠깐 서 있다가 뒤 통로로 사라진다 (StoryMissionSO).
        public void OnErGlimpse()
        {
            StartCoroutine(Flicker(null, 9, 0.35f));
        }

        // 응급실을 빠져나가면 뒤에서 문이 닫힌다.
        public void OnLeaveEr()
        {
            if (erExit == null) return;
            erExit.Door.SetOpen(false);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Slam, erExit.transform.position, 0.85f, 1.05f);
        }

        #endregion

        #region 전원

        private void OnPowerChanged(bool running)
        {
            PowerOn = running;
            if (running)
            {
                foreach (GameObject group in poweredLights) StartCoroutine(FlickerOn(group));
                StartCoroutine(AmbientTo(poweredAmbient, 2.5f));
                if (AudioHub.Instance != null) AudioHub.Instance.SetAmbience(1f);
                if (!_monsterAwake) StartCoroutine(FirstPower());
                else
                {
                    stalker.SenseScale = _limiterReleased ? 1.12f : 1f;
                    hud.Toast("불이 다시 들어온다.");
                }
                return;
            }

            // 정전: 불이 꺼지고 방재실 잠금이 풀린다. 07이 사냥을 시작한다.
            foreach (GameObject group in poweredLights) StartCoroutine(FlickerOff(group));
            StartCoroutine(AmbientTo(blackoutAmbient, 1.2f));
            if (AudioHub.Instance != null) AudioHub.Instance.SetAmbience(0.55f);
            stalker.SenseScale = _limiterReleased ? 1.35f : 1.2f;
            _nextHunt = Time.time + 8f;
            hud.Toast("발전기가 멈췄다. 불이 나갔다.", 4f);
            StartCoroutine(BlackoutWarning());
        }

        private IEnumerator BlackoutWarning()
        {
            yield return new WaitForSeconds(6f);
            if (!Blackout) yield break;
            if (AudioHub.Instance != null)
                AudioHub.Instance.PlayAt(ProcAudio.Roar, playerBody.position + Random.insideUnitCircle.normalized * 12f, 0.7f, 0.95f, 40f);
        }

        private IEnumerator FirstPower()
        {
            StoryFlags.Raise("generator_on");
            yield return new WaitForSeconds(3.5f);
            hud.Hint("연료는 줄어든다. 꺼지면 불도, 방재실 잠금도 함께 나간다", 12f);

            // 연출용 MonsterDirector2D를 내려놓고, 실제로 돌아다니는 07을 깨운다.
            if (monsterDirector != null) monsterDirector.enabled = false;
            yield return new WaitForSeconds(5f);
            Transform wake = FarFrom(groundRetreats, playerBody.position);
            if (AudioHub.Instance != null && wake != null)
                AudioHub.Instance.PlayAt(ProcAudio.Roar, wake.position, 0.9f, 0.9f, 60f);
            yield return new WaitForSeconds(1.5f);
            _monsterAwake = true;
            stalker.SpeedScale = 0.92f;
            stalker.SenseScale = 0.9f;
            stalker.Activate(wake != null ? (Vector2)wake.position : playerBody.position + Vector2.one * 15f, 20f);
        }

        // 방재실 제어반: 관리자 키로 방화셔터 두 곳을 올린다.
        public void OnShutterPanel()
        {
            StartCoroutine(RaiseShutters());
        }

        private IEnumerator RaiseShutters()
        {
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Beep, 0.7f);
            yield return new WaitForSeconds(0.8f);
            Rumble(eastShutter);
            Rumble(northShutter);
            eastShutter.Unlock(true);
            northShutter.Unlock(true);
            yield return new WaitForSeconds(1.2f);
            hud.Toast("멀리서 셔터 두 개가 말려 올라가는 소리가 난다. 동관과 북측 통로.", 4f);
        }

        #endregion

        #region 서관

        // 서관 복도 끝을 07이 가로지른다. 보고 나면 다른 곳으로 옮겨 둔다.
        public void OnWardGlimpse()
        {
            if (!_monsterAwake || stalker.Current == StalkerAI.Mode.Chase) return;
            StartCoroutine(WardGlimpse());
        }

        private IEnumerator WardGlimpse()
        {
            stalker.Hold();
            stalker.Warp(wardGlimpseFrom.position);
            heartbeatAudio.Boost = 0.35f;
            StartCoroutine(Flicker(wardLights, 7, 0.0f));
            yield return new WaitForSeconds(0.4f);
            stalker.Stroll(wardGlimpseTo.position, 1.3f);
            yield return new WaitForSeconds(4.8f);
            heartbeatAudio.Boost = 0f;
            Transform away = FarFrom(groundRetreats, playerBody.position);
            stalker.Activate(away != null ? (Vector2)away.position : (Vector2)wardGlimpseTo.position, 15f);
        }

        // 샤워실에서 경비원의 열쇠를 집으면 07이 벽을 두드린다. 그리고 찾으러 온다.
        public void OnGuardKeyTaken()
        {
            StartCoroutine(ShowerKnock());
        }

        private IEnumerator ShowerKnock()
        {
            yield return new WaitForSeconds(1.2f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Knock, showerWall.position, 1f, 0.85f, 20f);
            heartbeatAudio.Boost = 0.4f;
            yield return new WaitForSeconds(1.5f);
            hud.Hint("숨어라 — 사물함, 책상 밑 (F). 들어가는 걸 들키면 소용없다", 10f);
            yield return new WaitForSeconds(4f);
            if (_monsterAwake && stalker.Current != StalkerAI.Mode.Chase)
            {
                stalker.Activate(showerApproach.position, 0.5f);
                stalker.Investigate(showerWall.position);
            }
            yield return new WaitForSeconds(6f);
            heartbeatAudio.Boost = 0f;
        }

        // 북측 복도 쪽에서만 풀 수 있는 서관 뒷문 빗장.
        public void OnWardBackDoor()
        {
            wardBackDoor.Unlock(true);
            hud.Toast("빗장을 뽑았다. 서관으로 바로 이어진다.");
        }

        #endregion

        #region 지하

        // 영안실 서랍에서 설비 열쇠를 꺼내면 지하 불이 나가고 계단에서 문 소리가 난다.
        public void OnLimiterKeyTaken()
        {
            StartCoroutine(BasementVisit());
        }

        private IEnumerator BasementVisit()
        {
            yield return new WaitForSeconds(1.5f);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.LightPop, 0.8f);
            StartCoroutine(FlickerOff(basementLights));
            yield return new WaitForSeconds(2.2f);
            if (AudioHub.Instance != null && basementStairs != null)
                AudioHub.Instance.PlayAt(ProcAudio.Slam, basementStairs.position, 1f, 0.9f, 30f);
            yield return new WaitForSeconds(1.6f);
            if (!_monsterAwake || stalker.Current == StalkerAI.Mode.Chase) yield break;
            stalker.Activate(basementStairs.position, 2f);
            stalker.Investigate(playerBody.position + Random.insideUnitCircle * 3f);
            _floorSplitSince = Time.time;
        }

        #endregion

        #region 명령 2-가: 출력 제한 장치

        public void OnLimiter()
        {
            if (_limiterReleased) return;
            StartCoroutine(LimiterSequence());
        }

        private IEnumerator LimiterSequence()
        {
            _limiterReleased = true;
            if (facilityA != null) facilityA.Show(1);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.PowerUp, 1f);
            yield return new WaitForSeconds(0.9f);

            // 몸의 출력 제한이 풀린다. 심장이 세게 뛰고 이어 둔 장기로 피가 몰린다.
            unlock.Release();
            heartbeatAudio.Boost = 0.45f;
            if (walkFeedback != null) walkFeedback.PlayBump();
            foreach (institution socket in sockets)
                if (socket != null && socket.Connected && socket.Organ != null) socket.Organ.BloodGauge += 30f;
            if (machineHum != null) machineHum.Play();
            SetCheckpoint(facilityAPoint);

            yield return new WaitForSeconds(2.2f);
            // 연구동 격리 잠금은 출력 제한과 같은 회로에 물려 있었다.
            Rumble(researchWest);
            Rumble(researchEast);
            researchWest.Unlock(false);
            researchEast.Unlock(false);

            yield return new WaitForSeconds(1.6f);
            // 같은 순간 07도 풀린다.
            Vector2 roarAt = stalker.isActiveAndEnabled ? (Vector2)stalker.transform.position : playerBody.position + Vector2.up * 12f;
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Roar, roarAt, 1f, 0.85f, 60f);
            stalker.SpeedScale = 1.12f;
            stalker.SenseScale = PowerOn ? 1.12f : 1.35f;
            yield return new WaitForSeconds(1.5f);
            hud.Toast("연구동 격리 잠금이 풀리는 소리가 멀리서 들린다.", 4f);
            yield return new WaitForSeconds(2f);
            heartbeatAudio.Boost = 0f;
        }

        #endregion

        #region 연구동

        // 금고에서 출입 카드를 꺼내면 07이 문간에 서 있다가 돌아선다. 쫓지 않는다.
        public void OnCardTaken()
        {
            if (!_monsterAwake || stalker.Current == StalkerAI.Mode.Chase) return;
            StartCoroutine(Doorway());
        }

        private IEnumerator Doorway()
        {
            yield return new WaitForSeconds(1.8f);
            stalker.Hold();
            stalker.Warp(researchDoorway.position);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.MonsterBreath, researchDoorway.position, 0.8f, 0.9f, 14f);
            heartbeatAudio.Boost = 0.5f;
            yield return new WaitForSeconds(4.5f);
            stalker.Stroll(researchLeave.position, 0.9f);
            yield return new WaitForSeconds(4f);
            heartbeatAudio.Boost = 0f;
            stalker.Activate(researchLeave.position, 12f);
        }

        public void OnControlDoor()
        {
            controlDoor.Unlock(true);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Accept, controlDoor.transform.position, 0.8f);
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
            if (breaker.Number == 1) SetActive(cutByBreaker1, false);
            if (breaker.Number == 2) SetActive(cutByBreaker2, false);
            hud.Toast(breaker.Number == 4 ? "경보가 울린다. 냉각 계통인 것 같다." : "어딘가의 불이 꺼지고 경보가 울린다.");
        }

        #endregion

        #region 엔딩

        public void OnFacilityB()
        {
            if (_ending) return;
            _ending = true;
            StoryFlags.Raise("facility_b");
            StartCoroutine(LinkCut ? HiddenEnding() : NormalEnding());
        }

        private IEnumerator NormalEnding()
        {
            LockPlayer(true);
            hud.Suppressed = true;
            stalker.Hold();
            Transform far = FarFrom(groundRetreats, playerBody.position);
            if (far != null) stalker.Warp(far.position);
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
                if (AudioHub.Instance != null) AudioHub.Instance.Muffle = k;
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
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.path);
#endif
        }

        #endregion

        #region 사망과 재시작

        private void OnStalkerMode(StalkerAI.Mode mode)
        {
            if (mode == StalkerAI.Mode.Chase && heartbeatAudio != null) heartbeatAudio.Boost = 0.25f;
            else if (mode == StalkerAI.Mode.Wander && heartbeatAudio != null) heartbeatAudio.Boost = 0f;
            // 쫓기는 동안 배경음을 깔고, 놓친 뒤 찾는 동안은 조금 남긴다.
            if (AudioHub.Instance != null)
                AudioHub.Instance.SetChase(mode == StalkerAI.Mode.Chase ? 1f : mode == StalkerAI.Mode.Search ? 0.45f : 0f);
        }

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
            if (AudioHub.Instance != null)
            {
                // 붙잡히면 귀가 울리고 물속처럼 멀어진다. 다시 깨어나며 돌아온다.
                AudioHub.Instance.SetChase(0f);
                AudioHub.Instance.Muffle = 1f;
                if (SoundBank.Active != null) AudioHub.Instance.Play2DFor(SoundBank.Active.Tinnitus, 0.6f, 2.6f, 2.2f);
            }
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

            Transform[] retreats = IsBasement(_checkpoint.position) ? basementRetreats : groundRetreats;
            Transform far = FarFrom(retreats, _checkpoint.position);
            stalker.Activate(far != null ? (Vector2)far.position : playerBody.position + Vector2.one * 12f, 12f);
            _floorSplitSince = Time.time;

            if (AudioHub.Instance != null) AudioHub.Instance.Muffle = 0f;
            yield return hud.Caption("", "다시", 0.6f, 0.4f);
            yield return hud.FadeTo(0f, 1.2f);
            LockPlayer(false);
            _dying = false;
        }

        #endregion

        #region 도구

        private void OnStairs(Stairs stairs) => _floorSplitSince = Time.time;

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
                yield return new WaitForSeconds(Random.Range(0.05f, 0.3f));
                StartCoroutine(Stutter(light, true));
            }
        }

        private IEnumerator FlickerOff(GameObject group)
        {
            if (group == null) yield break;
            foreach (Transform child in group.transform)
            {
                StartCoroutine(Stutter(child.gameObject, false));
                yield return new WaitForSeconds(Random.Range(0.02f, 0.12f));
            }
        }

        private IEnumerator FlickerOff(GameObject[] lights)
        {
            if (lights == null) yield break;
            foreach (GameObject light in lights)
            {
                if (light == null) continue;
                StartCoroutine(Stutter(light, false));
                yield return new WaitForSeconds(Random.Range(0.1f, 0.4f));
            }
        }

        // 형광등이 몇 번 깜빡이다가 켜지거나 꺼진다. lights가 비면 화면 전체 밝기로 대신한다.
        private IEnumerator Flicker(GameObject[] lights, int times, float delay)
        {
            yield return new WaitForSeconds(delay);
            float ambient = view != null ? view.AmbientBrightness : 0f;
            for (int i = 0; i < times; i++)
            {
                bool on = i % 2 == 1;
                if (lights != null && lights.Length > 0) SetActive(lights, on);
                else if (view != null) view.AmbientBrightness = on ? ambient : ambient * 0.35f;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.16f));
            }
            if (lights != null && lights.Length > 0) SetActive(lights, true);
            else if (view != null) view.AmbientBrightness = ambient;
        }

        private static IEnumerator Stutter(GameObject light, bool endOn)
        {
            int flashes = Random.Range(1, 4);
            for (int i = 0; i < flashes; i++)
            {
                light.SetActive(!endOn);
                yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
                light.SetActive(endOn);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.2f));
            }
            light.SetActive(endOn);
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

        // 멀고, 그 층의 계단에서 걸어서 닿을 수 있는 곳 (잠긴 문 너머에 가두지 않는다).
        // 플레이어 위치가 아니라 계단을 기준으로 삼는다. 플레이어가 잠긴 방재실 안에 있으면 어디로도 길이 없기 때문이다.
        private Transform FarFrom(Transform[] points, Vector2 from)
        {
            Transform best = null;
            float distance = -1f;
            if (points == null) return Anchor(from);
            foreach (Transform point in points)
            {
                if (point == null || !Reachable(Anchor(point.position).position, point.position)) continue;
                float d = Vector2.Distance(point.position, from) + Random.Range(0f, 4f);
                if (d <= distance) continue;
                distance = d;
                best = point;
            }
            return best != null ? best : Anchor(from);
        }

        private Transform Anchor(Vector2 position) => IsBasement(position) ? basementStairs : groundStairs;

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
