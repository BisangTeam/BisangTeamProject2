using System.Collections;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 벽에 거는 액자. 인스펙터의 '그림' 칸에 사진을 넣으면 테두리와 속지를 둘러 한 장으로 합쳐 벽에 건다.
    // 게임을 빌드할 때 사진과 테두리를 미리 합친다. 실행 중에는 준비된 그림을 벽이나 바닥에 표시한다.
    // 사진 비율은 그대로 지킨다. '그림 비율에 맞춤'을 끄면 정해 둔 너비 안에 사진을 다 넣고 남는 곳을 속지로 채운다.
    //
    // '다가가면 떨어짐'을 켠 액자는 플레이어가 액자 앞쪽에서 가림 없이 가까이 오면 한 번 떨어진다.
    // 아랫단이 잠깐 흔들리고, 못이 빠져 벽을 타고 내려온 뒤, 아랫단이 복도 쪽으로 미끄러지며 그림이 위를 보게 눕는다.
    // 걸려 있을 때는 벽 장식(RaycastWallDecoration2D)으로, 떨어지는 동안과 누운 뒤에는 얇은 상자(RaycastBox2D)로 그린다.
    [RequireComponent(typeof(RaycastWallDecoration2D))]
    public sealed partial class PictureFrame : MonoBehaviour
    {
        public enum FrameStyle
        {
            [InspectorName("짙은 나무")] DarkWood,
            [InspectorName("밝은 나무")] LightWood,
            [InspectorName("금색")] Gold,
            [InspectorName("검은 테")] Black,
            [InspectorName("흰 테")] White
        }

        private enum State { Hanging, Falling, Lying }

        [Header("그림")]
        [Tooltip("액자에 넣을 사진이나 그림. 원본 비율을 지켜 속지 안에 다 들어가게 맞춘다")]
        [SerializeField] private Texture2D picture;
        [SerializeField] private FrameStyle frameStyle = FrameStyle.DarkWood;
        [Tooltip("사진 둘레의 속지 색")]
        [SerializeField] private Color matColor = new(0.85f, 0.82f, 0.74f);
        [Tooltip("0이면 깨끗하고, 클수록 사진이 누렇게 바래고 가장자리가 어두워진다")]
        [SerializeField, Range(0f, 1f)] private float age = 0.3f;
        [Tooltip("유리를 끼운 액자. 비스듬한 반사 줄이 생기고, 떨어지면 금이 간다")]
        [SerializeField] private bool glass = true;

        [Header("크기 (벽 높이 1 = 2.1m)")]
        [Tooltip("액자 전체 높이")]
        [SerializeField, Min(0.05f)] private float height = 0.32f;
        [Tooltip("켜면 너비를 사진 비율에 맞춘다. 끄면 아래 '너비'를 쓰고, 남는 곳은 속지로 채운다")]
        [SerializeField] private bool fitToPicture = true;
        [SerializeField, Min(0.05f)] private float width = 0.4f;
        [Tooltip("바닥에서 액자 아랫단까지")]
        [SerializeField, Min(0f)] private float elevation = 0.48f;
        [Tooltip("테두리 두께")]
        [SerializeField, Range(0f, 0.1f)] private float frameThickness = 0.022f;
        [Tooltip("속지 두께. 0이면 사진이 테두리에 바로 붙는다")]
        [SerializeField, Range(0f, 0.15f)] private float matThickness = 0.028f;

        [Header("다가가면 떨어짐")]
        [SerializeField] private bool dropOnApproach;
        [Tooltip("액자 앞쪽에서 이 거리 안으로 들어오면 떨어진다. 벽 뒤나 닫힌 문 너머에서는 떨어지지 않는다")]
        [SerializeField, Min(0.2f)] private float triggerDistance = 1.5f;
        [Tooltip("0보다 크면, 플레이어가 이 거리 안에서 액자를 바라보고 있을 때도 떨어진다 (떨어지는 것을 보게 한다)")]
        [SerializeField, Min(0f)] private float seenDistance;
        [Tooltip("seenDistance로 떨어질 때 액자가 시선에서 벗어나도 되는 각도 (도)")]
        [SerializeField, Range(5f, 60f)] private float seenAngle = 28f;
        [Tooltip("떨어지기 전에 흔들리는 시간(초)")]
        [SerializeField, Min(0f)] private float shakeSeconds = 0.7f;
        [Tooltip("벽을 타고 내려온 뒤 바닥에 눕기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float tipSeconds = 0.32f;
        [Tooltip("바닥에 눕는 순간 나는 소리. 비우면 합성한 소리(나무 부딪힘과 유리 깨짐)를 쓴다")]
        [SerializeField] private AudioClip landSound;
        [SerializeField, Range(0f, 1.5f)] private float landVolume = 0.8f;
        [Tooltip("떨어진 소리를 07이 듣는 반경 (유닛)")]
        [SerializeField, Min(0f)] private float landNoise = 4f;
        [Tooltip("시선을 가리는 벽 층")]
        [SerializeField] private LayerMask wallMask = 1 << 3;

        private const float Thickness = 0.012f; // 액자 두께 (유닛, 약 2.5cm)
        private const float WallGap = 0.012f; // 벽 장식이 벽에서 떨어져 있는 거리

        private RaycastWallDecoration2D _decor;
        private RaycastBox2D _body;
        [SerializeField, HideInInspector] private Texture2D _face, _lying, _edge;
        private Vector2 _size;
        private Vector2 _wallPoint;
        private Rigidbody2D _player;
        private State _state;
        private float _nextCheck;

        public Texture2D Picture => picture;
        public bool Fallen => _state != State.Hanging;
        public Vector2 Size => FrameSize(picture);

        private void Start()
        {
            _decor = GetComponent<RaycastWallDecoration2D>();
            _size = FrameSize(picture);
#if UNITY_EDITOR
            // 씬 리로드를 끈 에디터에서도 변경한 인스펙터 설정을 적용한다.
            if (_face == null) BakeArtwork();
#endif
            _decor.Configure(_face != null ? _face : picture, _size.x, _size.y, elevation);
            FindWall();
            if (!dropOnApproach) return;
            PlayerInteractor player = FindAnyObjectByType<PlayerInteractor>();
            if (player != null) _player = player.Body != null ? player.Body : player.GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            if (_state != State.Hanging || !dropOnApproach || _player == null || Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.08f;
            if (PlayerInFront()) Drop();
        }

        private Vector2 FrameSize(Texture pic)
        {
            if (!fitToPicture || pic == null || pic.height <= 0) return new Vector2(width, height);
            float border = frameThickness + matThickness;
            float innerH = Mathf.Max(0.02f, height - 2f * border);
            return new Vector2(innerH * pic.width / pic.height + 2f * border, height);
        }

        private Color32 FrameColor() => frameStyle switch
        {
            FrameStyle.DarkWood => new Color32(78, 52, 34, 255),
            FrameStyle.LightWood => new Color32(150, 112, 72, 255),
            FrameStyle.Gold => new Color32(168, 136, 64, 255),
            FrameStyle.Black => new Color32(36, 34, 34, 255),
            _ => new Color32(208, 204, 194, 255)
        };

        #region 떨어지기

        private void FindWall()
        {
            Vector2 normal = transform.up;
            _wallPoint = (Vector2)transform.position - normal * WallGap;
            RaycastHit2D hit = Physics2D.Raycast((Vector2)transform.position + normal * 0.2f, -normal, 0.5f, wallMask);
            if (hit.collider != null) _wallPoint = hit.point;
        }

        private bool PlayerInFront()
        {
            Vector2 at = transform.position;
            Vector2 player = _player.position;
            Vector2 to = player - at;
            float reach = Mathf.Max(triggerDistance, seenDistance);
            if (to.sqrMagnitude > reach * reach) return false;
            if (Vector2.Dot(to, transform.up) < 0.05f) return false;
            if (to.sqrMagnitude > triggerDistance * triggerDistance)
            {
                // 멀리서는 플레이어가 액자 쪽을 보고 있을 때만 떨어진다.
                Vector2 forward = Quaternion.Euler(0f, 0f, _player.rotation) * Vector2.up;
                if (Vector2.Angle(forward, -to) > seenAngle) return false;
            }
            return !Physics2D.Linecast(player, at + (Vector2)transform.up * 0.04f, wallMask);
        }

        // 떨어뜨린다. 연출에서 직접 부를 수도 있다.
        public void Drop()
        {
            if (_state != State.Hanging || !Application.isPlaying) return;
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            _state = State.Falling;
            Vector2 normal = transform.up;
            Vector2 at = transform.position;

            // 1. 아랫단이 좌우로 흔들린다. 못에 걸린 테가 벽을 두어 번 두드린다.
            float t = 0f;
            int taps = 0;
            while (t < shakeSeconds)
            {
                float k = t / Mathf.Max(0.01f, shakeSeconds);
                _decor.SetSway(_size.x * (0.025f + 0.05f * k), 5.5f + 3f * k);
                if (taps < 3 && t >= taps * shakeSeconds / 3f)
                {
                    taps++;
                    Play(ProcAudio.Knock, at, 0.16f + 0.05f * taps, Random.Range(1.7f, 1.95f));
                }
                t += Time.deltaTime;
                yield return null;
            }
            _decor.SetSway(0f, 0f);

            // 2. 못이 빠진다. 벽을 타고 그대로 내려온다.
            _decor.enabled = false;
            _body = MakeBody();
            const float gravity = 9.8f / 2.1f; // 유닛/초²
            Play(ProcAudio.Creak, at, 0.25f, 2.1f);
            for (float fall = 0f; 0.5f * gravity * fall * fall < elevation; fall += Time.deltaTime)
            {
                SetBody(0f, elevation - 0.5f * gravity * fall * fall);
                yield return null;
            }
            SetBody(0f, 0f);
            Play(ProcAudio.Knock, at, 0.5f, 1.35f);

            // 3. 윗단은 벽을 따라 내려오고 아랫단은 복도 쪽으로 빠지며 눕는다.
            t = 0f;
            while (t < tipSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / tipSeconds);
                SetBody(k * k * 90f, 0f);
                yield return null;
            }
            SetBody(90f, 0f);
            _state = State.Lying;

            Vector2 rest = _wallPoint + normal * (0.003f + _size.y * 0.5f);
            if (landSound != null) Play(landSound, rest, landVolume, Random.Range(0.95f, 1.05f));
            else
            {
                Play(ProcAudio.Slam, rest, 0.55f * landVolume, 1.4f);
                if (glass) Play(ProcAudio.LightPop, rest, 0.6f * landVolume, Random.Range(1.1f, 1.25f));
            }
            NoiseBus.Emit(rest, landNoise);
        }

        private RaycastBox2D MakeBody()
        {
            var go = new GameObject("Frame (떨어짐)");
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.identity;
            return go.AddComponent<RaycastBox2D>();
        }

        // angle: 0이면 벽에 붙어 선 모양, 90이면 그림이 위를 보고 누운 모양. 그 사이는 기울어진 판을 감싸는 상자로 그린다.
        private void SetBody(float angle, float bottom)
        {
            Vector2 normal = transform.up;
            float rad = angle * Mathf.Deg2Rad;
            float depth = Mathf.Max(Thickness, _size.y * Mathf.Sin(rad));
            float tall = Mathf.Max(Thickness, _size.y * Mathf.Cos(rad));
            bool lying = angle >= 89.9f;
            _body.transform.position = _wallPoint + normal * (0.003f + depth * 0.5f);
            _body.Configure(new Vector2(_size.x, depth), bottom, tall, FrameColor(),
                lying ? _edge : _face, _edge, _edge, angle > 0f ? _lying : _edge, true);
        }

        private static void Play(AudioClip clip, Vector2 at, float volume, float pitch)
        {
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(clip, at, volume, pitch, 14f);
        }

        #endregion

    }
}
