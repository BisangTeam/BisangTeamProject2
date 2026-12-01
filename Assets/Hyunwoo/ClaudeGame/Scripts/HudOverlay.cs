using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 맵 화면 위의 F 안내, 짧은 알림, 현재 명령, 그리고 화면 전체 암전과 자막.
    // 글자는 따로 오버레이 캔버스에 그려 저해상도 디더링을 거치지 않는다 (읽기 쉽게).
    // 암전·붉은 번쩍임 같은 그림은 그대로 필터를 거친다. 글자 크기 단위는 맵 캔버스와 같다.
    [DefaultExecutionOrder(100)]
    public sealed class HudOverlay : MonoBehaviour
    {
        private const float PixelText = 44f;

        [SerializeField] private RectTransform mapArea;
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("저해상도 디더링 화면을 그리는 카메라. 암전과 자막도 같은 필터를 거친다.")]
        [SerializeField] private Camera screenCamera;
        [Tooltip("혈관 오버레이(BloodCanvas). 화면 위에 따로 그려지므로 암전할 때 같이 흐리게 한다.")]
        [SerializeField] private RawImage bloodOverlay;
        [SerializeField, Min(1f)] private float objectiveDimDelay = 7f;
        [Tooltip("켜면 글자를 디더링 필터 밖(오버레이)에 또렷하게 그린다. 끄면 1편처럼 화면과 함께 깨져 보인다.")]
        [SerializeField] private bool crispText = true;
        [Tooltip("암전하는 동안 끌 CRT 격자. 격자 셰이더가 알파를 쓰지 않아 켜고 끄기만 한다.")]
        [SerializeField] private Graphic[] crtOverlays;

        private TextMeshProUGUI _prompt;
        private CanvasGroup _promptGroup;
        private TextMeshProUGUI _toast;
        private CanvasGroup _toastGroup;
        private TextMeshProUGUI _objectiveTitle;
        private TextMeshProUGUI _objectiveBody;
        private CanvasGroup _objectiveGroup;
        private TextMeshProUGUI _hint;
        private CanvasGroup _hintGroup;
        private TextMeshProUGUI _status;
        private CanvasGroup _statusGroup;
        private TextMeshProUGUI _panelTitle;
        private TextMeshProUGUI _panelBody;
        private CanvasGroup _panelGroup;
        private TextMeshProUGUI _area;
        private CanvasGroup _areaGroup;
        private float _areaUntil;

        private Image _fade;
        private Image _flash;
        private TextMeshProUGUI _caption;
        private TextMeshProUGUI _captionSmall;

        private string _offered;
        private float _toastUntil;
        private float _objectiveShownAt = -100f;
        private float _hintUntil;
        private MissionManager _missions;
        private GameObject _screenLayer;
        private GameObject _textLayer;
        private RectTransform _mapText;
        private readonly Vector3[] _corners = new Vector3[4];

        public static HudOverlay Instance { get; private set; }
        public bool FadeBusy { get; private set; }
        // 엔딩처럼 조작이 끝난 장면에서는 안내와 명령을 숨긴다.
        public bool Suppressed { get; set; }

        private void Awake()
        {
            Instance = this;
            if (mapArea == null) mapArea = (RectTransform)transform;
            if (crispText) BuildTextLayer();
            BuildMapLayer();
            BuildScreenLayer();
        }

        private void Start()
        {
            _missions = MissionManager.instance;
            if (_missions == null) return;
            _missions.MissionChanged += ShowMission;
            ShowMission(_missions.GetcurrentMission());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_missions != null) _missions.MissionChanged -= ShowMission;
            if (_screenLayer != null) Destroy(_screenLayer);
            if (_textLayer != null) Destroy(_textLayer);
        }

        #region 공개

        public void OfferPrompt(string text) => _offered ??= text;

        public void Toast(string text, float seconds = 2.6f)
        {
            _toast.text = text;
            _toastUntil = Time.unscaledTime + seconds;
        }

        public void Hint(string text, float seconds)
        {
            _hint.text = text;
            _hintUntil = Time.unscaledTime + seconds;
        }

        public void ShowObjective(string title, string body)
        {
            _objectiveTitle.text = title;
            _objectiveBody.text = body;
            _objectiveShownAt = Time.unscaledTime;
        }

        // 목표 진행 수만 바뀌었을 때 다시 그린다. MissionManager는 수가 바뀔 때 이벤트를 내지 않는다.
        public void RefreshObjective()
        {
            if (_missions != null) ShowMission(_missions.GetcurrentMission());
        }

        // 오른쪽 위 한 줄: 소지품과 발전기 연료
        public void SetStatus(string text) => _status.text = text;

        // 번호 자물쇠 같은 작은 창
        public void ShowPanel(string title, string body)
        {
            _panelTitle.text = title;
            _panelBody.text = body;
            _panelGroup.alpha = 1f;
        }

        public void HidePanel() => _panelGroup.alpha = 0f;

        // 처음 들어간 구역 이름
        public void AreaTitle(string text)
        {
            _area.text = text;
            _areaUntil = Time.unscaledTime + 2.6f;
        }

        public void HideObjective()
        {
            _objectiveTitle.text = string.Empty;
            _objectiveBody.text = string.Empty;
        }

        public IEnumerator FadeTo(float alpha, float seconds)
        {
            FadeBusy = true;
            float start = _fade.color.a;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                SetFade(Mathf.Lerp(start, alpha, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            SetFade(alpha);
            FadeBusy = false;
        }

        public void SetFade(float alpha)
        {
            Color c = _fade.color;
            c.a = alpha;
            _fade.color = c;
            _fade.raycastTarget = alpha > 0.5f;
            if (crtOverlays != null)
                foreach (Graphic grid in crtOverlays)
                    if (grid != null) grid.enabled = alpha <= 0.01f;
            if (bloodOverlay != null)
            {
                Color blood = bloodOverlay.color;
                blood.a = 1f - alpha;
                bloodOverlay.color = blood;
            }
        }

        public IEnumerator Flash(Color32 tint, float peak, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                _flash.color = HospitalPalette.WithAlpha(tint, peak * (1f - t) * (1f - t));
                yield return null;
            }
            _flash.color = Color.clear;
        }

        public IEnumerator Caption(string big, string small, float seconds, float fade = 0.8f)
        {
            _caption.text = big;
            _captionSmall.text = small;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fade)
            {
                SetCaptionAlpha(t);
                yield return null;
            }
            SetCaptionAlpha(1f);
            yield return new WaitForSecondsRealtime(seconds);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fade)
            {
                SetCaptionAlpha(1f - t);
                yield return null;
            }
            SetCaptionAlpha(0f);
        }

        public void HoldCaption(string big, string small)
        {
            _caption.text = big;
            _captionSmall.text = small;
            SetCaptionAlpha(1f);
        }

        #endregion

        private void SetCaptionAlpha(float a)
        {
            _caption.alpha = a;
            _captionSmall.alpha = a * 0.75f;
        }

        private void ShowMission(MissionDataSO mission)
        {
            if (mission == null || mission.objectives == null || mission.objectives.Count == 0)
            {
                HideObjective();
                return;
            }
            if (mission.objectives.Count == 1)
            {
                ShowObjective(mission.missionTitle, mission.objectives[0].description);
                return;
            }

            // 목표가 여럿이면 한 줄씩. 끝난 것은 흐리게 긋는다.
            var body = new System.Text.StringBuilder();
            for (int i = 0; i < mission.objectives.Count; i++)
            {
                MissionObjective objective = mission.objectives[i];
                int count = _missions != null ? _missions.GetCurrentCount(i) : 0;
                bool done = count >= objective.requiredCount;
                if (i > 0) body.Append('\n');
                if (done) body.Append("<color=#6E6A60><s>").Append(objective.description).Append("</s></color>");
                else
                {
                    body.Append("· ").Append(objective.description);
                    if (objective.requiredCount > 1) body.Append($" ({count}/{objective.requiredCount})");
                }
            }
            ShowObjective(mission.missionTitle, body.ToString());
        }

        private void LateUpdate()
        {
            SyncMapText();
            float dt = Time.unscaledDeltaTime;
            if (Suppressed)
            {
                _offered = null;
                _promptGroup.alpha = _toastGroup.alpha = _hintGroup.alpha = _statusGroup.alpha = _areaGroup.alpha = 0f;
                _objectiveGroup.alpha = Mathf.MoveTowards(_objectiveGroup.alpha, 0f, dt / 0.5f);
                return;
            }
            bool hasPrompt = !string.IsNullOrEmpty(_offered);
            if (hasPrompt) _prompt.text = _offered;
            _promptGroup.alpha = Mathf.MoveTowards(_promptGroup.alpha, hasPrompt ? 1f : 0f, dt / 0.12f);
            _offered = null;

            _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, Time.unscaledTime < _toastUntil ? 1f : 0f, dt / 0.25f);
            _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, Time.unscaledTime < _hintUntil ? 0.85f : 0f, dt / 0.6f);
            _statusGroup.alpha = Mathf.MoveTowards(_statusGroup.alpha, string.IsNullOrEmpty(_status.text) ? 0f : 0.8f, dt / 0.5f);
            _areaGroup.alpha = Mathf.MoveTowards(_areaGroup.alpha, Time.unscaledTime < _areaUntil ? 1f : 0f, dt / 0.7f);

            // 명령이 바뀌면 또렷하게 보였다가 잠시 뒤 흐려진다.
            float since = Time.unscaledTime - _objectiveShownAt;
            float target = since < objectiveDimDelay ? 1f : 0.38f;
            float appear = Mathf.Clamp01(since / 0.5f);
            _objectiveGroup.alpha = Mathf.MoveTowards(_objectiveGroup.alpha, target * appear, dt / 0.8f);
        }

        #region 화면 구성

        // 오버레이 글자판을 맵 화면이 실제로 그려지는 자리에 맞춘다. 창 크기가 바뀌어도 따라간다.
        private void SyncMapText()
        {
            if (_mapText == null) return;
            Canvas canvas = mapArea.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var overlay = (RectTransform)_textLayer.transform;
            mapArea.GetWorldCorners(_corners);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, RectTransformUtility.WorldToScreenPoint(camera, _corners[0]), null, out Vector2 lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, RectTransformUtility.WorldToScreenPoint(camera, _corners[2]), null, out Vector2 upper);
            Vector2 size = mapArea.rect.size;
            if (size.x <= 0f) return;
            _mapText.sizeDelta = size;
            _mapText.localScale = Vector3.one * ((upper.x - lower.x) / size.x);
            _mapText.anchoredPosition = (upper + lower) * 0.5f - overlay.rect.center;
        }

        private void BuildTextLayer()
        {
            // 기록물 열람 화면(200)보다 아래, 혈관 오버레이(100)보다 위
            _textLayer = new GameObject("Claude Text Layer", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = _textLayer.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = _textLayer.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var go = new GameObject("Map Text", typeof(RectTransform));
            _mapText = (RectTransform)go.transform;
            _mapText.SetParent(_textLayer.transform, false);
            _mapText.anchorMin = _mapText.anchorMax = _mapText.pivot = new Vector2(0.5f, 0.5f);
            _mapText.sizeDelta = mapArea.rect.size;
        }

        private void BuildMapLayer()
        {
            RectTransform layer = _mapText != null ? _mapText : mapArea;

            // F 안내: 화면 아래쪽 가운데, 어두운 띠 위
            _promptGroup = Group("Prompt", layer, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(760f, 64f));
            Scrim(_promptGroup.transform, 0.72f);
            _prompt = Label("Text", _promptGroup.transform, PixelText, HospitalPalette.Paper, TextAlignmentOptions.Center);

            _toastGroup = Group("Toast", layer, new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(1100f, 64f));
            _toast = Label("Text", _toastGroup.transform, PixelText, HospitalPalette.Tile, TextAlignmentOptions.Center);

            _hintGroup = Group("Hint", layer, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1240f, 56f));
            _hint = Label("Text", _hintGroup.transform, PixelText, HospitalPalette.TileDark, TextAlignmentOptions.Center);
            _hint.enableAutoSizing = true;
            _hint.fontSizeMin = 22f;
            _hint.fontSizeMax = PixelText;

            _objectiveGroup = Group("Objective", layer, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(760f, 112f));
            ((RectTransform)_objectiveGroup.transform).pivot = new Vector2(0f, 1f);
            _objectiveTitle = Label("Title", _objectiveGroup.transform, PixelText, HospitalPalette.Amber, TextAlignmentOptions.TopLeft);
            _objectiveBody = Label("Body", _objectiveGroup.transform, PixelText, HospitalPalette.Paper, TextAlignmentOptions.TopLeft);
            _objectiveBody.rectTransform.offsetMax = new Vector2(0f, -52f);
            _objectiveBody.rectTransform.offsetMin = new Vector2(0f, -240f);
            _objectiveGroup.alpha = 0f;

            // 오른쪽 위 좁은 칸: 발전기 연료 한 줄, 아래로 소지품
            _statusGroup = Group("Status", layer, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(420f, 260f));
            ((RectTransform)_statusGroup.transform).pivot = new Vector2(1f, 1f);
            _status = Label("Text", _statusGroup.transform, PixelText, HospitalPalette.Tile, TextAlignmentOptions.TopRight);
            _statusGroup.alpha = 0f;

            _areaGroup = Group("Area", layer, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(900f, 60f));
            _area = Label("Text", _areaGroup.transform, PixelText, HospitalPalette.Paper, TextAlignmentOptions.Center);
            _areaGroup.alpha = 0f;

            _panelGroup = Group("Panel", layer, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(1100f, 300f));
            Scrim(_panelGroup.transform, 0.82f);
            _panelTitle = Label("Title", _panelGroup.transform, PixelText, HospitalPalette.Amber, TextAlignmentOptions.Top);
            _panelTitle.rectTransform.offsetMax = new Vector2(0f, -24f);
            _panelBody = Label("Body", _panelGroup.transform, PixelText, HospitalPalette.Paper, TextAlignmentOptions.Top);
            _panelBody.rectTransform.offsetMax = new Vector2(0f, -96f);
            _panelGroup.alpha = 0f;
            _promptGroup.alpha = 0f;
            _toastGroup.alpha = 0f;
            _hintGroup.alpha = 0f;
        }

        private void BuildScreenLayer()
        {
            // 저해상도 카메라(Main Camera)가 그리는 캔버스로 만들어 디더링 필터를 함께 거친다.
            // 맵·장기 캔버스보다 앞, 기록물 열람 화면(Overlay)보다 뒤에 놓인다.
            // 카메라 캔버스 아래에 자식으로 두면 정렬이 묶이므로 루트 오브젝트로 만든다.
            var root = new GameObject("Claude Screen Layer", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _screenLayer = root;
            var canvas = root.GetComponent<Canvas>();
            Camera camera = screenCamera != null ? screenCamera : Camera.main;
            if (camera != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 40f;
            }
            else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            _flash = FullScreen("Flash", root.transform, Color.clear);
            _fade = FullScreen("Fade", root.transform, HospitalPalette.WithAlpha(HospitalPalette.Void, 1f));
            // 자막은 글자판이 있으면 그쪽(필터 밖)에, 없으면 암전과 같은 캔버스(필터 안)에 둔다.
            Transform captions = _textLayer != null ? _textLayer.transform : root.transform;
            _caption = Label("Caption", captions, PixelText * 2f, HospitalPalette.Paper, TextAlignmentOptions.Center);
            _caption.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _caption.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _caption.rectTransform.sizeDelta = new Vector2(0f, 200f);
            _caption.rectTransform.anchoredPosition = new Vector2(0f, 40f);
            _captionSmall = Label("Caption Small", captions, PixelText, HospitalPalette.Tile, TextAlignmentOptions.Center);
            _captionSmall.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _captionSmall.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _captionSmall.rectTransform.sizeDelta = new Vector2(0f, 240f);
            _captionSmall.rectTransform.anchoredPosition = new Vector2(0f, -120f);
            SetCaptionAlpha(0f);

            // 카메라 컬링 마스크(UI 레이어)에 걸리도록 레이어를 맞춘다.
            int layer = camera != null ? LayerMask.NameToLayer("UI") : root.layer;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        private static CanvasGroup Group(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var group = go.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        private static void Scrim(Transform parent, float alpha)
        {
            var go = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = HospitalPalette.WithAlpha(HospitalPalette.Void, alpha);
            image.raycastTarget = false;
        }

        private TextMeshProUGUI Label(string name, Transform parent, float size, Color32 color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var text = go.GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        private static Image FullScreen(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        #endregion
    }
}
