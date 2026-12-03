using Hyunwoo.Save;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 약제실 냉장고에 남은 혈액팩. 집으면 오른쪽 패널의 혈액팩이 하나 늘어난다.
    public sealed class SupplyPickup : FacingInteractable
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private string itemId = "blood-pack";
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private GameObject[] hideWhenTaken;
        [SerializeField] private string takenMessage = "혈액팩을 챙겼다.";

        private bool _taken;

        public override bool CanInteract => base.CanInteract && !_taken;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_taken || inventory == null) return;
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
