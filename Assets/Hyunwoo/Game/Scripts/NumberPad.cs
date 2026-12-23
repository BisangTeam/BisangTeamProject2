using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 휴대폰 숫자판처럼 생긴 번호 입력 창.
    //   1 2 3
    //   4 5 6
    //   7 8 9
    //     0
    // 기록물을 펼칠 때처럼 맵 화면 위에 바로 띄운다: 위에 한 줄 제목, 입력한 숫자, 흰 네모 숫자 키 열 개뿐이다.
    // 프리팹(Resources/NumberPadView)에는 1~9만 있어서 0 키는 처음 뜰 때 8 아래에 하나 더 만든다 (014처럼 앞자리가 0인 번호).
    // 마우스로 누르고, 키보드 숫자(0~9)로도 된다. 자리가 다 차면 바로 맞춰 본다. 틀리면 붉게 흔들리고 지워진다.
    // F나 Esc로 닫는다.
    // 문 번호, 금고 비밀번호처럼 숫자를 넣는 장치는 모두 NumberPad.Instance.Open(...)으로 이 창을 쓴다.
    public sealed class NumberPad : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("창을 가운데 둘 화면 영역 (맵 화면). 비우면 화면 가운데")]
        [SerializeField] private RectTransform area;
        [SerializeField, Range(0.5f, 2f)] private float size = 1f;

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
            if (TryGetComponent(out IntroDirector director)) _heart = director.HeartControl;
            _canvas = Instantiate(Resources.Load<GameObject>("NumberPadView"));
            SceneManager.MoveGameObjectToScene(_canvas, gameObject.scene);
            _panel = (RectTransform)_canvas.transform.Find("Pad");
            _title = _panel.Find("Title").GetComponent<TextMeshProUGUI>();
            _display = _panel.Find("Digits").GetComponent<TextMeshProUGUI>();
            _panel.localScale = Vector3.one * size;

            if (font != null)
                foreach (var label in _canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                    label.font = font;

            _title.outlineWidth = _display.outlineWidth = 0.22f;
            _title.outlineColor = _display.outlineColor = TextShadow;
            _canvas.transform.Find("Backdrop").GetComponent<Button>().onClick.AddListener(CloseFromBackdrop);
            Transform keys = _panel.Find("Keys");
            AddZeroKey(keys);
            for (int i = 0; i < keys.childCount; i++)
            {
                Transform key = keys.GetChild(i);
                // 키 이름 "Key 1" ~ "Key 9", "Key 0"의 숫자를 누른다.
                if (!int.TryParse(key.name.Replace("Key", "").Trim(), out int digit)) digit = i + 1;
                key.GetComponent<Button>().onClick.AddListener(() => Press(digit));
            }

            _canvas.SetActive(false);
            Instance = this;
        }

        // 8 키를 복사해 한 줄 아래에 0 키를 만들고, 창과 키 바탕을 그 한 줄만큼 늘린다 (가운데는 그대로).
        private void AddZeroKey(Transform keys)
        {
            if (keys == null || keys.Find("Key 0") != null) return;
            var eight = keys.Find("Key 8") as RectTransform;
            var five = keys.Find("Key 5") as RectTransform;
            if (eight == null) return;
            float row = five != null ? five.anchoredPosition.y - eight.anchoredPosition.y : 110f;

            var zero = (RectTransform)Instantiate(eight.gameObject, keys).transform;
            zero.name = "Key 0";
            zero.anchoredPosition = eight.anchoredPosition - new Vector2(0f, row);
            var label = zero.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "0";

            _panel.sizeDelta += new Vector2(0f, row);
            foreach (RectTransform child in _panel) child.anchoredPosition += new Vector2(0f, row * 0.5f);
            if (_panel.Find("Key Area") is RectTransform area)
            {
                area.sizeDelta += new Vector2(0f, row);
                area.anchoredPosition -= new Vector2(0f, row * 0.5f);
            }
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
            if (keys.digit0Key.wasPressedThisFrame || keys.numpad0Key.wasPressedThisFrame) Press(0);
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
                yield return new WaitForSecondsRealtime(0.25f);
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

        private void CloseFromBackdrop()
        {
            if (!_busy) Close();
        }
    }
}
