using UnityEngine;
using UnityEngine.Events;

namespace Hyunwoo.ClaudeGame
{
    // 조건이 맞아야 쓸 수 있는 장치: 제어반, 카드 리더, 설비 콘솔, 빗장 같은 것.
    // 전원, 소지품, 진행 표시를 확인하고 모자라면 이유를 짧게 알려 준다.
    public sealed class UseSpot : FacingInteractable
    {
        [SerializeField] private KeyRing keyRing;
        [SerializeField] private bool needsPower;
        [SerializeField] private string noPowerMessage = "전원이 들어오지 않는다.";
        [SerializeField] private string requiredItem;
        [SerializeField] private string missingItemMessage = "뭔가 꽂을 자리가 있다.";
        [SerializeField] private bool consumeItem;
        [SerializeField] private string[] requiredFlags;
        [SerializeField] private int[] requiredCounts;
        [SerializeField] private string missingFlagMessage = "아직은 아무 반응이 없다.";
        [Tooltip("쓰고 나면 올릴 진행 표시")]
        [SerializeField] private string doneFlag;
        [SerializeField] private bool oneShot = true;
        [Tooltip("빗장이나 출입 리더처럼 직접 문을 여는 장치")]
        [SerializeField] private bool opensDoor;
        [SerializeField] private string doneMessage;
        [SerializeField, Min(0f)] private float noise = 2f;

        [Header("손 (선택)")]
        [Tooltip("빗장·걸쇠처럼 손힘으로 푸는 장치. 넣으면 손에 피가 needHandBlood 이상 있어야 풀리고, 풀면 handBloodCost만큼 빠진다. 비우면 손을 보지 않는다")]
        [SerializeField] private Hyunwoo.HumanBodySystem.HandModule hand;
        [SerializeField, Min(0f)] private float needHandBlood = 15f;
        [SerializeField, Min(0f)] private float handBloodCost = 10f;
        [SerializeField] private string noHandMessage = "손에 혈액량이 부족합니다";
        [Tooltip("0보다 크면 F를 이 시간(초) 동안 꾹 눌러야 풀린다 (손을 넣었을 때만). 누르는 동안 handBloodCost가 조금씩 빠지고, " +
                 "손의 피가 다 빠지거나 손을 떼면 멈춘다. 다시 누르면 남은 만큼 이어서 민다 (손을 떼면 천천히 되돌아간다)")]
        [SerializeField, Min(0f)] private float holdSeconds;
        [Tooltip("꾹 누르는 장치에서 보이는 안내 (비우면 prompt를 쓴다)")]
        [SerializeField] private string holdPrompt = "길게 눌러 빗장 풀기";

        [SerializeField] private UnityEvent onUsed = new();

        private bool _used;
        private float _nextRefusal;
        private bool _holding;
        private float _progress, _nextCreak;
        private PlayerInteractor _holder;

        public bool Used => _used;
        public override bool OpensDoor => opensDoor;
        public override bool CanInteract => base.CanInteract && !(oneShot && _used) && !_holding;
        private bool HoldMode => hand != null && holdSeconds > 0f;
        public override string Prompt => HoldMode && !string.IsNullOrEmpty(holdPrompt) ? holdPrompt : base.Prompt;

        public override void Interact(PlayerInteractor interactor)
        {
            if (oneShot && _used) return;
            string refusal = Refusal();
            if (refusal != null)
            {
                Refuse(refusal);
                return;
            }
            if (HoldMode)
            {
                _holding = true;
                _holder = interactor;
                _nextCreak = 0f;
                if (_holder != null) _holder.HoldStill(0.15f);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 0.35f, 0.75f);
                return;
            }
            if (hand != null && handBloodCost > 0f)
            {
                hand.BloodGauge = Mathf.Max(0f, hand.BloodGauge - handBloodCost);
                // 뻑뻑한 쇠를 힘으로 젖히는 소리
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Creak, transform.position, 0.6f, Random.Range(0.7f, 0.8f));
            }
            Complete();
        }

        private void Refuse(string refusal)
        {
            if (Time.time < _nextRefusal) return;
            _nextRefusal = Time.time + 0.6f;
            if (refusal.Length > 0 && HudOverlay.Instance != null) HudOverlay.Instance.Toast(refusal, 3.2f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Buzz, transform.position, 0.5f);
        }

        // 꾹 누르기: F를 누르고 있는 동안 손의 피를 써서 빗장을 조금씩 젖힌다.
        private void Update()
        {
            if (!_holding)
            {
                if (_progress > 0f && !_used) _progress = Mathf.Max(0f, _progress - Time.deltaTime / (holdSeconds * 2f));
                return;
            }
            UnityEngine.InputSystem.Keyboard keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys == null || !keys.fKey.isPressed || hand == null)
            {
                _holding = false;
                return;
            }
            if (_holder != null) _holder.HoldStill(0.15f);
            if (hand.BloodGauge <= 0.01f)
            {
                _holding = false;
                Refuse(noHandMessage);
                return;
            }
            hand.MarkUsed();
            float step = Time.deltaTime / holdSeconds;
            _progress += step;
            hand.BloodGauge = Mathf.Max(0f, hand.BloodGauge - handBloodCost * step);
            if (Time.time >= _nextCreak && AudioHub.Instance != null)
            {
                _nextCreak = Time.time + Random.Range(0.45f, 0.7f);
                AudioHub.Instance.PlayAt(ProcAudio.Creak, transform.position, 0.35f + 0.3f * _progress, Random.Range(0.65f, 0.8f));
            }
            if (_progress < 1f) return;
            _holding = false;
            _progress = 0f;
            Complete();
        }

        private void Complete()
        {
            _used = true;
            if (consumeItem && !string.IsNullOrEmpty(requiredItem)) keyRing.Take(requiredItem);
            StoryFlags.Raise(doneFlag);
            NoiseBus.Emit(transform.position, noise);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 0.8f);
            if (!string.IsNullOrEmpty(doneMessage) && HudOverlay.Instance != null) HudOverlay.Instance.Toast(doneMessage, 3f);
            onUsed.Invoke();
        }

        private string Refusal()
        {
            if (needsPower && (StoryDirectorBase.Current == null || !StoryDirectorBase.Current.PowerOn)) return noPowerMessage;
            if (!string.IsNullOrEmpty(requiredItem) && (keyRing == null || !keyRing.Has(requiredItem))) return missingItemMessage;
            if (requiredFlags != null)
                for (int i = 0; i < requiredFlags.Length; i++)
                {
                    int need = requiredCounts != null && i < requiredCounts.Length ? Mathf.Max(1, requiredCounts[i]) : 1;
                    if (StoryFlags.Count(requiredFlags[i]) < need) return missingFlagMessage;
                }
            if (hand != null && hand.BloodGauge < needHandBlood) return noHandMessage;
            return null;
        }
    }
}
