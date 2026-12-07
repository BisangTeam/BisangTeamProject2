    using UnityEngine;

    public class MineMap : MonoBehaviour
    {
        private Camera _camera;
        public float ViewSize { get; private set; } = 2f;
        
        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        public void SetViewSize(float size)
        {
            ViewSize = Mathf.Max(0f, size);
            if (_camera.enabled) _camera.orthographicSize = Mathf.Max(0.01f, ViewSize);
        }
    }
