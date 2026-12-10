using System;
using Hyunwoo._Scripts.RenderObjects;
using UnityEngine;
using Hyunwoo.Raycasting2D.Scripts;

namespace Hyunwoo.ClaudeGame
{
    // 정점은 맵 단위의 로컬 좌표로 저장한다. 움직이면 위치와 방향만 다시 계산한다.
    [RequireComponent(typeof(RaycastMesh2D))]
    public abstract class BakedPropGeometry : MonoBehaviour
    {
        [SerializeField, HideInInspector] private Vector3[] points, normals;
        [SerializeField, HideInInspector] private Vector2[] uv;
        [SerializeField, HideInInspector] private float[] tint;
        [SerializeField, HideInInspector] private int[] triangles;

        private RaycastMesh2D _mesh;
        protected abstract float FloorOffset { get; }
        protected virtual bool CenterOnPivot => false;

        protected void OnEnable()
        {
            if (!Application.isPlaying) return;
            _mesh = GetComponent<RaycastMesh2D>();
#if UNITY_EDITOR
            // 이전 씬, 새로 배치한 소품, 플레이 중 인스펙터 수정도 같은 모양을 사용한다.
            Bake();
            _settingsChanged = false;
#endif
            LoadShape();
        }

        protected void Update()
        {
#if UNITY_EDITOR
            if (_settingsChanged)
            {
                _settingsChanged = false;
                Bake();
                LoadShape();
                return;
            }
#endif
            if (transform.hasChanged && _mesh.VertexCount > 0) UpdatePose();
        }

        private void LoadShape()
        {
            if (points == null || points.Length == 0) return;
            _mesh.Allocate(points.Length, triangles, uv);
            Array.Copy(tint, _mesh.Tint, tint.Length);
            UpdatePose();
        }

        private void UpdatePose()
        {
            Vector2 right = transform.right, up = transform.up, pivot = transform.position;
            Vector3 scale = transform.lossyScale;
            float sx = Mathf.Abs(scale.x), sy = Mathf.Abs(scale.y);
            float heightScale = (sx + sy) * 0.5f;
            Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
            float low = float.MaxValue, high = float.MinValue, radius = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 local = points[i];
                Vector2 offset = right * (local.x * sx) + up * (local.y * sy);
                Vector2 world = pivot + offset;
                float z = FloorOffset + local.z * heightScale;
                _mesh.Vertices[i] = new Vector3(world.x, world.y, z);
                Vector3 n = normals[i];
                Vector2 direction = right * n.x + up * n.y;
                _mesh.Normals[i] = new Vector3(direction.x, direction.y, n.z);
                min = Vector2.Min(min, world);
                max = Vector2.Max(max, world);
                low = Mathf.Min(low, z);
                high = Mathf.Max(high, z);
                if (CenterOnPivot) radius = Mathf.Max(radius, offset.sqrMagnitude);
            }
            Vector2 center = CenterOnPivot ? pivot : (min + max) * 0.5f;
            _mesh.BoundsCenter = new Vector3(center.x, center.y, (low + high) * 0.5f);
            _mesh.BoundsRadius = CenterOnPivot ? Mathf.Sqrt(radius) + 0.05f : Vector2.Distance(min, max) * 0.5f + 0.02f;
            _mesh.MinZ = low;
            _mesh.MaxZ = high;
            transform.hasChanged = false;
        }

#if UNITY_EDITOR
        private bool _settingsChanged;
        protected void OnValidate() => _settingsChanged = true;
        public abstract void Bake();

        protected void StoreShape(Vector3[] vertices, Vector3[] directions, Vector2[] coordinates, float[] brightness, int[] faces)
        {
            points = vertices;
            normals = directions;
            uv = coordinates;
            tint = brightness;
            triangles = faces;
        }
#endif
    }

#if UNITY_EDITOR
    // 플레이어에 포함될 씬 복사본에 소품의 메시 데이터를 저장한다.
    public sealed class LowPolyGeometryBake : UnityEditor.Build.IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
        {
            if (report == null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (BakedPropGeometry prop in root.GetComponentsInChildren<BakedPropGeometry>(true))
                    prop.Bake();
        }
    }
#endif
}
