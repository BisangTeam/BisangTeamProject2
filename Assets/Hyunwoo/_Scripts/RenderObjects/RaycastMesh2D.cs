using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo._Scripts.RenderObjects
{
    public sealed class RaycastMesh2D : MonoBehaviour
    {
        [SerializeField] private Texture2D texture;
        [SerializeField] private RaycastSprite2D pickAs;

        private static readonly List<RaycastMesh2D> ActiveMeshes = new();
        public static IReadOnlyList<RaycastMesh2D> Active => ActiveMeshes;

        public Vector3[] Vertices { get; private set; } = System.Array.Empty<Vector3>();
        public Vector3[] Normals { get; private set; } = System.Array.Empty<Vector3>();
        public Vector2[] Uv { get; private set; } = System.Array.Empty<Vector2>();
        public float[] Tint { get; private set; } = System.Array.Empty<float>();
        public int[] Triangles { get; private set; } = System.Array.Empty<int>();
        public int VertexCount { get; private set; }

        public Vector3 BoundsCenter { get; set; }
        public float BoundsRadius { get; set; } = 1f;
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

        public bool Visible { get; set; } = true;

        public bool ShouldDraw => isActiveAndEnabled && Visible && VertexCount > 0 && Triangles.Length > 0 &&
                                  (pickAs == null || pickAs.isActiveAndEnabled);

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
