using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 환풍구 안의 플레이어를 07이 아래층에서 쫓는다. Left/Enemy에 붙는다.
    //  · 덕트 안의 플레이어는 07 눈에 보이지 않는다 (TemporaryMonsterAI.Concealed). 기어가는 소리(NoiseBus)로만 찾아온다.
    //  · 소리를 듣고 온 07이 바로 아래에 오면 걸음을 멈추고 고개를 젖혀 천장을 올려다본다. 아주 가까우면 팔을 뻗어 천장을 긁는다.
    //  · 플레이어가 철망 위(또는 바로 옆)에 있는데 07이 그 철망 밑에 서면, 팔을 뻗어 철망을 뜯고 끌어내린다 (잡힘).
    //  · 07이 보는 앞에서 환기구로 들어가면, 07이 그 구멍으로 달려와 팔을 쑤셔 넣는다. 그때 아직 입구 근처에 있으면 끌려 나온다.
    [DefaultExecutionOrder(40)]
    public sealed class VentStalker : MonoBehaviour
    {
        [SerializeField] private TemporaryMonsterAI ai;
        [SerializeField] private MonsterModel3D model;
        [SerializeField] private MonsterCapture capture;
        [SerializeField] private VentCrawler crawler;

        [Header("올려다보기")]
        [Tooltip("소리를 들은 07이 이 거리 안이면 천장을 올려다본다")]
        [SerializeField, Min(0.2f)] private float lookUpRange = 2.4f;
        [Tooltip("소리를 듣고 이만큼 동안은 위를 의심한다 (초)")]
        [SerializeField, Min(0f)] private float suspicion = 7f;
        [SerializeField, Min(0.1f)] private float scratchRange = 0.75f;

        [Header("철망 뜯기")]
        [Tooltip("플레이어가 철망 가운데에서 이만큼 안에 있으면 잡을 수 있다")]
        [SerializeField, Min(0.1f)] private float overGrate = 0.42f;
        [Tooltip("07이 철망 밑 이만큼 안에 서야 팔이 닿는다")]
        [SerializeField, Min(0.1f)] private float underGrate = 0.6f;
        [Tooltip("팔을 뻗어 철망을 움켜쥐기까지 (초). 이 사이에 벗어나면 놓친다")]
        [SerializeField, Min(0.1f)] private float windup = 1.0f;
        [Tooltip("끌어내린 플레이어가 07에서 철망 쪽으로 이만큼 떨어진 바닥에 떨어진다")]
        [SerializeField, Min(0.1f)] private float landStep = 0.4f;
        private const float LandRadius = 0.18f;

        [Header("환기구에 팔 넣기")]
        [SerializeField, Min(0.1f)] private float mouthReach = 0.8f;
        [Tooltip("플레이어가 덕트 쪽 구멍에서 이만큼 안에 있으면 끌려 나온다")]
        [SerializeField, Min(0.1f)] private float mouthGrab = 0.9f;
        [Tooltip("보는 앞에서 들어간 뒤 이만큼 동안은 그 구멍을 노린다 (초)")]
        [SerializeField, Min(0f)] private float mouthMemory = 12f;

        private float _heardAt = float.NegativeInfinity, _nextScratch, _reach, _grabStarted;
        private Vector2 _grabAt;
        private bool _grabbing, _grabMouth;
        private VentMouth _sawEnter;

        private void Awake()
        {
            if (ai == null) ai = GetComponent<TemporaryMonsterAI>();
            if (capture == null) capture = GetComponent<MonsterCapture>();
            if (model == null) model = GetComponentInChildren<MonsterModel3D>(true);
            if (ai != null) ai.Concealed = () => VentCrawler.Inside;
        }

        private void OnEnable()
        {
            NoiseBus.Heard += OnNoise;
            if (crawler != null) crawler.Entered += OnEntered;
        }

        private void OnDisable()
        {
            NoiseBus.Heard -= OnNoise;
            if (crawler != null) crawler.Entered -= OnEntered;
            _grabbing = false;
            _reach = 0f;
            if (model != null)
            {
                model.GazeTarget = null;
                model.ReachUp = 0f;
            }
        }

        private void OnNoise(Vector2 at, float radius)
        {
            if (!VentCrawler.Inside || ai == null) return;
            if (Vector2.Distance(transform.position, at) <= radius * 1.3f) _heardAt = Time.time;
        }

        private void OnEntered(VentMouth mouth)
        {
            // 쫓기거나 노려보던 중에 들어갔다면 들어가는 것을 본 것이다.
            bool seen = ai != null && ai.isActiveAndEnabled &&
                        (ai.Hunting || ai.CurrentState == TemporaryMonsterAI.State.Stalk || ai.SeesPlayer);
            _sawEnter = seen ? mouth : null;
            if (seen) _heardAt = Time.time;
        }

        private void Update()
        {
            if (ai == null || !ai.isActiveAndEnabled || crawler == null || model == null) return;
            float now = Time.time, dt = Time.deltaTime;
            bool inside = VentCrawler.Inside && !crawler.Busy;
            if (!inside)
            {
                _grabbing = false;
                if (!VentCrawler.Inside) _sawEnter = null;
                Relax(dt);
                return;
            }

            VentNetwork network = crawler.Network;
            Vector2 me = transform.position, player = crawler.Position;
            float flat = Vector2.Distance(me, player);
            bool alert = now - _heardAt < suspicion || ai.CurrentState is TemporaryMonsterAI.State.Search
                or TemporaryMonsterAI.State.Investigate;
            float ceiling = network != null ? network.FloorHeight + 0.12f : 1.15f;

            if (_grabbing)
            {
                Grab(now, dt, player);
                return;
            }

            // 보는 앞에서 들어간 구멍에 팔을 넣는다.
            if (_sawEnter != null && now - crawler.EnteredAt < mouthMemory &&
                Vector2.Distance(me, _sawEnter.RoomPoint) < mouthReach)
            {
                StartGrab(_sawEnter.RoomPoint, true, now);
                return;
            }

            // 철망 위의 플레이어
            if (alert && network != null && network.NearestGrate(player, overGrate, out Vector2 grate) &&
                Vector2.Distance(me, grate) < underGrate)
            {
                StartGrab(grate, false, now);
                return;
            }

            if (alert && flat < lookUpRange)
            {
                model.GazeTarget = new Vector3(player.x, player.y, ceiling);
                // 바로 밑이면 멈춰 서서 듣는다
                if (flat < 1.1f) ai.Hold(0.4f);
                float want = flat < scratchRange ? 0.55f + 0.1f * Mathf.Sin(now * 6f) : 0f;
                _reach = Mathf.MoveTowards(_reach, want, dt * 1.5f);
                if (want > 0f && now >= _nextScratch)
                {
                    // 천장 너머에서 손톱이 긁는다
                    _nextScratch = now + Random.Range(0.6f, 1.3f);
                    if (AudioHub.Instance != null)
                    {
                        AudioHub.Instance.PlayAt(ProcAudio.Rattle, player, 0.35f, Random.Range(1.6f, 2f), 6f);
                        AudioHub.Instance.PlayAt(ProcAudio.Knock, player, 0.3f, Random.Range(0.6f, 0.8f), 6f);
                    }
                }
            }
            else
            {
                model.GazeTarget = null;
                _reach = Mathf.MoveTowards(_reach, 0f, dt * 1.2f);
            }
            model.ReachUp = _reach;
        }

        private void StartGrab(Vector2 at, bool mouth, float now)
        {
            _grabbing = true;
            _grabMouth = mouth;
            _grabAt = at;
            _grabStarted = now;
            ai.Hold(windup + 0.6f);
            if (AudioHub.Instance != null)
                AudioHub.Instance.PlayAt(mouth ? ProcAudio.GrillePry : ProcAudio.Rattle, at, 0.9f, mouth ? 1.25f : 0.9f, 10f);
        }

        private void Grab(float now, float dt, Vector2 player)
        {
            float k = Mathf.Clamp01((now - _grabStarted) / windup);
            float ceiling = crawler.Network != null ? crawler.Network.FloorHeight : 1.05f;
            model.GazeTarget = new Vector3(_grabAt.x, _grabAt.y, _grabMouth ? 0.15f : ceiling);
            _reach = _grabMouth ? Mathf.MoveTowards(_reach, 0f, dt * 2f) : Mathf.Lerp(0.6f, 1f, k);
            model.ReachUp = _reach;
            ai.Hold(0.3f);
            if (k < 1f) return;

            _grabbing = false;
            Vector2 holeAt = _grabMouth && _sawEnter != null ? _sawEnter.VentPoint : _grabAt;
            float reach = _grabMouth ? mouthGrab : overGrate + 0.08f;
            if (Vector2.Distance(player, holeAt) > reach)
            {
                // 놓쳤다. 철망을 한 번 거칠게 흔들고 귀를 기울인다.
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Rattle, _grabAt, 0.8f, 0.75f, 10f);
                if (_grabMouth) _sawEnter = null;
                _heardAt = now;
                return;
            }

            // 끌어내린다. 07 바로 앞(철망 쪽으로 한 걸음)에 07을 마주 보고 떨어진다.
            // 철망 바로 밑은 카운터나 침대 위일 수 있어서, 07이 서 있는 빈 바닥에서 잰다.
            Vector2 me = transform.position;
            Vector2 land = FreeLanding(me, _grabAt);
            Vector2 toMonster = me - land;
            float facing = toMonster.sqrMagnitude > 0.0001f ? Mathf.Atan2(toMonster.y, toMonster.x) * Mathf.Rad2Deg - 90f : 0f;
            if (_grabMouth && _sawEnter != null)
            {
                land = _sawEnter.RoomPoint;
                facing = _sawEnter.RoomFacing;
            }
            _sawEnter = null;
            crawler.PullDown(land, facing, () =>
            {
                if (capture != null) capture.TryCapture();
            });
        }

        // 07 둘레 한 걸음에서 가구·벽에 안 걸리는 자리. 철망 쪽부터 양옆으로 돌려 본다.
        private Vector2 FreeLanding(Vector2 me, Vector2 grate)
        {
            Vector2 toGrate = grate - me;
            Vector2 dir = toGrate.sqrMagnitude > 0.0001f ? toGrate.normalized : Vector2.up;
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + 1) / 2 * 45f * (i % 2 == 0 ? 1f : -1f);
                Vector2 at = me + (Vector2)(Quaternion.Euler(0f, 0f, angle) * dir) * landStep;
                if (Clear(at)) return at;
            }
            return me + dir * landStep;
        }

        private bool Clear(Vector2 at)
        {
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(at, LandRadius))
            {
                if (hit.isTrigger || hit.transform.IsChildOf(ai.transform)) continue;
                if (hit.attachedRigidbody != null && hit.attachedRigidbody.transform.IsChildOf(crawler.transform)) continue;
                return false;
            }
            return true;
        }

        private void Relax(float dt)
        {
            _reach = Mathf.MoveTowards(_reach, 0f, dt * 1.5f);
            if (model == null) return;
            model.ReachUp = _reach;
            if (_reach <= 0f) model.GazeTarget = null;
        }
    }
}
