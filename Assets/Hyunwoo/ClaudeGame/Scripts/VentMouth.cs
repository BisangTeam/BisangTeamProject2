using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 방 벽 아래쪽의 환기구 철망. 바라보고 F를 누르면 철망을 떼고 기어 들어간다 (VentCrawler).
    // 처음 뗀 뒤로는 뜯긴 구멍 그림으로 바뀌고, 다시 드나들 때는 철망을 떼는 시간이 짧다.
    // 덕트 안에서 이 구멍 칸에 닿으면 VentCrawler가 '나가기'를 띄운다.
    public sealed class VentMouth : FacingInteractable
    {
        [Tooltip("덕트 안의 구멍 칸 가운데 (월드)")]
        [SerializeField] private Vector2 ventPoint;
        [Tooltip("방에서 철망 앞에 쪼그려 앉는 자리와 방향 (나올 때 서는 곳)")]
        [SerializeField] private Transform roomPoint;
        [SerializeField] private GameObject closedLook;
        [SerializeField] private GameObject openLook;
        [SerializeField] private string roomName;

        public Vector2 VentPoint => ventPoint;
        public Vector2 RoomPoint => roomPoint != null ? (Vector2)roomPoint.position : (Vector2)transform.position;
        public float RoomFacing => roomPoint != null ? roomPoint.eulerAngles.z : transform.eulerAngles.z;
        public bool Opened { get; private set; }
        public string RoomName => roomName;

        public override bool CanInteract => base.CanInteract && !VentCrawler.Inside && VentCrawler.Instance != null &&
                                            !VentCrawler.Instance.Busy;

        public void Setup(Vector2 vent, Transform room, GameObject closed, GameObject open, string name)
        {
            ventPoint = vent;
            roomPoint = room;
            closedLook = closed;
            openLook = open;
            roomName = name;
            prompt = "환풍구로 들어가기";
        }

        private void Awake() => SetOpen(false);

        public void SetOpen(bool open)
        {
            Opened = open;
            if (closedLook != null) closedLook.SetActive(!open);
            if (openLook != null) openLook.SetActive(open);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (VentCrawler.Instance != null) VentCrawler.Instance.Enter(this);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
            Gizmos.DrawLine(transform.position, ventPoint);
            Gizmos.DrawWireCube(ventPoint, new Vector3(0.45f, 0.45f, 0.01f));
        }
    }
}
