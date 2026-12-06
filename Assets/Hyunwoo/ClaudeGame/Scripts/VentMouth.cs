using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 방 벽 아래쪽의 환기구 철망. 바라보고 F를 누르면 철망을 떼고 기어 들어간다 (VentCrawler).
    // 처음 뗀 뒤로는 뜯긴 구멍 그림으로 바뀌고, 다시 드나들 때는 철망을 떼는 시간이 짧다.
    // 덕트 안에서 이 구멍 칸에 닿으면 VentCrawler가 '나가기'를 띄운다.
    // 철창이 박힌 환기구(barred)는 드나들 수 없다. 덕트 안에서 철창에 얼굴을 대고 방을 내다볼 수만 있다.
    public sealed class VentMouth : FacingInteractable
    {
        [Tooltip("덕트 안의 구멍 칸 가운데 (월드)")]
        [SerializeField] private Vector2 ventPoint;
        [Tooltip("방에서 철망 앞에 쪼그려 앉는 자리와 방향 (나올 때 서는 곳)")]
        [SerializeField] private Transform roomPoint;
        [SerializeField] private GameObject closedLook;
        [SerializeField] private GameObject openLook;
        [SerializeField] private string roomName;

        [Header("철창 (드나들 수 없고 내다보기만 한다)")]
        [SerializeField] private bool barred;
        [Tooltip("철창 바로 뒤, 눈을 대는 자리. 방 쪽을 본다")]
        [SerializeField] private Transform peekPoint;
        [Tooltip("방에서 보이는 철창. 내다보는 동안은 눈앞이라 끄고 화면에 창살을 따로 그린다")]
        [SerializeField] private GameObject barsLook;
        [Tooltip("철망·구멍을 바닥 높이(0)에서 얼마나 올렸는지 (유닛). 철창을 내다볼 때 눈높이와 창살 높이도 같이 오른다")]
        [SerializeField, Min(0f)] private float openingLift;
        public float OpeningLift => openingLift;

        public Vector2 VentPoint => ventPoint;
        public Vector2 RoomPoint => roomPoint != null ? (Vector2)roomPoint.position : (Vector2)transform.position;
        public float RoomFacing => roomPoint != null ? roomPoint.eulerAngles.z : transform.eulerAngles.z;
        public bool Opened { get; private set; }
        public string RoomName => roomName;
        public bool Barred => barred;
        public Vector2 PeekPoint => peekPoint != null ? (Vector2)peekPoint.position : (Vector2)transform.position;

        public override bool CanInteract => !barred && base.CanInteract && !VentCrawler.Inside && VentCrawler.Instance != null &&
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

        public void SetupBars(Transform peek, GameObject bars)
        {
            barred = true;
            peekPoint = peek;
            barsLook = bars;
            prompt = string.Empty;
        }

        private void Awake() => SetOpen(barred);

        public void SetOpen(bool open)
        {
            Opened = open;
            if (closedLook != null) closedLook.SetActive(!open);
            if (openLook != null) openLook.SetActive(open);
        }

        public void ShowBars(bool on)
        {
            if (barsLook != null) barsLook.SetActive(on);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!barred && VentCrawler.Instance != null) VentCrawler.Instance.Enter(this);
        }
    }
}
