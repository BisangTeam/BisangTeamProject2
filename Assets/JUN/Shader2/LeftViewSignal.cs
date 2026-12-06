using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Jun.Display
{
    [DisallowMultipleComponent, RequireComponent(typeof(RawImage)), DefaultExecutionOrder(100)]
    public sealed class LeftViewSignal : MonoBehaviour
    {
        private enum Preview { Gameplay, Tracking, TapeWear, Interlacing, All }

        [SerializeField] private bool vhsTracking = true;
        [SerializeField] private bool tapeWear = true;
        [SerializeField] private bool interlacing = true;
        [SerializeField, Tooltip("Play Mode comparison. Gameplay follows capture and eye blood supply.")]
        private Preview preview;
        [SerializeField, HideInInspector] private RawImage worldView;
        [SerializeField, HideInInspector] private RaycastRenderer2D vision;
        [SerializeField, HideInInspector] private GameObject captureHand;
        [SerializeField, HideInInspector] private Shader signalShader;
        [SerializeField, HideInInspector] private Texture2D trackingRamp;

        private static readonly int Signal = Shader.PropertyToID("_Signal");
        private static readonly int Previous = Shader.PropertyToID("_PreviousField");
        private static readonly int CaptureRect = Shader.PropertyToID("_CaptureRect");
        private static readonly int CapturePhase = Shader.PropertyToID("_CapturePhase");
        private static readonly int CaptureCopy = Shader.PropertyToID("_JunCaptureCopy");
        private RawImage overlay, display;
        private Animator face;
        private Material effect, original;
        private Texture2D history, source;
        private Camera sourceCamera;
        private bool gripWasActive, lowVision, fieldActive;
        private int lastCopy = -2, parity;
        private float trackingUntil, wearUntil;
        private const float TrackingDuration = .32f;
        private const float WearDuration = .4f;

        // 선택 사항. 다른 스크립트가 0~1로 넣으면 그만큼 줄이 흔들린다 (RealHyunzun_Main은 07이 가까울수록).
        public float Interference { get; set; }

        // 선택 사항. 추적 띠를 한 번 굴린다 (RealHyunzun_Main은 07과 눈이 마주칠 때).
        public void Roll() => trackingUntil = Time.unscaledTime + TrackingDuration;

        private void OnEnable()
        {
            overlay = GetComponent<RawImage>();
            display = transform.parent ? transform.parent.GetComponentInParent<RawImage>() : null;
            lowVision = vision && vision.EyeVisibility < .46f;
            gripWasActive = captureHand && captureHand.activeInHierarchy;
            trackingUntil = wearUntil = float.NegativeInfinity;
            RenderPipelineManager.beginCameraRendering += RenderCapture;
            RenderPipelineManager.endCameraRendering += RecordField;
        }

        public void TrackFace(Animator animation) => face = animation;

        private void EnsureMaterial()
        {
            if (effect) return;
            effect = new Material(signalShader) { name = "Left View Signal (Runtime)", hideFlags = HideFlags.HideAndDontSave };
            effect.SetTexture("_TrackingRamp", trackingRamp);
        }

        private void LateUpdate()
        {
            if (!worldView || !vision || !signalShader) return;
            float now = Time.unscaledTime;
            bool grip = captureHand && captureHand.activeInHierarchy;
            if (grip && !gripWasActive) trackingUntil = now + TrackingDuration;
            gripWasActive = grip;
            if (vision.EyeVisibility < .46f) lowVision = true;
            if (lowVision && vision.EyeVisibility > .62f)
            {
                lowVision = false;
                wearUntil = now + WearDuration;
            }

            bool gameplay = preview == Preview.Gameplay;
            bool all = preview == Preview.All;
            float band = -1f;
            if (vhsTracking && (gameplay ? now < trackingUntil : all || preview == Preview.Tracking))
                band = gameplay ? Mathf.Clamp01(1f - (trackingUntil - now) / TrackingDuration) : Mathf.Repeat(now, 1f);
            float wear = tapeWear ? (gameplay ? Mathf.Clamp01((wearUntil - now) / WearDuration) :
                (all || preview == Preview.TapeWear ? 1f : 0f)) : 0f;
            if (gameplay) wear = Mathf.Max(wear, Mathf.Clamp01(Interference));
            fieldActive = interlacing && (gameplay ? lowVision : all || preview == Preview.Interlacing)
                && (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0;
            var input = worldView.texture as Texture2D;
            if (!overlay.enabled || !worldView.isActiveAndEnabled || !input || (!fieldActive && wear <= 0f && band < 0f))
            {
                RestoreView();
                return;
            }
            EnsureMaterial();
            if (worldView.material != effect)
            {
                original = worldView.material;
                worldView.material = effect;
            }
            if (fieldActive)
            {
                if (source != input || !history)
                {
                    ReleaseHistory();
                    source = input;
                    history = new Texture2D(input.width, input.height, input.graphicsFormat, TextureCreationFlags.None)
                    { name = "Left View Previous Field", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                      hideFlags = HideFlags.HideAndDontSave };
                    history.Apply(false, true);
                    effect.SetTexture(Previous, history);
                }
                sourceCamera = worldView.canvas.worldCamera;
            }
            else lastCopy = -2;
            effect.SetVector(Signal, new Vector4(band, wear, Mathf.Floor(now * 18f) % 127f,
                fieldActive && lastCopy == Time.frameCount - 1 ? parity : -1));
        }

        private void RecordField(ScriptableRenderContext context, Camera camera)
        {
            if (!fieldActive || camera != sourceCamera || !history || !source || lastCopy == Time.frameCount) return;
            Graphics.CopyTexture(source, history);
            lastCopy = Time.frameCount;
            parity ^= 1;
        }

        // The output camera dithers the finished UI. At this point the face and torso are in the same texture.
        private void RenderCapture(ScriptableRenderContext context, Camera camera)
        {
            if (!face || !face.isActiveAndEnabled || !signalShader || !display || !display.canvas ||
                camera != display.canvas.worldCamera || display.texture is not RenderTexture frame) return;
            float phase = face.GetCurrentAnimatorStateInfo(0).normalizedTime;
            if (phase >= 1f) return;

            Vector2Int PixelAt(Vector2 corner)
            {
                var local = display.rectTransform.InverseTransformPoint(overlay.rectTransform.TransformPoint(corner));
                var uv = Rect.PointToNormalized(display.rectTransform.rect, local);
                uv = display.uvRect.position + Vector2.Scale(uv, display.uvRect.size);
                return Vector2Int.RoundToInt(new Vector2(Mathf.Clamp01(uv.x) * frame.width, Mathf.Clamp01(uv.y) * frame.height));
            }
            var lo = PixelAt(overlay.rectTransform.rect.min);
            var hi = PixelAt(overlay.rectTransform.rect.max);
            if (hi.x <= lo.x || hi.y <= lo.y) return;
            EnsureMaterial();
            effect.SetVector(CaptureRect, new Vector4((float)lo.x/frame.width, (float)lo.y/frame.height,
                                                      (float)hi.x/frame.width, (float)hi.y/frame.height));
            effect.SetFloat(CapturePhase, Mathf.Clamp01(phase));
            var descriptor = frame.descriptor;
            descriptor.depthBufferBits = 0;
            var cmd = CommandBufferPool.Get("Capture CRT tracking");
            cmd.GetTemporaryRT(CaptureCopy, descriptor, FilterMode.Point);
            cmd.Blit(frame, CaptureCopy, effect, 1);
            if ((SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0)
                cmd.CopyTexture(CaptureCopy, 0, 0, lo.x, lo.y, hi.x-lo.x, hi.y-lo.y, frame, 0, 0, lo.x, lo.y);
            else
                cmd.Blit(CaptureCopy, frame);
            cmd.ReleaseTemporaryRT(CaptureCopy);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        private void RestoreView()
        {
            if (effect && worldView && worldView.material == effect) worldView.material = original;
            fieldActive = false;
            lastCopy = -2;
        }

        private void ReleaseHistory()
        {
            if (history) Destroy(history);
            history = source = null;
            lastCopy = -2;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= RenderCapture;
            RenderPipelineManager.endCameraRendering -= RecordField;
            face = null;
            RestoreView();
            ReleaseHistory();
            if (effect) Destroy(effect);
            effect = null;
        }
    }
}
