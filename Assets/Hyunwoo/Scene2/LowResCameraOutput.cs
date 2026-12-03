using UnityEngine;
using UnityEngine.Rendering;

namespace Hyunwoo
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-100)]
    public sealed class LowResCameraOutput : MonoBehaviour
    {
        [SerializeField] private Camera outputCamera;

        private Camera _source;
        private RenderTexture _lowRes;
        private RenderTexture _displaySize;

        private void OnEnable()
        {
            _source = GetComponent<Camera>();
            _lowRes = _source.targetTexture;
            UpdateTarget();
            RenderPipelineManager.endCameraRendering += CopyToLowRes;
        }

        private static readonly int PixelGridId = Shader.PropertyToID("_LowResPixelGrid");

        // 화면 크기로 그린 UI가 저해상도 텍스처의 한 픽셀에 몇 픽셀씩 들어가는지. 선처럼 가는 그림이 축소 때 끊기지 않게
        // 이 격자에 맞춰 그리는 셰이더(HoverOutline)가 읽는다. 저해상도에 바로 그리면 1이다.
        public static float PixelGrid { get; private set; } = 1f;

        private void Update() => UpdateTarget();

        private void SetPixelGrid(float grid)
        {
            PixelGrid = Mathf.Max(1f, grid);
            Shader.SetGlobalFloat(PixelGridId, PixelGrid);
        }

        private void UpdateTarget()
        {
            if (_lowRes == null || outputCamera == null || !outputCamera.isActiveAndEnabled)
            {
                _source.targetTexture = null;
                ReleaseDisplayTexture();
                SetPixelGrid(1f);
                return;
            }
            SetPixelGrid((float)Mathf.Max(1, outputCamera.pixelHeight) / _lowRes.height);

            // uGUI and the organ hit tests use this camera's pixel coordinates.
            int width = Mathf.Max(1, outputCamera.pixelWidth);
            int height = Mathf.Max(1, outputCamera.pixelHeight);
            if (width == _lowRes.width && height == _lowRes.height)
            {
                _source.targetTexture = _lowRes;
                ReleaseDisplayTexture();
                return;
            }

            if (_displaySize != null && _displaySize.width == width && _displaySize.height == height) return;

            var descriptor = _lowRes.descriptor;
            descriptor.width = width;
            descriptor.height = height;
            var next = new RenderTexture(descriptor) { name = "QuickDither Scene", filterMode = FilterMode.Point };
            _source.targetTexture = next;
            ReleaseDisplayTexture();
            _displaySize = next;
        }

        private void CopyToLowRes(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _source || _displaySize == null) return;

            var previous = RenderTexture.active;
            Graphics.Blit(_displaySize, _lowRes);
            RenderTexture.active = previous;
        }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= CopyToLowRes;
            _source.targetTexture = _lowRes;
            ReleaseDisplayTexture();
            SetPixelGrid(1f);
        }

        private void ReleaseDisplayTexture()
        {
            if (_displaySize == null) return;
            _displaySize.Release();
            Destroy(_displaySize);
            _displaySize = null;
        }
    }
}
