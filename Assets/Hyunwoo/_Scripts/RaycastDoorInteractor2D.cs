using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public class RaycastDoorInteractor2D : MonoBehaviour
    {
        [SerializeField] private LayerMask wallMask;
        [SerializeField, Min(0.01f)] private float interactionDistance = 1.6f;
        [SerializeField] private RaycastRenderer2D raycastRenderer;
        [SerializeField] private PlayerMove playerMove;
        [SerializeField] private Text doorPromptLabel;
        [SerializeField, Min(0.05f)] private float holdToPeekTime = 0.2f;
        [SerializeField, Range(10f, 60f)] private float peekFieldOfView = 30f;

        private RaycastDoor2D pendingPeekDoor;
        private bool isPeeking;
        private bool canMoveBeforePeek;
        private float interactionPressedAt;
        private int consumedFrame = -1;

        private readonly RaycastHit2D[] _hits = new RaycastHit2D[16];

        private void LateUpdate()
        {
            if (doorPromptLabel == null || !doorPromptLabel.isActiveAndEnabled) return;
            bool canInteract = Time.timeScale > 0f && !RaycastPaperView.IsReading &&
                               (playerMove == null || playerMove.CanMove) && consumedFrame != Time.frameCount;
            RaycastDoor2D door = canInteract ? FindInteractionDoor() : null;
            doorPromptLabel.text = door != null ? door.InteractionPrompt : string.Empty;
        }

        private void OnDisable()
        {
            if (doorPromptLabel != null) doorPromptLabel.text = string.Empty;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || RaycastPaperView.IsReading || Time.timeScale <= 0f || consumedFrame == Time.frameCount)
            {
                if (!isPeeking || keyboard == null || !keyboard.fKey.isPressed)
                {
                    EndPeek();
                    pendingPeekDoor = null;
                }
                return;
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                HidingController2D hiding =
                    GetComponent<HidingController2D>();

                if (hiding != null && hiding.TryHandleInteraction())
                    return;

                if (playerMove != null && !playerMove.CanMove) return;
                RaycastDoor2D door = FindInteractionDoor();
                if (door == null || !door.isActiveAndEnabled) return;

                if (door.CanPeek && door.IsClosed)
                {
                    pendingPeekDoor = door;
                    interactionPressedAt = Time.time;
                    return;
                }

                door.Toggle();
                return;
            }

            if (pendingPeekDoor == null)
            {
                if (playerMove != null && !playerMove.CanMove) return;
                if (keyboard.eKey.wasPressedThisFrame)
                    TryInteract();
                return;
            }

            if (keyboard.fKey.isPressed)
            {
                if (!isPeeking &&
                    Time.time - interactionPressedAt >= holdToPeekTime)
                {
                    BeginPeek(pendingPeekDoor);
                }

                return;
            }

            if (isPeeking)
            {
                EndPeek();
            }
            else if (pendingPeekDoor != null && pendingPeekDoor.IsClosed)
            {
                pendingPeekDoor.Toggle();
            }

            pendingPeekDoor = null;
        }

        public bool TryInteract()
        {
            if (RaycastPaperView.IsReading) return false;
            RaycastDoor2D door = FindInteractionDoor();
            if (door == null || !door.isActiveAndEnabled || !door.CanToggle) return false;
            door.Toggle();
            return true;
        }

        public void ConsumeInputThisFrame() => consumedFrame = Time.frameCount;

        public RaycastDoor2D FindInteractionDoor()
        {
            Physics2D.SyncTransforms();
            var filter = new ContactFilter2D();
            filter.SetLayerMask(wallMask);
            filter.useTriggers = false;
            Collider2D nearest = ClosestBlocker(transform.up, interactionDistance, filter);
            RaycastDoor2D door = nearest != null ? nearest.GetComponentInParent<RaycastDoor2D>() : null;
            if (door != null) return door;

            RaycastDoor2D selected = null;
            float closest = interactionDistance;
            foreach (RaycastDoor2D candidate in RaycastDoor2D.Active)
            {
                if (candidate == null || !candidate.CanToggle || candidate.OpenAmount <= 0f ||
                    candidate.gameObject.scene != gameObject.scene) continue;

                Vector2 offset = candidate.InteractionPosition - (Vector2)transform.position;
                float distance = offset.magnitude;
                if (distance < 0.001f || distance > closest) continue;
                Vector2 direction = offset / distance;
                if (Vector2.Dot(transform.up, direction) < 0.85f) continue;

                Collider2D blocker = ClosestBlocker(direction, Mathf.Max(0f, distance - 0.01f), filter);
                if (blocker != null && blocker.GetComponentInParent<RaycastDoor2D>() != candidate) continue;
                selected = candidate;
                closest = distance;
            }
            return selected;
        }

        private Collider2D ClosestBlocker(Vector2 direction, float range, ContactFilter2D filter)
        {
            int count = Physics2D.Raycast(transform.position, direction, filter, _hits, range);
            Collider2D nearest = null;
            float distance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _hits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform) || hit.gameObject.scene != gameObject.scene) continue;
                if (_hits[i].distance >= distance) continue;
                nearest = hit;
                distance = _hits[i].distance;
            }

            return nearest;
        }
        
        private void BeginPeek(RaycastDoor2D door)
        {
            if (raycastRenderer == null || playerMove == null)
                return;

            isPeeking = true;
            canMoveBeforePeek = playerMove.CanMove;
            playerMove.CanMove = false;

            raycastRenderer.SetPeekDoor(door);
            raycastRenderer.SetHideView(peekFieldOfView, 0f);
        }

        private void EndPeek()
        {
            if (!isPeeking)
                return;

            isPeeking = false;

            if (playerMove != null)
                playerMove.CanMove = canMoveBeforePeek;

            if (raycastRenderer != null)
            {
                raycastRenderer.SetPeekDoor(null);
                raycastRenderer.ResetHideView();
            }
        }
    }
}
