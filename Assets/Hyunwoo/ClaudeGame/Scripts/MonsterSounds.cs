using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // JUN의 07(TemporaryMonsterAI)에 소리를 붙인다. 움직임은 건드리지 않고, 하는 짓을 보고 소리만 낸다.
    //  · 걸으면 발소리, 쫓을 때는 더 크게.
    //  · 쫓기 시작하면 발견 소리 (8초 안에 다시 쫓으면 내지 않는다).
    //  · 쫓지 않을 때는 가끔 그르렁.
    //  · 앞을 막은 문을 밀어 열면 문 부딪히는 소리.
    // 계속 나는 숨소리는 자식 LoudPlace(ProcLoop)가 낸다. 값은 EventTuning의 '07 소리' (HospitalFlow가 넣어 준다).
    [RequireComponent(typeof(TemporaryMonsterAI))]
    public sealed class MonsterSounds : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float stride = 0.8f;

        public EnemySoundTuning Tuning { get; set; }

        private static EnemySoundTuning _fallback;
        private TemporaryMonsterAI _ai;
        private readonly List<RaycastDoor2D> _closedNear = new();
        private Vector3 _last;
        private float _walked;
        private float _nextGrowl;
        private float _nextSpotted;
        private bool _wasChasing;

        private EnemySoundTuning T => Tuning ?? (_fallback ??= new EnemySoundTuning());

        private void Awake() => _ai = GetComponent<TemporaryMonsterAI>();

        private void OnEnable()
        {
            _last = transform.position;
            _walked = 0f;
            _wasChasing = false;
            _closedNear.Clear();
            _nextGrowl = Time.time + Random.Range(T.growlEvery.x, T.growlEvery.y) * 0.5f;
        }

        private void Update()
        {
            // 잡히는 장면 동안은 시간이 멈춘다.
            if (Time.deltaTime <= 0f) return;
            AudioHub hub = AudioHub.Instance;
            if (hub == null) return;
            Vector2 at = transform.position;
            bool chasing = _ai.CurrentState == TemporaryMonsterAI.State.Chase;

            Steps(hub, at, chasing);
            if (chasing && !_wasChasing && Time.time >= _nextSpotted)
            {
                _nextSpotted = Time.time + 8f;
                T.spotted.PlayAt(ProcAudio.Spotted, at, 0.05f);
            }
            _wasChasing = chasing;
            if (!chasing && Time.time >= _nextGrowl)
            {
                _nextGrowl = Time.time + Random.Range(T.growlEvery.x, T.growlEvery.y);
                hub.PlayAt(ProcAudio.Growl, at, Random.Range(0.55f, 0.85f), Random.Range(0.86f, 1.04f), 22f);
            }
            Doors(at);
        }

        private void Steps(AudioHub hub, Vector2 at, bool chasing)
        {
            float moved = Vector2.Distance(at, _last);
            _last = at;
            // 다른 자리로 옮겨진 것은 걸음이 아니다.
            if (moved > 1f || moved < 0.0001f) return;
            _walked += moved;
            if (_walked < stride) return;
            _walked = 0f;
            if (T.stepVolume <= 0f) return;
            float volume = T.stepVolume * (chasing ? 1.8f : 1f);
            hub.PlayAt(ProcAudio.MonsterStep, at, volume, Random.Range(0.82f, 0.98f), Mathf.Max(1f, T.stepRange));
        }

        // 가까이 있던 닫힌 문이 열리기 시작하면 07이 민 것이다.
        private void Doors(Vector2 at)
        {
            for (int i = _closedNear.Count - 1; i >= 0; i--)
            {
                RaycastDoor2D door = _closedNear[i];
                if (door == null)
                {
                    _closedNear.RemoveAt(i);
                    continue;
                }
                if (!door.IsClosed && door.TargetOpen)
                {
                    T.doorBang.PlayAt(ProcAudio.DoorBang, door.InteractionPosition);
                    _closedNear.RemoveAt(i);
                }
                else if (Vector2.Distance(door.InteractionPosition, at) > 1.2f) _closedNear.RemoveAt(i);
            }
            foreach (RaycastDoor2D door in RaycastDoor2D.Active)
            {
                if (door == null || !door.IsClosed || door.gameObject.scene != gameObject.scene) continue;
                if (Vector2.Distance(door.InteractionPosition, at) > 0.9f || _closedNear.Contains(door)) continue;
                _closedNear.Add(door);
            }
        }
    }
}
