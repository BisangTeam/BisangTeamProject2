using System.Collections;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 보일러실 경유 드럼. 손펌프로 통을 채운다. 몇 번은 나오지만 펌프 소리가 크다.
    public sealed class FuelDrum : FacingInteractable
    {
        [SerializeField] private KeyRing keyRing;
        [SerializeField] private string fuelItem = "fuel";
        [SerializeField] private string fuelName = "경유 통";
        [SerializeField, Min(0)] private int charges = 3;
        [SerializeField, Min(0.5f)] private float pumpSeconds = 3f;
        [SerializeField, Min(0f)] private float noise = 9f;

        private bool _busy;

        public override string Prompt => charges > 0 ? $"펌프로 경유 받기  (남은 양 {charges})" : "드럼이 비었다";
        public override bool CanInteract => base.CanInteract && !_busy;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_busy) return;
            if (charges <= 0)
            {
                if (HudOverlay.Instance != null) HudOverlay.Instance.Toast("드럼 바닥에 찌꺼기만 남았다.");
                return;
            }
            StartCoroutine(Pump(interactor));
        }

        private IEnumerator Pump(PlayerInteractor interactor)
        {
            _busy = true;
            interactor.HoldStill(pumpSeconds);
            for (float t = 0f; t < pumpSeconds; t += 0.55f)
            {
                if (AudioHub.Instance != null)
                    AudioHub.Instance.PlayAt(ProcAudio.Pump, transform.position, 0.85f, Random.Range(0.94f, 1.04f), 26f);
                NoiseBus.Emit(transform.position, noise);
                yield return new WaitForSeconds(0.55f);
            }
            charges--;
            keyRing.Add(fuelItem, fuelName);
            if (HudOverlay.Instance != null) HudOverlay.Instance.Toast("경유 한 통을 채웠다.");
            _busy = false;
        }
    }
}
