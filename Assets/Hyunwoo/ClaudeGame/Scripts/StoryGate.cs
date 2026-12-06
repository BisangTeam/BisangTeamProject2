using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.AI;

namespace Hyunwoo.ClaudeGame
{
    // 이야기 진행 전까지 RaycastDoor2D를 꺼 두는 문.
    // 열쇠를 정해 두면 그 소지품을 가지고 F를 눌러 열 수 있다. 장애물을 연결하면 잠긴 동안 07도 못 지나간다.
    [RequireComponent(typeof(RaycastDoor2D))]
    public sealed class StoryGate : MonoBehaviour
    {
        [SerializeField] private bool locked = true;
        [SerializeField] private string lockedMessage = "잠겨 있다.";
        [SerializeField] private string requiredItem;
        [SerializeField] private bool consumeItem;
        [SerializeField] private string unlockMessage;
        [SerializeField] private NavMeshObstacle block;

        private RaycastDoor2D _door;

        public bool Locked => locked;
        public string LockedMessage => lockedMessage;
        public RaycastDoor2D Door => _door != null ? _door : _door = GetComponent<RaycastDoor2D>();

        private void Awake()
        {
            Door.enabled = !locked;
            UpdateBlock();
        }

        public void Unlock(bool open)
        {
            locked = false;
            Door.enabled = true;
            if (open) Door.SetOpen(true);
            UpdateBlock();
        }

        public void Lock(string message)
        {
            locked = true;
            lockedMessage = message;
            Door.RestoreOpen(false);
            Door.enabled = false;
            UpdateBlock();
        }

        public bool TryUnlockWith(KeyRing keyRing)
        {
            if (!locked || string.IsNullOrEmpty(requiredItem) || keyRing == null || !keyRing.Has(requiredItem)) return false;
            if (consumeItem) keyRing.Take(requiredItem);
            Unlock(true);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Clunk, transform.position, 0.9f, 1.2f);
            if (!string.IsNullOrEmpty(unlockMessage) && HudOverlay.Instance != null) HudOverlay.Instance.Toast(unlockMessage);
            return true;
        }

        private void UpdateBlock()
        {
            if (block != null) block.enabled = locked;
        }
    }
}
