using System;
using System.Collections;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 배전실 차단기. 한 번 내리면 다시 못 올린다.
    public sealed class BreakerSwitch : FacingInteractable
    {
        [SerializeField, Range(1, 4)] private int number = 1;
        [SerializeField] private RaycastBox2D lever;
        [SerializeField, Min(0f)] private float leverDrop = 0.12f;

        private bool _down;

        public int Number => number;
        public bool IsDown => _down;
        public event Action<BreakerSwitch> Pulled;

        [Tooltip("분전반 이름표 (예: 주 전원). 비우면 번호만 띄운다")]
        [SerializeField] private string label;

        public override string Prompt => string.IsNullOrEmpty(label) ? $"{number}번 차단기 내리기" : $"{number}번 차단기 ({label}) 내리기";
        public override bool CanInteract => base.CanInteract && !_down;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_down) return;
            _down = true;
            StartCoroutine(DropLever());
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 1f, UnityEngine.Random.Range(0.9f, 1.05f));
            NoiseBus.Emit(transform.position, 2.5f);
            Pulled?.Invoke(this);
        }

        private IEnumerator DropLever()
        {
            if (lever == null) yield break;
            float start = lever.Elevation;
            float end = Mathf.Max(0f, start - leverDrop);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
            {
                BoxSkin.SetElevation(lever, Mathf.Lerp(start, end, t * t));
                yield return null;
            }
            BoxSkin.SetElevation(lever, end);
        }
    }
}
