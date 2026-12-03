using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 휴대폰 숫자판처럼 1~9 아홉 칸만 있는 번호 입력 창.
    //   1 2 3
    //   4 5 6
    //   7 8 9
    // 기록물을 펼칠 때처럼 맵 화면 위에 바로 띄운다: 위에 한 줄 제목, 입력한 숫자, 흰 네모 숫자 키 아홉 개뿐이다.
    // 마우스로 누르고, 키보드 숫자(1~9)로도 된다. 자리가 다 차면 바로 맞춰 본다. 틀리면 붉게 흔들리고 지워진다.
    // F나 Esc로 닫는다.
    // 문 번호, 금고 비밀번호처럼 숫자를 넣는 장치는 모두 NumberPad.Instance.Open(...)으로 이 창을 쓴다.
    public sealed class NumberPad : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("창을 가운데 둘 화면 영역 (맵 화면). 비우면 화면 가운데")]
        [SerializeField] private RectTransform area;
        [SerializeField, Range(0.5f, 2f)] private float size = 1f;

        private static readonly Color32 KeyColor = new(236, 234, 226, 255);
        private static readonly Color32 KeyHoverColor = new(255, 255, 255, 255);
        private static readonly Color32 KeyPressedColor = new(196, 194, 186, 255);
        private static readonly Color32 KeyEdge = new(20, 20, 22, 200);
        private static readonly Color32 KeyLabel = new(34, 34, 38, 255);
        private static readonly Color32 TextColor = new(236, 234, 226, 255);
        private static readonly Color32 TextShadow = new(0, 0, 0, 220);
        private static readonly Color32 Wrong = new(230, 80, 64, 255);
        private static readonly Color32 Right = new(120, 255, 150, 255);

        private GameObject _canvas;
        private RectTransform _panel;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _display;
        private readonly Vector3[] _corners = new Vector3[4];

        private string _entry = string.Empty;
        private int _length;
        private Func<string, bool> _check;
        private Action _solved;
        private Action _closed;
        private bool _busy;
        private int _openedFrame;
        private Heart _heart;
        private bool _heartWasEnabled;

        public static NumberPad Instance { get; private set; }
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            Instance = this;
            Build();
            _canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_canvas != null) Destroy(_canvas);
        }

        // length 자리를 다 누르면 check로 맞춰 본다. 맞으면 창을 닫고 solved, 어떻게든 닫히면 closed.
        public void Open(string title, int length, Func<string, bool> check, Action solved, Action closed = null)
        {
            if (IsOpen) Close(false);
            _length = Mathf.Max(1, length);
            _check = check;
            _solved = solved;
            _closed = closed;
            _entry = string.Empty;
            _busy = false;
            _title.text = title;
            Refresh(TextColor);
            IsOpen = true;
            // 창이 떠 있는 동안 장기 클릭(혈관 잇기)이 같이 일어나지 않게 심장 조작을 잠시 끈다.
            _heart = FindAnyObjectByType<Heart>();
            _heartWasEnabled = _heart != null && _heart.enabled;
            if (_heart != null) _heart.enabled = false;
            // 창을 연 F 입력이 같은 프레임에 창을 닫지 않게 한다.
            _openedFrame = Time.frameCount;
            _canvas.SetActive(true);
            Follow();
        }

        public void Close() => Close(false);

        private void Close(bool solved)
        {
            if (!IsOpen) return;
            IsOpen = false;
            StopAllCoroutines();
            _canvas.SetActive(false);
            if (_heart != null) _heart.enabled = _heartWasEnabled;
            _heart = null;
            Action closed = _closed, done = _solved;
            _closed = _solved = null;
            closed?.Invoke();
            if (solved) done?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen) return;
            Follow();
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            bool close = keys.escapeKey.wasPressedThisFrame || (keys.fKey.wasPressedThisFrame && Time.frameCount != _openedFrame);
            if (close && !_busy)
            {
                Close(false);
                return;
            }
            for (int digit = 1; digit <= 9; digit++)
            {
                if (keys[UnityEngine.InputSystem.Key.Digit1 + digit - 1].wasPressedThisFrame ||
                    keys[UnityEngine.InputSystem.Key.Numpad1 + digit - 1].wasPressedThisFrame)
                    Press(digit);
            }
        }

        private void Press(int digit)
        {
            if (!IsOpen || _busy || _entry.Length >= _length) return;
            _entry += digit;
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.KeyPress, 0.45f, UnityEngine.Random.Range(0.95f, 1.08f));
            Refresh(TextColor);
            if (_entry.Length >= _length) StartCoroutine(Judge());
        }

        private IEnumerator Judge()
        {
            _busy = true;
            yield return new WaitForSecondsRealtime(0.18f);
            bool right = _check != null && _check(_entry);
            if (right)
            {
                Refresh(Right);
                if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Accept, 0.5f);
                yield return new WaitForSecondsRealtime(0.4f);
                Close(true);
                yield break;
            }

            Refresh(Wrong);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Buzz, 0.4f);
            Vector2 home = _display.rectTransform.anchoredPosition;
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                _display.rectTransform.anchoredPosition = home + new Vector2(Mathf.Sin(t * 70f) * 8f * (1f - t / 0.35f), 0f);
                yield return null;
            }
            _display.rectTransform.anchoredPosition = home;
            _entry = string.Empty;
            Refresh(TextColor);
            _busy = false;
        }

        private void Refresh(Color32 color)
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < _length; i++)
            {
                if (i > 0) text.Append(' ');
                text.Append(i < _entry.Length ? _entry[i] : '_');
            }
            _display.text = text.ToString();
            _display.color = color;
        }

        // 맵 화면 가운데에 둔다. 창 크기가 바뀌어도 따라간다.
        private void Follow()
        {
            Vector2 center = new(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.5f);
            if (area != null)
            {
                Canvas canvas = area.GetComponentInParent<Canvas>();
                Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
                area.GetWorldCorners(_corners);
                center = (RectTransformUtility.WorldToScreenPoint(camera, _corners[0]) + RectTransformUtility.WorldToScreenPoint(camera, _corners[2])) * 0.5f;
            }
            _panel.position = center;
        }

        #region 화면 구성

        private void Build()
        {
            _canvas = new GameObject("Number Pad", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 170;
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 키 밖을 누르면 닫힌다: 화면 전체를 덮는 보이지 않는 판이 클릭을 받는다.
            var backdrop = new GameObject("Click Outside To Close", typeof(RectTransform), typeof(Image), typeof(Button));
            var backRect = (RectTransform)backdrop.transform;
            backRect.SetParent(_canvas.transform, false);
            backRect.anchorMin = Vector2.zero;
            backRect.anchorMax = Vector2.one;
            backRect.offsetMin = backRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var backButton = backdrop.GetComponent<Button>();
            backButton.transition = Selectable.Transition.None;
            backButton.onClick.AddListener(() => { if (!_busy) Close(false); });

            // 바탕 판 없이 글자와 키만 띄운다.
            _panel = Rect("Pad", _canvas.transform, new Vector2(360f, 520f) * size);

            _title = Text("Title", _panel, 36f * size, TextColor);
            _title.rectTransform.anchoredPosition = new Vector2(0f, 230f * size);
            _title.rectTransform.sizeDelta = new Vector2(700f, 50f) * size;

            _display = Text("Digits", _panel, 54f * size, TextColor);
            _display.rectTransform.anchoredPosition = new Vector2(0f, 165f * size);
            _display.rectTransform.sizeDelta = new Vector2(320f, 70f) * size;

            // 1 2 3 / 4 5 6 / 7 8 9
            const float cell = 96f, gap = 14f;
            // 키 사이 틈을 잘못 눌러도 닫히지 않게 키 묶음 뒤에 보이지 않는 판을 깐다.
            RectTransform keyArea = Rect("Key Area", _panel, new Vector2(cell * 3f + gap * 2f + 8f, cell * 3f + gap * 2f + 8f) * size);
            keyArea.anchoredPosition = new Vector2(0f, 50f - (cell + gap)) * size;
            keyArea.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < 9; i++)
            {
                int digit = i + 1, row = i / 3, col = i % 3;
                RectTransform key = Rect("Key " + digit, _panel, new Vector2(cell, cell) * size);
                key.anchoredPosition = new Vector2((col - 1) * (cell + gap), 50f - row * (cell + gap)) * size;
                Image image = key.gameObject.AddComponent<Image>();
                image.color = Color.white;
                var edge = key.gameObject.AddComponent<Outline>();
                edge.effectColor = KeyEdge;
                edge.effectDistance = new Vector2(2f, -2f);
                var button = key.gameObject.AddComponent<Button>();
                ColorBlock colors = button.colors;
                colors.normalColor = KeyColor;
                colors.highlightedColor = KeyHoverColor;
                colors.pressedColor = KeyPressedColor;
                colors.selectedColor = KeyColor;
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.05f;
                button.colors = colors;
                button.onClick.AddListener(() => Press(digit));
                TextMeshProUGUI label = Text("Label", key, 50f * size, KeyLabel, false);
                label.text = digit.ToString();
                label.rectTransform.sizeDelta = key.sizeDelta;
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        // 맵 화면 위에 바로 띄우는 글자는 기록물처럼 어두운 그림자를 둘러 읽히게 한다.
        private TextMeshProUGUI Text(string name, Transform parent, float fontSize, Color32 color, bool shadow = true)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            if (shadow)
            {
                // TMP 글자는 UI Outline 대신 글꼴 재질의 외곽선을 쓴다 (이 글자만의 재질 사본에 적용된다).
                text.outlineWidth = 0.22f;
                text.outlineColor = TextShadow;
            }
            return text;
        }

        #endregion
    }
}
