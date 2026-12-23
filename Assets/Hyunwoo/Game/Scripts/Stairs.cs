using System;
using System.Collections;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 비상계단. 한 층을 그대로 그리는 렌더러라서 다른 층은 맵의 떨어진 곳에 있다. 암전하는 사이에 옮긴다.
    public sealed class Stairs : FacingInteractable
    {
        [SerializeField] private Transform arrival;
        [SerializeField] private bool goesDown = true;
        [SerializeField] private string floorName = "지하 1층";

        private bool _busy;

        public static event Action<Stairs> Used;
        public bool GoesDown => goesDown;
        public Transform Arrival => arrival;

        public override bool CanInteract => base.CanInteract && !_busy && arrival != null;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_busy || HudOverlay.Instance == null) return;
            StartCoroutine(Travel(interactor));
        }

        private IEnumerator Travel(PlayerInteractor interactor)
        {
            _busy = true;
            HudOverlay hud = HudOverlay.Instance;
            interactor.HoldStill(2.4f);
            yield return hud.FadeTo(1f, 0.5f);

            // 계단 발소리: 내려갈 때는 점점 낮게, 올라갈 때는 점점 높게
            for (int i = 0; i < 6; i++)
            {
                float pitch = goesDown ? 1.05f - i * 0.04f : 0.85f + i * 0.04f;
                if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Footstep, 0.32f, pitch);
                yield return new WaitForSeconds(0.2f);
            }
            Rigidbody2D body = interactor.Body;
            body.position = arrival.position;
            body.rotation = arrival.eulerAngles.z;
            body.linearVelocity = Vector2.zero;
            body.transform.SetPositionAndRotation(arrival.position, arrival.rotation);
            Used?.Invoke(this);

            StartCoroutine(hud.FadeTo(0f, 0.6f));
            yield return new WaitForSeconds(0.3f);
            hud.AreaTitle(floorName);
            _busy = false;
        }
    }
}
