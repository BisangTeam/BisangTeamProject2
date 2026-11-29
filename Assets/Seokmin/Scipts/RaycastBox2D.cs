using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 바닥(또는 일정 높이)에 놓인 박스 하나.
    // RaycastBoxRenderer2D가 열마다 레이와 박스의 교차를 구해 앞면·윗면·뒷면을 원근 투영으로 그린다.
    // 로컬 기준: transform.right = 폭(size.x), transform.up = 길이(size.y). 회전해도 된다.
    // 단위는 벽 높이(RaycastRenderer2D의 wallHeight)와 같은 월드 단위. 눈높이는 wallHeight * 0.5.
    public class RaycastBox2D : MonoBehaviour
    {
        [Header("크기")]
        [SerializeField] private Vector2 size = new Vector2(0.33f, 0.74f);
        [SerializeField, Min(0f)] private float elevation;
        [SerializeField, Min(0.001f)] private float height = 0.2f;

        [Header("텍스처 (Read/Write 필요, 알파 0은 뚫린 부분)")]
        [Tooltip("+up 쪽 면")] [SerializeField] private Texture2D frontTexture;
        [Tooltip("-up 쪽 면. 비우면 front")] [SerializeField] private Texture2D backTexture;
        [Tooltip("±right 쪽 면. 비우면 front")] [SerializeField] private Texture2D sideTexture;
        [Tooltip("윗면")] [SerializeField] private Texture2D topTexture;

        [Header("텍스처가 비었을 때 쓸 색")]
        [SerializeField] private Color32 fallbackColor = new Color32(170, 166, 154, 255);
        [SerializeField] private bool drawTop = true;

        private static readonly List<RaycastBox2D> ActiveBoxes = new();
        public static IReadOnlyList<RaycastBox2D> Active => ActiveBoxes;

        public Vector2 Size => size;
        public float Elevation => elevation;
        public float Height => height;
        public Texture2D FrontTexture => frontTexture;
        public Texture2D BackTexture => backTexture != null ? backTexture : frontTexture;
        public Texture2D SideTexture => sideTexture != null ? sideTexture : frontTexture;
        public Texture2D TopTexture => topTexture;
        public Color32 FallbackColor => fallbackColor;
        public bool DrawTop => drawTop;

        public void Configure(Vector2 newSize, float newElevation, float newHeight, Color32 color,
            Texture2D front = null, Texture2D back = null, Texture2D side = null, Texture2D top = null,
            bool showTop = true)
        {
            size = newSize;
            elevation = newElevation;
            height = newHeight;
            fallbackColor = color;
            frontTexture = front;
            backTexture = back;
            sideTexture = side;
            topTexture = top;
            drawTop = showTop;
        }

        private void OnEnable()
        {
            if (!ActiveBoxes.Contains(this)) ActiveBoxes.Add(this);
        }

        private void OnDisable()
        {
            ActiveBoxes.Remove(this);
        }

        private void OnDrawGizmos()
        {
            Vector3 c = transform.position;
            Vector3 r = transform.right * (size.x * 0.5f);
            Vector3 u = transform.up * (size.y * 0.5f);
            Gizmos.color = new Color(0.3f, 0.9f, 0.7f, 1f);
            Gizmos.DrawLine(c - r - u, c + r - u);
            Gizmos.DrawLine(c + r - u, c + r + u);
            Gizmos.DrawLine(c + r + u, c - r + u);
            Gizmos.DrawLine(c - r + u, c - r - u);
            Gizmos.DrawLine(c, c + u);   // 앞(+up) 방향 표시
        }
    }
}
