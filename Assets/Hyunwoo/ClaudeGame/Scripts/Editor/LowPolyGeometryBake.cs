using Hyunwoo.ClaudeGame;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 빌드용 씬 복사본에 로컬 정점을 저장한다. 원본 씬은 에디터에서 계속 모양을 편집할 수 있다.
    public sealed class LowPolyGeometryBake : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (BakedPropGeometry prop in root.GetComponentsInChildren<BakedPropGeometry>(true))
                    prop.Bake();
        }
    }
}
