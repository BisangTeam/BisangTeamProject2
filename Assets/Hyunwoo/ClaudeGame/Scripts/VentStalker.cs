using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 환풍구 안의 플레이어와 아래층의 07. Left/Enemy에 붙는다.
    //  · 덕트 안의 플레이어는 07 눈에 보이지 않고, 기어가는 소리도 들리지 않는다 (2026-12-04, 환풍구에 오르면 따라오지 못한다).
    //  · 쫓기다 들어갔으면 07은 들어간 구멍까지 와서 잠깐 뒤지다가 물러난다 (TemporaryMonsterAI.LoseTrail).
    //  · 그 사이 07이 바로 아래에 오면 걸음을 멈추고 고개를 갸웃한다 (JUN의 Notice 몸짓). 아주 가까우면 천장을 긁는다.
    //  · 철창 너머를 내다보는 동안 07이 철창 바로 앞에 오면 멈춰 서서 고개를 갸웃하고, 그래도 계속 보고 있으면 철창을 내리친다.
    // 07의 모습은 JUN의 EnemyVisual(8방향 걷기·멈춤·알아챔 그림)이 그린다. 여기서는 알아챔 몸짓만 켜고 끈다.
    [DefaultExecutionOrder(40)]
    public sealed class VentStalker : MonoBehaviour
    {
        [SerializeField] private TemporaryMonsterAI ai;
        [SerializeField] private EnemyVisual visual;
        [SerializeField] private VentCrawler crawler;

        [Header("올려다보기")]
        [Tooltip("소리를 들은 07이 이 거리 안이면 멈춰 서서 위를 의심한다")]
        [SerializeField, Min(0.2f)] private float lookUpRange = 2.4f;
        [Tooltip("소리를 듣고 이만큼 동안은 위를 의심한다 (초)")]
        [SerializeField, Min(0f)] private float suspicion = 7f;
        [SerializeField, Min(0.1f)] private float scratchRange = 0.75f;
        [Tooltip("쫓기다 환풍구로 들어가면 07이 그 구멍 앞을 뒤지는 시간 (초). 그다음에는 포기하고 멀리 물러난다")]
        [SerializeField, Min(1f)] private float lostTrailSearch = 5f;

        [Header("철창 너머로 내다볼 때")]
        [Tooltip("07이 철창 앞 이만큼 안에 오면 멈춰 선다")]
        [SerializeField, Min(0.2f)] private float barsNotice = 1.3f;
        [Tooltip("멈춰 선 07 앞에서 이만큼 더 내다보면 07이 철창을 내리친다 (초)")]
        [SerializeField, Min(0.1f)] private float barsPatience = 1.6f;

        private float _heardAt = float.NegativeInfinity, _nextScratch, _barsClose;
        private bool _noticing;

        private void Awake()
        {
            if (ai == null) ai = GetComponent<TemporaryMonsterAI>();
            if (visual == null) visual = GetComponentInChildren<EnemyVisual>(true);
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
            Notice(false);
        }

        private void OnNoise(Vector2 at, float radius)
        {
            if (!VentCrawler.Inside || ai == null) return;
            if (Vector2.Distance(transform.position, at) <= radius * 1.3f) _heardAt = Time.time;
        }

        private void OnEntered(VentMouth mouth)
        {
            if (ai == null || !ai.isActiveAndEnabled) return;
            // 쫓기거나 노려보던 중에 들어갔다면 들어가는 것을 본 것이다. 그래도 덕트로는 따라오지 못한다:
            // 들어간 구멍 앞까지 와서 천장을 올려다보며 잠깐 뒤지다가 물러난다.
            bool seen = ai.Hunting || ai.CurrentState == TemporaryMonsterAI.State.Stalk || ai.SeesPlayer;
            if (seen) _heardAt = Time.time;
            if (seen || ai.CurrentState is TemporaryMonsterAI.State.Search or TemporaryMonsterAI.State.Investigate)
                ai.LoseTrail(mouth.RoomPoint, lostTrailSearch);
        }

        private void Update()
        {
            if (ai == null || !ai.isActiveAndEnabled || crawler == null) return;
            float now = Time.time, dt = Time.deltaTime;
            bool inside = VentCrawler.Inside && !crawler.Busy;
            if (!inside)
            {
                _barsClose = 0f;
                Notice(false);
                return;
            }

            Vector2 me = transform.position;
            if (crawler.Peeking)
            {
                WatchBars(crawler.PeekingAt, me, now, dt);
                return;
            }
            _barsClose = 0f;

            Vector2 player = crawler.Position;
            float flat = Vector2.Distance(me, player);
            bool alert = now - _heardAt < suspicion || ai.CurrentState is TemporaryMonsterAI.State.Search
                or TemporaryMonsterAI.State.Investigate;

            if (alert && flat < lookUpRange)
            {
                // 바로 밑이면 멈춰 서서 고개를 갸웃하며 듣는다
                if (flat < 1.1f)
                {
                    ai.Hold(0.4f);
                    Notice(true);
                }
                else Notice(false);
                if (flat < scratchRange && now >= _nextScratch)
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
            else Notice(false);
        }

        // 철창 너머를 내다보는 동안. 07이 철창 바로 앞에 머물면 멈춰 서서 갸웃하다가 철창을 내리친다.
        private void WatchBars(VentMouth bars, Vector2 me, float now, float dt)
        {
            if (bars == null) return;
            float d = Vector2.Distance(me, bars.RoomPoint);
            _barsClose = d < barsNotice ? _barsClose + dt : Mathf.Max(0f, _barsClose - dt * 2f);
            if (_barsClose <= 0.25f)
            {
                Notice(false);
                return;
            }
            ai.Hold(0.3f);
            Notice(true);
            if (_barsClose < barsPatience) return;

            _barsClose = 0f;
            _heardAt = now;
            NoiseBus.Emit(bars.RoomPoint, 3f);
            crawler.ShoveFromBars();
            ai.Hold(1.2f);
        }

        // JUN의 알아챔 몸짓. 07이 스스로 Notice 상태일 때는 건드리지 않는다.
        private void Notice(bool on)
        {
            if (on == _noticing) return;
            _noticing = on;
            if (visual == null) return;
            if (on) visual.SetNoticing(true);
            else if (ai == null || ai.CurrentState != TemporaryMonsterAI.State.Notice) visual.SetNoticing(false);
        }
    }
}
