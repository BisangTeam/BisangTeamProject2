using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 사물함·책상 아래 숨는 구역(HidingSpot2D)에 들어오면 F 안내를 띄운다.
    [RequireComponent(typeof(HidingSpot2D))]
    public sealed class HidePrompt : MonoBehaviour
    {
        [SerializeField] private string prompt = "숨기";

        private HudOverlay _hud;
        private PlayerInteractor _inside;

        private void Start() => _hud = FindAnyObjectByType<HudOverlay>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            var interactor = other.GetComponentInParent<PlayerInteractor>();
            if (interactor != null) _inside = interactor;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_inside != null && other.GetComponentInParent<PlayerInteractor>() == _inside) _inside = null;
        }

        private void Update()
        {
            if (_inside == null || _hud == null || _inside.Locked || RaycastPaperView.IsReading) return;
            if (_inside.Hiding != null && (_inside.Hiding.IsHidden || _inside.Hiding.IsBusy)) return;
            _hud.OfferPrompt("F  " + prompt);
        }
    }
}
