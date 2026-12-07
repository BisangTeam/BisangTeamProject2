using System.Collections;
using System.Collections.Generic;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 메인 홀 이후의 진행 (RealHyunzun_Main). 목표 HUD는 없다. 장소·소리·장치의 상태로만 알리고, 기록을 읽는 것은 진행 조건이 아니다.
    //  · 07은 JUN의 Enemy 1 프리팹이다. 움직임(MonsterFSM)과 잡는 장면(MonsterCapture)은 JUN의 것을 그대로 쓰고,
    //    여기서는 언제 어디에 나오는지와 1구역 밖으로 나가지 않게 하는 것만 맡는다.
    //  · 1구역(내과 병동·중정)에 들어서면 07이 꺾인 복도 끝(2구역 문 앞)에서 깨어나 1구역을 돈다. 멀리서 문이 한 번 부딪힌다.
    //  · 07은 1구역 몫이다. 플레이어가 메인 홀로 물러나 있고, 07이 쫓는 중이 아니고, 눈에 띄지 않으면 치워 둔다.
    //    다시 1구역에 들어서 잠깐 머물면 플레이어에게서 먼 배회 지점에서 다시 깨운다.
    //  · 잡히면 MonsterCapture가 마지막 체크포인트로 돌려보낸다. 화면이 검은 사이 07을 멀리 옮겨 둔다. 이미 연 문과 푼 빗장은 그대로다.
    //  · 2구역(중앙진료부)은 처음에는 조용하다. 중앙 수술 관제실에 처음 들어서면(WakeZone2) 07이 회복실 쪽에서 깨어나
    //    그때부터 2구역을 돈다. 07은 플레이어가 있는 구역(1구역 또는 2구역) 하나만 돈다. 다른 구역으로 넘어가면
    //    쫓는 중이 아니고 눈에 띄지 않을 때 치워 두었다가, 새 구역에 잠깐 머물면 그 구역의 먼 배회 지점에서 다시 깨운다.
    //  · 증축 구역 안쪽(엘리베이터 홀)은 zone2Area에 넣지 않았다. 첫 추격(엘리베이터)과 지하 마지막 추격은 UndergroundFlow가
    //    BeginScriptedChase로 연다. 그동안은 치우기·다시 깨우기를 멈추고, 잡히면 ScriptedRespawn으로 알린다.
    //  · 07의 세기(속도, 노려보는 시간, 놓친 뒤 따라오는 시간)는 구역마다 EventTuning에서 읽는다. 1구역이 2구역보다 조금 쉽다.
    public sealed class HospitalFlow : MonoBehaviour
    {
        public enum Stage
        {
            Hall,
            Zone1,
            Zone2,
            Zone3
        }

        [Header("플레이어")]
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField] private IntroDirector director;
        [SerializeField] private LayerMask wallMask;

        [Header("07 (JUN의 Enemy 1 프리팹)")]
        [SerializeField] private MonsterFSM monster;
        [SerializeField] private MonsterCapture capture;
        [SerializeField] private MonsterSounds sounds;
        [Tooltip("07이 도는 1구역 (유니티 좌표). 07은 이 안의 칸으로만 다니고, 깨어나는 자리도 이 안의 배회 지점에서 고른다.")]
        [SerializeField] private Rect[] zone1Area;
        [Tooltip("1구역에 처음 들어설 때 07이 깨어나는 곳 (입구에서 먼 쪽)")]
        [SerializeField] private Transform wardWake;
        [SerializeField] private Transform waypointRoot;
        [Tooltip("07이 도는 2구역 (유니티 좌표). 엘리베이터 홀은 뺀다")]
        [SerializeField] private Rect[] zone2Area;
        [Tooltip("2구역에서 07이 처음 깨어나는 곳")]
        [SerializeField] private Transform zone2Wake;

        [Header("밝기")]
        [Tooltip("구역마다 바라는 주변 밝기. 메인 홀에 들어선 뒤부터 플레이어가 선 구역을 따라 천천히 바꾼다.")]
        [SerializeField] private Rect[] ambientRects;
        [SerializeField] private float[] ambientLevels;

        private float _inZoneFor;
        private float _music;
        private Rect[] _area;
        private Rect[] _lastHere;
        private ScriptedChase _scripted;
        private Vector2 _scriptedFrom;
        private bool _parkWhenFree;

        // 연출 추격 중 잡혀서 체크포인트로 돌아갔다 (화면이 검은 사이). 07은 처음 나온 자리에 가만히 서 있다.
        public event System.Action ScriptedRespawn;
        public bool InScriptedChase => _scripted != null;
        public MonsterFSM Monster => monster;

        public Stage Current { get; private set; } = Stage.Hall;

        // 소리 크기, 07이 나오는 때는 IntroDirector에 연결된 EventTuning 에셋에서 읽는다.
        private EventTuning T => director != null ? director.Tuning : EventTuning.Fallback;

        public bool Capturing => capture != null && capture.Capturing;
        // 연출 동안 07의 상태와 상관없이 추격 음악을 깐다 (엘리베이터 첫 추격).
        public bool ForceChaseMusic { get; set; }
        private bool Hunting => monster.isActiveAndEnabled &&
                                monster.Hunting;

        private void Awake()
        {
            if (sounds != null) sounds.Tuning = T.enemySounds;
            if (monster != null && monster.TryGetComponent(out MonsterPresence presence)) presence.Tuning = T.presence;
        }

        private void Start()
        {
            if (monster == null) return;
            _area = zone1Area;
            monster.AllowPoint = point => Inside(_area, point);
            if (capture != null) capture.Respawned += OnRespawned;
            monster.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (capture != null) capture.Respawned -= OnRespawned;
        }

        private void Update()
        {
            UpdateAmbient();
            EnterZone1ByVent();
            if (monster == null || Current == Stage.Hall || Capturing) return;
            if (_parkWhenFree)
            {
                _parkWhenFree = false;
                if (_scripted == null) Park();
            }
            UpdateChaseMusic();
            if (_scripted != null || Current == Stage.Zone3) return;
            KeepMonsterInZone();
        }

        // 연출 동안 바탕 밝기를 잠시 붙잡는다 (B2 수용 구역이 정전되는 순간, 히든 엔딩). 음수면 놓는다.
        private float _ambientHold = -1f;
        private float _ambientHoldSpeed = 1f;

        public void HoldAmbient(float level, float perSecond = 1f)
        {
            _ambientHold = level;
            _ambientHoldSpeed = Mathf.Max(0.01f, perSecond);
        }

        private void UpdateAmbient()
        {
            if (view != null && _ambientHold >= 0f)
            {
                view.AmbientBrightness = Mathf.MoveTowards(view.AmbientBrightness, _ambientHold, Time.deltaTime * _ambientHoldSpeed);
                return;
            }
            if (view == null || ambientRects == null || director == null || director.CurrentStage != IntroDirector.Stage.Hall) return;
            Vector2 player = playerBody.position;
            for (int i = 0; i < ambientRects.Length && i < ambientLevels.Length; i++)
            {
                if (!ambientRects[i].Contains(player)) continue;
                view.AmbientBrightness = Mathf.MoveTowards(view.AmbientBrightness, ambientLevels[i], Time.deltaTime * 0.25f);
                return;
            }
        }

        // 07은 플레이어가 선 구역 하나만 돈다. 2구역은 관제실에서 깨어난 뒤부터 센다.
        private Rect[] PlayerArea(Vector2 player)
        {
            if (Inside(zone1Area, player)) return zone1Area;
            if (Current == Stage.Zone2 && Inside(zone2Area, player)) return zone2Area;
            return null;
        }

        private void KeepMonsterInZone()
        {
            Vector2 player = playerBody.position;
            Rect[] here = PlayerArea(player);
            _inZoneFor = here != null && here == _lastHere ? _inZoneFor + Time.deltaTime : 0f;
            _lastHere = here;
            WardWake wake = T.wardWake;
            if (!monster.gameObject.activeSelf)
            {
                if (here == null || _inZoneFor <= wake.rewakeAfter) return;
                _area = here;
                Wake(FarPoint(_area, player, wake.rewakeDistance), wake.rewakeGrace);
                return;
            }
            if (Inside(_area, player) || Hunting) return;
            if (Vector2.Distance(monster.transform.position, player) < 6f || Visible(monster.transform.position)) return;
            Park();
        }

        // 환풍구를 타고 1구역으로 넘어와 방으로 내려오면 입구 트리거를 밟지 않는다. 내려온 자리가 1구역이면 들어온 것으로 친다.
        private void EnterZone1ByVent()
        {
            if (Current != Stage.Hall || VentCrawler.Inside || playerBody == null) return;
            if (director != null && director.CurrentStage != IntroDirector.Stage.Hall) return;
            if (Inside(zone1Area, playerBody.position)) EnterZone1();
        }

        // 메인 홀에서 1구역 병동 입구를 지나 간호사실 앞에 서면 부른다.
        public void EnterZone1()
        {
            if (Current != Stage.Hall) return;
            Current = Stage.Zone1;
            _inZoneFor = 0f;
            if (monster == null) return;
            _area = zone1Area;
            WardWake wake = T.wardWake;
            Wake(wardWake != null ? (Vector2)wardWake.position : FarPoint(zone1Area, playerBody.position, 8f), wake.grace);
            // 멀리서 문이 한 번 부딪히는 소리. 이 층에 무언가 있다는 것만 알린다.
            if (wardWake != null) wake.doorBang.PlayAt(ProcAudio.DoorBang, wardWake.position);
        }

        // 2구역 중앙 수술 관제실에 처음 들어서면 부른다. 회복실 너머에서 무언가 넘어지는 소리가 나고, 그때부터 07이 2구역을 돈다.
        // 07이 1구역에서 쫓던 중이었으면 그대로 두고, 다음에 치워졌다가 2구역에서 깨어난다.
        public void WakeZone2()
        {
            if (Current >= Stage.Zone2) return;
            Current = Stage.Zone2;
            _inZoneFor = 0f;
            if (monster == null || Capturing) return;
            if (monster.gameObject.activeSelf && Hunting) return;
            _area = zone2Area;
            WardWake wake = T.wardWake;
            Vector2 at = zone2Wake != null ? (Vector2)zone2Wake.position : FarPoint(zone2Area, playerBody.position, 8f);
            Wake(at, wake.grace);
            wake.doorBang.PlayAt(ProcAudio.DoorBang, at);
        }

        private void Wake(Vector2 at, float grace)
        {
            monster.gameObject.SetActive(true);
            ApplyZonePressure();
            monster.Place(at, grace);
        }

        // 1구역은 2구역보다 아주 조금 쉽다 (EventTuning 07 추격 난이도).
        private void ApplyZonePressure()
        {
            if (monster == null || _scripted != null) return;
            monster.ApplyPressure(_area == zone2Area ? T.zone2Chase : T.zone1Chase);
        }

        #region 연출 추격

        // 07을 from에 세우고 area 안에서만 쫓게 한다. chase.stare만큼 노려본 뒤 달려든다. 놓쳐도 trackSeconds 동안은 어디 있는지 안다.
        public void BeginScriptedChase(ScriptedChase chase, Rect[] area, Vector2 from, bool loud = true, bool hunt = true)
        {
            if (monster == null || chase == null) return;
            _scripted = chase;
            _scriptedFrom = from;
            _parkWhenFree = false;
            if (area != null) _area = area;
            monster.gameObject.SetActive(true);
            monster.ApplyPressure(chase.pressure);
            monster.Place(from, 0f);
            if (loud) chase.burst.PlayAt(ProcAudio.DoorBang, from);
            if (hunt) StartCoroutine(HuntNextFrame(chase.stare));
        }

        // 켠 바로 그 프레임에는 07의 Start가 아직 돌지 않았다. 한 프레임 뒤에 달려들게 한다.
        private IEnumerator HuntNextFrame(float stare)
        {
            yield return null;
            if (_scripted != null && monster.isActiveAndEnabled) monster.Hunt(stare);
        }

        // 추격을 끝낸다. park면 07을 치운다 (잡는 장면 중이면 끝난 뒤에).
        public void EndScriptedChase(bool park)
        {
            _scripted = null;
            SetMusic(0f);
            if (!park || monster == null) return;
            if (Capturing) _parkWhenFree = true;
            else Park();
        }

        // 지하에 내려가면 1·2구역 규칙을 멈춘다. 07은 연출 추격 때만 나온다.
        public void EnterZone3()
        {
            Current = Stage.Zone3;
            if (_scripted == null && monster != null && monster.gameObject.activeSelf && !Capturing) Park();
        }

        #endregion

        // 잡히는 장면 중 화면이 검고, 플레이어는 이미 체크포인트에 있다. 07을 플레이어에게서 먼 배회 지점으로 옮긴다.
        // 07에 붙은 MonsterCapture가 아직 장면을 돌리는 중이라 끄지는 않는다. 홀로 돌아왔으면 장면이 끝난 뒤 KeepMonsterInZone이 치운다.
        private void OnRespawned()
        {
            _inZoneFor = 0f;
            SetMusic(0f);
            if (_scripted != null)
            {
                // 연출 추격: 07은 처음 나온 자리로 돌아가 가만히 선다. 언제 다시 나올지는 UndergroundFlow가 정한다.
                // Place만으로는 쫓지 않을 뿐 배회는 한다. Hold로 그 자리에 세워 두고, 다시 나올 때 Hunt가 푼다.
                monster.Place(_scriptedFrom, 9999f);
                monster.Hold(9999f);
                ScriptedRespawn?.Invoke();
                return;
            }
            if (Current == Stage.Zone3)
            {
                _parkWhenFree = true;
                return;
            }
            Caught caught = T.caught;
            Rect[] here = PlayerArea(playerBody.position);
            if (here != null) _area = here;
            ApplyZonePressure();
            monster.Place(FarPoint(_area, playerBody.position, caught.respawnDistance), caught.respawnGrace);
        }

        #region 도구

        // 쫓길 때는 추격 음악, 놓친 자리를 뒤질 때는 낮게. 등 뒤로 다가오는 동안은 음악 없이 발소리만 들린다.
        private void UpdateChaseMusic()
        {
            float level = 0f;
            if (monster.isActiveAndEnabled)
            {
                if (monster.Hunting) level = T.chaseMusic.chase;
                else if (monster.CurrentState == MonsterFSM.State.Search) level = T.chaseMusic.search;
            }
            if (ForceChaseMusic) level = Mathf.Max(level, T.chaseMusic.chase);
            SetMusic(level);
        }

        private void SetMusic(float level)
        {
            if (Mathf.Approximately(_music, level)) return;
            _music = level;
            if (AudioHub.Instance != null) AudioHub.Instance.SetChase(level);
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
            monster.gameObject.SetActive(false);
            SetMusic(0f);
        }

        #endregion
    }
}
