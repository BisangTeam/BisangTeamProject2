using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 회복실 커튼 미로의 걷고 칠 수 있는 커튼 한 줄.
    //  · 천장 레일에 천 여러 폭(panels, RaycastBox2D)이 로컬 x를 따라 늘어서 있다. 걷으면 한쪽 끝으로 모여 주름진다.
    //  · 쳐 있는 동안만 막이(이 오브젝트의 BoxCollider2D, Default 층)와 시선 가림(sightBlock)이 켜진다.
    //    플레이어도 07도 쳐 있는 커튼은 지나가지 못하고(07은 돌아간다), 너머가 보이지 않는다. 소리는 그대로 넘어온다.
    //  · 걷고 치는 소리는 07도 듣는다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CurtainPull : FacingInteractable
    {
        [Tooltip("천 폭들. 쳐 있을 때 자리에서 시작한다")]
        [SerializeField] private Transform[] panels;
        [Tooltip("레일 길이 (유닛)")]
        [SerializeField, Min(0.1f)] private float length = 1f;
        [Tooltip("걷으면 천이 모이는 쪽이 로컬 +x인가")]
        [SerializeField] private bool gatherPositive = true;
        [SerializeField] private bool startOpen;
        [Tooltip("쳐 있을 때만 켜지는 시선 가림 (Ignore Raycast 층 트리거)")]
        [SerializeField] private GameObject sightBlock;
        [SerializeField, Min(0.1f)] private float speed = 2.4f;
        [SerializeField, Min(0f)] private float noise = 2.5f;

        private static AudioClip _swish;
        private static Transform _player;
        private BoxCollider2D _block;
        private Vector3[] _closed;
        private float _t;
        private bool _open;

        public bool IsOpen => _open;
        public override string Prompt => _open ? "커튼 치기" : "커튼 걷기";

        // 커튼 줄에서 플레이어와 가장 가까운 곳을 본다 (긴 커튼 어디에서든 잡을 수 있게).
        public override Vector2 FocusPoint
        {
            get
            {
                if (_player == null)
                {
                    var interactor = FindAnyObjectByType<PlayerInteractor>();
                    if (interactor != null) _player = interactor.transform;
                }
                if (_player == null) return transform.position;
                Vector2 local = transform.InverseTransformPoint(_player.position);
                float half = Mathf.Max(0f, length * 0.5f - 0.15f);
                return transform.TransformPoint(new Vector2(Mathf.Clamp(local.x, -half, half), 0f));
            }
        }

        private void Awake()
        {
            _block = GetComponent<BoxCollider2D>();
            _closed = new Vector3[panels != null ? panels.Length : 0];
            for (int i = 0; i < _closed.Length; i++)
                if (panels[i] != null) _closed[i] = panels[i].localPosition;
            _open = startOpen;
            _t = _open ? 1f : 0f;
            Apply();
        }

        public override void Interact(PlayerInteractor interactor)
        {
            _open = !_open;
            if (!_open) _block.enabled = true;
            NoiseBus.Emit(transform.position, noise);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(Swish, transform.position, 0.7f, Random.Range(0.9f, 1.1f), 12f);
        }

        private void Update()
        {
            float goal = _open ? 1f : 0f;
            if (Mathf.Approximately(_t, goal)) return;
            _t = Mathf.MoveTowards(_t, goal, Time.deltaTime * speed);
            Apply();
        }

        private void Apply()
        {
            float k = _t * _t * (3f - 2f * _t);
            int n = _closed.Length;
            float end = (gatherPositive ? 1f : -1f) * (length * 0.5f - 0.12f);
            for (int i = 0; i < n; i++)
            {
                if (panels[i] == null) continue;
                // 모인 쪽에 가까운 천부터 끝에 붙는다. 주름처럼 번갈아 비스듬히 선다.
                int rank = gatherPositive ? n - 1 - i : i;
                Vector3 gathered = new(end - Mathf.Sign(end) * rank * 0.035f, (i % 2 == 0 ? 1f : -1f) * 0.03f, 0f);
                panels[i].localPosition = Vector3.Lerp(_closed[i], gathered, k);
                panels[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 62f * k);
            }
            bool closed = _t < 0.5f;
            if (_block != null) _block.enabled = closed || !_open;
            if (sightBlock != null) sightBlock.SetActive(closed);
        }

        // 천이 레일을 스치는 소리: 거른 잡음에 고리 구르는 딸깍임 몇 개.
        private static AudioClip Swish
        {
            get
            {
                if (_swish != null) return _swish;
                const int rate = 22050;
                int count = (int)(rate * 0.55f);
                var data = new float[count];
                var rng = new System.Random(4411);
                float low = 0f, band = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)count;
                    float noiseSample = (float)(rng.NextDouble() * 2.0 - 1.0);
                    low += (noiseSample - low) * 0.18f;
                    band += (low - band) * 0.05f;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.3f)) * (1f - t * 0.5f);
                    data[i] = (low - band) * env * 0.9f;
                }
                for (int c = 0; c < 7; c++)
                {
                    int at = (int)(count * (0.05f + c * 0.11f + (float)rng.NextDouble() * 0.04f));
                    for (int j = 0; j < 90 && at + j < count; j++)
                        data[at + j] += Mathf.Sin(j * 1.9f) * Mathf.Exp(-j * 0.08f) * 0.25f;
                }
                _swish = AudioClip.Create("CurtainSwish", count, 1, rate, false);
                _swish.SetData(data, 0);
                return _swish;
            }
        }
    }
}
