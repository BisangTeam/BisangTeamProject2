using System;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Hyunwoo.ClaudeGame
{
    // 물류 구역과 병원 안쪽을 가르는 무거운 철제 방화문.
    // F를 누르고 있는 동안 문짝이 조금씩 밀리고, 그동안 손의 피가 점점 더 빠르게 빠진다.
    // 손의 피가 바닥나기 전에 끝까지 밀면 문이 열리고, 그 전에 힘이 빠지면 문이 도로 닫힌다.
    // 미는 동안에는 심장이 손으로 보내는 피를 받지 않는다. 힘을 쓰는 손이 들어오는 피까지 다 써 버린다고 본다.
    // 그래서 열 수 있는지는 밀기 시작할 때 손에 든 피로만 정해지고, 기본값이면 40 정도가 경계가 된다.
    // 이 컴포넌트는 문 앞(창고 쪽)에 따로 둔 손잡이 오브젝트에 붙는다. 문 충돌체가 시선을 가리지 않게.
    [DefaultExecutionOrder(50)] // 장기의 자연 소모(Update)와 심장 공급(LateUpdate, -10)이 끝난 뒤에 손의 피를 다룬다.
    public sealed class HeavyDoor : FacingInteractable
    {
        private enum State { Closed, Pushing, Falling, Open }

        [SerializeField] private RaycastDoor2D door;
        [SerializeField] private HandModule hand;

        [Header("밀기")]
        [Tooltip("쉬지 않고 끝까지 밀었을 때 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float pushSeconds = 3f;
        [Tooltip("밀기 시작할 때 문이 손에서 빼 가는 피(초당). 손이 원래 쓰는 피는 따로 빠진다")]
        [SerializeField, Min(0f)] private float startDrain = 3f;
        [Tooltip("거의 다 밀었을 때 문이 손에서 빼 가는 피(초당)")]
        [SerializeField, Min(0f)] private float endDrain = 11.7f;
        [Tooltip("다 밀었을 때 문이 열려 있는 정도(0~1). 그다음은 문이 제 힘으로 끝까지 열린다")]
        [SerializeField, Range(0.05f, 1f)] private float pushedOpen = 0.4f;

        [Header("되돌아감")]
        [Tooltip("손을 떼면 다 민 문이 닫히기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float releaseSeconds = 0.9f;
        [Tooltip("힘이 빠졌을 때 다 민 문이 닫히기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float collapseSeconds = 0.45f;
        [Tooltip("힘이 빠졌을 때 띄우는 말. 비우면 띄우지 않는다")]
        [SerializeField] private string failMessage = "손에 혈액량이 부족합니다";

        private State _state;
        private float _progress;
        private float _fallRate;
        private bool _collapsed;
        private float _handBefore;
        private float _nextCreak;
        private PlayerInteractor _pusher;

        public bool Opened => _state == State.Open;
        public bool Pushing => _state == State.Pushing;
        public float Progress => _progress;
        public int Failures { get; private set; }
        public HandModule Hand => hand;

        public event Action Failed;
        public event Action Opening;

        public override string Prompt => "길게 눌러 철문 밀기";
        public override bool OpensDoor => true;

        // 힘이 빠져 문이 쾅 닫히는 동안에는 다시 붙잡을 수 없다. 손만 뗀 경우에는 다시 눌러 이어서 민다.
        public override bool CanInteract =>
            base.CanInteract && door != null && (_state == State.Closed || _state == State.Falling && !_collapsed);

        private void Awake()
        {
            if (door != null) door.enabled = false;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract) return;
            _pusher = interactor;
            _handBefore = hand != null ? hand.BloodGauge : 0f;
            Vector2 at = door.transform.position;
            if (_state == State.Closed)
            {
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Knock, at, 0.45f, 0.62f);
                _nextCreak = Time.time + 0.25f;
            }
            _state = State.Pushing;
            HoldPusher(0.15f);
            if (hand == null || hand.BloodGauge <= 0.001f) Collapse();
        }

        private void LateUpdate()
        {
            switch (_state)
            {
                case State.Pushing: UpdatePush(Time.deltaTime); break;
                case State.Falling: UpdateFall(Time.deltaTime); break;
            }
        }

        private void UpdatePush(float dt)
        {
            HoldPusher(0.15f);

            // 이번 프레임에 심장이 넣어 준 피는 돌려받는다. 자연 소모는 그대로 둔다.
            if (hand.BloodGauge > _handBefore) hand.BloodGauge = _handBefore;

            if (!PushKeyHeld())
            {
                Release();
                return;
            }

            hand.MarkUsed();
            hand.BloodGauge -= Mathf.Lerp(startDrain, endDrain, _progress) * dt;
            _progress = Mathf.Min(1f, _progress + dt / pushSeconds);
            _handBefore = hand.BloodGauge;

            if (_progress >= 1f)
            {
                Complete();
                return;
            }
            if (hand.BloodGauge <= 0.001f)
            {
                Collapse();
                return;
            }

            // 녹슨 레일이 걸렸다 풀리듯 조금씩 떨린다.
            float shiver = Random.Range(-1f, 1f) * 0.012f * (0.4f + _progress);
            door.SetOpenAmount(Mathf.Max(0f, DoorAmount(_progress) + shiver));
            Creak();
        }

        private void UpdateFall(float dt)
        {
            if (_collapsed) HoldPusher(0.15f);
            _progress = Mathf.Max(0f, _progress - _fallRate * dt);
            door.SetOpenAmount(DoorAmount(_progress));
            if (_progress > 0f) return;

            Vector2 at = door.transform.position;
            if (AudioHub.Instance != null)
                AudioHub.Instance.PlayAt(_collapsed ? ProcAudio.Slam : ProcAudio.Knock, at, _collapsed ? 0.85f : 0.6f, Random.Range(0.62f, 0.7f));
            NoiseBus.Emit(at, _collapsed ? 5f : 3f);
            _collapsed = false;
            _state = State.Closed;
        }

        // 손을 뗐다. 문이 천천히 제자리로 밀려 온다.
        private void Release()
        {
            _state = State.Falling;
            _collapsed = false;
            _fallRate = 1f / releaseSeconds;
        }

        // 손에 남은 피가 없다. 힘이 풀리면서 문이 그대로 닫힌다.
        private void Collapse()
        {
            _state = State.Falling;
            _collapsed = true;
            _fallRate = 1f / collapseSeconds;
            Failures++;
            HoldPusher(collapseSeconds * Mathf.Max(_progress, 0.3f) + 0.35f);
            Vector2 at = door.transform.position;
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Creak, at, 0.8f, Random.Range(0.42f, 0.48f));
            if (!string.IsNullOrEmpty(failMessage) && HudOverlay.Instance != null) HudOverlay.Instance.Toast(failMessage, 3f);
            Failed?.Invoke();
        }

        private void Complete()
        {
            _state = State.Open;
            _progress = 1f;
            HoldPusher(0.5f);
            door.SetOpenAmount(DoorAmount(1f));
            door.enabled = true;
            door.SetOpen(true);

            Vector2 at = door.transform.position;
            if (AudioHub.Instance != null)
            {
                AudioHub.Instance.PlayAt(ProcAudio.Creak, at, 1f, 0.5f);
                AudioHub.Instance.PlayAt(ProcAudio.Rumble, at, 0.8f, 1.15f, 24f);
            }
            NoiseBus.Emit(at, 6f);
            Opening?.Invoke();
        }

        // 처음 한 뼘이 가장 무겁다.
        private float DoorAmount(float progress) => pushedOpen * Mathf.Pow(progress, 1.35f);

        private void Creak()
        {
            if (Time.time < _nextCreak) return;
            _nextCreak = Time.time + Random.Range(0.38f, 0.55f);
            Vector2 at = door.transform.position;
            if (AudioHub.Instance != null)
                AudioHub.Instance.PlayAt(ProcAudio.Creak, at, 0.5f + 0.3f * _progress, 0.48f + 0.2f * _progress + Random.Range(-0.03f, 0.03f));
            NoiseBus.Emit(at, 3.5f);
        }

        private void HoldPusher(float seconds)
        {
            if (_pusher != null) _pusher.HoldStill(seconds);
        }

        private static bool PushKeyHeld()
        {
            Keyboard keys = Keyboard.current;
            return keys != null && keys.fKey.isPressed;
        }
    }
}
