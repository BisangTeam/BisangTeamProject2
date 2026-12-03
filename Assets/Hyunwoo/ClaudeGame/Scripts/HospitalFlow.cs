using System.Collections;
using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 메인 홀 이후의 진행 (RealHyunzun_Main). 목표 HUD는 없다. 장소·소리·장치의 상태로만 알리고, 기록을 읽는 것은 진행 조건이 아니다.
    //  · 1구역(내과 병동·중정)에 들어서면 07이 병실 복도 동쪽 끝에서 깨어나 1구역을 돈다. 멀리서 문이 한 번 부딪힌다.
    //  · 07은 1구역 몫이다. 플레이어가 메인 홀로 물러나 있고, 07이 쫓거나 살피는 중이 아니고, 눈에 띄지 않으면 치워 둔다.
    //    다시 1구역에 들어서 잠깐 머물면 플레이어에게서 먼 배회 지점에서 다시 깨운다.
    //  · 잡히면 마지막 체크포인트로 돌아간다. 이미 연 문과 푼 빗장은 그대로 둔다.
    //  · 2구역으로 가는 문 둘(메인 홀 동쪽, 병실 복도 동쪽 끝)은 아직 저쪽에서 잠겨 있다. 2구역을 지을 때 여기에 단계를 더한다.
    public sealed class HospitalFlow : MonoBehaviour
    {
        public enum Stage
        {
            Hall,
            Zone1
        }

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
        [Tooltip("07이 도는 1구역 (유니티 좌표). 배회 지점도 이 안의 것만 쓴다.")]
        [SerializeField] private Rect[] zone1Area;
        [Tooltip("1구역에 처음 들어설 때 07이 깨어나는 곳 (입구에서 먼 쪽)")]
        [SerializeField] private Transform wardWake;
        [SerializeField] private Transform waypointRoot;

        [Header("밝기")]
        [Tooltip("구역마다 바라는 주변 밝기. 메인 홀에 들어선 뒤부터 플레이어가 선 구역을 따라 천천히 바꾼다.")]
        [SerializeField] private Rect[] ambientRects;
        [SerializeField] private float[] ambientLevels;

        private bool _catching;
        private float _inZoneFor;

        public Stage Current { get; private set; } = Stage.Hall;

        // 소리 크기, 07이 나오는 때, 07의 추격 값은 IntroDirector에 연결된 EventTuning 에셋에서 읽는다.
        private EventTuning T => director != null ? director.Tuning : EventTuning.Fallback;

        private void Awake()
        {
            if (monster != null) monster.Tuning = T.monster;
        }

        private void Start()
        {
            if (monster == null) return;
            monster.Caught += OnCaught;
            monster.ModeChanged += OnMonsterMode;
            monster.AllowPoint = Allowed;
            monster.gameObject.SetActive(false);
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
            if (monster == null || _catching || Current != Stage.Zone1) return;
            KeepMonsterInZone();
        }

        private void UpdateAmbient()
        {
            if (view == null || ambientRects == null || director == null || director.CurrentStage != IntroDirector.Stage.Hall) return;
            Vector2 player = playerBody.position;
            for (int i = 0; i < ambientRects.Length && i < ambientLevels.Length; i++)
            {
                if (!ambientRects[i].Contains(player)) continue;
                view.AmbientBrightness = Mathf.MoveTowards(view.AmbientBrightness, ambientLevels[i], Time.deltaTime * 0.25f);
                return;
            }
        }

        private void KeepMonsterInZone()
        {
            Vector2 player = playerBody.position;
            bool inside = Inside(zone1Area, player);
            _inZoneFor = inside ? _inZoneFor + Time.deltaTime : 0f;
            WardWake wake = T.wardWake;
            if (!monster.gameObject.activeSelf)
            {
                if (_inZoneFor > wake.rewakeAfter) monster.Activate(FarPoint(zone1Area, player, wake.rewakeDistance), wake.rewakeGrace);
                return;
            }
            if (inside) return;
            if (monster.Current is StalkerAI.Mode.Chase or StalkerAI.Mode.Investigate || monster.SeesPlayer) return;
            if (monster.DistanceToPlayer < 6f || Visible(monster.transform.position)) return;
            Park();
        }

        // 메인 홀에서 1구역 병동 입구를 지나 간호사실 앞에 서면 부른다.
        public void EnterZone1()
        {
            if (Current != Stage.Hall) return;
            Current = Stage.Zone1;
            _inZoneFor = 0f;
            if (monster == null) return;
            WardWake wake = T.wardWake;
            monster.Activate(wardWake != null ? (Vector2)wardWake.position : FarPoint(zone1Area, playerBody.position, 8f), wake.grace);
            // 멀리서 문이 한 번 부딪히는 소리. 이 층에 무언가 있다는 것만 알린다.
            if (wardWake != null) wake.doorBang.PlayAt(ProcAudio.DoorBang, wardWake.position);
        }

        #region 잡혔을 때

        private void OnCaught()
        {
            if (_catching) return;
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
            // 사물함에 들어가던 중에 잡혔어도 바로 꺼낸다. 꺼내면서 풀린 발은 다시 묶는다.
            if (hiding != null) hiding.LeaveNow();
            Lock(true);
            Transform checkpoint = director != null ? director.Checkpoint : null;
            if (checkpoint != null) Teleport(checkpoint.position, checkpoint.eulerAngles.z);

            monster.Sleep();
            monster.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.9f);
            Vector2 player = playerBody.position;
            _inZoneFor = 0f;
            if (Current == Stage.Zone1 && Inside(zone1Area, player))
                monster.Activate(FarPoint(zone1Area, player, caught.respawnDistance), caught.respawnGrace);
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

        private bool Allowed(Vector2 point) => Current != Stage.Zone1 || Inside(zone1Area, point);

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

        #endregion
    }
}
