using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 레이캐스트 화면에 그리는 입체(삼각형 메시). 빌보드(RaycastSprite2D)처럼 늘 정면을 보는 그림이 아니라
    // 옆·뒤·위에서 보면 그 모습대로 보인다. RaycastMeshRenderer2D가 벽·상자를 그린 깊이 버퍼에 맞춰 그린다.
    //
    // 좌표: x, y는 맵 평면(월드), z는 바닥에서의 높이(벽 높이와 같은 단위). 정점은 매 프레임 다른 스크립트가 채운다.
    // 씬에 하나도 없으면 렌더러는 아무것도 하지 않는다.
    public sealed class RaycastMesh2D : MonoBehaviour
    {
        [Tooltip("메시 색. Read/Write가 켜져 있어야 한다. 알파 0인 곳은 뚫린다.")]
        [SerializeField] private Texture2D texture;
        [Tooltip("선택. 화면의 이 메시 픽셀을 이 스프라이트가 그린 것으로 적는다 (클릭·눈 맞춤 검사가 이 스프라이트를 찾는다). " +
                 "이 스프라이트가 꺼져 있으면 메시도 그리지 않는다.")]
        [SerializeField] private RaycastSprite2D pickAs;

        private static readonly List<RaycastMesh2D> ActiveMeshes = new();
        public static IReadOnlyList<RaycastMesh2D> Active => ActiveMeshes;

        // 월드 정점 (x, y 평면 + z 높이)
        public Vector3[] Vertices { get; private set; } = System.Array.Empty<Vector3>();
        public Vector3[] Normals { get; private set; } = System.Array.Empty<Vector3>();
        public Vector2[] Uv { get; private set; } = System.Array.Empty<Vector2>();
        // 정점마다 곱하는 밝기 (오목한 곳을 어둡게 하는 따위). 1이면 그대로.
        public float[] Tint { get; private set; } = System.Array.Empty<float>();
        public int[] Triangles { get; private set; } = System.Array.Empty<int>();
        public int VertexCount { get; private set; }

        // 렌더러가 화면에 없는 메시를 빨리 거른다. Vertices를 채운 쪽이 함께 넣는다.
        public Vector3 BoundsCenter { get; set; }
        public float BoundsRadius { get; set; } = 1f;
        // 정점 높이(z)의 범위. 모르면 무한대 그대로 두며, 그때 렌더러는 가려졌는지 볼 때 화면 위아래 줄을 다 본다.
        public float MinZ { get; set; } = float.NegativeInfinity;
        public float MaxZ { get; set; } = float.PositiveInfinity;

        public Texture2D Texture
        {
            get => texture;
            set => texture = value;
        }

        public RaycastSprite2D PickAs
        {
            get => pickAs;
            set => pickAs = value;
        }

        // 거울·환풍구처럼 다른 자리에서 그릴 때 이 메시를 빼고 싶으면 false
        public bool Visible { get; set; } = true;

        public bool ShouldDraw => isActiveAndEnabled && Visible && VertexCount > 0 && Triangles.Length > 0 &&
                                  (pickAs == null || pickAs.isActiveAndEnabled);

        // 정점 수와 삼각형을 정한다. 정점 배열은 다시 만들고, 내용은 매 프레임 채운다.
        public void Allocate(int vertexCount, int[] triangles, Vector2[] uv)
        {
            VertexCount = vertexCount;
            Vertices = new Vector3[vertexCount];
            Normals = new Vector3[vertexCount];
            Tint = new float[vertexCount];
            for (int i = 0; i < vertexCount; i++) Tint[i] = 1f;
            Uv = uv ?? new Vector2[vertexCount];
            Triangles = triangles ?? System.Array.Empty<int>();
        }

        private void OnEnable()
        {
            if (!ActiveMeshes.Contains(this)) ActiveMeshes.Add(this);
        }

        private void OnDisable() => ActiveMeshes.Remove(this);
    }
}
