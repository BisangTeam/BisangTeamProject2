using System.Collections;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 냉각수 밸브. 돌리는 동안 쇳소리가 복도 끝까지 울린다.
    public sealed class Valve : FacingInteractable
    {
        [SerializeField] private RaycastBox2D wheel;
        [SerializeField] private Texture2D[] frames;
        [SerializeField] private string flag = "valve";
        [SerializeField, Min(0.5f)] private float turnSeconds = 2.4f;
        [SerializeField, Min(0f)] private float noise = 8f;

        private bool _open;
        private bool _busy;

        public override bool CanInteract => base.CanInteract && !_open && !_busy;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_open || _busy) return;
            StartCoroutine(Turn(interactor));
        }

        private IEnumerator Turn(PlayerInteractor interactor)
        {
            _busy = true;
            interactor.HoldStill(turnSeconds);
            AudioSource squeal = AudioHub.Instance != null
                ? AudioHub.Instance.PlayAt(ProcAudio.ValveSqueal, transform.position, 0.9f, Random.Range(0.9f, 1.05f), 30f)
                : null;
            int frame = 0;
            for (float t = 0f; t < turnSeconds; t += 0.16f)
            {
                if (wheel != null && frames != null && frames.Length > 0) BoxSkin.SetFront(wheel, frames[frame++ % frames.Length]);
                if (Mathf.Repeat(t, 0.8f) < 0.16f) NoiseBus.Emit(transform.position, noise);
                yield return new WaitForSeconds(0.16f);
            }
            if (squeal != null && squeal.clip == ProcAudio.ValveSqueal) squeal.Stop();
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 0.9f, 0.8f);
            _open = true;
            _busy = false;
            StoryFlags.Raise(flag);
            int opened = StoryFlags.Count(flag);
            if (HudOverlay.Instance != null)
                HudOverlay.Instance.Toast(opened >= 3 ? "배관 속으로 물이 밀려간다. 냉각수가 돈다." : $"밸브가 열렸다. ({opened}/3)");
        }
    }
}
