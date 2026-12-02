using System;
using System.Collections;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hyunwoo.ClaudeGame
{
    // 물류 구역과 병원 안쪽을 가르는 무거운 철제 방화문. 손에 피가 충분히 돌아야 밀어서 연다.
    // 힘이 모자라면 문짝이 조금 밀리다가 되돌아온다.
    // 이 컴포넌트는 문 앞(창고 쪽)에 따로 둔 손잡이 오브젝트에 붙는다. 문 충돌체가 시선을 가리지 않게.
    public sealed class HeavyDoor : FacingInteractable
    {
        [SerializeField] private RaycastDoor2D door;
        [SerializeField] private HandModule hand;
        [Tooltip("이 값 이상 손에 피가 있어야 열린다")]
        [SerializeField, Min(0f)] private float requiredBlood = 55f;
        [Tooltip("열 때 손에서 빠지는 피")]
        [SerializeField, Min(0f)] private float bloodCost = 20f;
        [Tooltip("못 열었을 때 띄우는 말. 비우면 띄우지 않는다")]
        [SerializeField] private string failMessage = "손에 혈액이 부족한 것 같다.";
        [Tooltip("문짝이 미는 방향 (문 로컬, 미닫이 방향과 같게)")]
        [SerializeField] private Vector2 slideDirection = Vector2.right;
        [SerializeField, Min(0f)] private float budge = 0.07f;

        private bool _busy;
        private Vector3 _closedLocal;

        public bool Opened { get; private set; }
        public int Failures { get; private set; }
        public float RequiredBlood => requiredBlood;
        public HandModule Hand => hand;

        public event Action Failed;
        public event Action Opening;

        public override string Prompt => "철문 밀기";
        public override bool CanInteract => base.CanInteract && !Opened && !_busy;

        private void Awake()
        {
            if (door == null) return;
            _closedLocal = door.transform.localPosition;
            door.enabled = false;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (Opened || _busy || door == null) return;
            if (hand != null && hand.BloodGauge >= requiredBlood) StartCoroutine(Open(interactor));
            else StartCoroutine(Strain(interactor));
        }

        // 밀어 보지만 몇 센티 움직이다 다시 붙는다.
        private IEnumerator Strain(PlayerInteractor interactor)
        {
            _busy = true;
            Failures++;
            if (interactor != null) interactor.HoldStill(1.1f);
            Vector2 at = door.transform.position;
            if (AudioHub.Instance != null)
            {
                AudioHub.Instance.PlayAt(ProcAudio.Creak, at, 0.9f, Random.Range(0.55f, 0.65f));
                AudioHub.Instance.PlayAt(ProcAudio.Knock, at, 0.5f, 0.7f);
            }
            NoiseBus.Emit(at, 3f);

            Vector3 offset = door.transform.localRotation * (Vector3)(slideDirection.normalized * budge);
            yield return Slide(Vector3.zero, offset, 0.45f, true);
            yield return Shake(offset, 0.25f);
            if (!string.IsNullOrEmpty(failMessage) && HudOverlay.Instance != null) HudOverlay.Instance.Toast(failMessage, 3f);
            Failed?.Invoke();
            yield return Slide(offset, Vector3.zero, 0.3f, false);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Knock, at, 0.7f, 0.6f);
            door.transform.localPosition = _closedLocal;
            _busy = false;
        }

        private IEnumerator Open(PlayerInteractor interactor)
        {
            _busy = true;
            Opened = true;
            if (interactor != null) interactor.HoldStill(1.4f);
            if (hand != null) hand.BloodGauge -= bloodCost;
            Vector2 at = door.transform.position;
            if (AudioHub.Instance != null)
            {
                AudioHub.Instance.PlayAt(ProcAudio.Creak, at, 1f, 0.5f);
                AudioHub.Instance.PlayAt(ProcAudio.Rumble, at, 0.8f, 1.15f, 24f);
            }
            NoiseBus.Emit(at, 6f);
            Opening?.Invoke();

            // 처음 한 뼘은 버티다가 녹슨 경첩이 풀리듯 밀린다.
            Vector3 offset = door.transform.localRotation * (Vector3)(slideDirection.normalized * budge);
            yield return Slide(Vector3.zero, offset, 0.5f, true);
            yield return Shake(offset, 0.3f);
            door.transform.localPosition = _closedLocal;
            door.enabled = true;
            door.SetOpen(true);
            _busy = false;
        }

        private IEnumerator Slide(Vector3 from, Vector3 to, float seconds, bool easeOut)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = easeOut ? 1f - (1f - t) * (1f - t) : t * t;
                door.transform.localPosition = _closedLocal + Vector3.Lerp(from, to, k);
                yield return null;
            }
            door.transform.localPosition = _closedLocal + to;
        }

        private IEnumerator Shake(Vector3 offset, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                door.transform.localPosition = _closedLocal + offset * Random.Range(0.85f, 1.05f);
                yield return null;
            }
        }
    }
}
