using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo.BloodPack
{
    // 장기와 의료 도구에 마우스를 올리면 실루엣을 따라 저해상도 한 픽셀짜리 흰 선을 두른다.
    // 선은 대상 이미지와 같은 부모의 맨 앞에 만든 이미지가 HoverOutline 셰이더로 그린다.
    // 맨 앞(가장 먼저 그려지는 자리)에 두므로 주사기 몸통과 밀대처럼 겹친 조각의 안쪽 선은 조각이 덮고 바깥 윤곽만 남는다.
    [DefaultExecutionOrder(1000)] // 심장 GIF와 장기 움직임이 스프라이트와 위치를 바꾼 뒤에 따라간다.
    public sealed class MedicalHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string MaterialPath = "HoverOutline";
        private const string ShaderName = "Hyunwoo/UI/HoverOutline";
        private const float TrembleSeconds = 0.18f;

        [SerializeField] private Graphic[] images;
        [SerializeField] private bool organ;

        [Header("아웃라인")]
        [SerializeField] private Color lineColor = Color.white;
        [Tooltip("장기에 마우스를 올렸을 때 윤곽선의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float organHoverAlpha = 0.8f;
        [Tooltip("평소 선의 진하기. 0이면 마우스를 올렸을 때만 보인다. 1보다 작으면 디더링 때문에 점선처럼 보인다")]
        [SerializeField, Range(0f, 1f)] private float restAlpha = 0f;
        [Tooltip("마우스를 올렸다 내렸을 때 진하기가 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.06f;

        private static Material _lineMaterial;
        private Image[] _lines;
        private Quaternion _restRotation;
        private float _remaining;
        private bool _hovered;
        private float _level;

        private void Awake()
        {
            Material material = LineMaterial();
            _lines = new Image[images != null ? images.Length : 0];
            if (material == null) return;

            for (int i = 0; i < _lines.Length; i++)
            {
                if (images[i] is not Image source) continue;
                var go = new GameObject(source.name + " Outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HoverOutlineMesh));
                go.layer = source.gameObject.layer;
                var rect = (RectTransform)go.transform;
                rect.SetParent(source.rectTransform.parent, false);
                rect.SetAsFirstSibling();

                var line = go.GetComponent<Image>();
                line.material = material;
                line.raycastTarget = false;
                line.maskable = source.maskable;
                line.type = Image.Type.Simple;
                line.useSpriteMesh = false;
                _lines[i] = line;
                Follow(i);

                // 넓힌 사각형에 원래 UV 범위를 실어 보내야 한다.
                Canvas canvas = source.canvas;
                if (canvas != null)
                    canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            }
            Apply(0f);
        }

        private static Material LineMaterial()
        {
            if (_lineMaterial != null) return _lineMaterial;
            _lineMaterial = Resources.Load<Material>(MaterialPath);
            if (_lineMaterial == null)
            {
                Shader shader = Shader.Find(ShaderName);
                if (shader != null) _lineMaterial = new Material(shader) { name = "HoverOutline (runtime)" };
            }
            return _lineMaterial;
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
            if (_lines == null) return;
            float hoverAlpha = organ ? organHoverAlpha : 1f;
            float alpha = Mathf.Lerp(restAlpha, hoverAlpha, level);
            for (int i = 0; i < _lines.Length; i++)
            {
                Image line = _lines[i];
                if (line == null) continue;
                Graphic source = images[i];
                Color color = lineColor;
                color.a *= alpha * source.color.a;
                bool visible = color.a > 0.004f && source.isActiveAndEnabled && line.sprite != null;
                if (line.enabled != visible) line.enabled = visible;
                if (visible && line.color != color) line.color = color;
            }
        }

        // 대상 이미지의 자리, 크기, 스프라이트를 그대로 따라간다. 바뀐 값만 넣어 매 프레임 메시를 다시 만들지 않는다.
        private void Follow(int i)
        {
            Image line = _lines[i];
            if (line == null || images[i] is not Image source) return;
            RectTransform from = source.rectTransform, to = line.rectTransform;
            if (to.parent != from.parent)
            {
                to.SetParent(from.parent, false);
                to.SetAsFirstSibling();
            }
            if (to.anchorMin != from.anchorMin) to.anchorMin = from.anchorMin;
            if (to.anchorMax != from.anchorMax) to.anchorMax = from.anchorMax;
            if (to.pivot != from.pivot) to.pivot = from.pivot;
            if (to.sizeDelta != from.sizeDelta) to.sizeDelta = from.sizeDelta;
            if (to.anchoredPosition3D != from.anchoredPosition3D) to.anchoredPosition3D = from.anchoredPosition3D;
            if (to.localRotation != from.localRotation) to.localRotation = from.localRotation;
            if (to.localScale != from.localScale) to.localScale = from.localScale;
            if (line.sprite != source.sprite) line.sprite = source.sprite;
            if (line.preserveAspect != source.preserveAspect) line.preserveAspect = source.preserveAspect;
        }

        private void LateUpdate()
        {
            if (_lines != null)
                for (int i = 0; i < _lines.Length; i++) Follow(i);

            float target = _hovered ? 1f : 0f;
            _level = Mathf.MoveTowards(_level, target, Time.unscaledDeltaTime / fadeSeconds);
            Apply(_level);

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
            if (_lines == null) return;
            foreach (Image line in _lines)
                if (line != null) line.enabled = false;
        }

        private void OnEnable()
        {
            Apply(_level);
        }

        private void OnDestroy()
        {
            if (_lines == null) return;
            foreach (Image line in _lines)
                if (line != null) Destroy(line.gameObject);
        }
    }
}
