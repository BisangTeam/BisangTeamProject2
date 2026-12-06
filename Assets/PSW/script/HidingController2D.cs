using System.Collections;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Write;
using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public class HidingController2D : MonoBehaviour
    {
        [Header("플레이어 컴포넌트")]
        [SerializeField] private PlayerMove playerMove;
        [SerializeField] private RaycastRenderer2D raycastRenderer;
        [SerializeField] private MonsterChase2D monster;

        [Header("사물함에 들어가고 나오는 동작 (비우면 바로 순간이동)")]
        [SerializeField] private CabinetHideMotion cabinetMotion;

        private HidingSpot2D nearbySpot;
        private HidePrompt nearbyPrompt;
        private PlayerInteractor interactor;
        private HidingSpot2D activeSpot;
        private Quaternion rotationBeforeHiding;

        [SerializeField, Min(1f)] private float cabinetTurnSpeed = 50f;
        [SerializeField, Range(1f, 45f)] private float cabinetMaxTurnAngle = 15f;
        [SerializeField, Min(1f)] private float cabinetReturnSpeed = 60f;

        private Rigidbody2D playerBody;
        private float cabinetCenterAngle;
        private float cabinetLookOffset;
        // 문이 닫혀 완전히 숨은 뒤에만 true. 들어가고 나오는 동안에는 밖에서 보인다.
        private bool sealedIn;
        private Coroutine transition;

        public bool IsHidden => activeSpot != null && sealedIn;
        // 사물함에 들어가거나 나오는 동작 중
        public bool IsBusy => transition != null;
        public HidingSpot2D ActiveSpot => activeSpot;
        public float CabinetLookOffset => cabinetLookOffset;
        public bool MonsterSawEntry { get; private set; }

        private void Awake()
        {
            if (playerMove == null)
                playerMove = GetComponent<PlayerMove>();

            playerBody = GetComponent<Rigidbody2D>();
            interactor = GetComponentInParent<PlayerInteractor>();
        }

        public void SetNearbySpot(HidingSpot2D spot)
        {
            nearbySpot = spot;
            nearbyPrompt = spot != null ? spot.GetComponent<HidePrompt>() : null;
        }

        public void ClearNearbySpot(HidingSpot2D spot)
        {
            if (nearbySpot == spot) SetNearbySpot(null);
        }

        private void Update()
        {
            if (nearbyPrompt == null || !nearbyPrompt.isActiveAndEnabled || interactor == null ||
                interactor.Locked || IsHidden || IsBusy || RaycastPaperView.IsReading) return;
            if (HudOverlay.Instance != null) HudOverlay.Instance.OfferPrompt(nearbyPrompt.Text);
        }

        public bool TryHandleInteraction()
        {
            if (RaycastPaperView.IsReading) return false;
            // 들어가거나 나오는 중에는 F를 받아만 두고 무시한다.
            if (IsBusy) return true;
            if (IsHidden)
            {
                ExitHiding();
                return true;
            }

            if (nearbySpot != null)
            {
                EnterHiding(nearbySpot);
                return true;
            }

            return false;
        }

        private void EnterHiding(HidingSpot2D spot)
        {
            if (spot.EnterPoint == null || spot.ExitPoint == null)
            {
                Debug.LogError("숨는 장소의 Enter Point와 Exit Point를 연결하세요.", spot);
                return;
            }

            activeSpot = spot;
            sealedIn = false;
            rotationBeforeHiding = transform.rotation;

            MonsterSawEntry = monster != null && monster.CanSeePosition(transform.position);
            Vector2 enterToExit = spot.ExitPoint.position - spot.EnterPoint.position;
            cabinetCenterAngle = enterToExit.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(enterToExit.y, enterToExit.x) * Mathf.Rad2Deg - 90f
                : spot.EnterPoint.eulerAngles.z;

            cabinetLookOffset = 0f;
            playerBody.linearVelocity = Vector2.zero;
            playerMove.CanMove = false;

            if (cabinetMotion != null && cabinetMotion.Handles(spot))
            {
                transition = StartCoroutine(EnterRoutine(spot));
                return;
            }

            playerBody.position = spot.EnterPoint.position;
            playerBody.rotation = cabinetCenterAngle;

            if (raycastRenderer != null)
            {
                raycastRenderer.SetHideView(
                    spot.HiddenFieldOfView,
                    spot.VerticalViewOffset
                );
            }

            Seal();
        }

        private IEnumerator EnterRoutine(HidingSpot2D spot)
        {
            yield return cabinetMotion.Enter(spot, cabinetCenterAngle, Seal);
            transition = null;
            // 문이 다 닫히기 전에 Seal이 불렸지만, 혹시 동작이 짧게 끝났어도 숨은 상태로 끝낸다.
            if (!sealedIn) Seal();
        }

        private void Seal()
        {
            if (sealedIn || activeSpot == null) return;
            sealedIn = true;
            if (monster != null)
                monster.SetHiddenPlayer(true, MonsterSawEntry);
        }

        private void FixedUpdate()
        {
            if (RaycastPaperView.IsReading || !IsHidden || IsBusy ||
                activeSpot.Type != HidingSpotType.Cabinet ||
                playerMove == null ||
                playerBody == null)
            {
                return;
            }

            float turnInput = playerMove.TurnDir;

            if (Mathf.Abs(turnInput) > 0.01f)
            {
                // PlayerMove의 기본 회전 방향과 같은 부호를 사용합니다.
                cabinetLookOffset +=
                    -turnInput * cabinetTurnSpeed * Time.fixedDeltaTime;

                cabinetLookOffset = Mathf.Clamp(
                    cabinetLookOffset,
                    -cabinetMaxTurnAngle,
                    cabinetMaxTurnAngle
                );
            }
            else
            {
                // 회전 키를 놓으면 정면 방향으로 부드럽게 돌아옵니다.
                cabinetLookOffset = Mathf.MoveTowards(
                    cabinetLookOffset,
                    0f,
                    cabinetReturnSpeed * Time.fixedDeltaTime
                );
            }

            playerBody.MoveRotation(cabinetCenterAngle + cabinetLookOffset);
        }

        private void ExitHiding()
        {
            if (activeSpot == null)
                return;

            // 문을 미는 순간부터 밖에서 보인다.
            sealedIn = false;
            MonsterSawEntry = false;
            if (monster != null)
                monster.SetHiddenPlayer(false, false);

            if (cabinetMotion != null && cabinetMotion.Handles(activeSpot))
            {
                transition = StartCoroutine(ExitRoutine(activeSpot));
                return;
            }

            FinishExit(true);
        }

        private IEnumerator ExitRoutine(HidingSpot2D spot)
        {
            yield return cabinetMotion.Exit(spot, cabinetCenterAngle);
            transition = null;
            FinishExit(false);
        }

        private void FinishExit(bool teleport)
        {
            if (teleport)
            {
                Transform exitPoint = activeSpot.ExitPoint;
                transform.SetPositionAndRotation(
                    exitPoint.position,
                    exitPoint.rotation == Quaternion.identity
                        ? rotationBeforeHiding
                        : exitPoint.rotation
                );
            }

            activeSpot = null;
            sealedIn = false;
            cabinetLookOffset = 0f;

            playerMove.CanMove = true;

            if (raycastRenderer != null)
                raycastRenderer.ResetHideView();
        }

        // 붙잡힘·장면 전환처럼 연출이 끼어들 때: 동작 없이 바로 밖으로 꺼낸다. 들어가는 도중이어도 된다.
        public void LeaveNow()
        {
            if (activeSpot == null)
                return;

            if (transition != null)
            {
                StopCoroutine(transition);
                transition = null;
            }

            if (cabinetMotion != null)
                cabinetMotion.Abort(activeSpot);

            MonsterSawEntry = false;
            if (monster != null)
                monster.SetHiddenPlayer(false, false);

            FinishExit(true);
        }

        private void OnDisable()
        {
            LeaveNow();
        }
    }
}
