using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Moment = Hyunwoo.ClaudeGame.IntroDirector.HorrorMoment;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    [InitializeOnLoad]
    internal static class HorrorPreviewShortcuts
    {
        private const string Menu = "Tools/Hyunwoo/공포 연출/바로 재생/";
        private const string Pending = "Hyunwoo.HorrorPreview.Moment";
        private const string PreviousStart = "Hyunwoo.HorrorPreview.PreviousStart";
        private static VisualElement gamePanel;

        static HorrorPreviewShortcuts()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorWindow.windowFocusChanged += BindGameView;
        }

        [MenuItem(Menu + "관리실 CCTV %F6")]
        private static void Cctv() => Play(Moment.Cctv);

        [MenuItem(Menu + "2구역 철창 %F7")]
        private static void Grate() => Play(Moment.Grate);

        [MenuItem(Menu + "엘리베이터 %F8")]
        private static void Elevator() => Play(Moment.Elevator);

        private static void Play(Moment moment)
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            const string path = HorrorPreviewBuilder.ScenePath;
            if (EditorApplication.isPlaying)
            {
                if (SceneManager.GetActiveScene().path != path)
                {
                    Debug.LogWarning("현재 플레이를 종료한 뒤 공포 연출 단축키를 눌러 주세요.");
                    return;
                }

                bool loading = SessionState.GetInt(Pending, (int)Moment.None) != (int)Moment.None;
                SessionState.SetInt(Pending, (int)moment);
                if (loading) return;
                EditorApplication.isPaused = false;
                EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }

            var preview = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (preview == null)
            {
                Debug.LogError("공포 연출 복사본 씬을 찾을 수 없습니다. " + path);
                return;
            }

            // 현재 편집 중인 씬을 닫지 않고 이번 플레이에만 복사본을 사용한다.
            var previous = EditorSceneManager.playModeStartScene;
            SessionState.SetString(PreviousStart, previous ? AssetDatabase.GetAssetPath(previous) : "");
            SessionState.SetInt(Pending, (int)moment);
            EditorSceneManager.playModeStartScene = preview;
            EditorApplication.EnterPlaymode();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isPlaying || scene.path != HorrorPreviewBuilder.ScenePath) return;
            var moment = (Moment)SessionState.GetInt(Pending, (int)Moment.None);
            if (moment == Moment.None) return;
            SessionState.EraseInt(Pending);

            // sceneLoaded는 씬 오브젝트의 Awake 이후, Start 이전에 호출된다.
            if (StoryDirectorBase.Current is IntroDirector director && director.gameObject.scene == scene)
                director.PreviewOnStart = moment;
            else
                Debug.LogError("공포 연출 복사본에서 IntroDirector를 찾을 수 없습니다.");
        }

        private static void BindGameView()
        {
            var window = EditorWindow.focusedWindow;
            var panel = EditorApplication.isPlaying && window && window.GetType().Name == "GameView"
                ? window.rootVisualElement.panel?.visualTree : null;
            if (gamePanel == panel) return;
            gamePanel?.UnregisterCallback<KeyDownEvent>(OnGameViewKey, TrickleDown.TrickleDown);
            gamePanel = panel;
            gamePanel?.RegisterCallback<KeyDownEvent>(OnGameViewKey, TrickleDown.TrickleDown);
        }

        private static void OnGameViewKey(KeyDownEvent key)
        {
            if (!key.ctrlKey || key.altKey || key.shiftKey || SceneManager.GetActiveScene().path != HorrorPreviewBuilder.ScenePath) return;
            Moment moment = key.keyCode switch
            {
                KeyCode.F6 => Moment.Cctv,
                KeyCode.F7 => Moment.Grate,
                KeyCode.F8 => Moment.Elevator,
                _ => Moment.None
            };
            if (moment == Moment.None) return;
            key.StopImmediatePropagation();
            EditorApplication.delayCall += () => { if (EditorApplication.isPlaying) Play(moment); };
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode && state != PlayModeStateChange.EnteredPlayMode) return;
            BindGameView();
            if (state == PlayModeStateChange.EnteredEditMode) SessionState.EraseInt(Pending);
            const string unset = "<unset>";
            string previous = SessionState.GetString(PreviousStart, unset);
            if (previous == unset) return;
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(PreviousStart);
        }
    }
}
