using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo._Scripts.Write
{
    public sealed class RaycastPaperView : MonoBehaviour, IPointerClickHandler, IScrollHandler
    {
        [SerializeField] private Image paper;
        [SerializeField] private Sprite blankPaper;
        [SerializeField] private Color backdropTint = new Color(0.49f, 0.47f, 0.44f);
        [SerializeField] private TextMeshProUGUI noteTitle;
        [SerializeField] private TextMeshProUGUI noteBody;
        [SerializeField] private TextMeshProUGUI tooltipText;
        [SerializeField] private HeldPaperMotion motion;

        private static RaycastPaperView _openView;
        public static RaycastPaperView OpenView => _openView;
        public DocumentWritingDataSO Document { get; private set; }
        public int OpenCount { get; private set; }
        public TextMeshProUGUI Body => noteBody;
        public TextMeshProUGUI Tooltip => tooltipText;
        public static bool IsReading => _openView != null;
        // 시작·엔딩 문서(OpsBriefing)처럼 부르는 쪽이 클릭과 휠을 받아 Turn으로 넘긴다. 바깥을 눌러도 닫히지 않는다.
        public bool Guided { get; set; }
        public bool IsRaised => motion.IsRaised;
        public bool HasNextPage =>
            (noteBody.isActiveAndEnabled && noteBody.pageToDisplay < noteBody.textInfo.pageCount) || _page < _pages.Count - 1;

        private readonly List<Sprite> _pages = new();
        private bool _hasTranscription;
        private string _heading;
        private int _headingPage;
        private int _headingPageCount;
        private EventSystem _events;
        private bool _previousNavigation;
        private int _page;
        private int _openedFrame;
        private Vector2? _pickupPoint;
        private bool _closing;

        public void Show(DocumentWritingDataSO data, RectTransform readingArea, Camera areaCamera, Vector2? pickupPoint = null)
        {
            if (IsReading || data == null || readingArea == null) return;

            _pages.Clear();
            if (data.Image != null)
                foreach (Sprite attachment in data.Image)
                    if (attachment != null) _pages.Add(attachment);

            _heading = data.Theme;
            bool hasWriting = !string.IsNullOrWhiteSpace(data.Writing);
            bool includeCover = data.Paper != null || hasWriting || _pages.Count == 0;
            _hasTranscription = includeCover && (hasWriting || !string.IsNullOrWhiteSpace(_heading));
            if (includeCover)
            {
                Sprite cover = data.Paper;
                if (cover == null) cover = _pages.Count > 0 ? _pages[0] : blankPaper;
                if (cover != null) _pages.Insert(0, cover);
            }
            if (_pages.Count == 0)
            {
                Debug.LogError("기록물의 Paper 또는 열람 프리팹의 Blank Paper를 연결하세요.", this);
                return;
            }

            _openView = this;
            Document = data;
            OpenCount++;
            _closing = false;
            _openedFrame = Time.frameCount;
            _pickupPoint = pickupPoint;
            _events = EventSystem.current;
            if (_events != null)
            {
                _previousNavigation = _events.sendNavigationEvents;
                _events.sendNavigationEvents = false;
            }
            gameObject.SetActive(true);
            _headingPageCount = 0;
            noteTitle.text = _heading;
            noteBody.text = data.Writing;
            ShowPage(0);
            motion.Raise(readingArea, areaCamera);
        }

        private void ShowPage(int index, bool fromNextPage = false)
        {
            _page = index;
            bool showText = index == 0 && _hasTranscription;
            Sprite image = _pages[index];
            paper.sprite = image;
            paper.color = showText ? backdropTint : Color.white;
            motion.FitPage(image, showText);
            noteTitle.gameObject.SetActive(showText && !string.IsNullOrWhiteSpace(_heading));
            noteBody.gameObject.SetActive(showText && !string.IsNullOrWhiteSpace(noteBody.text));
            noteBody.pageToDisplay = 1;
            if (noteBody.isActiveAndEnabled && fromNextPage)
            {
                noteBody.ForceMeshUpdate();
                noteBody.pageToDisplay = Mathf.Max(1, noteBody.textInfo.pageCount);
            }
        }

        private void LateUpdate()
        {
            if (_page != 0 || !_hasTranscription) return;
            // 창 크기에 따라 TMP가 다시 나눈 본문 페이지와 첨부 매수를 함께 센다.
            int textPages = noteBody.isActiveAndEnabled ? Mathf.Max(1, noteBody.textInfo.pageCount) : 1;
            int total = textPages + _pages.Count - 1;
            int page = Mathf.Min(noteBody.pageToDisplay, textPages);
            if (noteBody.pageToDisplay != page) noteBody.pageToDisplay = page;
            if (!noteTitle.isActiveAndEnabled || (page == _headingPage && total == _headingPageCount)) return;

            _headingPage = page;
            _headingPageCount = total;
            noteTitle.text = total > 1 ? $"{_heading} ({page}/{total})" : _heading;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            eventData.Use();
            if (Guided || _closing || Time.frameCount == _openedFrame) return;
            // 종이가 아직 손에 닿기 전에 원래 기록물을 한 번 더 눌러도 떨어뜨리지 않는다.
            float clickTolerance = _events != null ? _events.pixelDragThreshold : 5f;
            if (!motion.IsRaised && _pickupPoint.HasValue &&
                (eventData.position - _pickupPoint.Value).sqrMagnitude <= clickTolerance * clickTolerance) return;
            if (!ContainsDocument(eventData.position)) Close();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (Guided || _closing || eventData.scrollDelta.y == 0f || !ContainsDocument(eventData.position)) return;
            eventData.Use();
            Turn(eventData.scrollDelta.y < 0f ? 1 : -1);
        }

        // 본문 쪽을 먼저 넘기고, 본문이 끝나면 첨부 그림으로 넘어간다. 더 갈 곳이 없으면 false.
        public bool Turn(int direction)
        {
            if (_closing) return false;
            if (noteBody.isActiveAndEnabled)
            {
                int textPage = noteBody.pageToDisplay + direction;
                if (textPage >= 1 && textPage <= noteBody.textInfo.pageCount)
                {
                    noteBody.pageToDisplay = textPage;
                    return true;
                }
            }
            int next = _page + direction;
            if (next < 0 || next >= _pages.Count) return false;
            ShowPage(next, direction < 0);
            return true;
        }

        private bool ContainsDocument(Vector2 point)
        {
            RectTransform sheet = paper.rectTransform;
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)sheet.parent, point) &&
                   (RectTransformUtility.RectangleContainsScreenPoint(sheet, point) ||
                    ContainsTextArea(noteTitle, point) || ContainsTextArea(noteBody, point));
        }

        private static bool ContainsTextArea(TMP_Text text, Vector2 point) =>
            text.isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint(text.rectTransform, point);

        public void Close()
        {
            if (_openView != this || _closing) return;
            _closing = true;
            motion.Lower(() => gameObject.SetActive(false));
        }

        private void OnDisable()
        {
            if (_openView != this) return;
            _openView = null;
            Guided = false;
            if (_events != null) _events.sendNavigationEvents = _previousNavigation;
            _events = null;
        }
    }
}
