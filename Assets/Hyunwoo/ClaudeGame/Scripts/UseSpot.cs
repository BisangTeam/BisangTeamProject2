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

        [SerializeField] private UnityEvent onUsed = new();

        private bool _used;
        private float _nextRefusal;

        public bool Used => _used;
        public override bool OpensDoor => opensDoor;
        public override bool CanInteract => base.CanInteract && !(oneShot && _used);

        public override void Interact(PlayerInteractor interactor)
        {
            if (oneShot && _used) return;
            string refusal = Refusal();
            if (refusal != null)
            {
                if (Time.time < _nextRefusal) return;
                _nextRefusal = Time.time + 0.6f;
                if (refusal.Length > 0 && HudOverlay.Instance != null) HudOverlay.Instance.Toast(refusal, 3.2f);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Buzz, transform.position, 0.5f);
                return;
            }

            _used = true;
            if (consumeItem && !string.IsNullOrEmpty(requiredItem)) keyRing.Take(requiredItem);
            if (hand != null && handBloodCost > 0f)
            {
                hand.BloodGauge = Mathf.Max(0f, hand.BloodGauge - handBloodCost);
                // 뻑뻑한 쇠를 힘으로 젖히는 소리
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Creak, transform.position, 0.6f, Random.Range(0.7f, 0.8f));
            }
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
