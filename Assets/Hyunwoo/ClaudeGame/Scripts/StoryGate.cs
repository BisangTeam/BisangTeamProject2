using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 이야기 진행 전까지 잠가 두는 문. 잠긴 동안에는 RaycastDoor2D를 꺼서 F/E/W가 통하지 않게 한다.
    [RequireComponent(typeof(RaycastDoor2D))]
    public sealed class StoryGate : MonoBehaviour
    {
        [SerializeField] private bool locked = true;
        [SerializeField] private string lockedMessage = "잠겨 있다.";

        private RaycastDoor2D _door;

        public bool Locked => locked;
        public string LockedMessage => lockedMessage;
        public RaycastDoor2D Door => _door != null ? _door : _door = GetComponent<RaycastDoor2D>();

        private void Awake() => Door.enabled = !locked;

        public void Unlock(bool open)
        {
            locked = false;
            Door.enabled = true;
            if (open) Door.SetOpen(true);
        }

        public void Lock(string message)
        {
            locked = true;
            lockedMessage = message;
            Door.RestoreOpen(false);
            Door.enabled = false;
        }
    }
}
