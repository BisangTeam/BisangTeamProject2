using System.Collections.Generic;
using Hyunwoo.ClaudeGame;
using Seonho._09.SO.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo.Raycasting2D.Scripts
{
    [RequireComponent(typeof(RaycastDocumentReader))]
    public sealed class ReadDocumentArchive : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;

        private const int PageSize = 5;
        private readonly List<DocumentWritingDataSO> _documents = new();
        private readonly Button[] _rows = new Button[PageSize];
        private readonly Vector3[] _corners = new Vector3[4];
        private RaycastDocumentReader _reader;
        private RectTransform _source;
        private Canvas _mapCanvas;
        private CanvasRenderer _mapGraphic;
        private Canvas _overlay;
        private CanvasGroup _opacity;
        private RectTransform _frame;
        private RectTransform _list;
        private Button _previous;
        private Button _next;
        private int _page;
        private bool _returnToList;

        private static ReadDocumentArchive _open;
        public static bool IsOpen => _open != null;

        private void Awake()
        {
            _reader = GetComponent<RaycastDocumentReader>();
            _source = (RectTransform)transform;
            _mapCanvas = GetComponentInParent<Canvas>().rootCanvas;
            _mapGraphic = GetComponent<CanvasRenderer>();

            var view = Instantiate(Resources.Load<GameObject>("DocumentArchiveView"));
            SceneManager.MoveGameObjectToScene(view, gameObject.scene);
            _overlay = view.GetComponent<Canvas>();
            _overlay.targetDisplay = _mapCanvas.targetDisplay;
            _overlay.sortingOrder = _mapCanvas.sortingOrder;
            _opacity = view.GetComponent<CanvasGroup>();
            _frame = (RectTransform)view.transform.Find("Map Area");
            _list = (RectTransform)_frame.Find("List");

            if (font != null)
                foreach (var label in view.GetComponentsInChildren<TextMeshProUGUI>(true))
                    label.font = font;

            _frame.Find("Open").GetComponent<Button>().onClick.AddListener(Toggle);
            for (int i = 0; i < PageSize; i++)
            {
                int row = i;
                _rows[i] = _list.Find($"Record {i + 1}").GetComponent<Button>();
                _rows[i].onClick.AddListener(() => ReadRow(row));
            }
            _previous = _list.Find("Previous").GetComponent<Button>();
            _next = _list.Find("Next").GetComponent<Button>();
            _previous.onClick.AddListener(() => ShowPage(_page - 1));
            _next.onClick.AddListener(() => ShowPage(_page + 1));
        }

        public void Remember(DocumentWritingDataSO document)
        {
            if (document != null && !_documents.Contains(document)) _documents.Add(document);
        }

        private void Update()
        {
            if (_returnToList && !_reader.IsDocumentOpen)
            {
                _returnToList = false;
                OpenList();
                return;
            }

            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.jKey.wasPressedThisFrame) Toggle();
            else if (_open == this && keys.escapeKey.wasPressedThisFrame) Close();
        }

        private void Toggle()
        {
            if (_open == this) Close();
            else if (!RaycastPaperView.IsReading && Time.timeScale > 0f)
            {
                _page = 0;
                OpenList();
            }
        }

        private void OpenList()
        {
            _open = this;
            _list.gameObject.SetActive(true);
            ShowPage(_page);
        }

        private void ShowPage(int page)
        {
            _page = Mathf.Clamp(page, 0, Mathf.Max(0, (_documents.Count - 1) / PageSize));
            int start = _page * PageSize;
            int count = Mathf.Min(PageSize, _documents.Count - start);
            for (int i = 0; i < PageSize; i++)
            {
                Button row = _rows[i];
                bool emptyMessage = count == 0 && i == 0;
                row.gameObject.SetActive(i < count || emptyMessage);
                if (!row.gameObject.activeSelf) continue;
                row.enabled = !emptyMessage;
                string title = "아직 읽은 기록이 없습니다.";
                if (!emptyMessage)
                {
                    var doc = _documents[start + i];
                    title = string.IsNullOrWhiteSpace(doc.Theme) ? doc.name : doc.Theme;
                }
                row.GetComponentInChildren<TextMeshProUGUI>().text = title;
            }

            float bottom = 10f + Mathf.Max(1, count) * 40f;
            _previous.gameObject.SetActive(_page > 0);
            _next.gameObject.SetActive(start + count < _documents.Count);
            ((RectTransform)_previous.transform).anchoredPosition = new Vector2(10f, -bottom);
            ((RectTransform)_next.transform).anchoredPosition = new Vector2(250f, -bottom);
            _list.sizeDelta = new Vector2(350f, bottom + (_documents.Count > PageSize ? 40f : 0f) + 6f);
        }

        private void ReadRow(int row)
        {
            Close();
            _reader.OpenDocument(_documents[_page * PageSize + row], _mapCanvas.worldCamera);
            _returnToList = _reader.IsDocumentOpen;
        }

        private void LateUpdate()
        {
            // 목록과 버튼을 원래 화면 해상도로 그린다. 맵이 움직이면 창 전체가 함께 따라간다.
            _overlay.enabled = _mapCanvas.isActiveAndEnabled;
            if (!_overlay.enabled)
            {
                _opacity.blocksRaycasts = false;
                return;
            }

            Camera camera = _mapCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _mapCanvas.worldCamera;
            Rect rect = _source.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            _source.GetWorldCorners(_corners);
            Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(camera, _corners[1]);
            Vector2 right = RectTransformUtility.WorldToScreenPoint(camera, _corners[2]) - topLeft;
            Vector2 up = topLeft - RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
            _frame.anchoredPosition = topLeft;
            _frame.sizeDelta = rect.size;
            _frame.localScale = new Vector3(right.magnitude / rect.width, up.magnitude / rect.height, 1f);
            _frame.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, right));

            float alpha = _mapGraphic != null ? _mapGraphic.GetInheritedAlpha() : 1f;
            HudOverlay hud = HudOverlay.Instance;
            if (hud != null && hud.gameObject.scene == gameObject.scene) alpha *= 1f - hud.FadeOpacity;
            _opacity.alpha = alpha;
            _opacity.blocksRaycasts = alpha > 0f;
        }

        private void Close()
        {
            if (_open == this) _open = null;
            if (_list != null) _list.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            _returnToList = false;
            Close();
            if (_overlay != null)
            {
                _overlay.enabled = false;
                _opacity.blocksRaycasts = false;
            }
        }

        private void OnDestroy()
        {
            if (_overlay != null) Destroy(_overlay.gameObject);
        }
    }
}
