using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 연출 이벤트·07 추격 값을 모아 둔 에셋. 다시 빌드해도 새로 만들지 않고 있던 것을 그대로 연결하므로, 손으로 바꾼 값이 남는다.
    public static partial class IntroBuilder
    {
        internal const string TuningPath = Root + "EventTuning.asset";

        [MenuItem("Tools/Claude Game/이벤트 조절 (Main)")]
        public static void SelectTuning()
        {
            EventTuning tuning = LoadOrCreateTuning();
            Selection.activeObject = tuning;
            EditorGUIUtility.PingObject(tuning);
        }

        internal static EventTuning LoadOrCreateTuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<EventTuning>(TuningPath);
            if (tuning != null) return tuning;
            tuning = ScriptableObject.CreateInstance<EventTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            AssetDatabase.SaveAssets();
            return tuning;
        }
    }
}
