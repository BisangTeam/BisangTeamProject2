using System.Collections.Generic;
using System.Text;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hyunwoo.ClaudeGame
{
    // 뇌에 피가 돌면 열람 중인 기록물 본문의 지정 표현에 파란 밑줄을 긋고,
    // 마우스를 올리면 짧은 풀이나 이미 읽은 관련 기록의 원문을 보여 준다.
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
        private bool _showingLinks;
        private int _lastOpenCount;

        public bool Active => brain != null && brain.BloodGauge > activeBlood;

        private void Update()
        {
            RaycastPaperView view = RaycastPaperView.OpenView;
            if (view == null || view.gameObject.scene != gameObject.scene)
            {
                HideTip();
                _view = null;
                _current = null;
                return;
            }

            if (view != _view || view.OpenCount != _lastOpenCount)
                BindDocument(view);
            if (_current == null) return;

            bool showLinks = Active;
            if (_showingLinks != showLinks)
            {
                _showingLinks = showLinks;
                int page = _body.pageToDisplay;
                _body.text = showLinks ? Annotated(_current) : _current.Writing;
                _body.pageToDisplay = page;
            }
            if (showLinks && _body.isActiveAndEnabled) UpdateTip();
            else HideTip();
        }

        private void BindDocument(RaycastPaperView view)
        {
            HideTip();
            _view = view;
            _lastOpenCount = view.OpenCount;
            _current = view.Document as RecordLinkSO;
            if (!records.Contains(_current)) _current = null;
            _body = view.Body;
            _tipText = view.Tooltip;
            _tip = _tipText != null ? (RectTransform)_tipText.transform.parent : null;
            if (_tipText != null && font != null) _tipText.font = font;
            _showingLinks = false;
            if (_current != null) _body.richText = true;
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
            string label = quoted
                ? $"「{link.excerpt}」\n<size=80%><color=#{HospitalPalette.Hex(HospitalPalette.TileDark)}>— {link.related.Theme}</color></size>"
                : link.gloss;

            if (_tipText.text != label)
            {
                _tipText.text = label;
                float height = _tipText.GetPreferredValues(label, _tip.rect.width - 32f, Mathf.Infinity).y;
                _tip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + 24f);
            }
            _tip.gameObject.SetActive(true);
            RectTransform parent = (RectTransform)_tip.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, null, out Vector2 local);
            _tip.anchoredPosition = local + new Vector2(18f, -18f);
        }

        private void HideTip()
        {
            if (_tip != null && _tip.gameObject.activeSelf) _tip.gameObject.SetActive(false);
        }

        private void OnDisable() => HideTip();
    }
}
