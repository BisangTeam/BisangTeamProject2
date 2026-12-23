using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hyunwoo.ClaudeGame
{
    // 정면의 물건을 고르고 상호작용한다. 발소리와 숨는 동안의 충돌체도 여기서 처리한다.
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private HudOverlay hud;
        [SerializeField] private LayerMask wallMask;
        [SerializeField] private PlayerMove move;
        [SerializeField] private HidingController2D hiding;
        [SerializeField] private Collider2D bodyCollider;

        [Header("발소리")]
        [SerializeField, Min(0.1f)] private float walkStride = 0.62f;
        [SerializeField, Min(0.1f)] private float sprintStride = 0.9f;
        [SerializeField, Min(0f)] private float walkNoise = 1.6f;
        [SerializeField, Min(0f)] private float sprintNoise = 6.5f;

        private Rigidbody2D _body;
        private RaycastDoorInteractor2D _doors;
        private string _doorPrompt;
        private float _stride;
        private bool _wasHidden;
        private float _nextLockedToast;
        private KeyRing _keyRing;
        private float _holdUntil;
        private bool _holding;

        public bool Locked { get; set; }
        public Rigidbody2D Body => _body;
        public HidingController2D Hiding => hiding;
        public PlayerMove Move => move;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _doors = GetComponent<RaycastDoorInteractor2D>();
            if (move == null) move = GetComponent<PlayerMove>();
            if (hiding == null) hiding = GetComponent<HidingController2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            _keyRing = GetComponent<KeyRing>();
        }

        // 기름을 붓거나 밸브를 돌리는 동안 잠깐 발을 묶는다.
        public void HoldStill(float seconds)
        {
            _holdUntil = Mathf.Max(_holdUntil, Time.time + seconds);
            _holding = true;
            if (move != null) move.CanMove = false;
        }

        private void UpdateHold()
        {
            if (!_holding || Time.time < _holdUntil) return;
            _holding = false;
            if (!Locked && move != null) move.CanMove = true;
        }

        // 숨는 순간 같은 프레임 안에서 충돌체를 꺼야 다음 물리 단계에서 사물함 밖으로 밀려나지 않는다.
        private void LateUpdate()
        {
            UpdateHiddenCollider();
            if (_doorPrompt != null && hud != null) hud.OfferPrompt(_doorPrompt);
        }

        private void Update()
        {
            UpdateHold();
            UpdateFootsteps();

            bool hidden = hiding != null && hiding.IsHidden;
            // 사물함에 들어가거나 나오는 동작 중에는 아무것도 고르지 않는다.
            bool moving = hiding != null && hiding.IsBusy;
            _doorPrompt = null;
            if (hidden && !moving && !Locked && hud != null && !RaycastPaperView.IsReading) hud.OfferPrompt("F  나가기");
            if (Locked || _holding || hidden || moving || RaycastPaperView.IsReading || Time.timeScale <= 0f)
            {
                if ((Locked || _holding) && _doors != null) _doors.ConsumeInputThisFrame();
                return;
            }

            Keyboard keys = Keyboard.current;
            bool pressedF = keys != null && keys.fKey.wasPressedThisFrame;
            FacingInteractable target = FindTarget();
            if (target != null)
            {
                if (hud != null) hud.OfferPrompt("F  " + target.Prompt);
                if (pressedF || (!target.OpensDoor && keys != null && keys.eKey.wasPressedThisFrame))
                {
                    if (_doors != null) _doors.ConsumeInputThisFrame();
                    HandModule.MarkActiveUsed();
                    target.Interact(this);
                }
                return;
            }

            if (_doors == null || !_doors.isActiveAndEnabled || (move != null && !move.CanMove)) return;
            RaycastDoor2D door = _doors.FindInteractionDoor();
            if (door == null) return;

            if (door.isActiveAndEnabled)
            {
                _doorPrompt = door.InteractionPrompt;
                // 문은 RaycastDoorInteractor2D가 연다. 여는 순간 손을 쓴 것으로 친다.
                if (pressedF) HandModule.MarkActiveUsed();
                return;
            }

            if (!door.TryGetComponent(out StoryGate gate) || !gate.Locked) return;
            if (hud != null) hud.OfferPrompt("F  잠긴 문 확인");
            if (pressedF)
            {
                _doors.ConsumeInputThisFrame();
                if (!gate.TryUnlockWith(_keyRing)) RattleLockedGate(gate);
            }
        }

        internal FacingInteractable FindTarget()
        {
            Vector2 position = _body.position;
            Vector2 forward = transform.up;
            FacingInteractable best = null;
            float bestScore = float.MaxValue;

            foreach (FacingInteractable item in FacingInteractable.All)
            {
                if (item == null || !item.CanInteract || string.IsNullOrEmpty(item.Prompt)) continue;
                Vector2 focus = item.FocusPoint;
                Vector2 offset = focus - position;
                float distance = offset.magnitude;
                if (distance > item.Reach) continue;
                float facing = distance < 0.001f ? 1f : Vector2.Dot(offset / distance, forward);
                if (facing < 0.8f && distance > 0.45f) continue;
                if (Physics2D.Linecast(position, focus, wallMask)) continue;

                float score = distance * (2f - facing);
                if (score >= bestScore) continue;
                bestScore = score;
                best = item;
            }
            return best;
        }

        private void RattleLockedGate(StoryGate gate)
        {
            if (Time.time < _nextLockedToast) return;
            _nextLockedToast = Time.time + 2.2f;
            if (hud != null && !string.IsNullOrEmpty(gate.LockedMessage)) hud.Toast(gate.LockedMessage);
            Vector2 at = gate.transform.position;
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Rattle, at, 0.8f, Random.Range(0.92f, 1.06f));
            NoiseBus.Emit(at, 3.5f);
        }

        private void UpdateHiddenCollider()
        {
            bool hidden = hiding != null && (hiding.IsHidden || hiding.IsBusy);
            if (hidden == _wasHidden) return;
            _wasHidden = hidden;
            // 사물함 안으로 들어서거나 안에 있는 동안 충돌체가 사물함 밖으로 밀려나지 않게 끈다.
            if (bodyCollider != null) bodyCollider.enabled = !hidden;
        }

        private void UpdateFootsteps()
        {
            if (move == null || !move.CanMove || Time.timeScale <= 0f) return;
            float speed = _body.linearVelocity.magnitude;
            if (speed < 0.25f)
            {
                _stride = Mathf.Min(_stride, walkStride * 0.5f);
                return;
            }

            bool sprinting = move.IsSprinting;
            _stride += speed * Time.deltaTime;
            float length = sprinting ? sprintStride : walkStride;
            if (_stride < length) return;
            _stride -= length;

            // 뛸 때는 PlayerSounds가 달리기 소리를 이어서 낸다.
            bool runLoop = sprinting && SoundBank.Active != null && SoundBank.Active.Run != null;
            if (AudioHub.Instance != null && !runLoop)
                AudioHub.Instance.Play2D(ProcAudio.Footstep, sprinting ? 0.5f : 0.32f, Random.Range(0.94f, 1.06f));
            NoiseBus.Emit(_body.position, sprinting ? sprintNoise : walkNoise);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.relativeVelocity.magnitude < 2.2f) return;
            NoiseBus.Emit(_body.position, 3f);
        }
    }
}
