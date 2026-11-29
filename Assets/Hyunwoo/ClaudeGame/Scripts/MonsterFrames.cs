using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 07의 빌보드 프레임을 바꾼다. 자식마다 RaycastSprite2D가 하나씩 있고 하나만 켠다.
    // 0: 서 있음, 1: 걸음, 2: 경련
    public sealed class MonsterFrames : MonoBehaviour
    {
        [SerializeField] private GameObject[] frames;
        [SerializeField, Min(0.05f)] private float strideLength = 0.45f;
        [SerializeField] private Vector2 twitchEvery = new(1.2f, 4.5f);

        private Vector3 _last;
        private float _travel;
        private float _twitchUntil;
        private float _nextTwitch;
        private int _shown = -1;

        private void OnEnable()
        {
            _last = transform.position;
            _nextTwitch = Time.time + Random.Range(twitchEvery.x, twitchEvery.y);
            Show(0);
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            float moved = Vector2.Distance(transform.position, _last);
            _last = transform.position;

            if (Time.time >= _nextTwitch)
            {
                _twitchUntil = Time.time + Random.Range(0.06f, 0.14f);
                _nextTwitch = Time.time + Random.Range(twitchEvery.x, twitchEvery.y);
            }

            int frame = 0;
            if (Time.time < _twitchUntil && frames.Length > 2) frame = 2;
            else if (moved > 0.0005f)
            {
                _travel += moved;
                frame = (int)(_travel / strideLength) % 2 == 0 ? 0 : 1;
            }
            Show(frame);
        }

        private void Show(int frame)
        {
            frame = Mathf.Clamp(frame, 0, frames.Length - 1);
            if (frame == _shown) return;
            _shown = frame;
            for (int i = 0; i < frames.Length; i++)
                if (frames[i] != null) frames[i].SetActive(i == frame);
        }
    }
}
