using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo.HumanBodySystem.Motion
{
    // 포인터 방향과 혈액량을 눈알 셰이더에 전달한다.
    public sealed class EyeGazeMotion : OrganMotion
    {
        [Header("눈알")]
        [SerializeField, Tooltip("눈알 그림(Frame). 이 그림에만 회전 셰이더를 씌운다.")]
        private Image eyeball;
        [SerializeField] private Shader gazeShader;
        [SerializeField, Tooltip("그림 안 눈알 중심 (0~1)")] private Vector2 sphereCenter = new(0.5f, 0.5f);
        [SerializeField, Range(0.1f, 0.5f), Tooltip("그림 안 눈알 반지름 (너비 대비)")] private float sphereRadius = 0.493f;

        [Header("시선")]
        [SerializeField, Range(0f, 50f), Tooltip("혈액이 가득 찼을 때의 최대 시선 각도")] private float maxGazeAngle = 11.7f;
        [SerializeField, Range(0f, 1f), Tooltip("혈액이 비었을 때 시선 범위 (최대 각도 대비). 혈액이 찰수록 최대 각도까지 늘어난다.")]
        private float emptyReach = 0.2f;
        [SerializeField, Min(0.1f), Tooltip("좌우·아래 끝까지 돌아가는 거리 (눈 반지름 배수)")] private float followDistance = 4f;
        [SerializeField, Min(0.1f), Tooltip("위쪽 끝까지 돌아가는 거리 (눈 반지름 배수). 눈이 화면 위쪽에 있어 포인터가 눈보다 높이 갈 여유가 적으므로, 위로는 조금만 올라가도 끝까지 올려다본다.")]
        private float upFollowDistance = 1.5f;
        [SerializeField, Min(0f), Tooltip("시선 방향으로 밀리는 거리")] private float socketShift = 0.2f;

        [Header("혈액")]
        [SerializeField, Min(0f), Tooltip("박동 팽창")] private float pulseSwell = 0.025f;
        [SerializeField, Min(0f), Tooltip("빈 혈액 시선 처짐 각도. 위를 보는 각도에서 그대로 빠지므로 빈 혈액 시선 범위보다 작게 둔다.")] private float emptyDroop = 0.5f;

        private static readonly int GazeId = Shader.PropertyToID("_Gaze");
        private static readonly int SphereId = Shader.PropertyToID("_EyeSphere");

        private Material _material;
        private Material _originalMaterial;
        private Camera _canvasCamera;
        private Vector2 _gaze;

        protected override void Awake()
        {
            base.Awake();
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                _canvasCamera = canvas.rootCanvas.worldCamera;
            if (eyeball == null) return;

            _originalMaterial = eyeball.material == eyeball.defaultMaterial ? null : eyeball.material;
            if (gazeShader != null && gazeShader.isSupported)
                _material = new Material(gazeShader) { name = "Eyeball Gaze (Instance)", hideFlags = HideFlags.DontSave };
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _gaze = Vector2.zero;
            if (_material == null) return;
            eyeball.material = _material;
            ApplySphere();
            _material.SetVector(GazeId, Vector4.zero);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_material != null && eyeball != null) eyeball.material = _originalMaterial;
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        protected override OrganPose Evaluate(float deltaTime)
        {
            Vector2 direction = PointerDirection();
            float reach = maxGazeAngle * Mathf.Lerp(emptyReach, 1f, Vitality);
            Vector2 aim = direction * reach;
            aim.y -= emptyDroop * (1f - Vitality);
            float followTime = Mathf.Lerp(0.3f, 0.06f, Vitality);
            _gaze = Vector2.Lerp(_gaze, Vector2.ClampMagnitude(aim, 55f), deltaTime / followTime);
            if (_material != null)
                _material.SetVector(GazeId, new Vector4(_gaze.x * Mathf.Deg2Rad, _gaze.y * Mathf.Deg2Rad, 0f, 0f));

            OrganPose pose = OrganPose.Rest;
            pose.Offset = _gaze * (socketShift / Mathf.Max(1f, maxGazeAngle));
            pose.Scale = Vector2.one * (1f + pulseSwell * Pulse);
            return pose;
        }

        private Vector2 PointerDirection()
        {
            if (Mouse.current == null || eyeball == null) return Vector2.zero;
            RectTransform eye = eyeball.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(eye, Mouse.current.position.ReadValue(), _canvasCamera, out Vector2 point))
                return Vector2.zero;

            Rect rect = eye.rect;
            if (rect.width <= 0f || !float.IsFinite(point.x) || !float.IsFinite(point.y)) return Vector2.zero;
            Vector2 center = rect.min + Vector2.Scale(sphereCenter, rect.size);
            float radius = Mathf.Max(0.01f, sphereRadius * rect.width);
            Vector2 offset = (point - center) / radius;
            float verticalDistance = offset.y > 0f ? upFollowDistance : followDistance;
            Vector2 direction = new Vector2(Mathf.Clamp(offset.x / followDistance, -1f, 1f), Mathf.Clamp(offset.y / verticalDistance, -1f, 1f));
            return Vector2.ClampMagnitude(direction, 1f);
        }

        /// <summary>셰이더에 스프라이트 안 눈알 구의 위치를 텍스처 좌표로 알려 준다.</summary>
        private void ApplySphere()
        {
            Sprite sprite = eyeball.overrideSprite;
            if (sprite == null || sprite.texture == null) return;

            Rect area = sprite.packed && sprite.packingMode == SpritePackingMode.Tight ? sprite.rect : sprite.textureRect;
            float width = sprite.texture.width;
            float height = sprite.texture.height;
            Vector2 center = area.position + Vector2.Scale(sphereCenter, area.size);
            float radius = sphereRadius * area.width;
            _material.SetVector(SphereId, new Vector4(center.x / width, center.y / height, radius / width, radius / height));
        }
    }
}
