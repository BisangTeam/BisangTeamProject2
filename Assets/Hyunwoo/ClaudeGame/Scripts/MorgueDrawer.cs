using System.Collections;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 영안실 냉장 서랍. 당기면 시신 받침대가 미끄러져 나온다. 쇠 끄는 소리가 꽤 크다.
    public sealed class MorgueDrawer : FacingInteractable
    {
        [SerializeField] private int number = 1;
        [SerializeField] private Transform tray;
        [SerializeField] private Vector2 slideOut = new(0f, 0.6f);
        [Tooltip("서랍이 다 열리면 켜지는 것 (소지품 따위)")]
        [SerializeField] private GameObject[] revealOnOpen;
        [SerializeField] private string emptyMessage;

        private bool _open;
        private bool _busy;

        public int Number => number;
        public bool IsOpen => _open;
        public override string Prompt => $"{number}번 서랍 당기기";
        public override bool CanInteract => base.CanInteract && !_open && !_busy;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_open || _busy) return;
            StartCoroutine(Slide(interactor, true));
        }

        // 연출용: 아무도 없는데 서랍이 닫힌다.
        public void SlamShut()
        {
            if (!_open || _busy) return;
            StartCoroutine(Slide(null, false));
        }

        private IEnumerator Slide(PlayerInteractor interactor, bool open)
        {
            _busy = true;
            if (interactor != null) interactor.HoldStill(0.9f);
            if (AudioHub.Instance != null)
                AudioHub.Instance.PlayAt(open ? ProcAudio.DrawerSlide : ProcAudio.DoorBang, transform.position, open ? 0.8f : 1f,
                    Random.Range(0.92f, 1.04f), 22f);
            NoiseBus.Emit(transform.position, open ? 3.5f : 6f);

            Vector3 closed = Vector3.zero;
            Vector3 opened = slideOut;
            float seconds = open ? 0.8f : 0.18f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = open ? Mathf.SmoothStep(0f, 1f, t) : t * t;
                if (tray != null) tray.localPosition = open ? Vector3.Lerp(closed, opened, k) : Vector3.Lerp(opened, closed, k);
                yield return null;
            }
            if (tray != null) tray.localPosition = open ? opened : closed;
            _open = open;
            _busy = false;

            if (!open) yield break;
            if (revealOnOpen != null)
                foreach (GameObject target in revealOnOpen)
                    if (target != null) target.SetActive(true);
            if (!string.IsNullOrEmpty(emptyMessage) && HudOverlay.Instance != null) HudOverlay.Instance.Toast(emptyMessage, 3f);
        }
    }
}
