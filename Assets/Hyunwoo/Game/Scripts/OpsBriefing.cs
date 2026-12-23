using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using Hyunwoo._Scripts.Write;
using Seonho._09.SO.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 게임 시작과 엔딩의 임무 문서 (OPS-08-001). 검은 화면 한가운데에 기록물 종이를 올리고, 클릭이나 마우스 휠로 넘긴다.
    //  · 시작(Continue): 마지막 장에서 클릭하면 종이가 내려가고, 부른 쪽(IntroDirector)이 이어서 깨어나는 연출을 한다.
    //  · 엔딩(Quit): 마지막 장에서 클릭하면 몇 초 뒤 화면이 다시 어두워지고 게임이 꺼진다.
    // 종이와 글은 평소 기록물 열람 화면(RecordReaderPanel)을 그대로 쓴다. 다른 점은 오른쪽 몸 화면까지 덮고 화면 가운데에 띄우는 것뿐이다.
    // 문서 글에서 '---'만 있는 줄은 글 폭에 맞춘 가로줄로, **굵게**는 굵은 글씨로, █는 지운 칸 막대로 바꿔 보여 준다.
    // 쪽을 나눌 자리는 문서 글에 TMP의 <page>를 넣어 정한다 (문단 중간에서 끊기지 않게).
    public sealed class OpsBriefing : MonoBehaviour
    {
        public enum Finish
        {
            Continue,
            Quit
        }

        // 평소 기록물 열람 칸과 같은 크기 (1920×1080 기준). 화면 가운데에 놓는다.
        private static readonly Vector2 AreaSize = new(1248f, 1080f);
        // 순수한 검정. 종이 뒤를 어둡게 하는 열람 화면의 반투명 판과 겹쳐도 네모가 드러나지 않는다.
        private static readonly Color Ink = Color.black;

        private const float WindFadeIn = 2.5f;
        private const float BlackBeforePaper = 1.2f;
        private const float HintDelay = 1.6f;
        private const float QuitHold = 1.6f;
        private const float QuitDarken = 2.6f;
        private const float QuitSilence = 1.2f;

        public static bool Showing { get; private set; }

        private static AudioClip _wind;

        private RaycastPaperView _view;
        private RectTransform _area;
        private Image _backdrop;
        private Image _curtain;
        private TextMeshProUGUI _hint;
        private AudioSource _windSource;
        private AudioSource _paperSource;
        private float _windVolume;

        // windVolume: 깔리는 바람 소리 크기 (0이면 없음)
        public static IEnumerator Play(DocumentWritingDataSO document, Finish finish, float windVolume)
        {
            if (document == null) yield break;
            var briefing = new GameObject("Ops Briefing").AddComponent<OpsBriefing>();
            yield return briefing.Run(document, finish, windVolume);
        }

        private IEnumerator Run(DocumentWritingDataSO document, Finish finish, float windVolume)
        {
            Showing = true;
            _windVolume = windVolume;
            BuildScreen();
            BuildSound();
            AudioHub hub = AudioHub.Instance;
            if (finish == Finish.Continue && hub != null) hub.SetAmbience(0f);

            // 다른 기록물을 펴 둔 채였으면 먼저 내려놓는다. 엔딩에서 몸이 걷는 동안 화면의 종이를 눌러 열 수 있다.
            RaycastPaperView open = RaycastPaperView.OpenView;
            if (open != null) open.Close();
            while (RaycastPaperView.IsReading) yield return null;

            // 검은 화면에 바람 소리만 먼저 깔린다.
            yield return new WaitForSecondsRealtime(BlackBeforePaper);

            if (!OpenPaper(document))
            {
                Showing = false;
                Destroy(gameObject);
                yield break;
            }

            float raisedAt = -1f;
            while (true)
            {
                // 다른 곳에서 종이를 닫았으면 다 읽은 것으로 친다.
                if (_view == null || !_view.isActiveAndEnabled) break;
                if (!_view.IsRaised)
                {
                    yield return null;
                    continue;
                }
                if (raisedAt < 0f) raisedAt = Time.unscaledTime;
                ShowHint(Time.unscaledTime - raisedAt >= HintDelay);

                Mouse mouse = Mouse.current;
                if (mouse != null)
                {
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        if (_view.Turn(1)) TurnSound();
                        else break;
                    }
                    else
                    {
                        float scroll = mouse.scroll.ReadValue().y;
                        if (scroll != 0f && _view.Turn(scroll < 0f ? 1 : -1)) TurnSound();
                    }
                }
                yield return null;
            }

            _hint.alpha = 0f;
            if (finish == Finish.Quit) yield return Quit();
            else yield return Continue();
        }

        private bool OpenPaper(DocumentWritingDataSO document)
        {
            GameObject prefab = Resources.Load<GameObject>("RecordReaderPanel");
            if (prefab == null || !prefab.TryGetComponent(out RaycastPaperView template))
            {
                Debug.LogError("시작·엔딩 문서: Resources/RecordReaderPanel 프리팹을 찾을 수 없습니다.", this);
                return false;
            }
            _view = Instantiate(template);
            _view.name = "Ops Briefing Paper";
            _view.Guided = true;
            _view.Show(document, _area, null);
            if (RaycastPaperView.OpenView != _view)
            {
                Destroy(_view.gameObject);
                return false;
            }
            Typeset(_view.Body);
            // 본문 칸을 위아래로 넓혀(제목 바로 밑부터) 문서 한 장이 한 쪽에 다 들어가게 한다. 이 열람 화면에만 적용된다.
            RectTransform bodyRect = _view.Body.rectTransform;
            bodyRect.anchorMin = new Vector2(bodyRect.anchorMin.x, 0.11f);
            bodyRect.anchorMax = new Vector2(bodyRect.anchorMax.x, 0.80f);
            _hint.font = _view.Body.font;

            // 종이가 올라올 때는 평소 기록물을 집을 때와 같은 종이 소리
            AudioHub hub = AudioHub.Instance;
            if (hub != null && hub.PageTurn != null) _paperSource.PlayOneShot(hub.PageTurn, 0.7f);
            return true;
        }

        private IEnumerator Continue()
        {
            // 종이가 내려가면 검은 화면을 걷는다. 그 밑에는 HUD 암전이 깔려 있어 부른 쪽의 연출이 거기서 밝아진다.
            if (_view != null) _view.Close();
            while (_view != null && _view.isActiveAndEnabled) yield return null;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
            {
                _backdrop.color = WithAlpha(Ink, 1f - t);
                yield return null;
            }
            _backdrop.color = Color.clear;
            _backdrop.raycastTarget = false;
            Showing = false;
            StartCoroutine(FadeOutAndClear(3f));
        }

        // 바람은 깨어나는 동안 잦아들고, 병원 안 울림이 돌아온다.
        private IEnumerator FadeOutAndClear(float seconds)
        {
            AudioHub hub = AudioHub.Instance;
            float start = _windSource.volume;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                _windSource.volume = start * (1f - t);
                if (hub != null) hub.SetAmbience(t);
                yield return null;
            }
            if (hub != null) hub.SetAmbience(1f);
            if (_view != null) Destroy(_view.gameObject);
            Destroy(gameObject);
        }

        private IEnumerator Quit()
        {
            // 종이를 든 채 잠시 있다가 화면 전체가 다시 어두워지고, 소리가 잦아든 뒤 게임이 꺼진다.
            yield return new WaitForSecondsRealtime(QuitHold);
            float listener = AudioListener.volume;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / QuitDarken)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                _curtain.color = WithAlpha(Ink, k);
                AudioListener.volume = listener * (1f - k);
                yield return null;
            }
            _curtain.color = Ink;
            AudioListener.volume = 0f;
            yield return new WaitForSecondsRealtime(QuitSilence);
            // 에디터에서는 플레이만 멈춘다. 다음 플레이에 소리가 꺼진 채 남지 않게 크기를 되돌린다.
            AudioListener.volume = listener;
            Showing = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy() => Showing = false;

        // 도메인을 다시 읽지 않는 플레이 설정에서도 지난 플레이의 상태가 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Showing = false;
            _wind = null;
        }

        #region 화면과 소리

        private void BuildScreen()
        {
            // 기록물 열람 화면(정렬 200) 바로 밑에 검은 판, 위에 안내 글과 엔딩 암전. 오른쪽 몸 화면까지 전부 덮는다.
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 195;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // 검은 판이 클릭을 받아 밑의 장기 화면이 눌리지 않게 한다.
            gameObject.AddComponent<GraphicRaycaster>();

            _backdrop = FullScreen("Black", transform, Ink);

            _area = new GameObject("Reading Area", typeof(RectTransform)).GetComponent<RectTransform>();
            _area.SetParent(transform, false);
            _area.anchorMin = _area.anchorMax = _area.pivot = new Vector2(0.5f, 0.5f);
            _area.sizeDelta = AreaSize;

            Transform front = Layer("Front", 205);
            _hint = new GameObject("Hint", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            _hint.rectTransform.SetParent(front, false);
            _hint.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hint.rectTransform.anchorMax = new Vector2(1f, 0f);
            _hint.rectTransform.pivot = new Vector2(0.5f, 0f);
            _hint.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            _hint.rectTransform.sizeDelta = new Vector2(0f, 48f);
            _hint.alignment = TextAlignmentOptions.Center;
            _hint.fontSize = 26f;
            _hint.color = HospitalPalette.Tile;
            _hint.alpha = 0f;
            _hint.raycastTarget = false;

            _curtain = FullScreen("Curtain", Layer("Curtain", 210), Color.clear);
            _curtain.raycastTarget = false;
        }

        private Transform Layer(string layerName, int order)
        {
            var go = new GameObject(layerName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Stretch((RectTransform)go.transform);
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
            return go.transform;
        }

        private static Image FullScreen(string imageName, Transform parent, Color color)
        {
            var image = new GameObject(imageName, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            Stretch(image.rectTransform);
            image.color = color;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void ShowHint(bool visible)
        {
            string text = _view.HasNextPage ? "클릭하여 넘기기" : "클릭하여 계속";
            if (_hint.text != text) _hint.text = text;
            float target = visible ? 0.55f : 0f;
            _hint.alpha = Mathf.MoveTowards(_hint.alpha, target, Time.unscaledDeltaTime / 0.8f);
        }

        private void BuildSound()
        {
            _windSource = gameObject.AddComponent<AudioSource>();
            _windSource.playOnAwake = false;
            _windSource.spatialBlend = 0f;
            _windSource.loop = true;
            _windSource.clip = Wind;
            _windSource.volume = 0f;
            if (_windVolume > 0f)
            {
                _windSource.time = Random.Range(0f, _windSource.clip.length * 0.9f);
                _windSource.Play();
                StartCoroutine(WindIn());
            }

            _paperSource = gameObject.AddComponent<AudioSource>();
            _paperSource.playOnAwake = false;
            _paperSource.spatialBlend = 0f;
        }

        private IEnumerator WindIn()
        {
            for (float t = 0f; t < 1f && Showing; t += Time.unscaledDeltaTime / WindFadeIn)
            {
                _windSource.volume = _windVolume * t;
                yield return null;
            }
            if (Showing) _windSource.volume = _windVolume;
        }

        private void TurnSound()
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null || hub.PageTurn == null) return;
            _paperSource.pitch = Random.Range(0.95f, 1.08f);
            _paperSource.PlayOneShot(hub.PageTurn, 0.45f);
        }

        // 멀리서 부는 바람: 걸러 낸 잡음에 느린 돌풍을 얹는다. 16초를 되풀이하며, 끝 2초를 처음에 겹쳐 이음매가 들리지 않는다.
        private static AudioClip Wind
        {
            get
            {
                if (_wind != null) return _wind;
                const int rate = 22050;
                const float length = 16f, overlap = 2f;
                int n = (int)(rate * length), extra = (int)(rate * overlap);
                var raw = new float[n + extra];
                var rng = new System.Random(4207);
                float a = 0f, b = 0f, low = 0f;
                const float tau = Mathf.PI * 2f;
                for (int i = 0; i < raw.Length; i++)
                {
                    float t = i / (float)rate / length;
                    float gust = 0.52f + 0.22f * Mathf.Sin(tau * t + 0.4f) + 0.16f * Mathf.Sin(tau * 3f * t + 2.1f) +
                                 0.08f * Mathf.Sin(tau * 7f * t + 0.9f);
                    float white = (float)rng.NextDouble() * 2f - 1f;
                    // 세게 불수록 높은 소리가 조금 더 열린다 (대략 80~330Hz)
                    float k = Mathf.Lerp(0.022f, 0.09f, gust * gust);
                    a += k * (white - a);
                    b += k * (a - b);
                    // 아주 낮은 웅웅거림은 빼서 바람결만 남긴다
                    low += 0.0025f * (b - low);
                    raw[i] = (b - low) * gust;
                }
                var data = new float[n];
                float peak = 0f;
                for (int i = 0; i < n; i++)
                {
                    float v = raw[i];
                    if (i < extra)
                    {
                        float w = i / (float)extra;
                        v = raw[i] * w + raw[n + i] * (1f - w);
                    }
                    data[i] = v;
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                float gain = peak > 0f ? 0.7f / peak : 1f;
                for (int i = 0; i < n; i++) data[i] *= gain;
                _wind = AudioClip.Create("Briefing Wind", n, 1, rate, false);
                _wind.SetData(data, 0);
                return _wind;
            }
        }

        #endregion

        #region 글 다듬기

        private static readonly Regex Bold = new(@"\*\*(.+?)\*\*");
        private static readonly Regex Redacted = new("█+");
        private const string RuleMark = "---";

        // 문서 글을 열람 화면에 맞춘다. 가로줄 길이는 지금 글 칸의 폭과 글꼴에서 잰다.
        private static void Typeset(TextMeshProUGUI body)
        {
            // 평소 기록물은 글을 있는 그대로 보여 주려고 서식을 끈다. 이 문서 열람 화면(따로 만든 것)만 켠다.
            body.richText = true;
            string text = body.text.Replace("\r\n", "\n");
            text = Bold.Replace(text, "<b>$1</b>");
            // 지운 칸은 글자색보다 조금 어둡게. 글 칸이 종이 밖 검은 바탕까지 걸치므로 검정으로 칠하면 바탕에 묻힌다.
            // 같은 색 형광 칠(mark)을 깔아 █ 사이 틈을 메워 한 줄 막대로 보이게 한다.
            text = Redacted.Replace(text, "<mark=#A19C90><color=#A19C90>$0</color></mark>");

            float width = body.rectTransform.rect.width;
            if (width <= 1f) width = 860f;
            float dash = body.GetPreferredValues("──────────").x / 10f;
            int count = dash > 0.5f ? Mathf.Max(8, Mathf.FloorToInt(width * 0.97f / dash)) : 30;
            string rule = "<color=#8E897D>" + new string('─', count) + "</color>";

            var lines = text.Split('\n');
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(lines[i].Trim() == RuleMark ? rule : lines[i]);
            }
            body.text = sb.ToString();
        }

        #endregion

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
