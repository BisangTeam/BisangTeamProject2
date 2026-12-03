using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 전용 엘리베이터 안 조작반. 엘리베이터가 1층에 와 있을 때만 눌린다 (HospitalFlow.RideDown).
    public sealed class ElevatorButton : FacingInteractable
    {
        [SerializeField] private HospitalFlow flow;

        public override bool CanInteract => base.CanInteract && flow != null && flow.CarReady;

        public override void Interact(PlayerInteractor interactor)
        {
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.KeyPress, transform.position, 0.8f);
            flow.RideDown();
        }
    }
}
