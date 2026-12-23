using Hyunwoo._Scripts.Save;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 맵에 놓인 혈액팩. 집으면 오른쪽 패널의 혈액팩이 하나 늘어난다.
    // 가방이 가득 찼으면(PlayerInventory의 칸 최대치) 줍지 못하고 그 자리에 남는다.
    public sealed class SupplyPickup : FacingInteractable
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private string itemId = "blood-pack";
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private GameObject[] hideWhenTaken;
        [SerializeField] private string takenMessage = "혈액팩을 챙겼다.";
        [Tooltip("가득 찼을 때 보이는 안내")]
        [SerializeField] private string fullPrompt = "혈액팩 (더 들 수 없다)";
        [SerializeField] private string fullMessage = "혈액팩을 더 들 수 없다.";

        private bool _taken;
        private float _nextRefusal;

        private bool Full => inventory != null && inventory.IsFull(itemId);

        public override bool CanInteract => base.CanInteract && !_taken;
        public override string Prompt => Full && !string.IsNullOrEmpty(fullPrompt) ? fullPrompt : base.Prompt;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_taken || inventory == null) return;
            if (Full)
            {
                if (Time.time < _nextRefusal) return;
                _nextRefusal = Time.time + 0.6f;
                if (HudOverlay.Instance != null && !string.IsNullOrEmpty(fullMessage)) HudOverlay.Instance.Toast(fullMessage, 2.6f);
                if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Clunk, 0.2f, 0.8f);
                return;
            }
            _taken = true;
            inventory.Add(itemId, amount);
            foreach (GameObject target in hideWhenTaken)
                if (target != null) target.SetActive(false);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Clunk, 0.35f, 1.6f);
            HudOverlay hud = FindAnyObjectByType<HudOverlay>();
            if (hud != null && !string.IsNullOrEmpty(takenMessage)) hud.Toast(takenMessage);
        }
    }
}
