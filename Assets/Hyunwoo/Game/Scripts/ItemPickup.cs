using Hyunwoo._Scripts.Write;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEngine;
using UnityEngine.Events;

namespace Hyunwoo.ClaudeGame
{
    // 열쇠·카드·경유 통처럼 주워서 KeyRing에 넣는 물건. 함께 놓인 쪽지가 있으면 바로 펼친다.
    public sealed class ItemPickup : FacingInteractable
    {
        [SerializeField] private KeyRing keyRing;
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField, Min(1)] private int amount = 1;
        [Tooltip("주우면 올릴 진행 표시")]
        [SerializeField] private string flag;
        [SerializeField] private GameObject[] hideWhenTaken;
        [SerializeField] private RaycastDocumentReader reader;
        [SerializeField] private DocumentWritingDataSO attachedRecord;
        [SerializeField, Min(0f)] private float noise = 1.5f;
        [SerializeField] private UnityEvent onTaken = new();

        private bool _taken;

        public bool Taken => _taken;
        public override bool CanInteract => base.CanInteract && !_taken;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_taken || keyRing == null) return;
            _taken = true;
            keyRing.Add(itemId, displayName, amount);
            StoryFlags.Raise(flag);
            if (hideWhenTaken != null)
                foreach (GameObject target in hideWhenTaken)
                    if (target != null) target.SetActive(false);

            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Pickup, 0.6f, Random.Range(0.95f, 1.05f));
            NoiseBus.Emit(transform.position, noise);
            if (HudOverlay.Instance != null)
                HudOverlay.Instance.Toast(amount > 1 ? $"{displayName} ×{amount}" : displayName + " — 챙겼다");

            if (attachedRecord != null && reader != null)
            {
                Canvas canvas = reader.GetComponentInParent<Canvas>();
                reader.OpenDocument(attachedRecord, canvas != null ? canvas.rootCanvas.worldCamera : null);
                if (RaycastPaperView.IsReading) RecordLog.MarkRead(attachedRecord);
            }
            onTaken.Invoke();
        }
    }
}
