using System;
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
        private readonly List<DocumentWritingDataSO> _documents = new();
        private readonly List<GameObject> _rows = new();
        private readonly List<(Image background, TextMeshProUGUI label)> _labels = new();
        private readonly Vector3[] _corners = new Vector3[4];
        private const int PageSize = 5;
        private const float LabelPadding = 6f;
        private RaycastDocumentReader _reader;
        private Canvas _mapCanvas;
        private CanvasRenderer _mapGraphic;
        private Canvas _textCanvas;
        private CanvasGroup _textOpacity;
        private RectTransform _list;
        private int _page;
        private bool _returnToList;
        private static ReadDocumentArchive _open;
        public static bool IsOpen => _open != null;

        private void Awake()
        {
            _reader = GetComponent<RaycastDocumentReader>();
            // 버튼과 목록은 게임 화면 오른쪽 위에 붙는다 (x는 오른쪽 끝에서 잰다).
            GameObject button = Row((RectTransform)transform, "기록물 [J]", 12f, 12f, 120f, Toggle);
            Place((RectTransform)button.transform, 12f, 12f, 120f, 36f, true);
            _list = (RectTransform)new GameObject("Read documents", typeof(RectTransform), typeof(Image)).transform;
            _list.SetParent(transform, false);
            Place(_list, 12f, 55f, 350f, 66f, true);
            _list.GetComponent<Image>().color = new Color32(22, 26, 26, 247);
            _list.gameObject.SetActive(false);
        }

        private void CreateTextCanvas()
        {
            _mapCanvas = GetComponentInParent<Canvas>().rootCanvas;
            _mapGraphic = GetComponent<CanvasRenderer>();
            var textLayer = new GameObject("Record archive text", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            if (textLayer.scene != gameObject.scene)
                SceneManager.MoveGameObjectToScene(textLayer, gameObject.scene);
            _textCanvas = textLayer.GetComponent<Canvas>();
            _textCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _textCanvas.targetDisplay = _mapCanvas.targetDisplay;
            _textCanvas.sortingOrder = _mapCanvas.sortingOrder;
            _textOpacity = textLayer.GetComponent<CanvasGroup>();
        }

        public void Remember(DocumentWritingDataSO document)
        {
            if (!_documents.Contains(document)) _documents.Add(document);
        }

        private void Update()
        {
            if (_returnToList && !_reader.IsDocumentOpen)
            {
                _returnToList = false;
                OpenList();
                return;
            }
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.jKey.wasPressedThisFrame) Toggle();
            else if (_open == this && keys.escapeKey.wasPressedThisFrame) Close();
        }

        private void Toggle()
        {
            if (_open == this) { Close(); return; }
            if (RaycastPaperView.IsReading || Time.timeScale <= 0f) return;
            _page = 0;
            OpenList();
        }

        private void OpenList()
        {
            _open = this;
            _list.gameObject.SetActive(true);
            DrawPage();
        }

        private void DrawPage()
        {
            foreach (var row in _rows) { row.SetActive(false); Destroy(row); }
            _rows.Clear();
            int start = _page * PageSize;
            int count = Mathf.Min(PageSize, _documents.Count - start);
            if (count == 0)
                _rows.Add(Row(_list, "아직 읽은 기록이 없습니다.", 10f, 10f, 330f, null));
            for (int i = 0; i < count; i++)
            {
                var document = _documents[start + i];
                string title = string.IsNullOrWhiteSpace(document.Theme) ? document.name : document.Theme;
                _rows.Add(Row(_list, title, 10f, 10f + i * 40f, 330f, () =>
                {
                    Close();
                    _reader.OpenDocument(document, GetComponentInParent<Canvas>().rootCanvas.worldCamera);
                    _returnToList = _reader.IsDocumentOpen;
                }));
            }
            float bottom = 10f + Mathf.Max(1, count) * 40f;
            if (_documents.Count > PageSize)
            {
                if (_page > 0) _rows.Add(Row(_list, "이전", 10f, bottom, 90f, () => { _page--; DrawPage(); }));
                if (start + count < _documents.Count)
                    _rows.Add(Row(_list, "다음", 250f, bottom, 90f, () => { _page++; DrawPage(); }));
                bottom += 40f;
            }
            _list.sizeDelta = new Vector2(350f, bottom + 6f);
        }

        private GameObject Row(RectTransform parent, string title, float x, float y, float width, Action click)
        {
            if (_textCanvas == null) CreateTextCanvas();
            var row = new GameObject(title, typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)row.transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, width, 36f);
            var background = row.GetComponent<Image>();
            background.color = new Color32(51, 59, 56, 243);
            if (click != null)
            {
                var button = row.AddComponent<Button>();
                button.targetGraphic = background;
                var colors = button.colors;
                colors.normalColor = new Color32(202, 210, 202, 255);
                colors.highlightedColor = Color.white;
                colors.pressedColor = new Color32(164, 181, 166, 255);
                colors.selectedColor = colors.normalColor;
                colors.fadeDuration = 0.10f;
                button.colors = colors;
                button.onClick.AddListener(() => click());
            }
            var label = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(_textCanvas.transform, false);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
            label.rectTransform.pivot = Vector2.up;
            label.rectTransform.sizeDelta = new Vector2(width - 2f * LabelPadding, rect.rect.height);
            label.font = font;
            label.fontSize = 18f;
            label.color = new Color32(232, 233, 216, 255);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.text = title;
            _labels.Add((background, label));
            return row;
        }

        private void LateUpdate()
        {
            if (_textCanvas == null) return;
            // 버튼은 맵 카메라에 두고, 글자만 같은 화면 위치에 원래 해상도로 그린다.
            Camera camera = _mapCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _mapCanvas.worldCamera;
            var hud = HudOverlay.Instance;
            float opacity = _mapGraphic.GetInheritedAlpha();
            if (hud != null && hud.gameObject.scene == gameObject.scene) opacity *= 1f - hud.FadeOpacity;
            if (_textOpacity.alpha != opacity) _textOpacity.alpha = opacity;
            if (_textCanvas.enabled != _mapCanvas.isActiveAndEnabled) _textCanvas.enabled = _mapCanvas.isActiveAndEnabled;

            for (int i = _labels.Count - 1; i >= 0; i--)
            {
                var (background, label) = _labels[i];
                if (background == null)
                {
                    Destroy(label.gameObject);
                    _labels.RemoveAt(i);
                    continue;
                }

                if (label.enabled != background.isActiveAndEnabled) label.enabled = background.isActiveAndEnabled;
                if (!label.enabled) continue;
                AlignLabel(label.rectTransform, background.rectTransform, camera);
            }
        }

        private void AlignLabel(RectTransform label, RectTransform row, Camera camera)
        {
            row.GetWorldCorners(_corners);
            Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(camera, _corners[1]);
            Vector2 right = (RectTransformUtility.WorldToScreenPoint(camera, _corners[2]) - topLeft) / row.rect.width;
            Vector2 up = (topLeft - RectTransformUtility.WorldToScreenPoint(camera, _corners[0])) / row.rect.height;
            Vector2 position = topLeft + right * LabelPadding;
            Vector3 scale = new(right.magnitude, up.magnitude, 1f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, right));
            if (label.anchoredPosition != position) label.anchoredPosition = position;
            if (label.localScale != scale) label.localScale = scale;
            if (label.localRotation != rotation) label.localRotation = rotation;
        }

        // fromRight면 부모의 오른쪽 위 모서리에서 x만큼 왼쪽, y만큼 아래에 오른쪽 위 모서리를 맞춘다.
        private static void Place(RectTransform rect, float x, float y, float width, float height, bool fromRight = false)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = fromRight ? Vector2.one : Vector2.up;
            rect.anchoredPosition = new Vector2(fromRight ? -x : x, -y);
            rect.sizeDelta = new Vector2(width, height);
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
            if (_textCanvas != null) _textCanvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (_textCanvas != null) Destroy(_textCanvas.gameObject);
        }
    }
}
