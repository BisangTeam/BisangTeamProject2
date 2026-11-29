using System.Collections.Generic;
using System.Text;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 뇌에 피가 돌면 열람 중인 기록물 본문의 지정 표현에 파란 밑줄을 긋고,
    // 마우스를 올리면 짧은 풀이나 이미 읽은 관련 기록의 원문을 보여 준다.
    // 기존 RaycastPaperView는 건드리지 않고 열린 종이의 본문(TMP)만 바꾼다.
    public sealed class BrainAnnotations : MonoBehaviour
    {
        [SerializeField] private BrainModule brain;
        [SerializeField, Min(0f)] private float activeBlood = 15f;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private List<RecordLinkSO> records = new();

        private RaycastPaperView _view;
        private TextMeshProUGUI _body;
        private RecordLinkSO _current;
        private RectTransform _tip;
        private TextMeshProUGUI _tipText;
        private Canvas _tipCanvas;

        public bool Active => brain != null && brain.BloodGauge > activeBlood;

        private void Update()
        {
            if (!RaycastPaperView.IsReading)
            {
                _current = null;
                HideTip();
                return;
            }

            if (_view == null || !_view.isActiveAndEnabled) FindView();
            if (_body == null) return;

            if (_current == null || (_body.text != _current.Writing && _body.text != Annotated(_current)))
                _current = Match(_body.text);
            if (_current == null)
            {
                HideTip();
                return;
            }

            string wanted = Active ? Annotated(_current) : _current.Writing;
            if (_body.text != wanted)
            {
                int page = _body.pageToDisplay;
                _body.text = wanted;
                _body.pageToDisplay = page;
            }

            if (Active) UpdateTip();
            else HideTip();
        }

        private void FindView()
        {
            _view = FindAnyObjectByType<RaycastPaperView>();
            _body = null;
            if (_view == null) return;
            foreach (TextMeshProUGUI text in _view.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (text.name == "Writing") _body = text;
            // 열람 프리팹은 서식 태그를 끄고 있어서 밑줄·취소선이 글자로 보인다.
            if (_body != null) _body.richText = true;
            BuildTip();
        }

        private RecordLinkSO Match(string text)
        {
            foreach (RecordLinkSO record in records)
            {
                if (record == null) continue;
                if (text == record.Writing || text == Annotated(record)) return record;
            }
            return null;
        }

        private readonly Dictionary<RecordLinkSO, string> _cache = new();

        private string Annotated(RecordLinkSO record)
        {
            if (_cache.TryGetValue(record, out string cached)) return cached;

            string source = record.Writing ?? string.Empty;
            var marks = new List<(int start, int length, int link)>();
            for (int i = 0; i < record.links.Count; i++)
            {
                string term = record.links[i].term;
                if (string.IsNullOrEmpty(term)) continue;
                int at = source.IndexOf(term, System.StringComparison.Ordinal);
                if (at < 0) continue;
                bool overlaps = marks.Exists(m => at < m.start + m.length && m.start < at + term.Length);
                if (!overlaps) marks.Add((at, term.Length, i));
            }
            marks.Sort((a, b) => a.start.CompareTo(b.start));

            string color = HospitalPalette.Hex(HospitalPalette.BrainLink);
            var builder = new StringBuilder(source.Length + marks.Count * 48);
            int cursor = 0;
            foreach (var mark in marks)
            {
                builder.Append(source, cursor, mark.start - cursor);
                builder.Append("<link=\"").Append(mark.link).Append("\"><color=#").Append(color).Append("><u>");
                builder.Append(source, mark.start, mark.length);
                builder.Append("</u></color></link>");
                cursor = mark.start + mark.length;
            }
            builder.Append(source, cursor, source.Length - cursor);
            string result = builder.ToString();
            _cache[record] = result;
            return result;
        }

        private void UpdateTip()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || _tip == null)
            {
                HideTip();
                return;
            }

            Vector2 point = mouse.position.ReadValue();
            Canvas canvas = _body.canvas;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            int index = TMP_TextUtilities.FindIntersectingLink(_body, point, camera);
            if (index < 0 || index >= _body.textInfo.linkCount)
            {
                HideTip();
                return;
            }

            if (!int.TryParse(_body.textInfo.linkInfo[index].GetLinkID(), out int linkIndex) ||
                linkIndex < 0 || linkIndex >= _current.links.Count)
            {
                HideTip();
                return;
            }

            RecordLink link = _current.links[linkIndex];
            bool quoted = link.related != null && link.related != (DocumentWritingDataSO)_current &&
                          RecordLog.HasRead(link.related) && !string.IsNullOrEmpty(link.excerpt);
            _tipText.text = quoted
                ? $"「{link.excerpt}」\n<size=80%><color=#{HospitalPalette.Hex(HospitalPalette.TileDark)}>— {link.related.Theme}</color></size>"
                : link.gloss;

            _tip.gameObject.SetActive(true);
            RectTransform parent = (RectTransform)_tip.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, null, out Vector2 local);
            _tip.anchoredPosition = local + new Vector2(18f, -18f);
        }

        private void HideTip()
        {
            if (_tip != null && _tip.gameObject.activeSelf) _tip.gameObject.SetActive(false);
        }

        private void BuildTip()
        {
            if (_view == null) return;
            if (_tip != null) Destroy(_tip.gameObject);
            Canvas root = _view.GetComponentInParent<Canvas>();
            if (root == null) return;
            _tipCanvas = root.rootCanvas;

            var go = new GameObject("Brain Tooltip", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            _tip = (RectTransform)go.transform;
            _tip.SetParent(_tipCanvas.transform, false);
            _tip.anchorMin = _tip.anchorMax = new Vector2(0.5f, 0.5f);
            _tip.pivot = new Vector2(0f, 1f);
            var image = go.GetComponent<Image>();
            image.color = HospitalPalette.WithAlpha(HospitalPalette.Void, 0.94f);
            image.raycastTarget = false;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            var fitter = go.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            textGo.transform.SetParent(_tip, false);
            _tipText = textGo.GetComponent<TextMeshProUGUI>();
            if (font != null) _tipText.font = font;
            _tipText.fontSize = 22f;
            _tipText.color = HospitalPalette.Paper;
            _tipText.raycastTarget = false;
            _tipText.textWrappingMode = TextWrappingModes.Normal;
            textGo.GetComponent<LayoutElement>().preferredWidth = 420f;
            _tip.SetAsLastSibling();
            go.SetActive(false);
        }
    }
}
