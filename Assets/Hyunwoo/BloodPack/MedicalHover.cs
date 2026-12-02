using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo.BloodPack
{
    public sealed class MedicalHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Graphic[] images;
        [SerializeField] private bool organ;

        [Header("아웃라인")]
        [Tooltip("평소 테두리 두께(px)")]
        [SerializeField, Min(0f)] private float outlineWidth = 0.75f;
        [SerializeField] private Color restColor = new(1f, 1f, 1f, 0.3f);
        [Tooltip("마우스를 올렸을 때 안쪽 테두리 색")]
        [SerializeField] private Color hoverColor = new(1f, 1f, 1f, 1f);
        [Tooltip("마우스를 올렸을 때 바깥으로 번지는 빛")]
        [SerializeField] private Color glowColor = new(1f, 1f, 1f, 0.35f);
        [SerializeField, Min(0f)] private float glowWidth = 2f;
        [Tooltip("올렸다 내렸을 때 색이 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.08f;

        private const float TrembleSeconds = 0.18f;
        private Outline[] _outlines;
        private Outline[] _glows;
        private Quaternion _restRotation;
        private float _remaining;
        private bool _hovered;
        private float _level;

        private void Awake()
        {
            _outlines = new Outline[images.Length];
            _glows = new Outline[images.Length];
            for (int i = 0; i < images.Length; i++)
            {
                // 바깥 빛을 먼저 그리고 그 위에 또렷한 테두리를 얹는다.
                var glow = images[i].gameObject.AddComponent<Outline>();
                glow.effectDistance = new Vector2(glowWidth, -glowWidth);
                glow.useGraphicAlpha = true;
                _glows[i] = glow;

                var outline = images[i].gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(outlineWidth, -outlineWidth);
                outline.useGraphicAlpha = true;
                _outlines[i] = outline;
            }
            Apply(0f);
        }

        public void SetHovered(bool hovered)
        {
            if (_hovered == hovered) return;
            _hovered = hovered;

            if (!organ || !hovered) return;
            if (_remaining <= 0f) _restRotation = transform.localRotation;
            _remaining = TrembleSeconds;
        }

        // 0 = 평소, 1 = 마우스를 올림
        private void Apply(float level)
        {
            Color glow = glowColor;
            glow.a *= level;
            Color line = Color.Lerp(restColor, hoverColor, level);
            float width = Mathf.Lerp(outlineWidth, outlineWidth + 0.5f, level);
            for (int i = 0; i < _outlines.Length; i++)
            {
                if (_outlines[i] == null) continue;
                _outlines[i].effectColor = line;
                _outlines[i].effectDistance = new Vector2(width, -width);
                _glows[i].effectColor = glow;
                _glows[i].enabled = level > 0.01f;
            }
        }

        private void Update()
        {
            float target = _hovered ? 1f : 0f;
            if (!Mathf.Approximately(_level, target))
            {
                _level = Mathf.MoveTowards(_level, target, Time.unscaledDeltaTime / fadeSeconds);
                Apply(_level);
            }

            if (_remaining <= 0f) return;
            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
            float t = 1f - _remaining / TrembleSeconds;
            float angle = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 1.65f;
            transform.localRotation = _restRotation * Quaternion.Euler(0f, 0f, angle);
        }

        public void OnPointerEnter(PointerEventData data) { if (!organ) SetHovered(true); }
        public void OnPointerExit(PointerEventData data) { if (!organ) SetHovered(false); }

        private void OnDisable()
        {
            if (_remaining > 0f) transform.localRotation = _restRotation;
            _remaining = 0f;
            SetHovered(false);
            _level = 0f;
            if (_outlines != null) Apply(0f);
        }
    }
}
